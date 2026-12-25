namespace Game.Core;

public enum PlayerAnimState
{
  Idle,
  Run,
  Jump,
  Fall,
  WallSlide,
  Dash,
  Slash,
}

/// <summary>Resolved sprite sheet state and frame index for the current simulation step.</summary>
public readonly record struct PlayerAnimationFrame(PlayerAnimState State, int FrameIndex, int FrameCount);

/// <summary>Deterministic animation state evaluator driven purely by PlayerState and elapsed animation time.</summary>
public static class PlayerAnimator
{
  public const int RunFrameCount = 6;
  public const int SlashFrameCount = 4;
  public const float RunFramesPerSecond = 13.5f;

  public static PlayerAnimationFrame Evaluate(PlayerState player, float animTimeSeconds)
  {
    if (player.IsSlashing)
    {
      float progress = 1f - Math.Clamp(player.SlashTimer / GameConfig.SlashDuration, 0f, 1f);
      int frame = Math.Clamp((int)(progress * SlashFrameCount), 0, SlashFrameCount - 1);
      return new PlayerAnimationFrame(PlayerAnimState.Slash, frame, SlashFrameCount);
    }

    if (player.IsDashing)
    {
      return player.IsIaijutsuDashing
          ? new PlayerAnimationFrame(PlayerAnimState.Slash, 1, SlashFrameCount)
          : new PlayerAnimationFrame(PlayerAnimState.Dash, 3, RunFrameCount);
    }

    if (!player.Grounded && player.WallContactDir != 0)
    {
      return new PlayerAnimationFrame(PlayerAnimState.WallSlide, 0, 1);
    }

    if (!player.Grounded)
    {
      return player.Vy < 0f
          ? new PlayerAnimationFrame(PlayerAnimState.Jump, 3, RunFrameCount)
          : new PlayerAnimationFrame(PlayerAnimState.Fall, 4, RunFrameCount);
    }

    if (MathF.Abs(player.Vx) > 28f)
    {
      float speedRatio = Math.Clamp(MathF.Abs(player.Vx) / GameConfig.MoveSpeed, 0.5f, 1.35f);
      int frame = Math.Abs((int)(animTimeSeconds * RunFramesPerSecond * speedRatio)) % RunFrameCount;
      return new PlayerAnimationFrame(PlayerAnimState.Run, frame, RunFrameCount);
    }

    return new PlayerAnimationFrame(PlayerAnimState.Idle, 0, 1);
  }
}
