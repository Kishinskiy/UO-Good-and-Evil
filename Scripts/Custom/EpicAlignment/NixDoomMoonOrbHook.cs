using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.VirtueQuests
{
	public static class NixDoomMoonOrbHook
	{
		// Цена Лунного Шара у Никса в Doom (по умолчанию 250 000 gp)
		public static int MoonOrbPrice = 250000;

		// Максимальное количество шаров на складе при рестоке
		public static int MoonOrbMaxStock = 3;

		public static void Initialize()
		{
			EventSink.ServerStarted += OnServerStarted;
		}

		private static void OnServerStarted()
		{
			Timer.DelayCall(TimeSpan.FromSeconds(2.0), InjectOrbIntoNix);
		}

		public static void InjectOrbIntoNix()
		{
			int injectedCount = 0;

			foreach (Mobile m in World.Mobiles.Values)
			{
				if (m is BaseVendor vendor && !vendor.Deleted && vendor.Map == Map.Malas)
				{
					// Проверяем, что торговец находится в подземелье Doom и его зовут Nix
					bool isInDoom = vendor.Region != null &&
						vendor.Region.IsPartOf("Doom");

					bool isNix = !string.IsNullOrEmpty(vendor.Name) &&
						vendor.Name.IndexOf("Nix", StringComparison.OrdinalIgnoreCase) >= 0;

					if (isInDoom && isNix)
					{
						if (AddOrbToVendor(vendor))
							injectedCount++;
					}
				}
			}

			if (injectedCount > 0)
			{
				Console.WriteLine($"[AvatarPentagramRitual] Лунный Шар Аватара добавлен в ассортимент торговца Nix в Doom ({injectedCount}).");
			}
			else
			{
				Console.WriteLine("[AvatarPentagramRitual] Внимание: торговец Nix в Doom не найден в мире Malas!");
			}
		}

		private static bool AddOrbToVendor(BaseVendor vendor)
		{
			// Вызываем LoadSBInfo, чтобы убедиться, что списки товаров инициализированы
			IBuyItemInfo[] buyList = vendor.GetBuyInfo();
			if (buyList != null)
			{
				foreach (IBuyItemInfo info in buyList)
				{
					if (info is GenericBuyInfo gbi && gbi.Type == typeof(OrbOfTheMoons))
						return false; // Уже добавлен
				}
			}

			// Добавляем товар напрямую в Inventory/SBInfo через создание GenericBuyInfo
			// В ServUO BaseVendor хранит SBInfo внутри, поэтому добавляем в первую доступную секцию SBInfo
			var sbInfosProp = typeof(BaseVendor).GetProperty("SBInfos",
				System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

			if (sbInfosProp != null && sbInfosProp.GetValue(vendor) is List<SBInfo> sbInfos && sbInfos.Count > 0)
			{
				sbInfos[0].BuyInfo.Add(new GenericBuyInfo(
					"Лунный Шар Аватара",
					typeof(OrbOfTheMoons),
					MoonOrbPrice,
					MoonOrbMaxStock,
					0x0E2E,
					1154
				));

				vendor.Restock();
				return true;
			}

			return false;
		}
	}
}
