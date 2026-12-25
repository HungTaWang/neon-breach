namespace Game.Core;

public enum RunStatus
{
  Playing,
  Victory,
  Defeated,
}

/// <summary>Pure deterministic game simulation for a Sector run.</summary>
public sealed class GameWorld
{
  private readonly List<Platform> _platforms = [];
  private readonly List<NeonSign> _signs = [];
  private readonly List<EnemyDrone> _drones = [];
  private readonly List<Projectile> _projectiles = [];
  private readonly List<Afterimage> _afterimages = [];
  private readonly List<GameEventType> _frameEvents = [];

  private float _spawnX;
  private float _spawnY;
  private float _pitDeathY;
  private float _afterimageSpawnTimer;
  private float _playerAnimTime;
  private int _afterimageSequence;

  public GameWorld(SectorLayout? layout = null)
  {
    Load(layout ?? SectorFactory.CreateSector01());
  }

  public PlayerState Player { get; } = new();
  public IReadOnlyList<Platform> Platforms => _platforms;
  public IReadOnlyList<NeonSign> Signs => _signs;
  public IReadOnlyList<EnemyDrone> Drones => _drones;
  public IReadOnlyList<Projectile> Projectiles => _projectiles;
  public IReadOnlyList<Afterimage> Afterimages => _afterimages;
  public IReadOnlyList<GameEventType> FrameEvents => _frameEvents;

  public RunStatus Status { get; private set; } = RunStatus.Playing;
  public float ElapsedSeconds { get; private set; }
  public float PlayerAnimTime => _playerAnimTime;
  public float HitStopTimer { get; private set; }
  public float CameraShakeTimer { get; private set; }
  public int Score { get; private set; }
  public int Parries { get; private set; }
  public int Hacks { get; private set; }
  public float TimeScale => Player.BreachActive ? GameConfig.BreachTimeScale : 1f;

  public void Load(SectorLayout layout)
  {
    _platforms.Clear();
    _platforms.AddRange(layout.Platforms);
    _signs.Clear();
    _signs.AddRange(layout.Signs);
    _drones.Clear();
    _drones.AddRange(layout.Drones);
    _projectiles.Clear();
    _afterimages.Clear();
    _frameEvents.Clear();

    _spawnX = layout.SpawnX;
    _spawnY = layout.SpawnY;
    _pitDeathY = layout.PitDeathY;

    Player.X = _spawnX;
    Player.Y = _spawnY;
    Player.Vx = 0f;
    Player.Vy = 0f;
    Player.Facing = 1;
    Player.Grounded = false;
    Player.WallContactDir = 0;
    Player.CoyoteTimer = 0f;
    Player.JumpBufferTimer = 0f;
    Player.AirJumpsRemaining = 1;
    Player.DashTimer = 0f;
    Player.DashCooldown = 0f;
    Player.IsIaijutsuDashing = false;
    Player.DashStartX = _spawnX;
    Player.DashStartY = _spawnY;
    Player.InvulnerableTimer = 0f;
    Player.SlashTimer = 0f;
    Player.SlashCooldown = 0f;
    Player.SlashAttackId = 0;
    Player.IaiDashAttackId = 0;
    Player.BreachActive = false;
    Player.Ram = GameConfig.MaxRam;
    Player.Health = GameConfig.MaxHealth;
    Player.NeuralHeatIntensity = 0f;
    Player.NeuralHeatTier = 0;
    Player.NeuralHeatDrainCooldown = 0f;

    Status = RunStatus.Playing;
    ElapsedSeconds = 0f;
    _playerAnimTime = 0f;
    _afterimageSpawnTimer = 0f;
    _afterimageSequence = 0;
    HitStopTimer = 0f;
    CameraShakeTimer = 0f;
    Score = 0;
    Parries = 0;
    Hacks = 0;
  }

  public void Reset() => Load(SectorFactory.CreateSector01());

