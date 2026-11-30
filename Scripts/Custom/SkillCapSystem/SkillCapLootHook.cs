using System;
using Server.CustomSkills;
using Server.Items;
using Server.Mobiles;

namespace Server.Misc
{
    public class SkillCapLootHook
    {
        public static void Initialize()
        {
            EventSink.CreatureDeath += OnCreatureDeath;
        }

        private static void OnCreatureDeath(CreatureDeathEventArgs e)
        {
            BaseCreature bc = e.Creature as BaseCreature;
            Container corpse = e.Corpse;

            if (bc == null || corpse == null || bc.Controlled || bc.Summoned)
                return;

            double capChance = 0.0;
            double psChance = 0.0;

            // 1. Проверка на Парагона
            if (bc.IsParagon)
            {
                capChance = Config.Get("PlayerCaps.ParagonScrollDropChance", 0.03);
                psChance = Config.Get("PlayerCaps.ParagonPowerScrollDropChance", 0.02);
            }

            // 2. Проверка на Боссов и Мини-боссов
            if (bc is BaseChampion || bc is BasePeerless || bc.Fame >= 24000)
            {
                capChance = Math.Max(capChance, Config.Get("PlayerCaps.BossScrollDropChance", 0.15));
                psChance = Math.Max(psChance, Config.Get("PlayerCaps.BossPowerScrollDropChance", 0.12));
            }
            else if (bc.Fame >= 15000)
            {
                capChance = Math.Max(capChance, Config.Get("PlayerCaps.MiniBossScrollDropChance", 0.04));
                psChance = Math.Max(psChance, Config.Get("PlayerCaps.MiniBossPowerScrollDropChance", 0.03));
            }

            // Выпадение свитка расширения общего капа
            if (capChance > 0 && Utility.RandomDouble() < capChance)
            {
                corpse.DropItem(SkillCapScroll.CreateRandomScroll());
            }

            // Выпадение свитка силы для кастомных навыков (105-120)
            if (psChance > 0 && Utility.RandomDouble() < psChance)
            {
                corpse.DropItem(CustomPowerScroll.CreateRandomScroll());
            }
        }
    }
}
