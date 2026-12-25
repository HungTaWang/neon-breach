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
            // TIER 1 (Bottom Level, Left -> Right: X 40 .. 2774, Y 500 -> 110)
            new(40f, 500f, 420f, 360f, PlatformKind.Rooftop),
            new(530f, 440f, 310f, 420f, PlatformKind.Rooftop),
            new(920f, 390f, 360f, 470f, PlatformKind.Rooftop),
            new(1360f, 450f, 340f, 410f, PlatformKind.Rooftop),
            new(1780f, 400f, 320f, 460f, PlatformKind.Rooftop),
            new(2180f, 425f, 400f, 435f, PlatformKind.Rooftop),
            new(2600f, 300f, 170f, 22f, PlatformKind.CargoCrane),
            new(2720f, 110f, 54f, 190f, PlatformKind.Rooftop), // East switchback wall-jump shaft

            // TIER 2 (Mid Level, Right -> Left switchback: X 2640 -> 440, Y 165 -> 35)
            new(2320f, 165f, 320f, 24f, PlatformKind.MagRail),
            new(1960f, 120f, 280f, 22f, PlatformKind.SkyCatwalk),
            new(1580f, 160f, 290f, 22f, PlatformKind.CargoCrane),
            new(1190f, 115f, 300f, 24f, PlatformKind.MagRail),
            new(820f, 75f, 280f, 22f, PlatformKind.SkyCatwalk),
            new(440f, 35f, 290f, 24f, PlatformKind.CargoCrane),

            // TIER 3 (West Ascent + Top Level, Left -> Right to Upper-Right Summit: X 120 .. 3220, Y -55 -> -250)
            new(200f, -55f, 170f, 22f, PlatformKind.CargoCrane),
            new(120f, -230f, 54f, 175f, PlatformKind.Rooftop), // West switchback wall-jump shaft
            new(350f, -145f, 340f, 24f, PlatformKind.SkyCatwalk),
            new(780f, -180f, 270f, 22f, PlatformKind.CargoCrane),
            new(1140f, -145f, 360f, 24f, PlatformKind.MagRail),
            new(1590f, -195f, 280f, 22f, PlatformKind.SkyCatwalk),
            new(1960f, -165f, 380f, 24f, PlatformKind.CargoCrane),
            new(2430f, -210f, 270f, 22f, PlatformKind.SkyCatwalk),
            new(2770f, -225f, 200f, 22f, PlatformKind.CargoCrane),
            // Cantilevered upper-right summit helipad (thin 36px deck prevents climbing from Tier 1)
            new(3040f, -250f, 420f, 36f, PlatformKind.ExtractionPad),
        };

    // Rooftop & Skybridge AC/transformer EMP nodes distributed across all 3 Z-tiers
    var signs = new List<NeonSign>
        {
            new("AC-01", 74f, 476f, 44f, 24f, "#00f5d4"),
            new("AC-02", 954f, 366f, 44f, 24f, "#00f5d4"),
            new("AC-03", 1814f, 376f, 44f, 24f, "#00f5d4"),
            new("AC-04", 2214f, 401f, 44f, 24f, "#00f5d4"),
            new("AC-05", 2000f, 96f, 44f, 24f, "#00f5d4"),
            new("AC-06", 1230f, 91f, 44f, 24f, "#00f5d4"),
            new("AC-07", 1180f, -169f, 44f, 24f, "#00f5d4"),
            new("AC-08", 2000f, -189f, 44f, 24f, "#00f5d4"),
            new("AC-09", 3074f, -274f, 44f, 24f, "#00f5d4"),
        };

    // Dense 3-tier corporate garrison: melee Bladers, Trooper squads, and hovering Gunships
    var drones = new List<EnemyDrone>
        {
            // Tier 1 (Left -> Right)
            new(640f, 386f, 550f, 760f, EnemyKind.Trooper),
            new(1040f, 336f, 940f, 1210f, EnemyKind.Blader),
            new(1080f, 255f, 940f, 1240f, EnemyKind.Gunship),
            new(1520f, 396f, 1380f, 1630f, EnemyKind.Trooper),
            new(1910f, 346f, 1800f, 2030f, EnemyKind.Blader),
            new(1900f, 255f, 1790f, 2080f, EnemyKind.Gunship),
            new(2290f, 371f, 2200f, 2430f, EnemyKind.Blader),
            new(2460f, 371f, 2390f, 2520f, EnemyKind.Trooper),

            // Tier 2 (Right -> Left switchback)
            new(2430f, 111f, 2340f, 2580f, EnemyKind.Blader),
            new(2060f, 66f, 1980f, 2180f, EnemyKind.Trooper),
            new(2070f, -10f, 1950f, 2230f, EnemyKind.Gunship),
            new(1700f, 106f, 1600f, 1810f, EnemyKind.Blader),
            new(1280f, 61f, 1210f, 1410f, EnemyKind.Trooper),
            new(1310f, -15f, 1180f, 1470f, EnemyKind.Gunship),
            new(930f, 21f, 840f, 1040f, EnemyKind.Blader),
            new(540f, -19f, 460f, 670f, EnemyKind.Trooper),

            // Tier 3 (Left -> Right to Upper-Right Extraction)
            new(490f, -199f, 370f, 630f, EnemyKind.Blader),
            new(880f, -234f, 800f, 990f, EnemyKind.Trooper),
            new(870f, -310f, 760f, 1030f, EnemyKind.Gunship),
            new(1250f, -199f, 1160f, 1380f, EnemyKind.Blader),
            new(1390f, -199f, 1330f, 1440f, EnemyKind.Trooper),
            new(1690f, -325f, 1560f, 1850f, EnemyKind.Gunship),
            new(2090f, -219f, 1980f, 2220f, EnemyKind.Blader),
            new(2240f, -219f, 2170f, 2285f, EnemyKind.Trooper),
            new(2110f, -305f, 1950f, 2320f, EnemyKind.Gunship),
            new(2530f, -264f, 2445f, 2640f, EnemyKind.Blader),
            new(2810f, -345f, 2720f, 2990f, EnemyKind.Gunship),
            new(3130f, -304f, 3055f, 3260f, EnemyKind.Blader),
            new(3300f, -304f, 3220f, 3390f, EnemyKind.Trooper),
            new(3230f, -390f, 3040f, 3430f, EnemyKind.Gunship),
        };

    return new SectorLayout(
        SpawnX: 100f,
        SpawnY: 452f,
        PitDeathY: 860f,
        Platforms: platforms,
        Signs: signs,
        Drones: drones);
  }
}
