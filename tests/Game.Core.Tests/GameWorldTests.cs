using Game.Core;

namespace Game.Core.Tests;

public sealed class GameWorldTests
{
  private static InputState Idle => new(0f, false, false, false, false, false, false, false);

  private static SectorLayout CreateFlatArena(params EnemyDrone[] drones) =>
      new(
          SpawnX: 100f,
          SpawnY: 352f,
          PitDeathY: 700f,
          Platforms: [new Platform(0f, 400f, 900f, 100f, PlatformKind.Rooftop)],
          Signs: [new NeonSign("Rose Bar", 240f, 320f, 120f, 40f, "#ff2a6d")],
          Drones: drones);

  [Fact]
  public void PlayerMovesAndDoubleJumpsReliably()
  {
    var world = new GameWorld(CreateFlatArena());
    for (int i = 0; i < 10; i++) world.Step(GameConfig.FixedDeltaTime, Idle);

    Assert.True(world.Player.Grounded);
    float startY = world.Player.Y;

    world.Step(GameConfig.FixedDeltaTime, Idle with { JumpPressed = true });
    for (int i = 0; i < 8; i++) world.Step(GameConfig.FixedDeltaTime, Idle);
    float apexOne = world.Player.Y;
    Assert.True(apexOne < startY);

    // Trigger air double jump
    world.Step(GameConfig.FixedDeltaTime, Idle with { JumpPressed = true });
    Assert.Equal(0, world.Player.AirJumpsRemaining);
    Assert.True(world.Player.Vy < 0f);
  }

  [Fact]
  public void DashGrantsInvulnerabilityAndSpawnsAfterimages()
  {
    var world = new GameWorld(CreateFlatArena());
    for (int i = 0; i < 5; i++) world.Step(GameConfig.FixedDeltaTime, Idle);

    world.Step(GameConfig.FixedDeltaTime, Idle with { DashPressed = true });
    Assert.True(world.Player.IsDashing);
    Assert.True(world.Player.IsInvulnerable);
    Assert.True(world.Player.Vx > GameConfig.MoveSpeed);

    for (int i = 0; i < 4; i++) world.Step(GameConfig.FixedDeltaTime, Idle);
    Assert.NotEmpty(world.Afterimages);
  }

  [Fact]
  public void KatanaSlashParriesIncomingProjectileIntoDrone()
  {
    var drone = new EnemyDrone(200f, 360f, 200f, 200f);
    var world = new GameWorld(CreateFlatArena(drone));
    for (int i = 0; i < 5; i++) world.Step(GameConfig.FixedDeltaTime, Idle);

    // Let drone fire toward stationary player at X=100
    for (int i = 0; i < 90 && world.Projectiles.Count == 0; i++)
    {
      world.Step(GameConfig.FixedDeltaTime, Idle);
    }
    Assert.NotEmpty(world.Projectiles);

    // Step until projectile reaches player's slash range, then attack
    for (int i = 0; i < 40 && world.Parries == 0; i++)
    {
      var proj = world.Projectiles[0];
      bool inSlashWindow = MathF.Abs(proj.X - world.Player.Bounds.Right) < 42f;
      world.Step(GameConfig.FixedDeltaTime, Idle with { AttackPressed = inSlashWindow });
    }

    Assert.Equal(1, world.Parries);

    // Advance simulation so reflected projectile hits the drone
    for (int i = 0; i < 30; i++)
    {
      world.Step(GameConfig.FixedDeltaTime, Idle);
    }
    Assert.False(drone.Alive);
  }

