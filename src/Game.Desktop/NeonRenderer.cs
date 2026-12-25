using System.Numerics;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders the cyberpunk parallax skyline, rain, neon signs, entities, and HUD.</summary>
internal sealed class NeonRenderer
{
  private readonly record struct SkyBuilding(float X, float Width, float Height, int Layer, Color Tint, string? SignText);
  private readonly record struct RainDrop(float X, float Y, float Speed, float Length);

  private readonly List<SkyBuilding> _buildings = [];
  private readonly RainDrop[] _rain = new RainDrop[95];
  private readonly Random _rng = new(2077);

  public NeonRenderer()
  {
    string[] labels = ["BAX VISION", "HOTEL", "Rose Bar", "SKETCH", "CYBER", "NEON"];
    Color[] accents = [new(0, 245, 212, 160), new(255, 42, 109, 160), new(56, 189, 248, 160)];

    for (int i = 0; i < 28; i++)
    {
      int layer = i % 2;
      float w = 70f + ((i * 37) % 90);
      float h = 180f + ((i * 73) % 290);
      string? sign = i % 3 == 0 ? labels[i % labels.Length] : null;
      _buildings.Add(new SkyBuilding(i * 115f - 180f, w, h, layer, accents[i % accents.Length], sign));
    }

    for (int i = 0; i < _rain.Length; i++)
    {
      _rain[i] = new RainDrop(
          (float)_rng.NextDouble() * 1400f,
          (float)_rng.NextDouble() * 760f,
          520f + (float)_rng.NextDouble() * 320f,
          14f + (float)_rng.NextDouble() * 16f);
    }
  }

  public void UpdateEffects(float dt)
  {
    for (int i = 0; i < _rain.Length; i++)
    {
      var r = _rain[i];
      float nx = r.X - (r.Speed * 0.16f * dt);
      float ny = r.Y + (r.Speed * dt);
      if (ny > 760f)
      {
        ny = -20f;
        nx = (float)_rng.NextDouble() * 1460f;
      }
      _rain[i] = r with { X = nx, Y = ny };
    }
  }

  public void Render(GameWorld world, SaveData save, int screenW, int screenH)
  {
    Raylib.BeginDrawing();
    Raylib.DrawRectangleGradientV(0, 0, screenW, screenH, new Color(8, 11, 24, 255), new Color(20, 12, 40, 255));

    float camX = Math.Clamp(world.Player.X - (screenW * 0.36f), -40f, 2260f);
    float camY = Math.Clamp(world.Player.Y - (screenH * 0.56f), -120f, 90f);

    float shakeX = 0f;
    float shakeY = 0f;
    if (world.CameraShakeTimer > 0f)
    {
      shakeX = (float)((_rng.NextDouble() * 2.0) - 1.0) * 6f;
      shakeY = (float)((_rng.NextDouble() * 2.0) - 1.0) * 6f;
    }

    DrawParallaxSkyline(camX, screenH);
    DrawBackgroundHighway(camX, screenW, screenH);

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
    DrawDrones(world);
    DrawProjectiles(world);
    DrawPlayer(world);
    DrawBreachTargeting(world);
    Raylib.EndMode2D();

    DrawRain(world.Player.BreachActive);
    if (world.Player.BreachActive)
    {
      DrawBreachOverlay(screenW, screenH);
    }

    DrawHud(world, save, screenW, screenH);
    Raylib.EndDrawing();
  }

  private void DrawParallaxSkyline(float camX, int screenH)
  {
    foreach (var b in _buildings)
    {
      float parallax = b.Layer == 0 ? 0.18f : 0.35f;
      float sx = b.X - (camX * parallax);
      if (sx + b.Width < -40f || sx > 1500f) continue;

      float sy = screenH - b.Height;
      var body = b.Layer == 0 ? new Color(13, 18, 36, 255) : new Color(18, 22, 46, 255);
      Raylib.DrawRectangle((int)sx, (int)sy, (int)b.Width, (int)b.Height, body);
      Raylib.DrawRectangleLines((int)sx, (int)sy, (int)b.Width, (int)b.Height, new Color(40, 58, 96, 90));

      for (float wy = sy + 18f; wy < screenH - 30f; wy += 24f)
      {
        for (float wx = sx + 12f; wx < sx + b.Width - 16f; wx += 18f)
        {
          if (((int)(wx + wy) % 5) == 0)
          {
            Raylib.DrawRectangle((int)wx, (int)wy, 8, 10, new Color(b.Tint.R, b.Tint.G, b.Tint.B, (byte)48));
          }
        }
      }

      if (b.SignText is not null)
      {
        Raylib.DrawText(b.SignText, (int)sx + 8, (int)sy + 14, 14, b.Tint);
      }
    }
  }

