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
            // Zone 1: Outer Slums Rooftop Approach (Y: 500 -> 340)
            new(40f, 500f, 440f, 260f, PlatformKind.Rooftop),
            new(540f, 430f, 290f, 320f, PlatformKind.Rooftop),
            new(780f, 270f, 52f, 160f, PlatformKind.Rooftop),
            new(900f, 340f, 400f, 420f, PlatformKind.Rooftop),
            new(1030f, 200f, 190f, 24f, PlatformKind.MagRail),

            // Zone 2: Industrial Tower Cranes & Chasm Crossing (Y: 340 -> 220)
            new(1380f, 300f, 210f, 22f, PlatformKind.CargoCrane),
            new(1680f, 220f, 220f, 22f, PlatformKind.CargoCrane),
            new(1990f, 310f, 360f, 460f, PlatformKind.Rooftop),
            new(2040f, 170f, 190f, 20f, PlatformKind.SkyCatwalk),

            // Zone 3: Mid-City Corporate Atrium & Skybridges (Y: 225 -> 10)
            new(2430f, 225f, 250f, 24f, PlatformKind.MagRail),
            new(2760f, 170f, 520f, 540f, PlatformKind.Rooftop),
            new(2890f, 40f, 230f, 20f, PlatformKind.SkyCatwalk),
            new(3230f, 10f, 56f, 160f, PlatformKind.Rooftop),

            // Zone 4: High-Altitude Cranes & Suspended Walkways (Y: 160 -> 25)
            new(3370f, 95f, 240f, 22f, PlatformKind.CargoCrane),
            new(3690f, 160f, 360f, 560f, PlatformKind.Rooftop),
            new(4130f, 90f, 240f, 22f, PlatformKind.SkyCatwalk),
            new(4450f, 25f, 220f, 22f, PlatformKind.MagRail),

            // Zone 5: Apex Fortress Garrison & Upper-Right Extraction (Y: 80 -> -60)
            new(4750f, 80f, 520f, 620f, PlatformKind.Rooftop),
            new(4880f, -45f, 210f, 20f, PlatformKind.SkyCatwalk),
            new(5340f, 5f, 210f, 22f, PlatformKind.CargoCrane),
            new(5620f, -60f, 400f, 740f, PlatformKind.ExtractionPad),
        };

    // Rooftop AC/transformer targets for [2] OVERLOAD EMP across all 5 ascending zones
    var signs = new List<NeonSign>
        {
            new("AC-01", 74f, 476f, 44f, 24f, "#00f5d4"),
            new("AC-02", 574f, 406f, 44f, 24f, "#00f5d4"),
            new("AC-03", 934f, 316f, 44f, 24f, "#00f5d4"),
            new("AC-04", 2024f, 286f, 44f, 24f, "#00f5d4"),
            new("AC-05", 2794f, 146f, 44f, 24f, "#00f5d4"),
            new("AC-06", 3724f, 136f, 44f, 24f, "#00f5d4"),
            new("AC-07", 4784f, 56f, 44f, 24f, "#00f5d4"),
            new("AC-08", 5654f, -84f, 44f, 24f, "#00f5d4"),
        };

    // Dense corporate garrison: melee Bladers, Trooper squads, and high-hovering Gunships
    var drones = new List<EnemyDrone>
        {
            // Zone 1
            new(630f, 376f, 560f, 720f, EnemyKind.Trooper),
            new(1050f, 286f, 920f, 1220f, EnemyKind.Blader),
            new(1210f, 286f, 1140f, 1255f, EnemyKind.Trooper),

            // Zone 2
            new(1460f, 110f, 1340f, 1660f, EnemyKind.Gunship),
            new(2100f, 256f, 2010f, 2240f, EnemyKind.Blader),
            new(2250f, 256f, 2190f, 2305f, EnemyKind.Trooper),
            new(2140f, 55f, 1980f, 2330f, EnemyKind.Gunship),

            // Zone 3
            new(2540f, 70f, 2380f, 2720f, EnemyKind.Gunship),
            new(2880f, 116f, 2780f, 3000f, EnemyKind.Blader),
            new(3050f, 116f, 2980f, 3140f, EnemyKind.Trooper),
            new(3170f, 116f, 3080f, 3230f, EnemyKind.Blader),
            new(3010f, -95f, 2780f, 3250f, EnemyKind.Gunship),

            // Zone 4
            new(3460f, -65f, 3320f, 3680f, EnemyKind.Gunship),
            new(3800f, 106f, 3710f, 3940f, EnemyKind.Blader),
            new(3960f, 106f, 3890f, 4005f, EnemyKind.Trooper),
            new(4240f, -75f, 4080f, 4440f, EnemyKind.Gunship),

            // Zone 5
            new(4860f, 26f, 4770f, 4990f, EnemyKind.Blader),
            new(5020f, 26f, 4950f, 5110f, EnemyKind.Trooper),
            new(5140f, 26f, 5040f, 5225f, EnemyKind.Blader),
            new(4960f, -99f, 4895f, 5045f, EnemyKind.Trooper),
            new(4890f, -155f, 4740f, 5060f, EnemyKind.Gunship),
            new(5140f, -140f, 4960f, 5270f, EnemyKind.Gunship),
            new(5710f, -114f, 5635f, 5840f, EnemyKind.Blader),
            new(5870f, -114f, 5790f, 5970f, EnemyKind.Trooper),
            new(5810f, -220f, 5620f, 5990f, EnemyKind.Gunship),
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
