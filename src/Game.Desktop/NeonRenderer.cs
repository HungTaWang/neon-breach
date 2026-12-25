using System.Numerics;
using System.Reflection;
using System.Text;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders the realistic cyberpunk warzone, embedded sprites, warfare FX, GLSL bloom, and HUD.</summary>
internal sealed class NeonRenderer : IDisposable
{
  private readonly record struct RainDrop(float X, float Y, float Speed, float Length);
  private sealed class SparkParticle
  {
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float Life;
    public float MaxLife;
    public Color Color;
  }

  private sealed class SkyTracer
  {
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float Life;
    public Color Color;
  }

  private readonly RainDrop[] _rain = new RainDrop[125];
  private readonly List<SparkParticle> _sparks = [];
  private readonly List<SkyTracer> _skyTracers = [];
  private readonly Random _rng = new(2077);

  private readonly Texture2D _backdropTex;
  private readonly Texture2D _runnerTex;
  private readonly Texture2D _runnerRunTex;
  private readonly Texture2D _runnerSlashTex;
  private readonly Texture2D _trooperTex;
  private readonly Texture2D _gunshipTex;
  private readonly Raylib_cs.Shader _bloomShader;
  private readonly int _locResolution;
  private readonly int _locBreachAmount;
  private readonly int _locTimeSec;

  private RenderTexture2D _sceneTarget;
  private int _targetW;
  private int _targetH;
  private float _clock;
  private float _skyFireTimer;

