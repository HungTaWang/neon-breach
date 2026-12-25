using System.Numerics;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Shared cyberpunk color tokens and low-level drawing primitives.</summary>
internal static class RenderPalette
{
  public static readonly Color NeonCyan = new(0, 245, 212, 255);
  public static readonly Color ElectricBlue = new(56, 189, 248, 255);
  public static readonly Color NeonMagenta = new(255, 42, 157, 255);
  public static readonly Color NeonCrimson = new(255, 54, 88, 255);
  public static readonly Color NeonViolet = new(168, 85, 247, 255);
  public static readonly Color NeonAmber = new(255, 209, 102, 255);
  public static readonly Color LanternRed = new(255, 78, 48, 255);

  public static readonly Color[] SandevistanSpectrum =
  [
    new(0, 245, 212, 255),   // Neon Cyan
    new(56, 189, 248, 255),  // Electric Blue
    new(139, 92, 246, 255),  // Cyber Violet
    new(255, 42, 157, 255),  // Hot Magenta
    new(255, 86, 60, 255),   // Crimson Coral
    new(255, 209, 102, 255), // Cyber Gold
    new(124, 255, 88, 255),  // Acid Lime
    new(0, 255, 180, 255),   // Plasma Mint
  ];

  public static Color WithAlpha(Color c, byte alpha) => new(c.R, c.G, c.B, alpha);

  public static Color WithAlpha(Color c, float alpha01) =>
      new(c.R, c.G, c.B, (byte)Math.Clamp(alpha01 * 255f, 0f, 255f));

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

  public static void DrawSoftQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
  {
    // Raylib 2D expects counter-clockwise winding or two triangles
    Raylib.DrawTriangle(a, b, c, color);
    Raylib.DrawTriangle(a, c, d, color);
    Raylib.DrawTriangle(a, c, b, color);
    Raylib.DrawTriangle(a, d, c, color);
  }
}
