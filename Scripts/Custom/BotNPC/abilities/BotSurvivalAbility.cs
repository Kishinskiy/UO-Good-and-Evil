using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.BotNPC.Abilities
{
    public static class BotSurvivalAbility
    {
        private class BotTimers
        {
            public DateTime NextHealPotion;
            public DateTime NextCurePotion;
            public DateTime NextRefreshPotion;
            public DateTime NextRestock;
        }

        private static readonly Dictionary<Serial, BotTimers> _timers = new Dictionary<Serial, BotTimers>();

        private static BotTimers GetTimers(Mobile bot)
        {
            if (!_timers.TryGetValue(bot.Serial, out BotTimers timers))
            {
                timers = new BotTimers();
                _timers[bot.Serial] = timers;
            }
            return timers;
        }

        // Выдаем стартовый набор расходников в рюкзак бота
        public static void RestockSupplies(BaseCreature bot)
        {
            if (bot == null || bot.Backpack == null)
                return;

            if (bot.Backpack.GetAmount(typeof(Bandage)) < 20)
                bot.Backpack.DropItem(new Bandage(100));

            if (bot.Backpack.GetAmount(typeof(GreaterHealPotion)) < 3)
            {
                for (int i = 0; i < 10; i++)
                    bot.Backpack.DropItem(new GreaterHealPotion());
            }

            if (bot.Backpack.GetAmount(typeof(GreaterCurePotion)) < 3)
            {
                for (int i = 0; i < 10; i++)
                    bot.Backpack.DropItem(new GreaterCurePotion());
            }

            if (bot.Backpack.GetAmount(typeof(TotalRefreshPotion)) < 2)
            {
                for (int i = 0; i < 5; i++)
                    bot.Backpack.DropItem(new TotalRefreshPotion());
            }
        }

        // Главный метод обработки выживания (вызывается в OnThink бота)
        public static void Process(BaseCreature bot, bool autoRestock = true)
        {
            if (bot == null || bot.Deleted || !bot.Alive || bot.Backpack == null)
            {
                if (bot != null)
                    _timers.Remove(bot.Serial);
                return;
            }

            BotTimers timers = GetTimers(bot);
            DateTime now = DateTime.UtcNow;

            // 1. Снятие отравления зельем (высший приоритет)
            if (bot.Poisoned && now >= timers.NextCurePotion)
            {
                BaseCurePotion curePot = bot.Backpack.FindItemByType<BaseCurePotion>();
                if (curePot != null)
                {
                    curePot.Drink(bot);
                    timers.NextCurePotion = now + TimeSpan.FromSeconds(2.0);
                    return;
                }
            }

            // 2. Восстановление выносливости (Stamina) при падении ниже 25%
            if (bot.Stam < (bot.StamMax * 0.25) && now >= timers.NextRefreshPotion)
            {
                BaseRefreshPotion refreshPot = bot.Backpack.FindItemByType<BaseRefreshPotion>();
                if (refreshPot != null)
                {
                    refreshPot.Drink(bot);
                    timers.NextRefreshPotion = now + TimeSpan.FromSeconds(10.0);
                }
            }

            // 3. Экстренное лечение зельем при здоровье ниже 50% (если не отравлен)
            if (!bot.Poisoned && bot.Hits < (bot.HitsMax * 0.50) && now >= timers.NextHealPotion)
            {
                BaseHealPotion healPot = bot.Backpack.FindItemByType<BaseHealPotion>();
                if (healPot != null)
                {
                    healPot.Drink(bot);
                    timers.NextHealPotion = now + TimeSpan.FromSeconds(10.0);
                }
            }

            // 4. Перевязка бинтами при здоровье ниже 85% или отравлении
            if ((bot.Hits < (bot.HitsMax * 0.85) || bot.Poisoned) && BandageContext.GetContext(bot) == null)
            {
                Bandage bandage = bot.Backpack.FindItemByType<Bandage>();
                if (bandage != null)
                {
                    BandageContext.BeginHeal(bot, bot);
                    bandage.Consume();
                }
            }

            // 5. Периодическое пополнение расходников (раз в минуту)
            if (autoRestock && now >= timers.NextRestock)
            {
                RestockSupplies(bot);
                timers.NextRestock = now + TimeSpan.FromMinutes(1.0);
            }
        }
    }
}
