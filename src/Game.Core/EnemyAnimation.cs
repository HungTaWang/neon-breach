namespace Game.Core;

public enum EnemyAnimState
{
  Idle,
  Walk,
}

/// <summary>Resolved sprite sheet state and frame index for an enemy.</summary>
public readonly record struct EnemyAnimationFrame(EnemyAnimState State, int FrameIndex, int FrameCount);

/// <summary>Deterministic enemy animation state evaluator driven by patrol state and elapsed world time.</summary>
public static class EnemyAnimator
{
  public const int WalkFrameCount = 6;
  public const float WalkFramesPerSecond = 5.5f;

  public static EnemyAnimationFrame Evaluate(EnemyDrone enemy, float animTimeSeconds)
  {
    if (enemy.Kind != EnemyKind.Trooper ||
        !enemy.Alive ||
        enemy.StunTimer > 0f ||
        enemy.PatrolMaxX <= enemy.PatrolMinX)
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
