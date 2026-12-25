using System.Numerics;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders dynamic katana slash ribbons, Sandevistan shader afterimages, plasma lances, enemy searchlights, sparks, and rain.</summary>
internal sealed class VfxRenderer : IDisposable
{
  private sealed class SparkParticle
  {
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float Life;
    public float MaxLife;
    public float Size;
    public Color Color;
  }

  private sealed class ShockwaveRing
  {
    public float X;
    public float Y;
    public float MaxRadius;
    public float Life;
    public float MaxLife;
    public Color Color;
  }

  private sealed class SteamWisp
  {
    public float X;
    public float Y;
    public float Vy;
    public float Radius;
    public float Life;
    public float MaxLife;
  }

  private readonly record struct RainDrop(float X, float Y, float Speed, float Length);

  private readonly RainDrop[] _rain = new RainDrop[150];
  private readonly List<SparkParticle> _sparks = [];
  private readonly List<ShockwaveRing> _rings = [];
  private readonly List<SteamWisp> _steam = [];
  private readonly Random _rng = new(2077);

  private readonly Raylib_cs.Shader _afterimageShader;
  private readonly int _locTexelSize;
  private readonly int _locTimeSec;

  private float _runDustTimer;
  private float _projectileSparkTimer;
  private float _steamEmitTimer;
  private float _parryFlareTimer;
  private Vector2 _parryFlarePos;

  public VfxRenderer(string afterimageShaderSource)
  {
    _afterimageShader = Raylib.LoadShaderFromMemory(null, afterimageShaderSource);
    _locTexelSize = Raylib.GetShaderLocation(_afterimageShader, "texelSize");
    _locTimeSec = Raylib.GetShaderLocation(_afterimageShader, "timeSec");

    for (int i = 0; i < _rain.Length; i++)
    {
      _rain[i] = new RainDrop(
          (float)_rng.NextDouble() * 1500f,
          (float)_rng.NextDouble() * 840f,
          620f + (float)_rng.NextDouble() * 360f,
          14f + (float)_rng.NextDouble() * 20f);
    }
  }