  [Fact]
  public void BreachTimeSlowsWorldAndOverloadQuickhackDestroysNearbyDrones()
  {
    var nearDrone = new EnemyDrone(260f, 340f, 260f, 260f);
    var farDrone = new EnemyDrone(800f, 340f, 800f, 800f);
    var world = new GameWorld(CreateFlatArena(nearDrone, farDrone));

    float beforeRam = world.Player.Ram;
    world.Step(GameConfig.FixedDeltaTime, Idle with { BreachHeld = true, OverloadPressed = true });

    Assert.True(world.Player.BreachActive);
    Assert.Equal(GameConfig.BreachTimeScale, world.TimeScale);
    Assert.True(world.Player.Ram < beforeRam);
    Assert.False(nearDrone.Alive);
    Assert.True(farDrone.Alive);
    Assert.Contains(GameEventType.QuickhackOverload, world.FrameEvents);
  }

  [Fact]
  public void CorporateTrooperAndGunshipEmitMuzzleFlashEventsWhenFiring()
  {
    var trooper = new EnemyDrone(320f, 346f, 320f, 320f, EnemyKind.Trooper);
    var gunship = new EnemyDrone(420f, 260f, 420f, 420f, EnemyKind.Gunship);
    var world = new GameWorld(CreateFlatArena(trooper, gunship));

    bool sawFireEvent = false;
    for (int i = 0; i < 120; i++)
    {
      world.Step(GameConfig.FixedDeltaTime, Idle);
      if (world.FrameEvents.Contains(GameEventType.EnemyFired))
      {
        sawFireEvent = true;
        break;
      }
    }

    Assert.True(sawFireEvent);
    Assert.Equal(-1, trooper.Facing);
    Assert.True(trooper.MuzzleFlashTimer > 0f || gunship.MuzzleFlashTimer > 0f);
  }

  [Fact]
  public void PlayerAnimatorTransitionsAcrossIdleRunAirAndSlashFrames()
  {
    var player = new PlayerState { Grounded = true, Vx = 0f };
    Assert.Equal(PlayerAnimState.Idle, PlayerAnimator.Evaluate(player, 0f).State);

    player.Vx = GameConfig.MoveSpeed;
    var run0 = PlayerAnimator.Evaluate(player, 0.00f);
    var run1 = PlayerAnimator.Evaluate(player, 0.16f);
    Assert.Equal(PlayerAnimState.Run, run0.State);
    Assert.Equal(PlayerAnimator.RunFrameCount, run0.FrameCount);
    Assert.NotEqual(run0.FrameIndex, run1.FrameIndex);

    player.Grounded = false;
    player.Vy = -200f;
    Assert.Equal(PlayerAnimState.Jump, PlayerAnimator.Evaluate(player, 0f).State);
    player.Vy = 200f;
    Assert.Equal(PlayerAnimState.Fall, PlayerAnimator.Evaluate(player, 0f).State);

    player.SlashTimer = GameConfig.SlashDuration * 0.95f;
    var slashStart = PlayerAnimator.Evaluate(player, 0f);
    player.SlashTimer = GameConfig.SlashDuration * 0.10f;
    var slashEnd = PlayerAnimator.Evaluate(player, 0f);
    Assert.Equal(PlayerAnimState.Slash, slashStart.State);
    Assert.Equal(0, slashStart.FrameIndex);
    Assert.Equal(PlayerAnimator.SlashFrameCount - 1, slashEnd.FrameIndex);
  }

  [Fact]
  public void SaveStorePersistsBestClearTimeAndHandlesMissingFile()
  {
    var tempFile = Path.Combine(Path.GetTempPath(), $"neon_breach_test_{Guid.NewGuid():N}.json");
    try
    {
      var store = new SaveStore(tempFile);
      var initial = store.Load();
      Assert.Null(initial.BestTimeSeconds);
      Assert.Equal(0, initial.RunsCompleted);

      store.RecordVictory(42.5f, "A", 1200);
      var updated = store.RecordVictory(31.2f, "S", 1850);

      Assert.Equal(2, updated.RunsCompleted);
      Assert.Equal(31.2f, updated.BestTimeSeconds);
      Assert.Equal("S", updated.BestRank);
      Assert.Equal(1850, updated.HighScore);
    }
    finally
    {
      if (File.Exists(tempFile)) File.Delete(tempFile);
    }
  }

