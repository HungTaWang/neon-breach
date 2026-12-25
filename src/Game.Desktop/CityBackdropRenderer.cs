using System.Numerics;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders the multi-layered corporate megacity backdrop, sweeping searchlights, distant hover traffic, and canyon mist.</summary>
internal sealed class CityBackdropRenderer
{
  private readonly record struct Searchlight(float AnchorX, float Parallax, float BaseAngleDeg, float SweepAmpDeg, float Speed, float WidthRad, Color Color);
  private readonly record struct TrafficLane(float YRatio, float Parallax, float Speed, float Direction, int Count, Color Color);

  private readonly Searchlight[] _searchlights =
  [
    new(240f, 0.10f, -68f, 16f, 0.42f, 95f, RenderPalette.NeonCyan),
    new(610f, 0.10f, -108f, 18f, 0.35f, 110f, RenderPalette.ElectricBlue),
    new(920f, 0.12f, -76f, 14f, 0.48f, 90f, RenderPalette.NeonMagenta),
    new(1340f, 0.11f, -102f, 15f, 0.38f, 100f, RenderPalette.NeonCyan),
  ];

  private readonly TrafficLane[] _trafficLanes =
  [
    new(0.76f, 0.18f, 95f, 1f, 10, RenderPalette.NeonCyan),
    new(0.79f, 0.18f, 112f, -1f, 11, RenderPalette.NeonCrimson),
    new(0.84f, 0.24f, 148f, 1f, 8, RenderPalette.NeonAmber),
    new(0.86f, 0.24f, 134f, -1f, 9, RenderPalette.ElectricBlue),
  ];

  public void Draw(Texture2D backdropTex, float camX, float camY, int screenW, int screenH, float clock, bool breachActive)
  {
    DrawSeamlessPanorama(backdropTex, camX, camY, screenW, screenH, breachActive);
    DrawSweepingSearchlights(camX, screenW, screenH, clock);
    DrawDistantHoverTraffic(camX, screenW, screenH, clock);
    DrawCatenaryCablesAndMist(camX, screenW, screenH, clock, breachActive);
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
    float drawW = MathF.Max(screenW * 1.12f, drawH * aspect);
    float parallaxX = -(camX * 0.085f);
    float parallaxY = Math.Clamp(-(camY * 0.045f) - 18f, -48f, 0f);
    float offsetX = parallaxX % drawW;

    Color tint = breachActive ? new Color(155, 198, 226, 255) : new Color(196, 210, 228, 255);

    for (float x = offsetX - drawW; x < screenW + drawW; x += drawW)
    {
      var src = new Rectangle(0f, 0f, tex.Width, tex.Height);
      var dst = new Rectangle(x, parallaxY, drawW, drawH);
      Raylib.DrawTexturePro(tex, src, dst, Vector2.Zero, 0f, tint);
    }

    // Subtle atmospheric dusk veil so foreground silhouettes, projectiles & katana slashes stay ultra legible
    Raylib.DrawRectangleGradientV(
        0,
        0,
        screenW,
        screenH,
        new Color(4, 9, 18, 42),
        new Color(6, 16, 28, 92));
  }

  private void DrawSweepingSearchlights(float camX, int screenW, int screenH, float clock)
  {
    Raylib.BeginBlendMode(BlendMode.Additive);
    float baseY = screenH * 0.78f;
    float beamLen = screenH * 0.92f;

    foreach (var light in _searchlights)
    {
      float span = Math.Max(screenW * 1.25f, 1600f);
      float sx = ((light.AnchorX - (camX * light.Parallax)) % span + span) % span - 160f;
      if (sx < -260f || sx > screenW + 260f) continue;

      float angleDeg = light.BaseAngleDeg + (MathF.Sin((clock * light.Speed) + (light.AnchorX * 0.01f)) * light.SweepAmpDeg);
      float rad = angleDeg * MathF.PI / 180f;
      Vector2 dir = new(MathF.Cos(rad), MathF.Sin(rad));
      Vector2 perp = new(-dir.Y, dir.X);

      Vector2 originLeft = new(sx - 6f, baseY);
      Vector2 originRight = new(sx + 6f, baseY);
      Vector2 farCenter = new Vector2(sx, baseY) + (dir * beamLen);
      Vector2 farLeft = farCenter - (perp * light.WidthRad);
      Vector2 farRight = farCenter + (perp * light.WidthRad);

      RenderPalette.DrawSoftQuad(
          originLeft,
          originRight,
          farRight,
          farLeft,
          RenderPalette.WithAlpha(light.Color, 0.075f));
    }

    Raylib.EndBlendMode();
  }

  private void DrawDistantHoverTraffic(float camX, int screenW, int screenH, float clock)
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

        float bob = MathF.Sin((clock * 3.1f) + i) * 1.4f;
        float tailLen = 18f + ((i % 3) * 7f);
        Vector2 head = new(sx, y + bob);
        Vector2 tail = new(sx - (lane.Direction * tailLen), y + bob);

        Raylib.DrawLineEx(tail, head, 2.2f, RenderPalette.WithAlpha(lane.Color, 0.55f));
        Raylib.DrawCircleV(head, 1.8f, Color.White);
      }
    }
    Raylib.EndBlendMode();
  }

  private static void DrawCatenaryCablesAndMist(float camX, int screenW, int screenH, float clock, bool breachActive)
  {
    // Sagging dark silhouette power cables crossing mid-background canyon
    Color cableColor = new(8, 13, 22, 195);
    float span = 620f;
    float shift = -(camX * 0.22f) % span;
    for (float x = shift - span; x < screenW + span; x += span)
    {
      Vector2 p0 = new(x, screenH * 0.22f);
      Vector2 p1 = new(x + span, screenH * 0.26f);
      Vector2 mid = new(x + (span * 0.5f), screenH * 0.34f + MathF.Sin(clock * 1.1f + x) * 2.5f);
      Raylib.DrawSplineSegmentBezierQuadratic(p0, mid, p1, 1.8f, cableColor);
    }

    // Layered drifting canyon fog rising from the lower abyss
    Color mistColor = breachActive ? new Color(0, 62, 78, 95) : new Color(10, 28, 42, 95);
    Raylib.DrawRectangleGradientV(
        0,
        (int)(screenH * 0.68f),
        screenW,
        (int)(screenH * 0.32f),
        Color.Blank,
        mistColor);
  }
}
