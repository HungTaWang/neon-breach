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
            new(40f, 500f, 440f, 240f, PlatformKind.Rooftop),
            // Mid rooftop step-up + wall-jump tower
            new(540f, 440f, 290f, 300f, PlatformKind.Rooftop),
            new(780f, 280f, 52f, 160f, PlatformKind.Rooftop),
            // Rose Bar neon bridge & upper catwalk
            new(900f, 360f, 380f, 380f, PlatformKind.Rooftop),
            new(1020f, 220f, 190f, 24f, PlatformKind.MagRail),
            // Crimson elevated Mag-Rail expressway stretch
            new(1340f, 420f, 480f, 26f, PlatformKind.MagRail),
            new(1880f, 340f, 360f, 26f, PlatformKind.MagRail),
            // BAX VISION relay deck
            new(2300f, 430f, 500f, 310f, PlatformKind.Rooftop),
            new(2520f, 280f, 210f, 24f, PlatformKind.MagRail),
            // Final extraction rooftop pad
            new(2880f, 370f, 340f, 370f, PlatformKind.ExtractionPad),
        };

    // Flush facade-mounted EMP relay transformers on skyscrapers (replacing floating signs)
    var signs = new List<NeonSign>
        {
            new("PWR-01", 605f, 488f, 92f, 34f, "#ff2a6d"),
            new("CYB-02", 1035f, 408f, 96f, 34f, "#00f5d4"),
            new("NET-03", 220f, 540f, 96f, 34f, "#38bdf8"),
            new("BAX-04", 2480f, 478f, 96f, 34f, "#ff2a6d"),
        };

    // Mix grounded Corporate Troopers on rooftops with hovering VTOL Gunships overhead
    var drones = new List<EnemyDrone>
        {
            new(620f, 386f, 560f, 730f, EnemyKind.Trooper),
            new(1040f, 306f, 920f, 1220f, EnemyKind.Trooper),
            new(1480f, 325f, 1360f, 1730f, EnemyKind.Gunship),
            new(1990f, 245f, 1890f, 2160f, EnemyKind.Gunship),
            new(2440f, 376f, 2320f, 2720f, EnemyKind.Trooper),
            new(2600f, 195f, 2420f, 2740f, EnemyKind.Gunship),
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
