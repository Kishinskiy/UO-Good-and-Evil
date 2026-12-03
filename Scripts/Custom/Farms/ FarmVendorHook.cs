using System;
using System.Collections.Generic;
using System.Reflection;
using Server.Mobiles;

namespace Server.Custom.Farms
{
    public static class FarmVendorHook
    {
        private static readonly PropertyInfo SBInfosProperty = typeof(BaseVendor).GetProperty(
            "SBInfos",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
        );

        public static void Initialize()
        {
            EventSink.MobileCreated += OnMobileCreated;
        }

        private static void OnMobileCreated(MobileCreatedEventArgs e)
        {
            if (e.Mobile is Farmer farmer)
            {
                Timer.DelayCall(TimeSpan.Zero, () => InjectSeedsToFarmer(farmer));
            }
        }

        private static void InjectSeedsToFarmer(Farmer farmer)
        {
            if (farmer == null || farmer.Deleted || SBInfosProperty == null)
                return;

            // Получаем защищенный список SBInfos через рефлексию
            if (SBInfosProperty.GetValue(farmer) is List<SBInfo> sbInfos)
            {
                foreach (SBInfo sbInfo in sbInfos)
                {
                    if (sbInfo.BuyInfo is List<IBuyItemInfo> buyList)
                    {
                        if (buyList.Exists(info => info is GenericBuyInfo gbi && gbi.Type == typeof(OnionSeed)))
                            return;

                        // Добавляем горшок для растений
                        buyList.Add(new GenericBuyInfo("farm plant pot", typeof(FarmPlantPot), 250, 20, 0x1602, 0));

                        // Добавляем все виды семян
                        AddSeedToBuyList(buyList, "Onion Seed", typeof(OnionSeed), 15);
                        AddSeedToBuyList(buyList, "Potato Seed", typeof(PotatoSeed), 15);
                        AddSeedToBuyList(buyList, "Cabbage Seed", typeof(CabbageSeed), 15);
                        AddSeedToBuyList(buyList, "Carrot Seed", typeof(CarrotSeed), 15);
                        AddSeedToBuyList(buyList, "Lettuce Seed", typeof(LettuceSeed), 15);
                        AddSeedToBuyList(buyList, "Pumpkin Seed", typeof(PumpkinSeed), 20);
                        AddSeedToBuyList(buyList, "Turnip Seed", typeof(TurnipSeed), 15);
                        AddSeedToBuyList(buyList, "Grapes Seed", typeof(GrapesSeed), 25);
                        AddSeedToBuyList(buyList, "Watermelon Seed", typeof(WatermelonSeed), 25);
                        AddSeedToBuyList(buyList, "Wheat Seed", typeof(WheatSeed), 10);
                        AddSeedToBuyList(buyList, "Apple Seed", typeof(AppleSeed), 30);
                        AddSeedToBuyList(buyList, "Peach Seed", typeof(PeachSeed), 30);
                        AddSeedToBuyList(buyList, "Pear Seed", typeof(PearSeed), 30);
                        AddSeedToBuyList(buyList, "Banana Seed", typeof(BananaSeed), 35);
                        AddSeedToBuyList(buyList, "Lemon Seed", typeof(LemonSeed), 30);
                        AddSeedToBuyList(buyList, "Lime Seed", typeof(LimeSeed), 30);
                        AddSeedToBuyList(buyList, "Coconut Seed", typeof(CoconutSeed), 40);
                        AddSeedToBuyList(buyList, "Dates Seed", typeof(DatesSeed), 40);

                        break;
                    }
                }
            }
        }

        private static void AddSeedToBuyList(List<IBuyItemInfo> buyList, string name, Type seedType, int price)
        {
            buyList.Add(new GenericBuyInfo(name, seedType, price, 20, 0xDCF, 0));
        }
    }
}
