using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Linq;
using Server;
using Server.Commands;
using Server.Items;
using Server.Mobiles;
using Server.Regions;

namespace Server.Custom
{
    public class NamedRuneSpot
    {
        public string Title { get; }
        public Point3D Location { get; }
        public Map Map { get; }
        public int Hue { get; }

        public NamedRuneSpot(string title, int x, int y, int z, Map map, int hue)
        {
            Title = title;
            Location = new Point3D(x, y, z);
            Map = map;
            Hue = hue;
        }
    }

    public static class RandomMarkedRuneSystem
    {
	    private static readonly string XmlPath = Path.Combine(Core.BaseDirectory, "Data", "Custom", "CustomRuneSpots.xml");

        public static List<NamedRuneSpot> FixedSpots { get; private set; } = new List<NamedRuneSpot>();
        public static List<NamedRuneSpot> DungeonDeepPoints { get; private set; } = new List<NamedRuneSpot>();

        public static void Configure()
        {
            CommandSystem.Register("ReloadRuneSpots", AccessLevel.Administrator, e =>
            {
                LoadSpotsFromXml();
                e.Mobile.SendMessage(0x35, $"[RandomRunes] Загружено точек: {FixedSpots.Count} фиксированных, {DungeonDeepPoints.Count} глубинных.");
            });
        }

        public static void Initialize()
        {
            LoadSpotsFromXml();
            EventSink.CreatureDeath += OnCreatureDeath;

            CommandSystem.Register("GiveRandomRunes", AccessLevel.GameMaster, e =>
            {
                for (int i = 0; i < 5; i++)
                {
                    e.Mobile.AddToBackpack(CreateRandomMarkedRune());
                }
                e.Mobile.SendMessage(0x44, "5 случайных размеченных рун добавлены в ваш рюкзак.");
            });
        }

        public static void LoadSpotsFromXml()
        {
            FixedSpots.Clear();
            DungeonDeepPoints.Clear();

            if (!File.Exists(XmlPath))
            {
                Console.WriteLine($"[RandomRunes] Файл {XmlPath} не найден! Загружаются резервные точки.");
                LoadFallbackSpots();
                return;
            }

            try
            {
                XDocument doc = XDocument.Load(XmlPath);
                if (doc.Root == null)
                    return;

                XElement fixedSection = doc.Root.Element("FixedSpots");
                if (fixedSection != null)
                {
                    foreach (XElement el in fixedSection.Elements("Spot"))
                    {
                        var spot = ParseSpotElement(el);
                        if (spot != null)
                            FixedSpots.Add(spot);
                    }
                }

                XElement deepSection = doc.Root.Element("DungeonDeepPoints");
                if (deepSection != null)
                {
                    foreach (XElement el in deepSection.Elements("Spot"))
                    {
                        var spot = ParseSpotElement(el);
                        if (spot != null)
                            DungeonDeepPoints.Add(spot);
                    }
                }

                if (FixedSpots.Count == 0 && DungeonDeepPoints.Count == 0)
                    LoadFallbackSpots();

                Console.WriteLine($"[RandomRunes] Загружено из XML: {FixedSpots.Count} фиксированных и {DungeonDeepPoints.Count} глубинных точек.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RandomRunes] Ошибка чтения CustomRuneSpots.xml: {ex.Message}");
                LoadFallbackSpots();
            }
        }

        private static NamedRuneSpot ParseSpotElement(XElement el)
        {
            string title = (string)el.Attribute("title") ?? "Загадочная руна";
            int x = (int?)el.Attribute("x") ?? 0;
            int y = (int?)el.Attribute("y") ?? 0;
            int z = (int?)el.Attribute("z") ?? 0;
            string mapName = (string)el.Attribute("map") ?? "Trammel";
            string hueStr = (string)el.Attribute("hue") ?? "0";

            Map map = Map.Parse(mapName);
            if (map == null || map == Map.Internal)
                map = Map.Trammel;

            int hue = ParseHue(hueStr);

            return new NamedRuneSpot(title, x, y, z, map, hue);
        }

        private static int ParseHue(string hueStr)
        {
            if (string.IsNullOrWhiteSpace(hueStr))
                return 0;

            hueStr = hueStr.Trim();
            if (hueStr.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(hueStr.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int hexVal))
                    return hexVal;
            }
            else if (int.TryParse(hueStr, out int decVal))
            {
                return decVal;
            }

            return 0;
        }

        private static void LoadFallbackSpots()
        {
            FixedSpots.Add(new NamedRuneSpot("Руна: Торговый квартал Британии", 1434, 1699, 0, Map.Trammel, 0x59B));
            DungeonDeepPoints.Add(new NamedRuneSpot("Глубины Despise", 5550, 820, 0, Map.Trammel, 0x490));
        }

        private static void OnCreatureDeath(CreatureDeathEventArgs e)
        {
            BaseCreature bc = e.Creature as BaseCreature;
            Container corpse = e.Corpse;

            if (bc == null || corpse == null || bc.Controlled || bc.Summoned)
                return;

            double chance = 0.0;

            if (bc is BaseChampion || bc is BasePeerless || bc.Fame >= 24000)
                chance = 0.25;
            else if (bc.Fame >= 15000)
                chance = 0.08;
            else if (bc.Fame >= 7000)
                chance = 0.025;

            if (bc.IsParagon)
                chance += 0.05;

            if (chance > 0 && Utility.RandomDouble() < chance)
            {
                corpse.DropItem(CreateRandomMarkedRune());
            }
        }

