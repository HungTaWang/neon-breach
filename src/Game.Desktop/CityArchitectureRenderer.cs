using System.Numerics;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders photorealistic textured skyscrapers, brushed-titanium rooftops, mag-rail decks, and optical lighting.</summary>
internal static class CityArchitectureRenderer
{
  private static readonly string[] TowerLabels = ["APEX // SEC-01", "HELIOS CORP", "K-DYNAMICS", "NEXUS TOWER", "ORBITAL BAY"];

  public static void DrawPlatforms(
      GameWorld world,
      float clock,
      Texture2D facadeTex,
      Texture2D rooftopTrimTex,
      Texture2D magrailTex,
      Texture2D glowTex,
      Texture2D flareTex)
  {
    foreach (var p in world.Platforms)
    {
      switch (p.Kind)
      {
        case PlatformKind.MagRail:
          DrawMagRailPlatform(p, clock, magrailTex, glowTex, flareTex);
          break;
        case PlatformKind.ExtractionPad:
          DrawExtractionPad(p, clock, facadeTex, rooftopTrimTex, glowTex, flareTex);
          break;
        default:
          DrawSkyscraperPlatform(p, clock, facadeTex, rooftopTrimTex, glowTex, flareTex);
          break;
      }
    }
  }

  public static void DrawFacadeNodes(GameWorld world, float clock, Texture2D glowTex, Texture2D flareTex)
  {
    foreach (var sign in world.Signs)
    {
      var r = sign.Bounds;
      var accent = RenderPalette.ParseHex(sign.AccentHex);

      // Flush dark brushed-steel junction housing embedded cleanly in skyscraper facade
      Raylib.DrawRectangle((int)r.X - 4, (int)r.Y - 3, (int)r.Width + 8, (int)r.Height + 6, new Color(12, 18, 28, 245));
      Raylib.DrawRectangleLines((int)r.X - 4, (int)r.Y - 3, (int)r.Width + 8, (int)r.Height + 6, new Color(48, 66, 88, 210));

      if (sign.Overloaded)
      {
        DrawOverloadedNode(r, sign.FlashTimer, clock, glowTex, flareTex);
        continue;
      }

      float pulse = 0.75f + (0.25f * MathF.Sin((clock * 4.2f) + r.X));
      Color diodeColor = Color.Equals(accent, Color.White) ? RenderPalette.CryoCyan : accent;

      Raylib.DrawRectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(9, 14, 22, 245));
      Raylib.DrawRectangle((int)r.X, (int)r.Y, 3, (int)r.Height, RenderPalette.WithAlpha(diodeColor, 0.85f * pulse));

      Raylib.BeginBlendMode(BlendMode.Additive);
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2(r.X + 12f, r.CenterY), 14f, RenderPalette.WithAlpha(diodeColor, 0.32f * pulse));
      Raylib.EndBlendMode();

