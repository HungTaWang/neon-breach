namespace Game.Core;

/// <summary>Mutable player kinematics and combat state.</summary>
public sealed class PlayerState
{
  public float X { get; set; }
  public float Y { get; set; }
  public float Vx { get; set; }
  public float Vy { get; set; }
  public int Facing { get; set; } = 1;

  public bool Grounded { get; set; }
  public int WallContactDir { get; set; } // -1 left wall, +1 right wall, 0 none
  public float CoyoteTimer { get; set; }
  public float JumpBufferTimer { get; set; }
  public int AirJumpsRemaining { get; set; } = 1;

  public float DashTimer { get; set; }
  public float DashCooldown { get; set; }
  public bool IsIaijutsuDashing { get; set; }
  public float DashStartX { get; set; }
  public float DashStartY { get; set; }
  public float InvulnerableTimer { get; set; }

  public float SlashTimer { get; set; }
  public float SlashCooldown { get; set; }
  public int SlashAttackId { get; set; }
  public int IaiDashAttackId { get; set; }

  public bool BreachActive { get; set; }
  public float Ram { get; set; } = GameConfig.MaxRam;
  public int Health { get; set; } = GameConfig.MaxHealth;
  public float NeuralHeatIntensity { get; set; }
  public int NeuralHeatTier { get; set; }
  public float NeuralHeatDrainCooldown { get; set; }

  public bool IsDashing => DashTimer > 0f;
  public bool IsSlashing => SlashTimer > 0f;
  public bool IsInvulnerable => IsDashing || InvulnerableTimer > 0f;
  public bool IsNeuralHeatActive => NeuralHeatIntensity > 0.01f && NeuralHeatTier > 0;
  public float EffectiveMoveSpeed => GameConfig.MoveSpeed * (1f + (IsNeuralHeatActive ? NeuralHeatTier * 0.18f : 0f));
  public int CurrentSlashDamage => GameConfig.BaseSlashDamage + (IsNeuralHeatActive ? NeuralHeatTier : 0);
  public int CurrentIaijutsuDamage => GameConfig.IaijutsuBaseDamage + (IsNeuralHeatActive ? NeuralHeatTier : 0);

  public RectF Bounds => new(X, Y, GameConfig.PlayerWidth, GameConfig.PlayerHeight);

  public RectF? CurrentIaijutsuBounds => IsDashing && IsIaijutsuDashing
      ? new RectF(
          Facing > 0 ? X - 6f : X - 36f,
          Y - 6f,
          GameConfig.PlayerWidth + 42f,
          GameConfig.PlayerHeight + 12f)
      : null;

  public SlashArc? CurrentSlashArc => IsSlashing
      ? new SlashArc(
          Facing > 0 ? X + (GameConfig.PlayerWidth * 0.45f) : X - GameConfig.SlashRangeX + (GameConfig.PlayerWidth * 0.55f),
          Y - 4f,
          GameConfig.SlashRangeX,
          GameConfig.SlashRangeY,
          Facing)
      : null;
}
