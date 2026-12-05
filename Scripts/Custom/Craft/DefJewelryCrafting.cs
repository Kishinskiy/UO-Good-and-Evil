using System;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.CustomSkills;
using Server.Custom.JewelryCrafting;

namespace Server.Engines.Craft
{
	public enum JewelryRecipes
	{
		// Базовые камни (Рецепты огранки)
		SapphireMana = 1001,
		EmeraldHCI = 1002,
		DiamondDCI = 1003,
		CitrineRegen = 1004,
		AmethystLMC = 1005,
		TourmalineSSI = 1006,
		AmberLRC = 1007,

		// Высшие / Эпические камни (Ванильные редкие ресурсные камни)
		RubyDI = 1101,
		StarSapphireHPI = 1102,
		FireRubySlayer = 1103,
		PerfectEmeraldRegen = 1104,
		DarkSapphireManaRegen = 1105,
		BlueDiamondCasting = 1106,
		TurquoiseCrit = 1107,
		EcruCitrinePot = 1108,
		WhitePearlSSI = 1109, // Белая жемчужина
		BrilliantAmberFCR = 1110, // Сияющий янтарь

		// Сверхредкие артефактные сокеты
		VampiricShard = 1201,

		// Высшая бижутерия
		AmuletOfLife = 1301,
		RingOfAstralPower = 1302,
		BraceletOfStorms = 1303,
		EarringsOfVampire = 1304,
		TalismanOfFortune = 1305,

		// Камни резистов (Ванильные соответствия)
		PhysicalResistGem = 1401, // Из WhitePearl
		FireResistGem = 1402, // Из FireRuby
		ColdResistGem = 1403, // Из Sapphire
		PoisonResistGem = 1404, // Из Emerald
		EnergyResistGem = 1405 // Из Turquoise
	}

	public class DefJewelryCrafting : CraftSystem
	{
		public override SkillName MainSkill => SkillName.Tinkering;
		public override int GumpTitleNumber => 0;

		private static CraftSystem m_CraftSystem;
		public static CraftSystem CraftSystem => m_CraftSystem ?? (m_CraftSystem = new DefJewelryCrafting());

		public override double GetChanceAtMin(CraftItem item) => 1.0;

		private DefJewelryCrafting() : base(1, 1, 1.25)
		{
		}

		private static double GetJewelrySkill(Mobile from)
		{
			return CustomSkillManager.GetRawValue(from, CustomSkillName.JewelryCrafting) / 10.0;
		}

		private static bool HasAnyForgeNearby(Mobile from, int range = 2)
		{
			if (from == null || from.Map == null)
				return false;

			DefBlacksmithy.CheckAnvilAndForge(from, range, out _, out bool standardForge);
			if (standardForge)
				return true;

			IPooledEnumerable items = from.Map.GetItemsInRange(from.Location, range);
			foreach (Item item in items)
			{
				if (Math.Abs(item.Z - from.Z) > 16)
					continue;

				string typeName = item.GetType().Name;
				if (item is SoulForge ||
				    typeName.IndexOf("Forge", StringComparison.OrdinalIgnoreCase) >= 0 ||
				    (item.ItemID >= 0x4263 && item.ItemID <= 0x428A) ||
				    (item.ItemID >= 0x423A && item.ItemID <= 0x424F))
				{
					items.Free();
					return true;
				}
			}

			items.Free();

			return false;
		}

		public override int CanCraft(Mobile from, ITool tool, Type itemType)
		{
			int num = 0;
			if (tool == null || tool.Deleted || tool.UsesRemaining <= 0) return 1044038;
			if (!tool.CheckAccessible(from, ref num)) return num;

			if (!HasAnyForgeNearby(from, 2))
			{
				from.SendMessage(0x22,
					"Для работы ювелирным инструментом встаньте рядом с любой кузницей или SoulForge!");
				return 1044628;
			}

			return 0;
		}

		public override void PlayCraftEffect(Mobile from) => from.PlaySound(0x1F7);

		public override int PlayEndingEffect(Mobile from, bool failed, bool lostMaterial, bool toolBroken, int quality,
			bool makersMark, CraftItem item)
		{
			if (toolBroken)
				from.SendMessage(0x22, "Ваш ювелирный инструмент пришел в негодность.");

			// Прокачка кастомного навыка Ювелирного дела при работе
			double gainChance = failed ? 0.25 : 0.65;
			CustomSkillManager.CheckGain(from, CustomSkillName.JewelryCrafting, gainChance);

			if (failed)
			{
				from.PlaySound(0x41);
				return lostMaterial ? 1044043 : 1044157;
			}

			from.PlaySound(0x4F);
			return 1044154;
		}

		public override void InitCraftList()
		{
			int index = -1;

			// =========================================================================
			// 🟢 КАТЕГОРИЯ 1: БАЗОВАЯ ОГРАНКА (ОТ 0.0 / 5.0 НАВЫКА ЮВЕЛИРНОГО ДЕЛА)
			// =========================================================================

			// Сапфир Разума (+8 Max Mana) — доступен с 0.0 для начальной прокачки
			index = AddCraft(typeof(JewelryGem), "Базовая огранка", "Ограненный Сапфир Разума (+8 Max Mana) [От 0.0]",
				0.0, 100.0, typeof(Sapphire), "Неограненный сапфир", 3, "Вам не хватает сапфиров.");
			AddRes(index, typeof(IronIngot), "Железные слитки", 5, "Нужно железо для оправы.");
			SetData(index, "sapphire");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 0.0, typeof(Sapphire), 3, typeof(IronIngot), 5))
					return null;