  public void Update(float dt, GameWorld world)
  {
    float effectDt = dt * (world.Player.BreachActive ? 0.35f : 1f);

    if (_parryFlareTimer > 0f)
    {
      _parryFlareTimer = MathF.Max(0f, _parryFlareTimer - dt);
    }

    for (int i = 0; i < _rain.Length; i++)
    {
      var r = _rain[i];
      float nx = r.X - (r.Speed * 0.18f * effectDt);
      float ny = r.Y + (r.Speed * effectDt);
      if (ny > 860f)
      {
        ny = -24f;
        nx = (float)_rng.NextDouble() * 1560f;
      }
      _rain[i] = r with { X = nx, Y = ny };
    }

    var pl = world.Player;

    // Emit cyberpunk footstep sparks & Sandevistan air sparks
    if ((pl.Grounded && MathF.Abs(pl.Vx) > 65f) || pl.IsDashing || pl.WallContactDir != 0 || pl.BreachActive)
    {
      _runDustTimer -= dt;
      if (_runDustTimer <= 0f)
      {
        _runDustTimer = pl.IsDashing ? 0.015f : (pl.BreachActive ? 0.032f : 0.052f);
        Color sparkColor = pl.BreachActive
            ? RenderPalette.SandevistanSpectrum[_rng.Next(RenderPalette.SandevistanSpectrum.Length)]
            : (_rng.Next(2) == 0 ? RenderPalette.NeonCyan : RenderPalette.NeonMagenta);

        _sparks.Add(new SparkParticle
        {
          X = pl.Bounds.CenterX - (pl.Facing * 8f),
          Y = (pl.IsDashing || pl.BreachActive)
              ? pl.Bounds.CenterY + ((float)_rng.NextDouble() * 28f - 14f)
              : pl.Bounds.Bottom - 2f,
          Vx = -pl.Facing * (70f + (float)_rng.NextDouble() * 150f),
          Vy = -(20f + (float)_rng.NextDouble() * 80f),
          Life = 0.24f,
          MaxLife = 0.24f,
          Size = pl.IsDashing ? 3.2f : 2.1f,
          Color = sparkColor,
        });
      }
    }

    // Emit trailing hot embers along airborne plasma projectiles
    _projectileSparkTimer -= effectDt;
    if (_projectileSparkTimer <= 0f)
    {
      _projectileSparkTimer = 0.028f;
      foreach (var p in world.Projectiles)
      {
        Color ember = p.ReflectedByPlayer ? RenderPalette.NeonCyan : RenderPalette.NeonCrimson;
        _sparks.Add(new SparkParticle
        {
          X = p.X,
          Y = p.Y,
          Vx = (-p.Vx * 0.12f) + ((float)_rng.NextDouble() * 50f - 25f),
          Vy = (-p.Vy * 0.12f) + ((float)_rng.NextDouble() * 50f - 25f),
          Life = 0.18f,
          MaxLife = 0.18f,
          Size = 2.0f,
          Color = ember,
        });
      }
    }

    // Emit drifting rooftop exhaust steam from industrial vent units
    _steamEmitTimer -= effectDt;
    if (_steamEmitTimer <= 0f)
    {
      _steamEmitTimer = 0.18f;
      foreach (var plat in world.Platforms)
      {
        if (plat.Kind != PlatformKind.Rooftop || plat.Width < 260f) continue;
        _steam.Add(new SteamWisp
        {
          X = plat.X + 60f + ((float)_rng.NextDouble() * 14f - 7f),
          Y = plat.Y - 24f,
          Vy = -(26f + (float)_rng.NextDouble() * 18f),
          Radius = 9f + (float)_rng.NextDouble() * 7f,
          Life = 1.6f,
          MaxLife = 1.6f,
        });
      }
    }

    foreach (var evt in world.FrameEvents)
    {
      switch (evt)
      {
        case GameEventType.Jump:
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.Bottom, RenderPalette.NeonCyan, 10, 190f, 2.2f);
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.Bottom, RenderPalette.ElectricBlue, 6, 150f, 2.0f);
          break;
        case GameEventType.Dash:
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.CenterY, RenderPalette.NeonCyan, 14, 280f, 2.8f);
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.CenterY, RenderPalette.NeonMagenta, 12, 240f, 2.5f);
          break;
        case GameEventType.Slash:
          SpawnSlashSparks(pl);
          break;
        case GameEventType.Parry:
          float px = pl.Bounds.CenterX + (pl.Facing * 32f);
          float py = pl.Bounds.CenterY - 2f;
          _parryFlareTimer = 0.14f;
          _parryFlarePos = new Vector2(px, py);
          SpawnBurst(px, py, RenderPalette.NeonCyan, 24, 420f, 3.2f);
          SpawnBurst(px, py, Color.White, 14, 340f, 2.6f);
          _rings.Add(new ShockwaveRing { X = px, Y = py, MaxRadius = 112f, Life = 0.28f, MaxLife = 0.28f, Color = RenderPalette.NeonCyan });
          _rings.Add(new ShockwaveRing { X = px, Y = py, MaxRadius = 82f, Life = 0.22f, MaxLife = 0.22f, Color = RenderPalette.NeonMagenta });
          break;
        case GameEventType.EnemyDown:
          float ex = pl.Bounds.CenterX + (pl.Facing * 46f);
          float ey = pl.Bounds.CenterY;
          SpawnBurst(ex, ey, RenderPalette.NeonAmber, 18, 320f, 3.0f);
          SpawnBurst(ex, ey, RenderPalette.NeonCrimson, 14, 260f, 2.6f);
          _rings.Add(new ShockwaveRing { X = ex, Y = ey, MaxRadius = 88f, Life = 0.25f, MaxLife = 0.25f, Color = RenderPalette.NeonCrimson });
          break;
        case GameEventType.PlayerHit:
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.CenterY, RenderPalette.NeonCrimson, 20, 290f, 2.8f);
          break;
      }
    }

    for (int i = _sparks.Count - 1; i >= 0; i--)
    {
      var s = _sparks[i];
      s.X += s.Vx * effectDt;
      s.Y += s.Vy * effectDt;
      s.Vy += 440f * effectDt;
      s.Life -= effectDt;
      if (s.Life <= 0f) _sparks.RemoveAt(i);
    }

    for (int i = _rings.Count - 1; i >= 0; i--)
    {
      _rings[i].Life -= effectDt;
      if (_rings[i].Life <= 0f) _rings.RemoveAt(i);
    }

    for (int i = _steam.Count - 1; i >= 0; i--)
    {
      var w = _steam[i];
      w.Y += w.Vy * effectDt;
      w.X -= 10f * effectDt;
      w.Radius += 12f * effectDt;
      w.Life -= effectDt;
      if (w.Life <= 0f) _steam.RemoveAt(i);
    }
  }

  public void DrawSandevistanAfterimages(
      GameWorld world,
      float clock,
      Func<PlayerAnimState, (Texture2D Texture, int FrameCount, float DrawHeight)> resolveSprite)
  {
    if (world.Afterimages.Count == 0) return;

    // Draw continuous rainbow light ribbons linking consecutive Sandevistan ghosts
    Raylib.BeginBlendMode(BlendMode.Additive);
    for (int i = 1; i < world.Afterimages.Count; i++)
    {
      var prev = world.Afterimages[i - 1];
      var curr = world.Afterimages[i];
      if (!curr.IsBreach || !prev.IsBreach) continue;

      float dx = curr.X - prev.X;
      float dy = curr.Y - prev.Y;
      if ((dx * dx) + (dy * dy) > 16000f) continue;

      Color linkColor = RenderPalette.SandevistanSpectrum[curr.HueIndex % RenderPalette.SandevistanSpectrum.Length];
      Vector2 p0 = new(prev.X + (GameConfig.PlayerWidth * 0.5f), prev.Y + (GameConfig.PlayerHeight * 0.45f));
      Vector2 p1 = new(curr.X + (GameConfig.PlayerWidth * 0.5f), curr.Y + (GameConfig.PlayerHeight * 0.45f));
      Raylib.DrawLineEx(p0, p1, 6f, RenderPalette.WithAlpha(linkColor, curr.Alpha * 0.28f));
    }
    Raylib.EndBlendMode();

    Raylib.SetShaderValue(_afterimageShader, _locTimeSec, clock, ShaderUniformDataType.Float);

    for (int i = 0; i < world.Afterimages.Count; i++)
    {
      var a = world.Afterimages[i];
      Color baseTint = a.IsBreach
          ? RenderPalette.SandevistanSpectrum[a.HueIndex % RenderPalette.SandevistanSpectrum.Length]
          : ((i % 2 == 0) ? RenderPalette.NeonCyan : RenderPalette.NeonMagenta);

      var (tex, frameCount, drawHeight) = resolveSprite(a.AnimState);
      int cellW = tex.Width / frameCount;
      int frameIdx = Math.Clamp(a.AnimFrame, 0, frameCount - 1);
      var dst = RenderPalette.ComputeCellBox(a.X, a.Y, GameConfig.PlayerWidth, GameConfig.PlayerHeight, cellW, tex.Height, drawHeight);

      Raylib.SetShaderValue(_afterimageShader, _locTexelSize, new Vector2(1f / tex.Width, 1f / tex.Height), ShaderUniformDataType.Vec2);

      // Luminous rim-outlined cyber silhouette via afterimage.fs
      Raylib.BeginBlendMode(a.IsBreach ? BlendMode.Additive : BlendMode.Alpha);
      Raylib.BeginShaderMode(_afterimageShader);
      Color ghostTint = RenderPalette.WithAlpha(baseTint, a.IsBreach ? a.Alpha * 0.90f : a.Alpha * 0.65f);
      RenderPalette.DrawSheetFrame(tex, frameIdx, frameCount, dst, facingRight: a.Facing > 0, ghostTint);
      Raylib.EndShaderMode();
      Raylib.EndBlendMode();

      if (a.IsDash)
      {
        float yMid = a.Y + (GameConfig.PlayerHeight * 0.45f);
        Raylib.BeginBlendMode(BlendMode.Additive);
        Raylib.DrawLineEx(
            new Vector2(a.X - (a.Facing * 34f), yMid),
            new Vector2(a.X + (a.Facing * 20f), yMid),
            2.8f,
            RenderPalette.WithAlpha(baseTint, a.Alpha * 0.72f));
        Raylib.EndBlendMode();
      }
    }
  }

  public void DrawKatanaSlashArc(PlayerState pl)
  {
    if (pl.CurrentSlashArc is not { } s) return;

    float t = 1f - Math.Clamp(pl.SlashTimer / GameConfig.SlashDuration, 0f, 1f);
    float cx = pl.Bounds.CenterX + (s.Facing * 8f);
    float cy = pl.Bounds.CenterY - 2f;

    // Animated whip sweep: moves rapidly from top-back angle toward bottom-front
    float headDeg = -105f + (t * 195f);
    float tailDeg = MathF.Max(-112f, headDeg - (108f * (1f - (t * 0.25f))));

    const int segments = 14;
    Raylib.BeginBlendMode(BlendMode.Additive);

    for (int i = 0; i < segments; i++)
    {
      float u0 = i / (float)segments;
      float u1 = (i + 1) / (float)segments;

      // Taper thickness from razor tail (u=0) to broad cutting Crescent (u=0.72) back to razor tip (u=1)
      float thick0 = MathF.Sin(u0 * MathF.PI) * 18f * (1f - (t * 0.25f)) + 2f;
      float thick1 = MathF.Sin(u1 * MathF.PI) * 18f * (1f - (t * 0.25f)) + 2f;

      float a0 = ((tailDeg + (u0 * (headDeg - tailDeg))) * MathF.PI) / 180f;
      float a1 = ((tailDeg + (u1 * (headDeg - tailDeg))) * MathF.PI) / 180f;

      float radiusMid0 = 44f + (u0 * 10f);
      float radiusMid1 = 44f + (u1 * 10f);

      Vector2 dir0 = new(MathF.Cos(a0) * s.Facing, MathF.Sin(a0));
      Vector2 dir1 = new(MathF.Cos(a1) * s.Facing, MathF.Sin(a1));

      Vector2 outer0 = new(cx + (dir0.X * (radiusMid0 + thick0)), cy + (dir0.Y * (radiusMid0 + thick0)));
      Vector2 inner0 = new(cx + (dir0.X * (radiusMid0 - thick0 * 0.5f)), cy + (dir0.Y * (radiusMid0 - thick0 * 0.5f)));
      Vector2 outer1 = new(cx + (dir1.X * (radiusMid1 + thick1)), cy + (dir1.Y * (radiusMid1 + thick1)));
      Vector2 inner1 = new(cx + (dir1.X * (radiusMid1 - thick1 * 0.5f)), cy + (dir1.Y * (radiusMid1 - thick1 * 0.5f)));

      float segFade = u1 * (1f - (t * 0.35f));

      // Outer crimson/magenta kinetic wake
      RenderPalette.DrawSoftQuad(inner0, outer0, outer1, inner1, RenderPalette.WithAlpha(RenderPalette.NeonMagenta, 0.32f * segFade));

      // Electric cyan mid-blade energy ribbon
      Vector2 cyanIn0 = Vector2.Lerp(inner0, outer0, 0.45f);
      Vector2 cyanIn1 = Vector2.Lerp(inner1, outer1, 0.45f);
      RenderPalette.DrawSoftQuad(cyanIn0, outer0, outer1, cyanIn1, RenderPalette.WithAlpha(RenderPalette.NeonCyan, 0.72f * segFade));

      // Razor white-hot leading edge filament
      Raylib.DrawLineEx(outer0, outer1, 3.0f * (0.4f + (u1 * 0.6f)), RenderPalette.WithAlpha(Color.White, 0.92f * segFade));
    }

    Raylib.EndBlendMode();
  }

  public static void DrawEnemyCombatTelemetry(GameWorld world, float clock)
  {
    float playerCx = world.Player.Bounds.CenterX;
    float playerCy = world.Player.Bounds.CenterY;

    Raylib.BeginBlendMode(BlendMode.Additive);
    foreach (var d in world.Drones)
    {
      if (!d.Alive || d.StunTimer > 0f) continue;

      if (d.Kind == EnemyKind.Gunship)
      {
        // Volumetric scanning searchlight cone swaying beneath corporate gunship
        float sway = MathF.Sin((clock * 1.9f) + (d.PatrolMinX * 0.02f)) * 42f;
        float gx = d.Bounds.CenterX;
        float gy = d.Bounds.Bottom - 2f;
        Color beamColor = d.FireCooldown < 0.35f ? RenderPalette.NeonCrimson : RenderPalette.ElectricBlue;
        RenderPalette.DrawSoftQuad(
            new Vector2(gx - 8f, gy),
            new Vector2(gx + 8f, gy),
            new Vector2(gx + 54f + sway, gy + 150f),
            new Vector2(gx - 54f + sway, gy + 150f),
            RenderPalette.WithAlpha(beamColor, 0.13f));
      }

      // Telegraph laser sight warning right before enemy pulls trigger
      float dx = playerCx - d.Bounds.CenterX;
      float dy = playerCy - d.Bounds.CenterY;
      float dist = MathF.Sqrt((dx * dx) + (dy * dy));
      if (dist < 500f && d.FireCooldown <= 0.45f)
      {
        float charge = 1f - Math.Clamp(d.FireCooldown / 0.45f, 0f, 1f);
        float mx = d.Bounds.CenterX + (d.Facing * (d.Width * 0.45f));
        float my = d.Kind == EnemyKind.Trooper ? d.Y + 18f : d.Bounds.CenterY + 6f;
        Raylib.DrawLineEx(
            new Vector2(mx, my),
            new Vector2(playerCx, playerCy),
            1.2f + (charge * 1.4f),
            RenderPalette.WithAlpha(RenderPalette.NeonCrimson, 0.22f + (charge * 0.45f)));
      }

      // Directional starburst muzzle flash
      if (d.MuzzleFlashTimer > 0f)
      {
        float mx = d.Bounds.CenterX + (d.Facing * (d.Width * 0.56f));
        float my = d.Kind == EnemyKind.Trooper ? d.Y + 18f : d.Bounds.CenterY + 6f;
        float mf = d.MuzzleFlashTimer / 0.12f;

        RenderPalette.DrawSoftQuad(
            new Vector2(mx, my - 3f),
            new Vector2(mx, my + 3f),
            new Vector2(mx + (d.Facing * 36f * mf), my + (12f * mf)),
            new Vector2(mx + (d.Facing * 36f * mf), my - (12f * mf)),
            RenderPalette.WithAlpha(RenderPalette.NeonCrimson, 0.55f * mf));

        Raylib.DrawCircleV(new Vector2(mx, my), 12f * mf, RenderPalette.WithAlpha(RenderPalette.NeonAmber, 0.72f * mf));
        Raylib.DrawCircleV(new Vector2(mx, my), 5f * mf, Color.White);
      }
    }
    Raylib.EndBlendMode();
  }

  public static void DrawEnergyProjectiles(GameWorld world, float clock)
  {
    Raylib.BeginBlendMode(BlendMode.Additive);
    foreach (var p in world.Projectiles)
    {
      float speed = MathF.Sqrt((p.Vx * p.Vx) + (p.Vy * p.Vy));
      Vector2 dir = speed > 1f ? new Vector2(p.Vx / speed, p.Vy / speed) : Vector2.UnitX;
      Vector2 perp = new(-dir.Y, dir.X);

      Color coreColor = p.ReflectedByPlayer ? RenderPalette.NeonCyan : RenderPalette.NeonCrimson;
      Color midColor = p.ReflectedByPlayer ? RenderPalette.ElectricBlue : RenderPalette.NeonMagenta;

      Vector2 head = new(p.X, p.Y);
      Vector2 tail = head - (dir * (p.ReflectedByPlayer ? 46f : 34f));

      // Wide plasma corona sheath
      Raylib.DrawLineEx(tail, head, 10f, RenderPalette.WithAlpha(midColor, 0.28f));
      // Tapered glowing lance cone
      RenderPalette.DrawSoftQuad(
          head + (perp * 4.2f),
          head - (perp * 4.2f),
          tail - (perp * 0.6f),
          tail + (perp * 0.6f),
          RenderPalette.WithAlpha(coreColor, 0.85f));
      // Superheated white lance core
      Raylib.DrawLineEx(head - (dir * 18f), head, 2.6f, Color.White);

      // Tip cross-flare glint
      float flareSize = 6.5f + MathF.Sin(clock * 32f) * 1.5f;
      Raylib.DrawLineEx(head - (perp * flareSize), head + (perp * flareSize), 1.6f, Color.White);
      Raylib.DrawCircleV(head, 4.5f, RenderPalette.WithAlpha(coreColor, 0.90f));
    }
    Raylib.EndBlendMode();
  }

  public void DrawAtmosphericAndCombatVfx()
  {
    // Drifting rooftop vent steam wisps
    foreach (var w in _steam)
    {
      float t = w.Life / w.MaxLife;
      Raylib.DrawCircleV(new Vector2(w.X, w.Y), w.Radius, RenderPalette.WithAlpha(new Color(145, 200, 225, 255), t * 0.10f));
    }

    Raylib.BeginBlendMode(BlendMode.Additive);

    // Expanding parry/kill shockwave rings
    foreach (var r in _rings)
    {
      float t = 1f - (r.Life / r.MaxLife);
      float radius = 14f + (r.MaxRadius * t);
      float fade = 1f - t;
      Raylib.DrawCircleLines((int)r.X, (int)r.Y, radius, RenderPalette.WithAlpha(r.Color, fade * 0.95f));
      Raylib.DrawCircleLines((int)r.X, (int)r.Y, radius * 0.76f, RenderPalette.WithAlpha(Color.White, fade * 0.72f));
    }

    // High-velocity glowing directional sparks
    foreach (var s in _sparks)
    {
      float fade = Math.Clamp(s.Life / s.MaxLife, 0f, 1f);
      Vector2 p0 = new(s.X, s.Y);
      Vector2 p1 = new(s.X - (s.Vx * 0.036f), s.Y - (s.Vy * 0.036f));
      Raylib.DrawLineEx(p0, p1, s.Size * 1.6f, RenderPalette.WithAlpha(s.Color, fade * 0.45f));
      Raylib.DrawLineEx(p0, p1, s.Size * 0.75f, RenderPalette.WithAlpha(Color.White, fade * 0.90f));
    }

    // Anamorphic cyan/white horizontal cross-flare when parrying bullets
    if (_parryFlareTimer > 0f)
    {
      float f = _parryFlareTimer / 0.14f;
      float halfW = 140f * f;
      Raylib.DrawLineEx(
          new Vector2(_parryFlarePos.X - halfW, _parryFlarePos.Y),
          new Vector2(_parryFlarePos.X + halfW, _parryFlarePos.Y),
          4.5f * f,
          RenderPalette.WithAlpha(RenderPalette.NeonCyan, f * 0.85f));
      Raylib.DrawLineEx(
          new Vector2(_parryFlarePos.X, _parryFlarePos.Y - (halfW * 0.35f)),
          new Vector2(_parryFlarePos.X, _parryFlarePos.Y + (halfW * 0.35f)),
          2.8f * f,
          RenderPalette.WithAlpha(Color.White, f * 0.95f));
    }

    Raylib.EndBlendMode();
  }

  public void DrawRain(bool slowMo)
  {
    float alpha = slowMo ? 0.38f : 0.22f;
    for (int i = 0; i < _rain.Length; i++)
    {
      var r = _rain[i];
      Color rainColor = (i % 5 == 0)
          ? RenderPalette.WithAlpha(RenderPalette.NeonMagenta, alpha * 0.7f)
          : RenderPalette.WithAlpha(new Color(140, 232, 255, 255), alpha);
      Raylib.DrawLineEx(new Vector2(r.X, r.Y), new Vector2(r.X - 3.5f, r.Y + r.Length), 1.1f, rainColor);
    }
  }

  private void SpawnSlashSparks(PlayerState pl)
  {
    float sx = pl.Bounds.CenterX + (pl.Facing * 38f);
    float sy = pl.Bounds.CenterY - 2f;
    for (int i = 0; i < 16; i++)
    {
      float spread = ((float)_rng.NextDouble() - 0.5f) * 2.1f;
      float spd = 190f + (float)_rng.NextDouble() * 240f;
      Color c = (i % 3 == 0) ? RenderPalette.NeonMagenta : RenderPalette.NeonCyan;
      _sparks.Add(new SparkParticle
      {
        X = sx,
        Y = sy + ((float)_rng.NextDouble() * 26f - 13f),
        Vx = pl.Facing * MathF.Cos(spread) * spd,
        Vy = MathF.Sin(spread) * spd,
        Life = 0.20f + (float)_rng.NextDouble() * 0.14f,
        MaxLife = 0.34f,
        Size = 2.4f,
        Color = c,
      });
    }
  }

  private void SpawnBurst(float x, float y, Color color, int count, float speed, float size)
  {
    for (int i = 0; i < count; i++)
    {
      float angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
      float mag = speed * (0.35f + (float)_rng.NextDouble() * 0.75f);
      float life = 0.20f + (float)_rng.NextDouble() * 0.24f;
      _sparks.Add(new SparkParticle
      {
        X = x,
        Y = y,
        Vx = MathF.Cos(angle) * mag,
        Vy = MathF.Sin(angle) * mag,
        Life = life,
        MaxLife = life,
        Size = size,
        Color = color,
      });
    }
  }

  public void Dispose() => Raylib.UnloadShader(_afterimageShader);
}
