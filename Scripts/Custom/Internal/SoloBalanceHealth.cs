using System;
using Server;
using Server.Engines.CannedEvil;
using Server.Mobiles;

namespace Server.Custom
{
    public static class SoloBalanceHealth
    {
        public static bool Enabled => Config.Get("SoloBalance.Enabled", true);

        // Здоровье
        public static double BossHealthMultiplier => Config.Get("SoloBalance.BossHealthMultiplier", 0.25);
        public static double ParagonHealthMultiplier => Config.Get("SoloBalance.ParagonHealthMultiplier", 0.40);
        public static double RegularHealthMultiplier => Config.Get("SoloBalance.RegularHealthMultiplier", 0.60);

        // Урон
        public static double BossDamageMultiplier => Config.Get("SoloBalance.BossDamageMultiplier", 0.50);
        public static double ParagonDamageMultiplier => Config.Get("SoloBalance.ParagonDamageMultiplier", 0.65);
        public static double RegularDamageMultiplier => Config.Get("SoloBalance.RegularDamageMultiplier", 0.80);

        // Регенерация
        public static double BossRegenMultiplier => Config.Get("SoloBalance.BossRegenMultiplier", 0.20);
        public static double ParagonRegenMultiplier => Config.Get("SoloBalance.ParagonRegenMultiplier", 0.25);
        public static double RegularRegenMultiplier => Config.Get("SoloBalance.RegularRegenMultiplier", 0.50);

        public static bool IsValidTarget(BaseCreature bc)
        {
            return Enabled && bc != null && !bc.Deleted && !bc.Controlled && !bc.Summoned && !bc.Blessed && !(bc is BaseVendor);
        }

        public static bool IsBoss(BaseCreature bc, int hitsRef = 0)
        {
            if (bc == null)
                return false;

            int hits = hitsRef > 0 ? hitsRef : bc.HitsMax;

            return bc is BaseChampion
                || bc is BasePeerless
                || bc.Fame >= 20000
                || hits >= 5000
                || bc.GetType().Name.IndexOf("Boss", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // 1. Масштабирование здоровья при спавне
        public static int ScaleHits(BaseCreature bc, int originalHits)
        {
            if (!IsValidTarget(bc) || originalHits <= 10)
                return originalHits;

            double multiplier = RegularHealthMultiplier;

            if (IsBoss(bc, originalHits))
                multiplier = BossHealthMultiplier;
            else if (bc.IsParagon)
                multiplier = ParagonHealthMultiplier;

            return Math.Max(10, (int)Math.Round(originalHits * multiplier));
        }

        // 2. Снижение входящего урона по игроку и его питомцам
        public static void ScaleOutgoingDamage(BaseCreature attacker, Mobile defender, ref int damage)
        {
            if (!IsValidTarget(attacker) || defender == null || damage <= 1)
                return;

            // Применяем только если цель — игрок или его подконтрольный/призванный питомец
            bool isPlayerSide = defender.Player || (defender is BaseCreature pet && (pet.Controlled || pet.Summoned));
            if (!isPlayerSide)
                return;

            double multiplier = RegularDamageMultiplier;

            if (IsBoss(attacker))
                multiplier = BossDamageMultiplier;
            else if (attacker.IsParagon)
                multiplier = ParagonDamageMultiplier;

            damage = Math.Max(1, (int)Math.Round(damage * multiplier));
        }

        // 3. Замедление регенерации здоровья
        public static int ScaleHitsRegen(BaseCreature bc, int originalRegen)
        {
            if (!IsValidTarget(bc) || originalRegen <= 0)
                return originalRegen;

            double multiplier = RegularRegenMultiplier;

            if (IsBoss(bc))
                multiplier = BossRegenMultiplier;
            else if (bc.IsParagon)
                multiplier = ParagonRegenMultiplier;

            return (int)Math.Round(originalRegen * multiplier);
        }

        // Пассивное восстановление здоровья (тики регена и самолечение)
        public static double BossPassiveHealMultiplier => Config.Get("SoloBalance.BossPassiveHealMultiplier", 0.10);
        public static double ParagonPassiveHealMultiplier => Config.Get("SoloBalance.ParagonPassiveHealMultiplier", 0.25);
        public static double RegularPassiveHealMultiplier => Config.Get("SoloBalance.RegularPassiveHealMultiplier", 0.50);

        // 4. Урезание пассивного восстановления здоровья (вызывается в OnHeal)
        public static void ScalePassiveHeal(BaseCreature bc, Mobile healer, ref int amount)
        {
            if (!IsValidTarget(bc) || amount <= 0)
                return;

            // Не режем лечение, если монстра намеренно лечит игрок (например, для прокачки скилла)
            if (healer != null && healer.Player)
                return;

            double multiplier = RegularPassiveHealMultiplier;

            if (IsBoss(bc))
                multiplier = BossPassiveHealMultiplier;
            else if (bc.IsParagon)
                multiplier = ParagonPassiveHealMultiplier;

            amount = (int)Math.Round(amount * multiplier);
        }
    }
}
