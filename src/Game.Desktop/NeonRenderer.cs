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

  public void Render(GameWorld world, SaveData save, int screenW, int screenH)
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

    DrawHud(world, save, screenW, screenH);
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

      // Identical-width floating health bar above every enemy (melee Bladers carry 4 segments vs ranged 2)
      const int barW = 36;
      const int barH = 4;
      int barX = (int)(d.Bounds.CenterX - (barW * 0.5f));
      int barY = (int)(d.Y - 12f);
      float hpRatio = Math.Clamp(d.Health / (float)Math.Max(1, d.MaxHealth), 0f, 1f);
      int fillW = (int)MathF.Round(barW * hpRatio);
      Color fillColor = d.Kind == EnemyKind.Blader
          ? new Color(255, 58, 92, 242)
          : new Color(255, 118, 48, 238);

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
    _vfx.DrawKatanaGlowAndSlash(pl, _clock, _lightZones);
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

    var targetDrone = world.FindNearestHackableDrone();
    if (targetDrone is not null)
    {
      var r = targetDrone.Bounds;
      Raylib.DrawRectangleLines((int)r.X - 6, (int)r.Y - 6, (int)r.Width + 12, (int)r.Height + 12, RenderPalette.CyberGold);
      Raylib.DrawText("[1] SHORT CIRCUIT (2 RAM)", (int)r.X - 24, (int)r.Y - 26, 13, RenderPalette.CyberGold);
    }

    var targetSign = world.FindNearestHackableSign();
    if (targetSign is not null)
    {
      var r = targetSign.Bounds;
      Raylib.DrawRectangleLines((int)r.X - 6, (int)r.Y - 6, (int)r.Width + 12, (int)r.Height + 12, RenderPalette.CyberGold);
      Raylib.DrawText("[2] OVERLOAD EMP (3 RAM)", (int)r.X - 18, (int)r.Y - 22, 13, RenderPalette.CyberGold);
    }
  }

  private static void DrawHud(GameWorld world, SaveData save, int w, int h)
  {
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

    string iaiTag = filledRam >= GameConfig.DashIaijutsuCost ? "IAI READY" : "IAI 2 RAM";
    Color iaiColor = filledRam >= GameConfig.DashIaijutsuCost ? RenderPalette.NeonHotPink : new Color(115, 130, 150, 210);
    Raylib.DrawText(iaiTag, 232, 56, 13, iaiColor);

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

    if (save.BestTimeSeconds is { } best)
    {
      Raylib.DrawText($"BEST {best:F2}s ({save.BestRank})", w - 210, 24, 15, RenderPalette.CyberGold);
    }

    // Bottom-left sleek chamfered sci-fi keybind bar matching concept mockup
    const int barX = 12;
    const int barW = 795;
    int barY = h - 38;
    const int barH = 26;
    Raylib.DrawRectangle(barX, barY, barW, barH, new Color(10, 18, 28, 220));
    Raylib.DrawRectangleLines(barX, barY, barW, barH, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.72f));
    Raylib.DrawRectangle(barX, barY, 4, barH, RenderPalette.CryoCyan);
    Raylib.DrawText(
        "A/D Move  |  Space Jump  |  Shift Iai-Dash (2)  |  J/LMB Slash & Parry  |  E/RMB Breach  |  1/2 Hack  |  R Restart",
        barX + 14,
        barY + 6,
        13,
        new Color(205, 224, 238, 235));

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