				double jew = GetJewelrySkill(from);
				double med = from.Skills[SkillName.Meditation].Value;
				double avg = (jew + med) / 2.0;
				double baseQuality = avg <= 10.0 ? 0.5 : 0.5 + ((avg - 10.0) * 0.02);
				double quality = ApplyMetalBonus(baseQuality, typeof(IronIngot));
				return new JewelryGem("sapphire", quality, 0x1EA7, 1144);
			});

			// Изумруд Точности (+5% HCI) — доступен с 0.0 для начальной прокачки
			index = AddCraft(typeof(JewelryGem), "Базовая огранка", "Ограненный Изумруд Точности (+5% HCI) [От 0.0]",
				0.0, 100.0, typeof(Emerald), "Неограненный изумруд", 3, "Вам не хватает изумрудов.");
			AddRes(index, typeof(IronIngot), "Железные слитки", 5, "Нужно железо для оправы.");
			SetData(index, "emerald");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 0.0, typeof(Emerald), 3, typeof(IronIngot), 5))
					return null;

				double jew = GetJewelrySkill(from);
				double baseQuality = jew <= 10.0 ? 0.5 : 0.5 + ((jew - 10.0) * 0.02);
				double quality = ApplyMetalBonus(baseQuality, typeof(IronIngot));
				return new JewelryGem("emerald", quality, 0x1EA7, 1168);
			});

			// Алмаз Защиты (+5% DCI) — от 5.0
			index = AddCraft(typeof(JewelryGem), "Базовая огранка", "Ограненный Алмаз Защиты (+5% DCI) [От 5.0]", 0.0,
				100.0, typeof(Diamond), "Неограненный алмаз", 3, "Вам не хватает алмазов.");
			AddRes(index, typeof(IronIngot), "Железные слитки", 5, "Нужно железо для оправы.");
			SetData(index, "diamond");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 5.0, typeof(Diamond), 3, typeof(IronIngot), 5))
					return null;

				double jew = GetJewelrySkill(from);
				double baseQuality = jew <= 10.0 ? 0.5 : 0.5 + ((jew - 10.0) * 0.02);
				double quality = ApplyMetalBonus(baseQuality, typeof(IronIngot));
				return new JewelryGem("diamond", quality, 0x1EA7, 1150);
			});

			// Цитрин Выносливости (+5 Stamina Regen + 30 Luck) — от 10.0
			index = AddCraft(typeof(JewelryGem), "Базовая огранка",
				"Ограненный Цитрин Выносливости (+5 Stam Regen / +30 Luck) [От 10.0]", 0.0, 100.0, typeof(Citrine),
				"Неограненный цитрин", 3, "Вам не хватает цитринов.");
			AddRes(index, typeof(IronIngot), "Железные слитки", 5, "Нужно железо для оправы.");
			SetData(index, "citrine");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 10.0, typeof(Citrine), 3, typeof(IronIngot), 5))
					return null;

				double jew = GetJewelrySkill(from);
				double baseQuality = jew <= 15.0 ? 0.5 : 0.5 + ((jew - 15.0) * 0.02);
				double quality = ApplyMetalBonus(baseQuality, typeof(IronIngot));
				return new JewelryGem("citrine", quality, 0x1EA7, 1166);
			});

			// Янтарь Снабжения (+10% LRC) — от 10.0
			index = AddCraft(typeof(JewelryGem), "Базовая огранка", "Ограненный Янтарь Снабжения (+10% LRC) [От 10.0]",
				0.0, 100.0, typeof(Amber), "Неограненный янтарь", 3, "Вам не хватает янтаря.");
			AddRes(index, typeof(IronIngot), "Железные слитки", 5, "Нужно железо для оправы.");
			SetData(index, "amber");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 10.0, typeof(Amber), 3, typeof(IronIngot), 5))
					return null;

				double jew = GetJewelrySkill(from);
				double mag = from.Skills[SkillName.Magery].Value;
				double avg = (jew + mag) / 2.0;
				double baseQuality = avg <= 15.0 ? 0.5 : 0.5 + ((avg - 15.0) * 0.02);
				double quality = ApplyMetalBonus(baseQuality, typeof(IronIngot));
				return new JewelryGem("amber", quality, 0x1EA7, 1170);
			});


			// =========================================================================
			// 💎 КАТЕГОРИЯ 2: ПРОДВИНУТАЯ ОГРАНКА (ОТ 20.0 / 25.0 + БОНУС ЗОЛОТА +15%)
			// =========================================================================

			// Рубин Урона (+15% DI)
			index = AddCraft(typeof(JewelryGem), "Продвинутая огранка", "Ограненный Рубин Урона (+15% DI) [От 20.0]",
				0.0, 100.0, typeof(Ruby), "Неограненный рубин", 5, "Вам не хватает рубинов.");
			AddRes(index, typeof(GoldIngot), "Золотые слитки", 10, "Нужно золото для благородной оправы.");
			AddRecipe(index, (int)JewelryRecipes.RubyDI);
			SetData(index, "ruby");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 20.0, typeof(Ruby), 5, typeof(GoldIngot), 10))
					return null;
				double jew = GetJewelrySkill(from);
				double tac = from.Skills[SkillName.Tactics].Value;
				double avg = (jew + tac) / 2.0;
				double baseQuality = avg <= 20.0 ? 0.5 : 0.5 + ((avg - 20.0) * 0.025);
				double quality = ApplyMetalBonus(baseQuality, typeof(GoldIngot));
				return new JewelryGem("ruby", quality, 0x1EA7, 1157);
			});
			// Аметист Тайных Сил (-5% Lower Mana Cost)
			index = AddCraft(typeof(JewelryGem), "Продвинутая огранка",
				"Ограненный Аметист Экономии (-5% LMC) [От 20.0]", 0.0, 100.0, typeof(Amethyst), "Неограненный аметист",
				5, "Вам не хватает аметистов.");
			AddRes(index, typeof(GoldIngot), "Золотые слитки", 10, "Нужно золото для оправы.");
			AddRecipe(index, (int)JewelryRecipes.AmethystLMC);
			SetData(index, "amethyst");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 20.0, typeof(Amethyst), 5, typeof(GoldIngot), 10))
					return null;
				double jew = GetJewelrySkill(from);
				double eval = from.Skills[SkillName.EvalInt].Value;
				double avg = (jew + eval) / 2.0;
				double baseQuality = avg <= 20.0 ? 0.5 : 0.5 + ((avg - 20.0) * 0.025);
				double quality = ApplyMetalBonus(baseQuality, typeof(GoldIngot));
				return new JewelryGem("amethyst", quality, 0x1EA7, 1162);
			});
			// Турмалин Скорости (+5% SSI)
			index = AddCraft(typeof(JewelryGem), "Продвинутая огранка",
				"Ограненный Турмалин Скорости (+5% SSI) [От 25.0]", 0.0, 100.0, typeof(Tourmaline),
				"Неограненный турмалин", 5, "Вам не хватает турмалинов.");
			AddRes(index, typeof(GoldIngot), "Золотые слитки", 10, "Нужно золото для оправы.");
			AddRecipe(index, (int)JewelryRecipes.TourmalineSSI);
			SetData(index, "tourmaline");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 25.0, typeof(Tourmaline), 5, typeof(GoldIngot), 10))
					return null;
				double jew = GetJewelrySkill(from);
				double tac = from.Skills[SkillName.Tactics].Value;
				double avg = (jew + tac) / 2.0;
				double baseQuality = avg <= 25.0 ? 0.5 : 0.5 + ((avg - 25.0) * 0.025);
				double quality = ApplyMetalBonus(baseQuality, typeof(GoldIngot));
				return new JewelryGem("tourmaline", quality, 0x1EA7, 1190);
			});
			// Звёздный Сапфир Жизни (+8 Max HP)
			index = AddCraft(typeof(JewelryGem), "Продвинутая огранка", "Звёздный Сапфир Жизни (+8 Max HP) [От 25.0]",
				0.0, 100.0, typeof(StarSapphire), "Неограненный звёздный сапфир", 4,
				"Вам не хватает звёздных сапфиров.");
			AddRes(index, typeof(GoldIngot), "Золотые слитки", 12, "Нужно золото для оправы.");
			AddRecipe(index, (int)JewelryRecipes.StarSapphireHPI);
			SetData(index, "starsapphire");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 25.0, typeof(StarSapphire), 4, typeof(GoldIngot), 12))
					return null;
				double jew = GetJewelrySkill(from);
				double anat = from.Skills[SkillName.Anatomy].Value;
				double avg = (jew + anat) / 2.0;
				double baseQuality = avg <= 25.0 ? 0.5 : 0.5 + ((avg - 25.0) * 0.025);
				double quality = ApplyMetalBonus(baseQuality, typeof(GoldIngot));
				return new JewelryGem("starsapphire", quality, 0x1EA7, 1202);
			});
			// =========================================================================
			// 👑 КАТЕГОРИЯ 3: МИСТИЧЕСКАЯ ЮВЕЛИРКА (ОТ 60.0 НАВЫКА + БОНУС МЕТАЛЛОВ)
			// =========================================================================
			// Совершенный Изумруд Регенерации (+3 HP Regen)
			index = AddCraft(typeof(JewelryGem), "Мистическая огранка",
				"Совершенный Изумруд Регенерации (+3 HP Regen) [От 60.0]", 0.0, 100.0, typeof(PerfectEmerald),
				"Совершенный изумруд", 2, "Требуется редкий совершенный изумруд.");
			AddRes(index, typeof(GoldIngot), "Золотые слитки", 15, "Нужно золото высшей пробы.");
			AddRecipe(index, (int)JewelryRecipes.PerfectEmeraldRegen);
			SetData(index, "perfectemerald");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 60.0, typeof(PerfectEmerald), 2, typeof(GoldIngot), 15))
					return null;
				double jew = GetJewelrySkill(from);
				double anat = from.Skills[SkillName.Anatomy].Value;
				double avg = (jew + anat) / 2.0;
				double baseQuality = avg <= 60.0 ? 0.5 : 0.5 + ((avg - 60.0) * 0.035);
				double quality = ApplyMetalBonus(baseQuality, typeof(GoldIngot));
				return new JewelryGem("perfectemerald", quality, 0x1EA7, 1150);
			});
			// Тёмный Сапфир Потока (+3 Mana Regen)
			index = AddCraft(typeof(JewelryGem), "Мистическая огранка",
				"Тёмный Сапфир Потока (+3 Mana Regen) [От 60.0]", 0.0, 100.0, typeof(DarkSapphire), "Тёмный сапфир", 2,
				"Требуется редкий тёмный сапфир.");
			AddRes(index, typeof(GoldIngot), "Золотые слитки", 15, "Нужно золото высшей пробы.");
			AddRecipe(index, (int)JewelryRecipes.DarkSapphireManaRegen);
			SetData(index, "darksapphire");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 60.0, typeof(DarkSapphire), 2, typeof(GoldIngot), 15))
					return null;
				double jew = GetJewelrySkill(from);
				double med = from.Skills[SkillName.Meditation].Value;
				double avg = (jew + med) / 2.0;
				double baseQuality = avg <= 60.0 ? 0.5 : 0.5 + ((avg - 60.0) * 0.035);
				double quality = ApplyMetalBonus(baseQuality, typeof(GoldIngot));
				return new JewelryGem("darksapphire", quality, 0x1EA7, 1240);
			});
			// Голубой Алмаз Времени (+1 Faster Casting) — Бонус Верита +30%
			index = AddCraft(typeof(JewelryGem), "Мистическая огранка",
				"Голубой Алмаз Времени (+1 Faster Casting) [От 65.0]", 0.0, 100.0, typeof(BlueDiamond), "Голубой алмаз",
				2, "Требуется редкий голубой алмаз.");
			AddRes(index, typeof(VeriteIngot), "Слитки верита", 10, "Нужна тугоплавкая оправа из верита.");
			AddRecipe(index, (int)JewelryRecipes.BlueDiamondCasting);
			SetData(index, "bluediamond");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 65.0, typeof(BlueDiamond), 2, typeof(VeriteIngot), 10))
					return null;
				double jew = GetJewelrySkill(from);
				double mag = from.Skills[SkillName.Magery].Value;
				double avg = (jew + mag) / 2.0;
				double baseQuality = avg <= 65.0 ? 0.5 : 0.5 + ((avg - 65.0) * 0.035);
				double quality = ApplyMetalBonus(baseQuality, typeof(VeriteIngot));
				return new JewelryGem("bluediamond", quality, 0x1EA7, 1266);
			});
			// Пронзающая Бирюза Грома (35% Hit Lightning) — Бонус Валорита +50%
			index = AddCraft(typeof(JewelryGem), "Мистическая огранка",
				"Пронзающая Бирюза Грома (35% Hit Lightning) [От 65.0]", 0.0, 100.0, typeof(Turquoise),
				"Драгоценная бирюза", 3, "Требуется бирюза.");
			AddRes(index, typeof(ValoriteIngot), "Слитки валорита", 10, "Нужна валоритовая оправа для проводимости.");
			AddRecipe(index, (int)JewelryRecipes.TurquoiseCrit);
			SetData(index, "turquoise");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 65.0, typeof(Turquoise), 3, typeof(ValoriteIngot), 10))
					return null;
				double jew = GetJewelrySkill(from);
				double tactics = from.Skills[SkillName.Tactics].Value;
				double avg = (jew + tactics) / 2.0;
				double baseQuality = avg <= 65.0 ? 0.5 : 0.5 + ((avg - 65.0) * 0.035);
				double quality = ApplyMetalBonus(baseQuality, typeof(ValoriteIngot));
				return new JewelryGem("turquoise", quality, 0x1EA7, 1315);
			});
			// Экру-Цитрин Знахаря (+50% Enhance Potions) — Бонус Золота +15%
			index = AddCraft(typeof(JewelryGem), "Мистическая огранка",
				"Экру-Цитрин Знахаря (+50% Enhance Potions) [От 65.0]", 0.0, 100.0, typeof(EcruCitrine),
				"Редкий экру-цитрин", 2, "Требуется экру-цитрин.");
			AddRes(index, typeof(GoldIngot), "Золотые слитки", 20, "Нужно много золота.");
			AddRecipe(index, (int)JewelryRecipes.EcruCitrinePot);
			SetData(index, "ecrucitrine");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 65.0, typeof(EcruCitrine), 2, typeof(GoldIngot), 20))
					return null;
				double jew = GetJewelrySkill(from);
				double alch = from.Skills[SkillName.Alchemy].Value;
				double avg = (jew + alch) / 2.0;
				double baseQuality = avg <= 65.0 ? 0.5 : 0.5 + ((avg - 65.0) * 0.035);
				double quality = ApplyMetalBonus(baseQuality, typeof(GoldIngot));
				return new JewelryGem("ecrucitrine", quality, 0x1EA7, 1166);
			});
			// Белая Жемчужина Стремительности (+10% SSI) — Бонус Верита +30%
			index = AddCraft(typeof(JewelryGem), "Мистическая огранка",
				"Белая Жемчужина Стремительности (+10% SSI) [От 65.0]", 0.0, 100.0, typeof(WhitePearl),
				"Белая жемчужина", 2, "Требуется редкая белая жемчужина.");
			AddRes(index, typeof(VeriteIngot), "Слитки верита", 10, "Нужна легкая оправа из верита.");
			AddRecipe(index, (int)JewelryRecipes.WhitePearlSSI);
			SetData(index, "whitepearl");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 65.0, typeof(WhitePearl), 2, typeof(VeriteIngot), 10))
					return null;
				double jew = GetJewelrySkill(from);
				double fish = from.Skills[SkillName.Fishing].Value;
				double avg = (jew + Math.Max(jew, fish)) / 2.0;
				double baseQuality = avg <= 65.0 ? 0.5 : 0.5 + ((avg - 65.0) * 0.035);
				double quality = ApplyMetalBonus(baseQuality, typeof(VeriteIngot));
				return new JewelryGem("whitepearl", quality, 0x1EA7, 1153);
			});
			// Сияющий Янтарь Чародея (+1 FCR / +10% SDI) — Бонус Золота +15%
			index = AddCraft(typeof(JewelryGem), "Мистическая огранка",
				"Сияющий Янтарь Чародея (+1 FCR / +10% SDI) [От 65.0]", 0.0, 100.0, typeof(BrilliantAmber),
				"Сияющий янтарь", 2, "Требуется редкий сияющий янтарь.");
			AddRes(index, typeof(GoldIngot), "Золотые слитки", 15, "Нужно золото для усиления магии.");
			AddRecipe(index, (int)JewelryRecipes.BrilliantAmberFCR);
			SetData(index, "brilliantamber");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 65.0, typeof(BrilliantAmber), 2, typeof(GoldIngot), 15))
					return null;
				double jew = GetJewelrySkill(from);
				double eval = from.Skills[SkillName.EvalInt].Value;
				double avg = (jew + eval) / 2.0;
				double baseQuality = avg <= 65.0 ? 0.5 : 0.5 + ((avg - 65.0) * 0.035);
				double quality = ApplyMetalBonus(baseQuality, typeof(GoldIngot));
				return new JewelryGem("brilliantamber", quality, 0x1EA7, 1281);
			});
			// МИСТИЧЕСКИЙ ОСКОЛОК ВАМПИРИЗМА (20% Hit Leech)
			index = AddCraft(typeof(JewelryGem), "Мистическая огранка",
				"Мистический Осколок Вампиризма (20% Hit Leech) [От 75.0]", 0.0, 100.0, typeof(FireRuby),
				"Основа из огненного рубина", 3, "Требуется огненный рубин для удержания душ.");
			AddRes(index, typeof(DaemonBlood), "Кровь древнего демона", 20, "Нужна кровь демона.");
			Type curseShard = ScriptCompiler.FindTypeByName("CurseShardCraftable");
			if (curseShard != null) AddRes(index, curseShard, "Осколок Скверны", 5, "Вам не хватает осколков скверны.");
			Type arcaneDust = ScriptCompiler.FindTypeByName("ArcaneDust");
			if (arcaneDust != null)
				AddRes(index, arcaneDust, "Арканическая пыль", 15, "Нужна арканическая пыль для связки.");
			AddRecipe(index, (int)JewelryRecipes.VampiricShard);
			SetData(index, "vamp_shard");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 75.0, typeof(FireRuby), 3, typeof(DaemonBlood), 20))
					return null;
				double jew = GetJewelrySkill(from);
				double necro = from.Skills[SkillName.Necromancy].Value;
				double avg = (jew + necro) / 2.0;
				double quality = avg <= 75.0 ? 0.5 : 0.5 + ((avg - 75.0) * 0.04);
				return new JewelryGem("vamp_shard", quality, 0x1EA7, 1175);
			});
			// Огненный Рубин Истребителя — Бонус Валорита +50%
			index = AddCraft(typeof(JewelryGem), "Мистическая огранка",
				"Огненный Рубин Истребителя (+20% Weapon Damage / +10% HCI) [От 70.0]", 0.0, 100.0, typeof(FireRuby),
				"Редкий огненный рубин", 3, "Требуется редкий огненный рубин.");
			AddRes(index, typeof(ValoriteIngot), "Слитки валорита", 10, "Нужна оправа из валорита.");
			AddRes(index, typeof(DaemonBlood), "Кровь демона", 10, "Нужна кровь демона для закалки.");
			AddRecipe(index, (int)JewelryRecipes.FireRubySlayer);
			SetData(index, "firerubyslayer");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, 70.0, typeof(FireRuby), 3, typeof(ValoriteIngot), 10))
					return null;
				double jew = GetJewelrySkill(from);
				double tac = from.Skills[SkillName.Tactics].Value;
				double avg = (jew + tac) / 2.0;
				double baseQuality = avg <= 70.0 ? 0.5 : 0.5 + ((avg - 70.0) * 0.04);
				double quality = ApplyMetalBonus(baseQuality, typeof(ValoriteIngot));
				return new JewelryGem("firerubyslayer", quality, 0x1EA7, 1359);
			});
			// =========================================================================
			// 🛡️ КАМНИ СТОЙКОСТИ (ОТ 90.0 / 95.0 НАВЫКА + БОНУС ЗОЛОТА +15%)
			// =========================================================================
			AddResistCapGem("physical_resist", "Жемчужина Физической Стойкости", "физический урон",
				typeof(WhitePearl), "Белая жемчужина", 95.0, (int)JewelryRecipes.PhysicalResistGem, 1153);
			AddResistCapGem("fire_resist", "Огненный Рубин Стойкости", "огонь",
				typeof(FireRuby), "Основа из огненного рубина", 95.0, (int)JewelryRecipes.FireResistGem, 1175);
			AddResistCapGem("cold_resist", "Сапфир Ледяной Стойкости", "холод",
				typeof(Sapphire), "Неограненный сапфир", 90.0, (int)JewelryRecipes.ColdResistGem, 1144);
			AddResistCapGem("poison_resist", "Изумруд Ядовитой Стойкости", "яд",
				typeof(Emerald), "Неограненный изумруд", 90.0, (int)JewelryRecipes.PoisonResistGem, 1168);
			AddResistCapGem("energy_resist", "Бирюза Энергетической Стойкости", "энергию",
				typeof(Turquoise), "Драгоценная бирюза", 95.0, (int)JewelryRecipes.EnergyResistGem, 1315);
			// =========================================================================
			// 💍 КАТЕГОРИЯ 4: СОЗДАНИЕ ВЫСШИХ УКРАШЕНИЙ (ОТ 80.0 / 85.0 НАВЫКА)
			// =========================================================================
			// 1. Амулет Жизни
			index = AddCraft(typeof(GoldNecklace), "Кастомные украшения",
				"Амулет Живительного Сияния (Эпический Амулет) [От 80.0]", 0.0, 100.0, typeof(GoldIngot),
				"Золотые слитки", 15, "Вам не хватает золота.");
			AddRes(index, typeof(JewelryGem), "Совершенный Изумруд Регенерации", 1,
				"Требуется Совершенный Изумруд Регенерации!");
			AddRecipe(index, (int)JewelryRecipes.AmuletOfLife);
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!PrepareSpecificGemForConsume(from, 80.0, "perfectemerald", "Совершенный Изумруд Регенерации",
					    typeof(GoldIngot), 15, out double q))
					return null;
				GoldNecklace necklace = new GoldNecklace();
				necklace.Name = "Амулет Живительного Сияния [Ювелирный Артефакт]";
				necklace.Hue = 1150;
				necklace.Attributes.BonusHits = (int)Math.Round(15.0 * q);
				necklace.Attributes.RegenHits = (int)Math.Round(3.0 * q);
				return necklace;
			});
			// 2. Кольцо Астральной Силы
			index = AddCraft(typeof(GoldRing), "Кастомные украшения",
				"Кольцо Астральной Силы (Эпическое Кольцо) [От 80.0]", 0.0, 100.0, typeof(GoldIngot), "Золотые слитки",
				12, "Вам не хватает золота.");
			AddRes(index, typeof(JewelryGem), "Тёмный Сапфир Потока", 1, "Требуется Тёмный Сапфир Потока!");
			AddRecipe(index, (int)JewelryRecipes.RingOfAstralPower);
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!PrepareSpecificGemForConsume(from, 80.0, "darksapphire", "Тёмный Сапфир Потока", typeof(GoldIngot),
					    12, out double q))
					return null;
				GoldRing ring = new GoldRing();
				ring.Name = "Кольцо Астральной Силы [Ювелирный Артефакт]";
				ring.Hue = 1240;
				ring.Attributes.BonusMana = (int)Math.Round(20.0 * q);
				ring.Attributes.RegenMana = (int)Math.Round(4.0 * q);
				return ring;
			});
			// 3. Браслет Первобытной Бури
			index = AddCraft(typeof(GoldBracelet), "Кастомные украшения",
				"Браслет Первобытной Бури (Эпический Браслет) [От 85.0]", 0.0, 100.0, typeof(VeriteIngot),
				"Слитки верита", 15, "Вам не хватает верита.");
			AddRes(index, typeof(JewelryGem), "Пронзающая Бирюза Грома", 1, "Требуется Бирюза Грома!");
			AddRecipe(index, (int)JewelryRecipes.BraceletOfStorms);
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!PrepareSpecificGemForConsume(from, 85.0, "turquoise", "Бирюза Грома", typeof(VeriteIngot), 15,
					    out double q))
					return null;
				GoldBracelet bracelet = new GoldBracelet();
				bracelet.Name = "Браслет Первобытной Бури [Ювелирный Артефакт]";
				bracelet.Hue = 1315;
				bracelet.Attributes.WeaponDamage = (int)Math.Round(20.0 * q);
				bracelet.Attributes.SpellDamage = (int)Math.Round(15.0 * q);
				return bracelet;
			});
			// 4. Серьги Кровавого Графа
			index = AddCraft(typeof(GoldEarrings), "Кастомные украшения",
				"Серьги Кровавого Графа (Эпические Серьги) [От 85.0]", 0.0, 100.0, typeof(GoldIngot), "Золотые слитки",
				10, "Вам не хватает золота.");
			AddRes(index, typeof(JewelryGem), "Мистический Осколок Вампиризма", 1, "Требуется Осколок Вампиризма!");
			AddRecipe(index, (int)JewelryRecipes.EarringsOfVampire);
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!PrepareSpecificGemForConsume(from, 85.0, "vamp_shard", "Осколок Вампиризма", typeof(GoldIngot), 10,
					    out double q))
					return null;
				GoldEarrings earrings = new GoldEarrings();
				earrings.Name = "Серьги Кровавого Графа [Ювелирный Артефакт]";
				earrings.Hue = 1175;
				earrings.Attributes.RegenHits = (int)Math.Round(5.0 * q);
				earrings.Attributes.AttackChance = (int)Math.Round(15.0 * q);
				return earrings;
			});
			// 5. Талисман Дикого Знахаря
			index = AddCraft(typeof(BaseTalisman), "Кастомные украшения",
				"Талисман Дикого Знахаря (Эпический Талисман) [От 85.0]", 0.0, 100.0, typeof(IronIngot),
				"Железные слитки", 5, "Вам не хватает железа.");
			AddRes(index, typeof(JewelryGem), "Экру-Цитрин Знахаря", 1, "Требуется Экру-Цитрин Знахаря!");
			AddRecipe(index, (int)JewelryRecipes.TalismanOfFortune);
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!PrepareSpecificGemForConsume(from, 85.0, "ecrucitrine", "Экру-Цитрин Знахаря", typeof(IronIngot),
					    5, out double q))
					return null;
				BaseTalisman talisman = new BaseTalisman(0x2F5B);
				talisman.Name = "Талисман Дикого Знахаря [Ювелирный Артефакт]";
				talisman.Hue = 1166;
				talisman.Attributes.EnhancePotions = (int)Math.Round(50.0 * q);
				talisman.Attributes.Luck = (int)Math.Round(300.0 * q);
				return talisman;
			});
			// =========================================================================
			// 💍 БАЗОВЫЕ УКРАШЕНИЯ С ИНКРУСТАЦИЕЙ (ОТ 10.0 / 15.0 НАВЫКА)
			// =========================================================================
			// 1. Кольцо Точности
			index = AddCraft(typeof(GoldRing), "Базовая огранка", "Кольцо Точности (Начальное украшение) [От 10.0]",
				0.0, 100.0, typeof(IronIngot), "Железные слитки", 4, "Вам не хватает железа.");
			AddRes(index, typeof(JewelryGem), "Ограненный Изумруд Точности", 1,
				"Требуется ограненный Изумруд Точности!");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!PrepareSpecificGemForConsume(from, 10.0, "emerald", "Изумруд Точности", typeof(IronIngot), 4,
					    out double q))
					return null;
				GoldRing ring = new GoldRing();
				ring.Name = "Кольцо Точности [Ремесленное украшение]";
				ring.Hue = 1168;
				ring.Attributes.AttackChance = (int)Math.Max(1, Math.Round(4.0 * q));
				return ring;
			});
			// 2. Браслет Защиты
			index = AddCraft(typeof(GoldBracelet), "Базовая огранка", "Браслет Защиты (Начальное украшение) [От 10.0]",
				0.0, 100.0, typeof(IronIngot), "Железные слитки", 4, "Вам не хватает железа.");
			AddRes(index, typeof(JewelryGem), "Ограненный Алмаз Защиты", 1, "Требуется ограненный Алмаз Защиты!");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!PrepareSpecificGemForConsume(from, 10.0, "diamond", "Алмаз Защиты", typeof(IronIngot), 4,
					    out double q))
					return null;
				GoldBracelet bracelet = new GoldBracelet();
				bracelet.Name = "Браслет Защиты [Ремесленное украшение]";
				bracelet.Hue = 1150;
				bracelet.Attributes.DefendChance = (int)Math.Max(1, Math.Round(4.0 * q));
				return bracelet;
			});
			// 3. Серьги Выносливости
			index = AddCraft(typeof(GoldEarrings), "Базовая огранка",
				"Серьги Выносливости (Начальное украшение) [От 15.0]", 0.0, 100.0, typeof(IronIngot), "Железные слитки",
				3, "Вам не хватает железа.");
			AddRes(index, typeof(JewelryGem), "Ограненный Цитрин Выносливости", 1,
				"Требуется ограненный Цитрин Выносливости!");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!PrepareSpecificGemForConsume(from, 15.0, "citrine", "Цитрин Выносливости", typeof(IronIngot), 3,
					    out double q))
					return null;
				GoldEarrings earrings = new GoldEarrings();
				earrings.Name = "Серьги Выносливости [Ремесленное украшение]";
				earrings.Hue = 1166;
				earrings.Attributes.RegenStam = (int)Math.Max(1, Math.Round(2.0 * q));
				earrings.Attributes.Luck = (int)Math.Max(10, Math.Round(25.0 * q));
				return earrings;
			});
			// 4. Амулет Разума
			index = AddCraft(typeof(GoldNecklace), "Базовая огранка", "Амулет Разума (Начальное украшение) [От 15.0]",
				0.0, 100.0, typeof(IronIngot), "Железные слитки", 5, "Вам не хватает железа.");
			AddRes(index, typeof(JewelryGem), "Ограненный Сапфир Разума", 1, "Требуется ограненный Сапфир Разума!");
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!PrepareSpecificGemForConsume(from, 15.0, "sapphire", "Сапфир Разума", typeof(IronIngot), 5,
					    out double q))
					return null;
				GoldNecklace necklace = new GoldNecklace();
				necklace.Name = "Амулет Разума [Ремесленное украшение]";
				necklace.Hue = 1144;
				necklace.Attributes.BonusMana = (int)Math.Max(2, Math.Round(6.0 * q));
				return necklace;
			});
		}

		private void AddResistCapGem(string effect, string name, string resistName, Type rawGemType, string rawGemName,
			double minSkill, int recipe, int hue)
		{
			int index = AddCraft(typeof(JewelryGem), "Камни стойкости",
				$"{name} (резист: {resistName}) [От {minSkill:F1}]",
				0.0, 100.0, rawGemType, rawGemName, 5, $"Вам не хватает камней для огранки «{name}».");
			AddRes(index, typeof(GoldIngot), "Золотые слитки для оправы", 10, "Нужно золото для оправы.");
			AddRecipe(index, recipe);
			SetData(index, effect);
			AddCreateItem(index, (from, craftItem, tool) =>
			{
				if (!CheckRequiredSkill(from, minSkill, rawGemType, 5, typeof(GoldIngot), 10))
					return null;
				double jew = GetJewelrySkill(from);
				double baseQuality = jew <= 50.0 ? 0.5 : 0.5 + ((jew - 50.0) * 0.05);
				double quality = ApplyMetalBonus(baseQuality, typeof(GoldIngot));
				return new JewelryGem(effect, quality, 0x1EA7, hue);
			});
		}

		private static double ApplyMetalBonus(double baseQuality, Type metalType)
		{
			if (metalType == typeof(ValoriteIngot))
				return baseQuality * 1.50;
			if (metalType == typeof(VeriteIngot))
				return baseQuality * 1.30;
			if (metalType == typeof(GoldIngot))
				return baseQuality * 1.15;
			return baseQuality;
		}

		private static bool CheckRequiredSkill(Mobile from, double requiredSkill, Type res1, int amt1, Type res2 = null,
			int amt2 = 0)
		{
			double current = GetJewelrySkill(from);
			if (current < requiredSkill)
			{
				from.SendMessage(0x22,
					$"Для этого изделия требуется навык Ювелирное дело: {requiredSkill:F1} (ваш навык: {current:F1}).");
				if (res1 != null && amt1 > 0 && Activator.CreateInstance(res1, amt1) is Item item1)
					from.AddToBackpack(item1);
				if (res2 != null && amt2 > 0 && Activator.CreateInstance(res2, amt2) is Item item2)
					from.AddToBackpack(item2);
				return false;
			}

			double successChance = Math.Min(1.0, 0.50 + ((current - requiredSkill) * 0.02));
			if (Utility.RandomDouble() > successChance)
			{
				from.SendMessage(0x22,
					$"Вам не хватило мастерства огранки! Половина материалов потеряна (шанс успеха был {successChance * 100:F0}%).");
				if (res1 != null && amt1 > 1 && Activator.CreateInstance(res1, amt1 / 2) is Item item1)
					from.AddToBackpack(item1);
				return false;
			}

			return true;
		}

		private static bool PrepareSpecificGemForConsume(Mobile from, double requiredSkill, string requiredEffect,
			string displayGemName, Type ingotType, int ingotAmount, out double qualityMultiplier)
		{
			qualityMultiplier = 1.0;
			if (from?.Backpack == null)
				return false;
			Item[] allGems = from.Backpack.FindItemsByType(typeof(JewelryGem), true);
			JewelryGem targetGem = null;
			foreach (Item item in allGems)
			{
				if (item is JewelryGem gem && gem.GemEffect == requiredEffect)
				{
					targetGem = gem;
					break;
				}
			}

			double currentSkill = GetJewelrySkill(from);
			if (currentSkill < requiredSkill)
			{
				from.SendMessage(0x22,
					$"Для создания этого украшения требуется навык Ювелирное дело: {requiredSkill:F1} (ваш навык: {currentSkill:F1}).");
				ReturnCraftResources(from, ingotType, ingotAmount, allGems);
				return false;
			}

			if (targetGem == null)
			{
				from.SendMessage(0x22,
					$"В рюкзаке не найден ограненный камень: [{displayGemName}]! Ресурсы возвращены.");
				ReturnCraftResources(from, ingotType, ingotAmount, allGems);
				return false;
			}

			qualityMultiplier = targetGem.GemQuality;
			Item firstItem = from.Backpack.FindItemByType(typeof(JewelryGem), true);
			if (firstItem is JewelryGem firstToBeDeleted && firstToBeDeleted != targetGem)
			{
				targetGem.GemEffect = firstToBeDeleted.GemEffect;
				targetGem.GemQuality = firstToBeDeleted.GemQuality;
				targetGem.Hue = firstToBeDeleted.Hue;
				targetGem.Name = firstToBeDeleted.Name;
				targetGem.InvalidateProperties();
			}

			return true;
		}

		private static void ReturnCraftResources(Mobile from, Type ingotType, int ingotAmount, Item[] allGems)
		{
			if (ingotType != null && ingotAmount > 0 && Activator.CreateInstance(ingotType, ingotAmount) is Item ingots)
				from.AddToBackpack(ingots);
			if (allGems != null && allGems.Length > 0 && allGems[0] is JewelryGem firstGem)
			{
				from.AddToBackpack(new JewelryGem(firstGem.GemEffect, firstGem.GemQuality, firstGem.ItemID,
					firstGem.Hue));
			}
		}
	}
}
