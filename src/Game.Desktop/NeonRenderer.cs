using System.Numerics;
using System.Reflection;
using System.Text;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Orchestrates the High-Tech Low-Life cyberpunk scene, HDR bloom pipeline, entity rendering, and sleek HUD.</summary>
internal sealed class NeonRenderer : IDisposable
{
  private readonly Random _rng = new(2077);

  private readonly Texture2D _backdropTex;
  private readonly Texture2D _facadeTex;
  private readonly Texture2D _rooftopTrimTex;
  private readonly Texture2D _magrailTex;
  private readonly Texture2D _glowTex;
  private readonly Texture2D _flareTex;
  private readonly Texture2D _runnerTex;
  private readonly Texture2D _runnerRunTex;
  private readonly Texture2D _runnerSlashTex;
  private readonly Texture2D _trooperTex;
  private readonly Texture2D _trooperWalkTex;
  private readonly Texture2D _bladerTex;
  private readonly Texture2D _bladerWalkTex;
  private readonly Texture2D _gunshipTex;

  private readonly Raylib_cs.Shader _bloomShader;
  private readonly int _locResolution;
  private readonly int _locBreachAmount;
  private readonly int _locNeuralHeat;
  private readonly int _locTimeSec;

  private readonly CityBackdropRenderer _backdrop = new();
  private readonly VfxRenderer _vfx;

  private readonly List<SceneLightZone> _lightZones = new(24);
  private readonly List<Vector2> _steamVents = new(8);

  private RenderTexture2D _sceneTarget;
  private int _targetW;
  private int _targetH;
  private float _clock;

  public NeonRenderer()
  {
    _backdropTex = LoadEmbeddedTexture("bg_megacorp_skyline.png");
    _facadeTex = LoadEmbeddedTexture("facade_curtainwall.png");
    _rooftopTrimTex = LoadEmbeddedTexture("rooftop_trim.png");
    _magrailTex = LoadEmbeddedTexture("magrail_deck.png");
    _glowTex = LoadEmbeddedTexture("vfx_glow.png");
    _flareTex = LoadEmbeddedTexture("vfx_flare.png");
    _runnerTex = LoadEmbeddedTexture("runner_cyberpunk.png");
    _runnerRunTex = LoadEmbeddedTexture("runner_run.png");
    _runnerSlashTex = LoadEmbeddedTexture("runner_slash.png");
    _trooperTex = LoadEmbeddedTexture("corp_trooper.png");
    _trooperWalkTex = LoadEmbeddedTexture("corp_trooper_walk.png");
    _bladerTex = LoadEmbeddedTexture("corp_blader.png");
    _bladerWalkTex = LoadEmbeddedTexture("corp_blader_walk.png");
    _gunshipTex = LoadEmbeddedTexture("corp_gunship.png");

    _bloomShader = Raylib.LoadShaderFromMemory(null, LoadEmbeddedText("bloom.fs"));
    _locResolution = Raylib.GetShaderLocation(_bloomShader, "resolution");
    _locBreachAmount = Raylib.GetShaderLocation(_bloomShader, "breachAmount");
    _locNeuralHeat = Raylib.GetShaderLocation(_bloomShader, "neuralHeat");
    _locTimeSec = Raylib.GetShaderLocation(_bloomShader, "timeSec");

    _vfx = new VfxRenderer(LoadEmbeddedText("afterimage.fs"), LoadEmbeddedText("slash.fs"), _glowTex, _flareTex);

    EnsureRenderTarget(Raylib.GetScreenWidth(), Raylib.GetScreenHeight());
  }

  public void UpdateEffects(float dt, GameWorld world)
  {
    _clock += dt;
    int sw = Math.Max(320, Raylib.GetScreenWidth());
    int sh = Math.Max(240, Raylib.GetScreenHeight());
    (float camX, float camY) = ComputeCameraTarget(world, sw, sh);
    _vfx.Update(dt, world, _steamVents, camX, camY, sw, sh);
  }

  public static Rectangle GetStartButtonBounds(int screenW, int screenH) =>
      new((screenW * 0.5f) - 125f, (screenH * 0.5f) - 52f, 250f, 52f);