  [Fact]
  public void GunshipPreservesFacingInsideOverheadDeadzone()
  {
    var gunship = new EnemyDrone(200f, 220f, 200f, 200f, EnemyKind.Gunship);
    var world = new GameWorld(CreateFlatArena(gunship));

    world.Step(GameConfig.FixedDeltaTime, Idle);
    Assert.Equal(-1, gunship.Facing);

    bool checkedInsidePositiveDeadzone = false;
    bool flippedPastDeadzone = false;
    var walkRight = Idle with { MoveX = 1f };
    for (int i = 0; i < 120; i++)
    {
      world.Step(GameConfig.FixedDeltaTime, walkRight);
      float dx = world.Player.Bounds.CenterX - gunship.Bounds.CenterX;
      if (dx > 0f && dx <= 16f)
      {
        checkedInsidePositiveDeadzone = true;
        Assert.Equal(-1, gunship.Facing);
      }
      else if (dx > 16f)
      {
        flippedPastDeadzone = true;
        Assert.Equal(1, gunship.Facing);
        break;
      }
    }

    Assert.True(checkedInsidePositiveDeadzone);
    Assert.True(flippedPastDeadzone);
  }

  [Fact]
  public void EnemyAnimatorPlaysWalkFramesWhenTrooperPatrolsAndStopsWhenStunned()
  {
    var trooper = new EnemyDrone(200f, 346f, 120f, 300f, EnemyKind.Trooper)
    {
      PatrolDir = -1f,
      Facing = -1,
    };

    var walk0 = EnemyAnimator.Evaluate(trooper, 0.00f);
    var walk1 = EnemyAnimator.Evaluate(trooper, 0.16f);
    Assert.Equal(EnemyAnimState.Walk, walk0.State);
    Assert.Equal(EnemyAnimator.WalkFrameCount, walk0.FrameCount);
    Assert.NotEqual(walk0.FrameIndex, walk1.FrameIndex);

    // Backpedaling (moving right while facing left) reverses frame progression
    trooper.PatrolDir = 1f;
    var backpedal = EnemyAnimator.Evaluate(trooper, 0.00f);
    Assert.Equal((EnemyAnimator.WalkFrameCount - 1) - walk0.FrameIndex, backpedal.FrameIndex);

    // Stunned or stationary troopers and gunships hold single-frame idle pose
    trooper.StunTimer = 0.5f;
    Assert.Equal(EnemyAnimState.Idle, EnemyAnimator.Evaluate(trooper, 0.16f).State);

    var stationaryTrooper = new EnemyDrone(200f, 346f, 200f, 200f, EnemyKind.Trooper);
    Assert.Equal(EnemyAnimState.Idle, EnemyAnimator.Evaluate(stationaryTrooper, 0.16f).State);

    var gunship = new EnemyDrone(200f, 220f, 120f, 300f, EnemyKind.Gunship);
    Assert.Equal(EnemyAnimState.Idle, EnemyAnimator.Evaluate(gunship, 0.16f).State);
  }

