using System.Numerics;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders detailed cyberpunk rooftops, steel trusses, Japanese corporate eaves, mag-rail gantries, and holographic signs.</summary>
internal static class CityArchitectureRenderer
{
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
          DrawRooftopPlatform(p, clock);
          break;
      }
    }
  }

  public static void DrawHolographicSigns(GameWorld world, float clock)
  {
    foreach (var sign in world.Signs)
    {
      var r = sign.Bounds;
      var accent = RenderPalette.ParseHex(sign.AccentHex);

      // Physical emitter projector bar anchored below the holographic frame
      float barW = r.Width * 0.72f;
      float barX = r.CenterX - (barW * 0.5f);
      float barY = r.Bottom + 10f;
      Raylib.DrawRectangle((int)barX, (int)barY, (int)barW, 7, new Color(18, 24, 38, 245));
      Raylib.DrawRectangleLines((int)barX, (int)barY, (int)barW, 7, RenderPalette.WithAlpha(accent, (byte)130));

      if (sign.Overloaded)
      {
        DrawOverloadedSign(r, barX, barY, barW, accent, sign.FlashTimer, clock);
        continue;
      }

      // Holographic flicker & subtle vertical levitation bob
      float holoBob = MathF.Sin((clock * 3.4f) + (r.X * 0.02f)) * 2.2f;
      float shimmer = 0.85f + (0.15f * MathF.Sin((clock * 19f) + r.X));
      var holoRect = new Rectangle(r.X, r.Y + holoBob, r.Width, r.Height);

      Raylib.BeginBlendMode(BlendMode.Additive);

      // Upward holographic projection light beam from emitter bar
      RenderPalette.DrawSoftQuad(
          new Vector2(barX + 6f, barY),
          new Vector2(barX + barW - 6f, barY),
          new Vector2(holoRect.X + holoRect.Width, holoRect.Y + holoRect.Height),
          new Vector2(holoRect.X, holoRect.Y + holoRect.Height),
          RenderPalette.WithAlpha(accent, 0.14f * shimmer));

      // Translucent holographic core wash & scrolling scanline band
      Raylib.DrawRectangleGradientV(
          (int)holoRect.X,
          (int)holoRect.Y,
          (int)holoRect.Width,
          (int)holoRect.Height,
          RenderPalette.WithAlpha(accent, 0.24f * shimmer),
          RenderPalette.WithAlpha(accent, 0.07f));

      float scanY = holoRect.Y + (((clock * 46f) + (r.X * 0.1f)) % Math.Max(8f, holoRect.Height - 4f));
      Raylib.DrawRectangle((int)holoRect.X + 2, (int)scanY, (int)holoRect.Width - 4, 3, RenderPalette.WithAlpha(Color.White, 0.34f));

      Raylib.EndBlendMode();

      // Corner targeting brackets & holographic emitter diode
      DrawCornerBrackets(holoRect, 9f, RenderPalette.WithAlpha(accent, 0.92f));
      Raylib.DrawCircleV(new Vector2(r.CenterX, barY + 2f), 3.5f, accent);

      // Rotating geometric corporate crest icon + chromatic text glow
      float crestX = holoRect.X + 18f;
      float crestY = holoRect.Y + (holoRect.Height * 0.5f);
      Raylib.DrawPolyLinesEx(new Vector2(crestX, crestY), 4, 8f, clock * 55f, 1.8f, accent);
      Raylib.DrawText(sign.Label, (int)holoRect.X + 33, (int)holoRect.Y + 14, 17, RenderPalette.WithAlpha(accent, 0.55f));
      Raylib.DrawText(sign.Label, (int)holoRect.X + 32, (int)holoRect.Y + 13, 17, Color.White);
    }
  }

  private static void DrawRooftopPlatform(Platform p, float clock)
  {
    bool isThinWallTower = p.Width < 90f && p.Height > p.Width;
    if (isThinWallTower)
    {
      DrawVerticalWallPylon(p, clock);
      return;
    }

    // Background steel safety railing along rooftop parapet
    DrawGuardRailing(p.X + 14f, p.Y, p.Width - 28f);

    // Main reinforced obsidian concrete & brushed gunmetal architectural deck
    var deckRect = new Rectangle(p.X, p.Y, p.Width, p.Height);
    Raylib.DrawRectangleGradientV(
        (int)deckRect.X,
        (int)deckRect.Y,
        (int)deckRect.Width,
        (int)Math.Min(160f, deckRect.Height),
        new Color(18, 25, 40, 255),
        new Color(7, 10, 18, 255));
    if (deckRect.Height > 160f)
    {
      Raylib.DrawRectangle((int)deckRect.X, (int)deckRect.Y + 160, (int)deckRect.Width, (int)deckRect.Height - 160, new Color(6, 8, 15, 255));
    }

    // Beveled metallic cornice ledge & rain-slick cyan/blue specular edge
    Raylib.DrawRectangle((int)p.X - 3, (int)p.Y, (int)p.Width + 6, 8, new Color(28, 38, 58, 255));
    Raylib.DrawRectangle((int)p.X - 3, (int)p.Y, (int)p.Width + 6, 2, RenderPalette.ElectricBlue);
    Raylib.DrawRectangle((int)p.X, (int)p.Y + 8, (int)p.Width, 12, new Color(11, 15, 25, 255));

    // Exposed horizontal conduit pipes & diagonal structural X-truss girder bay
    float trussTop = p.Y + 22f;
    float trussH = Math.Min(48f, p.Height - 28f);
    if (trussH >= 20f)
    {
      Raylib.DrawRectangle((int)p.X, (int)trussTop, (int)p.Width, 3, new Color(34, 44, 66, 255));
      Raylib.DrawRectangle((int)p.X, (int)(trussTop + trussH), (int)p.Width, 4, new Color(24, 32, 48, 255));

      float bayW = 56f;
      for (float bx = p.X + 8f; bx + bayW <= p.X + p.Width - 6f; bx += bayW)
      {
        var a = new Vector2(bx, trussTop + 2f);
        var b = new Vector2(bx + bayW, trussTop + trussH);
        var c = new Vector2(bx + bayW, trussTop + 2f);
        var d = new Vector2(bx, trussTop + trussH);
        Color girderColor = new(32, 42, 62, 235);
        Raylib.DrawLineEx(a, b, 2.2f, girderColor);
        Raylib.DrawLineEx(c, d, 2.2f, girderColor);
        Raylib.DrawLineEx(new Vector2(bx, trussTop), new Vector2(bx, trussTop + trussH), 2.5f, new Color(22, 29, 44, 255));
      }
    }

    // Lower armored facade panels & subtle recessed maintenance strips
    for (float px = p.X + 26f; px < p.X + p.Width - 64f; px += 110f)
    {
      Raylib.DrawRectangle((int)px, (int)p.Y + 84, 72, 44, new Color(12, 16, 28, 245));
      Raylib.DrawRectangleLines((int)px, (int)p.Y + 84, 72, 44, new Color(34, 48, 72, 190));
      Raylib.DrawRectangle((int)px + 8, (int)p.Y + 94, 22, 3, RenderPalette.WithAlpha(RenderPalette.NeonCyan, (byte)115));
      Raylib.DrawRectangle((int)px + 38, (int)p.Y + 94, 10, 3, RenderPalette.WithAlpha(RenderPalette.NeonCrimson, (byte)135));
    }

    // Rooftop details: glowing rain reflections, industrial exhaust vents, & Japanese corporate lanterns
    DrawRooftopProps(p, clock);
  }

  private static void DrawVerticalWallPylon(Platform p, float clock)
  {
    Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, (int)p.Height, new Color(15, 22, 36, 255));
    Raylib.DrawRectangle((int)p.X, (int)p.Y, 4, (int)p.Height, new Color(40, 56, 82, 255));
    Raylib.DrawRectangle((int)(p.X + p.Width - 4), (int)p.Y, 4, (int)p.Height, new Color(40, 56, 82, 255));
    Raylib.DrawRectangle((int)p.X - 2, (int)p.Y, (int)p.Width + 4, 4, RenderPalette.NeonCyan);

    for (float y = p.Y + 18f; y < p.Y + p.Height - 16f; y += 26f)
    {
      Raylib.DrawLineEx(new Vector2(p.X + 6f, y), new Vector2(p.X + p.Width - 6f, y + 14f), 2f, new Color(32, 44, 66, 255));
    }

    // Wall-jump grip neon chevrons
    float blink = 0.55f + (0.45f * MathF.Sin(clock * 4.5f));
    Raylib.DrawRectangle((int)p.X + 3, (int)p.Y + 14, 3, (int)p.Height - 28, RenderPalette.WithAlpha(RenderPalette.NeonCyan, 0.55f * blink));
  }

  private static void DrawGuardRailing(float startX, float deckY, float width)
  {
    if (width < 40f) return;

    Color railSteel = new(34, 45, 65, 215);
    float topRailY = deckY - 19f;
    float midRailY = deckY - 10f;
    Raylib.DrawLineEx(new Vector2(startX, topRailY), new Vector2(startX + width, topRailY), 2f, railSteel);
    Raylib.DrawLineEx(new Vector2(startX, midRailY), new Vector2(startX + width, midRailY), 1.4f, RenderPalette.WithAlpha(railSteel, (byte)170));

    for (float x = startX; x <= startX + width; x += 38f)
    {
      Raylib.DrawLineEx(new Vector2(x, topRailY), new Vector2(x, deckY), 2f, railSteel);
    }
  }

  private static void DrawRooftopProps(Platform p, float clock)
  {
    // Wet neon puddle specular sheen along the walkable edge
    Raylib.BeginBlendMode(BlendMode.Additive);
    for (float x = p.X + 44f; x < p.X + p.Width - 80f; x += 155f)
    {
      Color glow = ((int)x % 2 == 0) ? RenderPalette.NeonCyan : RenderPalette.NeonMagenta;
      Raylib.DrawRectangleGradientH((int)x, (int)p.Y - 1, 58, 3, Color.Blank, RenderPalette.WithAlpha(glow, 0.35f));
    }
    Raylib.EndBlendMode();

    // HVAC / industrial vent unit + antenna beacon near left edge of wider rooftops
    if (p.Width >= 260f)
    {
      float vx = p.X + 42f;
      float vy = p.Y - 22f;
      Raylib.DrawRectangle((int)vx, (int)vy, 38, 22, new Color(18, 24, 36, 245));
      Raylib.DrawRectangleLines((int)vx, (int)vy, 38, 22, new Color(46, 62, 88, 220));
      for (int i = 0; i < 4; i++)
      {
        Raylib.DrawLine((int)vx + 6, (int)vy + 5 + (i * 4), (int)vx + 32, (int)vy + 5 + (i * 4), new Color(36, 48, 70, 255));
      }

      // Tall corporate antenna mast with pulsing crimson aircraft beacon
      float ax = p.X + p.Width - 36f;
      Raylib.DrawLineEx(new Vector2(ax, p.Y), new Vector2(ax, p.Y - 68f), 2.5f, new Color(38, 50, 72, 235));
      Raylib.DrawLineEx(new Vector2(ax - 9f, p.Y - 46f), new Vector2(ax + 9f, p.Y - 46f), 1.6f, new Color(46, 62, 88, 220));
      float beacon = MathF.Sin((clock * 3.8f) + p.X) > 0.15f ? 1f : 0.25f;
      Raylib.BeginBlendMode(BlendMode.Additive);
      Raylib.DrawCircleV(new Vector2(ax, p.Y - 70f), 8f * beacon, RenderPalette.WithAlpha(RenderPalette.NeonCrimson, 0.45f * beacon));
      Raylib.EndBlendMode();
      Raylib.DrawCircleV(new Vector2(ax, p.Y - 70f), 2.6f, RenderPalette.WithAlpha(RenderPalette.NeonCrimson, beacon));
    }

    // Swaying Japanese-cyberpunk crimson paper lanterns hanging from rooftop eaves
    if (p.Width >= 340f)
    {
      for (float lx = p.X + 120f; lx < p.X + p.Width - 90f; lx += 190f)
      {
        float sway = MathF.Sin((clock * 2.1f) + (lx * 0.05f)) * 2.4f;
        float anchorY = p.Y + 14f;
        float bulbY = anchorY + 16f;
        Raylib.DrawLineEx(new Vector2(lx, anchorY), new Vector2(lx + sway, bulbY - 5f), 1.5f, new Color(60, 42, 46, 255));

        Raylib.BeginBlendMode(BlendMode.Additive);
        Raylib.DrawCircleV(new Vector2(lx + sway, bulbY), 17f, RenderPalette.WithAlpha(RenderPalette.LanternRed, 0.28f));
        Raylib.EndBlendMode();

        Raylib.DrawEllipse((int)(lx + sway), (int)bulbY, 6f, 8f, RenderPalette.LanternRed);
        Raylib.DrawEllipse((int)(lx + sway), (int)bulbY, 3f, 5f, new Color(255, 198, 120, 235));
      }
    }
  }

  private static void DrawMagRailPlatform(Platform p, float clock)
  {
    // Heavy steel electromagnetic bridge deck with lattice underside
    var beamRect = new Rectangle(p.X, p.Y, p.Width, p.Height);
    Raylib.DrawRectangle((int)beamRect.X, (int)beamRect.Y, (int)beamRect.Width, (int)beamRect.Height, new Color(16, 22, 36, 248));
    Raylib.DrawRectangle((int)p.X - 2, (int)p.Y, (int)p.Width + 4, 4, RenderPalette.NeonMagenta);
    Raylib.DrawRectangle((int)p.X, (int)p.Y + 5, (int)p.Width, 3, new Color(46, 58, 84, 255));
    Raylib.DrawRectangle((int)p.X, (int)(p.Y + p.Height - 3f), (int)p.Width, 3, RenderPalette.WithAlpha(RenderPalette.ElectricBlue, (byte)165));

    // Diagonal girder truss ribs across bridge span
    for (float x = p.X + 8f; x + 22f < p.X + p.Width; x += 26f)
    {
      Raylib.DrawLineEx(new Vector2(x, p.Y + 7f), new Vector2(x + 14f, p.Y + p.Height - 3f), 2f, new Color(42, 52, 76, 255));
    }

    // Repulsor thruster pods casting soft cyan levitation glow downward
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

    // Traveling magnetic pulse packet with fading wake
    float pulseSpan = Math.Max(40f, p.Width - 20f);
    float pulseX = p.X + ((clock * 270f) % pulseSpan);
    Raylib.DrawRectangleGradientH((int)Math.Max(p.X, pulseX - 38f), (int)p.Y - 1, 38, 4, Color.Blank, RenderPalette.WithAlpha(RenderPalette.NeonCyan, 0.85f));
    Raylib.DrawRectangle((int)pulseX, (int)p.Y - 1, 14, 4, Color.White);
    Raylib.EndBlendMode();
  }

  private static void DrawExtractionPad(Platform p, float clock)
  {
    DrawRooftopPlatform(p, clock);

    // Hazard-chevron landing stripe along extraction pad top
    for (float x = p.X + 22f; x < p.X + p.Width - 34f; x += 28f)
    {
      Raylib.DrawLineEx(new Vector2(x, p.Y + 2f), new Vector2(x + 12f, p.Y + 10f), 4f, RenderPalette.NeonAmber);
    }

    // Vertical volumetric extraction beacon cone & rising telemetry pulses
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

    // Twin armored beacon pylons flanking extraction pad
    foreach (float side in (ReadOnlySpan<float>)[-72f, 72f])
    {
      float px = padCenterX + side;
      Raylib.DrawRectangle((int)px - 4, (int)padTopY - 42, 8, 42, new Color(24, 34, 52, 255));
      Raylib.DrawCircleV(new Vector2(px, padTopY - 45f), 4f, RenderPalette.NeonCyan);
    }

    Raylib.DrawText("EXTRACTION // APEX HELIPAD", (int)padCenterX - 106, (int)padTopY - 28, 15, RenderPalette.NeonCyan);
  }

  private static void DrawOverloadedSign(
      RectF r,
      float barX,
      float barY,
      float barW,
      Color accent,
      float flashTimer,
      float clock)
  {
    Raylib.DrawRectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(10, 14, 24, 155));
    DrawCornerBrackets(new Rectangle(r.X, r.Y, r.Width, r.Height), 7f, new Color(75, 86, 108, 175));

    // Flickering dead hologram text + EMP overload shockwave ring
    if (MathF.Sin(clock * 48f) > 0.7f)
    {
      Raylib.DrawText("OFFLINE // EMP", (int)r.X + 12, (int)r.Y + 14, 14, RenderPalette.WithAlpha(accent, (byte)95));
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

    _ = barX;
    _ = barY;
    _ = barW;
  }

  private static void DrawCornerBrackets(Rectangle rect, float armLen, Color color)
  {
    float x0 = rect.X;
    float y0 = rect.Y;
    float x1 = rect.X + rect.Width;
    float y1 = rect.Y + rect.Height;

    Raylib.DrawLineEx(new Vector2(x0, y0), new Vector2(x0 + armLen, y0), 2f, color);
    Raylib.DrawLineEx(new Vector2(x0, y0), new Vector2(x0, y0 + armLen), 2f, color);

    Raylib.DrawLineEx(new Vector2(x1 - armLen, y0), new Vector2(x1, y0), 2f, color);
    Raylib.DrawLineEx(new Vector2(x1, y0), new Vector2(x1, y0 + armLen), 2f, color);

    Raylib.DrawLineEx(new Vector2(x0, y1), new Vector2(x0 + armLen, y1), 2f, color);
    Raylib.DrawLineEx(new Vector2(x0, y1 - armLen), new Vector2(x0, y1), 2f, color);

    Raylib.DrawLineEx(new Vector2(x1 - armLen, y1), new Vector2(x1, y1), 2f, color);
    Raylib.DrawLineEx(new Vector2(x1, y1 - armLen), new Vector2(x1, y1), 2f, color);
  }
}