  private static void DrawBackgroundHighway(float camX, int screenW, int screenH)
  {
    float y = screenH - 110f;
    Raylib.DrawRectangle(0, (int)y, screenW, 6, new Color(255, 42, 109, 130));
    float streakOffset = (-camX * 0.45f) % 180f;
    for (float x = streakOffset - 180f; x < screenW + 180f; x += 180f)
    {
      Raylib.DrawRectangle((int)x, (int)y - 3, 46, 3, new Color(0, 245, 212, 180));
    }
  }

  private static void DrawPlatforms(GameWorld world)
  {
    foreach (var p in world.Platforms)
    {
      Color fill = p.Kind switch
      {
        PlatformKind.MagRail => new Color(42, 14, 34, 255),
        PlatformKind.ExtractionPad => new Color(12, 34, 42, 255),
        _ => new Color(20, 26, 48, 255),
      };
      Color topLine = p.Kind switch
      {
        PlatformKind.MagRail => new Color(255, 42, 109, 255),
        PlatformKind.ExtractionPad => new Color(0, 245, 212, 255),
        _ => new Color(56, 189, 248, 220),
      };

      Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, (int)p.Height, fill);
      Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, 4, topLine);

      if (p.Kind == PlatformKind.ExtractionPad)
      {
        Raylib.DrawText("EXTRACTION ZONE", (int)p.X + 46, (int)p.Y - 28, 18, new Color(0, 245, 212, 255));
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
        Raylib.DrawRectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(28, 28, 38, 180));
        Raylib.DrawRectangleLines((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(90, 96, 118, 140));
        if (sign.FlashTimer > 0f)
        {
          Raylib.DrawCircleLines((int)r.CenterX, (int)r.CenterY, GameConfig.OverloadExplosionRadius * (1f - (sign.FlashTimer * 1.4f)), new Color(255, 209, 102, 220));
        }
      }
      else
      {
        Raylib.DrawRectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(10, 14, 30, 220));
        Raylib.DrawRectangleLines((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, accent);
        Raylib.DrawText(sign.Label, (int)r.X + 12, (int)r.Y + 14, 18, accent);
      }
    }
  }

  private static void DrawAfterimages(GameWorld world)
  {
    foreach (var a in world.Afterimages)
    {
      int alpha = (int)Math.Clamp(a.Alpha * 160f, 0f, 255f);
      var c = a.IsDash ? new Color(0, 245, 212, alpha) : new Color(56, 189, 248, alpha);
      Raylib.DrawRectangle((int)a.X, (int)a.Y, (int)GameConfig.PlayerWidth, (int)GameConfig.PlayerHeight, c);
    }
  }

  private static void DrawDrones(GameWorld world)
  {
    foreach (var d in world.Drones)
    {
      if (!d.Alive) continue;
      Color body = d.StunTimer > 0f ? new Color(255, 209, 102, 255) : new Color(255, 42, 109, 255);
      Raylib.DrawRectangleRounded(new Rectangle(d.X, d.Y, d.Width, d.Height), 0.35f, 4, new Color(30, 18, 36, 255));
      Raylib.DrawRectangleLines((int)d.X, (int)d.Y, (int)d.Width, (int)d.Height, body);
      Raylib.DrawCircle((int)d.Bounds.CenterX, (int)d.Bounds.CenterY, 5f, body);
    }
  }

  private static void DrawProjectiles(GameWorld world)
  {
    foreach (var p in world.Projectiles)
    {
      Color c = p.ReflectedByPlayer ? new Color(0, 245, 212, 255) : new Color(255, 42, 109, 255);
      Raylib.DrawCircle((int)p.X, (int)p.Y, 6f, c);
      Raylib.DrawCircle((int)p.X, (int)p.Y, 3f, Color.White);
    }
  }

  private static void DrawPlayer(GameWorld world)
  {
    var pl = world.Player;
    if (pl.InvulnerableTimer > 0f && ((int)(pl.InvulnerableTimer * 24f) % 2) == 0 && !pl.IsDashing)
    {
      return;
    }

    Color suit = new(18, 22, 34, 255);
    Color visor = new(0, 245, 212, 255);
    Raylib.DrawRectangle((int)pl.X, (int)pl.Y, (int)GameConfig.PlayerWidth, (int)GameConfig.PlayerHeight, suit);
    Raylib.DrawRectangleLines((int)pl.X, (int)pl.Y, (int)GameConfig.PlayerWidth, (int)GameConfig.PlayerHeight, visor);

    int visorX = pl.Facing > 0 ? (int)pl.X + 14 : (int)pl.X + 4;
    Raylib.DrawRectangle(visorX, (int)pl.Y + 8, 10, 6, visor);

    if (pl.CurrentSlashArc is { } s)
    {
      Raylib.DrawRectangle((int)s.X, (int)s.Y, (int)s.Width, (int)s.Height, new Color(0, 245, 212, 95));
      Raylib.DrawRectangleLines((int)s.X, (int)s.Y, (int)s.Width, (int)s.Height, new Color(0, 245, 212, 235));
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
    int alpha = slowMo ? 110 : 65;
    var rainColor = new Color(125, 211, 252, alpha);
    foreach (var r in _rain)
    {
      Raylib.DrawLine((int)r.X, (int)r.Y, (int)(r.X - 3f), (int)(r.Y + r.Length), rainColor);
    }
  }

  private static void DrawBreachOverlay(int w, int h)
  {
    Raylib.DrawRectangle(0, 0, w, h, new Color(0, 120, 150, 42));
    for (int y = 0; y < h; y += 6)
    {
      Raylib.DrawLine(0, y, w, y, new Color(0, 245, 212, 20));
    }
    Raylib.DrawText("BREACH TIME // 0.20x", (w / 2) - 110, 22, 20, new Color(0, 245, 212, 230));
  }

  private static void DrawHud(GameWorld world, SaveData save, int w, int h)
  {
    Raylib.DrawRectangle(18, 18, 320, 96, new Color(10, 14, 28, 200));
    Raylib.DrawRectangleLines(18, 18, 320, 96, new Color(0, 245, 212, 140));

    Raylib.DrawText("HP", 32, 30, 16, Color.White);
    for (int i = 0; i < 3; i++)
    {
      Color c = i < world.Player.Health ? new Color(255, 42, 109, 255) : new Color(55, 60, 75, 255);
      Raylib.DrawRectangle(76 + (i * 28), 30, 22, 14, c);
    }

    Raylib.DrawText("RAM", 32, 56, 16, Color.White);
    int filledRam = (int)MathF.Floor(world.Player.Ram);
    for (int i = 0; i < (int)GameConfig.MaxRam; i++)
    {
      Color c = i < filledRam ? new Color(0, 245, 212, 255) : new Color(45, 55, 72, 255);
      Raylib.DrawRectangle(76 + (i * 28), 56, 22, 14, c);
    }

    Raylib.DrawText($"TIME {world.ElapsedSeconds:F2}s   SCORE {world.Score}   PARRY {world.Parries}", 32, 84, 15, new Color(186, 200, 220, 255));

    if (save.BestTimeSeconds is { } best)
    {
      Raylib.DrawText($"BEST {best:F2}s ({save.BestRank})", w - 210, 24, 16, new Color(255, 209, 102, 230));
    }

    Raylib.DrawText(
        "A/D Move  |  Space Jump/Double/Wall  |  Shift Dash  |  J/LMB Slash & Parry  |  E/RMB Breach Time  |  1/2 Hack  |  F11 Fullscreen  |  R Restart",
        22,
        h - 28,
        14,
        new Color(180, 194, 215, 210));

    if (world.Status != RunStatus.Playing)
    {
      Raylib.DrawRectangle(0, 0, w, h, new Color(6, 8, 16, 175));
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

  private static Color ParseHex(string hex)
  {
    string clean = hex.TrimStart('#');
    byte r = Convert.ToByte(clean[..2], 16);
    byte g = Convert.ToByte(clean[2..4], 16);
    byte b = Convert.ToByte(clean[4..6], 16);
    return new Color(r, g, b, (byte)255);
  }
}