  public string ComputeRank()
  {
    if (Status != RunStatus.Victory) return "-";
    if (ElapsedSeconds <= 55f && Player.Health == GameConfig.MaxHealth) return "S";
    if (ElapsedSeconds <= 85f) return "A";
    return "B";
  }

  public NeonSign? FindNearestHackableSign(float maxDistance = GameConfig.HackRange)
  {
    NeonSign? best = null;
    float bestDistSq = maxDistance * maxDistance;
    var playerRect = Player.Bounds;

    foreach (var sign in _signs)
    {
      if (sign.Overloaded) continue;
      float dx = sign.Bounds.CenterX - playerRect.CenterX;
      float dy = sign.Bounds.CenterY - playerRect.CenterY;
      float distSq = (dx * dx) + (dy * dy);
      if (distSq <= bestDistSq)
      {
        bestDistSq = distSq;
        best = sign;
      }
    }

    return best;
  }

  public EnemyDrone? FindNearestHackableDrone(float maxDistance = GameConfig.HackRange)
  {
    EnemyDrone? best = null;
    float bestDistSq = maxDistance * maxDistance;
    var playerRect = Player.Bounds;

    foreach (var drone in _drones)
    {
      if (!drone.Alive) continue;
      float dx = drone.Bounds.CenterX - playerRect.CenterX;
      float dy = drone.Bounds.CenterY - playerRect.CenterY;
      float distSq = (dx * dx) + (dy * dy);
      if (distSq <= bestDistSq)
      {
        bestDistSq = distSq;
        best = drone;
      }
    }

    return best;
  }

  public void Step(float dt, InputState input)
  {
    _frameEvents.Clear();

    if (input.RestartPressed)
    {
      Reset();
      return;
    }

    if (Status != RunStatus.Playing) return;

    if (CameraShakeTimer > 0f)
    {
      CameraShakeTimer = MathF.Max(0f, CameraShakeTimer - dt);
    }

    UpdateAfterimages(dt);
    UpdateSignFlashes(dt);

    if (HitStopTimer > 0f)
    {
      HitStopTimer = MathF.Max(0f, HitStopTimer - dt);
      return;
    }

    UpdateBreachAndRam(dt, input.BreachHeld, input.OverclockHeld);
    ProcessQuickhacks(input);

    float worldDt = dt * TimeScale;
    ElapsedSeconds += worldDt;
    _playerAnimTime += dt;

    UpdatePlayer(dt, input);
    UpdateDrones(worldDt);
    UpdateProjectiles(worldDt);
    ResolveCombatCollisions();
    CheckGoalOrFall();
  }

  private void UpdateBreachAndRam(float dt, bool breachHeld, bool overclockHeld)
  {
    if (Player.NeuralHeatDrainCooldown > 0f)
    {
      Player.NeuralHeatDrainCooldown = MathF.Max(0f, Player.NeuralHeatDrainCooldown - dt);
    }

    bool triggerOrSustainHeat = breachHeld || (overclockHeld && (Player.Ram <= 0.05f || Player.IsNeuralHeatActive));

    if (breachHeld && Player.Ram > 0.05f)
    {
      Player.BreachActive = true;
      Player.Ram = MathF.Max(0f, Player.Ram - (GameConfig.BreachDrainPerSecond * dt));
    }
    else if (!breachHeld)
    {
      Player.BreachActive = false;
      Player.Ram = MathF.Min(GameConfig.MaxRam, Player.Ram + (GameConfig.RamRegenPerSecond * dt));
    }

    if (triggerOrSustainHeat && Player.Ram <= 0.05f)
    {
      Player.Ram = 0f;
      if (Player.Health > 1 && Player.NeuralHeatDrainCooldown <= 0f)
      {
        // Burn 1 HP when RAM hits 0 to force/escalate Neural Heat while holding E or LMB
        Player.Health -= 1;
        Player.NeuralHeatTier = Math.Min(GameConfig.MaxNeuralHeatTier, Player.NeuralHeatTier + 1);
        Player.NeuralHeatIntensity = 1f;
        Player.NeuralHeatDrainCooldown = GameConfig.NeuralHeatPulseInterval;
        CameraShakeTimer = 0.18f;
        _frameEvents.Add(GameEventType.NeuralHeatSurge);
      }
      else if (Player.IsNeuralHeatActive)
      {
        // Maintain active overdrive while E or LMB remains held
        Player.NeuralHeatIntensity = 1f;
      }

      Player.BreachActive = breachHeld && Player.IsNeuralHeatActive;
    }
    else if (!triggerOrSustainHeat && Player.NeuralHeatIntensity > 0f)
    {
      // Rapidly dissipate Neural Heat once E and LMB are released
      Player.NeuralHeatIntensity = MathF.Max(0f, Player.NeuralHeatIntensity - (GameConfig.NeuralHeatDecayPerSecond * dt));
      if (Player.NeuralHeatIntensity <= 0.01f)
      {
        Player.NeuralHeatIntensity = 0f;
        Player.NeuralHeatTier = 0;
      }
    }
  }

