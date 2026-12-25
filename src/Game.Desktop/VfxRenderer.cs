using System.Numerics;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders cinema-grade optical light flares, monomolecular katana arcs, Sandevistan ghosts, searchlights, and plasma lances.</summary>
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

  private readonly RainDrop[] _rain = new RainDrop[155];
  private readonly List<SparkParticle> _sparks = [];
  private readonly List<ShockwaveRing> _rings = [];
  private readonly List<SteamWisp> _steam = [];
  private readonly Random _rng = new(2077);

  private readonly Texture2D _glowTex;
  private readonly Texture2D _flareTex;
  private readonly Raylib_cs.Shader _afterimageShader;
  private readonly int _locTexelSize;
  private readonly int _locTimeSec;

  private float _runDustTimer;
  private float _projectileSparkTimer;
  private float _steamEmitTimer;
  private float _parryFlareTimer;
  private Vector2 _parryFlarePos;

  public VfxRenderer(string afterimageShaderSource, Texture2D glowTex, Texture2D flareTex)
  {
    _glowTex = glowTex;
    _flareTex = flareTex;
    _afterimageShader = Raylib.LoadShaderFromMemory(null, afterimageShaderSource);
    _locTexelSize = Raylib.GetShaderLocation(_afterimageShader, "texelSize");
    _locTimeSec = Raylib.GetShaderLocation(_afterimageShader, "timeSec");

    for (int i = 0; i < _rain.Length; i++)
    {
      _rain[i] = new RainDrop(
          (float)_rng.NextDouble() * 1500f,
          (float)_rng.NextDouble() * 840f,
          650f + (float)_rng.NextDouble() * 350f,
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
      float nx = r.X - (r.Speed * 0.16f * effectDt);
      float ny = r.Y + (r.Speed * effectDt);
      if (ny > 860f)
      {
        ny = -24f;
        nx = (float)_rng.NextDouble() * 1560f;
      }
      _rain[i] = r with { X = nx, Y = ny };
    }

    var pl = world.Player;

    // Crisp metallic & cryo sparks during dash/sprint/Breach overdrive
    if ((pl.Grounded && MathF.Abs(pl.Vx) > 65f) || pl.IsDashing || pl.WallContactDir != 0)
    {
      _runDustTimer -= dt;
      if (_runDustTimer <= 0f)
      {
        _runDustTimer = pl.IsDashing ? 0.016f : 0.055f;
        Color sparkColor = pl.IsDashing ? RenderPalette.CryoCyan : RenderPalette.TungstenGold;

        _sparks.Add(new SparkParticle
        {
          X = pl.Bounds.CenterX - (pl.Facing * 8f),
          Y = pl.IsDashing ? pl.Bounds.CenterY + ((float)_rng.NextDouble() * 18f - 9f) : pl.Bounds.Bottom - 2f,
          Vx = -pl.Facing * (70f + (float)_rng.NextDouble() * 140f),
          Vy = -(20f + (float)_rng.NextDouble() * 75f),
          Life = 0.22f,
          MaxLife = 0.22f,
          Size = pl.IsDashing ? 2.6f : 1.7f,
          Color = sparkColor,
        });
      }
    }

    // Subtle ember wake behind active plasma bolts
    _projectileSparkTimer -= effectDt;
    if (_projectileSparkTimer <= 0f)
    {
      _projectileSparkTimer = 0.032f;
      foreach (var p in world.Projectiles)
      {
        Color ember = p.ReflectedByPlayer ? RenderPalette.CryoCyan : RenderPalette.SurgicalCrimson;
        _sparks.Add(new SparkParticle
        {
          X = p.X,
          Y = p.Y,
          Vx = (-p.Vx * 0.10f) + ((float)_rng.NextDouble() * 36f - 18f),
          Vy = (-p.Vy * 0.10f) + ((float)_rng.NextDouble() * 36f - 18f),
          Life = 0.16f,
          MaxLife = 0.16f,
          Size = 1.8f,
          Color = ember,
        });
      }
    }

    // Subtle rising rooftop chiller exhaust steam
    _steamEmitTimer -= effectDt;
    if (_steamEmitTimer <= 0f)
    {
      _steamEmitTimer = 0.22f;
      foreach (var plat in world.Platforms)
      {
        if (plat.Kind != PlatformKind.Rooftop || plat.Width < 260f) continue;
        _steam.Add(new SteamWisp
        {
          X = plat.X + 62f + ((float)_rng.NextDouble() * 12f - 6f),
          Y = plat.Y - 22f,
          Vy = -(24f + (float)_rng.NextDouble() * 16f),
          Radius = 11f + (float)_rng.NextDouble() * 8f,
          Life = 1.8f,
          MaxLife = 1.8f,
        });
      }
    }

    foreach (var evt in world.FrameEvents)
    {
      switch (evt)
      {
        case GameEventType.Jump:
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.Bottom, RenderPalette.IceWhite, 8, 175f, 1.8f);
          break;
        case GameEventType.Dash:
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.CenterY, RenderPalette.CryoCyan, 14, 260f, 2.2f);
          break;
        case GameEventType.Slash:
          SpawnSlashSparks(pl);
          break;
        case GameEventType.Parry:
          float px = pl.Bounds.CenterX + (pl.Facing * 32f);
          float py = pl.Bounds.CenterY - 2f;
          _parryFlareTimer = 0.16f;
          _parryFlarePos = new Vector2(px, py);
          SpawnBurst(px, py, RenderPalette.CryoCyan, 20, 400f, 2.6f);
          SpawnBurst(px, py, RenderPalette.IceWhite, 12, 320f, 2.2f);
          _rings.Add(new ShockwaveRing { X = px, Y = py, MaxRadius = 108f, Life = 0.26f, MaxLife = 0.26f, Color = RenderPalette.CryoCyan });
          break;
        case GameEventType.EnemyDown:
          float ex = pl.Bounds.CenterX + (pl.Facing * 46f);
          float ey = pl.Bounds.CenterY;
          SpawnBurst(ex, ey, RenderPalette.TungstenGold, 18, 310f, 2.5f);
          SpawnBurst(ex, ey, RenderPalette.SurgicalCrimson, 10, 240f, 2.2f);
          _rings.Add(new ShockwaveRing { X = ex, Y = ey, MaxRadius = 86f, Life = 0.24f, MaxLife = 0.24f, Color = RenderPalette.TungstenGold });
          break;
        case GameEventType.PlayerHit:
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.CenterY, RenderPalette.SurgicalCrimson, 18, 280f, 2.4f);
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
      w.X -= 8f * effectDt;
      w.Radius += 13f * effectDt;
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

    // Optical horizontal motion-streak glints connecting Breach Sandevistan ghosts
    Raylib.BeginBlendMode(BlendMode.Additive);
    for (int i = 1; i < world.Afterimages.Count; i++)
    {
      var prev = world.Afterimages[i - 1];
      var curr = world.Afterimages[i];
      if (!curr.IsBreach || !prev.IsBreach) continue;

      float dx = curr.X - prev.X;
      float dy = curr.Y - prev.Y;
      float distSq = (dx * dx) + (dy * dy);
      if (distSq is < 16f or > 16000f) continue;

      Color linkColor = RenderPalette.SandevistanSpectrum[curr.HueIndex % RenderPalette.SandevistanSpectrum.Length];
      float cx = ((prev.X + curr.X) * 0.5f) + (GameConfig.PlayerWidth * 0.5f);
      float cy = ((prev.Y + curr.Y) * 0.5f) + (GameConfig.PlayerHeight * 0.48f);
      float len = MathF.Sqrt(distSq) * 1.45f;
      float angle = MathF.Atan2(dy, dx) * 180f / MathF.PI;
      RenderPalette.DrawOpticalFlare(_flareTex, new Vector2(cx, cy), len, 12f, angle, RenderPalette.WithAlpha(linkColor, curr.Alpha * 0.30f));
    }
    Raylib.EndBlendMode();

    Raylib.SetShaderValue(_afterimageShader, _locTimeSec, clock, ShaderUniformDataType.Float);

    for (int i = 0; i < world.Afterimages.Count; i++)
    {
      var a = world.Afterimages[i];
      Color baseTint = a.IsBreach
          ? RenderPalette.SandevistanSpectrum[a.HueIndex % RenderPalette.SandevistanSpectrum.Length]
          : RenderPalette.CryoCyan;

      var (tex, frameCount, drawHeight) = resolveSprite(a.AnimState);
      int cellW = tex.Width / frameCount;
      int frameIdx = Math.Clamp(a.AnimFrame, 0, frameCount - 1);
      var dst = RenderPalette.ComputeCellBox(a.X, a.Y, GameConfig.PlayerWidth, GameConfig.PlayerHeight, cellW, tex.Height, drawHeight);

      Raylib.SetShaderValue(_afterimageShader, _locTexelSize, new Vector2(1f / tex.Width, 1f / tex.Height), ShaderUniformDataType.Vec2);

      Raylib.BeginBlendMode(BlendMode.Additive);
      Raylib.BeginShaderMode(_afterimageShader);
      Color ghostTint = RenderPalette.WithAlpha(baseTint, a.IsBreach ? a.Alpha * 0.85f : a.Alpha * 0.55f);
      RenderPalette.DrawSheetFrame(tex, frameIdx, frameCount, dst, facingRight: a.Facing > 0, ghostTint);
      Raylib.EndShaderMode();

      if (a.IsDash)
      {
        Vector2 dashCenter = new(a.X + (GameConfig.PlayerWidth * 0.5f), a.Y + (GameConfig.PlayerHeight * 0.48f));
        RenderPalette.DrawOpticalFlare(_flareTex, dashCenter, 82f, 10f, 0f, RenderPalette.WithAlpha(baseTint, a.Alpha * 0.55f));
      }

      Raylib.EndBlendMode();
    }
  }

  public void DrawKatanaSlashArc(PlayerState pl)
  {
    if (pl.CurrentSlashArc is not { } s) return;

    float t = 1f - Math.Clamp(pl.SlashTimer / GameConfig.SlashDuration, 0f, 1f);
    float cx = pl.Bounds.CenterX + (s.Facing * 8f);
    float cy = pl.Bounds.CenterY - 2f;

    // Sleek rapid monomolecular blade whip arc: glacial cryo cyan + ice-white plasma razor edge
    float headDeg = -104f + (t * 192f);
    float tailDeg = MathF.Max(-112f, headDeg - (102f * (1f - (t * 0.25f))));

    const int segments = 14;
    Raylib.BeginBlendMode(BlendMode.Additive);

    Vector2 tipPos = new(cx, cy);
    for (int i = 0; i < segments; i++)
    {
      float u0 = i / (float)segments;
      float u1 = (i + 1) / (float)segments;

      float thick0 = (MathF.Sin(u0 * MathF.PI) * 14f * (1f - (t * 0.25f))) + 1.5f;
      float thick1 = (MathF.Sin(u1 * MathF.PI) * 14f * (1f - (t * 0.25f))) + 1.5f;

      float a0 = ((tailDeg + (u0 * (headDeg - tailDeg))) * MathF.PI) / 180f;
      float a1 = ((tailDeg + (u1 * (headDeg - tailDeg))) * MathF.PI) / 180f;

      float radiusMid0 = 45f + (u0 * 9f);
      float radiusMid1 = 45f + (u1 * 9f);

      Vector2 dir0 = new(MathF.Cos(a0) * s.Facing, MathF.Sin(a0));
      Vector2 dir1 = new(MathF.Cos(a1) * s.Facing, MathF.Sin(a1));

      Vector2 outer0 = new(cx + (dir0.X * (radiusMid0 + thick0)), cy + (dir0.Y * (radiusMid0 + thick0)));
      Vector2 inner0 = new(cx + (dir0.X * (radiusMid0 - thick0 * 0.55f)), cy + (dir0.Y * (radiusMid0 - thick0 * 0.55f)));
      Vector2 outer1 = new(cx + (dir1.X * (radiusMid1 + thick1)), cy + (dir1.Y * (radiusMid1 + thick1)));
      Vector2 inner1 = new(cx + (dir1.X * (radiusMid1 - thick1 * 0.55f)), cy + (dir1.Y * (radiusMid1 - thick1 * 0.55f)));

      float segFade = u1 * (1f - (t * 0.35f));

      // Subtle atmospheric sapphire-blue ion trail
      RenderPalette.DrawSoftQuad(inner0, outer0, outer1, inner1, RenderPalette.WithAlpha(RenderPalette.SapphireBlue, 0.26f * segFade));

      // High-energy cryo-cyan blade edge
      Vector2 cyanIn0 = Vector2.Lerp(inner0, outer0, 0.52f);
      Vector2 cyanIn1 = Vector2.Lerp(inner1, outer1, 0.52f);
      RenderPalette.DrawSoftQuad(cyanIn0, outer0, outer1, cyanIn1, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.68f * segFade));

      // Razor white-hot monomolecular cutting filament
      Raylib.DrawLineEx(outer0, outer1, 2.4f * (0.4f + (u1 * 0.6f)), RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.94f * segFade));
      tipPos = outer1;
    }

    // Optical tip lens glint traveling along leading blade edge
    RenderPalette.DrawOpticalGlow(_glowTex, tipPos, 18f * (1f - (t * 0.45f)), RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.68f));

    Raylib.EndBlendMode();
  }

  public void DrawEnemyCombatTelemetry(GameWorld world, float clock)
  {
    float playerCx = world.Player.Bounds.CenterX;
    float playerCy = world.Player.Bounds.CenterY;

    Raylib.BeginBlendMode(BlendMode.Additive);
    foreach (var d in world.Drones)
    {
      if (!d.Alive || d.StunTimer > 0f) continue;

      if (d.Kind == EnemyKind.Gunship)
      {
        // Volumetric optical searchlight beam + emitter lens beneath VTOL gunship
        float sway = MathF.Sin((clock * 1.8f) + (d.PatrolMinX * 0.02f)) * 40f;
        float gx = d.Bounds.CenterX;
        float gy = d.Bounds.Bottom - 2f;
        Color beamColor = d.FireCooldown < 0.35f ? RenderPalette.SurgicalCrimson : RenderPalette.SapphireBlue;
        RenderPalette.DrawSoftQuad(
            new Vector2(gx - 7f, gy),
            new Vector2(gx + 7f, gy),
            new Vector2(gx + 52f + sway, gy + 150f),
            new Vector2(gx - 52f + sway, gy + 150f),
            RenderPalette.WithAlpha(beamColor, 0.095f));
        RenderPalette.DrawOpticalGlow(_glowTex, new Vector2(gx, gy), 14f, RenderPalette.WithAlpha(beamColor, 0.55f));
      }

      // Surgical red targeting laser sight right before firing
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
            1.1f + (charge * 1.0f),
            RenderPalette.WithAlpha(RenderPalette.SurgicalCrimson, 0.18f + (charge * 0.42f)));
      }

      // Directional optical muzzle flare blast
      if (d.MuzzleFlashTimer > 0f)
      {
        float mx = d.Bounds.CenterX + (d.Facing * (d.Width * 0.56f));
        float my = d.Kind == EnemyKind.Trooper ? d.Y + 18f : d.Bounds.CenterY + 6f;
        float mf = d.MuzzleFlashTimer / 0.12f;
        Vector2 muzzlePos = new(mx, my);

        RenderPalette.DrawOpticalFlare(_flareTex, new Vector2(mx + (d.Facing * 18f * mf), my), 64f * mf, 22f * mf, 0f, RenderPalette.WithAlpha(RenderPalette.SurgicalCrimson, 0.80f * mf));
        RenderPalette.DrawOpticalGlow(_glowTex, muzzlePos, 20f * mf, RenderPalette.WithAlpha(RenderPalette.TungstenGold, 0.82f * mf));
        RenderPalette.DrawOpticalGlow(_glowTex, muzzlePos, 8f * mf, RenderPalette.WithAlpha(RenderPalette.IceWhite, mf));
      }
    }
    Raylib.EndBlendMode();
  }

  public void DrawEnergyProjectiles(GameWorld world)
  {
    Raylib.BeginBlendMode(BlendMode.Additive);
    foreach (var p in world.Projectiles)
    {
      float angle = MathF.Atan2(p.Vy, p.Vx) * 180f / MathF.PI;
      Color coreColor = p.ReflectedByPlayer ? RenderPalette.CryoCyan : RenderPalette.SurgicalCrimson;
      Color midColor = p.ReflectedByPlayer ? RenderPalette.SapphireBlue : RenderPalette.TungstenGold;

      Vector2 head = new(p.X, p.Y);
      float len = p.ReflectedByPlayer ? 66f : 50f;

      // Optical directional flare lance + soft bloom aura + hot white filament
      RenderPalette.DrawOpticalFlare(_flareTex, head, len, 18f, angle, RenderPalette.WithAlpha(coreColor, 0.88f));
      RenderPalette.DrawOpticalFlare(_flareTex, head, len * 0.62f, 7f, angle, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.94f));
      RenderPalette.DrawOpticalGlow(_glowTex, head, 14f, RenderPalette.WithAlpha(midColor, 0.55f));
    }
    Raylib.EndBlendMode();
  }

  public void DrawAtmosphericAndCombatVfx()
  {
    // Soft drifting exhaust mist puffs rendered smoothly with Gaussian alpha sprite
    foreach (var w in _steam)
    {
      float t = w.Life / w.MaxLife;
      RenderPalette.DrawOpticalGlow(_glowTex, new Vector2(w.X, w.Y), w.Radius, RenderPalette.WithAlpha(new Color(140, 182, 205, 255), t * 0.14f));
    }

    Raylib.BeginBlendMode(BlendMode.Additive);

    foreach (var r in _rings)
    {
      float t = 1f - (r.Life / r.MaxLife);
      float radius = 14f + (r.MaxRadius * t);
      float fade = 1f - t;
      Raylib.DrawCircleLines((int)r.X, (int)r.Y, radius, RenderPalette.WithAlpha(r.Color, fade * 0.85f));
      Raylib.DrawCircleLines((int)r.X, (int)r.Y, radius * 0.78f, RenderPalette.WithAlpha(RenderPalette.IceWhite, fade * 0.65f));
    }

    foreach (var s in _sparks)
    {
      float fade = Math.Clamp(s.Life / s.MaxLife, 0f, 1f);
      Vector2 p0 = new(s.X, s.Y);
      Vector2 p1 = new(s.X - (s.Vx * 0.034f), s.Y - (s.Vy * 0.034f));
      Raylib.DrawLineEx(p0, p1, s.Size * 1.4f, RenderPalette.WithAlpha(s.Color, fade * 0.48f));
      Raylib.DrawLineEx(p0, p1, s.Size * 0.65f, RenderPalette.WithAlpha(RenderPalette.IceWhite, fade * 0.88f));
    }

    // Cinema anamorphic horizontal lens flare on successful parry
    if (_parryFlareTimer > 0f)
    {
      float f = _parryFlareTimer / 0.16f;
      RenderPalette.DrawOpticalFlare(_flareTex, _parryFlarePos, 280f * f, 26f * f, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.90f * f));
      RenderPalette.DrawOpticalFlare(_flareTex, _parryFlarePos, 175f * f, 10f * f, 0f, RenderPalette.WithAlpha(RenderPalette.IceWhite, f));
      RenderPalette.DrawOpticalGlow(_glowTex, _parryFlarePos, 48f * f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.65f * f));
    }

    Raylib.EndBlendMode();
  }

  public void DrawRain(bool slowMo)
  {
    float alpha = slowMo ? 0.34f : 0.19f;
    Color rainColor = RenderPalette.WithAlpha(new Color(175, 218, 240, 255), alpha);
    for (int i = 0; i < _rain.Length; i++)
    {
      var r = _rain[i];
      Raylib.DrawLineEx(new Vector2(r.X, r.Y), new Vector2(r.X - 3.2f, r.Y + r.Length), 1.0f, rainColor);
    }
  }

  private void SpawnSlashSparks(PlayerState pl)
  {
    float sx = pl.Bounds.CenterX + (pl.Facing * 36f);
    float sy = pl.Bounds.CenterY - 2f;
    for (int i = 0; i < 14; i++)
    {
      float spread = ((float)_rng.NextDouble() - 0.5f) * 2.0f;
      float spd = 190f + (float)_rng.NextDouble() * 230f;
      Color c = (i % 3 == 0) ? RenderPalette.IceWhite : RenderPalette.CryoCyan;
      _sparks.Add(new SparkParticle
      {
        X = sx,
        Y = sy + ((float)_rng.NextDouble() * 24f - 12f),
        Vx = pl.Facing * MathF.Cos(spread) * spd,
        Vy = MathF.Sin(spread) * spd,
        Life = 0.18f + (float)_rng.NextDouble() * 0.14f,
        MaxLife = 0.32f,
        Size = 2.0f,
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
      float life = 0.20f + (float)_rng.NextDouble() * 0.22f;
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
