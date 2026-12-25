using System.Numerics;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders detailed multi-story cyberpunk skyscrapers, street neon signboards, fire escapes, mag-rails, and facade EMP nodes.</summary>
internal static class CityArchitectureRenderer
{
  private static readonly string[] TowerCodes = ["ARASAKA // 09", "SYNTH-MED", "CYBERDYNE", "KBM TOWER", "NEO-TOKYO 7"];

  public static void DrawPlatforms(GameWorld world, float clock)
  {
    foreach (var p in world.Platforms)
    {
      switch (p.Kind)
      {
        case PlatformKind.MagRail:
          DrawMagRailPlatform(p, clock);
          break;
        case PlatformKind.ExtractionPad:
          DrawExtractionPad(p, clock);
          break;
        default:
          DrawSkyscraperPlatform(p, clock);
          break;
      }
    }
  }

  public static void DrawHolographicSigns(GameWorld world, float clock)
  {
    // Render only flush architectural EMP transformer nodes embedded into building walls (no floating mid-air boxes)
    foreach (var sign in world.Signs)
    {
      var r = sign.Bounds;
      var accent = RenderPalette.ParseHex(sign.AccentHex);

      // Steel wall bracket housing bolted to facade
      Raylib.DrawRectangle((int)r.X - 6, (int)r.Y - 4, (int)r.Width + 12, (int)r.Height + 8, new Color(14, 20, 32, 245));
      Raylib.DrawRectangleLines((int)r.X - 6, (int)r.Y - 4, (int)r.Width + 12, (int)r.Height + 8, new Color(46, 62, 86, 220));

      if (sign.Overloaded)
      {
        DrawOverloadedNode(r, accent, sign.FlashTimer, clock);
        continue;
      }

      float pulse = 0.78f + (0.22f * MathF.Sin((clock * 6f) + r.X));
      Raylib.BeginBlendMode(BlendMode.Additive);
      Raylib.DrawRectangle((int)r.X - 4, (int)r.Y - 2, (int)r.Width + 8, (int)r.Height + 4, RenderPalette.WithAlpha(accent, 0.16f * pulse));
      Raylib.EndBlendMode();

      Raylib.DrawRectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(10, 16, 28, 250));
      Raylib.DrawRectangleLines((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, RenderPalette.WithAlpha(accent, 0.85f * pulse));

      // Glowing capacitor core bars & crisp node tag
      Raylib.DrawRectangle((int)r.X + 6, (int)r.Y + 6, 6, (int)r.Height - 12, accent);
      Raylib.DrawText(sign.Label, (int)r.X + 18, (int)r.Y + 10, 14, Color.White);
    }
  }

