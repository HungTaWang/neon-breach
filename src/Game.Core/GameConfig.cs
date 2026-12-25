namespace Game.Core;

/// <summary>Tunable simulation constants for Neon Breach.</summary>
public static class GameConfig
{
  public const float FixedDeltaTime = 1f / 60f;

  // Player dimensions & movement
  public const float PlayerWidth = 28f;
  public const float PlayerHeight = 48f;
  public const float MoveSpeed = 370f;
  public const float GroundAcceleration = 2800f;
  public const float AirAcceleration = 1900f;
  public const float Gravity = 1720f;
  public const float MaxFallSpeed = 920f;
  public const float WallSlideMaxSpeed = 180f;
  public const float JumpVelocity = -640f;
  public const float WallJumpHorizontalSpeed = 410f;
  public const float CoyoteDuration = 0.10f;
  public const float JumpBufferDuration = 0.12f;

  // Dash & Iaijutsu
  public const float DashSpeed = 860f;
  public const float DashDuration = 0.16f;
  public const float DashCooldown = 0.55f;
  public const int DashIaijutsuCost = 2;

  // Combat & Parry
  public const float SlashDuration = 0.16f;
  public const float SlashCooldown = 0.24f;
  public const float SlashRangeX = 98f;
  public const float SlashRangeY = 76f;
  public const float HitStopDuration = 0.055f;

  // Vitals, Breach Time & Quickhacks
  public const int MaxHealth = 5;
  public const float BreachTimeScale = 0.20f;
  public const float MaxRam = 5f;
  public const float RamRegenPerSecond = 1.45f;
  public const float BreachDrainPerSecond = 1.6f;
  public const int ShortCircuitCost = 2;
  public const int OverloadCost = 3;
  public const float HackRange = 460f;
  public const float OverloadExplosionRadius = 210f;

  // Neural Heat & Damage Scaling
  public const float NeuralHeatDecayPerSecond = 2.6f;
  public const float NeuralHeatPulseInterval = 1.50f;
  public const int MaxNeuralHeatTier = 3;
  public const int BaseSlashDamage = 1;
  public const int IaijutsuBaseDamage = 2;
  public const int TrooperMaxHealth = 2;
  public const int GunshipMaxHealth = 2;
  public const int BladerMaxHealth = 4;

  // Enemies
  public const float TrooperPatrolSpeed = 38f;
  public const float GunshipPatrolSpeed = 58f;
  public const float BladerPatrolSpeed = 48f;
  public const float BladerChaseSpeed = 128f;
  public const float BladerDetectRangeX = 340f;
  public const float BladerAttackTriggerRangeX = 82f;
  public const float BladerWindupDuration = 0.42f;
  public const float BladerStrikeDuration = 0.14f;
  public const float BladerAttackCooldown = 1.15f;
  public const float BladerStrikeRangeX = 76f;
  public const float BladerStrikeRangeY = 56f;
}
