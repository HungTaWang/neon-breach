using System.Numerics;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders the photorealistic megacity vista, atmospheric distant towers, warm neon billboards, scanline holograms, and multi-depth hover traffic.</summary>
internal sealed class CityBackdropRenderer
{
  private readonly record struct Searchlight(float AnchorX, float Parallax, float BaseAngleDeg, float SweepAmpDeg, float Speed, float WidthRad, Color Color);
  private readonly record struct TrafficLane(float YRatio, float Parallax, float Speed, float Direction, int Count, Color Color, float SizeScale);
  private readonly record struct DistantSignTower(float X, float Width, float Height, float Parallax, float FogWeight, Color NeonColor, int HoloPanelIndex, bool DrawGiantHologram);

  private readonly Searchlight[] _searchlights =
  [
    new(290f, 0.08f, -72f, 12f, 0.34f, 88f, RenderPalette.CryoCyan),
    new(640f, 0.08f, -106f, 14f, 0.28f, 102f, RenderPalette.SapphireBlue),
    new(1180f, 0.09f, -80f, 11f, 0.38f, 94f, RenderPalette.NeonHotPink),
  ];

  // Multi-depth urban hover traffic (red tail-lights & white/amber headlights across 3 parallax bands)
  private readonly TrafficLane[] _trafficLanes =
  [
    new(0.68f, 0.12f, 52f, 1f, 7, RenderPalette.IceWhite, 0.70f),
    new(0.70f, 0.12f, 58f, -1f, 7, RenderPalette.SurgicalCrimson, 0.70f),
    new(0.76f, 0.18f, 88f, 1f, 9, RenderPalette.IceWhite, 0.90f),
    new(0.78f, 0.18f, 96f, -1f, 9, RenderPalette.SurgicalCrimson, 0.90f),
    new(0.85f, 0.26f, 128f, 1f, 8, RenderPalette.CyberGold, 1.05f),
    new(0.87f, 0.26f, 118f, -1f, 8, RenderPalette.SurgicalCrimson, 1.05f),
  ];

  // Distant/midground corporate monoliths softened by atmospheric fog, breaking single-tone blue via warm neon accents
  private readonly DistantSignTower[] _bgMonoliths =
  [
    new(110f, 130f, 360f, 0.16f, 0.62f, RenderPalette.NeonHotPink, 0, true),
    new(470f, 115f, 315f, 0.19f, 0.54f, RenderPalette.WarningOrange, 1, false),
    new(820f, 150f, 390f, 0.17f, 0.60f, RenderPalette.CyberGold, 2, true),
    new(1190f, 124f, 340f, 0.22f, 0.48f, RenderPalette.NeonHotPink, 1, true),
    new(1540f, 138f, 370f, 0.18f, 0.58f, RenderPalette.WarningOrange, 0, false),
  ];

  private readonly int _locHoloTime;
  private readonly int _locHoloSeed;

  public CityBackdropRenderer(Raylib_cs.Shader hologramShader)
  {
    _locHoloTime = Raylib.GetShaderLocation(hologramShader, "timeSec");
    _locHoloSeed = Raylib.GetShaderLocation(hologramShader, "seedPhase");
  }

