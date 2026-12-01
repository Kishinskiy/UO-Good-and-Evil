using System;
using System.Collections.Generic;
using System.Linq;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom
{
    public static class MageTravelScrollsMod
    {
        // Настройки цены и количества при рестоке
        private const int RecallPrice = 45;
        private const int RecallAmount = 20;

        private const int MarkPrice = 65;
        private const int MarkAmount = 20;

        public static void Initialize()
        {
            // При запуске сервера обновляем всех существующих магов в мире
            Timer.DelayCall(TimeSpan.FromSeconds(5.0), InjectScrollsToAllMages);

            // Раз в 15 минут проверяем новых заспавненных магов и обновляем после рестока
            Timer.DelayCall(TimeSpan.FromMinutes(15.0), TimeSpan.FromMinutes(15.0), InjectScrollsToAllMages);

            // Также проверяем сразу при обращении игрока к торговцу в чате
            EventSink.Speech += OnPlayerSpeech;
        }

        private static void OnPlayerSpeech(SpeechEventArgs e)
        {
            Mobile pm = e.Mobile;
            if (pm == null || !pm.Player || pm.Map == null || pm.Map == Map.Internal)
                return;

            string speech = e.Speech?.ToLower() ?? "";
            if (speech.Contains("buy") || speech.Contains("купить") || speech.Contains("vendor"))
            {
                IPooledEnumerable eable = pm.Map.GetMobilesInRange(pm.Location, 4);
                foreach (Mobile m in eable)
                {
                    if (IsTargetMage(m))
                    {
                        EnsureScrollsInStock((BaseVendor)m);
                    }
                }
                eable.Free();
            }
        }

        public static void InjectScrollsToAllMages()
        {
            foreach (Mobile m in World.Mobiles.Values)
            {
                if (IsTargetMage(m))
                {
                    EnsureScrollsInStock((BaseVendor)m);
                }
            }
        }

        private static bool IsTargetMage(Mobile m)
        {
            if (m == null || m.Deleted || !(m is BaseVendor))
                return false;

            // Охватываем обычных магов (Mage) и гильдмастеров магов (MageGuildmaster)
            return m is Mage || m is MageGuildmaster;
        }

        public static void EnsureScrollsInStock(BaseVendor vendor)
        {
            if (vendor == null || vendor.Deleted)
                return;

            IBuyItemInfo[] buyInfo = vendor.GetBuyInfo();
            if (buyInfo == null)
                return;

            // Проверяем, не добавлены ли свитки уже в текущий ассортимент
            bool hasRecall = buyInfo.Any(info => info.Type == typeof(RecallScroll));
            bool hasMark = buyInfo.Any(info => info.Type == typeof(MarkScroll));

            if (hasRecall && hasMark)
                return;

            // Получаем внутренний список SBInfo торговца через рефлексию и добавляем товары
            var sbInfosProp = typeof(BaseVendor).GetProperty("SBInfos",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            if (sbInfosProp?.GetValue(vendor) is List<SBInfo> sbList && sbList.Count > 0)
            {
                SBInfo firstSb = sbList[0];

                if (!hasRecall && firstSb.BuyInfo != null)
                {
                    firstSb.BuyInfo.Add(new GenericBuyInfo(typeof(RecallScroll), RecallPrice, RecallAmount, 0x1F4C, 0));
                }

                if (!hasMark && firstSb.BuyInfo != null)
                {
                    firstSb.BuyInfo.Add(new GenericBuyInfo(typeof(MarkScroll), MarkPrice, MarkAmount, 0x1F59, 0));
                }

                // Сразу обновляем витрину конкретного торговца
                vendor.Restock();
            }
        }
    }
}