  public static Rectangle GetPauseResumeBounds(int screenW, int screenH) =>
      new((screenW * 0.5f) - 125f, (screenH * 0.5f) - 34f, 250f, 48f);

  public static Rectangle GetPauseRestartBounds(int screenW, int screenH) =>
      new((screenW * 0.5f) - 125f, (screenH * 0.5f) + 28f, 250f, 48f);

  public void Render(
      GameWorld world,
      SaveData save,
      int screenW,
      int screenH,
      bool showTitleCover = false,
      bool isPaused = false)
  {
    EnsureRenderTarget(screenW, screenH);

    (float camX, float camY) = ComputeCameraTarget(world, screenW, screenH);

    float shakeAmp = world.CameraShakeTimer > 0f ? 6.5f : 0f;
    if (world.Player.IsNeuralHeatActive)
    {
      shakeAmp = MathF.Max(shakeAmp, world.Player.NeuralHeatIntensity * (2.8f + (world.Player.NeuralHeatTier * 1.7f)));
    }

    float shakeX = 0f;
    float shakeY = 0f;
    if (shakeAmp > 0f)
    {
      shakeX = (float)((_rng.NextDouble() * 2.0) - 1.0) * shakeAmp;
      shakeY = (float)((_rng.NextDouble() * 2.0) - 1.0) * shakeAmp;
    }

    // 1. Render scene into offscreen HDR target
    Raylib.BeginTextureMode(_sceneTarget);
    Raylib.ClearBackground(new Color(5, 10, 18, 255));

    // L0-L2: Matching megacity panorama, volumetric searchlights, distant hover traffic
    _backdrop.Draw(_backdropTex, _glowTex, camX, camY, screenW, screenH, _clock, world.Player.BreachActive);

    var camera = new Camera2D
    {
      Offset = new Vector2(shakeX, shakeY),
      Target = new Vector2(camX, camY),
      Rotation = 0f,
      Zoom = 1f,
    };

    Raylib.BeginMode2D(camera);
    // L4-L5: Skyscraper curtain walls (with varied UV/mirror) and Cyan platform edge guides
    CityArchitectureRenderer.DrawPlatformsAndFacades(world, _clock, _facadeTex, _rooftopTrimTex, _magrailTex, _glowTex, _flareTex, _lightZones, _steamVents);
    // L6: Low-Life rooftop background props (after platforms/edges, before actors)
    CityArchitectureRenderer.DrawLowLifeRooftopProps(world, _clock, _glowTex, _steamVents);
    // L6.5: Clipped vertically flipped puddle reflections
    CityArchitectureRenderer.DrawWetRooftopReflections(world, _clock, _flareTex, _glowTex, ResolvePlayerSprite);
    // L7: Flickering corporate signs & facade EMP nodes
    CityArchitectureRenderer.DrawCorporateSignageAndNodes(world, _clock, _glowTex, _flareTex, _lightZones);
    // L8: Sandevistan ghosts, enemy telemetry, enemies, and player + persistent katana glow
    _vfx.DrawSandevistanAfterimages(world, _clock, ResolvePlayerSprite);
    _vfx.DrawEnemyCombatTelemetry(world, _clock);
    DrawEnemies(world);
    DrawPlayer(world);
    // L9: Energy lances, rain splashes, steam, shockwaves, sparks
    _vfx.DrawEnergyProjectiles(world);
    _vfx.DrawAtmosphericAndCombatVfx();
    DrawBreachTargeting(world);
    Raylib.EndMode2D();

    // L10: Screen-space rain streaks tinted via World-to-Screen light zone mapping
    _vfx.DrawRain(world.Player.BreachActive, _lightZones, camX, camY, shakeX, shakeY);
    Raylib.EndTextureMode();

    // 2. Composite through controlled HDR bloom & Breach overdrive post-processing
    Raylib.BeginDrawing();
    Raylib.ClearBackground(Color.Black);

    float heatRatio = world.Player.IsNeuralHeatActive
        ? Math.Clamp(world.Player.NeuralHeatIntensity * (0.45f + (world.Player.NeuralHeatTier * 0.18f)), 0f, 1f)
        : 0f;
    Raylib.SetShaderValue(_bloomShader, _locResolution, new Vector2(screenW, screenH), ShaderUniformDataType.Vec2);
    Raylib.SetShaderValue(_bloomShader, _locBreachAmount, world.Player.BreachActive ? 1.0f : 0.0f, ShaderUniformDataType.Float);
    Raylib.SetShaderValue(_bloomShader, _locNeuralHeat, heatRatio, ShaderUniformDataType.Float);
    Raylib.SetShaderValue(_bloomShader, _locTimeSec, _clock, ShaderUniformDataType.Float);

    Raylib.BeginShaderMode(_bloomShader);
    var srcRect = new Rectangle(0f, 0f, _sceneTarget.Texture.Width, -_sceneTarget.Texture.Height);
    var dstRect = new Rectangle(shakeX * 0.45f, shakeY * 0.45f, screenW, screenH);
    Raylib.DrawTexturePro(_sceneTarget.Texture, srcRect, dstRect, Vector2.Zero, 0f, Color.White);
    Raylib.EndShaderMode();

    if (world.Player.BreachActive)
    {
      Raylib.DrawRectangle((screenW / 2) - 135, 16, 270, 26, new Color(6, 14, 24, 210));
      Raylib.DrawRectangleLines((screenW / 2) - 135, 16, 270, 26, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.78f));
      Raylib.DrawText("SANDEVISTAN // 0.20x", (screenW / 2) - 96, 21, 16, RenderPalette.CryoCyan);
    }