  private void ProcessQuickhacks(InputState input)
  {
    if (input.ShortCircuitPressed && Player.Ram >= GameConfig.ShortCircuitCost)
    {
      var target = FindNearestHackableDrone();
      if (target is not null)
      {
        Player.Ram -= GameConfig.ShortCircuitCost;
        target.StunTimer = 3.5f;
        Hacks++;
        Score += 150;
        _frameEvents.Add(GameEventType.QuickhackShortCircuit);
      }
    }

    if (input.OverloadPressed && Player.Ram >= GameConfig.OverloadCost)
    {
      var sign = FindNearestHackableSign();
      if (sign is not null)
      {
        Player.Ram -= GameConfig.OverloadCost;
        sign.Overloaded = true;
        sign.FlashTimer = 0.45f;
        Hacks++;
        CameraShakeTimer = 0.22f;
        _frameEvents.Add(GameEventType.QuickhackOverload);

        float radiusSq = GameConfig.OverloadExplosionRadius * GameConfig.OverloadExplosionRadius;
        foreach (var drone in _drones)
        {
          if (!drone.Alive) continue;
          float dx = drone.Bounds.CenterX - sign.Bounds.CenterX;
          float dy = drone.Bounds.CenterY - sign.Bounds.CenterY;
          if ((dx * dx) + (dy * dy) <= radiusSq)
          {
            ApplyDamageToEnemy(drone, GameConfig.BladerMaxHealth, 0, fromIaijutsu: false, killBonus: 250);
          }
        }
      }
    }
  }