  [Fact]
  public void BreachTimeMovementSpawnsSandevistanAfterimagesAndEnemiesPatrolSlowly()
  {
    var trooper = new EnemyDrone(500f, 346f, 200f, 600f, EnemyKind.Trooper);
    var world = new GameWorld(CreateFlatArena(trooper));

    // Ground the player first
    for (int i = 0; i < 6; i++) world.Step(GameConfig.FixedDeltaTime, Idle);

    // Standing still in Breach Time should not spawn stacked afterimages
    world.Step(GameConfig.FixedDeltaTime, Idle with { BreachHeld = true });
    Assert.Empty(world.Afterimages);

    // Moving during Breach Time leaves multi-hue Sandevistan ghosts
    for (int i = 0; i < 12; i++)
    {
      world.Step(GameConfig.FixedDeltaTime, Idle with { BreachHeld = true, MoveX = 1f });
    }

    Assert.True(world.Afterimages.Count >= 3);
    Assert.All(world.Afterimages, a => Assert.True(a.IsBreach));
    Assert.True(world.Afterimages.Select(a => a.HueIndex).Distinct().Count() >= 3);

    // Trooper patrol speed matches tuned deliberate pace under normal time
    var patrolWorld = new GameWorld(CreateFlatArena(new EnemyDrone(500f, 346f, 200f, 600f, EnemyKind.Trooper)));
    float beforeX = patrolWorld.Drones[0].X;
    for (int i = 0; i < 60; i++) patrolWorld.Step(GameConfig.FixedDeltaTime, Idle);
    float movedDistance = MathF.Abs(patrolWorld.Drones[0].X - beforeX);
    Assert.InRange(movedDistance, GameConfig.TrooperPatrolSpeed - 1f, GameConfig.TrooperPatrolSpeed + 1f);
  }

  [Fact]
  public void BladerChasesWindsUpAndDamagesUnprotectedPlayer()
  {
    var blader = new EnemyDrone(270f, 346f, 60f, 520f, EnemyKind.Blader);
    var world = new GameWorld(CreateFlatArena(blader));

    for (int i = 0; i < 6; i++) world.Step(GameConfig.FixedDeltaTime, Idle);
    int startHp = world.Player.Health;
    float chaseStartX = blader.X;

    bool enteredWindup = false;
    bool struckPlayer = false;
    for (int i = 0; i < 160; i++)
    {
      world.Step(GameConfig.FixedDeltaTime, Idle);
      if (blader.IsWindingUpMelee)
      {
        enteredWindup = true;
        Assert.True(blader.X < chaseStartX);
      }
      if (world.FrameEvents.Contains(GameEventType.EnemyMeleeStrike))
      {
        struckPlayer = true;
      }
      if (world.Player.Health < startHp)
      {
        break;
      }
    }

    Assert.True(enteredWindup);
    Assert.True(struckPlayer);
    Assert.Equal(startHp - 1, world.Player.Health);
  }

  [Fact]
  public void PlayerSlashClashesWithActiveBladerStrikeForParryAndStun()
  {
    var blader = new EnemyDrone(152f, 346f, 60f, 400f, EnemyKind.Blader);
    var world = new GameWorld(CreateFlatArena(blader));
    int startHp = world.Player.Health;

    // Wait for wind-up to begin, then advance until the final pre-strike tick
    for (int i = 0; i < 60 && !blader.IsWindingUpMelee; i++)
    {
      world.Step(GameConfig.FixedDeltaTime, Idle);
    }
    Assert.True(blader.IsWindingUpMelee);

    while (blader.IsWindingUpMelee && blader.MeleeWindupTimer > GameConfig.FixedDeltaTime)
    {
      world.Step(GameConfig.FixedDeltaTime, Idle);
    }

    // Slashing right as Blader releases strike triggers a sword clash parry instead of damage
    world.Step(GameConfig.FixedDeltaTime, Idle with { MoveX = 1f, AttackPressed = true });

    Assert.Contains(GameEventType.Parry, world.FrameEvents);
    Assert.Equal(1, world.Parries);
    Assert.True(world.Score >= 200);
    Assert.True(blader.Alive);
    Assert.True(blader.StunTimer > 1.0f);
    Assert.False(blader.IsMeleeStriking);
    Assert.Equal(startHp, world.Player.Health);
    Assert.Equal(EnemyAnimState.Idle, EnemyAnimator.Evaluate(blader, 0.25f).State);
  }