    if (showTitleCover)
    {
      DrawTitleCover(screenW, screenH, _clock);
    }
    else
    {
      DrawHud(world, save, screenW, screenH);
      if (isPaused)
      {
        DrawPauseOverlay(screenW, screenH, _clock);
      }
    }
    Raylib.EndDrawing();
  }

  private void DrawEnemies(GameWorld world)
  {
    foreach (var d in world.Drones)
    {
      if (!d.Alive) continue;

      Color tint = d.HitFlashTimer > 0f
          ? new Color(255, 190, 210, 255)
          : (d.StunTimer > 0f ? new Color(255, 220, 128, 255) : Color.White);

      if (d.Kind == EnemyKind.Trooper || d.Kind == EnemyKind.Blader)
      {
        var anim = EnemyAnimator.Evaluate(d, world.ElapsedSeconds);
        bool isBlader = d.Kind == EnemyKind.Blader;
        Texture2D tex = isBlader
            ? (anim.State == EnemyAnimState.Walk ? _bladerWalkTex : _bladerTex)
            : (anim.State == EnemyAnimState.Walk ? _trooperWalkTex : _trooperTex);
        int cellW = tex.Width / anim.FrameCount;
        var dst = RenderPalette.ComputeCellBox(d.X, d.Y, d.Width, d.Height, cellW, tex.Height, targetDrawHeight: 66f);

        if (isBlader && anim.State == EnemyAnimState.Slash)
        {
          dst.X += d.Facing * 6f;
        }
        else if (isBlader && anim.State == EnemyAnimState.Windup)
        {
          dst.X -= d.Facing * 3f;
        }

        RenderPalette.DrawSheetFrame(tex, anim.FrameIndex, anim.FrameCount, dst, facingRight: d.Facing < 0, tint);
      }
      else
      {
        float hoverOffset = MathF.Sin((_clock * 4.5f) + (d.PatrolMinX * 0.015f)) * 3.5f;
        var dst = new Rectangle(d.X - 6f, d.Y - 4f + hoverOffset, d.Width + 12f, d.Height + 10f);
        RenderPalette.DrawSheetFrame(_gunshipTex, 0, 1, dst, facingRight: d.Facing < 0, tint);

        Raylib.BeginBlendMode(BlendMode.Additive);
        RenderPalette.DrawOpticalGlow(_glowTex, new Vector2(d.Bounds.CenterX, d.Bounds.Bottom + hoverOffset), 14f, RenderPalette.WithAlpha(RenderPalette.SapphireBlue, 0.55f));
        Raylib.EndBlendMode();
      }

      // Identical-width flat crimson health bar above every enemy (melee Bladers carry 4 segments vs ranged 2)
      const int barW = 38;
      const int barH = 2;
      int barX = (int)(d.Bounds.CenterX - (barW * 0.5f));
      int barY = (int)(d.Y - 10f);
      float hpRatio = Math.Clamp(d.Health / (float)Math.Max(1, d.MaxHealth), 0f, 1f);
      int fillW = (int)MathF.Round(barW * hpRatio);
      Color fillColor = RenderPalette.SurgicalCrimson;

      Raylib.DrawRectangle(barX - 1, barY - 1, barW + 2, barH + 2, new Color(8, 12, 20, 225));
      Raylib.DrawRectangle(barX, barY, barW, barH, new Color(28, 34, 46, 230));
      if (fillW > 0)
      {
        Raylib.DrawRectangle(barX, barY, fillW, barH, fillColor);
      }

      for (int seg = 1; seg < d.MaxHealth; seg++)
      {
        int sx = barX + ((barW * seg) / d.MaxHealth);
        Raylib.DrawLine(sx, barY, sx, barY + barH, new Color(8, 12, 20, 235));
      }

      if (d.StunTimer > 0f)
      {
        Raylib.DrawText("DISRUPTED", (int)d.X - 10, (int)d.Y - 27, 12, RenderPalette.CyberGold);
      }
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
    var dst = RenderPalette.ComputeCellBox(pl.X, pl.Y, GameConfig.PlayerWidth, GameConfig.PlayerHeight, cellW, tex.Height, drawHeight);

    if (pl.IsDashing)
    {
      RenderPalette.DrawSheetFrame(tex, anim.FrameIndex, anim.FrameCount, new Rectangle(dst.X - 3f, dst.Y, dst.Width, dst.Height), facingRight: pl.Facing > 0, RenderPalette.WithAlpha(RenderPalette.SapphireBlue, 0.65f));
      RenderPalette.DrawSheetFrame(tex, anim.FrameIndex, anim.FrameCount, new Rectangle(dst.X + 3f, dst.Y, dst.Width, dst.Height), facingRight: pl.Facing > 0, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.72f));
    }

    RenderPalette.DrawSheetFrame(tex, anim.FrameIndex, anim.FrameCount, dst, facingRight: pl.Facing > 0, Color.White);
    _vfx.DrawKatanaGlowAndSlash(pl, anim.State, anim.FrameIndex, dst, _clock, _lightZones);
  }

  private (Texture2D Texture, int FrameCount, float DrawHeight) ResolvePlayerSprite(PlayerAnimState state) =>
      state switch
      {
        PlayerAnimState.Slash => (_runnerSlashTex, PlayerAnimator.SlashFrameCount, 87.5f),
        PlayerAnimState.Idle or PlayerAnimState.WallSlide => (_runnerTex, 1, 80.5f),
        _ => (_runnerRunTex, PlayerAnimator.RunFrameCount, 80.5f),
      };

  private static void DrawBreachTargeting(GameWorld world)
  {
    if (!world.Player.BreachActive) return;

    const float scanRadius = 340f;
    const float scanRadiusSq = scanRadius * scanRadius;
    float px = world.Player.Bounds.CenterX;
    float py = world.Player.Bounds.CenterY;
    var targetDrone = world.FindNearestHackableDrone();

    foreach (var d in world.Drones)
    {
      if (!d.Alive) continue;
      float dx = d.Bounds.CenterX - px;
      float dy = d.Bounds.CenterY - py;
      if ((dx * dx) + (dy * dy) > scanRadiusSq) continue;

      var r = d.Bounds;
      if (d == targetDrone)
      {
        Raylib.DrawRectangleLines((int)r.X - 6, (int)r.Y - 6, (int)r.Width + 12, (int)r.Height + 12, RenderPalette.CyberGold);
        Raylib.DrawText("[1] SHORT CIRCUIT (2 RAM)", (int)r.X - 24, (int)r.Y - 26, 13, RenderPalette.CyberGold);
      }
      else
      {
        Raylib.DrawRectangleLines((int)r.X - 5, (int)r.Y - 5, (int)r.Width + 10, (int)r.Height + 10, RenderPalette.SurgicalCrimson);
      }
    }

    foreach (var p in world.Projectiles)
    {
      if (!p.Active || p.ReflectedByPlayer) continue;
      float dx = p.X - px;
      float dy = p.Y - py;
      if ((dx * dx) + (dy * dy) > scanRadiusSq) continue;

      Raylib.DrawRectangleLines((int)p.X - 9, (int)p.Y - 9, 18, 18, RenderPalette.WarningOrange);
    }
  }

  private static void DrawHud(GameWorld world, SaveData save, int w, int h)
  {
    _ = save;
    Raylib.DrawRectangle(18, 18, 344, 96, new Color(7, 12, 22, 215));
    Raylib.DrawRectangleLines(18, 18, 344, 96, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.55f));
    Raylib.DrawRectangle(18, 18, 4, 96, RenderPalette.CryoCyan);

    Raylib.DrawText("VIT", 34, 30, 15, new Color(210, 225, 240, 255));
    for (int i = 0; i < GameConfig.MaxHealth; i++)
    {
      Color c = i < world.Player.Health ? RenderPalette.SurgicalCrimson : new Color(28, 36, 52, 255);
      Raylib.DrawRectangle(82 + (i * 28), 30, 22, 13, c);
    }

    Raylib.DrawText("RAM", 34, 56, 15, new Color(210, 225, 240, 255));
    int filledRam = (int)MathF.Floor(world.Player.Ram);
    for (int i = 0; i < (int)GameConfig.MaxRam; i++)
    {
      Color c = i < filledRam ? RenderPalette.CryoCyan : new Color(24, 34, 50, 255);
      Raylib.DrawRectangle(82 + (i * 28), 56, 22, 13, c);
    }

    if (world.Player.IsNeuralHeatActive)
    {
      Color heatViolet = new(198, 56, 255, 255);
      int speedPct = world.Player.NeuralHeatTier * 18;
      Raylib.DrawRectangle(18, 120, 344, 24, new Color(20, 8, 34, 225));
      Raylib.DrawRectangleLines(18, 120, 344, 24, RenderPalette.WithAlpha(heatViolet, 0.85f));
      Raylib.DrawRectangle(18, 120, 4, 24, heatViolet);
      Raylib.DrawText($"NEURAL HEAT x{world.Player.NeuralHeatTier}  ATK {world.Player.CurrentSlashDamage}  SPD +{speedPct}%", 32, 125, 13, heatViolet);
      float heatFrac = Math.Clamp(world.Player.NeuralHeatIntensity, 0f, 1f);
      Raylib.DrawRectangle(286, 126, (int)(66f * heatFrac), 10, RenderPalette.NeonHotPink);
    }

    Raylib.DrawText($"TIME {world.ElapsedSeconds:F2}s   SCORE {world.Score}   PARRY {world.Parries}", 34, 84, 14, new Color(185, 206, 228, 255));

    if (world.Status != RunStatus.Playing)
    {
      Raylib.DrawRectangle(0, 0, w, h, new Color(5, 10, 18, 195));
      bool won = world.Status == RunStatus.Victory;
      string headline = won ? $"SECTOR CLEARED  —  RANK {world.ComputeRank()}" : "CONNECTION SEVERED";
      Color accent = won ? RenderPalette.CryoCyan : RenderPalette.SurgicalCrimson;
      Raylib.DrawText(headline, (w / 2) - 210, (h / 2) - 48, 34, accent);
      Raylib.DrawText(
          $"Time: {world.ElapsedSeconds:F2}s   Score: {world.Score}   Parries: {world.Parries}   Hacks: {world.Hacks}",
          (w / 2) - 235,
          h / 2,
          20,
          RenderPalette.IceWhite);
      Raylib.DrawText("Press [R] to run again", (w / 2) - 115, (h / 2) + 42, 20, RenderPalette.CyberGold);
    }
  }

  private static void DrawTitleCover(int w, int h, float clock)
  {
    Raylib.DrawRectangle(0, 0, w, h, new Color(4, 8, 16, 178));

    int centerX = w / 2;
    int titleY = (h / 2) - 178;
    Raylib.DrawText("NEON BREACH", centerX - 186, titleY, 52, RenderPalette.CryoCyan);
    Raylib.DrawText("NEON BREACH", centerX - 188, titleY - 1, 52, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.45f));
    Raylib.DrawText("CYBER-KATANA VERTICAL INFILTRATION", centerX - 166, titleY + 60, 15, new Color(195, 218, 236, 230));

    // Interactive START button
    var startRect = GetStartButtonBounds(w, h);
    float pulse = 0.72f + (0.28f * MathF.Sin(clock * 4.5f));
    DrawMenuButton(startRect, "START", textOffsetX: 78, fontSize: 28, RenderPalette.CryoCyan, RenderPalette.NeonHotPink, pulse);
    Raylib.DrawText("CLICK START OR PRESS ENTER / SPACE", centerX - 144, (int)(startRect.Y + startRect.Height + 12f), 13, new Color(165, 190, 212, 210));

    // Controls & mechanics guide relocated from HUD onto the Title Cover
    const int boxW = 790;
    const int boxH = 148;
    int boxX = centerX - (boxW / 2);
    int boxY = (int)(startRect.Y + startRect.Height + 46f);
    Raylib.DrawRectangle(boxX, boxY, boxW, boxH, new Color(8, 14, 24, 225));
    Raylib.DrawRectangleLines(boxX, boxY, boxW, boxH, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.52f));
    Raylib.DrawRectangle(boxX, boxY, 4, boxH, RenderPalette.CryoCyan);

    Raylib.DrawText("CONTROLS // OPERATIONS", boxX + 22, boxY + 14, 15, RenderPalette.CryoCyan);
    Raylib.DrawText("A / D  (Arrows)", boxX + 22, boxY + 44, 14, RenderPalette.CyberGold);
    Raylib.DrawText("Move & Wall-Slide", boxX + 166, boxY + 44, 14, RenderPalette.IceWhite);
    Raylib.DrawText("Space / W / Up", boxX + 22, boxY + 68, 14, RenderPalette.CyberGold);
    Raylib.DrawText("Jump / Double Jump / Wall Jump", boxX + 166, boxY + 68, 14, RenderPalette.IceWhite);
    Raylib.DrawText("J / Left Click", boxX + 22, boxY + 92, 14, RenderPalette.CyberGold);
    Raylib.DrawText("Katana Slash & Parry", boxX + 166, boxY + 92, 14, RenderPalette.IceWhite);
    Raylib.DrawText("Shift / K", boxX + 22, boxY + 116, 14, RenderPalette.CyberGold);
    Raylib.DrawText("Dash  (2 RAM: Iaijutsu Cut)", boxX + 166, boxY + 116, 14, RenderPalette.IceWhite);

    int col2X = boxX + 412;
    Raylib.DrawText("Hold E / RMB", col2X, boxY + 44, 14, RenderPalette.NeonHotPink);
    Raylib.DrawText("Breach Slow-Mo  (0 RAM: Neural Heat)", col2X + 118, boxY + 44, 14, RenderPalette.IceWhite);
    Raylib.DrawText("1 / 2", col2X, boxY + 68, 14, RenderPalette.NeonHotPink);
    Raylib.DrawText("Quickhack: Stun (2) / EMP (3)", col2X + 118, boxY + 68, 14, RenderPalette.IceWhite);
    Raylib.DrawText("F11 / Alt+Enter", col2X, boxY + 92, 14, RenderPalette.NeonHotPink);
    Raylib.DrawText("Toggle Fullscreen", col2X + 118, boxY + 92, 14, RenderPalette.IceWhite);
    Raylib.DrawText("P / R", col2X, boxY + 116, 14, RenderPalette.NeonHotPink);
    Raylib.DrawText("Pause / Restart Sector Run", col2X + 118, boxY + 116, 14, RenderPalette.IceWhite);
  }

  private static void DrawPauseOverlay(int w, int h, float clock)
  {
    Raylib.DrawRectangle(0, 0, w, h, new Color(4, 8, 16, 185));
    int centerX = w / 2;
    float pulse = 0.72f + (0.28f * MathF.Sin(clock * 4.5f));

    Raylib.DrawText("SYSTEM PAUSED", centerX - 150, (h / 2) - 112, 36, RenderPalette.CryoCyan);
    Raylib.DrawText("PRESS [P] TO RESUME  |  [R] TO RESTART", centerX - 152, (h / 2) - 66, 13, new Color(175, 200, 222, 220));

    DrawMenuButton(GetPauseResumeBounds(w, h), "RESUME", textOffsetX: 68, fontSize: 24, RenderPalette.CryoCyan, RenderPalette.NeonHotPink, pulse);
    DrawMenuButton(GetPauseRestartBounds(w, h), "RESTART", textOffsetX: 60, fontSize: 24, RenderPalette.SurgicalCrimson, RenderPalette.CyberGold, pulse);
  }

  private static void DrawMenuButton(
      Rectangle rect,
      string label,
      int textOffsetX,
      int fontSize,
      Color accentNormal,
      Color accentHover,
      float pulse)
  {
    bool hovered = Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), rect);
    Color borderCol = hovered ? accentHover : RenderPalette.WithAlpha(accentNormal, 0.90f * pulse);
    Color fillCol = hovered ? new Color(34, 12, 38, 235) : new Color(8, 20, 34, 225);

    Raylib.DrawRectangleRec(rect, fillCol);
    Raylib.DrawRectangleLinesEx(rect, hovered ? 2.5f : 1.8f, borderCol);
    Raylib.DrawRectangle((int)rect.X, (int)rect.Y, 5, (int)rect.Height, hovered ? accentHover : accentNormal);
    int textY = (int)rect.Y + (((int)rect.Height - fontSize) / 2);
    Raylib.DrawText(label, (int)rect.X + textOffsetX, textY, fontSize, hovered ? RenderPalette.IceWhite : accentNormal);
  }

  private static (float CamX, float CamY) ComputeCameraTarget(GameWorld world, int screenW, int screenH)
  {
    float maxWorldX = 0f;
    float minWorldY = 0f;
    foreach (var plat in world.Platforms)
    {
      maxWorldX = MathF.Max(maxWorldX, plat.X + plat.Width);
      minWorldY = MathF.Min(minWorldY, plat.Y);
    }

    float maxCamX = MathF.Max(2260f, maxWorldX - (screenW * 0.72f));
    float minCamY = MathF.Min(-120f, minWorldY - 190f);
    float camX = Math.Clamp(world.Player.X - (screenW * 0.36f), -40f, maxCamX);
    float camY = Math.Clamp(world.Player.Y - (screenH * 0.56f), minCamY, 90f);
    return (camX, camY);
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

  public void Dispose()
  {
    if (_targetW > 0) Raylib.UnloadRenderTexture(_sceneTarget);
    _vfx.Dispose();
    Raylib.UnloadShader(_bloomShader);
    Raylib.UnloadTexture(_backdropTex);
    Raylib.UnloadTexture(_facadeTex);
    Raylib.UnloadTexture(_rooftopTrimTex);
    Raylib.UnloadTexture(_magrailTex);
    Raylib.UnloadTexture(_glowTex);
    Raylib.UnloadTexture(_flareTex);
    Raylib.UnloadTexture(_runnerTex);
    Raylib.UnloadTexture(_runnerRunTex);
    Raylib.UnloadTexture(_runnerSlashTex);
    Raylib.UnloadTexture(_trooperTex);
    Raylib.UnloadTexture(_trooperWalkTex);
    Raylib.UnloadTexture(_bladerTex);
    Raylib.UnloadTexture(_bladerWalkTex);
    Raylib.UnloadTexture(_gunshipTex);
  }
}
