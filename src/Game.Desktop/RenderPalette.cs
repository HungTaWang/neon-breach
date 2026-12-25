using System.Numerics;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Screen/world light zone used to tint falling rain streaks and puddle reflections.</summary>
internal readonly record struct SceneLightZone(float WorldX, float WorldY, float Radius, Color Color);

/// <summary>High Tech, Low Life cyberpunk color tokens and low-level drawing primitives.</summary>
internal static class RenderPalette
{
  // Playable platform guidance & player combat cyan (#00F5D4)
  public static readonly Color CryoCyan = new(0, 245, 212, 255);
  public static readonly Color IceWhite = new(238, 250, 255, 255);
  public static readonly Color SapphireBlue = new(56, 165, 235, 255);

  // High-saturation warm neon contrast strictly reserved for signage, distant skylines, and hostile accents
  public static readonly Color NeonHotPink = new(255, 0, 127, 255);   // #FF007F
  public static readonly Color WarningOrange = new(255, 85, 0, 255);  // #FF5500
  public static readonly Color CyberGold = new(255, 215, 0, 255);     // #FFD700
  public static readonly Color SurgicalCrimson = new(238, 46, 72, 255);

  // Sleek spectral Sandevistan overdrive sequence
  public static readonly Color[] SandevistanSpectrum =
  [
    new(225, 248, 255, 255), // Ice White
    new(0, 245, 212, 255),   // Cryo Cyan
    new(56, 170, 245, 255),  // Glacial Blue
    new(124, 102, 245, 255), // Royal Indigo
    new(255, 0, 127, 255),   // Hot Magenta
    new(255, 85, 0, 255),    // Warning Orange
    new(255, 215, 0, 255),   // Cyber Gold
    new(96, 240, 198, 255),  // Cryo Mint
  ];

  public static Color WithAlpha(Color c, byte alpha) => new(c.R, c.G, c.B, alpha);

  public static Color WithAlpha(Color c, float alpha01) =>
      new(c.R, c.G, c.B, (byte)Math.Clamp(alpha01 * 255f, 0f, 255f));

  public static Color BlendRgb(Color a, Color b, float t)
  {
    float k = Math.Clamp(t, 0f, 1f);
    return new Color(
        (byte)Math.Clamp(a.R + ((b.R - a.R) * k), 0f, 255f),
        (byte)Math.Clamp(a.G + ((b.G - a.G) * k), 0f, 255f),
        (byte)Math.Clamp(a.B + ((b.B - a.B) * k), 0f, 255f),
        a.A);
  }

  public static Color ParseHex(string hex)
  {
    string clean = hex.TrimStart('#');
    byte r = Convert.ToByte(clean[..2], 16);
    byte g = Convert.ToByte(clean[2..4], 16);
    byte b = Convert.ToByte(clean[4..6], 16);
    return new Color(r, g, b, (byte)255);
  }

  public static Rectangle ComputeCellBox(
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

  public static void DrawSheetFrame(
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

  public static void DrawSheetFrameFlippedY(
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
    // Negative source height flips sprite cleanly upside-down on GPU for rooftop puddle reflections
    var src = new Rectangle(srcX, 0f, srcW, -tex.Height);
    Raylib.DrawTexturePro(tex, src, dst, Vector2.Zero, 0f, tint);
  }

  public static void DrawSoftQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
  {
    Raylib.DrawTriangle(a, b, c, color);
    Raylib.DrawTriangle(a, c, d, color);
    Raylib.DrawTriangle(a, c, b, color);
    Raylib.DrawTriangle(a, d, c, color);
  }

  public static void DrawOpticalGlow(Texture2D glowTex, Vector2 center, float radius, Color color)
  {
    var src = new Rectangle(0f, 0f, glowTex.Width, glowTex.Height);
    var dst = new Rectangle(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
    Raylib.DrawTexturePro(glowTex, src, dst, Vector2.Zero, 0f, color);
  }

  public static void DrawOpticalFlare(Texture2D flareTex, Vector2 center, float length, float thickness, float angleDeg, Color color)
  {
    var src = new Rectangle(0f, 0f, flareTex.Width, flareTex.Height);
    var dst = new Rectangle(center.X, center.Y, length, thickness);
    var origin = new Vector2(length * 0.5f, thickness * 0.5f);
    Raylib.DrawTexturePro(flareTex, src, dst, origin, angleDeg, color);
  }
}