  [Fact]
  public void EnemyAnimatorEvaluatesBladerCombatStates()
  {
    var blader = new EnemyDrone(300f, 346f, 200f, 400f, EnemyKind.Blader);
    Assert.Equal(EnemyAnimState.Walk, EnemyAnimator.Evaluate(blader, 0.16f).State);

    blader.MeleeWindupTimer = 0.25f;
    Assert.Equal(EnemyAnimState.Windup, EnemyAnimator.Evaluate(blader, 0.16f).State);

    blader.MeleeWindupTimer = 0f;
    blader.MeleeStrikeTimer = 0.10f;
    Assert.Equal(EnemyAnimState.Slash, EnemyAnimator.Evaluate(blader, 0.16f).State);
  }

  [Fact]
  public void Sector01HasExtendedLengthAndRichEnemyVariety()
  {
    var sector = SectorFactory.CreateSector01();
    float maxRight = sector.Platforms.Max(p => p.X + p.Width);
    var extractionPad = sector.Platforms.Single(p => p.Kind == PlatformKind.ExtractionPad);

    Assert.True(maxRight >= 3300f);
    Assert.True(extractionPad.Y <= -200f);
    Assert.True(extractionPad.X >= 3000f);
    Assert.True(extractionPad.Height <= 48f);

    // Ensure right-side East switchback cannot wall-jump directly onto ExtractionPad
    var eastShaft = sector.Platforms.Single(p => p.Kind == PlatformKind.Rooftop && p.X >= 2600f && p.Width < 90f);
    Assert.True(extractionPad.X - (eastShaft.X + eastShaft.Width) >= 220f);
    Assert.True(eastShaft.Y - extractionPad.Y >= 300f);

    // Z-shaped 3-tier switchback: bottom tier (Y>=350), mid reverse tier (0..220), and high tier (Y<=-100)
    Assert.Contains(sector.Platforms, p => p.Y >= 350f);
    Assert.Contains(sector.Platforms, p => p.Y is >= 0f and <= 220f);
    Assert.Contains(sector.Platforms, p => p.Y <= -100f);
    Assert.Contains(sector.Platforms, p => p.Kind == PlatformKind.CargoCrane);
    Assert.Contains(sector.Platforms, p => p.Kind == PlatformKind.SkyCatwalk);
    Assert.True(sector.Drones.Count >= 24);
    Assert.Contains(sector.Drones, d => d.Kind == EnemyKind.Trooper);
    Assert.Contains(sector.Drones, d => d.Kind == EnemyKind.Blader);
    Assert.Contains(sector.Drones, d => d.Kind == EnemyKind.Gunship);

    // Every ground unit patrol span sits cleanly on a supporting platform
    foreach (var d in sector.Drones.Where(e => e.Kind is EnemyKind.Trooper or EnemyKind.Blader))
    {
      float bottom = d.Y + d.Height;
      bool supported = sector.Platforms.Any(p =>
          MathF.Abs(p.Y - bottom) < 1f &&
          d.PatrolMinX >= p.X &&
          d.PatrolMaxX + d.Width <= p.X + p.Width);
      Assert.True(supported, $"Ground enemy at X={d.X}, Y={d.Y} must patrol safely on a platform.");
    }

    // Every Gunship floats cleanly in mid-air across its full patrol span well above any platform
    foreach (var g in sector.Drones.Where(e => e.Kind == EnemyKind.Gunship))
    {
      float gunshipBottom = g.Y + g.Height;
      bool overlapsPlatformFloor = sector.Platforms.Any(p =>
          g.PatrolMaxX + g.Width > p.X &&
          g.PatrolMinX < p.X + p.Width &&
          gunshipBottom > p.Y - 50f &&
          g.Y < p.Y + p.Height);
      Assert.False(overlapsPlatformFloor, $"Gunship at X={g.X}, Y={g.Y} must float in the air.");
    }
  }

