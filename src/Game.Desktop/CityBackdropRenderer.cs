using System.Numerics;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders the multi-layered corporate megacity backdrop, midground street billboards, sweeping searchlights, and canyon mist.</summary>
internal sealed class CityBackdropRenderer
{
  private readonly record struct Searchlight(float AnchorX, float Parallax, float BaseAngleDeg, float SweepAmpDeg, float Speed, float WidthRad, Color Color);
  private readonly record struct TrafficLane(float YRatio, float Parallax, float Speed, float Direction, int Count, Color Color);
  private readonly record struct MidTower(float X, float Width, float Height, float Parallax, Color Accent, int SignStyle, bool HasPagodaRoof);

  private readonly Searchlight[] _searchlights =
  [
    new(240f, 0.10f, -68f, 16f, 0.42f, 95f, RenderPalette.NeonCyan),
    new(610f, 0.10f, -108f, 18f, 0.35f, 110f, RenderPalette.ElectricBlue),
    new(920f, 0.12f, -76f, 14f, 0.48f, 90f, RenderPalette.NeonMagenta),
    new(1340f, 0.11f, -102f, 15f, 0.38f, 100f, RenderPalette.NeonCyan),
  ];

  private readonly TrafficLane[] _trafficLanes =
  [
    new(0.74f, 0.18f, 95f, 1f, 10, RenderPalette.NeonCyan),
    new(0.77f, 0.18f, 112f, -1f, 11, RenderPalette.NeonCrimson),
    new(0.83f, 0.24f, 148f, 1f, 8, RenderPalette.NeonAmber),
    new(0.85f, 0.24f, 134f, -1f, 9, RenderPalette.ElectricBlue),
  ];

  private readonly MidTower[] _midTowers =
  [
    new(-40f, 118f, 340f, 0.26f, RenderPalette.NeonCrimson, 0, true),
    new(190f, 142f, 290f, 0.30f, RenderPalette.NeonCyan, 1, false),
    new(460f, 110f, 370f, 0.28f, RenderPalette.NeonAmber, 2, true),
    new(740f, 156f, 310f, 0.32f, RenderPalette.ElectricBlue, 0, false),
    new(1040f, 128f, 385f, 0.27f, RenderPalette.NeonMagenta, 1, true),
    new(1310f, 148f, 325f, 0.31f, RenderPalette.NeonCyan, 2, false),
    new(1580f, 132f, 360f, 0.29f, RenderPalette.LanternRed, 0, true),
  ];

  public void Draw(Texture2D backdropTex, float camX, float camY, int screenW, int screenH, float clock, bool breachActive)
  {
    DrawSeamlessPanorama(backdropTex, camX, camY, screenW, screenH, breachActive);
    DrawSweepingSearchlights(camX, screenW, screenH, clock);
    DrawMidgroundStreetSkyline(camX, screenW, screenH, clock);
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

    Raylib.DrawRectangleGradientV(
        0,
        0,
        screenW,
        screenH,
        new Color(4, 9, 18, 46),
        new Color(6, 16, 28, 98));
  }