  private static void DrawSkyscraperPlatform(Platform p, float clock)
  {
    bool isWallPenthouse = p.Width < 90f && p.Height > p.Width;
    if (isWallPenthouse)
    {
      DrawPenthouseCommsTower(p, clock);
      return;
    }

    // Extend skyscraper facade cleanly past bottom camera limits so buildings drop into city streets
    float visualHeight = MathF.Max(p.Height, 560f);

    // Background steel safety railing & rooftop equipment sitting behind player
    DrawGuardRailing(p.X + 14f, p.Y, p.Width - 28f);
    DrawRooftopMachinery(p, clock);

    // Main architectural concrete-and-steel skyscraper body with subtle lit curtain-wall gradient
    Raylib.DrawRectangleGradientV(
        (int)p.X,
        (int)p.Y,
        (int)p.Width,
        (int)visualHeight,
        new Color(21, 29, 44, 255),
        new Color(9, 13, 22, 255));

    // 3D beveled vertical side pilasters + exterior coolant pipes
    Raylib.DrawRectangle((int)p.X, (int)p.Y, 10, (int)visualHeight, new Color(30, 42, 62, 255));
    Raylib.DrawRectangle((int)(p.X + p.Width - 10f), (int)p.Y, 10, (int)visualHeight, new Color(14, 19, 30, 255));
    Raylib.DrawLineEx(new Vector2(p.X + 12f, p.Y + 20f), new Vector2(p.X + 12f, p.Y + visualHeight), 2.5f, new Color(40, 56, 78, 255));
    Raylib.DrawLineEx(new Vector2(p.X + p.Width - 13f, p.Y + 20f), new Vector2(p.X + p.Width - 13f, p.Y + visualHeight), 2.5f, new Color(26, 36, 52, 255));

    // Rooftop parapet cornice ledge + rain-slick neon reflection edge
    Raylib.DrawRectangle((int)p.X - 4, (int)p.Y, (int)p.Width + 8, 9, new Color(32, 44, 66, 255));
    Raylib.DrawRectangle((int)p.X - 4, (int)p.Y, (int)p.Width + 8, 2, RenderPalette.ElectricBlue);
    Raylib.DrawRectangle((int)p.X, (int)p.Y + 9, (int)p.Width, 6, new Color(10, 14, 24, 255));

    // Upper mezzanine horizontal neon fascia trim + Japanese lanterns under eave
    Color fasciaAccent = ((int)(p.X / 100f) % 2 == 0) ? RenderPalette.NeonCyan : RenderPalette.NeonMagenta;
    Raylib.DrawRectangle((int)p.X + 12, (int)p.Y + 18, (int)p.Width - 24, 3, RenderPalette.WithAlpha(fasciaAccent, 0.70f));

    // Multi-story skyscraper window bays, spandrel slabs & lit interior rooms
    DrawSkyscraperWindows(p, visualHeight, clock);

    // Exterior steel fire-escape balconies & diagonal stairs on wider towers
    if (p.Width >= 290f)
    {
      DrawExteriorFireEscape(p.X + p.Width - 54f, p.Y + 62f, floors: 4);
    }

    // Protruding vertical cyberpunk neon signboards bolted onto building walls facing alleyways!
    DrawBuildingNeonSigns(p, fasciaAccent, clock);

    // Swaying Japanese crimson paper lanterns hanging along upper cornice
    if (p.Width >= 280f)
    {
      for (float lx = p.X + 76f; lx < p.X + p.Width - 70f; lx += 165f)
      {
        float sway = MathF.Sin((clock * 2.1f) + (lx * 0.05f)) * 2.2f;
        float anchorY = p.Y + 12f;
        float bulbY = anchorY + 15f;
        Raylib.DrawLineEx(new Vector2(lx, anchorY), new Vector2(lx + sway, bulbY - 5f), 1.4f, new Color(56, 42, 46, 255));
        Raylib.BeginBlendMode(BlendMode.Additive);
        Raylib.DrawCircleV(new Vector2(lx + sway, bulbY), 16f, RenderPalette.WithAlpha(RenderPalette.LanternRed, 0.28f));
        Raylib.EndBlendMode();
        Raylib.DrawEllipse((int)(lx + sway), (int)bulbY, 5.5f, 7.5f, RenderPalette.LanternRed);
        Raylib.DrawEllipse((int)(lx + sway), (int)bulbY, 2.5f, 4.5f, new Color(255, 204, 125, 240));
      }
    }

    // Wet puddle glow along rooftop top surface
    Raylib.BeginBlendMode(BlendMode.Additive);
    for (float x = p.X + 44f; x < p.X + p.Width - 80f; x += 155f)
    {
      Color glow = ((int)x % 2 == 0) ? RenderPalette.NeonCyan : RenderPalette.NeonMagenta;
      Raylib.DrawRectangleGradientH((int)x, (int)p.Y - 1, 58, 3, Color.Blank, RenderPalette.WithAlpha(glow, 0.36f));
    }
    Raylib.EndBlendMode();
  }