  public NeonRenderer()
  {
    _backdropTex = LoadEmbeddedTexture("backdrop_warzone.png");
    _runnerTex = LoadEmbeddedTexture("runner_cyberpunk.png");
    _runnerRunTex = LoadEmbeddedTexture("runner_run.png");
    _runnerSlashTex = LoadEmbeddedTexture("runner_slash.png");
    _trooperTex = LoadEmbeddedTexture("corp_trooper.png");
    _gunshipTex = LoadEmbeddedTexture("corp_gunship.png");

    string fragSrc = LoadEmbeddedText("bloom.fs");
    _bloomShader = Raylib.LoadShaderFromMemory(null, fragSrc);
    _locResolution = Raylib.GetShaderLocation(_bloomShader, "resolution");
    _locBreachAmount = Raylib.GetShaderLocation(_bloomShader, "breachAmount");
    _locTimeSec = Raylib.GetShaderLocation(_bloomShader, "timeSec");

    EnsureRenderTarget(Raylib.GetScreenWidth(), Raylib.GetScreenHeight());

    for (int i = 0; i < _rain.Length; i++)
    {
      _rain[i] = new RainDrop(
          (float)_rng.NextDouble() * 1450f,
          (float)_rng.NextDouble() * 800f,
          560f + (float)_rng.NextDouble() * 340f,
          14f + (float)_rng.NextDouble() * 18f);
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

    // Spawn sparks from combat events
    foreach (var evt in world.FrameEvents)
    {
      if (evt == GameEventType.Parry)
      {
        SpawnBurst(world.Player.Bounds.CenterX + (world.Player.Facing * 28f), world.Player.Bounds.CenterY, new Color(0, 245, 212, 255), 18, 340f);
      }
      else if (evt == GameEventType.EnemyDown)
      {
        foreach (var d in world.Drones)
        {
          if (!d.Alive && d.MuzzleFlashTimer >= 0f)
          {
            // Keep explosion local to nearest defeated unit or player slash area
          }
        }
        SpawnBurst(world.Player.Bounds.CenterX + (world.Player.Facing * 42f), world.Player.Bounds.CenterY, new Color(255, 160, 60, 255), 16, 280f);
      }
      else if (evt == GameEventType.PlayerHit)
      {
        SpawnBurst(world.Player.Bounds.CenterX, world.Player.Bounds.CenterY, new Color(255, 42, 109, 255), 14, 240f);
      }
    }

    for (int i = _sparks.Count - 1; i >= 0; i--)
    {
      var s = _sparks[i];
      s.X += s.Vx * effectDt;
      s.Y += s.Vy * effectDt;
      s.Vy += 480f * effectDt;
      s.Life -= effectDt;
      if (s.Life <= 0f) _sparks.RemoveAt(i);
    }

    // Background corporate aerial firefight tracers between gunships
    _skyFireTimer -= effectDt;
    if (_skyFireTimer <= 0f)
    {
      _skyFireTimer = 0.14f + (float)_rng.NextDouble() * 0.25f;
      bool fromLeft = _rng.Next(2) == 0;
      float startX = fromLeft ? 180f + (float)_rng.NextDouble() * 280f : 860f + (float)_rng.NextDouble() * 280f;
      float startY = 85f + (float)_rng.NextDouble() * 140f;
      float speedX = (fromLeft ? 1f : -1f) * (620f + (float)_rng.NextDouble() * 260f);
      float speedY = 40f + (float)_rng.NextDouble() * 90f;
      _skyTracers.Add(new SkyTracer
      {
        X = startX,
        Y = startY,
        Vx = speedX,
        Vy = speedY,
        Life = 0.55f,
        Color = fromLeft ? new Color(255, 58, 98, 235) : new Color(0, 230, 255, 235),
      });
    }

    for (int i = _skyTracers.Count - 1; i >= 0; i--)
    {
      var t = _skyTracers[i];
      t.X += t.Vx * effectDt;
      t.Y += t.Vy * effectDt;
      t.Life -= effectDt;
      if (t.Life <= 0f) _skyTracers.RemoveAt(i);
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

    // 1. Render world scene into HDR/Bloom render target
    Raylib.BeginTextureMode(_sceneTarget);
    Raylib.ClearBackground(new Color(8, 10, 20, 255));

    DrawWarzoneBackdrop(camX, screenW, screenH);
    DrawSkyFirefight(camX, screenW, screenH);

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
    DrawSparks();
    DrawBreachTargeting(world);
    Raylib.EndMode2D();

    DrawRain(world.Player.BreachActive);
    Raylib.EndTextureMode();

    // 2. Composite scene through GLSL bloom & breach scanline shader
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
      Raylib.DrawText("BREACH TIME // 0.20x", (screenW / 2) - 115, 22, 20, new Color(0, 245, 212, 245));
    }

    DrawHud(world, save, screenW, screenH);
    Raylib.EndDrawing();
  }

  private void DrawWarzoneBackdrop(float camX, int screenW, int screenH)
  {
    // Tile-scroll wide realistic warzone skyline with dark contrast tint so sprites stay crisp
    float parallaxX = -(camX * 0.07f);
    float aspect = _backdropTex.Width / (float)_backdropTex.Height;
    float drawH = screenH;
    float drawW = Math.Max(screenW * 1.15f, drawH * aspect);
    float offsetX = parallaxX % drawW;

    for (float x = offsetX - drawW; x < screenW + drawW; x += drawW)
    {
      var src = new Rectangle(0f, 0f, _backdropTex.Width, _backdropTex.Height);
      var dst = new Rectangle(x, 0f, drawW, drawH);
      Raylib.DrawTexturePro(_backdropTex, src, dst, Vector2.Zero, 0f, new Color(185, 195, 215, 255));
    }

    Raylib.DrawRectangleGradientV(0, 0, screenW, screenH, new Color(6, 10, 20, 75), new Color(10, 8, 22, 145));
  }

  private void DrawSkyFirefight(float camX, int screenW, int screenH)
  {
    // Sweeping corporate VTOL searchlights
    float sweep = MathF.Sin(_clock * 1.35f) * 140f;
    float gunshipAX = 260f - (camX * 0.14f);
    float gunshipBX = 980f - (camX * 0.16f);

    DrawSearchlight(gunshipAX, 92f, gunshipAX + 95f + sweep, screenH * 0.72f, new Color(120, 215, 255, 28));
    DrawSearchlight(gunshipBX, 118f, gunshipBX - 110f - sweep, screenH * 0.75f, new Color(255, 65, 110, 24));

    // Gunship silhouettes in distant sky
    DrawFlippedSprite(_gunshipTex, new Rectangle(gunshipAX, 70f, 94f, 46f), facingRight: true, new Color(150, 165, 185, 200));
    DrawFlippedSprite(_gunshipTex, new Rectangle(gunshipBX, 96f, 88f, 42f), facingRight: false, new Color(150, 165, 185, 200));

    // Distant aerial tracer fire
    foreach (var t in _skyTracers)
    {
      float sx = t.X - (camX * 0.15f);
      float tailX = sx - (t.Vx * 0.045f);
      float tailY = t.Y - (t.Vy * 0.045f);
      Raylib.DrawLineEx(new Vector2(tailX, tailY), new Vector2(sx, t.Y), 2.5f, t.Color);
    }

    // Elevated distant crimson highway loop shimmer
    float highwayY = screenH - 96f;
    Raylib.DrawRectangle(0, (int)highwayY, screenW, 4, new Color(255, 42, 109, 110));
    float streakOffset = (-camX * 0.35f) % 210f;
    for (float x = streakOffset - 210f; x < screenW + 210f; x += 210f)
    {
      Raylib.DrawRectangle((int)x, (int)highwayY - 2, 54, 3, new Color(255, 110, 160, 180));
    }
  }

  private static void DrawSearchlight(float ox, float oy, float tx, float ty, Color c)
  {
    Raylib.DrawTriangle(new Vector2(ox, oy), new Vector2(tx - 85f, ty), new Vector2(tx + 85f, ty), c);
  }

  private void DrawPlatforms(GameWorld world)
  {
    foreach (var p in world.Platforms)
    {
      if (p.Kind == PlatformKind.MagRail)
      {
        // Glowing crimson high-speed Mag-Rail beam with structural truss beneath
        Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, (int)p.Height, new Color(34, 14, 28, 245));
        Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, 5, new Color(255, 42, 109, 255));
        Raylib.DrawRectangle((int)p.X, (int)p.Y + 8, (int)p.Width, 3, new Color(255, 120, 155, 165));

        float pulseX = p.X + ((_clock * 260f) % Math.Max(40f, p.Width));
        Raylib.DrawRectangle((int)pulseX, (int)p.Y + 1, 36, 4, new Color(255, 220, 235, 240));
        continue;
      }

      // Detailed dark steel/concrete rooftop architecture with recessed panels & hazard edges
      Color body = p.Kind == PlatformKind.ExtractionPad ? new Color(14, 28, 36, 250) : new Color(18, 22, 34, 250);
      Color trim = p.Kind == PlatformKind.ExtractionPad ? new Color(0, 245, 212, 255) : new Color(56, 189, 248, 220);

      Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, (int)p.Height, body);
      Raylib.DrawRectangle((int)p.X, (int)p.Y + 6, (int)p.Width, 12, new Color(28, 34, 52, 255));