  public void Draw(
      Texture2D backdropTex,
      Texture2D hologramAtlasTex,
      Texture2D glowTex,
      Raylib_cs.Shader hologramShader,
      float camX,
      float camY,
      int screenW,
      int screenH,
      float clock,
      bool breachActive)
  {
    DrawSeamlessPanorama(backdropTex, camX, camY, screenW, screenH, breachActive);
    DrawSweepingSearchlights(camX, screenW, screenH, clock);
    DrawAtmosphericMonolithsAndHolograms(hologramAtlasTex, glowTex, hologramShader, camX, screenW, screenH, clock);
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

    Color tint = breachActive ? new Color(156, 198, 224, 255) : new Color(204, 214, 226, 255);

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
        new Color(5, 10, 18, 34),
        new Color(7, 14, 24, 92));
  }

  private void DrawAtmosphericMonolithsAndHolograms(
      Texture2D hologramAtlasTex,
      Texture2D glowTex,
      Raylib_cs.Shader hologramShader,
      float camX,
      int screenW,
      int screenH,
      float clock)
  {
    float wrapSpan = Math.Max(screenW + 460f, 1860f);

    foreach (var m in _bgMonoliths)
    {
      float sx = (((m.X - (camX * m.Parallax)) % wrapSpan) + wrapSpan) % wrapSpan - 180f;
      if (sx + m.Width < -140f || sx > screenW + 140f) continue;

      float sy = screenH - m.Height;

      // Atmospheric perspective: distant towers remain misty low-contrast slate
      int bodyAlpha = (int)(185f * (1f - (m.FogWeight * 0.35f)));
      Color towerTop = new(14, 21, 33, bodyAlpha);
      Color towerBottom = new(9, 15, 25, 210);
      Raylib.DrawRectangleGradientV((int)sx, (int)sy, (int)m.Width, (int)m.Height, towerTop, towerBottom);

      // Vertical warm neon sign strip attached to distant skyscraper side (attenuated below harsh bloom)
      float stripX = sx + m.Width - 18f;
      float stripY = sy + 36f;
      float stripH = Math.Min(116f, m.Height * 0.36f);
      float signDim = 0.56f * (1f - (m.FogWeight * 0.32f)); // Capped luminance stays crisp near bloom threshold
      Color stripCore = RenderPalette.WithAlpha(m.NeonColor, signDim);

      Raylib.DrawRectangle((int)stripX, (int)stripY, 10, (int)stripH, new Color(8, 12, 20, 175));
      Raylib.DrawRectangle((int)stripX + 3, (int)stripY + 4, 4, (int)stripH - 8, stripCore);

      // Tiny recessed segmented neon tubes inside vertical banner
      Raylib.BeginBlendMode(BlendMode.Additive);
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2(stripX + 5f, stripY + (stripH * 0.5f)), 24f, RenderPalette.WithAlpha(m.NeonColor, signDim * 0.25f));
      Raylib.EndBlendMode();

      // Giant translucent scanline Hologram projected adjacent to tall corporate towers
      if (m.DrawGiantHologram)
      {
        int panelW = hologramAtlasTex.Width / 3;
        var src = new Rectangle(m.HoloPanelIndex * panelW, 0f, panelW, hologramAtlasTex.Height);
        float bob = MathF.Sin((clock * 1.4f) + m.X) * 4f;
        var dst = new Rectangle(sx - 34f, sy - 64f + bob, 118f, 118f);

        // Luminance gently scaled to stay atmospheric and below foreground bloom saturation
        Color holoTint = RenderPalette.WithAlpha(m.NeonColor, 0.44f);
        Raylib.SetShaderValue(hologramShader, _locHoloTime, clock, ShaderUniformDataType.Float);
        Raylib.SetShaderValue(hologramShader, _locHoloSeed, m.X * 0.1f, ShaderUniformDataType.Float);

        Raylib.BeginBlendMode(BlendMode.Additive);
        Raylib.BeginShaderMode(hologramShader);
        Raylib.DrawTexturePro(hologramAtlasTex, src, dst, Vector2.Zero, 0f, holoTint);
        Raylib.EndShaderMode();
        Raylib.EndBlendMode();
      }
    }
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
          RenderPalette.WithAlpha(light.Color, 0.048f));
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
        float tailLen = (12f + ((i % 3) * 5f)) * lane.SizeScale;
        Vector2 head = new(sx, y + bob);
        Vector2 tail = new(sx - (lane.Direction * tailLen), y + bob);

        Raylib.DrawLineEx(tail, head, 1.4f * lane.SizeScale, RenderPalette.WithAlpha(lane.Color, 0.42f));
        RenderPalette.DrawOpticalGlow(glowTex, head, 4.0f * lane.SizeScale, RenderPalette.WithAlpha(lane.Color, 0.45f));
      }
    }
    Raylib.EndBlendMode();
  }

  private static void DrawAtmosphericStormMist(int screenW, int screenH, bool breachActive)
  {
    Color mistColor = breachActive ? new Color(6, 40, 56, 118) : new Color(9, 17, 28, 112);
    Raylib.DrawRectangleGradientV(
        0,
        (int)(screenH * 0.62f),
        screenW,
        (int)(screenH * 0.38f),
        Color.Blank,
        mistColor);
  }
}