  private static void DrawSkyscraperWindows(Platform p, float visualHeight, float clock)
  {
    const float firstFloorOffset = 34f;
    const float floorHeight = 36f;
    float marginX = 22f;
    float usableW = p.Width - (marginX * 2f);
    if (usableW < 40f) return;

    const float bayW = 30f;
    int cols = Math.Max(1, (int)(usableW / bayW));
    float startX = p.X + ((p.Width - (cols * bayW)) * 0.5f);

    int floorIdx = 0;
    for (float fy = p.Y + firstFloorOffset; fy + 24f < p.Y + visualHeight; fy += floorHeight)
    {
      // Horizontal concrete spandrel ledge between stories
      Raylib.DrawRectangle((int)p.X + 10, (int)fy - 6, (int)p.Width - 20, 5, new Color(26, 35, 52, 255));
      Raylib.DrawLine((int)p.X + 10, (int)fy - 6, (int)p.X + (int)p.Width - 10, (int)fy - 6, new Color(46, 62, 88, 160));

      for (int c = 0; c < cols; c++)
      {
        float wx = startX + (c * bayW) + 3f;
        float ww = bayW - 7f;
        float wh = 21f;

        int hash = Math.Abs(((int)p.X * 37) ^ (floorIdx * 131) ^ (c * 59));
        int mode = hash % 11;

        // Dark reflective glass curtain frame
        Raylib.DrawRectangle((int)wx, (int)fy, (int)ww, (int)wh, new Color(11, 18, 30, 255));

        if (mode is 0 or 1 or 2)
        {
          // Warm tungsten office lighting with blind slats
          Color warm = new(245, 178, 96, 175);
          Raylib.DrawRectangle((int)wx + 1, (int)fy + 2, (int)ww - 2, (int)wh - 3, warm);
          Raylib.DrawRectangle((int)wx + 1, (int)fy + 2, (int)ww - 2, 6, new Color(90, 55, 25, 110));
        }
        else if (mode is 3 or 4)
        {
          // Cyber teal / blue server & console room glow
          Color cool = (hash % 2 == 0) ? RenderPalette.WithAlpha(RenderPalette.NeonCyan, 0.42f) : RenderPalette.WithAlpha(RenderPalette.ElectricBlue, 0.45f);
          Raylib.DrawRectangle((int)wx + 1, (int)fy + 2, (int)ww - 2, (int)wh - 3, cool);
          Raylib.DrawRectangle((int)wx + 4, (int)fy + 10, (int)ww - 8, 3, RenderPalette.WithAlpha(Color.White, 0.45f));
        }
        else if (mode == 5)
        {
          // Crimson / neon magenta executive club suite
          float pulse = 0.72f + (0.28f * MathF.Sin((clock * 2.5f) + hash));
          Raylib.DrawRectangle((int)wx + 1, (int)fy + 2, (int)ww - 2, (int)wh - 3, RenderPalette.WithAlpha(RenderPalette.NeonCrimson, 0.42f * pulse));
        }
        else
        {
          // Unlit glass window catching cool sky gradient reflection
          Raylib.DrawRectangleGradientV((int)wx + 1, (int)fy + 1, (int)ww - 2, (int)wh - 2, new Color(24, 42, 66, 185), new Color(10, 18, 32, 220));
        }

        // Window mullion divider
        Raylib.DrawRectangleLines((int)wx, (int)fy, (int)ww, (int)wh, new Color(26, 36, 54, 240));
      }

      floorIdx++;
    }
  }

  private static void DrawExteriorFireEscape(float x, float topY, int floors)
  {
    Color iron = new(34, 45, 64, 235);
    const float stepH = 44f;
    const float balW = 42f;

    for (int i = 0; i < floors; i++)
    {
      float by = topY + (i * stepH);
      // Balcony landing & guardrail
      Raylib.DrawRectangle((int)x, (int)by, (int)balW, 4, iron);
      Raylib.DrawRectangleLines((int)x, (int)by - 12, (int)balW, 12, iron);
      // Zigzag stairs down to next landing
      float nextY = by + stepH;
      if (i % 2 == 0)
      {
        Raylib.DrawLineEx(new Vector2(x + 6f, by), new Vector2(x + balW - 6f, nextY), 2f, iron);
      }
      else
      {
        Raylib.DrawLineEx(new Vector2(x + balW - 6f, by), new Vector2(x + 6f, nextY), 2f, iron);
      }
    }
  }