      // Wet rooftop reflection sheen & hazard bevels
      Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, 4, trim);
      for (float px = p.X + 20f; px < p.X + p.Width - 28f; px += 64f)
      {
        Raylib.DrawRectangleLines((int)px, (int)p.Y + 26, 42, 36, new Color(46, 58, 86, 130));
        Raylib.DrawRectangle((int)px + 8, (int)p.Y + 34, 26, 5, new Color(trim.R, trim.G, trim.B, (byte)55));
      }

      // Industrial pipes / cables along building facade
      Raylib.DrawRectangle((int)p.X + 8, (int)p.Y + 22, 5, (int)Math.Min(120f, p.Height - 24f), new Color(40, 48, 68, 200));

      if (p.Kind == PlatformKind.ExtractionPad)
      {
        float pulse = 0.5f + (0.5f * MathF.Sin(_clock * 5f));
        byte beamAlpha = (byte)(38 + (int)(pulse * 55f));
        Raylib.DrawRectangle((int)p.X + 70, (int)p.Y - 190, 180, 190, new Color((byte)0, (byte)245, (byte)212, beamAlpha));
        Raylib.DrawText("EXTRACTION ZONE", (int)p.X + 54, (int)p.Y - 30, 18, new Color(0, 245, 212, 255));
      }
    }
  }

  private void DrawSigns(GameWorld world)
  {
    foreach (var sign in world.Signs)
    {
      var r = sign.Bounds;
      var accent = ParseHex(sign.AccentHex);
      if (sign.Overloaded)
      {
        Raylib.DrawRectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(20, 22, 30, 210));
        Raylib.DrawRectangleLines((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(80, 88, 108, 150));
        if (sign.FlashTimer > 0f)
        {
          float radius = GameConfig.OverloadExplosionRadius * (1f - (sign.FlashTimer * 1.4f));
          Raylib.DrawCircle((int)r.CenterX, (int)r.CenterY, radius * 0.25f, new Color(255, 220, 130, 160));
          Raylib.DrawCircleLines((int)r.CenterX, (int)r.CenterY, radius, new Color(255, 209, 102, 240));
        }
      }
      else
      {
        Raylib.DrawRectangle((int)r.X - 4, (int)r.Y - 4, (int)r.Width + 8, (int)r.Height + 8, new Color(accent.R, accent.G, accent.B, (byte)45));
        Raylib.DrawRectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(10, 14, 28, 240));
        Raylib.DrawRectangleLines((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, accent);
        Raylib.DrawText(sign.Label, (int)r.X + 12, (int)r.Y + 14, 18, accent);
      }
    }
  }

  private void DrawAfterimages(GameWorld world)
  {
    foreach (var a in world.Afterimages)
    {
      byte alpha = (byte)Math.Clamp(a.Alpha * 145f, 0f, 255f);
      var tint = a.IsDash ? new Color((byte)0, (byte)245, (byte)212, alpha) : new Color((byte)56, (byte)189, (byte)248, alpha);
      int cellW = _runnerRunTex.Width / PlayerAnimator.RunFrameCount;
      var dst = ComputeCellBox(a.X, a.Y, GameConfig.PlayerWidth, GameConfig.PlayerHeight, cellW, _runnerRunTex.Height, targetDrawHeight: 68f);
      DrawSheetFrame(_runnerRunTex, 3, PlayerAnimator.RunFrameCount, dst, facingRight: a.Facing > 0, tint);
    }
  }

  private void DrawEnemies(GameWorld world)
  {
    foreach (var d in world.Drones)
    {
      if (!d.Alive) continue;

      Color tint = d.StunTimer > 0f ? new Color(255, 220, 110, 255) : Color.White;

      if (d.Kind == EnemyKind.Trooper)
      {
        // Grounded Corporate Security Exoskeleton Trooper
        var dst = ComputeSpriteBox(d.X, d.Y, d.Width, d.Height, _trooperTex, targetDrawHeight: 66f);
        // Base sprite faces LEFT; flip horizontally when Facing > 0
        DrawFlippedSprite(_trooperTex, dst, facingRight: d.Facing < 0, tint);
      }
      else
      {
        // Hovering Armored Corporate Gunship with thruster glow
        float hoverOffset = MathF.Sin((_clock * 4.5f) + d.X) * 3.5f;
        var dst = new Rectangle(d.X - 6f, d.Y - 4f + hoverOffset, d.Width + 12f, d.Height + 10f);
        DrawFlippedSprite(_gunshipTex, dst, facingRight: d.Facing < 0, tint);

        // Downward thruster plasma flare
        Raylib.DrawCircle((int)d.Bounds.CenterX, (int)(d.Bounds.Bottom + hoverOffset), 5f, new Color(255, 95, 65, 160));
      }

      if (d.MuzzleFlashTimer > 0f)
      {
        float mx = d.Bounds.CenterX + (d.Facing * (d.Width * 0.56f));
        float my = d.Kind == EnemyKind.Trooper ? d.Y + 19f : d.Bounds.CenterY + 6f;
        Raylib.DrawCircle((int)mx, (int)my, 12f, new Color(255, 160, 80, 190));
        Raylib.DrawCircle((int)mx, (int)my, 6f, Color.White);
      }

      if (d.StunTimer > 0f)
      {
        Raylib.DrawText("STUNNED", (int)d.X - 4, (int)d.Y - 18, 12, new Color(255, 209, 102, 255));
      }
    }
  }

  private static void DrawProjectiles(GameWorld world)
  {
    foreach (var p in world.Projectiles)
    {
      Color core = p.ReflectedByPlayer ? new Color(0, 245, 212, 255) : new Color(255, 42, 109, 255);
      Vector2 head = new(p.X, p.Y);
      Vector2 tail = new(p.X - (p.Vx * 0.045f), p.Y - (p.Vy * 0.045f));
      Raylib.DrawLineEx(tail, head, 4.5f, new Color(core.R, core.G, core.B, (byte)150));
      Raylib.DrawCircle((int)p.X, (int)p.Y, 5f, core);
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

    var anim = PlayerAnimator.Evaluate(pl, world.ElapsedSeconds);
    Texture2D tex = anim.State switch
    {
      PlayerAnimState.Slash => _runnerSlashTex,
      PlayerAnimState.Run or PlayerAnimState.Jump or PlayerAnimState.Fall or PlayerAnimState.Dash => _runnerRunTex,
      _ => _runnerTex,
    };

    int cellW = tex.Width / anim.FrameCount;
    float drawHeight = anim.State == PlayerAnimState.Slash ? 74f : 68f;
    var dst = ComputeCellBox(pl.X, pl.Y, GameConfig.PlayerWidth, GameConfig.PlayerHeight, cellW, tex.Height, drawHeight);
    DrawSheetFrame(tex, anim.FrameIndex, anim.FrameCount, dst, facingRight: pl.Facing > 0, Color.White);
  }

  private void DrawSparks()
  {
    foreach (var s in _sparks)
    {
      byte a = (byte)Math.Clamp((s.Life / s.MaxLife) * 255f, 0f, 255f);
      Raylib.DrawLineEx(
          new Vector2(s.X, s.Y),
          new Vector2(s.X - (s.Vx * 0.025f), s.Y - (s.Vy * 0.025f)),
          2f,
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
      Raylib.DrawRectangleLines((int)r.X - 6, (int)r.Y - 6, (int)r.Width + 12, (int)r.Height + 12, new Color(255, 209, 102, 255));
      Raylib.DrawText("[1] SHORT CIRCUIT (2 RAM)", (int)r.X - 24, (int)r.Y - 26, 14, new Color(255, 209, 102, 255));
    }

    var targetSign = world.FindNearestHackableSign();
    if (targetSign is not null)
    {
      var r = targetSign.Bounds;
      Raylib.DrawRectangleLines((int)r.X - 6, (int)r.Y - 6, (int)r.Width + 12, (int)r.Height + 12, new Color(255, 209, 102, 255));
      Raylib.DrawText("[2] OVERLOAD EMP (3 RAM)", (int)r.X - 10, (int)r.Y - 22, 14, new Color(255, 209, 102, 255));
    }
  }

  private void DrawRain(bool slowMo)
  {
    int alpha = slowMo ? 115 : 70;
    var rainColor = new Color(125, 211, 252, alpha);
    foreach (var r in _rain)
    {
      Raylib.DrawLine((int)r.X, (int)r.Y, (int)(r.X - 3f), (int)(r.Y + r.Length), rainColor);
    }
  }

  private static void DrawHud(GameWorld world, SaveData save, int w, int h)
  {
    Raylib.DrawRectangle(18, 18, 336, 98, new Color(8, 12, 24, 210));
    Raylib.DrawRectangleLines(18, 18, 336, 98, new Color(0, 245, 212, 160));

    Raylib.DrawText("HP", 32, 30, 16, Color.White);
    for (int i = 0; i < 3; i++)
    {
      Color c = i < world.Player.Health ? new Color(255, 42, 109, 255) : new Color(50, 56, 72, 255);
      Raylib.DrawRectangle(78 + (i * 28), 30, 22, 14, c);
    }

    Raylib.DrawText("RAM", 32, 56, 16, Color.White);
    int filledRam = (int)MathF.Floor(world.Player.Ram);
    for (int i = 0; i < (int)GameConfig.MaxRam; i++)
    {
      Color c = i < filledRam ? new Color(0, 245, 212, 255) : new Color(42, 52, 70, 255);
      Raylib.DrawRectangle(78 + (i * 28), 56, 22, 14, c);
    }

    Raylib.DrawText($"TIME {world.ElapsedSeconds:F2}s   SCORE {world.Score}   PARRY {world.Parries}", 32, 85, 15, new Color(190, 206, 226, 255));

    if (save.BestTimeSeconds is { } best)
    {
      Raylib.DrawText($"BEST {best:F2}s ({save.BestRank})", w - 210, 24, 16, new Color(255, 209, 102, 240));
    }

    Raylib.DrawText(
        "A/D Move  |  Space Jump/Double/Wall  |  Shift Dash  |  J/LMB Slash & Parry  |  E/RMB Breach Time  |  1/2 Hack  |  F11 Fullscreen  |  R Restart",
        22,
        h - 28,
        14,
        new Color(195, 208, 226, 220));

    if (world.Status != RunStatus.Playing)
    {
      Raylib.DrawRectangle(0, 0, w, h, new Color(6, 8, 16, 185));
      bool won = world.Status == RunStatus.Victory;
      string headline = won ? $"SECTOR CLEARED  —  RANK {world.ComputeRank()}" : "CONNECTION SEVERED";
      Color accent = won ? new Color(0, 245, 212, 255) : new Color(255, 42, 109, 255);
      Raylib.DrawText(headline, (w / 2) - 210, (h / 2) - 48, 34, accent);
      Raylib.DrawText(
          $"Time: {world.ElapsedSeconds:F2}s   Score: {world.Score}   Parries: {world.Parries}   Hacks: {world.Hacks}",
          (w / 2) - 235,
          h / 2,
          20,
          Color.White);
      Raylib.DrawText("Press [R] to run again", (w / 2) - 115, (h / 2) + 42, 20, new Color(255, 209, 102, 255));
    }
  }

  private void SpawnBurst(float x, float y, Color color, int count, float speed)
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
    Raylib.UnloadTexture(_gunshipTex);
  }
}
