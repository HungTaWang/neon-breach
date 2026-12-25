using System.Numerics;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders the photorealistic megacity matte painting, volumetric sky searchlights, distant street traffic, and canyon mist.</summary>
internal sealed class CityBackdropRenderer
{
  private readonly record struct Searchlight(float AnchorX, float Parallax, float BaseAngleDeg, float SweepAmpDeg, float Speed, float WidthRad, Color Color);
  private readonly record struct TrafficLane(float YRatio, float Parallax, float Speed, float Direction, int Count, Color Color);

  private readonly Searchlight[] _searchlights =
  [
    new(290f, 0.08f, -72f, 12f, 0.34f, 88f, RenderPalette.CryoCyan),
    new(640f, 0.08f, -106f, 14f, 0.28f, 102f, RenderPalette.SapphireBlue),
    new(1180f, 0.09f, -80f, 11f, 0.38f, 94f, RenderPalette.CryoCyan),
  ];

  private readonly TrafficLane[] _trafficLanes =
  [
    new(0.76f, 0.14f, 82f, 1f, 9, RenderPalette.IceWhite),
    new(0.78f, 0.14f, 94f, -1f, 8, RenderPalette.SurgicalCrimson),
    new(0.84f, 0.18f, 118f, 1f, 7, RenderPalette.TungstenGold),
    new(0.86f, 0.18f, 108f, -1f, 8, RenderPalette.SapphireBlue),
  ];

  public void Draw(Texture2D backdropTex, Texture2D glowTex, float camX, float camY, int screenW, int screenH, float clock, bool breachActive)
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
    float parallaxX = -(camX * 0.07f);
    float parallaxY = Math.Clamp(-(camY * 0.04f) - 16f, -44f, 0f);
    float offsetX = parallaxX % drawW;

    // Cool cinematic contrast balance so foreground architecture & cryo combat FX stand out cleanly
    Color tint = breachActive ? new Color(165, 206, 230, 255) : new Color(214, 224, 234, 255);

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
        new Color(5, 10, 18, 28),
        new Color(6, 13, 22, 84));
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
          RenderPalette.WithAlpha(light.Color, 0.055f));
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

        float bob = MathF.Sin((clock * 2.6f) + i) * 1.1f;
        float tailLen = 14f + ((i % 3) * 5f);
        Vector2 head = new(sx, y + bob);
        Vector2 tail = new(sx - (lane.Direction * tailLen), y + bob);

        Raylib.DrawLineEx(tail, head, 1.5f, RenderPalette.WithAlpha(lane.Color, 0.42f));
        RenderPalette.DrawOpticalGlow(glowTex, head, 4.5f, RenderPalette.WithAlpha(lane.Color, 0.48f));
      }
    }
    Raylib.EndBlendMode();
  }

  private static void DrawAtmosphericStormMist(int screenW, int screenH, bool breachActive)
  {
    Color mistColor = breachActive ? new Color(6, 40, 56, 110) : new Color(8, 18, 28, 105);
    Raylib.DrawRectangleGradientV(
        0,
        (int)(screenH * 0.65f),
        screenW,
        (int)(screenH * 0.35f),
        Color.Blank,
        mistColor);
  }
}
