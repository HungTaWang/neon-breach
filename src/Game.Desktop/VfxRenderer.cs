using System.Numerics;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Renders katana blade glow & arcs, Sandevistan ghosts, plasma lances, rooftop rain splashes, and light-tinted rain.</summary>
internal sealed class VfxRenderer : IDisposable
{
  private sealed class SparkParticle
  {
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float Life;
    public float MaxLife;
    public float Size;
    public Color Color;
  }

  private sealed class ShockwaveRing
  {
    public float X;
    public float Y;
    public float MaxRadius;
    public float Life;
    public float MaxLife;
    public Color Color;
  }

  private sealed class SteamWisp
  {
    public float X;
    public float Y;
    public float Vy;
    public float Radius;
    public float Life;
    public float MaxLife;
  }

  private struct SplashParticle
  {
    public float X;
    public float Y;
    public float Vx;
    public float Vy;
    public float Life;
    public float MaxLife;
  }

  private sealed class GroundPressureWave
  {
    public float X;
    public float Y;
    public int Facing;
    public float Life;
    public float MaxLife;
  }

  private readonly record struct RainDrop(float X, float Y, float Speed, float Length);

  private readonly RainDrop[] _rain = new RainDrop[170];
  private readonly SplashParticle[] _splashes = new SplashParticle[96];
  private int _splashCursor;

  private readonly List<SparkParticle> _sparks = [];
  private readonly List<ShockwaveRing> _rings = [];
  private readonly List<SteamWisp> _steam = [];
  private readonly List<GroundPressureWave> _groundWaves = [];
  private readonly Random _rng = new(2077);

  private readonly Texture2D _glowTex;
  private readonly Texture2D _flareTex;
  private readonly Texture2D _whiteTex;
  private readonly Raylib_cs.Shader _afterimageShader;
  private readonly Raylib_cs.Shader _slashShader;
  private readonly int _locTexelSize;
  private readonly int _locTimeSec;
  private readonly int _locSlashProgress;
  private readonly int _locSlashTime;
  private readonly int _locSlashPrimary;
  private readonly int _locSlashWhite;
  private readonly int _locSlashFringe;

  private float _runDustTimer;
  private float _projectileSparkTimer;
  private float _steamEmitTimer;
  private float _parryFlareTimer;
  private Vector2 _parryFlarePos;
  private float _iaiFlashTimer;
  private Vector2 _iaiStartPos;
  private Vector2 _iaiEndPos;
  private int _iaiFacing = 1;

  public VfxRenderer(string afterimageShaderSource, string slashShaderSource, Texture2D glowTex, Texture2D flareTex)
  {
    _glowTex = glowTex;
    _flareTex = flareTex;
    var whiteImg = Raylib.GenImageColor(1, 1, Color.White);
    _whiteTex = Raylib.LoadTextureFromImage(whiteImg);
    Raylib.UnloadImage(whiteImg);

    _afterimageShader = Raylib.LoadShaderFromMemory(null, afterimageShaderSource);
    _locTexelSize = Raylib.GetShaderLocation(_afterimageShader, "texelSize");
    _locTimeSec = Raylib.GetShaderLocation(_afterimageShader, "timeSec");

    _slashShader = Raylib.LoadShaderFromMemory(null, slashShaderSource);
    _locSlashProgress = Raylib.GetShaderLocation(_slashShader, "progress");
    _locSlashTime = Raylib.GetShaderLocation(_slashShader, "timeSec");
    _locSlashPrimary = Raylib.GetShaderLocation(_slashShader, "primaryColor");
    _locSlashWhite = Raylib.GetShaderLocation(_slashShader, "whiteColor");
    _locSlashFringe = Raylib.GetShaderLocation(_slashShader, "fringeColor");

    Raylib.SetShaderValue(_slashShader, _locSlashPrimary, new Vector3(RenderPalette.CryoCyan.R / 255f, RenderPalette.CryoCyan.G / 255f, RenderPalette.CryoCyan.B / 255f), ShaderUniformDataType.Vec3);
    Raylib.SetShaderValue(_slashShader, _locSlashWhite, new Vector3(RenderPalette.IceWhite.R / 255f, RenderPalette.IceWhite.G / 255f, RenderPalette.IceWhite.B / 255f), ShaderUniformDataType.Vec3);
    Raylib.SetShaderValue(_slashShader, _locSlashFringe, new Vector3(RenderPalette.NeonHotPink.R / 255f, RenderPalette.NeonHotPink.G / 255f, RenderPalette.NeonHotPink.B / 255f), ShaderUniformDataType.Vec3);

    for (int i = 0; i < _rain.Length; i++)
    {
      _rain[i] = new RainDrop(
          (float)_rng.NextDouble() * 1560f,
          (float)_rng.NextDouble() * 860f,
          640f + (float)_rng.NextDouble() * 340f,
          14f + (float)_rng.NextDouble() * 20f);
    }
  }