  private static void DrawBuildingNeonSigns(Platform p, Color primaryAccent, float clock)
  {
    // 1. Protruding vertical Japanese/Cyberpunk neon blade signs hanging over the street abyss!
    DrawVerticalStreetBladeSign(
        anchorX: p.X,
        wallSide: -1,
        topY: p.Y + 42f,
        width: 28f,
        height: 112f,
        accent: RenderPalette.NeonCrimson,
        seed: (int)p.X,
        clock: clock);

    if (p.Width >= 320f)
    {
      DrawVerticalStreetBladeSign(
          anchorX: p.X + p.Width,
          wallSide: 1,
          topY: p.Y + 172f,
          width: 30f,
          height: 126f,
          accent: RenderPalette.NeonCyan,
          seed: (int)(p.X + 77f),
          clock: clock);
    }

    // 2. Horizontal corporate storefront / upper-facade neon marquee built flush into upper level
    if (p.Width >= 280f)
    {
      int labelIdx = Math.Abs((int)(p.X / 150f)) % TowerCodes.Length;
      string code = TowerCodes[labelIdx];
      float signW = Math.Min(154f, p.Width - 68f);
      float signX = p.X + 26f;
      float signY = p.Y + 26f;
      float flicker = MathF.Sin((clock * 11f) + p.X) > -0.88f ? 1f : 0.45f;

      Raylib.DrawRectangle((int)signX, (int)signY, (int)signW, 24, new Color(8, 12, 22, 245));
      Raylib.BeginBlendMode(BlendMode.Additive);
      Raylib.DrawRectangle((int)signX - 3, (int)signY - 3, (int)signW + 6, 30, RenderPalette.WithAlpha(primaryAccent, 0.14f * flicker));
      Raylib.EndBlendMode();
      Raylib.DrawRectangleLines((int)signX, (int)signY, (int)signW, 24, RenderPalette.WithAlpha(primaryAccent, 0.85f * flicker));
      Raylib.DrawText(code, (int)signX + 10, (int)signY + 6, 13, RenderPalette.WithAlpha(Color.White, 0.92f * flicker));
    }
  }

  private static void DrawVerticalStreetBladeSign(
      float anchorX,
      int wallSide,
      float topY,
      float width,
      float height,
      Color accent,
      int seed,
      float clock)
  {
    float gap = 10f;
    float sx = wallSide < 0 ? anchorX - gap - width : anchorX + gap;
    float flicker = MathF.Sin((clock * 14f) + seed) > -0.85f ? 1f : 0.32f;

    // Steel mounting trusses bolted directly to skyscraper corner
    Color bracket = new(36, 48, 70, 255);
    float wallX = anchorX;
    float signInnerX = wallSide < 0 ? sx + width : sx;
    Raylib.DrawLineEx(new Vector2(wallX, topY + 14f), new Vector2(signInnerX, topY + 14f), 3f, bracket);
    Raylib.DrawLineEx(new Vector2(wallX, topY + height - 14f), new Vector2(signInnerX, topY + height - 14f), 3f, bracket);

    // Dark armored signboard box + glowing neon perimeter tube
    Raylib.DrawRectangle((int)sx, (int)topY, (int)width, (int)height, new Color(10, 14, 24, 248));
    Raylib.BeginBlendMode(BlendMode.Additive);
    Raylib.DrawRectangle((int)sx - 5, (int)topY - 5, (int)width + 10, (int)height + 10, RenderPalette.WithAlpha(accent, 0.16f * flicker));
    Raylib.EndBlendMode();
    Raylib.DrawRectangleLines((int)sx, (int)topY, (int)width, (int)height, RenderPalette.WithAlpha(accent, 0.90f * flicker));

    // Geometric cyber-Japanese neon glyph strokes vertically down the board
    Raylib.BeginBlendMode(BlendMode.Additive);
    int rows = (int)((height - 20f) / 21f);
    for (int i = 0; i < rows; i++)
    {
      float gy = topY + 14f + (i * 21f);
      float cx = sx + (width * 0.5f);
      int variant = Math.Abs(seed + (i * 19)) % 4;
      Color tube = RenderPalette.WithAlpha(accent, 0.92f * flicker);
      Color core = RenderPalette.WithAlpha(Color.White, 0.72f * flicker);

      // Stylized glowing katakana/kanji geometric neon tube glyphs
      Raylib.DrawLineEx(new Vector2(cx - 7f, gy), new Vector2(cx + 7f, gy), 2.5f, tube);
      if (variant == 0)
      {
        Raylib.DrawLineEx(new Vector2(cx, gy - 4f), new Vector2(cx, gy + 9f), 2.5f, tube);
        Raylib.DrawLineEx(new Vector2(cx - 5f, gy + 6f), new Vector2(cx + 6f, gy + 6f), 1.8f, core);
      }
      else if (variant == 1)
      {
        Raylib.DrawRectangleLines((int)(cx - 6f), (int)(gy + 2f), 12, 8, tube);
        Raylib.DrawLineEx(new Vector2(cx - 3f, gy + 6f), new Vector2(cx + 3f, gy + 6f), 1.5f, core);
      }
      else if (variant == 2)
      {
        Raylib.DrawLineEx(new Vector2(cx - 6f, gy + 3f), new Vector2(cx + 6f, gy + 9f), 2.2f, tube);
        Raylib.DrawLineEx(new Vector2(cx + 6f, gy + 3f), new Vector2(cx - 6f, gy + 9f), 2.2f, core);
      }
      else
      {
        Raylib.DrawLineEx(new Vector2(cx - 5f, gy + 2f), new Vector2(cx - 5f, gy + 9f), 2.2f, tube);
        Raylib.DrawLineEx(new Vector2(cx + 5f, gy + 2f), new Vector2(cx + 5f, gy + 9f), 2.2f, core);
      }
    }
    Raylib.EndBlendMode();
  }

