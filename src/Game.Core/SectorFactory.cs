namespace Game.Core;

/// <summary>Defines the initial Sector 01 rooftop-to-magrail layout.</summary>
public sealed record SectorLayout(
    float SpawnX,
    float SpawnY,
    float PitDeathY,
    IReadOnlyList<Platform> Platforms,
    IReadOnlyList<NeonSign> Signs,
    IReadOnlyList<EnemyDrone> Drones);

public static class SectorFactory
{
  public static SectorLayout CreateSector01()
  {
    var platforms = new List<Platform>
        {
            // Starting rooftop ledge (inspired by concept art vantage point)
            new(40f, 500f, 440f, 220f, PlatformKind.Rooftop),
            // Mid rooftop step-up + wall-jump tower
            new(540f, 440f, 280f, 280f, PlatformKind.Rooftop),
            new(770f, 280f, 50f, 160f, PlatformKind.Rooftop),
            // Rose Bar neon bridge & upper catwalk
            new(900f, 360f, 360f, 360f, PlatformKind.Rooftop),
            new(1020f, 220f, 180f, 22f, PlatformKind.MagRail),
            // Crimson elevated Mag-Rail expressway stretch
            new(1340f, 420f, 460f, 24f, PlatformKind.MagRail),
            new(1880f, 340f, 340f, 24f, PlatformKind.MagRail),
            // BAX VISION relay deck
            new(2300f, 430f, 480f, 290f, PlatformKind.Rooftop),
            new(2520f, 280f, 200f, 22f, PlatformKind.MagRail),
            // Final extraction rooftop pad
            new(2880f, 370f, 320f, 350f, PlatformKind.ExtractionPad),
        };

    var signs = new List<NeonSign>
        {
            new("Rose Bar", 580f, 345f, 145f, 46f, "#ff2a6d"),
            new("SKETCH BOOK", 1045f, 130f, 165f, 46f, "#ff2a6d"),
            new("HOTEL", 1500f, 305f, 120f, 44f, "#00f5d4"),
            new("BAX VISION", 2480f, 190f, 175f, 48f, "#38bdf8"),
        };

    var drones = new List<EnemyDrone>
        {
            new(620f, 370f, 560f, 720f),
            new(1060f, 295f, 920f, 1210f),
            new(1520f, 345f, 1380f, 1740f),
            new(2010f, 265f, 1900f, 2170f),
            new(2440f, 355f, 2320f, 2720f),
        };

    return new SectorLayout(
        SpawnX: 110f,
        SpawnY: 452f,
        PitDeathY: 840f,
        Platforms: platforms,
        Signs: signs,
        Drones: drones);
  }
}