        public static RecallRune CreateRandomMarkedRune()
        {
            double roll = Utility.RandomDouble();

            // 1. 35% шанс — Тайник с сокровищами в случайном месте на карте
            if (roll < 0.35)
            {
                return CreateSecretTreasureRune();
            }

            // 2. 20% шанс — Случайная точка в глубине подземелья из XML
            if (roll < 0.55 && DungeonDeepPoints.Count > 0)
            {
                return CreateRandomDungeonSpotRune();
            }

            // 3. 45% шанс — Фиксированная точка из XML
            if (FixedSpots.Count > 0)
            {
                NamedRuneSpot spot = FixedSpots[Utility.Random(FixedSpots.Count)];
                RecallRune rune = new RecallRune
                {
                    Target = spot.Location,
                    TargetMap = spot.Map,
                    Description = spot.Title,
                    Marked = true,
                    Hue = spot.Hue
                };
                return rune;
            }

            return CreateSecretTreasureRune();
        }

        private static RecallRune CreateSecretTreasureRune()
        {
            Map map = Utility.RandomDouble() < 0.30 ? Map.Felucca : Map.Trammel;
            Point3D loc = FindValidSurfacePoint(map);

            if (loc == Point3D.Zero && FixedSpots.Count > 0)
            {
                NamedRuneSpot fallback = FixedSpots[Utility.Random(FixedSpots.Count)];
                loc = fallback.Location;
                map = fallback.Map;
            }
            else if (loc != Point3D.Zero)
            {
                SpawnSecretStashAt(loc, map);
            }

            RecallRune rune = new RecallRune
            {
                Target = loc,
                TargetMap = map,
                Description = map == Map.Felucca
                    ? $"Загадочная руна: Тайник в диких землях ({loc.X}, {loc.Y}) [Felucca]"
                    : $"Загадочная руна: Спрятанный клад ({loc.X}, {loc.Y})",
                Marked = true,
                Hue = 0x481
            };

            return rune;
        }

        private static RecallRune CreateRandomDungeonSpotRune()
        {
            NamedRuneSpot baseSpot = DungeonDeepPoints[Utility.Random(DungeonDeepPoints.Count)];
            Point3D finalLoc = baseSpot.Location;

            for (int i = 0; i < 30; i++)
            {
                int x = baseSpot.Location.X + Utility.RandomMinMax(-25, 25);
                int y = baseSpot.Location.Y + Utility.RandomMinMax(-25, 25);
                int z = baseSpot.Map.GetAverageZ(x, y);

                if (baseSpot.Map.CanSpawnMobile(x, y, z))
                {
                    finalLoc = new Point3D(x, y, z);
                    break;
                }
            }

            RecallRune rune = new RecallRune
            {
                Target = finalLoc,
                TargetMap = baseSpot.Map,
                Description = $"Неизвестная руна: {baseSpot.Title} ({finalLoc.X}, {finalLoc.Y})",
                Marked = true,
                Hue = baseSpot.Hue > 0 ? baseSpot.Hue : 0x490
            };

            return rune;
        }

        private static Point3D FindValidSurfacePoint(Map map)
        {
            for (int attempt = 0; attempt < 80; attempt++)
            {
                int x = Utility.RandomMinMax(300, 4600);
                int y = Utility.RandomMinMax(300, 3800);
                int z = map.GetAverageZ(x, y);

                if (!map.CanSpawnMobile(x, y, z))
                    continue;

                Region reg = Region.Find(new Point3D(x, y, z), map);
                if (reg != null && (reg.IsPartOf(typeof(TownRegion)) || reg.IsPartOf(typeof(HouseRegion))))
                    continue;

                return new Point3D(x, y, z);
            }

            return Point3D.Zero;
        }
        private static void SpawnSecretStashAt(Point3D loc, Map map)
        {
	        WoodenChest chest = new WoodenChest
	        {
		        Name = map == Map.Felucca ? "Древний тайник контрабандистов [Felucca]" : "Забытый тайник странника",
		        Hue = 0x481,
		        Movable = false
	        };
	        int mult = map == Map.Felucca ? 2 : 1;
	        chest.DropItem(new Gold(Utility.RandomMinMax(3000, 7000) * mult));
	        for (int i = 0; i < 3 * mult; i++)
		        chest.DropItem(Loot.RandomGem());
	        if (Utility.RandomDouble() < 0.25)
		        chest.DropItem(new SkillCapScroll(Utility.RandomList(5, 10)));
	        chest.MoveToWorld(loc, map);
	        int guardCount = map == Map.Felucca ? 3 : 2;
	        for (int i = 0; i < guardCount; i++)
	        {
		        BaseCreature guard;
		        switch (Utility.Random(4))
		        {
			        case 0: guard = new Lich(); break;
			        case 1: guard = new OgreLord(); break;
			        case 2: guard = new Gargoyle(); break;
			        default: guard = new DreadSpider(); break;
		        }

		        if (map == Map.Felucca && Utility.RandomDouble() < 0.3)
			        guard.IsParagon = true;
		        Point3D gLoc = new Point3D(loc.X + Utility.RandomMinMax(-2, 2), loc.Y + Utility.RandomMinMax(-2, 2), loc.Z);
		        guard.MoveToWorld(gLoc, map);
	        }
	        Timer.DelayCall(TimeSpan.FromHours(3.0), () =>
	        {
		        if (chest != null && !chest.Deleted)
			        chest.Delete();
	        });
        }
    }
}
