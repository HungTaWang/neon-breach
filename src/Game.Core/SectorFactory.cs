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
            // Zone 1: Outer Slums Rooftop Approach (X: 40 .. 1280)
            new(40f, 500f, 440f, 260f, PlatformKind.Rooftop),
            new(540f, 440f, 290f, 320f, PlatformKind.Rooftop),
            new(780f, 280f, 52f, 160f, PlatformKind.Rooftop),
            new(900f, 360f, 380f, 400f, PlatformKind.Rooftop),
            new(1020f, 220f, 190f, 24f, PlatformKind.MagRail),

            // Zone 2: Mag-Rail Expressway & Industrial Chasm (X: 1340 .. 2450)
            new(1340f, 420f, 420f, 26f, PlatformKind.MagRail),
            new(1820f, 330f, 310f, 430f, PlatformKind.Rooftop),
            new(2190f, 450f, 260f, 310f, PlatformKind.Rooftop),
            new(2160f, 250f, 240f, 22f, PlatformKind.MagRail),

            // Zone 3: Mid-City Corporate Atrium & Wall-Jump Shaft (X: 2520 .. 4140)
            new(2520f, 390f, 520f, 370f, PlatformKind.Rooftop),
            new(2980f, 210f, 56f, 180f, PlatformKind.Rooftop),
            new(3110f, 260f, 260f, 24f, PlatformKind.MagRail),
            new(3440f, 410f, 340f, 350f, PlatformKind.Rooftop),
            new(3850f, 320f, 290f, 440f, PlatformKind.Rooftop),
            new(3760f, 195f, 210f, 22f, PlatformKind.MagRail),

            // Zone 4: Apex Helipad Gauntlet & Extraction (X: 4210 .. 5470)
            new(4210f, 390f, 250f, 26f, PlatformKind.MagRail),
            new(4520f, 440f, 500f, 320f, PlatformKind.Rooftop),
            new(4720f, 275f, 220f, 22f, PlatformKind.MagRail),
            new(5090f, 360f, 380f, 400f, PlatformKind.ExtractionPad),
        };

    // Rooftop AC/transformer targets for [2] OVERLOAD EMP across all 4 zones
    var signs = new List<NeonSign>
        {
            new("AC-01", 74f, 476f, 44f, 24f, "#00f5d4"),
            new("AC-02", 574f, 416f, 44f, 24f, "#00f5d4"),
            new("AC-03", 934f, 336f, 44f, 24f, "#00f5d4"),
            new("AC-04", 1854f, 306f, 44f, 24f, "#00f5d4"),
            new("AC-05", 2554f, 366f, 44f, 24f, "#00f5d4"),
            new("AC-06", 3474f, 386f, 44f, 24f, "#00f5d4"),
            new("AC-07", 4554f, 416f, 44f, 24f, "#00f5d4"),
        };

    // Mix rifle Troopers, close-quarters Bladers on rooftops, and VTOL Gunships overhead
    var drones = new List<EnemyDrone>
        {
            // Zone 1
            new(620f, 386f, 560f, 730f, EnemyKind.Trooper),
            new(1040f, 306f, 920f, 1220f, EnemyKind.Blader),
            // Zone 2
            new(1480f, 315f, 1360f, 1680f, EnemyKind.Gunship),
            new(1950f, 276f, 1840f, 2070f, EnemyKind.Blader),
            new(2310f, 396f, 2210f, 2390f, EnemyKind.Trooper),
            new(2240f, 165f, 2100f, 2420f, EnemyKind.Gunship),
            // Zone 3
            new(2660f, 336f, 2540f, 2820f, EnemyKind.Blader),
            new(2890f, 336f, 2810f, 2945f, EnemyKind.Trooper),
            new(2780f, 210f, 2580f, 2990f, EnemyKind.Gunship),
            new(3220f, 155f, 3080f, 3420f, EnemyKind.Gunship),
            new(3580f, 356f, 3460f, 3720f, EnemyKind.Blader),
            new(3980f, 266f, 3870f, 4085f, EnemyKind.Trooper),
            // Zone 4
            new(4630f, 386f, 4540f, 4790f, EnemyKind.Blader),
            new(4890f, 386f, 4800f, 4960f, EnemyKind.Trooper),
            new(4750f, 225f, 4550f, 4980f, EnemyKind.Gunship),
            new(5170f, 306f, 5110f, 5290f, EnemyKind.Blader),
            new(5260f, 190f, 5080f, 5390f, EnemyKind.Gunship),
        };

    return new SectorLayout(
        SpawnX: 110f,
        SpawnY: 452f,
        PitDeathY: 880f,
        Platforms: platforms,
        Signs: signs,
        Drones: drones);
  }
}