  private void UpdatePlayer(float dt, InputState input)
  {
    if (Player.DashCooldown > 0f) Player.DashCooldown = MathF.Max(0f, Player.DashCooldown - dt);
    if (Player.InvulnerableTimer > 0f) Player.InvulnerableTimer = MathF.Max(0f, Player.InvulnerableTimer - dt);
    if (Player.SlashCooldown > 0f) Player.SlashCooldown = MathF.Max(0f, Player.SlashCooldown - dt);
    if (Player.SlashTimer > 0f) Player.SlashTimer = MathF.Max(0f, Player.SlashTimer - dt);

    if (Player.Grounded)
    {
      Player.CoyoteTimer = GameConfig.CoyoteDuration;
      Player.AirJumpsRemaining = 1;
    }
    else
    {
      Player.CoyoteTimer = MathF.Max(0f, Player.CoyoteTimer - dt);
    }

    Player.JumpBufferTimer = input.JumpPressed
        ? GameConfig.JumpBufferDuration
        : MathF.Max(0f, Player.JumpBufferTimer - dt);

    if (MathF.Abs(input.MoveX) > 0.05f && !Player.IsDashing)
    {
      Player.Facing = input.MoveX > 0f ? 1 : -1;
    }

    if (input.AttackPressed && Player.SlashCooldown <= 0f)
    {
      Player.SlashTimer = GameConfig.SlashDuration;
      Player.SlashCooldown = GameConfig.SlashCooldown;
      Player.SlashAttackId++;
      _frameEvents.Add(GameEventType.Slash);
    }

    if (input.DashPressed && Player.DashCooldown <= 0f)
    {
      float dashSpeed = GameConfig.DashSpeed * (Player.IsNeuralHeatActive ? 1.15f : 1f);
      Player.DashStartX = Player.Bounds.CenterX;
      Player.DashStartY = Player.Bounds.CenterY;
      Player.DashTimer = GameConfig.DashDuration;
      Player.DashCooldown = GameConfig.DashCooldown;
      Player.Vx = Player.Facing * dashSpeed;
      Player.Vy = 0f;

      if (Player.Ram >= GameConfig.DashIaijutsuCost)
      {
        Player.Ram -= GameConfig.DashIaijutsuCost;
        Player.IsIaijutsuDashing = true;
        Player.IaiDashAttackId++;
        _frameEvents.Add(GameEventType.IaijutsuDash);
      }
      else
      {
        Player.IsIaijutsuDashing = false;
        _frameEvents.Add(GameEventType.Dash);
      }
    }

    if (Player.IsDashing)
    {
      Player.DashTimer = MathF.Max(0f, Player.DashTimer - dt);
      if (Player.DashTimer <= 0f)
      {
        Player.IsIaijutsuDashing = false;
      }
      _afterimageSpawnTimer -= dt;
      if (_afterimageSpawnTimer <= 0f)
      {
        SpawnAfterimage(0.88f, isDash: true, isBreach: Player.BreachActive || Player.IsNeuralHeatActive);
        _afterimageSpawnTimer = 0.052f;
      }
    }
    else
    {
      float targetVx = input.MoveX * Player.EffectiveMoveSpeed;
      float accel = Player.Grounded ? GameConfig.GroundAcceleration : GameConfig.AirAcceleration;
      Player.Vx = MoveTowards(Player.Vx, targetVx, accel * dt);

      // Jump (ground/coyote, wall jump, or double jump)
      if (Player.JumpBufferTimer > 0f)
      {
        if (Player.CoyoteTimer > 0f)
        {
          Player.Vy = GameConfig.JumpVelocity;
          Player.Grounded = false;
          Player.CoyoteTimer = 0f;
          Player.JumpBufferTimer = 0f;
          _frameEvents.Add(GameEventType.Jump);
        }
        else if (Player.WallContactDir != 0)
        {
          Player.Vy = GameConfig.JumpVelocity * 0.94f;
          Player.Vx = -Player.WallContactDir * GameConfig.WallJumpHorizontalSpeed;
          Player.Facing = -Player.WallContactDir;
          Player.JumpBufferTimer = 0f;
          _frameEvents.Add(GameEventType.Jump);
        }
        else if (Player.AirJumpsRemaining > 0)
        {
          Player.Vy = GameConfig.JumpVelocity * 0.92f;
          Player.AirJumpsRemaining--;
          Player.JumpBufferTimer = 0f;
          SpawnAfterimage(0.65f, isDash: false, isBreach: Player.BreachActive);
          _frameEvents.Add(GameEventType.Jump);
        }
      }

      Player.Vy = MathF.Min(GameConfig.MaxFallSpeed, Player.Vy + (GameConfig.Gravity * dt));
      if (Player.WallContactDir != 0 && Player.Vy > GameConfig.WallSlideMaxSpeed)
      {
        Player.Vy = GameConfig.WallSlideMaxSpeed;
      }
    }

    MoveAndCollidePlayer(dt);

    if (!Player.IsDashing)
    {
      // Sandevistan-style rainbow trail while moving or slashing in Breach Time (evaluated post-collision)
      bool isMovingInBreach = Player.BreachActive &&
          (((Player.Vx * Player.Vx) + (Player.Vy * Player.Vy) > 400f) || Player.IsSlashing);
      if (isMovingInBreach)
      {
        _afterimageSpawnTimer -= dt;
        if (_afterimageSpawnTimer <= 0f)
        {
          SpawnAfterimage(0.92f, isDash: false, isBreach: true);
          _afterimageSpawnTimer = 0.062f;
        }
      }
      else
      {
        _afterimageSpawnTimer = 0f;
      }
    }
  }