  private static void DrawRooftopMachinery(Platform p, float clock)
  {
    if (p.Width < 260f) return;

    // Industrial HVAC chiller unit with spinning ventilation louver shadow
    float vx = p.X + 42f;
    float vy = p.Y - 24f;
    Raylib.DrawRectangle((int)vx, (int)vy, 42, 24, new Color(18, 25, 38, 250));
    Raylib.DrawRectangleLines((int)vx, (int)vy, 42, 24, new Color(48, 66, 94, 230));
    for (int i = 0; i < 4; i++)
    {
      Raylib.DrawLine((int)vx + 6, (int)vy + 5 + (i * 5), (int)vx + 36, (int)vy + 5 + (i * 5), new Color(34, 48, 70, 255));
    }

    // Background steel rooftop billboard scaffolding on wider buildings (sits behind characters)
    if (p.Width >= 340f)
    {
      float bx = p.X + p.Width - 165f;
      float by = p.Y - 82f;
      float bw = 112f;
      float bh = 46f;
      Color strut = new(24, 34, 50, 225);
      Raylib.DrawLineEx(new Vector2(bx + 14f, p.Y), new Vector2(bx + 14f, by + bh), 2.5f, strut);
      Raylib.DrawLineEx(new Vector2(bx + bw - 14f, p.Y), new Vector2(bx + bw - 14f, by + bh), 2.5f, strut);
      Raylib.DrawLineEx(new Vector2(bx + 14f, p.Y), new Vector2(bx + bw - 14f, by + bh), 1.5f, strut);

      Color adAccent = ((int)p.X % 2 == 0) ? RenderPalette.NeonCyan : RenderPalette.NeonMagenta;
      Raylib.DrawRectangle((int)bx, (int)by, (int)bw, (int)bh, new Color(10, 15, 26, 220));
      Raylib.DrawRectangleLines((int)bx, (int)by, (int)bw, (int)bh, RenderPalette.WithAlpha(adAccent, 0.45f));

      Raylib.BeginBlendMode(BlendMode.Additive);
      float scan = 0.7f + (0.3f * MathF.Sin((clock * 5f) + bx));
      Raylib.DrawRectangleGradientH((int)bx + 4, (int)by + 4, (int)bw - 8, (int)bh - 8, RenderPalette.WithAlpha(adAccent, 0.14f * scan), Color.Blank);
      Raylib.DrawPolyLinesEx(new Vector2(bx + 26f, by + 23f), 6, 12f, clock * 35f, 1.5f, RenderPalette.WithAlpha(adAccent, 0.55f));
      Raylib.DrawText("NEURAL CORP", (int)bx + 44, (int)by + 18, 10, RenderPalette.WithAlpha(Color.White, 0.62f));
      Raylib.EndBlendMode();
    }

    // Tall corporate antenna mast with pulsing crimson aircraft beacon
    float ax = p.X + p.Width - 32f;
    Raylib.DrawLineEx(new Vector2(ax, p.Y), new Vector2(ax, p.Y - 68f), 2.5f, new Color(38, 50, 72, 235));
    Raylib.DrawLineEx(new Vector2(ax - 9f, p.Y - 46f), new Vector2(ax + 9f, p.Y - 46f), 1.6f, new Color(46, 62, 88, 220));
    float beacon = MathF.Sin((clock * 3.8f) + p.X) > 0.15f ? 1f : 0.25f;
    Raylib.BeginBlendMode(BlendMode.Additive);
    Raylib.DrawCircleV(new Vector2(ax, p.Y - 70f), 8f * beacon, RenderPalette.WithAlpha(RenderPalette.NeonCrimson, 0.48f * beacon));
    Raylib.EndBlendMode();
    Raylib.DrawCircleV(new Vector2(ax, p.Y - 70f), 2.6f, RenderPalette.WithAlpha(RenderPalette.NeonCrimson, beacon));
  }