  [Fact]
  public void IaijutsuDashSpendsTwoRamDestroysEnemiesAndFallsBackWhenLowRam()
  {
    var enemy = new EnemyDrone(170f, 346f, 170f, 170f, EnemyKind.Trooper);
    var world = new GameWorld(CreateFlatArena(enemy));

    Assert.Equal(8, GameConfig.MaxHealth);
    Assert.Equal(8f, GameConfig.MaxRam);
    Assert.Equal(8, world.Player.Health);
    Assert.Equal(8f, world.Player.Ram);

    for (int i = 0; i < 6; i++) world.Step(GameConfig.FixedDeltaTime, Idle);

    // First dash with >= 2 RAM triggers empowered Iaijutsu katana dash and cuts through enemy
    world.Step(GameConfig.FixedDeltaTime, Idle with { DashPressed = true });
    Assert.True(world.Player.IsDashing);
    Assert.True(world.Player.IsIaijutsuDashing);
    Assert.InRange(world.Player.Ram, 5.9f, 6.1f);
    Assert.Contains(GameEventType.IaijutsuDash, world.FrameEvents);
    Assert.Equal(PlayerAnimState.Slash, PlayerAnimator.Evaluate(world.Player, 0f).State);

    for (int i = 0; i < 10; i++)
    {
      world.Step(GameConfig.FixedDeltaTime, Idle);
    }
    Assert.False(enemy.Alive);

    // Drain RAM below 2 and cooldown completely
    world.Player.Ram = 1.0f;
    world.Player.DashCooldown = 0f;
    var secondEnemy = new EnemyDrone(320f, 346f, 320f, 320f, EnemyKind.Trooper);
    var fallbackWorld = new GameWorld(CreateFlatArena(secondEnemy));
    for (int i = 0; i < 6; i++) fallbackWorld.Step(GameConfig.FixedDeltaTime, Idle);
    fallbackWorld.Player.Ram = 1.0f;

    fallbackWorld.Step(GameConfig.FixedDeltaTime, Idle with { DashPressed = true });
    Assert.True(fallbackWorld.Player.IsDashing);
    Assert.False(fallbackWorld.Player.IsIaijutsuDashing);
    Assert.Contains(GameEventType.Dash, fallbackWorld.FrameEvents);
    Assert.DoesNotContain(GameEventType.IaijutsuDash, fallbackWorld.FrameEvents);
    for (int i = 0; i < 20; i++)
    {
      fallbackWorld.Step(GameConfig.FixedDeltaTime, Idle);
    }
    Assert.True(secondEnemy.Alive);
  }

  [Fact]
  public void IaijutsuDashDoesNotReflectIncomingProjectiles()
  {
    var shooter = new EnemyDrone(360f, 346f, 360f, 360f, EnemyKind.Trooper);
    var world = new GameWorld(CreateFlatArena(shooter));
    for (int i = 0; i < 5; i++) world.Step(GameConfig.FixedDeltaTime, Idle);

    // Wait for Trooper to fire a projectile toward the player
    for (int i = 0; i < 90 && world.Projectiles.Count == 0; i++)
    {
      world.Step(GameConfig.FixedDeltaTime, Idle);
    }
    Assert.NotEmpty(world.Projectiles);

    // Iaijutsu dash through the incoming bullet path must NOT reflect it
    world.Step(GameConfig.FixedDeltaTime, Idle with { DashPressed = true });
    for (int i = 0; i < 12; i++)
    {
      world.Step(GameConfig.FixedDeltaTime, Idle);
    }

    Assert.Equal(0, world.Parries);
    Assert.DoesNotContain(world.Projectiles, p => p.ReflectedByPlayer);
  }