  private void MoveAndCollidePlayer(float dt)
  {
    Player.X += Player.Vx * dt;
    Player.WallContactDir = 0;

    foreach (var platform in _platforms)
    {
      var platRect = new RectF(platform.X, platform.Y, platform.Width, platform.Height);
      if (!Player.Bounds.Intersects(platRect)) continue;

      if (Player.Vx > 0f)
      {
        Player.X = platRect.Left - GameConfig.PlayerWidth;
        Player.Vx = 0f;
        Player.WallContactDir = 1;
      }
      else if (Player.Vx < 0f)
      {
        Player.X = platRect.Right;
        Player.Vx = 0f;
        Player.WallContactDir = -1;
      }
    }

    Player.Y += Player.Vy * dt;
    Player.Grounded = false;

    foreach (var platform in _platforms)
    {
      var platRect = new RectF(platform.X, platform.Y, platform.Width, platform.Height);
      if (!Player.Bounds.Intersects(platRect)) continue;

      if (Player.Vy >= 0f)
      {
        Player.Y = platRect.Top - GameConfig.PlayerHeight;
        Player.Vy = 0f;
        Player.Grounded = true;
        if (platform.Kind == PlatformKind.ExtractionPad)
        {
          Status = RunStatus.Victory;
          Score += 500;
          _frameEvents.Add(GameEventType.Victory);
        }
      }
      else
      {
        Player.Y = platRect.Bottom;
        Player.Vy = 0f;
      }
    }
  }

  private void UpdateDrones(float worldDt)
  {
    var playerCenterX = Player.Bounds.CenterX;
    var playerCenterY = Player.Bounds.CenterY;

    foreach (var drone in _drones)
    {
      if (!drone.Alive) continue;

      if (drone.MuzzleFlashTimer > 0f)
      {
        drone.MuzzleFlashTimer = MathF.Max(0f, drone.MuzzleFlashTimer - worldDt);
      }

      if (drone.HitFlashTimer > 0f)
      {
        drone.HitFlashTimer = MathF.Max(0f, drone.HitFlashTimer - worldDt);
      }

      if (drone.StunTimer > 0f)
      {
        drone.StunTimer = MathF.Max(0f, drone.StunTimer - worldDt);
        drone.MeleeWindupTimer = 0f;
        drone.MeleeStrikeTimer = 0f;
        continue;
      }

      if (drone.Kind == EnemyKind.Blader)
      {
        UpdateBlader(drone, worldDt, playerCenterX, playerCenterY);
        continue;
      }

      float patrolSpeed = drone.Kind == EnemyKind.Trooper
          ? GameConfig.TrooperPatrolSpeed
          : GameConfig.GunshipPatrolSpeed;
      drone.X += drone.PatrolDir * patrolSpeed * worldDt;
      if (drone.X <= drone.PatrolMinX)
      {
        drone.X = drone.PatrolMinX;
        drone.PatrolDir = 1f;
      }
      else if (drone.X >= drone.PatrolMaxX)
      {
        drone.X = drone.PatrolMaxX;
        drone.PatrolDir = -1f;
      }

      float dxToPlayer = playerCenterX - drone.Bounds.CenterX;
      if (MathF.Abs(dxToPlayer) < 500f)
      {
        if (MathF.Abs(dxToPlayer) > 16f)
        {
          drone.Facing = dxToPlayer >= 0f ? 1 : -1;
        }
      }
      else
      {
        drone.Facing = drone.PatrolDir >= 0f ? 1 : -1;
      }

      drone.FireCooldown -= worldDt;
      if (drone.FireCooldown <= 0f)
      {
        float dx = playerCenterX - drone.Bounds.CenterX;
        float dy = playerCenterY - drone.Bounds.CenterY;
        float dist = MathF.Sqrt((dx * dx) + (dy * dy));
        if (dist > 1f && dist < 500f && MathF.Abs(dy) < 210f)
        {
          float speed = drone.Kind == EnemyKind.Gunship ? 560f : 510f;
          float spawnX = drone.Bounds.CenterX + (drone.Facing * (drone.Width * 0.42f));
          float spawnY = drone.Kind == EnemyKind.Trooper ? drone.Y + 18f : drone.Bounds.CenterY + 6f;
          _projectiles.Add(new Projectile
          {
            X = spawnX,
            Y = spawnY,
            Vx = (dx / dist) * speed,
            Vy = (dy / dist) * speed,
          });
          drone.FireCooldown = drone.Kind == EnemyKind.Gunship ? 1.25f : 1.45f;
          drone.MuzzleFlashTimer = 0.12f;
          _frameEvents.Add(GameEventType.EnemyFired);
        }
        else
        {
          drone.FireCooldown = 0.35f;
        }
      }
    }
  }

