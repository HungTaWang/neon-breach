using System.Numerics;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders weathered skyscrapers with varied UV mapping, low-life rooftop props, flickering neon signs, and clipped puddle reflections.</summary>
internal static class CityArchitectureRenderer
{
  private static readonly string[] TowerLabels = ["HELIOS CORP", "APEX // SEC-01", "K-DYNAMICS", "NEXUS TOWER", "ORBITAL BAY"];
  private static readonly Color[] TowerAccents = [RenderPalette.NeonHotPink, RenderPalette.WarningOrange, RenderPalette.CyberGold, RenderPalette.CryoCyan, RenderPalette.NeonHotPink];

  /// <summary>Layer L4 + L5: Skyscrapers (varied facade UVs) and walkable Cyan-trimmed rooftops & mag-rails.</summary>
  public static void DrawPlatformsAndFacades(
      GameWorld world,
      float clock,
      Texture2D facadeTex,
      Texture2D rooftopTrimTex,
      Texture2D magrailTex,
      Texture2D glowTex,
      Texture2D flareTex,
      List<SceneLightZone> lightZones,
      List<Vector2> steamVents)
  {
    lightZones.Clear();
    steamVents.Clear();

    foreach (var p in world.Platforms)
    {
      switch (p.Kind)
      {
        case PlatformKind.MagRail:
          DrawMagRailPlatform(p, clock, magrailTex, glowTex, flareTex, lightZones);
          break;
        case PlatformKind.ExtractionPad:
          DrawSkyscraperDeck(p, facadeTex, rooftopTrimTex, flareTex, lightZones);
          DrawExtractionBeacon(p, clock, glowTex, flareTex);
          break;
        default:
          DrawSkyscraperDeck(p, facadeTex, rooftopTrimTex, flareTex, lightZones);
          break;
      }
    }
  }

  /// <summary>Layer L6: Low-life background rooftop props (no collision, dark low-contrast silhouettes) rendered after decks and before actors.</summary>
  public static void DrawLowLifeRooftopProps(
      GameWorld world,
      float clock,
      Texture2D glowTex,
      List<Vector2> steamVents)
  {
    var antennaTips = new List<Vector2>(8);

    foreach (var p in world.Platforms)
    {
      if (p.Kind == PlatformKind.MagRail) continue;

      bool isWallPenthouse = p.Width < 90f && p.Height > p.Width;
      if (isWallPenthouse)
      {
        // Exposed vertical conduit pipe & red lightning rod atop comms shaft
        float rodX = p.X + (p.Width * 0.5f);
        DrawAntennaMast(rodX, p.Y, 44f, clock, p.X, glowTex);
        antennaTips.Add(new Vector2(rodX, p.Y - 44f));
        continue;
      }

      // 1. Rusted chain-link & barbed-wire security fence silhouette along rooftop back edge
      DrawRustedBarbedFence(p.X + 14f, p.Y, p.Width - 28f);

      if (p.Width >= 260f)
      {
        // 2. Multi-fan industrial AC condenser unit + rusted steam exhaust pipe
        float acX = p.X + 36f;
        DrawAcUnitSilhouette(acX, p.Y, clock);

        float ventX = acX + 64f;
        float ventTopY = p.Y - 34f;
        DrawExhaustSteamPipe(ventX, p.Y, 34f);
        steamVents.Add(new Vector2(ventX, ventTopY));

        // 3. Exposed dark steel vertical pipe bundle down left facade corner
        DrawSideConduitBundle(p.X + 6f, p.Y + 26f, 220f);

        // 4. Red-blinking lightning rod / communications mast
        float mastX = p.X + p.Width - 34f;
        float mastH = 66f + (((int)p.X % 3) * 14f);
        DrawAntennaMast(mastX, p.Y, mastH, clock, p.X, glowTex);
        antennaTips.Add(new Vector2(mastX, p.Y - mastH + 14f));
      }
    }

    // 5. Overhead sagging catenary cables connecting rooftop masts across alleys
    Color wireColor = new(11, 16, 24, 215);
    for (int i = 1; i < antennaTips.Count; i++)
    {
      Vector2 a = antennaTips[i - 1];
      Vector2 b = antennaTips[i];
      float span = b.X - a.X;
      if (span is < 60f or > 760f) continue;

      Vector2 mid = new((a.X + b.X) * 0.5f, MathF.Max(a.Y, b.Y) + 38f + (MathF.Sin(clock * 1.4f + i) * 2.2f));
      Raylib.DrawSplineSegmentBezierQuadratic(a, mid, b, 1.5f, wireColor);
    }
  }