  [Fact]
  public void EnemyHealthPoolsMakeBladersTankierThanRangedUnits()
  {
    var trooper = new EnemyDrone(160f, 346f, 160f, 160f, EnemyKind.Trooper);
    var gunship = new EnemyDrone(500f, 220f, 500f, 500f, EnemyKind.Gunship);
    var blader = new EnemyDrone(190f, 346f, 190f, 190f, EnemyKind.Blader);

    Assert.Equal(GameConfig.TrooperMaxHealth, trooper.MaxHealth);
    Assert.Equal(GameConfig.GunshipMaxHealth, gunship.MaxHealth);
    Assert.Equal(GameConfig.BladerMaxHealth, blader.MaxHealth);
    Assert.True(blader.MaxHealth > trooper.MaxHealth);
    Assert.True(blader.MaxHealth > gunship.MaxHealth);

    // One normal katana swing deals 1 damage once per swing (Trooper survives 1st hit, Blader needs 4 hits)
    var world = new GameWorld(CreateFlatArena(trooper));
    for (int i = 0; i < 6; i++) world.Step(GameConfig.FixedDeltaTime, Idle);
    world.Step(GameConfig.FixedDeltaTime, Idle with { MoveX = 1f, AttackPressed = true });
    for (int i = 0; i < 14; i++) world.Step(GameConfig.FixedDeltaTime, Idle);
    Assert.True(trooper.Alive);
    Assert.Equal(GameConfig.TrooperMaxHealth - 1, trooper.Health);

    // Second swing finishes the Trooper
    while (world.Player.SlashCooldown > 0f) world.Step(GameConfig.FixedDeltaTime, Idle);
    world.Step(GameConfig.FixedDeltaTime, Idle with { AttackPressed = true });
    for (int i = 0; i < 6; i++) world.Step(GameConfig.FixedDeltaTime, Idle);
    Assert.False(trooper.Alive);
  }

  [Fact]
  public void NeuralHeatBurnsHpAtZeroRamToBoostSpeedAndAttackPower()
  {
    var blader = new EnemyDrone(162f, 346f, 162f, 162f, EnemyKind.Blader);
    var world = new GameWorld(CreateFlatArena(blader));
    for (int i = 0; i < 6; i++) world.Step(GameConfig.FixedDeltaTime, Idle);

    // Drain RAM to 0 while holding E (BreachHeld) -> sacrifices 1 HP to trigger Neural Heat
    world.Player.Ram = 0.02f;
    world.Step(GameConfig.FixedDeltaTime, Idle with { BreachHeld = true });

    Assert.Equal(GameConfig.MaxHealth - 1, world.Player.Health);
    Assert.True(world.Player.IsNeuralHeatActive);
    Assert.Equal(1, world.Player.NeuralHeatTier);
    Assert.Equal(1f, world.Player.NeuralHeatIntensity);
    Assert.True(world.Player.EffectiveMoveSpeed > GameConfig.MoveSpeed);
    Assert.True(world.Player.CurrentSlashDamage > GameConfig.BaseSlashDamage);
    Assert.Contains(GameEventType.NeuralHeatSurge, world.FrameEvents);

    // Holding LMB (OverclockHeld) keeps Neural Heat sustained at full intensity while slashing
    world.Step(GameConfig.FixedDeltaTime, Idle with { OverclockHeld = true, AttackPressed = true });
    for (int i = 0; i < 6; i++) world.Step(GameConfig.FixedDeltaTime, Idle with { OverclockHeld = true });
    Assert.True(blader.Alive);
    Assert.Equal(GameConfig.BladerMaxHealth - 2, blader.Health);
    Assert.Equal(1f, world.Player.NeuralHeatIntensity);

    // Releasing both E and LMB causes Neural Heat to dissipate rapidly
    for (int i = 0; i < 30; i++) world.Step(GameConfig.FixedDeltaTime, Idle);
    Assert.False(world.Player.IsNeuralHeatActive);
    Assert.Equal(0f, world.Player.NeuralHeatIntensity);

    // Refuses to self-kill when already at 1 HP
    world.Player.Health = 1;
    world.Player.Ram = 0f;
    world.Player.NeuralHeatDrainCooldown = 0f;
    world.Step(GameConfig.FixedDeltaTime, Idle with { BreachHeld = true });
    Assert.Equal(1, world.Player.Health);
    Assert.Equal(RunStatus.Playing, world.Status);
  }
}