      Raylib.DrawText(sign.Label, (int)r.X + 20, (int)r.Y + 10, 13, new Color(210, 228, 242, 230));
    }
  }

  private static void DrawSkyscraperPlatform(
      Platform p,
      float clock,
      Texture2D facadeTex,
      Texture2D rooftopTrimTex,
      Texture2D glowTex,
      Texture2D flareTex)
  {
    bool isWallPenthouse = p.Width < 90f && p.Height > p.Width;
    if (isWallPenthouse)
    {
      DrawPenthouseShaft(p, clock, facadeTex, glowTex);
      return;
    }

    float visualHeight = MathF.Max(p.Height, 580f);

    // Subtle dark brushed-steel safety rail & industrial rooftop vents behind player
    DrawGuardRailing(p.X + 14f, p.Y, p.Width - 28f);
    DrawRooftopFixtures(p, clock, glowTex);

    // 1. Tile photorealistic glass curtain-wall texture seamlessly from top to bottom
    DrawTiledCurtainWall(facadeTex, p.X, p.Y + 54f, p.Width, visualHeight - 54f);

    // 2. Tile brushed anodized titanium parapet & recessed cryo LED cove at rooftop top
    DrawHorizontalTiledTexture(rooftopTrimTex, p.X, p.Y, p.Width, 76f);

    // 3. Architectural vertical corner pilasters (lit left rim & shadowed right edge)
    Raylib.DrawRectangle((int)p.X, (int)p.Y, 6, (int)visualHeight, new Color(24, 34, 48, 240));
    Raylib.DrawLine((int)p.X, (int)p.Y, (int)p.X, (int)(p.Y + visualHeight), new Color(115, 165, 198, 120));
    Raylib.DrawRectangle((int)(p.X + p.Width - 7f), (int)p.Y, 7, (int)visualHeight, new Color(8, 12, 20, 245));

    // 4. Sleek backlit architectural corporate nameplate & vertical LED spine accent
    DrawArchitecturalAccents(p, clock, glowTex, flareTex);

    // 5. Subtle rain-wet horizontal specular glints along titanium rooftop edge
    Raylib.BeginBlendMode(BlendMode.Additive);
    for (float x = p.X + 64f; x < p.X + p.Width - 64f; x += 190f)
    {
      RenderPalette.DrawOpticalFlare(flareTex, new Vector2(x, p.Y + 1f), 96f, 6f, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.34f));
    }
    Raylib.EndBlendMode();
  }

  private static void DrawTiledCurtainWall(Texture2D tex, float x, float y, float width, float height)
  {
    float tileW = tex.Width;
    float tileH = tex.Height;

    for (float dy = 0f; dy < height; dy += tileH)
    {
      float sliceH = MathF.Min(tileH, height - dy);
      for (float dx = 0f; dx < width; dx += tileW)
      {
        float sliceW = MathF.Min(tileW, width - dx);
        float srcOffsetX = (x + dx) % tileW;
        // Clamp slice if wrapping across texture edge
        float availW = MathF.Min(sliceW, tileW - srcOffsetX);
        var src = new Rectangle(srcOffsetX, 0f, availW, sliceH);
        var dst = new Rectangle(x + dx, y + dy, availW, sliceH);
        Raylib.DrawTexturePro(tex, src, dst, Vector2.Zero, 0f, Color.White);

        if (availW < sliceW)
        {
          float remW = sliceW - availW;
          var src2 = new Rectangle(0f, 0f, remW, sliceH);
          var dst2 = new Rectangle(x + dx + availW, y + dy, remW, sliceH);
          Raylib.DrawTexturePro(tex, src2, dst2, Vector2.Zero, 0f, Color.White);
        }
      }
    }
  }

  private static void DrawHorizontalTiledTexture(Texture2D tex, float x, float y, float width, float drawHeight)
  {
    float tileW = tex.Width;
    for (float dx = 0f; dx < width; dx += tileW)
    {
      float sliceW = MathF.Min(tileW, width - dx);
      var src = new Rectangle(0f, 0f, sliceW, tex.Height);
      var dst = new Rectangle(x + dx, y, sliceW, drawHeight);
      Raylib.DrawTexturePro(tex, src, dst, Vector2.Zero, 0f, Color.White);
    }
  }

  private static void DrawArchitecturalAccents(Platform p, float clock, Texture2D glowTex, Texture2D flareTex)
  {
    // Refined vertical frosted glass & cryo-cyan corporate architectural fin along tower corner
    if (p.Width >= 280f)
    {
      float finX = p.X + p.Width - 20f;
      float finY = p.Y + 86f;
      float finH = 148f;
      Raylib.DrawRectangle((int)finX, (int)finY, 4, (int)finH, new Color(18, 28, 42, 240));
      Raylib.BeginBlendMode(BlendMode.Additive);
      RenderPalette.DrawOpticalFlare(flareTex, new Vector2(finX + 2f, finY + (finH * 0.5f)), finH, 12f, 90f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.36f));
      Raylib.EndBlendMode();
    }

    // Minimalist backlit brushed-aluminum corporate identifier plate
    if (p.Width >= 300f)
    {
      int idx = Math.Abs((int)(p.X / 150f)) % TowerLabels.Length;
      string label = TowerLabels[idx];
      float plateX = p.X + 28f;
      float plateY = p.Y + 29f;
      float plateW = 138f;
      Raylib.DrawRectangle((int)plateX, (int)plateY, (int)plateW, 20, new Color(9, 14, 22, 235));
      Raylib.DrawRectangle((int)plateX, (int)plateY, 2, 20, RenderPalette.TungstenGold);
      Raylib.DrawText(label, (int)plateX + 10, (int)plateY + 4, 12, new Color(210, 226, 240, 220));
    }

    _ = clock;
    _ = glowTex;
  }

  private static void DrawRooftopFixtures(Platform p, float clock, Texture2D glowTex)
  {
    if (p.Width < 260f) return;

    // Matte dark titanium rooftop chiller unit
    float vx = p.X + 42f;
    float vy = p.Y - 22f;
    Raylib.DrawRectangleGradientV((int)vx, (int)vy, 44, 22, new Color(26, 35, 48, 250), new Color(14, 20, 30, 250));
    Raylib.DrawLine((int)vx, (int)vy, (int)vx + 44, (int)vy, new Color(80, 108, 134, 180));
    for (int i = 0; i < 3; i++)
    {
      Raylib.DrawLine((int)vx + 6, (int)vy + 6 + (i * 5), (int)vx + 38, (int)vy + 6 + (i * 5), new Color(10, 15, 24, 255));
    }

    // Sleek dark communications mast with optical Gaussian aviation strobe
    float ax = p.X + p.Width - 32f;
    Raylib.DrawLineEx(new Vector2(ax, p.Y), new Vector2(ax, p.Y - 68f), 2.2f, new Color(28, 39, 54, 240));
    Raylib.DrawLineEx(new Vector2(ax - 8f, p.Y - 46f), new Vector2(ax + 8f, p.Y - 46f), 1.5f, new Color(40, 54, 72, 220));

    float strobe = 0.25f + (0.75f * MathF.Pow(MathF.Max(0f, MathF.Sin((clock * 3.4f) + p.X)), 4f));
    Raylib.BeginBlendMode(BlendMode.Additive);
    RenderPalette.DrawOpticalGlow(glowTex, new Vector2(ax, p.Y - 70f), 11f * strobe, RenderPalette.WithAlpha(RenderPalette.SurgicalCrimson, 0.72f * strobe));
    RenderPalette.DrawOpticalGlow(glowTex, new Vector2(ax, p.Y - 70f), 3.5f, RenderPalette.WithAlpha(RenderPalette.IceWhite, strobe));
    Raylib.EndBlendMode();
  }

  private static void DrawPenthouseShaft(Platform p, float clock, Texture2D facadeTex, Texture2D glowTex)
  {
    DrawTiledCurtainWall(facadeTex, p.X, p.Y + 12f, p.Width, p.Height - 12f);
    Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, 12, new Color(28, 39, 56, 255));
    Raylib.DrawRectangle((int)p.X - 2, (int)p.Y, (int)p.Width + 4, 2, RenderPalette.CryoCyan);
    Raylib.DrawRectangle((int)p.X, (int)p.Y, 3, (int)p.Height, new Color(70, 98, 128, 140));

    float pulse = 0.55f + (0.45f * MathF.Sin(clock * 4f));
    Raylib.BeginBlendMode(BlendMode.Additive);
    RenderPalette.DrawOpticalGlow(glowTex, new Vector2(p.X + (p.Width * 0.5f), p.Y), 14f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.35f * pulse));
    Raylib.EndBlendMode();
  }

  private static void DrawGuardRailing(float startX, float deckY, float width)
  {
    if (width < 40f) return;

    Color railSteel = new(34, 46, 62, 210);
    float topRailY = deckY - 18f;
    float midRailY = deckY - 9f;
    Raylib.DrawLineEx(new Vector2(startX, topRailY), new Vector2(startX + width, topRailY), 1.6f, railSteel);
    Raylib.DrawLineEx(new Vector2(startX, midRailY), new Vector2(startX + width, midRailY), 1.2f, RenderPalette.WithAlpha(railSteel, (byte)155));

    for (float x = startX; x <= startX + width; x += 42f)
    {
      Raylib.DrawLineEx(new Vector2(x, topRailY), new Vector2(x, deckY), 1.6f, railSteel);
    }
  }

  private static void DrawMagRailPlatform(Platform p, float clock, Texture2D magrailTex, Texture2D glowTex, Texture2D flareTex)
  {
    DrawHorizontalTiledTexture(magrailTex, p.X, p.Y, p.Width, p.Height);

    Raylib.BeginBlendMode(BlendMode.Additive);

    // Subtle downward magnetic repulsor cones beneath sleek titanium pods
    for (float px = p.X + 42f; px < p.X + p.Width - 28f; px += 98f)
    {
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2(px, p.Y + p.Height + 2f), 18f, RenderPalette.WithAlpha(RenderPalette.SapphireBlue, 0.36f));
      RenderPalette.DrawOpticalFlare(flareTex, new Vector2(px, p.Y + p.Height), 26f, 6f, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.65f));
    }

    // Gliding ice-white optical mag-pulse streak across rail surface
    float pulseSpan = Math.Max(40f, p.Width - 24f);
    float pulseX = p.X + 12f + ((clock * 240f) % pulseSpan);
    RenderPalette.DrawOpticalFlare(flareTex, new Vector2(pulseX, p.Y + 2f), 74f, 8f, 0f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.78f));

    Raylib.EndBlendMode();
  }

  private static void DrawExtractionPad(
      Platform p,
      float clock,
      Texture2D facadeTex,
      Texture2D rooftopTrimTex,
      Texture2D glowTex,
      Texture2D flareTex)
  {
    DrawSkyscraperPlatform(p, clock, facadeTex, rooftopTrimTex, glowTex, flareTex);

    float padCenterX = p.X + (p.Width * 0.5f);
    float padTopY = p.Y;
    float pulse = 0.70f + (0.30f * MathF.Sin(clock * 3.8f));

    Raylib.BeginBlendMode(BlendMode.Additive);

    // Volumetric extraction beacon shaft
    RenderPalette.DrawSoftQuad(
        new Vector2(padCenterX - 58f, padTopY),
        new Vector2(padCenterX + 58f, padTopY),
        new Vector2(padCenterX + 86f, padTopY - 260f),
        new Vector2(padCenterX - 86f, padTopY - 260f),
        RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.085f * pulse));

    RenderPalette.DrawSoftQuad(
        new Vector2(padCenterX - 18f, padTopY),
        new Vector2(padCenterX + 18f, padTopY),
        new Vector2(padCenterX + 26f, padTopY - 260f),
        new Vector2(padCenterX - 26f, padTopY - 260f),
        RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.11f * pulse));

    // Helipad touch-down landing flares
    RenderPalette.DrawOpticalFlare(flareTex, new Vector2(padCenterX, padTopY + 1f), 190f, 10f, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.72f * pulse));
    Raylib.EndBlendMode();

    foreach (float side in (ReadOnlySpan<float>)[-76f, 76f])
    {
      float px = padCenterX + side;
      Raylib.DrawRectangle((int)px - 3, (int)padTopY - 36, 6, 36, new Color(26, 36, 52, 255));
      Raylib.BeginBlendMode(BlendMode.Additive);
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2(px, padTopY - 38f), 11f, RenderPalette.WithAlpha(RenderPalette.TungstenGold, 0.78f * pulse));
      Raylib.EndBlendMode();
    }

    Raylib.DrawText("EXTRACTION ZONE // HELIPAD", (int)padCenterX - 96, (int)padTopY - 28, 13, new Color(218, 240, 252, 230));
  }

  private static void DrawOverloadedNode(RectF r, float flashTimer, float clock, Texture2D glowTex, Texture2D flareTex)
  {
    Raylib.DrawRectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(8, 12, 18, 230));
    Raylib.DrawRectangleLines((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, new Color(54, 68, 86, 175));

    if (MathF.Sin(clock * 48f) > 0.72f)
    {
      Raylib.DrawText("OFFLINE", (int)r.X + 18, (int)r.Y + 10, 12, new Color(110, 130, 150, 175));
    }

    if (flashTimer > 0f)
    {
      float t = 1f - Math.Clamp(flashTimer / 0.45f, 0f, 1f);
      float radius = 26f + (GameConfig.OverloadExplosionRadius * 0.92f * t);
      float fade = 1f - t;

      Raylib.BeginBlendMode(BlendMode.Additive);
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2(r.CenterX, r.CenterY), radius * 0.55f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.65f * fade));
      RenderPalette.DrawOpticalFlare(flareTex, new Vector2(r.CenterX, r.CenterY), radius * 1.8f, 22f * fade, 0f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.85f * fade));
      Raylib.DrawCircleLines((int)r.CenterX, (int)r.CenterY, radius, RenderPalette.WithAlpha(RenderPalette.CryoCyan, fade * 0.85f));
      Raylib.EndBlendMode();
    }
  }
}
