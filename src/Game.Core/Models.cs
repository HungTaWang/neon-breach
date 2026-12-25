namespace Game.Core;

/// <summary>Snapshot of player input for a single simulation step.</summary>
public readonly record struct InputState(
    float MoveX,
    bool JumpPressed,
    bool DashPressed,
    bool AttackPressed,
    bool BreachHeld,
    bool ShortCircuitPressed,
    bool OverloadPressed,
    bool RestartPressed);

public readonly record struct RectF(float X, float Y, float Width, float Height)
{
  public float Left => X;
  public float Right => X + Width;
  public float Top => Y;
  public float Bottom => Y + Height;
  public float CenterX => X + (Width * 0.5f);
  public float CenterY => Y + (Height * 0.5f);

  public bool Intersects(RectF other) =>
      Left < other.Right &&
      Right > other.Left &&
      Top < other.Bottom &&
      Bottom > other.Top;
}

public enum PlatformKind
{
  Rooftop,
  MagRail,
  ExtractionPad,
}

public sealed record Platform(float X, float Y, float Width, float Height, PlatformKind Kind);

public sealed class NeonSign
{
  public NeonSign(string label, float x, float y, float width, float height, string accentHex)
  {
    Label = label;
    Bounds = new RectF(x, y, width, height);
    AccentHex = accentHex;
  }

  public string Label { get; }
  public RectF Bounds { get; }
  public string AccentHex { get; }
  public bool Overloaded { get; set; }
  public float FlashTimer { get; set; }
}

public enum EnemyKind
{
  Trooper,
  Gunship,
}

public sealed class EnemyDrone
{
  public EnemyDrone(
      float x,
      float y,
      float patrolMinX,
      float patrolMaxX,
      EnemyKind kind = EnemyKind.Gunship)
  {
    X = x;
    Y = y;
    PatrolMinX = patrolMinX;
    PatrolMaxX = patrolMaxX;
    Kind = kind;
    FireCooldown = 1.1f;
  }

  public float X { get; set; }
  public float Y { get; set; }
  public EnemyKind Kind { get; }
  public float Width => Kind == EnemyKind.Trooper ? 34f : 72f;
  public float Height => Kind == EnemyKind.Trooper ? 54f : 36f;
  public float PatrolMinX { get; }
  public float PatrolMaxX { get; }
  public float PatrolDir { get; set; } = -1f;
  public int Facing { get; set; } = -1;
  public float FireCooldown { get; set; }
  public float MuzzleFlashTimer { get; set; }
  public float StunTimer { get; set; }
  public bool Alive { get; set; } = true;

  public RectF Bounds => new(X, Y, Width, Height);
}

public sealed class Projectile
{
  public float X { get; set; }
  public float Y { get; set; }
  public float Vx { get; set; }
  public float Vy { get; set; }
  public bool ReflectedByPlayer { get; set; }
  public bool Active { get; set; } = true;
  public float Lifetime { get; set; } = 3.5f;

  public RectF Bounds => new(X - 6f, Y - 6f, 12f, 12f);
}

public sealed record Afterimage(
    float X,
    float Y,
    float Alpha,
    bool IsDash,
    int Facing,
    bool IsBreach = false,
    int HueIndex = 0,
    PlayerAnimState AnimState = PlayerAnimState.Dash,
    int AnimFrame = 3);

public sealed record SlashArc(float X, float Y, float Width, float Height, int Facing);

public enum GameEventType
{
  Jump,
  Dash,
  Slash,
  Parry,
  EnemyFired,
  EnemyDown,
  QuickhackShortCircuit,
  QuickhackOverload,
  PlayerHit,
  Victory,
}