  private void UpdateProjectiles(float worldDt)
  {
    foreach (var proj in _projectiles)
    {
      if (!proj.Active) continue;
      proj.X += proj.Vx * worldDt;
      proj.Y += proj.Vy * worldDt;
      proj.Lifetime -= worldDt;
      if (proj.Lifetime <= 0f)
      {
        proj.Active = false;
        continue;
      }

      foreach (var plat in _platforms)
      {
        if (proj.Bounds.Intersects(new RectF(plat.X, plat.Y, plat.Width, plat.Height)))
        {
          proj.Active = false;
          break;
        }
      }
    }

    _projectiles.RemoveAll(p => !p.Active);
  }

  private void ResolveCombatCollisions()
  {
    var slash = Player.CurrentSlashArc;
    RectF? slashRect = slash is { } s ? new RectF(s.X, s.Y, s.Width, s.Height) : null;

    // 1. Katana slash & Iaijutsu dash damage/destroy enemies; only normal slash parries projectiles
    var iaiRect = Player.CurrentIaijutsuBounds;
    if (slashRect is not null || iaiRect is not null)
    {
      foreach (var drone in _drones)
      {
        if (!drone.Alive) continue;

        bool hitByIai = iaiRect is { } ir && drone.LastHitIaiDashId != Player.IaiDashAttackId && ir.Intersects(drone.Bounds);
        bool hitBySlash = !hitByIai && slashRect is { } sr && drone.LastHitSlashId != Player.SlashAttackId &&
            (sr.Intersects(drone.Bounds) || (drone.CurrentMeleeSlashBounds is { } eb && sr.Intersects(eb)));
        if (!hitByIai && !hitBySlash) continue;

        if (hitByIai)
        {
          drone.LastHitIaiDashId = Player.IaiDashAttackId;
          ApplyDamageToEnemy(drone, Player.CurrentIaijutsuDamage, Player.Facing, fromIaijutsu: true, killBonus: 250);
          continue;
        }

        drone.LastHitSlashId = Player.SlashAttackId;
        if (drone.Kind == EnemyKind.Blader && drone.IsMeleeStriking)
        {
          drone.MeleeWindupTimer = 0f;
          drone.MeleeStrikeTimer = 0f;
          drone.MeleeCooldown = GameConfig.BladerAttackCooldown * 1.4f;
          drone.StunTimer = 1.6f;
          drone.X = Math.Clamp(drone.X + (Player.Facing * 44f), drone.PatrolMinX, drone.PatrolMaxX);
          Parries++;
          Score += 200;
          HitStopTimer = GameConfig.HitStopDuration * 1.35f;
          CameraShakeTimer = 0.16f;
          _frameEvents.Add(GameEventType.Parry);
          continue;
        }

        ApplyDamageToEnemy(drone, Player.CurrentSlashDamage, Player.Facing, fromIaijutsu: false, killBonus: 200);
      }

      if (slashRect is { } projSlash)
      {
        foreach (var proj in _projectiles)
        {
          if (!proj.Active || proj.ReflectedByPlayer) continue;
          if (projSlash.Intersects(proj.Bounds))
          {
            proj.ReflectedByPlayer = true;
            proj.Vx = -proj.Vx * 1.85f;
            proj.Vy = -proj.Vy * 1.85f;
            proj.Lifetime = 2.0f;
            Parries++;
            Score += 150;
            HitStopTimer = GameConfig.HitStopDuration * 1.25f;
            CameraShakeTimer = 0.14f;
            _frameEvents.Add(GameEventType.Parry);
          }
        }
      }
    }

    // 2. Reflected projectiles destroy drones; unreflected projectiles damage player
    foreach (var proj in _projectiles)
    {
      if (!proj.Active) continue;

      if (proj.ReflectedByPlayer)
      {
        foreach (var drone in _drones)
        {
          if (drone.Alive && proj.Bounds.Intersects(drone.Bounds))
          {
            proj.Active = false;
            ApplyDamageToEnemy(drone, 2, MathF.Sign(proj.Vx), fromIaijutsu: false, killBonus: 300);
            break;
          }
        }
      }
      else if (!Player.IsInvulnerable && proj.Bounds.Intersects(Player.Bounds))
      {
        proj.Active = false;
        DamagePlayer(1);
      }
    }

    // 3. Active corporate Blader melee strikes damage unprotected players
    if (!Player.IsInvulnerable)
    {
      foreach (var drone in _drones)
      {
        if (drone.Alive && drone.StunTimer <= 0f && drone.CurrentMeleeSlashBounds is { } enemySlash && enemySlash.Intersects(Player.Bounds))
        {
          DamagePlayer(1);
          break;
        }
      }
    }
  }