  private static void DrawPenthouseCommsTower(Platform p, float clock)
  {
    Raylib.DrawRectangleGradientV((int)p.X, (int)p.Y, (int)p.Width, (int)p.Height, new Color(22, 31, 48, 255), new Color(12, 18, 30, 255));
    Raylib.DrawRectangle((int)p.X, (int)p.Y, 4, (int)p.Height, new Color(42, 58, 84, 255));
    Raylib.DrawRectangle((int)(p.X + p.Width - 4f), (int)p.Y, 4, (int)p.Height, new Color(42, 58, 84, 255));
    Raylib.DrawRectangle((int)p.X - 3, (int)p.Y, (int)p.Width + 6, 5, RenderPalette.NeonCyan);

    // Lit elevator stairwell windows & diagonal steel X-bracing
    for (float y = p.Y + 18f; y < p.Y + p.Height - 24f; y += 28f)
    {
      Raylib.DrawRectangle((int)p.X + 10, (int)y, (int)p.Width - 20, 14, RenderPalette.WithAlpha(RenderPalette.ElectricBlue, 0.25f));
      Raylib.DrawRectangleLines((int)p.X + 10, (int)y, (int)p.Width - 20, 14, new Color(44, 62, 92, 220));
    }

    float blink = 0.55f + (0.45f * MathF.Sin(clock * 4.5f));
    Raylib.DrawRectangle((int)p.X + 3, (int)p.Y + 14, 3, (int)p.Height - 28, RenderPalette.WithAlpha(RenderPalette.NeonCyan, 0.65f * blink));
  }

  private static void DrawGuardRailing(float startX, float deckY, float width)
  {
    if (width < 40f) return;

    Color railSteel = new(36, 48, 70, 220);
    float topRailY = deckY - 19f;
    float midRailY = deckY - 10f;
    Raylib.DrawLineEx(new Vector2(startX, topRailY), new Vector2(startX + width, topRailY), 2f, railSteel);
    Raylib.DrawLineEx(new Vector2(startX, midRailY), new Vector2(startX + width, midRailY), 1.4f, RenderPalette.WithAlpha(railSteel, (byte)170));

    for (float x = startX; x <= startX + width; x += 38f)
    {
      Raylib.DrawLineEx(new Vector2(x, topRailY), new Vector2(x, deckY), 2f, railSteel);
    }
  }

  private static void DrawMagRailPlatform(Platform p, float clock)
  {
    var beamRect = new Rectangle(p.X, p.Y, p.Width, p.Height);
    Raylib.DrawRectangle((int)beamRect.X, (int)beamRect.Y, (int)beamRect.Width, (int)beamRect.Height, new Color(16, 22, 36, 248));
    Raylib.DrawRectangle((int)p.X - 2, (int)p.Y, (int)p.Width + 4, 4, RenderPalette.NeonMagenta);
    Raylib.DrawRectangle((int)p.X, (int)p.Y + 5, (int)p.Width, 3, new Color(46, 58, 84, 255));
    Raylib.DrawRectangle((int)p.X, (int)(p.Y + p.Height - 3f), (int)p.Width, 3, RenderPalette.WithAlpha(RenderPalette.ElectricBlue, (byte)165));

    for (float x = p.X + 8f; x + 22f < p.X + p.Width; x += 26f)
    {
      Raylib.DrawLineEx(new Vector2(x, p.Y + 7f), new Vector2(x + 14f, p.Y + p.Height - 3f), 2f, new Color(42, 52, 76, 255));
    }

    Raylib.BeginBlendMode(BlendMode.Additive);
    for (float px = p.X + 36f; px < p.X + p.Width - 24f; px += 92f)
    {
      Raylib.DrawRectangle((int)px - 9, (int)(p.Y + p.Height), 18, 4, RenderPalette.NeonCyan);
      RenderPalette.DrawSoftQuad(
          new Vector2(px - 8f, p.Y + p.Height + 2f),
          new Vector2(px + 8f, p.Y + p.Height + 2f),
          new Vector2(px + 20f, p.Y + p.Height + 28f),
          new Vector2(px - 20f, p.Y + p.Height + 28f),
          RenderPalette.WithAlpha(RenderPalette.NeonCyan, 0.14f));
    }

    float pulseSpan = Math.Max(40f, p.Width - 20f);
    float pulseX = p.X + ((clock * 270f) % pulseSpan);
    Raylib.DrawRectangleGradientH((int)Math.Max(p.X, pulseX - 38f), (int)p.Y - 1, 38, 4, Color.Blank, RenderPalette.WithAlpha(RenderPalette.NeonCyan, 0.85f));
    Raylib.DrawRectangle((int)pulseX, (int)p.Y - 1, 14, 4, Color.White);
    Raylib.EndBlendMode();
  }

