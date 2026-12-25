using System.Numerics;
using System.Reflection;
using System.Text;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Orchestrates the cyberpunk megacity scene, HDR bloom pipeline, entity rendering, and HUD.</summary>
internal sealed class NeonRenderer : IDisposable
{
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

  private readonly CityBackdropRenderer _backdrop = new();
  private readonly VfxRenderer _vfx;

  private RenderTexture2D _sceneTarget;
  private int _targetW;
  private int _targetH;
  private float _clock;

  public NeonRenderer()
  {
    _backdropTex = LoadEmbeddedTexture("bg_megacorp_skyline.png");
    _runnerTex = LoadEmbeddedTexture("runner_cyberpunk.png");
    _runnerRunTex = LoadEmbeddedTexture("runner_run.png");
    _runnerSlashTex = LoadEmbeddedTexture("runner_slash.png");
    _trooperTex = LoadEmbeddedTexture("corp_trooper.png");
    _trooperWalkTex = LoadEmbeddedTexture("corp_trooper_walk.png");
    _gunshipTex = LoadEmbeddedTexture("corp_gunship.png");

    _bloomShader = Raylib.LoadShaderFromMemory(null, LoadEmbeddedText("bloom.fs"));
    _locResolution = Raylib.GetShaderLocation(_bloomShader, "resolution");
    _locBreachAmount = Raylib.GetShaderLocation(_bloomShader, "breachAmount");
    _locTimeSec = Raylib.GetShaderLocation(_bloomShader, "timeSec");

    _vfx = new VfxRenderer(LoadEmbeddedText("afterimage.fs"));

    EnsureRenderTarget(Raylib.GetScreenWidth(), Raylib.GetScreenHeight());
  }

  public void UpdateEffects(float dt, GameWorld world)
  {
    _clock += dt;
    _vfx.Update(dt, world);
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

    // 1. Render world scene into offscreen HDR target
    Raylib.BeginTextureMode(_sceneTarget);
    Raylib.ClearBackground(new Color(4, 9, 18, 255));

    _backdrop.Draw(_backdropTex, camX, camY, screenW, screenH, _clock, world.Player.BreachActive);

    var camera = new Camera2D
    {
      Offset = new Vector2(shakeX, shakeY),
      Target = new Vector2(camX, camY),
      Rotation = 0f,
      Zoom = 1f,
    };

    Raylib.BeginMode2D(camera);
    CityArchitectureRenderer.DrawPlatforms(world, _clock);
    CityArchitectureRenderer.DrawHolographicSigns(world, _clock);
    _vfx.DrawSandevistanAfterimages(world, _clock, ResolvePlayerSprite);
    VfxRenderer.DrawEnemyCombatTelemetry(world, _clock);
    DrawEnemies(world);
    VfxRenderer.DrawEnergyProjectiles(world, _clock);
    DrawPlayer(world);
    _vfx.DrawAtmosphericAndCombatVfx();
    DrawBreachTargeting(world);
    Raylib.EndMode2D();

    _vfx.DrawRain(world.Player.BreachActive);
    Raylib.EndTextureMode();

    // 2. Composite through dual-ring bloom, chromatic split & Breach overdrive shader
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
      Raylib.DrawRectangle((screenW / 2) - 135, 16, 270, 28, new Color(4, 18, 28, 200));
      Raylib.DrawRectangleLines((screenW / 2) - 135, 16, 270, 28, RenderPalette.NeonCyan);
      Raylib.DrawText("SANDEVISTAN // 0.20x", (screenW / 2) - 102, 22, 18, RenderPalette.NeonCyan);
    }