  /// <summary>Layer L6.5: Clipped vertically flipped rooftop puddle reflections (height-attenuated, never overhanging cliff edges).</summary>
  public static void DrawWetRooftopReflections(
      GameWorld world,
      float clock,
      Texture2D flareTex,
      Texture2D glowTex,
      Func<PlayerAnimState, (Texture2D Texture, int FrameCount, float DrawHeight)> resolveSprite)
  {
    var pl = world.Player;
    var anim = PlayerAnimator.Evaluate(pl, world.PlayerAnimTime);
    var (playerTex, frameCount, drawHeight) = resolveSprite(anim.State);
    int cellW = playerTex.Width / frameCount;
    var playerBox = RenderPalette.ComputeCellBox(pl.X, pl.Y, GameConfig.PlayerWidth, GameConfig.PlayerHeight, cellW, playerTex.Height, drawHeight);

    foreach (var p in world.Platforms)
    {
      if (p.Kind == PlatformKind.MagRail || p.Width < 110f) continue;

      float clipLeft = p.X + 6f;
      float clipRight = p.X + p.Width - 6f;

      // Subtle shimmering puddle reflection bands from overhead cyan edge & corporate signage
      Raylib.BeginBlendMode(BlendMode.Additive);
      for (float rx = clipLeft + 34f; rx < clipRight - 34f; rx += 140f)
      {
        float ripple = 0.65f + (0.35f * MathF.Sin((clock * 3.8f) + (rx * 0.05f)));
        Color pColor = ((int)(rx / 140f) % 3 == 0) ? RenderPalette.NeonHotPink : RenderPalette.CryoCyan;
        RenderPalette.DrawOpticalFlare(flareTex, new Vector2(rx, p.Y + 4f), 64f, 6f, 0f, RenderPalette.WithAlpha(pColor, 0.16f * ripple));
      }
      Raylib.EndBlendMode();

      // Vertically flipped player reflection clipped strictly inside rooftop width [clipLeft, clipRight]
      float heightAboveDeck = p.Y - pl.Bounds.Bottom;
      if (heightAboveDeck < -10f || heightAboveDeck > 92f) continue;
      if (playerBox.X + playerBox.Width <= clipLeft || playerBox.X >= clipRight) continue;

      float heightFade = MathF.Pow(Math.Clamp(1f - (MathF.Max(0f, heightAboveDeck) / 92f), 0f, 1f), 2.2f);
      float reflAlpha = 0.22f * heightFade;
      if (reflAlpha <= 0.01f) continue;

      float reflH = playerBox.Height * 0.60f;
      float reflY = p.Y + 3f + (MathF.Max(0f, heightAboveDeck) * 0.30f);

      float drawLeft = MathF.Max(playerBox.X, clipLeft);
      float drawRight = MathF.Min(playerBox.X + playerBox.Width, clipRight);
      float drawW = drawRight - drawLeft;
      if (drawW <= 2f) continue;

      float uvStartRatio = (drawLeft - playerBox.X) / playerBox.Width;
      float uvSpanRatio = drawW / playerBox.Width;

      float fullCellW = playerTex.Width / (float)frameCount;
      float srcX = (anim.FrameIndex * fullCellW) + ((pl.Facing > 0 ? uvStartRatio : (1f - uvStartRatio - uvSpanRatio)) * fullCellW);
      float srcW = (pl.Facing > 0 ? 1f : -1f) * uvSpanRatio * fullCellW;

      // Negative height flips vertically (boots near p.Y, hood hanging down into puddle)
      var src = new Rectangle(srcX, 0f, srcW, -playerTex.Height);
      var dst = new Rectangle(drawLeft, reflY, drawW, reflH);

      Color reflTint = RenderPalette.WithAlpha(new Color(145, 228, 240, 255), reflAlpha);
      Raylib.DrawTexturePro(playerTex, src, dst, Vector2.Zero, 0f, reflTint);

      Raylib.BeginBlendMode(BlendMode.Additive);
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2((drawLeft + drawRight) * 0.5f, p.Y + 5f), 24f * heightFade, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.14f * heightFade));
      Raylib.EndBlendMode();
    }
  }

  /// <summary>Layer L7: Neon-bordered corporate signs and flush facade EMP nodes with occasional electrical glitch/flicker.</summary>
  public static void DrawCorporateSignageAndNodes(
      GameWorld world,
      float clock,
      Texture2D glowTex,
      Texture2D flareTex,
      List<SceneLightZone> lightZones)
  {
    foreach (var p in world.Platforms)
    {
      if (p.Kind == PlatformKind.MagRail || p.Width < 280f) continue;

      int idx = Math.Abs((int)(p.X / 150f)) % TowerLabels.Length;
      string label = TowerLabels[idx];
      Color accent = TowerAccents[idx];

      // Occasional crisp signal flicker + 2px horizontal glitch offset
      float flickerWave = MathF.Sin((clock * 13.7f) + p.X) * MathF.Sin((clock * 31.3f) + p.Y);
      bool isGlitch = flickerWave > 0.86f;
      float alphaScale = isGlitch ? 0.45f : 0.92f;
      float glitchOffsetX = isGlitch ? (MathF.Sin(clock * 90f) * 2.5f) : 0f;

      float plateX = p.X + 26f + glitchOffsetX;
      float plateY = p.Y + 30f;
      float plateW = 148f;
      float plateH = 22f;

      Raylib.DrawRectangle((int)plateX, (int)plateY, (int)plateW, (int)plateH, new Color(8, 12, 20, 240));
      Raylib.DrawRectangleLines((int)plateX, (int)plateY, (int)plateW, (int)plateH, RenderPalette.WithAlpha(accent, 0.88f * alphaScale));
      Raylib.DrawRectangle((int)plateX, (int)plateY, 4, (int)plateH, RenderPalette.WithAlpha(accent, alphaScale));

      Raylib.BeginBlendMode(BlendMode.Additive);
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2(plateX + (plateW * 0.5f), plateY + (plateH * 0.5f)), 44f, RenderPalette.WithAlpha(accent, 0.14f * alphaScale));
      Raylib.EndBlendMode();

      Raylib.DrawText(label, (int)plateX + 12, (int)plateY + 5, 12, RenderPalette.WithAlpha(RenderPalette.IceWhite, alphaScale));

      // Vertical warm neon strip anchored to skyscraper side pilaster
      float sideX = p.X + p.Width - 22f;
      float sideY = p.Y + 72f;
      float sideH = 128f;
      Color sideNeon = TowerAccents[(idx + 1) % TowerAccents.Length];
      Raylib.DrawRectangle((int)sideX, (int)sideY, 5, (int)sideH, RenderPalette.WithAlpha(sideNeon, 0.85f * alphaScale));
      Raylib.BeginBlendMode(BlendMode.Additive);
      RenderPalette.DrawOpticalFlare(flareTex, new Vector2(sideX + 2.5f, sideY + (sideH * 0.5f)), sideH, 16f, 90f, RenderPalette.WithAlpha(sideNeon, 0.34f * alphaScale));
      Raylib.EndBlendMode();

      lightZones.Add(new SceneLightZone(sideX, sideY + (sideH * 0.4f), 145f, sideNeon));
      lightZones.Add(new SceneLightZone(plateX + (plateW * 0.5f), plateY, 130f, accent));
    }

    // Interactive flush EMP transformer wall junctions
    foreach (var sign in world.Signs)
    {
      var r = sign.Bounds;
      var accent = RenderPalette.ParseHex(sign.AccentHex);

      Raylib.DrawRectangle((int)r.X - 4, (int)r.Y - 3, (int)r.Width + 8, (int)r.Height + 6, new Color(11, 16, 26, 245));
      Raylib.DrawRectangleLines((int)r.X - 4, (int)r.Y - 3, (int)r.Width + 8, (int)r.Height + 6, new Color(46, 62, 82, 215));

      if (sign.Overloaded)
      {
        DrawOverloadedNode(r, sign.FlashTimer, clock, glowTex, flareTex);
        continue;
      }

      float pulse = 0.78f + (0.22f * MathF.Sin((clock * 5.2f) + r.X));
      bool glitch = MathF.Sin((clock * 23f) + r.Y) > 0.94f;
      float gShift = glitch ? 2f : 0f;
      float fade = glitch ? 0.50f : pulse;

      Raylib.DrawRectangle((int)(r.X + gShift), (int)r.Y, (int)r.Width, (int)r.Height, new Color(9, 13, 21, 248));
      Raylib.DrawRectangleLines((int)(r.X + gShift), (int)r.Y, (int)r.Width, (int)r.Height, RenderPalette.WithAlpha(accent, 0.88f * fade));
      Raylib.DrawRectangle((int)(r.X + gShift), (int)r.Y, 4, (int)r.Height, RenderPalette.WithAlpha(accent, fade));

      Raylib.BeginBlendMode(BlendMode.Additive);
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2(r.CenterX, r.CenterY), 24f, RenderPalette.WithAlpha(accent, 0.24f * fade));
      Raylib.EndBlendMode();

      Raylib.DrawText(sign.Label, (int)(r.X + 16 + gShift), (int)r.Y + 10, 13, RenderPalette.WithAlpha(RenderPalette.IceWhite, fade));
      lightZones.Add(new SceneLightZone(r.CenterX, r.CenterY, 120f, accent));
    }
  }

  private static void DrawSkyscraperDeck(
      Platform p,
      Texture2D facadeTex,
      Texture2D rooftopTrimTex,
      Texture2D flareTex,
      List<SceneLightZone> lightZones)
  {
    bool isWallPenthouse = p.Width < 90f && p.Height > p.Width;
    if (isWallPenthouse)
    {
      DrawVariedCurtainWall(facadeTex, p.X, p.Y + 10f, p.Width, p.Height - 10f, p.X, p.Y);
      Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, 10, new Color(24, 34, 48, 255));
      Raylib.DrawRectangle((int)p.X - 2, (int)p.Y, (int)p.Width + 4, 3, RenderPalette.CryoCyan);
      return;
    }

    float visualHeight = MathF.Max(p.Height, 580f);

    // Per-building deterministic UV offset & horizontal mirror so broken/lit windows never repeat uniformly
    DrawVariedCurtainWall(facadeTex, p.X, p.Y + 52f, p.Width, visualHeight - 52f, p.X, p.Y);
    DrawHorizontalTiledTexture(rooftopTrimTex, p.X, p.Y, p.Width, 74f);

    // Side structural concrete pilasters
    Raylib.DrawRectangle((int)p.X, (int)p.Y, 6, (int)visualHeight, new Color(22, 30, 44, 240));
    Raylib.DrawLine((int)p.X, (int)p.Y, (int)p.X, (int)(p.Y + visualHeight), new Color(110, 165, 196, 115));
    Raylib.DrawRectangle((int)(p.X + p.Width - 7f), (int)p.Y, 7, (int)visualHeight, new Color(7, 11, 18, 245));

    // Crisp Cyan (#00F5D4) top guidance glints along playable rooftop surface
    Raylib.BeginBlendMode(BlendMode.Additive);
    for (float x = p.X + 64f; x < p.X + p.Width - 64f; x += 170f)
    {
      RenderPalette.DrawOpticalFlare(flareTex, new Vector2(x, p.Y + 1f), 115f, 7f, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.48f));
    }
    Raylib.EndBlendMode();

    lightZones.Add(new SceneLightZone(p.X + (p.Width * 0.5f), p.Y, MathF.Min(210f, p.Width * 0.6f), RenderPalette.CryoCyan));
  }

  private static void DrawVariedCurtainWall(Texture2D tex, float x, float y, float width, float height, float seedX, float seedY)
  {
    int tileW = tex.Width;
    int tileH = tex.Height;

    // Anti-tiling offset & horizontal mirror per building
    int hash = Math.Abs(((int)seedX * 73856093) ^ ((int)seedY * 19349663));
    float uvOffsetX = (hash % 7) * 64f;
    float uvOffsetY = ((hash >> 3) % 5) * 64f;
    bool flipX = ((hash >> 6) & 1) == 1;

    for (float dy = 0f; dy < height;)
    {
      float wrappedY = (uvOffsetY + dy) % tileH;
      float availH = MathF.Min(tileH - wrappedY, height - dy);

      for (float dx = 0f; dx < width;)
      {
        float wrappedX = (uvOffsetX + dx) % tileW;
        float availW = MathF.Min(tileW - wrappedX, width - dx);

        float srcW = flipX ? -availW : availW;
        var src = new Rectangle(wrappedX, wrappedY, srcW, availH);
        var dst = new Rectangle(x + dx, y + dy, availW, availH);
        Raylib.DrawTexturePro(tex, src, dst, Vector2.Zero, 0f, Color.White);

        dx += availW;
      }

      dy += availH;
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

  private static void DrawMagRailPlatform(
      Platform p,
      float clock,
      Texture2D magrailTex,
      Texture2D glowTex,
      Texture2D flareTex,
      List<SceneLightZone> lightZones)
  {
    DrawHorizontalTiledTexture(magrailTex, p.X, p.Y, p.Width, p.Height);

    Raylib.BeginBlendMode(BlendMode.Additive);
    // Crisp Cyan (#00F5D4) top playable rail guide line
    RenderPalette.DrawOpticalFlare(flareTex, new Vector2(p.X + (p.Width * 0.5f), p.Y + 1f), p.Width, 6f, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.55f));

    for (float px = p.X + 42f; px < p.X + p.Width - 28f; px += 98f)
    {
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2(px, p.Y + p.Height + 2f), 17f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.36f));
    }

    float pulseSpan = Math.Max(40f, p.Width - 24f);
    float pulseX = p.X + 12f + ((clock * 240f) % pulseSpan);
    RenderPalette.DrawOpticalFlare(flareTex, new Vector2(pulseX, p.Y + 2f), 74f, 8f, 0f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.80f));
    Raylib.EndBlendMode();

    lightZones.Add(new SceneLightZone(p.X + (p.Width * 0.5f), p.Y, 165f, RenderPalette.CryoCyan));
  }

  private static void DrawExtractionBeacon(Platform p, float clock, Texture2D glowTex, Texture2D flareTex)
  {
    float padCenterX = p.X + (p.Width * 0.5f);
    float padTopY = p.Y;
    float pulse = 0.72f + (0.28f * MathF.Sin(clock * 3.8f));

    Raylib.BeginBlendMode(BlendMode.Additive);
    RenderPalette.DrawSoftQuad(
        new Vector2(padCenterX - 58f, padTopY),
        new Vector2(padCenterX + 58f, padTopY),
        new Vector2(padCenterX + 86f, padTopY - 260f),
        new Vector2(padCenterX - 86f, padTopY - 260f),
        RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.085f * pulse));

    RenderPalette.DrawOpticalFlare(flareTex, new Vector2(padCenterX, padTopY + 1f), 195f, 10f, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.78f * pulse));
    Raylib.EndBlendMode();

    foreach (float side in (ReadOnlySpan<float>)[-76f, 76f])
    {
      float px = padCenterX + side;
      Raylib.DrawRectangle((int)px - 3, (int)padTopY - 36, 6, 36, new Color(22, 32, 46, 255));
      Raylib.BeginBlendMode(BlendMode.Additive);
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2(px, padTopY - 38f), 11f, RenderPalette.WithAlpha(RenderPalette.CyberGold, 0.78f * pulse));
      Raylib.EndBlendMode();
    }

    Raylib.DrawText("EXTRACTION ZONE // HELIPAD", (int)padCenterX - 96, (int)padTopY - 28, 13, new Color(220, 244, 252, 235));
  }

  private static void DrawRustedBarbedFence(float startX, float deckY, float width)
  {
    if (width < 48f) return;

    Color steel = new(24, 30, 38, 220);
    Color rustWire = new(46, 34, 28, 200);
    float fenceTopY = deckY - 24f;
    float midRailY = deckY - 12f;

    Raylib.DrawLineEx(new Vector2(startX, fenceTopY), new Vector2(startX + width, fenceTopY), 1.4f, steel);
    Raylib.DrawLineEx(new Vector2(startX, midRailY), new Vector2(startX + width, midRailY), 1.2f, steel);
    // Rusted barbed top strand
    Raylib.DrawLineEx(new Vector2(startX, fenceTopY - 4f), new Vector2(startX + width, fenceTopY - 4f), 1.0f, rustWire);

    for (float x = startX; x <= startX + width; x += 36f)
    {
      Raylib.DrawLineEx(new Vector2(x, fenceTopY - 5f), new Vector2(x, deckY), 1.6f, steel);
      if (x + 18f <= startX + width)
      {
        // Subtle chain-link diagonal mesh & barbed X knot
        Raylib.DrawLine((int)x + 6, (int)fenceTopY, (int)x + 18, (int)deckY, new Color(22, 28, 36, 140));
        Raylib.DrawLine((int)x + 18, (int)fenceTopY - 6, (int)x + 22, (int)fenceTopY - 2, rustWire);
      }
    }
  }

  private static void DrawAcUnitSilhouette(float x, float deckY, float clock)
  {
    float y = deckY - 26f;
    Raylib.DrawRectangle((int)x, (int)y, 48, 26, new Color(15, 20, 28, 248));
    Raylib.DrawRectangleLines((int)x, (int)y, 48, 26, new Color(34, 44, 58, 210));
    // Circular industrial fan shroud & rotating dark silhouette blades
    Vector2 fanCenter = new(x + 16f, y + 13f);
    Raylib.DrawCircleV(fanCenter, 9f, new Color(8, 11, 16, 255));
    float spin = clock * 420f;
    Raylib.DrawPolyLinesEx(fanCenter, 4, 8f, spin, 1.8f, new Color(30, 38, 50, 255));
    for (int i = 0; i < 4; i++)
    {
      Raylib.DrawLine((int)x + 30, (int)y + 5 + (i * 5), (int)x + 43, (int)y + 5 + (i * 5), new Color(24, 32, 44, 255));
    }
  }

  private static void DrawExhaustSteamPipe(float x, float deckY, float height)
  {
    Raylib.DrawRectangle((int)x - 3, (int)(deckY - height), 6, (int)height, new Color(18, 24, 34, 245));
    Raylib.DrawRectangle((int)x - 5, (int)(deckY - height), 10, 4, new Color(28, 36, 48, 255));
  }

  private static void DrawSideConduitBundle(float x, float topY, float len)
  {
    Color pipe = new(16, 22, 32, 240);
    Raylib.DrawLineEx(new Vector2(x, topY), new Vector2(x, topY + len), 2.5f, pipe);
    Raylib.DrawLineEx(new Vector2(x + 4f, topY + 6f), new Vector2(x + 4f, topY + len - 18f), 1.8f, pipe);
  }

  private static void DrawAntennaMast(float x, float deckY, float height, float clock, float phaseSeed, Texture2D glowTex)
  {
    Raylib.DrawLineEx(new Vector2(x, deckY), new Vector2(x, deckY - height), 2.0f, new Color(20, 27, 38, 240));
    Raylib.DrawLineEx(new Vector2(x - 8f, deckY - (height * 0.65f)), new Vector2(x + 8f, deckY - (height * 0.65f)), 1.4f, new Color(28, 38, 52, 225));

    float strobe = 0.20f + (0.80f * MathF.Pow(MathF.Max(0f, MathF.Sin((clock * 3.5f) + phaseSeed)), 4f));
    Raylib.BeginBlendMode(BlendMode.Additive);
    RenderPalette.DrawOpticalGlow(glowTex, new Vector2(x, deckY - height - 1f), 10f * strobe, RenderPalette.WithAlpha(RenderPalette.SurgicalCrimson, 0.72f * strobe));
    RenderPalette.DrawOpticalGlow(glowTex, new Vector2(x, deckY - height - 1f), 3f, RenderPalette.WithAlpha(RenderPalette.IceWhite, strobe));
    Raylib.EndBlendMode();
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
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2(r.CenterX, r.CenterY), radius * 0.55f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.75f * fade));
      RenderPalette.DrawOpticalFlare(flareTex, new Vector2(r.CenterX, r.CenterY), radius * 1.8f, 22f * fade, 0f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.90f * fade));
      Raylib.DrawCircleLines((int)r.CenterX, (int)r.CenterY, radius, RenderPalette.WithAlpha(RenderPalette.CryoCyan, fade * 0.85f));
      Raylib.EndBlendMode();
    }
  }
}