  private void DrawMidgroundStreetSkyline(float camX, int screenW, int screenH, float clock)
  {
    float wrapSpan = Math.Max(screenW + 420f, 1840f);

    foreach (var t in _midTowers)
    {
      float sx = (((t.X - (camX * t.Parallax)) % wrapSpan) + wrapSpan) % wrapSpan - 180f;
      if (sx + t.Width < -60f || sx > screenW + 80f) continue;

      float sy = screenH - t.Height;

      // Misty atmospheric silhouette skyscraper set deep behind playable foreground
      Raylib.DrawRectangleGradientV(
          (int)sx,
          (int)sy,
          (int)t.Width,
          (int)t.Height,
          new Color(10, 17, 29, 175),
          new Color(6, 11, 20, 215));

      // Subtle vertical rim highlight & spire antenna
      Raylib.DrawRectangle((int)sx, (int)sy, 2, (int)t.Height, RenderPalette.WithAlpha(t.Accent, 0.24f));
      Raylib.DrawLineEx(
          new Vector2(sx + (t.Width * 0.5f), sy),
          new Vector2(sx + (t.Width * 0.5f), sy - 38f),
          1.5f,
          new Color(22, 34, 52, 185));

      if (t.HasPagodaRoof)
      {
        // Curved neo-Japanese tier eave silhouette on midground tower top
        Vector2 eaveL = new(sx - 14f, sy + 6f);
        Vector2 eaveR = new(sx + t.Width + 14f, sy + 6f);
        Vector2 roofL = new(sx + 10f, sy - 10f);
        Vector2 roofR = new(sx + t.Width - 10f, sy - 10f);
        RenderPalette.DrawSoftQuad(eaveL, eaveR, roofR, roofL, new Color(11, 16, 26, 210));
        Raylib.DrawCircleV(new Vector2(sx - 8f, sy + 13f), 3.5f, RenderPalette.WithAlpha(RenderPalette.LanternRed, 0.72f));
        Raylib.DrawCircleV(new Vector2(sx + t.Width + 8f, sy + 13f), 3.5f, RenderPalette.WithAlpha(RenderPalette.LanternRed, 0.72f));
      }

      // Faint broken bands of distant lit office rooms (never uniform pixel grids)
      for (float fy = sy + 28f; fy < screenH - 50f; fy += 24f)
      {
        int seed = (int)(t.X + fy);
        if ((seed % 3) == 0) continue;
        float bx = sx + 12f + ((seed * 17) % Math.Max(12, (int)(t.Width * 0.45f)));
        float bw = 18f + ((seed * 13) % 34f);
        if (bx + bw < sx + t.Width - 8f)
        {
          Color winColor = (seed % 5 == 0) ? RenderPalette.NeonAmber : RenderPalette.ElectricBlue;
          Raylib.DrawRectangle((int)bx, (int)fy, (int)bw, 5, RenderPalette.WithAlpha(winColor, 0.17f));
        }
      }

      // Vertical hanging midground neon signboard jutting from tower side
      float signX = sx + t.Width - 14f;
      float signY = sy + 48f;
      float signW = 24f;
      float signH = 82f;
      float flicker = MathF.Sin((clock * 9f) + t.X) > -0.82f ? 1f : 0.35f;

      Raylib.DrawRectangle((int)signX, (int)signY, (int)signW, (int)signH, new Color(8, 12, 22, 200));
      Raylib.DrawRectangleLines((int)signX, (int)signY, (int)signW, (int)signH, RenderPalette.WithAlpha(t.Accent, 0.58f * flicker));

      Raylib.BeginBlendMode(BlendMode.Additive);
      Raylib.DrawRectangle((int)signX - 4, (int)signY - 4, (int)signW + 8, (int)signH + 8, RenderPalette.WithAlpha(t.Accent, 0.08f * flicker));
      for (int g = 0; g < 4; g++)
      {
        float gy = signY + 10f + (g * 17f);
        Raylib.DrawLineEx(new Vector2(signX + 5f, gy), new Vector2(signX + signW - 5f, gy), 2f, RenderPalette.WithAlpha(t.Accent, 0.65f * flicker));
        Raylib.DrawLineEx(new Vector2(signX + (signW * 0.5f), gy - 4f), new Vector2(signX + (signW * 0.5f), gy + 7f), 1.8f, RenderPalette.WithAlpha(Color.White, 0.45f * flicker));
      }
      Raylib.EndBlendMode();
    }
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
    Color cableColor = new(8, 13, 22, 195);
    float span = 620f;
    float shift = -(camX * 0.22f) % span;
    for (float x = shift - span; x < screenW + span; x += span)
    {
      Vector2 p0 = new(x, screenH * 0.22f);
      Vector2 p1 = new(x + span, screenH * 0.26f);
      Vector2 mid = new(x + (span * 0.5f), screenH * 0.34f + (MathF.Sin(clock * 1.1f + x) * 2.5f));
      Raylib.DrawSplineSegmentBezierQuadratic(p0, mid, p1, 1.8f, cableColor);
    }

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