  private static void DrawExtractionPad(Platform p, float clock)
  {
    DrawSkyscraperPlatform(p, clock);

    for (float x = p.X + 22f; x < p.X + p.Width - 34f; x += 28f)
    {
      Raylib.DrawLineEx(new Vector2(x, p.Y + 2f), new Vector2(x + 12f, p.Y + 10f), 4f, RenderPalette.NeonAmber);
    }

    float padCenterX = p.X + (p.Width * 0.5f);
    float padTopY = p.Y;
    float pulse = 0.72f + (0.28f * MathF.Sin(clock * 4.5f));

    Raylib.BeginBlendMode(BlendMode.Additive);
    RenderPalette.DrawSoftQuad(
        new Vector2(padCenterX - 68f, padTopY),
        new Vector2(padCenterX + 68f, padTopY),
        new Vector2(padCenterX + 102f, padTopY - 260f),
        new Vector2(padCenterX - 102f, padTopY - 260f),
        RenderPalette.WithAlpha(RenderPalette.NeonCyan, 0.14f * pulse));

    RenderPalette.DrawSoftQuad(
        new Vector2(padCenterX - 24f, padTopY),
        new Vector2(padCenterX + 24f, padTopY),
        new Vector2(padCenterX + 36f, padTopY - 260f),
        new Vector2(padCenterX - 36f, padTopY - 260f),
        RenderPalette.WithAlpha(RenderPalette.ElectricBlue, 0.18f * pulse));
    Raylib.EndBlendMode();

    foreach (float side in (ReadOnlySpan<float>)[-72f, 72f])
    {
      float px = padCenterX + side;
      Raylib.DrawRectangle((int)px - 4, (int)padTopY - 42, 8, 42, new Color(24, 34, 52, 255));
      Raylib.DrawCircleV(new Vector2(px, padTopY - 45f), 4f, RenderPalette.NeonCyan);
    }

    Raylib.DrawText("EXTRACTION // APEX HELIPAD", (int)padCenterX - 106, (int)padTopY - 28, 15, RenderPalette.NeonCyan);
  }

  private static void DrawOverloadedNode(RectF r, Color accent, float flashTimer, float clock)
  {
    Raylib.DrawRectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(10, 14, 24, 200));
    Raylib.DrawRectangleLines((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(75, 86, 108, 175));

    if (MathF.Sin(clock * 48f) > 0.7f)
    {
      Raylib.DrawText("EMP", (int)r.X + 28, (int)r.Y + 10, 14, RenderPalette.WithAlpha(accent, (byte)95));
    }

    if (flashTimer > 0f)
    {
      float t = 1f - Math.Clamp(flashTimer / 0.45f, 0f, 1f);
      float radius = 24f + (GameConfig.OverloadExplosionRadius * 0.92f * t);
      float fade = 1f - t;

      Raylib.BeginBlendMode(BlendMode.Additive);
      Raylib.DrawCircleV(new Vector2(r.CenterX, r.CenterY), radius * 0.35f, RenderPalette.WithAlpha(RenderPalette.NeonAmber, 0.55f * fade));
      Raylib.DrawCircleLines((int)r.CenterX, (int)r.CenterY, radius, RenderPalette.WithAlpha(RenderPalette.NeonCyan, fade));
      Raylib.DrawCircleLines((int)r.CenterX, (int)r.CenterY, radius * 0.75f, RenderPalette.WithAlpha(Color.White, 0.85f * fade));
      Raylib.EndBlendMode();
    }
  }
}
