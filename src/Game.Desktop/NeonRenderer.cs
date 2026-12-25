using System.Numerics;
using System.Reflection;
using System.Text;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders the cyberpunk neon city, embedded multi-frame sprites, chromatic VFX, GLSL bloom, and HUD.</summary>
internal sealed class NeonRenderer : IDisposable
{
  private readonly record struct RainDrop(float X, float Y, float Speed, float Length);
  private readonly record struct ParallaxTower(float X, float Width, float Height, float Parallax, Color NeonAccent, string? HoloLabel);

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

  private readonly RainDrop[] _rain = new RainDrop[115];
  private readonly ParallaxTower[] _bgTowers;
  private readonly List<SparkParticle> _sparks = [];
  private readonly List<ShockwaveRing> _rings = [];
  private readonly Random _rng = new(2077);

  private readonly Texture2D _backdropTex;
  private readonly Texture2D _runnerTex;
  private readonly Texture2D _runnerRunTex;
  private readonly Texture2D _runnerSlashTex;
  private readonly Texture2D _trooperTex;
  private readonly Texture2D _trooperWalkTex;
  private readonly Texture2D _gunshipTex;
  private readonly Raylib_cs.Shader _bloomShader;
  private readonly int _locResolution;
  private readonly int _locBreachAmount;
  private readonly int _locTimeSec;

  private RenderTexture2D _sceneTarget;
  private int _targetW;
  private int _targetH;
  private float _clock;
  private float _runDustTimer;

  private static readonly Color NeonCyan = new(0, 245, 212, 255);
  private static readonly Color NeonMagenta = new(255, 42, 157, 255);
  private static readonly Color NeonViolet = new(168, 85, 247, 255);
  private static readonly Color NeonAmber = new(255, 209, 102, 255);

  private static readonly Color[] SandevistanPalette =
  [
    new(0, 245, 212, 255),   // Neon Cyan
    new(56, 189, 248, 255),  // Cyber Blue
    new(139, 92, 246, 255),  // Electric Violet
    new(255, 42, 157, 255),  // Hot Magenta
    new(255, 94, 58, 255),   // Neon Coral
    new(255, 209, 102, 255), // Cyber Amber
    new(132, 255, 77, 255),  // Acid Lime
    new(0, 255, 170, 255),   // Plasma Mint
  ];

  public NeonRenderer()
  {
    _backdropTex = LoadEmbeddedTexture("backdrop_warzone.png");
    _runnerTex = LoadEmbeddedTexture("runner_cyberpunk.png");
    _runnerRunTex = LoadEmbeddedTexture("runner_run.png");
    _runnerSlashTex = LoadEmbeddedTexture("runner_slash.png");
    _trooperTex = LoadEmbeddedTexture("corp_trooper.png");
    _trooperWalkTex = LoadEmbeddedTexture("corp_trooper_walk.png");
    _gunshipTex = LoadEmbeddedTexture("corp_gunship.png");

    string fragSrc = LoadEmbeddedText("bloom.fs");
    _bloomShader = Raylib.LoadShaderFromMemory(null, fragSrc);
    _locResolution = Raylib.GetShaderLocation(_bloomShader, "resolution");
    _locBreachAmount = Raylib.GetShaderLocation(_bloomShader, "breachAmount");
    _locTimeSec = Raylib.GetShaderLocation(_bloomShader, "timeSec");

    EnsureRenderTarget(Raylib.GetScreenWidth(), Raylib.GetScreenHeight());

    string?[] holoNames = ["BAX VISION", null, "ROSE BAR", "HOTEL", null, "SKETCH", "CYBERNET", null];
    Color[] accents = [NeonCyan, NeonMagenta, NeonViolet, NeonAmber];
    _bgTowers = new ParallaxTower[16];
    for (int i = 0; i < _bgTowers.Length; i++)
    {
      _bgTowers[i] = new ParallaxTower(
          X: (i * 175f) - 120f,
          Width: 82f + ((i * 31) % 68),
          Height: 220f + ((i * 67) % 260),
          Parallax: (i % 2 == 0) ? 0.16f : 0.28f,
          NeonAccent: accents[i % accents.Length],
          HoloLabel: holoNames[i % holoNames.Length]);
    }

    for (int i = 0; i < _rain.Length; i++)
    {
      _rain[i] = new RainDrop(
          (float)_rng.NextDouble() * 1450f,
          (float)_rng.NextDouble() * 800f,
          560f + (float)_rng.NextDouble() * 340f,
          12f + (float)_rng.NextDouble() * 16f);
    }
  }