  public void Update(
      float dt,
      GameWorld world,
      IReadOnlyList<Vector2> steamVents,
      float camX,
      float camY,
      int screenW,
      int screenH)
  {
    float effectDt = dt * (world.Player.BreachActive ? 0.35f : 1f);

    // Ground pressure wave & vapor displacement sweeping across rooftop when slashing near surface
    foreach (var gw in _groundWaves)
    {
      float gt = 1f - (gw.Life / gw.MaxLife);
      float gFade = 1f - gt;
      float rx = 28f + (gt * 68f);
      float ry = 5f + (gt * 9f);
      Raylib.DrawEllipseLines((int)gw.X, (int)gw.Y - 2, rx, ry, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.65f * gFade));
      Raylib.DrawEllipseLines((int)gw.X, (int)gw.Y - 2, rx * 0.72f, ry * 0.68f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.78f * gFade));
      RenderPalette.DrawOpticalFlare(_flareTex, new Vector2(gw.X + (gw.Facing * gt * 18f), gw.Y - 1f), rx * 2.1f, 11f * gFade, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.52f * gFade));
      RenderPalette.DrawOpticalFlare(_flareTex, new Vector2(gw.X, gw.Y - 2f), rx * 1.4f, 6f * gFade, 0f, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.35f * gFade));
    }

    if (_parryFlareTimer > 0f)
    {
      _parryFlareTimer = MathF.Max(0f, _parryFlareTimer - dt);
    }

    if (_iaiFlashTimer > 0f)
    {
      _iaiFlashTimer = MathF.Max(0f, _iaiFlashTimer - dt);
      if (world.Player.IsIaijutsuDashing)
      {
        _iaiEndPos = new Vector2(world.Player.Bounds.CenterX, world.Player.Bounds.CenterY);
      }
    }

    // Update falling raindrops & trigger splash droplets when hitting a rooftop platform surface
    float maxX = Math.Max(1560f, screenW + 120f);
    float maxY = Math.Max(860f, screenH + 40f);
    for (int i = 0; i < _rain.Length; i++)
    {
      var r = _rain[i];
      float nx = r.X - (r.Speed * 0.16f * effectDt);
      float ny = r.Y + (r.Speed * effectDt);

      float worldX = nx + camX;
      float prevWorldY = r.Y + camY;
      float nextWorldY = ny + camY;

      bool hitRoof = false;
      foreach (var plat in world.Platforms)
      {
        if (plat.Kind is not (PlatformKind.Rooftop or PlatformKind.ExtractionPad)) continue;
        if (worldX >= plat.X && worldX <= plat.X + plat.Width &&
            prevWorldY <= plat.Y && nextWorldY >= plat.Y)
        {
          SpawnRainSplash(worldX, plat.Y);
          hitRoof = true;
          break;
        }
      }

      if (hitRoof || ny > maxY)
      {
        ny = -24f;
        nx = (float)_rng.NextDouble() * maxX;
      }
      _rain[i] = r with { X = nx, Y = ny };
    }

    // Update fixed ring-buffer splash particles (0 GC)
    for (int i = 0; i < _splashes.Length; i++)
    {
      if (_splashes[i].Life <= 0f) continue;
      _splashes[i].X += _splashes[i].Vx * effectDt;
      _splashes[i].Y += _splashes[i].Vy * effectDt;
      _splashes[i].Vy += 380f * effectDt;
      _splashes[i].Life -= effectDt;
    }

    var pl = world.Player;

    if ((pl.Grounded && MathF.Abs(pl.Vx) > 65f) || pl.IsDashing || pl.WallContactDir != 0)
    {
      _runDustTimer -= dt;
      if (_runDustTimer <= 0f)
      {
        _runDustTimer = pl.IsDashing ? 0.016f : 0.055f;
        Color sparkColor = pl.IsDashing ? RenderPalette.CryoCyan : RenderPalette.CyberGold;

        _sparks.Add(new SparkParticle
        {
          X = pl.Bounds.CenterX - (pl.Facing * 8f),
          Y = pl.IsDashing ? pl.Bounds.CenterY + ((float)_rng.NextDouble() * 18f - 9f) : pl.Bounds.Bottom - 2f,
          Vx = -pl.Facing * (70f + (float)_rng.NextDouble() * 140f),
          Vy = -(20f + (float)_rng.NextDouble() * 75f),
          Life = 0.22f,
          MaxLife = 0.22f,
          Size = pl.IsDashing ? 2.6f : 1.7f,
          Color = sparkColor,
        });
      }
    }

    _projectileSparkTimer -= effectDt;
    if (_projectileSparkTimer <= 0f)
    {
      _projectileSparkTimer = 0.032f;
      foreach (var p in world.Projectiles)
      {
        Color ember = p.ReflectedByPlayer ? RenderPalette.CryoCyan : RenderPalette.SurgicalCrimson;
        _sparks.Add(new SparkParticle
        {
          X = p.X,
          Y = p.Y,
          Vx = (-p.Vx * 0.10f) + ((float)_rng.NextDouble() * 36f - 18f),
          Vy = (-p.Vy * 0.10f) + ((float)_rng.NextDouble() * 36f - 18f),
          Life = 0.16f,
          MaxLife = 0.16f,
          Size = 1.8f,
          Color = ember,
        });
      }
    }

    // Emit rising white steam plumes from Low-Life exhaust pipes
    _steamEmitTimer -= effectDt;
    if (_steamEmitTimer <= 0f)
    {
      _steamEmitTimer = 0.20f;
      foreach (var vent in steamVents)
      {
        _steam.Add(new SteamWisp
        {
          X = vent.X + ((float)_rng.NextDouble() * 6f - 3f),
          Y = vent.Y,
          Vy = -(28f + (float)_rng.NextDouble() * 18f),
          Radius = 8f + (float)_rng.NextDouble() * 6f,
          Life = 1.7f,
          MaxLife = 1.7f,
        });
      }
    }

    foreach (var evt in world.FrameEvents)
    {
      switch (evt)
      {
        case GameEventType.Jump:
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.Bottom, RenderPalette.IceWhite, 8, 175f, 1.8f);
          break;
        case GameEventType.Dash:
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.CenterY, RenderPalette.CryoCyan, 14, 260f, 2.2f);
          break;
        case GameEventType.IaijutsuDash:
          _iaiFlashTimer = 0.28f;
          _iaiStartPos = new Vector2(pl.DashStartX, pl.DashStartY);
          _iaiEndPos = new Vector2(pl.Bounds.CenterX, pl.Bounds.CenterY);
          _iaiFacing = pl.Facing;
          SpawnBurst(pl.DashStartX, pl.DashStartY, RenderPalette.IceWhite, 14, 340f, 2.4f);
          SpawnBurst(pl.DashStartX, pl.DashStartY, RenderPalette.NeonHotPink, 18, 390f, 2.6f);
          SpawnBurst(pl.DashStartX, pl.DashStartY, RenderPalette.CryoCyan, 16, 360f, 2.4f);
          _rings.Add(new ShockwaveRing { X = pl.DashStartX, Y = pl.DashStartY, MaxRadius = 112f, Life = 0.24f, MaxLife = 0.24f, Color = RenderPalette.NeonHotPink });
          break;
        case GameEventType.Slash:
          SpawnGroundPressureWave(world);
          break;
        case GameEventType.Parry:
          float px = pl.Bounds.CenterX + (pl.Facing * 32f);
          float py = pl.Bounds.CenterY - 2f;
          _parryFlareTimer = 0.16f;
          _parryFlarePos = new Vector2(px, py);
          SpawnBurst(px, py, RenderPalette.CryoCyan, 20, 400f, 2.6f);
          SpawnBurst(px, py, RenderPalette.IceWhite, 12, 320f, 2.2f);
          _rings.Add(new ShockwaveRing { X = px, Y = py, MaxRadius = 108f, Life = 0.26f, MaxLife = 0.26f, Color = RenderPalette.CryoCyan });
          break;
        case GameEventType.EnemyHit:
          float hx = pl.Bounds.CenterX + (pl.Facing * 44f);
          float hy = pl.Bounds.CenterY;
          SpawnBurst(hx, hy, RenderPalette.IceWhite, 10, 260f, 2.0f);
          SpawnBurst(hx, hy, RenderPalette.SurgicalCrimson, 8, 220f, 1.9f);
          break;
        case GameEventType.EnemyDown:
          float ex = pl.Bounds.CenterX + (pl.Facing * 46f);
          float ey = pl.Bounds.CenterY;
          SpawnBurst(ex, ey, RenderPalette.CyberGold, 18, 310f, 2.5f);
          SpawnBurst(ex, ey, RenderPalette.SurgicalCrimson, 10, 240f, 2.2f);
          _rings.Add(new ShockwaveRing { X = ex, Y = ey, MaxRadius = 86f, Life = 0.24f, MaxLife = 0.24f, Color = RenderPalette.CyberGold });
          break;
        case GameEventType.NeuralHeatSurge:
          Color surgeViolet = new(194, 48, 255, 255);
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.CenterY, surgeViolet, 22, 340f, 2.5f);
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.CenterY, RenderPalette.NeonHotPink, 14, 280f, 2.2f);
          _rings.Add(new ShockwaveRing { X = pl.Bounds.CenterX, Y = pl.Bounds.CenterY, MaxRadius = 118f, Life = 0.28f, MaxLife = 0.28f, Color = surgeViolet });
          break;
        case GameEventType.PlayerHit:
          SpawnBurst(pl.Bounds.CenterX, pl.Bounds.CenterY, RenderPalette.SurgicalCrimson, 18, 280f, 2.4f);
          break;
      }
    }

    for (int i = _sparks.Count - 1; i >= 0; i--)
    {
      var s = _sparks[i];
      s.X += s.Vx * effectDt;
      s.Y += s.Vy * effectDt;
      s.Vy += 440f * effectDt;
      s.Life -= effectDt;
      if (s.Life <= 0f) _sparks.RemoveAt(i);
    }

    for (int i = _rings.Count - 1; i >= 0; i--)
    {
      _rings[i].Life -= effectDt;
      if (_rings[i].Life <= 0f) _rings.RemoveAt(i);
    }

    for (int i = _steam.Count - 1; i >= 0; i--)
    {
      var w = _steam[i];
      w.Y += w.Vy * effectDt;
      w.X -= 9f * effectDt;
      w.Radius += 14f * effectDt;
      w.Life -= effectDt;
      if (w.Life <= 0f) _steam.RemoveAt(i);
    }

    for (int i = _groundWaves.Count - 1; i >= 0; i--)
    {
      _groundWaves[i].Life -= effectDt;
      if (_groundWaves[i].Life <= 0f) _groundWaves.RemoveAt(i);
    }
  }

  public void DrawSandevistanAfterimages(
      GameWorld world,
      float clock,
      Func<PlayerAnimState, (Texture2D Texture, int FrameCount, float DrawHeight)> resolveSprite)
  {
    if (world.Afterimages.Count == 0) return;

    Raylib.BeginBlendMode(BlendMode.Additive);
    for (int i = 1; i < world.Afterimages.Count; i++)
    {
      var prev = world.Afterimages[i - 1];
      var curr = world.Afterimages[i];
      if (!curr.IsBreach || !prev.IsBreach) continue;

      float dx = curr.X - prev.X;
      float dy = curr.Y - prev.Y;
      float distSq = (dx * dx) + (dy * dy);
      if (distSq is < 16f or > 16000f) continue;

      Color linkColor = RenderPalette.SandevistanSpectrum[curr.HueIndex % RenderPalette.SandevistanSpectrum.Length];
      float cx = ((prev.X + curr.X) * 0.5f) + (GameConfig.PlayerWidth * 0.5f);
      float cy = ((prev.Y + curr.Y) * 0.5f) + (GameConfig.PlayerHeight * 0.48f);
      float len = MathF.Sqrt(distSq) * 1.45f;
      float angle = MathF.Atan2(dy, dx) * 180f / MathF.PI;
      RenderPalette.DrawOpticalFlare(_flareTex, new Vector2(cx, cy), len, 12f, angle, RenderPalette.WithAlpha(linkColor, curr.Alpha * 0.30f));
    }
    Raylib.EndBlendMode();

    Raylib.SetShaderValue(_afterimageShader, _locTimeSec, clock, ShaderUniformDataType.Float);

    for (int i = 0; i < world.Afterimages.Count; i++)
    {
      var a = world.Afterimages[i];
      Color baseTint = a.IsBreach
          ? RenderPalette.SandevistanSpectrum[a.HueIndex % RenderPalette.SandevistanSpectrum.Length]
          : RenderPalette.CryoCyan;

      var (tex, frameCount, drawHeight) = resolveSprite(a.AnimState);
      int cellW = tex.Width / frameCount;
      int frameIdx = Math.Clamp(a.AnimFrame, 0, frameCount - 1);
      var dst = RenderPalette.ComputeCellBox(a.X, a.Y, GameConfig.PlayerWidth, GameConfig.PlayerHeight, cellW, tex.Height, drawHeight);

      Raylib.SetShaderValue(_afterimageShader, _locTexelSize, new Vector2(1f / tex.Width, 1f / tex.Height), ShaderUniformDataType.Vec2);

      Raylib.BeginBlendMode(BlendMode.Additive);
      Raylib.BeginShaderMode(_afterimageShader);
      Color ghostTint = RenderPalette.WithAlpha(baseTint, a.IsBreach ? a.Alpha * 0.85f : a.Alpha * 0.55f);
      RenderPalette.DrawSheetFrame(tex, frameIdx, frameCount, dst, facingRight: a.Facing > 0, ghostTint);
      Raylib.EndShaderMode();

      if (a.IsDash)
      {
        Vector2 dashCenter = new(a.X + (GameConfig.PlayerWidth * 0.5f), a.Y + (GameConfig.PlayerHeight * 0.48f));
        RenderPalette.DrawOpticalFlare(_flareTex, dashCenter, 82f, 10f, 0f, RenderPalette.WithAlpha(baseTint, a.Alpha * 0.55f));
      }

      Raylib.EndBlendMode();
    }
  }

  public void DrawKatanaGlowAndSlash(
      PlayerState pl,
      PlayerAnimState animState,
      int animFrame,
      Rectangle spriteDst,
      float clock,
      List<SceneLightZone> lightZones)
  {
    Vector2 bladeMid = EvaluateBladeEdgePoint(animState, animFrame, spriteDst, pl.Facing > 0, 0.55f);
    Color auraCol = pl.IsNeuralHeatActive ? new Color(194, 48, 255, 255) : RenderPalette.NeonHotPink;
    lightZones.Add(new SceneLightZone(bladeMid.X, bladeMid.Y, pl.IsSlashing ? 185f : 110f, auraCol));

    if (animState != PlayerAnimState.Slash)
    {
      DrawKatanaEdgeShimmer(animState, animFrame, spriteDst, pl.Facing > 0, clock);
    }

    if (pl.CurrentSlashArc is not { } s) return;

    float t = 1f - Math.Clamp(pl.SlashTimer / GameConfig.SlashDuration, 0f, 1f);
    float cx = pl.Bounds.CenterX - (s.Facing * 2f);
    float cy = pl.Bounds.CenterY - 4f;

    // Snap across ~190 deg crescent proportional to extended odachi reach
    float headEase = 1f - MathF.Pow(1f - t, 3.2f);
    float tailEase = MathF.Pow(t, 1.9f);
    float headDeg = -118f + (headEase * 212f);
    float tailDeg = -132f + (tailEase * 116f);
    float maxThick = 30f * (1f - (t * 0.24f));

    Raylib.SetShaderValue(_slashShader, _locSlashProgress, t, ShaderUniformDataType.Float);
    Raylib.SetShaderValue(_slashShader, _locSlashTime, clock, ShaderUniformDataType.Float);
    SetSlashPalette(RenderPalette.CryoCyan, RenderPalette.NeonHotPink);

    Raylib.BeginBlendMode(BlendMode.Additive);
    Raylib.BeginShaderMode(_slashShader);
    Rlgl.DisableBackfaceCulling();
    Rlgl.SetTexture(_whiteTex.Id);
    Rlgl.Begin((int)DrawMode.Triangles);

    // Layer 5: Outer trailing spectral magenta-violet energy shell
    Rlgl.Color4ub(255, 118, 238, 195);
    EmitSlashArcRibbon(cx, cy, s.Facing, tailDeg - 10f, headDeg - 5f, baseRadius: 43f, maxThick * 1.14f, segments: 24, out _);

    // Layers 2-4: Primary multi-tier luminous plasma crescent, spectral dispersion & blinding white cutting core
    Rlgl.Color4ub(255, 255, 255, 255);
    Vector2 burstPeakPos = EmitSlashArcRibbon(cx, cy, s.Facing, tailDeg, headDeg, baseRadius: 38f, maxThick, segments: 28, out _);

    Rlgl.End();
    Rlgl.DrawRenderBatchActive();
    Rlgl.SetTexture(0);
    Rlgl.EnableBackfaceCulling();
    Raylib.EndShaderMode();

    // Multi-tier Iaijutsu-style neon arc streams (Violet -> HotPink -> CryoCyan -> IceWhite) along cutting edge
    float flareFade = 1f - (t * 0.45f);
    DrawIaiStyleSlashArcStreams(cx, cy, s.Facing, tailDeg, headDeg, flareFade, out Vector2 originPos, out Vector2 leadingTipPos);

    // Optical forward refraction shockwave ripples ahead of main energy crescent
    DrawForwardRefractionRipples(cx, cy, s.Facing, headDeg, t);

    // Layer 1: Dual Iaijutsu-grade starbursts at hilt-origin and cutting tip/crest
    Color prismViolet = new(184, 36, 255, 255);
    RenderPalette.DrawOpticalGlow(_glowTex, originPos, 24f * flareFade, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.50f * flareFade));
    RenderPalette.DrawOpticalFlare(_flareTex, originPos, 86f * flareFade, 6.5f * flareFade, 42f, RenderPalette.WithAlpha(prismViolet, 0.65f * flareFade));
    RenderPalette.DrawOpticalFlare(_flareTex, originPos, 86f * flareFade, 6.5f * flareFade, -42f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.62f * flareFade));

    Vector2 focusPos = (burstPeakPos + leadingTipPos) * 0.5f;
    RenderPalette.DrawOpticalGlow(_glowTex, focusPos, 36f * flareFade, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.68f * flareFade));
    RenderPalette.DrawOpticalGlow(_glowTex, focusPos, 26f * flareFade, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.72f * flareFade));
    RenderPalette.DrawOpticalGlow(_glowTex, focusPos, 15f * flareFade, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.94f * flareFade));
    RenderPalette.DrawOpticalFlare(_flareTex, focusPos, 134f * flareFade, 11f * flareFade, 0f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.95f * flareFade));
    RenderPalette.DrawOpticalFlare(_flareTex, focusPos, 96f * flareFade, 7f * flareFade, 45f, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.86f * flareFade));
    RenderPalette.DrawOpticalFlare(_flareTex, focusPos, 96f * flareFade, 7f * flareFade, -45f, RenderPalette.WithAlpha(prismViolet, 0.84f * flareFade));
    RenderPalette.DrawOpticalFlare(_flareTex, focusPos, 72f * flareFade, 5.5f * flareFade, 16f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.78f * flareFade));

    Raylib.EndBlendMode();
  }

  private void DrawKatanaEdgeShimmer(
      PlayerAnimState animState,
      int animFrame,
      Rectangle spriteDst,
      bool facingRight,
      float clock)
  {
    Raylib.BeginBlendMode(BlendMode.Additive);

    // 1. Continuous slender neon aura & sharp luminous filament hugging the katana cutting edge
    const int segs = 6;
    const float uStart = 0.08f;
    float pulse = 0.5f + (0.5f * MathF.Sin(clock * 5.4f));
    Vector2 prevPt = EvaluateBladeEdgePoint(animState, animFrame, spriteDst, facingRight, uStart);
    for (int i = 1; i <= segs; i++)
    {
      float u = uStart + ((1f - uStart) * (i / (float)segs));
      float uMid = uStart + ((1f - uStart) * ((i - 0.5f) / segs));
      Vector2 nextPt = EvaluateBladeEdgePoint(animState, animFrame, spriteDst, facingRight, u);
      Color segTint = SampleBladeRgbGradient(uMid);

      // Soft outer halo (no hard widening of the blade itself)
      Raylib.DrawLineEx(prevPt, nextPt, 11.5f, RenderPalette.WithAlpha(segTint, 0.14f + (0.04f * pulse)));
      // Inner luminous sheath
      Raylib.DrawLineEx(prevPt, nextPt, 4.4f, RenderPalette.WithAlpha(segTint, 0.30f + (0.08f * pulse)));
      // Crisp slender glowing edge filament
      Raylib.DrawLineEx(prevPt, nextPt, 1.5f, RenderPalette.WithAlpha(segTint, 0.64f + (0.14f * pulse)));

      prevPt = nextPt;
    }

    // 2. Traveling sheen gliding smoothly from near the hilt to tip along the cutting edge
    float sweepPhase = (clock * 0.68f) % 1.35f;
    if (sweepPhase <= 1f)
    {
      float uSweep = 0.12f + (0.86f * sweepPhase);
      float fade = MathF.Sin(sweepPhase * MathF.PI);
      Vector2 pos = EvaluateBladeEdgePoint(animState, animFrame, spriteDst, facingRight, uSweep);
      Color edgeTint = SampleBladeRgbGradient(uSweep);
      DrawSparkleGlint(pos, size: 15f * (0.75f + (0.25f * fade)), alpha: 0.58f * fade, edgeTint, tiltDeg: facingRight ? -38f : 38f);
    }

    // 3. Gentle alternating star-glints so the blade shimmers without excessive glare
    float tw1 = MathF.Pow(0.5f + (0.5f * MathF.Sin(clock * 4.5f)), 2.2f);
    if (tw1 > 0.10f)
    {
      Vector2 p1 = EvaluateBladeEdgePoint(animState, animFrame, spriteDst, facingRight, 0.42f);
      DrawSparkleGlint(p1, size: 11.5f, alpha: 0.48f * tw1, SampleBladeRgbGradient(0.42f), tiltDeg: 0f);
    }

    float tw2 = MathF.Pow(0.5f + (0.5f * MathF.Sin((clock * 3.9f) + 1.9f)), 2.2f);
    if (tw2 > 0.10f)
    {
      Vector2 p2 = EvaluateBladeEdgePoint(animState, animFrame, spriteDst, facingRight, 0.86f);
      DrawSparkleGlint(p2, size: 12.5f, alpha: 0.52f * tw2, SampleBladeRgbGradient(0.86f), tiltDeg: 22f);
    }

    Raylib.EndBlendMode();
  }

  private void DrawSparkleGlint(Vector2 center, float size, float alpha, Color tint, float tiltDeg)
  {
    RenderPalette.DrawOpticalGlow(_glowTex, center, size * 0.42f, RenderPalette.WithAlpha(tint, alpha * 0.55f));
    RenderPalette.DrawOpticalFlare(_flareTex, center, size, size * 0.17f, tiltDeg, RenderPalette.WithAlpha(tint, alpha * 0.85f));
    RenderPalette.DrawOpticalFlare(_flareTex, center, size * 0.82f, size * 0.15f, tiltDeg + 90f, RenderPalette.WithAlpha(RenderPalette.IceWhite, alpha * 0.90f));
  }

  private static Color SampleBladeRgbGradient(float t)
  {
    Color cRed = new(255, 32, 104, 255);
    Color cBlue = new(36, 184, 255, 255);
    Color cPurple = new(196, 48, 255, 255);
    return t < 0.48f
        ? RenderPalette.BlendRgb(cRed, cBlue, t / 0.48f)
        : RenderPalette.BlendRgb(cBlue, cPurple, (t - 0.48f) / 0.52f);
  }

  private static Vector2 EvaluateBladeEdgePoint(
      PlayerAnimState animState,
      int animFrame,
      Rectangle spriteDst,
      bool facingRight,
      float u)
  {
    const float cellW = 384f;
    const float cellH = 304f;
    (Vector2 p0, Vector2 pm, Vector2 p1) = animState switch
    {
      PlayerAnimState.Idle or PlayerAnimState.WallSlide => (new Vector2(240f, 138f), new Vector2(284f, 83f), new Vector2(329f, 10f)),
      _ => (animFrame % 6) switch
      {
        0 => (new Vector2(248f, 167f), new Vector2(315f, 143f), new Vector2(383f, 108f)),
        1 => (new Vector2(248f, 172f), new Vector2(315f, 153f), new Vector2(383f, 124f)),
        2 => (new Vector2(248f, 166f), new Vector2(315f, 155f), new Vector2(383f, 135f)),
        3 => (new Vector2(248f, 161f), new Vector2(315f, 145f), new Vector2(383f, 118f)),
        4 => (new Vector2(248f, 165f), new Vector2(315f, 144f), new Vector2(383f, 111f)),
        _ => (new Vector2(248f, 167f), new Vector2(315f, 140f), new Vector2(383f, 101f)),
      },
    };

    float t = Math.Clamp(u, 0f, 1f);
    Vector2 px = t < 0.5f
        ? Vector2.Lerp(p0, pm, t * 2f)
        : Vector2.Lerp(pm, p1, (t - 0.5f) * 2f);

    float nx = px.X / cellW;
    float ny = px.Y / cellH;
    float worldX = spriteDst.X + ((facingRight ? nx : (1f - nx)) * spriteDst.Width);
    float worldY = spriteDst.Y + (ny * spriteDst.Height);
    return new Vector2(worldX, worldY);
  }

  private static void DrawIaiStyleSlashArcStreams(
      float cx,
      float cy,
      int facing,
      float tailDeg,
      float headDeg,
      float fade,
      out Vector2 originPos,
      out Vector2 tipPos)
  {
    const int segs = 22;
    Color iaiViolet = new(184, 36, 255, 255);
    originPos = new Vector2(cx, cy);
    tipPos = originPos;

    Vector2 prevMain = Vector2.Zero;
    Vector2 prevInner = Vector2.Zero;
    Vector2 prevOuter = Vector2.Zero;

    for (int i = 0; i <= segs; i++)
    {
      float u = i / (float)segs;
      float deg = tailDeg + ((headDeg - tailDeg) * u);
      float rad = deg * MathF.PI / 180f;
      Vector2 dir = new(MathF.Cos(rad) * facing, MathF.Sin(rad));

      // Slight crescent sweep matching main cutting outer rim
      float bulge = MathF.Sin(MathF.Pow(u, 0.85f) * MathF.PI);
      float mainR = 51f + (8f * bulge);
      Vector2 ptMain = new(cx + (dir.X * mainR), cy + (dir.Y * mainR));
      Vector2 ptInner = new(cx + (dir.X * (mainR - 11f)), cy + (dir.Y * (mainR - 11f)));
      Vector2 ptOuter = new(cx + (dir.X * (mainR + 9f)), cy + (dir.Y * (mainR + 9f)));

      if (i == 0)
      {
        originPos = ptMain;
      }
      else
      {
        float segAlpha = (0.28f + (0.72f * u)) * fade;
        Raylib.DrawLineEx(prevMain, ptMain, (6f + (10f * bulge)) * fade, RenderPalette.WithAlpha(iaiViolet, 0.44f * segAlpha));
        Raylib.DrawLineEx(prevMain, ptMain, (3.5f + (6.5f * bulge)) * fade, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.70f * segAlpha));
        Raylib.DrawLineEx(prevMain, ptMain, (2.2f + (3.2f * bulge)) * fade, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.88f * segAlpha));
        if (u >= 0.22f)
        {
          Raylib.DrawLineEx(prevMain, ptMain, 2.2f * fade, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.96f * segAlpha));
        }

        // Parallel secondary high-speed katana streaks mirroring Iaijutsu speedlines
        Raylib.DrawLineEx(prevInner, ptInner, 1.9f * fade, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.72f * segAlpha));
        Raylib.DrawLineEx(prevOuter, ptOuter, 1.9f * fade, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.72f * segAlpha));
      }

      prevMain = ptMain;
      prevInner = ptInner;
      prevOuter = ptOuter;
      tipPos = ptMain;
    }
  }

  private void SetSlashPalette(Color primary, Color fringe)
  {
    Raylib.SetShaderValue(
        _slashShader,
        _locSlashPrimary,
        new Vector3(primary.R / 255f, primary.G / 255f, primary.B / 255f),
        ShaderUniformDataType.Vec3);
    Raylib.SetShaderValue(
        _slashShader,
        _locSlashFringe,
        new Vector3(fringe.R / 255f, fringe.G / 255f, fringe.B / 255f),
        ShaderUniformDataType.Vec3);
  }

  private void DrawBladerCombatVfx(EnemyDrone d, float clock)
  {
    // Unmistakable persistent glowing thermal crimson odachi blade aligned to sprite posture
    Vector2 hiltPos = new(d.Bounds.CenterX + (d.Facing * 14f), d.Y + 6f);
    Vector2 tipPos = new(d.Bounds.CenterX + (d.Facing * 33f), d.Y - 9f);
    Vector2 bladeMid = (hiltPos + tipPos) * 0.5f;
    float edgeAngle = d.Facing > 0 ? -38f : -142f;
    float pulse = 0.82f + (0.18f * MathF.Sin((clock * 10f) + d.PatrolMinX));

    Raylib.DrawLineEx(hiltPos, tipPos, 4.2f, RenderPalette.WithAlpha(RenderPalette.SurgicalCrimson, 0.55f * pulse));
    Raylib.DrawLineEx(hiltPos, tipPos, 1.6f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.85f * pulse));
    RenderPalette.DrawOpticalFlare(_flareTex, bladeMid, 54f, 8.5f, edgeAngle, RenderPalette.WithAlpha(RenderPalette.SurgicalCrimson, 0.78f * pulse));
    RenderPalette.DrawOpticalGlow(_glowTex, tipPos, 10f, RenderPalette.WithAlpha(RenderPalette.SurgicalCrimson, 0.65f * pulse));

    if (d.IsWindingUpMelee)
    {
      float charge = 1f - Math.Clamp(d.MeleeWindupTimer / GameConfig.BladerWindupDuration, 0f, 1f);
      Vector2 visorPos = new(d.Bounds.CenterX + (d.Facing * 6f), d.Y + 9f);
      float flareScale = 0.65f + (charge * 0.95f);
      RenderPalette.DrawOpticalGlow(_glowTex, bladeMid, 24f * flareScale, RenderPalette.WithAlpha(RenderPalette.SurgicalCrimson, 0.58f + (charge * 0.35f)));
      RenderPalette.DrawOpticalGlow(_glowTex, visorPos, 18f * flareScale, RenderPalette.WithAlpha(RenderPalette.SurgicalCrimson, 0.45f + (charge * 0.45f)));
      RenderPalette.DrawOpticalFlare(_flareTex, visorPos, 94f * flareScale, 7.5f * flareScale, 0f, RenderPalette.WithAlpha(RenderPalette.CyberGold, 0.45f + (charge * 0.52f)));
      RenderPalette.DrawOpticalFlare(_flareTex, visorPos, 54f * flareScale, 4.5f, 90f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.40f + (charge * 0.58f)));
      return;
    }

    if (d.IsMeleeStriking)
    {
      float t = 1f - Math.Clamp(d.MeleeStrikeTimer / GameConfig.BladerStrikeDuration, 0f, 1f);
      float cx = d.Bounds.CenterX + (d.Facing * 4f);
      float cy = d.Bounds.CenterY - 2f;
      float headEase = 1f - MathF.Pow(1f - t, 2.8f);
      float tailEase = MathF.Pow(t, 1.8f);
      float headDeg = -114f + (headEase * 208f);
      float tailDeg = -128f + (tailEase * 112f);
      float maxThick = 30f * (1f - (t * 0.26f));

      Raylib.SetShaderValue(_slashShader, _locSlashProgress, t, ShaderUniformDataType.Float);
      Raylib.SetShaderValue(_slashShader, _locSlashTime, clock + 1.7f, ShaderUniformDataType.Float);
      SetSlashPalette(RenderPalette.SurgicalCrimson, RenderPalette.WarningOrange);

      Raylib.BeginShaderMode(_slashShader);
      Rlgl.DisableBackfaceCulling();
      Rlgl.SetTexture(_whiteTex.Id);
      Rlgl.Begin((int)DrawMode.Triangles);
      Rlgl.Color4ub(255, 255, 255, 255);
      Vector2 peakPos = EmitSlashArcRibbon(cx, cy, d.Facing, tailDeg, headDeg, baseRadius: 42f, maxThick, segments: 22, out _);
      Rlgl.End();
      Rlgl.DrawRenderBatchActive();
      Rlgl.SetTexture(0);
      Rlgl.EnableBackfaceCulling();
      Raylib.EndShaderMode();

      SetSlashPalette(RenderPalette.CryoCyan, RenderPalette.NeonHotPink);

      float fade = 1f - (t * 0.45f);
      RenderPalette.DrawOpticalGlow(_glowTex, peakPos, 26f * fade, RenderPalette.WithAlpha(RenderPalette.SurgicalCrimson, 0.78f * fade));
      RenderPalette.DrawOpticalFlare(_flareTex, peakPos, 96f * fade, 8f * fade, 0f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.90f * fade));
    }
  }

  private static Vector2 EmitSlashArcRibbon(
      float cx,
      float cy,
      int facing,
      float tailDeg,
      float headDeg,
      float baseRadius,
      float maxThick,
      int segments,
      out Vector2 tipPos)
  {
    Vector2 peakPos = new(cx, cy);
    tipPos = peakPos;

    for (int i = 0; i < segments; i++)
    {
      float u0 = i / (float)segments;
      float u1 = (i + 1) / (float)segments;

      // Broad 180°+ asymmetric crescent: sharp needle tail (u=0), full mid-front swell (u~0.64), needle tip (u=1)
      float shape0 = MathF.Sin(MathF.PI * MathF.Pow(u0, 1.55f)) * (0.28f + (0.72f * MathF.Sqrt(u0)));
      float shape1 = MathF.Sin(MathF.PI * MathF.Pow(u1, 1.55f)) * (0.28f + (0.72f * MathF.Sqrt(u1)));

      float thick0 = maxThick * shape0;
      float thick1 = maxThick * shape1;

      float a0 = ((tailDeg + (u0 * (headDeg - tailDeg))) * MathF.PI) / 180f;
      float a1 = ((tailDeg + (u1 * (headDeg - tailDeg))) * MathF.PI) / 180f;

      float innerRadius0 = baseRadius + (u0 * 10f);
      float innerRadius1 = baseRadius + (u1 * 10f);

      Vector2 dir0 = new(MathF.Cos(a0) * facing, MathF.Sin(a0));
      Vector2 dir1 = new(MathF.Cos(a1) * facing, MathF.Sin(a1));

      Vector2 inner0 = new(cx + (dir0.X * innerRadius0), cy + (dir0.Y * innerRadius0));
      Vector2 outer0 = new(cx + (dir0.X * (innerRadius0 + thick0)), cy + (dir0.Y * (innerRadius0 + thick0)));
      Vector2 inner1 = new(cx + (dir1.X * innerRadius1), cy + (dir1.Y * innerRadius1));
      Vector2 outer1 = new(cx + (dir1.X * (innerRadius1 + thick1)), cy + (dir1.Y * (innerRadius1 + thick1)));

      EmitSlashQuad(inner0, outer0, outer1, inner1, u0, u1);

      if (i == (int)(segments * 0.74f))
      {
        peakPos = outer1;
      }
      tipPos = outer1;
    }

    return peakPos;
  }

  private static void DrawForwardRefractionRipples(float cx, float cy, int facing, float headDeg, float t)
  {
    float fade = 1f - Math.Clamp(t * 1.15f, 0f, 1f);
    if (fade <= 0.02f) return;

    const int rippleSegs = 10;
    float arcStartDeg = headDeg - 74f;
    float arcEndDeg = headDeg - 2f;

    for (int ring = 0; ring < 2; ring++)
    {
      float radius = 70f + (ring * 10f) + (t * 12f);
      float ringAlpha = (ring == 0 ? 0.50f : 0.34f) * fade;
      Color ringCol = RenderPalette.WithAlpha(ring == 0 ? RenderPalette.NeonHotPink : new Color(182, 54, 255, 255), ringAlpha);

      for (int i = 0; i < rippleSegs; i++)
      {
        float u0 = i / (float)rippleSegs;
        float u1 = (i + 1) / (float)rippleSegs;
        float a0 = ((arcStartDeg + (u0 * (arcEndDeg - arcStartDeg))) * MathF.PI) / 180f;
        float a1 = ((arcStartDeg + (u1 * (arcEndDeg - arcStartDeg))) * MathF.PI) / 180f;
        Vector2 p0 = new(cx + (MathF.Cos(a0) * facing * radius), cy + (MathF.Sin(a0) * radius));
        Vector2 p1 = new(cx + (MathF.Cos(a1) * facing * radius), cy + (MathF.Sin(a1) * radius));
        Raylib.DrawLineEx(p0, p1, 2.0f * MathF.Sin(u1 * MathF.PI), ringCol);
      }
    }
  }

  private static void EmitSlashQuad(Vector2 inner0, Vector2 outer0, Vector2 outer1, Vector2 inner1, float u0, float u1)
  {
    // Triangle 1: inner0 -> outer0 -> outer1
    Rlgl.TexCoord2f(u0, 0f);
    Rlgl.Vertex2f(inner0.X, inner0.Y);
    Rlgl.TexCoord2f(u0, 1f);
    Rlgl.Vertex2f(outer0.X, outer0.Y);
    Rlgl.TexCoord2f(u1, 1f);
    Rlgl.Vertex2f(outer1.X, outer1.Y);

    // Triangle 2: inner0 -> outer1 -> inner1
    Rlgl.TexCoord2f(u0, 0f);
    Rlgl.Vertex2f(inner0.X, inner0.Y);
    Rlgl.TexCoord2f(u1, 1f);
    Rlgl.Vertex2f(outer1.X, outer1.Y);
    Rlgl.TexCoord2f(u1, 0f);
    Rlgl.Vertex2f(inner1.X, inner1.Y);
  }

  public void DrawEnemyCombatTelemetry(GameWorld world, float clock)
  {
    float playerCx = world.Player.Bounds.CenterX;
    float playerCy = world.Player.Bounds.CenterY;

    Raylib.BeginBlendMode(BlendMode.Additive);
    foreach (var d in world.Drones)
    {
      if (!d.Alive || d.StunTimer > 0f) continue;

      if (d.Kind == EnemyKind.Blader)
      {
        DrawBladerCombatVfx(d, clock);
        continue;
      }

      if (d.Kind == EnemyKind.Gunship)
      {
        float sway = MathF.Sin((clock * 1.8f) + (d.PatrolMinX * 0.02f)) * 40f;
        float gx = d.Bounds.CenterX;
        float gy = d.Bounds.Bottom - 2f;
        Color beamColor = d.FireCooldown < 0.35f ? RenderPalette.SurgicalCrimson : RenderPalette.SapphireBlue;
        RenderPalette.DrawSoftQuad(
            new Vector2(gx - 7f, gy),
            new Vector2(gx + 7f, gy),
            new Vector2(gx + 52f + sway, gy + 150f),
            new Vector2(gx - 52f + sway, gy + 150f),
            RenderPalette.WithAlpha(beamColor, 0.095f));
        RenderPalette.DrawOpticalGlow(_glowTex, new Vector2(gx, gy), 14f, RenderPalette.WithAlpha(beamColor, 0.55f));
      }

      float dx = playerCx - d.Bounds.CenterX;
      float dy = playerCy - d.Bounds.CenterY;
      float dist = MathF.Sqrt((dx * dx) + (dy * dy));
      if (dist < 500f && d.FireCooldown <= 0.45f)
      {
        float charge = 1f - Math.Clamp(d.FireCooldown / 0.45f, 0f, 1f);
        float mx = d.Bounds.CenterX + (d.Facing * (d.Width * 0.45f));
        float my = d.Kind == EnemyKind.Trooper ? d.Y + 18f : d.Bounds.CenterY + 6f;
        Raylib.DrawLineEx(
            new Vector2(mx, my),
            new Vector2(playerCx, playerCy),
            1.2f + (charge * 1.1f),
            RenderPalette.WithAlpha(RenderPalette.SurgicalCrimson, 0.22f + (charge * 0.50f)));
      }

      if (d.MuzzleFlashTimer > 0f)
      {
        float mx = d.Bounds.CenterX + (d.Facing * (d.Width * 0.56f));
        float my = d.Kind == EnemyKind.Trooper ? d.Y + 18f : d.Bounds.CenterY + 6f;
        float mf = d.MuzzleFlashTimer / 0.12f;
        Vector2 muzzlePos = new(mx, my);

        RenderPalette.DrawOpticalFlare(_flareTex, new Vector2(mx + (d.Facing * 18f * mf), my), 66f * mf, 22f * mf, 0f, RenderPalette.WithAlpha(RenderPalette.SurgicalCrimson, 0.86f * mf));
        RenderPalette.DrawOpticalGlow(_glowTex, muzzlePos, 20f * mf, RenderPalette.WithAlpha(RenderPalette.CyberGold, 0.85f * mf));
        RenderPalette.DrawOpticalGlow(_glowTex, muzzlePos, 8f * mf, RenderPalette.WithAlpha(RenderPalette.IceWhite, mf));
      }
    }
    Raylib.EndBlendMode();
  }

  public void DrawEnergyProjectiles(GameWorld world)
  {
    Raylib.BeginBlendMode(BlendMode.Additive);
    foreach (var p in world.Projectiles)
    {
      float angle = MathF.Atan2(p.Vy, p.Vx) * 180f / MathF.PI;
      Color coreColor = p.ReflectedByPlayer ? RenderPalette.CryoCyan : RenderPalette.SurgicalCrimson;
      Color midColor = p.ReflectedByPlayer ? RenderPalette.SapphireBlue : RenderPalette.WarningOrange;

      Vector2 head = new(p.X, p.Y);
      float len = p.ReflectedByPlayer ? 68f : 52f;

      RenderPalette.DrawOpticalFlare(_flareTex, head, len, 19f, angle, RenderPalette.WithAlpha(coreColor, 0.92f));
      RenderPalette.DrawOpticalFlare(_flareTex, head, len * 0.64f, 8f, angle, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.96f));
      RenderPalette.DrawOpticalGlow(_glowTex, head, 15f, RenderPalette.WithAlpha(midColor, 0.60f));
    }
    Raylib.EndBlendMode();
  }

  public void DrawAtmosphericAndCombatVfx()
  {
    // Exhaust steam plumes
    foreach (var w in _steam)
    {
      float t = w.Life / w.MaxLife;
      RenderPalette.DrawOpticalGlow(_glowTex, new Vector2(w.X, w.Y), w.Radius, RenderPalette.WithAlpha(new Color(165, 202, 222, 255), t * 0.16f));
    }

    Raylib.BeginBlendMode(BlendMode.Additive);

    // Rooftop rain splash droplets
    for (int i = 0; i < _splashes.Length; i++)
    {
      ref readonly var sp = ref _splashes[i];
      if (sp.Life <= 0f) continue;

      float fade = Math.Clamp(sp.Life / sp.MaxLife, 0f, 1f);
      Raylib.DrawLineEx(
          new Vector2(sp.X, sp.Y),
          new Vector2(sp.X - (sp.Vx * 0.028f), sp.Y - (sp.Vy * 0.028f)),
          1.2f,
          RenderPalette.WithAlpha(RenderPalette.CryoCyan, fade * 0.55f));
    }

    foreach (var r in _rings)
    {
      float t = 1f - (r.Life / r.MaxLife);
      float radius = 14f + (r.MaxRadius * t);
      float fade = 1f - t;
      Raylib.DrawCircleLines((int)r.X, (int)r.Y, radius, RenderPalette.WithAlpha(r.Color, fade * 0.85f));
      Raylib.DrawCircleLines((int)r.X, (int)r.Y, radius * 0.78f, RenderPalette.WithAlpha(RenderPalette.IceWhite, fade * 0.65f));
    }

    foreach (var s in _sparks)
    {
      float fade = Math.Clamp(s.Life / s.MaxLife, 0f, 1f);
      Vector2 p0 = new(s.X, s.Y);
      Vector2 p1 = new(s.X - (s.Vx * 0.034f), s.Y - (s.Vy * 0.034f));
      Raylib.DrawLineEx(p0, p1, s.Size * 1.4f, RenderPalette.WithAlpha(s.Color, fade * 0.48f));
      Raylib.DrawLineEx(p0, p1, s.Size * 0.65f, RenderPalette.WithAlpha(RenderPalette.IceWhite, fade * 0.88f));
    }

    // Ground pressure wave & vapor displacement sweeping across rooftop when slashing near surface
    foreach (var gw in _groundWaves)
    {
      float gt = 1f - (gw.Life / gw.MaxLife);
      float gFade = 1f - gt;
      float rx = 28f + (gt * 68f);
      float ry = 5f + (gt * 9f);
      Raylib.DrawEllipseLines((int)gw.X, (int)gw.Y - 2, rx, ry, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.65f * gFade));
      Raylib.DrawEllipseLines((int)gw.X, (int)gw.Y - 2, rx * 0.72f, ry * 0.68f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.78f * gFade));
      RenderPalette.DrawOpticalFlare(_flareTex, new Vector2(gw.X + (gw.Facing * gt * 18f), gw.Y - 1f), rx * 2.1f, 11f * gFade, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.52f * gFade));
      RenderPalette.DrawOpticalFlare(_flareTex, new Vector2(gw.X, gw.Y - 2f), rx * 1.4f, 6f * gFade, 0f, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.35f * gFade));
    }

    if (_parryFlareTimer > 0f)
    {
      float f = _parryFlareTimer / 0.16f;
      RenderPalette.DrawOpticalFlare(_flareTex, _parryFlarePos, 290f * f, 26f * f, 0f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.92f * f));
      RenderPalette.DrawOpticalFlare(_flareTex, _parryFlarePos, 180f * f, 10f * f, 0f, RenderPalette.WithAlpha(RenderPalette.IceWhite, f));
      RenderPalette.DrawOpticalGlow(_glowTex, _parryFlarePos, 52f * f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.68f * f));
    }

    if (_iaiFlashTimer > 0f)
    {
      DrawIaijutsuDashVfx(_iaiFlashTimer / 0.28f);
    }

    Raylib.EndBlendMode();
  }

  private void DrawIaijutsuDashVfx(float f)
  {
    Color iaiViolet = new(184, 36, 255, 255);
    Vector2 tipPos = new(_iaiEndPos.X + (_iaiFacing * 44f), _iaiEndPos.Y);

    // 1. Sheath-draw origin starburst (koiguchi-kiri glint)
    RenderPalette.DrawOpticalGlow(_glowTex, _iaiStartPos, 38f * f, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.68f * f));
    RenderPalette.DrawOpticalFlare(_flareTex, _iaiStartPos, 140f * f, 10f * f, 0f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.92f * f));
    RenderPalette.DrawOpticalFlare(_flareTex, _iaiStartPos, 92f * f, 7f * f, 45f, RenderPalette.WithAlpha(iaiViolet, 0.80f * f));
    RenderPalette.DrawOpticalFlare(_flareTex, _iaiStartPos, 92f * f, 7f * f, -45f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.78f * f));

    // 2. Supersonic horizontal Iaido blade-cut ribbon across dash wake
    Raylib.DrawLineEx(_iaiStartPos, tipPos, 18f * f, RenderPalette.WithAlpha(iaiViolet, 0.42f * f));
    Raylib.DrawLineEx(_iaiStartPos, tipPos, 10f * f, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.68f * f));
    Raylib.DrawLineEx(_iaiStartPos, tipPos, 5.5f * f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.85f * f));
    Raylib.DrawLineEx(_iaiStartPos, tipPos, 2.2f * f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.96f * f));

    // Parallel secondary cyber-katana speed slash lines
    Vector2 upA = new(_iaiStartPos.X, _iaiStartPos.Y - 12f);
    Vector2 upB = new(tipPos.X - (_iaiFacing * 18f), tipPos.Y - 8f);
    Vector2 dnA = new(_iaiStartPos.X, _iaiStartPos.Y + 12f);
    Vector2 dnB = new(tipPos.X - (_iaiFacing * 12f), tipPos.Y + 9f);
    Raylib.DrawLineEx(upA, upB, 2.0f * f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.72f * f));
    Raylib.DrawLineEx(dnA, dnB, 2.0f * f, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.72f * f));

    // 3. Leading drawn-blade optical spearhead flare at tip
    RenderPalette.DrawOpticalGlow(_glowTex, tipPos, 28f * f, RenderPalette.WithAlpha(RenderPalette.CryoCyan, 0.75f * f));
    RenderPalette.DrawOpticalFlare(_flareTex, tipPos, 130f * f, 11f * f, 0f, RenderPalette.WithAlpha(RenderPalette.IceWhite, 0.94f * f));
    RenderPalette.DrawOpticalFlare(_flareTex, tipPos, 86f * f, 6f * f, _iaiFacing > 0 ? -24f : 24f, RenderPalette.WithAlpha(RenderPalette.NeonHotPink, 0.82f * f));
  }

  /// <summary>Layer L10: Screen-space rain streaks dynamically tinted by nearby World-to-Screen light zones.</summary>
  public void DrawRain(
      bool slowMo,
      IReadOnlyList<SceneLightZone> lightZones,
      float camX,
      float camY,
      float shakeX,
      float shakeY)
  {
    float baseAlpha = slowMo ? 0.34f : 0.21f;
    Color baseRain = new(168, 214, 238, 255);

    for (int i = 0; i < _rain.Length; i++)
    {
      var r = _rain[i];
      Color streakColor = baseRain;

      // Convert each light zone from world-space to screen-space before measuring raindrop proximity
      for (int li = 0; li < lightZones.Count; li++)
      {
        var lz = lightZones[li];
        float sx = lz.WorldX - camX + shakeX;
        float sy = lz.WorldY - camY + shakeY;
        float dx = r.X - sx;
        float dy = r.Y - sy;
        float distSq = (dx * dx) + (dy * dy);
        float radSq = lz.Radius * lz.Radius;
        if (distSq < radSq)
        {
          float weight = (1f - (distSq / radSq)) * 0.72f;
          streakColor = RenderPalette.BlendRgb(streakColor, lz.Color, weight);
        }
      }

      Raylib.DrawLineEx(
          new Vector2(r.X, r.Y),
          new Vector2(r.X - 3.2f, r.Y + r.Length),
          1.05f,
          RenderPalette.WithAlpha(streakColor, baseAlpha));
    }
  }

  private void SpawnRainSplash(float worldX, float roofY)
  {
    ref var s = ref _splashes[_splashCursor];
    _splashCursor = (_splashCursor + 1) % _splashes.Length;
    s.X = worldX;
    s.Y = roofY - 1f;
    s.Vx = ((float)_rng.NextDouble() * 52f) - 26f;
    s.Vy = -(28f + ((float)_rng.NextDouble() * 34f));
    s.Life = 0.14f + ((float)_rng.NextDouble() * 0.08f);
    s.MaxLife = s.Life;
  }

  private void SpawnGroundPressureWave(GameWorld world)
  {
    var pl = world.Player;
    foreach (var plat in world.Platforms)
    {
      if (pl.Bounds.Right >= plat.X - 24f && pl.Bounds.Left <= plat.X + plat.Width + 24f &&
          pl.Bounds.Bottom >= plat.Y - 64f && pl.Bounds.Bottom <= plat.Y + 8f)
      {
        float waveX = Math.Clamp(pl.Bounds.CenterX + (pl.Facing * 44f), plat.X + 24f, plat.X + plat.Width - 24f);
        _groundWaves.Add(new GroundPressureWave
        {
          X = waveX,
          Y = plat.Y,
          Facing = pl.Facing,
          Life = 0.24f,
          MaxLife = 0.24f,
        });

        // Subtle vapor mist parting outward along wet roof surface (no dot sparks)
        for (int i = 0; i < 4; i++)
        {
          _steam.Add(new SteamWisp
          {
            X = waveX + ((i - 1.5f) * 14f),
            Y = plat.Y - 3f,
            Vy = -(14f + (i * 4f)),
            Radius = 11f + (i * 2f),
            Life = 0.55f,
            MaxLife = 0.55f,
          });
        }
        break;
      }
    }
  }

  private void SpawnBurst(float x, float y, Color color, int count, float speed, float size)
  {
    for (int i = 0; i < count; i++)
    {
      float angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
      float mag = speed * (0.35f + (float)_rng.NextDouble() * 0.75f);
      float life = 0.20f + (float)_rng.NextDouble() * 0.22f;
      _sparks.Add(new SparkParticle
      {
        X = x,
        Y = y,
        Vx = MathF.Cos(angle) * mag,
        Vy = MathF.Sin(angle) * mag,
        Life = life,
        MaxLife = life,
        Size = size,
        Color = color,
      });
    }
  }

  public void Dispose()
  {
    Raylib.UnloadShader(_afterimageShader);
    Raylib.UnloadShader(_slashShader);
    Raylib.UnloadTexture(_whiteTex);
  }
}