  private void UpdateBlader(EnemyDrone drone, float worldDt, float playerCenterX, float playerCenterY)
  {
    drone.MeleeCooldown = MathF.Max(0f, drone.MeleeCooldown - worldDt);

    float dxToPlayer = playerCenterX - drone.Bounds.CenterX;
    float dyToPlayer = playerCenterY - drone.Bounds.CenterY;

    if (drone.MeleeStrikeTimer > 0f)
    {
      drone.MeleeStrikeTimer = MathF.Max(0f, drone.MeleeStrikeTimer - worldDt);
      drone.X = Math.Clamp(drone.X + (drone.Facing * 235f * worldDt), drone.PatrolMinX, drone.PatrolMaxX);
      drone.PatrolDir = drone.Facing;
      return;
    }

    if (drone.MeleeWindupTimer > 0f)
    {
      drone.MeleeWindupTimer = MathF.Max(0f, drone.MeleeWindupTimer - worldDt);
      if (drone.MeleeWindupTimer > GameConfig.BladerWindupDuration * 0.55f && MathF.Abs(dxToPlayer) > 8f)
      {
        drone.Facing = dxToPlayer >= 0f ? 1 : -1;
      }

      if (drone.MeleeWindupTimer <= 0f)
      {
        drone.MeleeStrikeTimer = GameConfig.BladerStrikeDuration;
        drone.MeleeCooldown = GameConfig.BladerAttackCooldown;
        _frameEvents.Add(GameEventType.EnemyMeleeStrike);
      }
      return;
    }

    bool detectsPlayer = MathF.Abs(dxToPlayer) <= GameConfig.BladerDetectRangeX && MathF.Abs(dyToPlayer) <= 130f;
    if (detectsPlayer)
    {
      if (MathF.Abs(dxToPlayer) > 8f)
      {
        drone.Facing = dxToPlayer >= 0f ? 1 : -1;
      }

      if (drone.MeleeCooldown <= 0f
          && MathF.Abs(dxToPlayer) <= GameConfig.BladerAttackTriggerRangeX
          && MathF.Abs(dyToPlayer) <= GameConfig.BladerStrikeRangeY)
      {
        drone.MeleeWindupTimer = GameConfig.BladerWindupDuration;
        return;
      }

      if (MathF.Abs(dxToPlayer) > GameConfig.BladerAttackTriggerRangeX * 0.65f)
      {
        float chaseDir = dxToPlayer >= 0f ? 1f : -1f;
        drone.PatrolDir = chaseDir;
        drone.X = Math.Clamp(drone.X + (chaseDir * GameConfig.BladerChaseSpeed * worldDt), drone.PatrolMinX, drone.PatrolMaxX);
      }
      return;
    }

    drone.X += drone.PatrolDir * GameConfig.BladerPatrolSpeed * worldDt;
    if (drone.X <= drone.PatrolMinX)
    {
      drone.X = drone.PatrolMinX;
      drone.PatrolDir = 1f;
    }
    else if (drone.X >= drone.PatrolMaxX)
    {
      drone.X = drone.PatrolMaxX;
      drone.PatrolDir = -1f;
    }

    drone.Facing = drone.PatrolDir >= 0f ? 1 : -1;
  }

