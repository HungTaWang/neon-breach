using System.Numerics;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders brutalist concrete-and-truss foreground skyscrapers, exterior pipes, fire escapes, rooftop gantries, and wet reflections.</summary>
internal static class CityArchitectureRenderer
{
  /// <summary>Layer L4 + L5: Brutalist skyscrapers (varied UVs) and subtle rain-slick platform guides.</summary>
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

    int towerIndex = 0;
    int magrailIndex = 0;
    foreach (var p in world.Platforms)
    {
      switch (p.Kind)
      {
        case PlatformKind.MagRail:
          DrawMagRailPlatform(p, clock, magrailTex, glowTex, flareTex, lightZones, magrailIndex++);
          break;
        case PlatformKind.CargoCrane:
          DrawCargoCranePlatform(p, clock, glowTex, flareTex, lightZones);
          break;
        case PlatformKind.SkyCatwalk:
          DrawSkyCatwalkPlatform(p, clock, glowTex, flareTex, lightZones);
          break;
        case PlatformKind.ExtractionPad:
          DrawSkyscraperDeck(p, clock, facadeTex, rooftopTrimTex, flareTex, lightZones, towerIndex++);
          DrawExtractionBeacon(p, clock, glowTex, flareTex);
          break;
        default:
          DrawSkyscraperDeck(p, clock, facadeTex, rooftopTrimTex, flareTex, lightZones, towerIndex++);
          break;
      }
    }
  }

  /// <summary>Layer L6: Gritty industrial rooftop & exterior wall details varied per building archetype.</summary>
  public static void DrawLowLifeRooftopProps(
      GameWorld world,
      float clock,
      Texture2D glowTex,
      List<Vector2> steamVents)
  {
    var antennaTips = new List<Vector2>(16);

    // 1. Inter-building overhead steel catwalks & angled diagonal alley bridges between neighboring rooftops
    DrawAlleyBridgesBetweenBuildings(world.Platforms);

    // Subtle holographic switchback chevron beacons on tall turnaround wall-jump shafts
    foreach (var p in world.Platforms)
    {
      if (p.Kind == PlatformKind.Rooftop && p.Width < 90f && p.Height > p.Width)
      {
        bool turnLeft = p.X > 1500f;
        float arrowY = p.Y + 26f;
        float arrowX = turnLeft ? p.X - 24f : p.X + p.Width + 24f;
        float dirSign = turnLeft ? -1f : 1f;
        float pulse = 0.45f + (0.45f * MathF.Sin((clock * 4.5f) + p.Y));
        Color guideCol = RenderPalette.WithAlpha(RenderPalette.CryoCyan, pulse);
        for (int c = 0; c < 2; c++)
        {
          float cx = arrowX + (dirSign * c * 10f);
          Raylib.DrawLineEx(new Vector2(cx - (dirSign * 6f), arrowY - 7f), new Vector2(cx + (dirSign * 4f), arrowY), 2.2f, guideCol);
          Raylib.DrawLineEx(new Vector2(cx + (dirSign * 4f), arrowY), new Vector2(cx - (dirSign * 6f), arrowY + 7f), 2.2f, guideCol);
        }
      }
    }

    int towerIndex = 0;
    foreach (var p in world.Platforms)
    {
      if (p.Kind is PlatformKind.MagRail or PlatformKind.CargoCrane or PlatformKind.SkyCatwalk) continue;

      int variant = towerIndex++ % 4;
      bool isWallPenthouse = p.Width < 90f && p.Height > p.Width;
      if (isWallPenthouse)
      {
        float rodX = p.X + (p.Width * 0.5f);
        DrawAntennaMast(rodX, p.Y, 44f, clock, p.X, glowTex);
        antennaTips.Add(new Vector2(rodX, p.Y - 44f));
        continue;
      }

      // 2. Thin dark steel rooftop safety railing behind characters
      DrawRustedGuardRail(p.X + 12f, p.Y, p.Width - 24f);

      if (p.Width >= 240f)
      {
        // 3. Rooftop industrial condenser box & steam exhaust pipe (alternated by variant, keeping AC EMP node visible)
        float acX = p.X + 34f;
        DrawRooftopAcUnit(acX, p.Y, clock);
        if (variant is 2 or 3 && p.Width >= 320f)
        {
          DrawRooftopAcUnit(acX + 48f, p.Y, clock + 1.2f);
        }

        float ventX = variant == 1 ? p.X + p.Width - 78f : acX + 64f;
        float ventH = variant == 2 ? 44f : 32f;
        DrawExhaustSteamPipe(ventX, p.Y, ventH);
        steamVents.Add(new Vector2(ventX, p.Y - ventH));

        // 4. Archetype rooftop superstructure silhouette (water tower, skylight penthouse, gantry crane, mechanical shed)
        switch (variant)
        {
          case 0 when p.Width >= 340f:
            DrawRooftopGantryFrame(p.X + (p.Width * 0.5f) - 48f, p.Y, 96f, 68f, clock);
            break;
          case 1:
            DrawGlassSkylightPenthouse(p.X + (p.Width * 0.52f) - 38f, p.Y, 76f, 26f);
            DrawRadarDishSilhouette(p.X + 116f, p.Y);
            break;
          case 2:
            DrawRooftopWaterTower(p.X + p.Width - 118f, p.Y, 44f, 58f);
            float twinVentX = ventX + 16f;
            DrawExhaustSteamPipe(twinVentX, p.Y, 52f);
            steamVents.Add(new Vector2(twinVentX, p.Y - 52f));
            break;
          case 3:
            DrawMechanicalShedSilhouette(p.X + (p.Width * 0.45f) - 32f, p.Y, 64f, 34f);
            if (p.Width >= 340f)
            {
              DrawRadarDishSilhouette(p.X + p.Width - 94f, p.Y);
            }
            break;
        }

        // 5. Wall-mounted exterior details varied per building archetype
        DrawWallIndustrialDetails(p, clock, variant, glowTex);

        // 6. Subtle blinking aviation strobe atop communications mast (alternated mast height & X)
        float mastX = variant == 1 ? p.X + 26f : p.X + p.Width - 34f;
        float mastH = 58f + ((variant * 13) % 30);
        DrawAntennaMast(mastX, p.Y, mastH, clock, p.X, glowTex);
        antennaTips.Add(new Vector2(mastX, p.Y - mastH + 14f));
      }
    }

    // 7. Sagging overhead steel cables between rooftop masts
    Color wireColor = new(13, 17, 22, 215);
    for (int i = 1; i < antennaTips.Count; i++)
    {
      Vector2 a = antennaTips[i - 1];
      Vector2 b = antennaTips[i];
      float span = b.X - a.X;
      if (span is < 60f or > 760f) continue;

      Vector2 mid = new((a.X + b.X) * 0.5f, MathF.Max(a.Y, b.Y) + 36f + (MathF.Sin(clock * 1.3f + i) * 2.0f));
      Raylib.DrawSplineSegmentBezierQuadratic(a, mid, b, 1.4f, wireColor);
    }
  }

  /// <summary>Layer L6.5: Clipped vertically flipped rooftop puddle reflections (height-attenuated, clamped to rooftop width).</summary>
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
      if (p.Kind is PlatformKind.MagRail or PlatformKind.CargoCrane or PlatformKind.SkyCatwalk || p.Width < 110f) continue;

      float clipLeft = p.X + 6f;
      float clipRight = p.X + p.Width - 6f;

      // Subtle cool damp specular sheen on wet rooftop concrete
      Raylib.BeginBlendMode(BlendMode.Additive);
      for (float rx = clipLeft + 44f; rx < clipRight - 44f; rx += 155f)
      {
        float ripple = 0.72f + (0.28f * MathF.Sin((clock * 3.4f) + (rx * 0.05f)));
        RenderPalette.DrawOpticalFlare(flareTex, new Vector2(rx, p.Y + 3f), 64f, 5f, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.12f * ripple));
      }
      Raylib.EndBlendMode();

      float heightAboveDeck = p.Y - pl.Bounds.Bottom;
      if (heightAboveDeck < -10f || heightAboveDeck > 92f) continue;
      if (playerBox.X + playerBox.Width <= clipLeft || playerBox.X >= clipRight) continue;

      float heightFade = MathF.Pow(Math.Clamp(1f - (MathF.Max(0f, heightAboveDeck) / 92f), 0f, 1f), 2.2f);
      float reflAlpha = 0.20f * heightFade;
      if (reflAlpha <= 0.01f) continue;

      float reflH = playerBox.Height * 0.58f;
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

      var src = new Rectangle(srcX, 0f, srcW, -playerTex.Height);
      var dst = new Rectangle(drawLeft, reflY, drawW, reflH);

      Color reflTint = RenderPalette.WithAlpha(new Color(140, 210, 224, 255), reflAlpha);
      Raylib.DrawTexturePro(playerTex, src, dst, Vector2.Zero, 0f, reflTint);

      Raylib.BeginBlendMode(BlendMode.Additive);
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2((drawLeft + drawRight) * 0.5f, p.Y + 4f), 22f * heightFade, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.12f * heightFade));
      Raylib.EndBlendMode();
    }
  }

  /// <summary>Layer L7: Renders EMP overload shockwaves without drawing any signboard boxes on building facades.</summary>
  public static void DrawCorporateSignageAndNodes(
      GameWorld world,
      float clock,
      Texture2D glowTex,
      Texture2D flareTex,
      List<SceneLightZone> lightZones)
  {
    _ = clock;
    _ = lightZones;

    foreach (var sign in world.Signs)
    {
      if (sign.Overloaded && sign.FlashTimer > 0f)
      {
        DrawOverloadedNode(sign.Bounds, sign.FlashTimer, glowTex, flareTex);
      }
    }
  }

  private static void DrawSkyscraperDeck(
      Platform p,
      float clock,
      Texture2D facadeTex,
      Texture2D rooftopTrimTex,
      Texture2D flareTex,
      List<SceneLightZone> lightZones,
      int towerIndex)
  {
    int variant = towerIndex % 4;
    bool isWallPenthouse = p.Width < 90f && p.Height > p.Width;
    if (isWallPenthouse)
    {
      DrawVariedCurtainWall(facadeTex, p.X, p.Y + 10f, p.Width, p.Height - 10f, p.X, p.Y, new Color(218, 228, 240, 255));
      Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, 10, new Color(34, 40, 48, 255));
      Raylib.DrawRectangle((int)p.X - 2, (int)p.Y, (int)p.Width + 4, 2, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.72f));
      return;
    }

    float visualHeight = MathF.Max(p.Height, 980f - p.Y);
    float facadeX = p.Kind == PlatformKind.ExtractionPad ? p.X + 76f : p.X;
    float facadeW = p.Kind == PlatformKind.ExtractionPad ? MathF.Max(160f, p.Width - 76f) : p.Width;
    Color wallTint = variant switch
    {
      1 => new Color(208, 228, 248, 255), // Corporate cool glass atrium
      2 => new Color(238, 222, 212, 255), // Oxidized industrial refinery steel
      3 => new Color(212, 216, 224, 255), // Dark gritty underbelly concrete
      _ => new Color(242, 246, 255, 255), // Classic slate brutalist concrete
    };

    DrawVariedCurtainWall(facadeTex, facadeX, p.Y + 42f, facadeW, visualHeight - 42f, p.X, p.Y, wallTint);
    if (p.Kind == PlatformKind.ExtractionPad)
    {
      // Cantilevered steel helipad overhang truss supporting the left deck jutting out from spire core
      Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, 34, new Color(20, 26, 34, 252));
      Raylib.DrawLineEx(new Vector2(p.X + 6f, p.Y + 34f), new Vector2(facadeX + 8f, p.Y + 104f), 4.5f, new Color(34, 42, 54, 250));
      Raylib.DrawLineEx(new Vector2(p.X + 40f, p.Y + 34f), new Vector2(facadeX + 8f, p.Y + 68f), 2.5f, new Color(46, 56, 70, 235));
    }
    DrawHorizontalTiledTexture(rooftopTrimTex, p.X, p.Y, p.Width, variant == 2 ? 74f : 68f);

    // Variant architectural facade ribs, vertical mullions, horizontal concrete bands, or structural X-bracing
    switch (variant)
    {
      case 1:
        for (float mx = facadeX + 72f; mx < facadeX + facadeW - 36f; mx += 108f)
        {
          Raylib.DrawRectangle((int)mx, (int)(p.Y + 42f), 5, (int)(visualHeight - 42f), new Color(16, 22, 30, 235));
          Raylib.DrawLine((int)mx + 2, (int)(p.Y + 60f), (int)mx + 2, (int)(p.Y + visualHeight - 60f), RenderPalette.WithAlpha(RenderPalette.SapphireBlue, 0.24f));
        }
        break;
      case 2:
        for (float sy = p.Y + 132f; sy < p.Y + visualHeight - 60f; sy += 128f)
        {
          Raylib.DrawRectangle((int)facadeX + 6, (int)sy, (int)facadeW - 14, 12, new Color(26, 28, 32, 245));
          Raylib.DrawLine((int)facadeX + 6, (int)sy, (int)(facadeX + facadeW - 8f), (int)sy, new Color(96, 82, 72, 130));
        }
        break;
      case 3:
        float bayW = MathF.Min(110f, facadeW - 28f);
        if (bayW >= 60f)
        {
          for (float sy = p.Y + 94f; sy < p.Y + 340f; sy += 116f)
          {
            Raylib.DrawLineEx(new Vector2(facadeX + 12f, sy), new Vector2(facadeX + 12f + bayW, sy + 72f), 2.4f, new Color(20, 24, 30, 225));
            Raylib.DrawLineEx(new Vector2(facadeX + 12f + bayW, sy), new Vector2(facadeX + 12f, sy + 72f), 2.4f, new Color(20, 24, 30, 225));
          }
        }
        break;
    }

    // Brutalist precast concrete corner pilasters (varied width/bevel per variant)
    int leftPierW = variant == 2 ? 10 : 7;
    Raylib.DrawRectangle((int)facadeX, (int)p.Y, leftPierW, (int)visualHeight, new Color(32, 37, 44, 248));
    Raylib.DrawLine((int)facadeX, (int)p.Y, (int)facadeX, (int)(p.Y + visualHeight), new Color(82, 98, 112, 110));
    Raylib.DrawRectangle((int)(facadeX + facadeW - 8f), (int)p.Y, 8, (int)visualHeight, new Color(14, 17, 22, 248));

    // Restrained damp cyan specular glints along rooftop lip + subtle warm architectural accent on Variant 3
    Raylib.BeginBlendMode(BlendMode.Additive);
    for (float x = p.X + 64f; x < p.X + p.Width - 64f; x += 180f)
    {
      RenderPalette.DrawOpticalFlare(flareTex, new Vector2(x, p.Y + 1f), 96f, 5f, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.30f));
    }
    if (variant == 3 && ((int)clock % 7) >= 0)
    {
      RenderPalette.DrawOpticalFlare(flareTex, new Vector2(p.X + (p.Width * 0.5f), p.Y + 86f), 44f, 4f, 0f, RenderPalette.WithAlpha(RenderPalette.WarningOrange, 0.16f));
    }
    Raylib.EndBlendMode();

    lightZones.Add(new SceneLightZone(p.X + (p.Width * 0.5f), p.Y, MathF.Min(195f, p.Width * 0.55f), RenderPalette.CryoCyan));
  }

  private static void DrawVariedCurtainWall(Texture2D tex, float x, float y, float width, float height, float seedX, float seedY, Color tint)
  {
    int tileW = tex.Width;
    int tileH = tex.Height;

    int hash = Math.Abs(((int)seedX * 73856093) ^ ((int)seedY * 19349663));
    float uvOffsetX = (hash % 4) * 128f;
    float uvOffsetY = ((hash >> 2) % 6) * 64f;
    bool flipX = ((hash >> 5) & 1) == 1;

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
        Raylib.DrawTexturePro(tex, src, dst, Vector2.Zero, 0f, tint);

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

  private static void DrawAlleyBridgesBetweenBuildings(IReadOnlyList<Platform> platforms)
  {
    // Collect consecutive wide skyscrapers so overhead MagRail bridges don't block alley catwalks
    Color steelDark = new(20, 24, 30, 242);
    Color steelMid = new(36, 42, 50, 240);

    var rooftops = new List<Platform>(12);
    for (int i = 0; i < platforms.Count; i++)
    {
      var p = platforms[i];
      if ((p.Kind == PlatformKind.Rooftop || p.Kind == PlatformKind.ExtractionPad) && p.Width >= 90f)
      {
        rooftops.Add(p);
      }
    }

    for (int i = 0; i < rooftops.Count - 1; i++)
    {
      var a = rooftops[i];
      var b = rooftops[i + 1];
      float gap = b.X - (a.X + a.Width);
      if (gap is < 24f or > 210f) continue;

      float x0 = a.X + a.Width - 4f;
      float x1 = b.X + 4f;

      // Alternate between angled steel girder catwalks and flat utility pipe spans
      float y0 = a.Y + 6f;
      float y1 = b.Y + 6f;
      if ((i % 2) == 0)
      {
        Raylib.DrawLineEx(new Vector2(x0, y0), new Vector2(x1, y1), 5f, steelMid);
        Raylib.DrawLineEx(new Vector2(x0, y0 - 12f), new Vector2(x1, y1 - 12f), 1.6f, steelDark);
      }

      // Lower horizontal steel utility pipe bridge spanning deep between skyscraper facades
      for (float bridgeY = MathF.Max(a.Y, b.Y) + 92f; bridgeY < 680f; bridgeY += 126f)
      {
        Raylib.DrawRectangle((int)x0, (int)bridgeY, (int)(x1 - x0), 12, steelDark);
        Raylib.DrawRectangle((int)x0, (int)bridgeY, (int)(x1 - x0), 2, steelMid);
        for (float bx = x0 + 6f; bx + 14f < x1; bx += 16f)
        {
          Raylib.DrawLineEx(new Vector2(bx, bridgeY + 2f), new Vector2(bx + 12f, bridgeY + 11f), 1.6f, steelMid);
        }
      }
    }
  }

  private static void DrawWallIndustrialDetails(Platform p, float clock, int variant, Texture2D glowTex)
  {
    Color iron = new(24, 29, 36, 245);
    Color pipeSteel = new(18, 22, 28, 248);

    // 1. Exterior vertical steel ladder & stacked fire-escape balconies (flipped left/right by variant)
    if (p.Width >= 280f)
    {
      bool ladderLeft = (variant % 2) == 1;
      float ladX = ladderLeft ? p.X + 32f : p.X + p.Width - 42f;
      float ladTop = p.Y + 22f;
      float ladBottom = p.Y + 340f;
      Raylib.DrawLineEx(new Vector2(ladX, ladTop), new Vector2(ladX, ladBottom), 2.0f, iron);
      Raylib.DrawLineEx(new Vector2(ladX + 10f, ladTop), new Vector2(ladX + 10f, ladBottom), 2.0f, iron);
      for (float ry = ladTop + 8f; ry < ladBottom; ry += 14f)
      {
        Raylib.DrawLine((int)ladX, (int)ry, (int)ladX + 10, (int)ry, iron);
      }

      float balcX = ladderLeft ? p.X - 22f : p.X + p.Width - 22f;
      for (float by = p.Y + 86f; by < p.Y + 320f; by += 64f)
      {
        Raylib.DrawRectangle((int)balcX, (int)by, 44, 5, iron);
        Raylib.DrawRectangleLines((int)balcX, (int)by - 14, 44, 14, new Color(36, 43, 52, 235));
      }

      if (variant == 3)
      {
        Raylib.BeginBlendMode(BlendMode.Additive);
        RenderPalette.DrawOpticalGlow(glowTex, new Vector2(balcX + 22f, p.Y + 136f), 16f, RenderPalette.WithAlpha(RenderPalette.WarningOrange, 0.28f));
        Raylib.EndBlendMode();
      }
    }

    // 2. Curved industrial pipe cluster & wall-bolted AC units mounted on facade concrete spandrels
    float pipeX = (variant % 2) == 1 ? p.X + p.Width - 34f : p.X + 26f;
    float pipeBranch = (variant % 2) == 1 ? -46f : 46f;
    Raylib.DrawLineEx(new Vector2(pipeX, p.Y + 54f), new Vector2(pipeX, p.Y + 240f), 4.0f, pipeSteel);
    Raylib.DrawLineEx(new Vector2(pipeX + 7f, p.Y + 62f), new Vector2(pipeX + 7f, p.Y + 220f), 2.8f, pipeSteel);
    Raylib.DrawLineEx(new Vector2(pipeX, p.Y + 148f), new Vector2(pipeX + pipeBranch, p.Y + 148f), 3.4f, pipeSteel);

    int acCount = variant == 1 ? 1 : 2;
    for (int i = 0; i < acCount; i++)
    {
      float acX = p.X + 54f + (i * 112f);
      float acY = p.Y + 96f + (i * 64f);
      if (acX + 48f > p.X + p.Width - 40f) break;
      DrawAcBox(acX, acY, 44, 24, clock + i);
    }
  }

  private static void DrawGlassSkylightPenthouse(float x, float deckY, float width, float height)
  {
    Color frame = new(20, 26, 34, 240);
    Color glass = new(16, 34, 48, 210);
    Raylib.DrawRectangle((int)x, (int)(deckY - height), (int)width, (int)height, glass);
    Raylib.DrawRectangleLines((int)x, (int)(deckY - height), (int)width, (int)height, frame);
    for (float mx = x + 16f; mx < x + width - 6f; mx += 16f)
    {
      Raylib.DrawLine((int)mx, (int)(deckY - height), (int)mx, (int)deckY, frame);
    }
    Raylib.DrawLineEx(new Vector2(x - 4f, deckY - height), new Vector2(x + width + 4f, deckY - height), 2.4f, new Color(46, 58, 72, 240));
  }

  private static void DrawRooftopWaterTower(float x, float deckY, float width, float height)
  {
    Color legSteel = new(20, 24, 30, 245);
    Color tankBody = new(28, 33, 40, 248);
    float tankH = height * 0.56f;
    float legsH = height - tankH;
    float tankY = deckY - height;

    // Cross-braced steel stilts
    Raylib.DrawLineEx(new Vector2(x + 6f, deckY), new Vector2(x + 10f, deckY - legsH), 2.4f, legSteel);
    Raylib.DrawLineEx(new Vector2(x + width - 6f, deckY), new Vector2(x + width - 10f, deckY - legsH), 2.4f, legSteel);
    Raylib.DrawLineEx(new Vector2(x + 6f, deckY), new Vector2(x + width - 10f, deckY - legsH), 1.4f, legSteel);
    Raylib.DrawLineEx(new Vector2(x + width - 6f, deckY), new Vector2(x + 10f, deckY - legsH), 1.4f, legSteel);

    // Cylindrical tank silhouette + conical cap
    Raylib.DrawRectangle((int)x, (int)tankY, (int)width, (int)tankH, tankBody);
    Raylib.DrawRectangleLines((int)x, (int)tankY, (int)width, (int)tankH, new Color(46, 54, 64, 230));
    Raylib.DrawTriangle(
        new Vector2(x - 3f, tankY),
        new Vector2(x + width + 3f, tankY),
        new Vector2(x + (width * 0.5f), tankY - 12f),
        legSteel);
  }

  private static void DrawMechanicalShedSilhouette(float x, float deckY, float width, float height)
  {
    Color shed = new(22, 26, 33, 242);
    Raylib.DrawRectangle((int)x, (int)(deckY - height), (int)width, (int)height, shed);
    Raylib.DrawRectangleLines((int)x, (int)(deckY - height), (int)width, (int)height, new Color(44, 52, 62, 225));
    for (float sx = x + 8f; sx < x + width - 6f; sx += 10f)
    {
      Raylib.DrawLine((int)sx, (int)(deckY - height + 4f), (int)sx, (int)deckY, new Color(14, 17, 22, 235));
    }
  }

  private static void DrawRooftopGantryFrame(float x, float deckY, float width, float height, float clock)
  {
    Color beam = new(22, 27, 34, 245);
    Color flange = new(38, 46, 56, 235);
    float topY = deckY - height;

    // Twin structural legs with diagonal gusset braces
    Raylib.DrawRectangle((int)x + 6, (int)topY, 6, (int)height, beam);
    Raylib.DrawRectangle((int)(x + width - 12f), (int)topY, 6, (int)height, beam);
    Raylib.DrawLineEx(new Vector2(x + 9f, deckY - 18f), new Vector2(x + 28f, topY + 10f), 2.2f, beam);
    Raylib.DrawLineEx(new Vector2(x + width - 9f, deckY - 18f), new Vector2(x + width - 28f, topY + 10f), 2.2f, beam);

    // Overhead bridge crane beam
    Raylib.DrawRectangle((int)x - 10, (int)topY, (int)width + 20, 9, beam);
    Raylib.DrawRectangle((int)x - 10, (int)topY, (int)width + 20, 2, flange);

    // Hanging industrial power cables swaying lightly under gantry crossbeam
    float sway = MathF.Sin(clock * 1.6f) * 2.5f;
    Raylib.DrawSplineSegmentBezierQuadratic(
        new Vector2(x + 14f, topY + 9f),
        new Vector2(x + (width * 0.5f) + sway, topY + 34f),
        new Vector2(x + width - 14f, topY + 9f),
        1.5f,
        new Color(14, 18, 24, 230));
  }

  private static void DrawRadarDishSilhouette(float x, float deckY)
  {
    Color dishSteel = new(24, 30, 38, 240);
    Raylib.DrawLineEx(new Vector2(x, deckY), new Vector2(x, deckY - 18f), 2.5f, dishSteel);
    Raylib.DrawCircleSector(new Vector2(x + 4f, deckY - 24f), 14f, 115f, 245f, 10, dishSteel);
    Raylib.DrawLineEx(new Vector2(x + 4f, deckY - 24f), new Vector2(x - 6f, deckY - 30f), 1.5f, new Color(40, 48, 60, 240));
  }

  private static void DrawMagRailPlatform(
      Platform p,
      float clock,
      Texture2D magrailTex,
      Texture2D glowTex,
      Texture2D flareTex,
      List<SceneLightZone> lightZones,
      int styleIndex)
  {
    int style = styleIndex % 3;
    DrawHorizontalTiledTexture(magrailTex, p.X, p.Y, p.Width, p.Height);

    Color steel = new(22, 27, 34, 245);
    if (style == 1)
    {
      // Cantilevered Steel X-Truss Skybridge with hanging conduit rods
      float trussY = p.Y + p.Height;
      Raylib.DrawRectangle((int)p.X + 8, (int)trussY, (int)p.Width - 16, 4, steel);
      Raylib.DrawRectangle((int)p.X + 8, (int)trussY + 22, (int)p.Width - 16, 4, steel);
      for (float bx = p.X + 10f; bx + 26f <= p.X + p.Width - 10f; bx += 26f)
      {
        Raylib.DrawLineEx(new Vector2(bx, trussY + 2f), new Vector2(bx + 24f, trussY + 22f), 2.0f, steel);
        Raylib.DrawLineEx(new Vector2(bx + 24f, trussY + 2f), new Vector2(bx, trussY + 22f), 2.0f, steel);
      }
    }
    else if (style == 2)
    {
      // Corporate Conduit Deck with recessed underside heavy pipe
      Raylib.DrawRectangle((int)p.X + 16, (int)(p.Y + p.Height), (int)p.Width - 32, 9, new Color(16, 20, 26, 248));
      Raylib.DrawLineEx(new Vector2(p.X + 10f, p.Y + p.Height), new Vector2(p.X + 36f, p.Y + p.Height + 28f), 3.0f, steel);
      Raylib.DrawLineEx(new Vector2(p.X + p.Width - 10f, p.Y + p.Height), new Vector2(p.X + p.Width - 36f, p.Y + p.Height + 28f), 3.0f, steel);
    }
    else
    {
      // Structural underside diagonal bracket struts anchoring bridge ends
      Raylib.DrawLineEx(new Vector2(p.X + 4f, p.Y + p.Height), new Vector2(p.X + 38f, p.Y + p.Height + 36f), 3.0f, steel);
      Raylib.DrawLineEx(new Vector2(p.X + p.Width - 4f, p.Y + p.Height), new Vector2(p.X + p.Width - 38f, p.Y + p.Height + 36f), 3.0f, steel);
    }

    Raylib.BeginBlendMode(BlendMode.Additive);

    Color nodeGlow = style switch
    {
      1 => RenderPalette.WarningOrange,
      2 => RenderPalette.NeonHotPink,
      _ => RenderPalette.SapphireBlue,
    };

    for (float px = p.X + 42f; px < p.X + p.Width - 28f; px += 92f)
    {
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2(px, p.Y + p.Height + 2f), 14f, RenderPalette.WithAlpha(nodeGlow, 0.45f));
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2(px, p.Y + p.Height + 1f), 4f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.72f));
    }

    float pulseSpan = Math.Max(40f, p.Width - 24f);
    float pulseX = p.X + 12f + ((clock * 210f) % pulseSpan);
    RenderPalette.DrawOpticalFlare(flareTex, new Vector2(pulseX, p.Y + 1f), 64f, 5f, 0f, RenderPalette.WithAlpha(style == 2 ? RenderPalette.NeonHotPink : RenderPalette.CryoCyan, 0.45f));
    Raylib.EndBlendMode();

    lightZones.Add(new SceneLightZone(p.X + (p.Width * 0.5f), p.Y, 155f, nodeGlow));
  }

  private static void DrawCargoCranePlatform(
      Platform p,
      float clock,
      Texture2D glowTex,
      Texture2D flareTex,
      List<SceneLightZone> lightZones)
  {
    // Heavy industrial tower-crane jib boom with counterweight mast & dangling hoist wire
    Color steelDark = new(24, 28, 34, 250);
    Color hazardYellow = new(210, 154, 26, 235);
    Color cableSteel = new(44, 52, 62, 230);

    // Tall rear vertical support mast descending into mist (shortened on upper-tier cranes to stay clear of lower tiers)
    float mastX = p.X + 26f;
    int mastHeight = p.Y < 260f ? 210 : 820;
    Raylib.DrawRectangle((int)mastX - 8, (int)(p.Y - 46f), 16, mastHeight, new Color(18, 22, 28, 232));
    for (float my = p.Y - 38f; my < p.Y + mastHeight - 46f; my += 28f)
    {
      Raylib.DrawLineEx(new Vector2(mastX - 7f, my), new Vector2(mastX + 7f, my + 24f), 1.6f, cableSteel);
      Raylib.DrawLineEx(new Vector2(mastX + 7f, my), new Vector2(mastX - 7f, my + 24f), 1.6f, cableSteel);
    }

    // Upper A-frame peak & angled tension cables holding the crane boom
    Vector2 apex = new(mastX, p.Y - 52f);
    Raylib.DrawLineEx(apex, new Vector2(p.X + p.Width - 18f, p.Y), 1.8f, cableSteel);
    Raylib.DrawLineEx(apex, new Vector2(p.X + 6f, p.Y), 1.8f, cableSteel);

    // Main horizontal jib truss deck + amber/charcoal hazard stripes on ends
    Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, (int)p.Height, steelDark);
    for (float bx = p.X + 6f; bx + 22f <= p.X + p.Width - 6f; bx += 22f)
    {
      Raylib.DrawLineEx(new Vector2(bx, p.Y + 2f), new Vector2(bx + 20f, p.Y + p.Height - 2f), 2.0f, cableSteel);
      Raylib.DrawLineEx(new Vector2(bx + 20f, p.Y + 2f), new Vector2(bx, p.Y + p.Height - 2f), 2.0f, cableSteel);
    }
    Raylib.DrawRectangle((int)p.X, (int)p.Y + 3, 18, (int)p.Height - 6, hazardYellow);
    Raylib.DrawRectangle((int)(p.X + p.Width - 18f), (int)p.Y + 3, 18, (int)p.Height - 6, hazardYellow);

    // Counterweight box behind mast & dangling cargo hoist line below boom tip
    Raylib.DrawRectangle((int)p.X - 10, (int)p.Y + 4, 24, 16, new Color(36, 40, 48, 252));
    float hookX = p.X + p.Width - 46f;
    float sway = MathF.Sin((clock * 1.4f) + p.X) * 4f;
    Raylib.DrawLineEx(new Vector2(hookX, p.Y + p.Height), new Vector2(hookX + sway, p.Y + p.Height + 74f), 1.4f, cableSteel);

    // Clean cyan ledge line for platform readability + blinking amber aviation beacon atop crane mast
    Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, 2, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.85f));
    float strobe = 0.35f + (0.65f * MathF.Pow(MathF.Max(0f, MathF.Sin((clock * 3.8f) + p.X)), 4f));
    Raylib.BeginBlendMode(BlendMode.Additive);
    RenderPalette.DrawOpticalGlow(glowTex, apex, 13f * strobe, RenderPalette.WithAlpha(RenderPalette.WarningOrange, 0.82f * strobe));
    RenderPalette.DrawOpticalFlare(flareTex, new Vector2(p.X + (p.Width * 0.5f), p.Y + 1f), 90f, 5f, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.36f));
    Raylib.EndBlendMode();

    lightZones.Add(new SceneLightZone(p.X + (p.Width * 0.5f), p.Y, 130f, RenderPalette.WarningOrange));
  }

  private static void DrawSkyCatwalkPlatform(
      Platform p,
      float clock,
      Texture2D glowTex,
      Texture2D flareTex,
      List<SceneLightZone> lightZones)
  {
    // High-altitude suspended steel mesh maintenance catwalk with overhead tension hangers
    Color darkFrame = new(18, 22, 29, 248);
    Color railSteel = new(44, 52, 64, 232);

    // Background steel safety rail behind player
    DrawRustedGuardRail(p.X + 8f, p.Y, p.Width - 16f);

    // Suspension cables going up toward unseen upper megastructure
    for (float sx = p.X + 18f; sx <= p.X + p.Width - 16f; sx += p.Width - 36f)
    {
      Raylib.DrawLineEx(new Vector2(sx, p.Y - 110f), new Vector2(sx, p.Y), 1.5f, new Color(36, 44, 54, 200));
    }

    Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, (int)p.Height, darkFrame);
    for (float rx = p.X + 8f; rx < p.X + p.Width - 8f; rx += 16f)
    {
      Raylib.DrawLine((int)rx, (int)p.Y + 4, (int)rx + 8, (int)(p.Y + p.Height - 3f), railSteel);
    }

    // Crisp cyan playable top edge + restrained neon magenta/cyan underside beacons
    Raylib.DrawRectangle((int)p.X, (int)p.Y, (int)p.Width, 2, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.88f));
    Raylib.BeginBlendMode(BlendMode.Additive);
    float pulse = 0.72f + (0.28f * MathF.Sin((clock * 3.2f) + p.X));
    RenderPalette.DrawOpticalGlow(glowTex, new Vector2(p.X + 16f, p.Y + p.Height + 2f), 11f, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.45f * pulse));
    RenderPalette.DrawOpticalGlow(glowTex, new Vector2(p.X + p.Width - 16f, p.Y + p.Height + 2f), 11f, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.45f * pulse));
    RenderPalette.DrawOpticalFlare(flareTex, new Vector2(p.X + (p.Width * 0.5f), p.Y + 1f), 110f, 5f, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.42f));
    Raylib.EndBlendMode();

    lightZones.Add(new SceneLightZone(p.X + (p.Width * 0.5f), p.Y, 130f, RenderPalette.NeonHotPink));
  }

  private static void DrawExtractionBeacon(Platform p, float clock, Texture2D glowTex, Texture2D flareTex)
  {
    float padCenterX = p.X + (p.Width * 0.5f);
    float padTopY = p.Y;
    float pulse = 0.72f + (0.28f * MathF.Sin(clock * 3.8f));

    Raylib.BeginBlendMode(BlendMode.Additive);
    RenderPalette.DrawSoftQuad(
        new Vector2(padCenterX - 52f, padTopY),
        new Vector2(padCenterX + 52f, padTopY),
        new Vector2(padCenterX + 78f, padTopY - 250f),
        new Vector2(padCenterX - 78f, padTopY - 250f),
        RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.075f * pulse));

    RenderPalette.DrawOpticalFlare(flareTex, new Vector2(padCenterX, padTopY + 1f), 185f, 8f, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.65f * pulse));
    Raylib.EndBlendMode();

    foreach (float side in (ReadOnlySpan<float>)[-76f, 76f])
    {
      float px = padCenterX + side;
      Raylib.DrawRectangle((int)px - 3, (int)padTopY - 36, 6, 36, new Color(22, 30, 40, 255));
      Raylib.BeginBlendMode(BlendMode.Additive);
      RenderPalette.DrawOpticalGlow(glowTex, new Vector2(px, padTopY - 38f), 10f, RenderPalette.WithAlpha(RenderPalette.CyberGold, 0.72f * pulse));
      Raylib.EndBlendMode();
    }

    Raylib.DrawText("EXTRACTION ZONE // HELIPAD", (int)padCenterX - 96, (int)padTopY - 28, 13, new Color(210, 232, 242, 225));
  }

  private static void DrawRustedGuardRail(float startX, float deckY, float width)
  {
    if (width < 48f) return;

    Color steel = new(28, 34, 42, 225);
    float fenceTopY = deckY - 19f;
    float midRailY = deckY - 10f;

    Raylib.DrawLineEx(new Vector2(startX, fenceTopY), new Vector2(startX + width, fenceTopY), 1.4f, steel);
    Raylib.DrawLineEx(new Vector2(startX, midRailY), new Vector2(startX + width, midRailY), 1.1f, steel);

    for (float x = startX; x <= startX + width; x += 36f)
    {
      Raylib.DrawLineEx(new Vector2(x, fenceTopY), new Vector2(x, deckY), 1.5f, steel);
    }
  }

  private static void DrawRooftopAcUnit(float x, float deckY, float clock) =>
      DrawAcBox(x, deckY - 24f, 44, 24, clock);

  private static void DrawAcBox(float x, float y, int w, int h, float clock)
  {
    Raylib.DrawRectangle((int)x, (int)y, w, h, new Color(18, 23, 30, 248));
    Raylib.DrawRectangleLines((int)x, (int)y, w, h, new Color(40, 48, 58, 220));
    Vector2 fanCenter = new(x + (h * 0.56f), y + (h * 0.5f));
    Raylib.DrawCircleV(fanCenter, (h * 0.34f), new Color(8, 11, 15, 255));
    Raylib.DrawPolyLinesEx(fanCenter, 4, (h * 0.30f), clock * 400f, 1.5f, new Color(34, 42, 52, 255));
    for (int i = 0; i < 3; i++)
    {
      Raylib.DrawLine((int)(x + h + 2), (int)y + 5 + (i * 5), (int)x + w - 5, (int)y + 5 + (i * 5), new Color(28, 35, 44, 255));
    }
  }

  private static void DrawExhaustSteamPipe(float x, float deckY, float height)
  {
    Raylib.DrawRectangle((int)x - 3, (int)(deckY - height), 6, (int)height, new Color(20, 26, 34, 245));
    Raylib.DrawRectangle((int)x - 5, (int)(deckY - height), 10, 4, new Color(32, 39, 49, 255));
  }

  private static void DrawAntennaMast(float x, float deckY, float height, float clock, float phaseSeed, Texture2D glowTex)
  {
    Raylib.DrawLineEx(new Vector2(x, deckY), new Vector2(x, deckY - height), 1.8f, new Color(24, 30, 40, 240));
    Raylib.DrawLineEx(new Vector2(x - 8f, deckY - (height * 0.65f)), new Vector2(x + 8f, deckY - (height * 0.65f)), 1.3f, new Color(32, 40, 52, 225));

    float strobe = 0.22f + (0.78f * MathF.Pow(MathF.Max(0f, MathF.Sin((clock * 3.5f) + phaseSeed)), 4f));
    Raylib.BeginBlendMode(BlendMode.Additive);
    RenderPalette.DrawOpticalGlow(glowTex, new Vector2(x, deckY - height - 1f), 11f * strobe, RenderPalette.WithAlpha(RenderPalette.SurgicalCrimson, 0.78f * strobe));
    RenderPalette.DrawOpticalGlow(glowTex, new Vector2(x, deckY - height - 1f), 3f, RenderPalette.WithAlpha(RenderPalette.IceWhite, strobe));
    Raylib.EndBlendMode();
  }

  private static void DrawOverloadedNode(RectF r, float flashTimer, Texture2D glowTex, Texture2D flareTex)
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
