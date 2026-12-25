namespace Game.Core;

public enum EnemyAnimState
{
  Idle,
  Walk,
  Windup,
  Slash,
}

/// <summary>Resolved sprite sheet state and frame index for an enemy.</summary>
public readonly record struct EnemyAnimationFrame(EnemyAnimState State, int FrameIndex, int FrameCount);

/// <summary>Deterministic enemy animation state evaluator driven by patrol/combat state and elapsed world time.</summary>
public static class EnemyAnimator
{
  public const int WalkFrameCount = 6;
  public const float WalkFramesPerSecond = 5.5f;

  public static EnemyAnimationFrame Evaluate(EnemyDrone enemy, float animTimeSeconds)
  {
    if (!enemy.Alive || enemy.Kind == EnemyKind.Gunship)
    {
      return new EnemyAnimationFrame(EnemyAnimState.Idle, 0, 1);
    }

    if (enemy.Kind == EnemyKind.Blader)
    {
      if (enemy.IsMeleeStriking)
      {
        return new EnemyAnimationFrame(EnemyAnimState.Slash, 0, 1);
      }

      if (enemy.IsWindingUpMelee)
      {
        return new EnemyAnimationFrame(EnemyAnimState.Windup, 0, 1);
      }
    }

    if (enemy.StunTimer > 0f || enemy.PatrolMaxX <= enemy.PatrolMinX)
    {
      return new EnemyAnimationFrame(EnemyAnimState.Idle, 0, 1);
    }

    float phase = MathF.Max(0f, enemy.PatrolMinX * 0.01f);
    int rawFrame = Math.Abs((int)((animTimeSeconds * WalkFramesPerSecond) + phase)) % WalkFrameCount;
    int frame = (enemy.PatrolDir * enemy.Facing) < 0f
        ? (WalkFrameCount - 1) - rawFrame
        : rawFrame;

    return new EnemyAnimationFrame(EnemyAnimState.Walk, frame, WalkFrameCount);
  }
}