  private void CheckGoalOrFall()
  {
    if (Player.Y > _pitDeathY)
    {
      DamagePlayer(1);
      if (Status == RunStatus.Playing)
      {
        Player.X = _spawnX;
        Player.Y = _spawnY;
        Player.Vx = 0f;
        Player.Vy = 0f;
      }
    }
  }

  private void ApplyDamageToEnemy(EnemyDrone drone, int damage, int knockDir, bool fromIaijutsu, int killBonus)
  {
    drone.Health = Math.Max(0, drone.Health - Math.Max(1, damage));
    drone.HitFlashTimer = 0.14f;

    if (drone.Health <= 0)
    {
      drone.Alive = false;
      Score += killBonus;
      HitStopTimer = GameConfig.HitStopDuration;
      CameraShakeTimer = fromIaijutsu ? 0.15f : 0.12f;
      _frameEvents.Add(GameEventType.EnemyDown);
      return;
    }

    if (knockDir != 0)
    {
      drone.X = Math.Clamp(drone.X + (knockDir * 14f), drone.PatrolMinX, drone.PatrolMaxX);
    }

    HitStopTimer = GameConfig.HitStopDuration * 0.55f;
    CameraShakeTimer = 0.08f;
    _frameEvents.Add(GameEventType.EnemyHit);
  }

  private void DamagePlayer(int amount)
  {
    Player.Health = Math.Max(0, Player.Health - amount);
    Player.InvulnerableTimer = 1.0f;
    CameraShakeTimer = 0.2f;
    _frameEvents.Add(GameEventType.PlayerHit);
    if (Player.Health <= 0)
    {
      Status = RunStatus.Defeated;
    }
  }

  private void SpawnAfterimage(float alpha, bool isDash, bool isBreach)
  {
    var anim = PlayerAnimator.Evaluate(Player, _playerAnimTime);
    _afterimages.Add(new Afterimage(
        Player.X,
        Player.Y,
        alpha,
        isDash,
        Player.Facing,
        isBreach,
        _afterimageSequence++,
        anim.State,
        anim.FrameIndex));
  }

  private void UpdateAfterimages(float dt)
  {
    for (int i = _afterimages.Count - 1; i >= 0; i--)
    {
      float fadeRate = _afterimages[i].IsBreach ? 0.62f : 1.35f;
      var nextAlpha = _afterimages[i].Alpha - (dt * fadeRate);
      if (nextAlpha <= 0f)
      {
        _afterimages.RemoveAt(i);
      }
      else
      {
        _afterimages[i] = _afterimages[i] with { Alpha = nextAlpha };
      }
    }
  }

  private void UpdateSignFlashes(float dt)
  {
    foreach (var sign in _signs)
    {
      if (sign.FlashTimer > 0f)
      {
        sign.FlashTimer = MathF.Max(0f, sign.FlashTimer - dt);
      }
    }
  }

  private static float MoveTowards(float current, float target, float maxDelta)
  {
    if (MathF.Abs(target - current) <= maxDelta) return target;
    return current + (MathF.Sign(target - current) * maxDelta);
  }
}
