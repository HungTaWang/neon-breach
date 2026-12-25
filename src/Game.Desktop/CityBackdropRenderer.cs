using System.Numerics;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders the photorealistic megacity vista, subtle volumetric searchlights, distant hover traffic, and canyon storm mist.</summary>
internal sealed class CityBackdropRenderer
{
  private readonly record struct Searchlight(float AnchorX, float Parallax, float BaseAngleDeg, float SweepAmpDeg, float Speed, float WidthRad, Color Color);
  private readonly record struct TrafficLane(float YRatio, float Parallax, float Speed, float Direction, int Count, Color Color, float SizeScale);

  private readonly Searchlight[] _searchlights =
  [
    new(340f, 0.08f, -74f, 10f, 0.30f, 82f, RenderPalette.CryoCyan),
    new(720f, 0.08f, -104f, 12f, 0.25f, 96f, RenderPalette.SapphireBlue),
    new(1220f, 0.09f, -82f, 10f, 0.34f, 88f, RenderPalette.SapphireBlue),
  ];

  // Delicate multi-depth urban hover-traffic pinpoints gliding through lower canyon haze
  private readonly TrafficLane[] _trafficLanes =
  [
    new(0.70f, 0.12f, 48f, 1f, 6, RenderPalette.IceWhite, 0.65f),
    new(0.72f, 0.12f, 54f, -1f, 6, RenderPalette.SurgicalCrimson, 0.65f),
    new(0.78f, 0.18f, 82f, 1f, 7, RenderPalette.IceWhite, 0.85f),
    new(0.80f, 0.18f, 90f, -1f, 7, RenderPalette.SurgicalCrimson, 0.85f),
    new(0.86f, 0.24f, 114f, 1f, 6, RenderPalette.CyberGold, 0.95f),
    new(0.88f, 0.24f, 106f, -1f, 6, RenderPalette.SurgicalCrimson, 0.95f),
  ];

  public void Draw(
      Texture2D backdropTex,
      Texture2D glowTex,
      float camX,
      float camY,
      int screenW,
      int screenH,
      float clock,
      bool breachActive)
  {
    DrawSeamlessPanorama(backdropTex, camX, camY, screenW, screenH, breachActive);
    DrawSweepingSearchlights(camX, screenW, screenH, clock);
    DrawDistantHoverTraffic(glowTex, camX, screenW, screenH, clock);
    DrawAtmosphericStormMist(screenW, screenH, breachActive);
  }

  private static void DrawSeamlessPanorama(
      Texture2D tex,
      float camX,
      float camY,
      int screenW,
      int screenH,
      bool breachActive)
  {
    float aspect = tex.Width / (float)tex.Height;
    float drawH = MathF.Max(screenH * 1.06f, 680f);
    float drawW = MathF.Max(screenW * 1.10f, drawH * aspect);
    float parallaxX = -(camX * 0.065f);
    float parallaxY = Math.Clamp(-(camY * 0.035f) - 14f, -40f, 0f);
    float offsetX = parallaxX % drawW;

    Color tint = breachActive ? new Color(166, 206, 232, 255) : new Color(224, 232, 240, 255);

    for (float x = offsetX - drawW; x < screenW + drawW; x += drawW)
    {
      var src = new Rectangle(0f, 0f, tex.Width, tex.Height);
      var dst = new Rectangle(x, parallaxY, drawW, drawH);
      Raylib.DrawTexturePro(tex, src, dst, Vector2.Zero, 0f, tint);
    }

    Raylib.DrawRectangleGradientV(
        0,
        0,
        screenW,
        screenH,
        new Color(4, 9, 16, 20),
        new Color(6, 12, 20, 74));
  }

  private void DrawSweepingSearchlights(float camX, int screenW, int screenH, float clock)
  {
    Raylib.BeginBlendMode(BlendMode.Additive);
    float baseY = screenH * 0.80f;
    float beamLen = screenH * 0.94f;

    foreach (var light in _searchlights)
    {
      float span = Math.Max(screenW * 1.25f, 1600f);
      float sx = ((light.AnchorX - (camX * light.Parallax)) % span + span) % span - 160f;
      if (sx < -240f || sx > screenW + 240f) continue;

      float angleDeg = light.BaseAngleDeg + (MathF.Sin((clock * light.Speed) + (light.AnchorX * 0.01f)) * light.SweepAmpDeg);
      float rad = angleDeg * MathF.PI / 180f;
      Vector2 dir = new(MathF.Cos(rad), MathF.Sin(rad));
      Vector2 perp = new(-dir.Y, dir.X);

      Vector2 originLeft = new(sx - 5f, baseY);
      Vector2 originRight = new(sx + 5f, baseY);
      Vector2 farCenter = new Vector2(sx, baseY) + (dir * beamLen);
      Vector2 farLeft = farCenter - (perp * light.WidthRad);
      Vector2 farRight = farCenter + (perp * light.WidthRad);

      RenderPalette.DrawSoftQuad(
          originLeft,
          originRight,
          farRight,
          farLeft,
          RenderPalette.WithAlpha(light.Color, 0.036f));
    }

    Raylib.EndBlendMode();
  }

  private void DrawDistantHoverTraffic(Texture2D glowTex, float camX, int screenW, int screenH, float clock)
  {
    Raylib.BeginBlendMode(BlendMode.Additive);
    foreach (var lane in _trafficLanes)
    {
      float y = screenH * lane.YRatio;
      float wrapW = Math.Max(screenW + 260f, 1600f);
      float spacing = wrapW / lane.Count;

      for (int i = 0; i < lane.Count; i++)
      {
        float worldPos = (i * spacing) + (clock * lane.Speed * lane.Direction);
        float sx = (((worldPos - (camX * lane.Parallax)) % wrapW) + wrapW) % wrapW - 120f;
        if (sx < -60f || sx > screenW + 60f) continue;

        float bob = MathF.Sin((clock * 2.4f) + i) * 1.0f;
        float tailLen = (11f + ((i % 3) * 4f)) * lane.SizeScale;
        Vector2 head = new(sx, y + bob);
        Vector2 tail = new(sx - (lane.Direction * tailLen), y + bob);

        Raylib.DrawLineEx(tail, head, 1.2f * lane.SizeScale, RenderPalette.WithAlpha(lane.Color, 0.36f));
        RenderPalette.DrawOpticalGlow(glowTex, head, 3.6f * lane.SizeScale, RenderPalette.WithAlpha(lane.Color, 0.40f));
      }
    }
    Raylib.EndBlendMode();
  }

  private static void DrawAtmosphericStormMist(int screenW, int screenH, bool breachActive)
  {
    Color mistColor = breachActive ? new Color(6, 36, 52, 108) : new Color(9, 15, 22, 104);
    Raylib.DrawRectangleGradientV(
        0,
        (int)(screenH * 0.65f),
        screenW,
        (int)(screenH * 0.35f),
        Color.Blank,
        mistColor);
  }
}