    DrawHud(world, save, screenW, screenH);
    Raylib.EndDrawing();
  }

  private void DrawEnemies(GameWorld world)
  {
    foreach (var d in world.Drones)
    {
      if (!d.Alive) continue;

      Color tint = d.StunTimer > 0f ? new Color(255, 220, 110, 255) : Color.White;

      if (d.Kind == EnemyKind.Trooper)
      {
        var anim = EnemyAnimator.Evaluate(d, world.ElapsedSeconds);
        Texture2D tex = anim.State == EnemyAnimState.Walk ? _trooperWalkTex : _trooperTex;
        int cellW = tex.Width / anim.FrameCount;
        var dst = RenderPalette.ComputeCellBox(d.X, d.Y, d.Width, d.Height, cellW, tex.Height, targetDrawHeight: 66f);
        RenderPalette.DrawSheetFrame(tex, anim.FrameIndex, anim.FrameCount, dst, facingRight: d.Facing < 0, tint);
      }
      else
      {
        float hoverOffset = MathF.Sin((_clock * 4.5f) + (d.PatrolMinX * 0.015f)) * 3.5f;
        var dst = new Rectangle(d.X - 6f, d.Y - 4f + hoverOffset, d.Width + 12f, d.Height + 10f);
        RenderPalette.DrawSheetFrame(_gunshipTex, 0, 1, dst, facingRight: d.Facing < 0, tint);

        Raylib.BeginBlendMode(BlendMode.Additive);
        Raylib.DrawCircleV(
            new Vector2(d.Bounds.CenterX, d.Bounds.Bottom + hoverOffset),
            8f,
            RenderPalette.WithAlpha(RenderPalette.ElectricBlue, 0.45f));
        Raylib.EndBlendMode();
      }

      if (d.StunTimer > 0f)
      {
        Raylib.DrawText("SHORT-CIRCUITED", (int)d.X - 24, (int)d.Y - 20, 12, RenderPalette.NeonAmber);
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
      RenderPalette.DrawSheetFrame(tex, anim.FrameIndex, anim.FrameCount, new Rectangle(dst.X - 3f, dst.Y, dst.Width, dst.Height), facingRight: pl.Facing > 0, RenderPalette.WithAlpha(RenderPalette.NeonMagenta, 0.65f));
      RenderPalette.DrawSheetFrame(tex, anim.FrameIndex, anim.FrameCount, new Rectangle(dst.X + 3f, dst.Y, dst.Width, dst.Height), facingRight: pl.Facing > 0, RenderPalette.WithAlpha(RenderPalette.NeonCyan, 0.72f));
    }

    RenderPalette.DrawSheetFrame(tex, anim.FrameIndex, anim.FrameCount, dst, facingRight: pl.Facing > 0, Color.White);
    _vfx.DrawKatanaSlashArc(pl);
  }

  private (Texture2D Texture, int FrameCount, float DrawHeight) ResolvePlayerSprite(PlayerAnimState state) =>
      state switch
      {
        PlayerAnimState.Slash => (_runnerSlashTex, PlayerAnimator.SlashFrameCount, 74f),
        PlayerAnimState.Idle or PlayerAnimState.WallSlide => (_runnerTex, 1, 68f),
        _ => (_runnerRunTex, PlayerAnimator.RunFrameCount, 68f),
      };

  private static void DrawBreachTargeting(GameWorld world)
  {
    if (!world.Player.BreachActive) return;

    var targetDrone = world.FindNearestHackableDrone();
    if (targetDrone is not null)
    {
      var r = targetDrone.Bounds;
      Raylib.DrawRectangleLines((int)r.X - 6, (int)r.Y - 6, (int)r.Width + 12, (int)r.Height + 12, RenderPalette.NeonAmber);
      Raylib.DrawText("[1] SHORT CIRCUIT (2 RAM)", (int)r.X - 24, (int)r.Y - 26, 14, RenderPalette.NeonAmber);
    }

    var targetSign = world.FindNearestHackableSign();
    if (targetSign is not null)
    {
      var r = targetSign.Bounds;
      Raylib.DrawRectangleLines((int)r.X - 6, (int)r.Y - 6, (int)r.Width + 12, (int)r.Height + 12, RenderPalette.NeonAmber);
      Raylib.DrawText("[2] OVERLOAD EMP (3 RAM)", (int)r.X - 10, (int)r.Y - 22, 14, RenderPalette.NeonAmber);
    }
  }

  private static void DrawHud(GameWorld world, SaveData save, int w, int h)
  {
    Raylib.DrawRectangle(18, 18, 344, 98, new Color(6, 11, 22, 215));
    Raylib.DrawRectangleLines(18, 18, 344, 98, RenderPalette.WithAlpha(RenderPalette.NeonCyan, 0.72f));
    Raylib.DrawRectangle(18, 18, 5, 98, RenderPalette.NeonCyan);

    Raylib.DrawText("HP", 34, 30, 16, Color.White);
    for (int i = 0; i < 3; i++)
    {
      Color c = i < world.Player.Health ? RenderPalette.NeonCrimson : new Color(36, 42, 62, 255);
      Raylib.DrawRectangle(82 + (i * 28), 30, 22, 14, c);
    }

    Raylib.DrawText("RAM", 34, 56, 16, Color.White);
    int filledRam = (int)MathF.Floor(world.Player.Ram);
    for (int i = 0; i < (int)GameConfig.MaxRam; i++)
    {
      Color c = i < filledRam ? RenderPalette.NeonCyan : new Color(30, 38, 56, 255);
      Raylib.DrawRectangle(82 + (i * 28), 56, 22, 14, c);
    }

    Raylib.DrawText($"TIME {world.ElapsedSeconds:F2}s   SCORE {world.Score}   PARRY {world.Parries}", 34, 85, 15, new Color(195, 214, 234, 255));

    if (save.BestTimeSeconds is { } best)
    {
      Raylib.DrawText($"BEST {best:F2}s ({save.BestRank})", w - 210, 24, 16, RenderPalette.NeonAmber);
    }

    Raylib.DrawText(
        "A/D Move  |  Space Jump/Double/Wall  |  Shift Dash  |  J/LMB Slash & Parry  |  E/RMB Breach Time  |  1/2 Hack  |  F11 Fullscreen  |  R Restart",
        22,
        h - 28,
        14,
        new Color(200, 214, 234, 225));

    if (world.Status != RunStatus.Playing)
    {
      Raylib.DrawRectangle(0, 0, w, h, new Color(6, 10, 20, 190));
      bool won = world.Status == RunStatus.Victory;
      string headline = won ? $"SECTOR CLEARED  —  RANK {world.ComputeRank()}" : "CONNECTION SEVERED";
      Color accent = won ? RenderPalette.NeonCyan : RenderPalette.NeonCrimson;
      Raylib.DrawText(headline, (w / 2) - 210, (h / 2) - 48, 34, accent);
      Raylib.DrawText(
          $"Time: {world.ElapsedSeconds:F2}s   Score: {world.Score}   Parries: {world.Parries}   Hacks: {world.Hacks}",
          (w / 2) - 235,
          h / 2,
          20,
          Color.White);
      Raylib.DrawText("Press [R] to run again", (w / 2) - 115, (h / 2) + 42, 20, RenderPalette.NeonAmber);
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
    Raylib.UnloadTexture(_runnerTex);
    Raylib.UnloadTexture(_runnerRunTex);
    Raylib.UnloadTexture(_runnerSlashTex);
    Raylib.UnloadTexture(_trooperTex);
    Raylib.UnloadTexture(_trooperWalkTex);
    Raylib.UnloadTexture(_gunshipTex);
  }
}