  public void UpdateEffects(float dt, GameWorld world)
  {
    _clock += dt;
    float effectDt = dt * (world.Player.BreachActive ? 0.35f : 1f);

    for (int i = 0; i < _rain.Length; i++)
    {
      var r = _rain[i];
      float nx = r.X - (r.Speed * 0.16f * effectDt);
      float ny = r.Y + (r.Speed * effectDt);
      if (ny > 820f)
      {
        ny = -20f;
        nx = (float)_rng.NextDouble() * 1500f;
      }
      _rain[i] = r with { X = nx, Y = ny };
    }

    var pl = world.Player;

    // Emit cyberpunk footstep & dash neon sparks
    if ((pl.Grounded && MathF.Abs(pl.Vx) > 65f) || pl.IsDashing || pl.WallContactDir != 0)
    {
      _runDustTimer -= effectDt;
      if (_runDustTimer <= 0f)
      {
        _runDustTimer = pl.IsDashing ? 0.018f : 0.055f;
        Color sparkColor = pl.IsDashing
            ? (_rng.Next(2) == 0 ? NeonCyan : NeonMagenta)
            : (_rng.Next(3) == 0 ? NeonMagenta : NeonCyan);

        _sparks.Add(new SparkParticle
        {
          X = pl.Bounds.CenterX - (pl.Facing * 8f),
          Y = pl.IsDashing ? pl.Bounds.CenterY + ((float)_rng.NextDouble() * 20f - 10f) : pl.Bounds.Bottom - 3f,
          Vx = (-pl.Facing * (80f + (float)_rng.NextDouble() * 140f)),
          Vy = -(25f + (float)_rng.NextDouble() * 75f),
          Life = 0.22f,
          MaxLife = 0.22f,
          Size = pl.IsDashing ? 3.2f : 2.0f,
          Color = sparkColor,
        });
      }
    }

    // Combat & movement burst events
    foreach (var evt in world.FrameEvents)
    {
      switch (evt)
      {
        case GameEventType.Jump:
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.Bottom, NeonCyan, 10, 190f, 2.2f);
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.Bottom, NeonMagenta, 6, 150f, 2.0f);
          break;
        case GameEventType.Dash:
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.CenterY, NeonCyan, 12, 260f, 2.6f);
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.CenterY, NeonMagenta, 10, 220f, 2.4f);
          break;
        case GameEventType.Slash:
          SpawnBurst(pl.Bounds.CenterX + (pl.Facing * 34f), pl.Bounds.CenterY - 4f, NeonCyan, 10, 240f, 2.5f);
          SpawnBurst(pl.Bounds.CenterX + (pl.Facing * 30f), pl.Bounds.CenterY, NeonMagenta, 7, 210f, 2.2f);
          break;
        case GameEventType.Parry:
          float px = pl.Bounds.CenterX + (pl.Facing * 30f);
          float py = pl.Bounds.CenterY;
          SpawnBurst(px, py, NeonCyan, 20, 380f, 3.0f);
          SpawnBurst(px, py, NeonMagenta, 14, 320f, 2.8f);
          _rings.Add(new ShockwaveRing { X = px, Y = py, MaxRadius = 96f, Life = 0.26f, MaxLife = 0.26f, Color = NeonCyan });
          _rings.Add(new ShockwaveRing { X = px, Y = py, MaxRadius = 72f, Life = 0.22f, MaxLife = 0.22f, Color = NeonMagenta });
          break;
        case GameEventType.EnemyDown:
          float ex = pl.Bounds.CenterX + (pl.Facing * 44f);
          float ey = pl.Bounds.CenterY;
          SpawnBurst(ex, ey, NeonAmber, 16, 300f, 2.8f);
          SpawnBurst(ex, ey, NeonMagenta, 12, 250f, 2.5f);
          _rings.Add(new ShockwaveRing { X = ex, Y = ey, MaxRadius = 78f, Life = 0.24f, MaxLife = 0.24f, Color = NeonMagenta });
          break;
        case GameEventType.PlayerHit:
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.CenterY, NeonMagenta, 18, 260f, 2.6f);
          break;
      }
    }

    for (int i = _sparks.Count - 1; i >= 0; i--)
    {
      var s = _sparks[i];
      s.X += s.Vx * effectDt;
      s.Y += s.Vy * effectDt;
      s.Vy += 460f * effectDt;
      s.Life -= effectDt;
      if (s.Life <= 0f) _sparks.RemoveAt(i);
    }

    for (int i = _rings.Count - 1; i >= 0; i--)
    {
      var r = _rings[i];
      r.Life -= effectDt;
      if (r.Life <= 0f) _rings.RemoveAt(i);
    }
  }

  public void Render(GameWorld world, SaveData save, int screenW, int screenH)
  {
    EnsureRenderTarget(screenW, screenH);

    float camX = Math.Clamp(world.Player.X - (screenW * 0.36f), -40f, 2260f);
    float camY = Math.Clamp(world.Player.Y - (screenH * 0.56f), -120f, 90f);

    float shakeX = 0f;
    float shakeY = 0f;
    if (world.CameraShakeTimer > 0f)
    {
      shakeX = (float)((_rng.NextDouble() * 2.0) - 1.0) * 6.5f;
      shakeY = (float)((_rng.NextDouble() * 2.0) - 1.0) * 6.5f;
    }

    // 1. Render world scene into offscreen target
    Raylib.BeginTextureMode(_sceneTarget);
    Raylib.ClearBackground(new Color(10, 6, 26, 255));

    DrawWarzoneBackdrop(camX, screenW, screenH);
    DrawCyberpunkSkyline(camX, screenW, screenH);

    var camera = new Camera2D
    {
      Offset = new Vector2(shakeX, shakeY),
      Target = new Vector2(camX, camY),
      Rotation = 0f,
      Zoom = 1f,
    };

    Raylib.BeginMode2D(camera);
    DrawPlatforms(world);
    DrawSigns(world);
    DrawAfterimages(world);
    DrawEnemies(world);
    DrawProjectiles(world);
    DrawPlayer(world);
    DrawShockwaves();
    DrawSparks();
    DrawBreachTargeting(world);
    Raylib.EndMode2D();

    DrawRain(world.Player.BreachActive);
    Raylib.EndTextureMode();

    // 2. Composite through HDR bloom & breach scanlines
    Raylib.BeginDrawing();
    Raylib.ClearBackground(Color.Black);

    Raylib.SetShaderValue(_bloomShader, _locResolution, new Vector2(screenW, screenH), ShaderUniformDataType.Vec2);
    Raylib.SetShaderValue(_bloomShader, _locBreachAmount, world.Player.BreachActive ? 1.0f : 0.0f, ShaderUniformDataType.Float);
    Raylib.SetShaderValue(_bloomShader, _locTimeSec, _clock, ShaderUniformDataType.Float);

    Raylib.BeginShaderMode(_bloomShader);
    var srcRect = new Rectangle(0f, 0f, _sceneTarget.Texture.Width, -_sceneTarget.Texture.Height);
    var dstRect = new Rectangle(0f, 0f, screenW, screenH);
    Raylib.DrawTexturePro(_sceneTarget.Texture, srcRect, dstRect, Vector2.Zero, 0f, Color.White);
    Raylib.EndShaderMode();

    if (world.Player.BreachActive)
    {
      Raylib.DrawText("BREACH TIME // 0.20x", (screenW / 2) - 115, 22, 20, NeonCyan);
    }

    DrawHud(world, save, screenW, screenH);
    Raylib.EndDrawing();
  }

  private void DrawWarzoneBackdrop(float camX, int screenW, int screenH)
  {
    float parallaxX = -(camX * 0.06f);
    float aspect = _backdropTex.Width / (float)_backdropTex.Height;
    float drawH = screenH;
    float drawW = Math.Max(screenW * 1.15f, drawH * aspect);
    float offsetX = parallaxX % drawW;

    for (float x = offsetX - drawW; x < screenW + drawW; x += drawW)
    {
      var src = new Rectangle(0f, 0f, _backdropTex.Width, _backdropTex.Height);
      var dst = new Rectangle(x, 0f, drawW, drawH);
      // Cool neon-indigo tint blends the detailed skyline cleanly with cyan & magenta light washes
      Raylib.DrawTexturePro(_backdropTex, src, dst, Vector2.Zero, 0f, new Color(138, 152, 228, 255));
    }

    // Rich 4-corner cyberpunk neon wash: deep violet -> magenta sky, cyan mist near streets
    Raylib.DrawRectangleGradientEx(
        new Rectangle(0f, 0f, screenW, screenH),
        new Color(48, 14, 92, 105),
        new Color(0, 140, 185, 95),
        new Color(145, 22, 120, 110),
        new Color(175, 24, 130, 95));
  }

  private void DrawCyberpunkSkyline(float camX, int screenW, int screenH)
  {
    foreach (var t in _bgTowers)
    {
      float sx = t.X - (camX * t.Parallax);
      if (sx + t.Width < -40f || sx > screenW + 80f) continue;

      float sy = screenH - t.Height;
      Raylib.DrawRectangle((int)sx, (int)sy, (int)t.Width, (int)t.Height, new Color(14, 14, 34, 215));

      // Vertical neon architectural edge strip
      Raylib.DrawRectangle((int)sx + 3, (int)sy + 6, 3, (int)t.Height - 20, new Color(t.NeonAccent.R, t.NeonAccent.G, t.NeonAccent.B, (byte)155));
      Raylib.DrawRectangle((int)(sx + t.Width - 6), (int)sy + 14, 2, (int)t.Height - 40, new Color(t.NeonAccent.R, t.NeonAccent.G, t.NeonAccent.B, (byte)95));

      // Lit cyber window matrices
      for (float wy = sy + 24f; wy < screenH - 40f; wy += 22f)
      {
        for (float wx = sx + 14f; wx < sx + t.Width - 14f; wx += 14f)
        {
          if (((int)(wx + wy) % 4) == 0)
          {
            Raylib.DrawRectangle((int)wx, (int)wy, 6, 8, new Color(t.NeonAccent.R, t.NeonAccent.G, t.NeonAccent.B, (byte)70));
          }
        }
      }

      if (t.HoloLabel is not null)
      {
        Raylib.DrawRectangle((int)sx + 8, (int)sy + 12, (int)t.Width - 16, 22, new Color(t.NeonAccent.R, t.NeonAccent.G, t.NeonAccent.B, (byte)36));
        Raylib.DrawRectangleLines((int)sx + 8, (int)sy + 12, (int)t.Width - 16, 22, new Color(t.NeonAccent.R, t.NeonAccent.G, t.NeonAccent.B, (byte)165));
        Raylib.DrawText(t.HoloLabel, (int)sx + 12, (int)sy + 17, 11, t.NeonAccent);
      }
    }

    // Elevated glowing crimson-magenta Mag-Rail highway ribbon in lower skyline
    float highwayY = screenH - 96f;
    Raylib.DrawRectangle(0, (int)highwayY - 4, screenW, 12, new Color(255, 42, 157, 32));
    Raylib.DrawRectangle(0, (int)highwayY, screenW, 4, new Color(255, 42, 157, 175));
    float streakOffset = (-camX * 0.35f) % 200f;
    for (float x = streakOffset - 200f; x < screenW + 200f; x += 200f)
    {
      Raylib.DrawRectangle((int)x, (int)highwayY - 2, 54, 3, new Color(0, 245, 212, 210));
    }
  }

  private void DrawPlatforms(GameWorld world)
  {
    foreach (var p in world.Platforms)
    {
      if (p.Kind == PlatformKind.MagRail)
      {
        // Vibrant neon crimson/magenta high-speed Mag-Rail beam + cyan energy core pulses
        Raylib.DrawRectangle((int)p.X, (int)p.Y - 3, (int)p.Width, (int)p.Height + 6, new Color(255, 42, 157, 28));
        Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, (int)p.Height, new Color(36, 12, 42, 245));
        Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, 5, NeonMagenta);
        Raylib.DrawRectangle((int)p.X, (int)p.Y + 9, (int)p.Width, 3, new Color(0, 245, 212, 180));

        float pulseX = p.X + ((_clock * 290f) % Math.Max(40f, p.Width));
        Raylib.DrawRectangle((int)pulseX, (int)p.Y + 1, 42, 4, new Color(255, 230, 250, 245));
        continue;
      }

      bool isGoal = p.Kind == PlatformKind.ExtractionPad;
      Color body = isGoal ? new Color(14, 24, 42, 250) : new Color(18, 18, 38, 250);
      Color topTrim = isGoal ? NeonCyan : new Color(0, 235, 245, 240);
      Color subTrim = isGoal ? NeonAmber : NeonMagenta;

      Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, (int)p.Height, body);
      Raylib.DrawRectangle((int)p.X, (int)p.Y + 6, (int)p.Width, 12, new Color(30, 24, 58, 255));

      // Wet neon rooftop ledge + secondary magenta circuit strip
      Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, 4, topTrim);
      Raylib.DrawRectangle((int)p.X + 6, (int)p.Y + 19, (int)p.Width - 12, 2, new Color(subTrim.R, subTrim.G, subTrim.B, (byte)135));

      for (float px = p.X + 20f; px < p.X + p.Width - 28f; px += 64f)
      {
        Raylib.DrawRectangleLines((int)px, (int)p.Y + 28, 42, 36, new Color(92, 64, 148, 120));
        Raylib.DrawRectangle((int)px + 8, (int)p.Y + 36, 26, 5, new Color(subTrim.R, subTrim.G, subTrim.B, (byte)90));
      }

      Raylib.DrawRectangle((int)p.X + 8, (int)p.Y + 24, 5, (int)Math.Min(120f, p.Height - 26f), new Color(0, 245, 212, 95));

      if (isGoal)
      {
        float pulse = 0.5f + (0.5f * MathF.Sin(_clock * 5f));
        byte beamAlpha = (byte)(45 + (int)(pulse * 60f));
        Raylib.DrawRectangle((int)p.X + 70, (int)p.Y - 200, 180, 200, new Color((byte)0, (byte)245, (byte)212, beamAlpha));
        Raylib.DrawRectangleLines((int)p.X + 70, (int)p.Y - 200, 180, 200, new Color((byte)255, (byte)42, (byte)157, (byte)140));
        Raylib.DrawText("EXTRACTION ZONE", (int)p.X + 54, (int)p.Y - 30, 18, NeonCyan);
      }
    }
  }

  private static void DrawSigns(GameWorld world)
  {
    foreach (var sign in world.Signs)
    {
      var r = sign.Bounds;
      var accent = ParseHex(sign.AccentHex);
      if (sign.Overloaded)
      {
        Raylib.DrawRectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(20, 22, 34, 210));
        Raylib.DrawRectangleLines((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(80, 88, 108, 150));
        if (sign.FlashTimer > 0f)
        {
          float radius = GameConfig.OverloadExplosionRadius * (1f - (sign.FlashTimer * 1.4f));
          Raylib.DrawCircle((int)r.CenterX, (int)r.CenterY, radius * 0.25f, new Color(255, 220, 130, 180));
          Raylib.DrawCircleLines((int)r.CenterX, (int)r.CenterY, radius, NeonAmber);
        }
      }
      else
      {
        Raylib.DrawRectangle((int)r.X - 6, (int)r.Y - 6, (int)r.Width + 12, (int)r.Height + 12, new Color(accent.R, accent.G, accent.B, (byte)60));
        Raylib.DrawRectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(12, 10, 32, 240));
        Raylib.DrawRectangleLines((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, accent);
        Raylib.DrawText(sign.Label, (int)r.X + 12, (int)r.Y + 14, 18, accent);
      }
    }
  }

  private void DrawAfterimages(GameWorld world)
  {
    for (int i = 0; i < world.Afterimages.Count; i++)
    {
      var a = world.Afterimages[i];
      Color baseTint = a.IsBreach
          ? SandevistanPalette[a.HueIndex % SandevistanPalette.Length]
          : ((i % 2 == 0) ? NeonCyan : NeonMagenta);

      byte alpha = (byte)Math.Clamp(a.Alpha * (a.IsBreach ? 190f : 165f), 0f, 255f);
      var tint = new Color(baseTint.R, baseTint.G, baseTint.B, alpha);

      var (tex, frameCount, drawHeight) = ResolvePlayerSprite(a.AnimState);
      int cellW = tex.Width / frameCount;
      int frameIdx = Math.Clamp(a.AnimFrame, 0, frameCount - 1);
      var dst = ComputeCellBox(a.X, a.Y, GameConfig.PlayerWidth, GameConfig.PlayerHeight, cellW, tex.Height, drawHeight);

      DrawSheetFrame(tex, frameIdx, frameCount, dst, facingRight: a.Facing > 0, tint);

      if (a.IsBreach)
      {
        byte glowAlpha = (byte)Math.Clamp(a.Alpha * 135f, 0f, 255f);
        var glowTint = new Color(baseTint.R, baseTint.G, baseTint.B, glowAlpha);
        Raylib.BeginBlendMode(BlendMode.Additive);
        DrawSheetFrame(tex, frameIdx, frameCount, dst, facingRight: a.Facing > 0, glowTint);
        Raylib.EndBlendMode();
      }

      if (a.IsDash)
      {
        float yMid = a.Y + (GameConfig.PlayerHeight * 0.45f);
        Raylib.DrawLineEx(new Vector2(a.X - (a.Facing * 28f), yMid), new Vector2(a.X + (a.Facing * 18f), yMid), 2.5f, tint);
      }
    }
  }

  private void DrawEnemies(GameWorld world)
  {
    foreach (var d in world.Drones)
    {
      if (!d.Alive) continue;

      Color tint = d.StunTimer > 0f ? new Color(255, 220, 110, 255) : Color.White;

      float hoverOffset = d.Kind == EnemyKind.Gunship
          ? MathF.Sin((_clock * 4.5f) + (d.PatrolMinX * 0.015f)) * 3.5f
          : 0f;

      if (d.Kind == EnemyKind.Trooper)
      {
        var anim = EnemyAnimator.Evaluate(d, world.ElapsedSeconds);
        Texture2D tex = anim.State == EnemyAnimState.Walk ? _trooperWalkTex : _trooperTex;
        int cellW = tex.Width / anim.FrameCount;
        var dst = ComputeCellBox(d.X, d.Y, d.Width, d.Height, cellW, tex.Height, targetDrawHeight: 66f);
        DrawSheetFrame(tex, anim.FrameIndex, anim.FrameCount, dst, facingRight: d.Facing < 0, tint);
      }
      else
      {
        var dst = new Rectangle(d.X - 6f, d.Y - 4f + hoverOffset, d.Width + 12f, d.Height + 10f);
        DrawFlippedSprite(_gunshipTex, dst, facingRight: d.Facing < 0, tint);
        Raylib.DrawCircleV(
            new System.Numerics.Vector2(d.Bounds.CenterX, d.Bounds.Bottom + hoverOffset),
            6f,
            new Color(255, 70, 130, 175));
      }

      if (d.MuzzleFlashTimer > 0f)
      {
        float mx = d.Bounds.CenterX + (d.Facing * (d.Width * 0.56f));
        float my = d.Kind == EnemyKind.Trooper ? d.Y + 19f : d.Bounds.CenterY + 6f + hoverOffset;
        var muzzlePos = new System.Numerics.Vector2(mx, my);
        Raylib.DrawCircleV(muzzlePos, 13f, new Color(255, 90, 150, 195));
        Raylib.DrawCircleV(muzzlePos, 6f, Color.White);
      }

      if (d.StunTimer > 0f)
      {
        Raylib.DrawText("STUNNED", (int)d.X - 4, (int)d.Y - 18, 12, NeonAmber);
      }
    }
  }

  private static void DrawProjectiles(GameWorld world)
  {
    foreach (var p in world.Projectiles)
    {
      Color core = p.ReflectedByPlayer ? NeonCyan : NeonMagenta;
      Vector2 head = new(p.X, p.Y);
      Vector2 tail = new(p.X - (p.Vx * 0.055f), p.Y - (p.Vy * 0.055f));
      Raylib.DrawLineEx(tail, head, 5.5f, new Color(core.R, core.G, core.B, (byte)165));
      Raylib.DrawCircle((int)p.X, (int)p.Y, 5.5f, core);
      Raylib.DrawCircle((int)p.X, (int)p.Y, 2.5f, Color.White);
    }
  }

  private void DrawPlayer(GameWorld world)
  {
    var pl = world.Player;
    if (pl.InvulnerableTimer > 0f && ((int)(pl.InvulnerableTimer * 24f) % 2) == 0 && !pl.IsDashing)
    {
      return;
    }

    var anim = PlayerAnimator.Evaluate(pl, world.PlayerAnimTime);
    var (tex, _, drawHeight) = ResolvePlayerSprite(anim.State);

    int cellW = tex.Width / anim.FrameCount;
    var dst = ComputeCellBox(pl.X, pl.Y, GameConfig.PlayerWidth, GameConfig.PlayerHeight, cellW, tex.Height, drawHeight);

    // Subtle cyan neon outline rim when dashing
    if (pl.IsDashing)
    {
      DrawSheetFrame(tex, anim.FrameIndex, anim.FrameCount, new Rectangle(dst.X - 3f, dst.Y, dst.Width, dst.Height), facingRight: pl.Facing > 0, new Color(255, 42, 157, 170));
      DrawSheetFrame(tex, anim.FrameIndex, anim.FrameCount, new Rectangle(dst.X + 3f, dst.Y, dst.Width, dst.Height), facingRight: pl.Facing > 0, new Color(0, 245, 212, 190));
    }

    DrawSheetFrame(tex, anim.FrameIndex, anim.FrameCount, dst, facingRight: pl.Facing > 0, Color.White);

    // Layered dual-tone cyberpunk katana slash energy crescent (Cyan + Magenta + White-hot core)
    if (pl.CurrentSlashArc is { } s)
    {
      float cx = s.Facing > 0 ? pl.Bounds.Right - 2f : pl.Bounds.Left + 2f;
      float cy = pl.Bounds.CenterY - 2f;
      float startAngle = s.Facing > 0 ? -78f : 102f;
      float endAngle = s.Facing > 0 ? 78f : 258f;

      Raylib.DrawRing(new Vector2(cx, cy), 26f, 64f, startAngle, endAngle, 20, new Color(255, 42, 157, 120));
      Raylib.DrawRing(new Vector2(cx, cy), 32f, 56f, startAngle + 6f, endAngle - 6f, 20, new Color(0, 245, 212, 185));
      Raylib.DrawRingLines(new Vector2(cx, cy), 42f, 60f, startAngle + 10f, endAngle - 10f, 20, new Color(235, 255, 255, 245));
    }
  }

  private (Texture2D Texture, int FrameCount, float DrawHeight) ResolvePlayerSprite(PlayerAnimState state) =>
      state switch
      {
        PlayerAnimState.Slash => (_runnerSlashTex, PlayerAnimator.SlashFrameCount, 74f),
        PlayerAnimState.Idle or PlayerAnimState.WallSlide => (_runnerTex, 1, 68f),
        _ => (_runnerRunTex, PlayerAnimator.RunFrameCount, 68f),
      };

  private void DrawShockwaves()
  {
    foreach (var r in _rings)
    {
      float t = 1f - (r.Life / r.MaxLife);
      float radius = 14f + (r.MaxRadius * t);
      byte alpha = (byte)Math.Clamp((1f - t) * 235f, 0f, 255f);
      Raylib.DrawCircleLines((int)r.X, (int)r.Y, radius, new Color(r.Color.R, r.Color.G, r.Color.B, alpha));
      Raylib.DrawCircleLines((int)r.X, (int)r.Y, radius * 0.78f, new Color(255, 255, 255, (int)(alpha * 0.75f)));
    }
  }

  private void DrawSparks()
  {
    foreach (var s in _sparks)
    {
      byte a = (byte)Math.Clamp((s.Life / s.MaxLife) * 255f, 0f, 255f);
      Raylib.DrawLineEx(
          new Vector2(s.X, s.Y),
          new Vector2(s.X - (s.Vx * 0.032f), s.Y - (s.Vy * 0.032f)),
          s.Size,
          new Color(s.Color.R, s.Color.G, s.Color.B, a));
    }
  }

  private static void DrawBreachTargeting(GameWorld world)
  {
    if (!world.Player.BreachActive) return;

    var targetDrone = world.FindNearestHackableDrone();
    if (targetDrone is not null)
    {
      var r = targetDrone.Bounds;
      Raylib.DrawRectangleLines((int)r.X - 6, (int)r.Y - 6, (int)r.Width + 12, (int)r.Height + 12, NeonAmber);
      Raylib.DrawText("[1] SHORT CIRCUIT (2 RAM)", (int)r.X - 24, (int)r.Y - 26, 14, NeonAmber);
    }

    var targetSign = world.FindNearestHackableSign();
    if (targetSign is not null)
    {
      var r = targetSign.Bounds;
      Raylib.DrawRectangleLines((int)r.X - 6, (int)r.Y - 6, (int)r.Width + 12, (int)r.Height + 12, NeonAmber);
      Raylib.DrawText("[2] OVERLOAD EMP (3 RAM)", (int)r.X - 10, (int)r.Y - 22, 14, NeonAmber);
    }
  }

  private void DrawRain(bool slowMo)
  {
    int alpha = slowMo ? 105 : 65;
    for (int i = 0; i < _rain.Length; i++)
    {
      var r = _rain[i];
      Color rainColor = (i % 4 == 0)
          ? new Color(255, 110, 196, (int)(alpha * 0.75f))
          : new Color(90, 225, 255, alpha);
      Raylib.DrawLine((int)r.X, (int)r.Y, (int)(r.X - 3f), (int)(r.Y + r.Length), rainColor);
    }
  }

  private static void DrawHud(GameWorld world, SaveData save, int w, int h)
  {
    Raylib.DrawRectangle(18, 18, 336, 98, new Color(10, 8, 28, 215));
    Raylib.DrawRectangleLines(18, 18, 336, 98, new Color(0, 245, 212, 180));

    Raylib.DrawText("HP", 32, 30, 16, Color.White);
    for (int i = 0; i < 3; i++)
    {
      Color c = i < world.Player.Health ? NeonMagenta : new Color(50, 52, 74, 255);
      Raylib.DrawRectangle(78 + (i * 28), 30, 22, 14, c);
    }

    Raylib.DrawText("RAM", 32, 56, 16, Color.White);
    int filledRam = (int)MathF.Floor(world.Player.Ram);
    for (int i = 0; i < (int)GameConfig.MaxRam; i++)
    {
      Color c = i < filledRam ? NeonCyan : new Color(42, 46, 72, 255);
      Raylib.DrawRectangle(78 + (i * 28), 56, 22, 14, c);
    }

    Raylib.DrawText($"TIME {world.ElapsedSeconds:F2}s   SCORE {world.Score}   PARRY {world.Parries}", 32, 85, 15, new Color(195, 210, 232, 255));

    if (save.BestTimeSeconds is { } best)
    {
      Raylib.DrawText($"BEST {best:F2}s ({save.BestRank})", w - 210, 24, 16, NeonAmber);
    }

    Raylib.DrawText(
        "A/D Move  |  Space Jump/Double/Wall  |  Shift Dash  |  J/LMB Slash & Parry  |  E/RMB Breach Time  |  1/2 Hack  |  F11 Fullscreen  |  R Restart",
        22,
        h - 28,
        14,
        new Color(200, 212, 234, 225));

    if (world.Status != RunStatus.Playing)
    {
      Raylib.DrawRectangle(0, 0, w, h, new Color(8, 6, 20, 185));
      bool won = world.Status == RunStatus.Victory;
      string headline = won ? $"SECTOR CLEARED  —  RANK {world.ComputeRank()}" : "CONNECTION SEVERED";
      Color accent = won ? NeonCyan : NeonMagenta;
      Raylib.DrawText(headline, (w / 2) - 210, (h / 2) - 48, 34, accent);
      Raylib.DrawText(
          $"Time: {world.ElapsedSeconds:F2}s   Score: {world.Score}   Parries: {world.Parries}   Hacks: {world.Hacks}",
          (w / 2) - 235,
          h / 2,
          20,
          Color.White);
      Raylib.DrawText("Press [R] to run again", (w / 2) - 115, (h / 2) + 42, 20, NeonAmber);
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

  private void EnsureRenderTarget(int w, int h)
  {
    int safeW = Math.Max(320, w);
    int safeH = Math.Max(240, h);
    if (safeW == _targetW && safeH == _targetH) return;

    if (_targetW > 0) Raylib.UnloadRenderTexture(_sceneTarget);
    _sceneTarget = Raylib.LoadRenderTexture(safeW, safeH);
    _targetW = safeW;
    _targetH = safeH;
  }

  private static Rectangle ComputeCellBox(
      float hitboxX,
      float hitboxY,
      float hitboxW,
      float hitboxH,
      int cellW,
      int cellH,
      float targetDrawHeight)
  {
    float aspect = cellW / (float)cellH;
    float drawW = targetDrawHeight * aspect;
    float drawX = hitboxX + (hitboxW * 0.5f) - (drawW * 0.5f);
    float drawY = hitboxY + hitboxH - targetDrawHeight;
    return new Rectangle(drawX, drawY, drawW, targetDrawHeight);
  }

  private static Rectangle ComputeSpriteBox(
      float hitboxX,
      float hitboxY,
      float hitboxW,
      float hitboxH,
      Texture2D tex,
      float targetDrawHeight) =>
      ComputeCellBox(hitboxX, hitboxY, hitboxW, hitboxH, tex.Width, tex.Height, targetDrawHeight);

  private static void DrawSheetFrame(
      Texture2D tex,
      int frameIndex,
      int frameCount,
      Rectangle dst,
      bool facingRight,
      Color tint)
  {
    float cellW = tex.Width / (float)frameCount;
    float srcX = frameIndex * cellW;
    float srcW = facingRight ? cellW : -cellW;
    var src = new Rectangle(srcX, 0f, srcW, tex.Height);
    Raylib.DrawTexturePro(tex, src, dst, Vector2.Zero, 0f, tint);
  }

  private static void DrawFlippedSprite(Texture2D tex, Rectangle dst, bool facingRight, Color tint) =>
      DrawSheetFrame(tex, 0, 1, dst, facingRight, tint);

  private static Texture2D LoadEmbeddedTexture(string fileName)
  {
    byte[] bytes = LoadEmbeddedBytes(fileName);
    var img = Raylib.LoadImageFromMemory(".png", bytes);
    var tex = Raylib.LoadTextureFromImage(img);
    Raylib.SetTextureFilter(tex, TextureFilter.Bilinear);
    Raylib.UnloadImage(img);
    return tex;
  }

  private static string LoadEmbeddedText(string fileName) =>
      Encoding.UTF8.GetString(LoadEmbeddedBytes(fileName));

  private static byte[] LoadEmbeddedBytes(string fileName)
  {
    var asm = Assembly.GetExecutingAssembly();
    string? resourceName = asm.GetManifestResourceNames()
        .FirstOrDefault(n => n.EndsWith($".{fileName}", StringComparison.OrdinalIgnoreCase));
    if (resourceName is null)
    {
      throw new InvalidOperationException($"Missing embedded asset: {fileName}");
    }

    using var stream = asm.GetManifestResourceStream(resourceName)!;
    using var ms = new MemoryStream();
    stream.CopyTo(ms);
    return ms.ToArray();
  }

  private static Color ParseHex(string hex)
  {
    string clean = hex.TrimStart('#');
    byte r = Convert.ToByte(clean[..2], 16);
    byte g = Convert.ToByte(clean[2..4], 16);
    byte b = Convert.ToByte(clean[4..6], 16);
    return new Color(r, g, b, (byte)255);
  }

  public void Dispose()
  {
    if (_targetW > 0) Raylib.UnloadRenderTexture(_sceneTarget);
    Raylib.UnloadShader(_bloomShader);
    Raylib.UnloadTexture(_backdropTex);
    Raylib.UnloadTexture(_runnerTex);
    Raylib.UnloadTexture(_runnerRunTex);
    Raylib.UnloadTexture(_runnerSlashTex);
    Raylib.UnloadTexture(_trooperTex);
    Raylib.UnloadTexture(_trooperWalkTex);
    Raylib.UnloadTexture(_gunshipTex);
  }
}
