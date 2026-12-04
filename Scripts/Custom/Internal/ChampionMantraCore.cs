using System;
using Server;
using Server.Mobiles;
using Server.Network;
using Server.Items;
using Server.Custom.KarmaVirtueSystem;

namespace Server.Engines.CannedEvil
{
	public static class ChampionMantraCore
	{
		public static void Initialize()
		{
			EventSink.Speech += OnPlayerSpeech;
		}

		private static void OnPlayerSpeech(SpeechEventArgs e)
		{
			PlayerMobile pm = e.Mobile as PlayerMobile;
			if (!ChampionSystem.Enabled || pm == null || !pm.Alive || pm.NetState == null || string.IsNullOrWhiteSpace(e.Speech))
				return;

			string text = e.Speech.Trim();

			foreach (ChampionSpawn spawn in ChampionSystem.AllSpawns)
			{
				if (spawn == null || spawn.Deleted || spawn.Active || pm.Map != spawn.Map || !pm.InRange(spawn.Location, 5))
					continue;

				string requiredMantra = GetRequiredMantra(spawn.Type);

				if (requiredMantra != null && string.Equals(text, requiredMantra, StringComparison.OrdinalIgnoreCase))
				{
					e.Blocked = true;

					if (spawn.RestartTime != DateTime.MinValue && DateTime.UtcNow < spawn.RestartTime)
					{
						pm.SendMessage(0x22, "Алтарь находится на стадии перезарядки. Сейчас пробудить его может только Рыцарь Доблести (Knight of Valor).");
						continue;
					}

					if (spawn.Type == ChampionSpawnType.AvatarTrial || spawn.Type == ChampionSpawnType.MondainTrial)
					{
						// 1. Сначала проверяем активацию всех 8 алтарей (ДО удаления реликвий!)
						if (pm.Shrines != ActivatedShrines.All)
						{
							int count = KarmaVirtueManager.GetTotalActivatedShrinesCount(pm);
							pm.SendMessage(0x22, $"Необходимо активировать все 8 алтарей добродетели (сейчас активировано: {count} из 8).");
							continue;
						}

						// 2. Проверяем сторону (Свет или Тьма)
						bool isDarkPath = pm.Karma < 0;

						if (spawn.Type == ChampionSpawnType.AvatarTrial && isDarkPath)
						{
							pm.SendMessage(0x22, "Ваша душа осквернена Тьмой! Испытание Аватара доступно только идущим Путем Просветления (положительная карма).");
							continue;
						}

						if (spawn.Type == ChampionSpawnType.MondainTrial && !isDarkPath)
						{
							pm.SendMessage(0x22, "В вас слишком много Света! Испытание Мондейна покорится лишь адепту Тьмы (отрицательная карма).");
							continue;
						}

						// 3. Только когда все условия выполнены — забираем 4 реликвии Пагана
						if (!ConsumeElementalRelics(pm))
						{
							pm.SendMessage(0x22, "Для пробуждения этого алтаря в вашем рюкзаке должны находиться все 4 Реликвии Пагана (Земли, Огня, Воды и Воздуха)!");
							continue;
						}
					}

					spawn.Active = true;

					pm.PlaySound(0x243);
					Effects.SendLocationEffect(spawn.Location, spawn.Map, 0x3709, 30, 10, 1161, 0);
					pm.FixedParticles(0x375A, 9, 20, 5027, EffectLayer.Waist);

					spawn.PublicOverheadMessage(MessageType.Regular, 0x35, false, $"*Мантра принята древними силами*");
					pm.SendMessage(0x58, $"[Алтарь {spawn.SpawnName}]: Заклинание сработало! Первая волна монстров пробуждается...");
					break;
				}
			}
		}

		private static bool ConsumeElementalRelics(PlayerMobile pm)
		{
			if (pm.Backpack == null)
				return false;

			Item earth = pm.Backpack.FindItemByType(typeof(HeartOfEarth));
			Item flame = pm.Backpack.FindItemByType(typeof(TongueOfFlame));
			Item seas = pm.Backpack.FindItemByType(typeof(TearOfSeas));
			Item wind = pm.Backpack.FindItemByType(typeof(BreathOfWind));

			if (earth == null || flame == null || seas == null || wind == null)
				return false;

			earth.Delete();
			flame.Delete();
			seas.Delete();
			wind.Delete();

			return true;
		}

		public static void SendAltarHint(Mobile from, ChampionSpawn spawn)
		{
			if (from == null || spawn == null || spawn.Deleted)
				return;

			if (spawn.Active)
			{
				from.SendMessage(0x58, "Алтарь уже пробужден и пылает древней энергией!");
				return;
			}

			if (spawn.RestartTime != DateTime.MinValue && DateTime.UtcNow < spawn.RestartTime)
			{
				from.SendMessage(0x22, "Камень алтаря ледяной. Силы еще не восстановились после прошлой битвы.");
				return;
			}

			string hint;

			switch (spawn.Type)
			{
				case ChampionSpawnType.Abyss:
					hint = "От камня веет невыносимым жаром Бездны и запахом серы...";
					break;
				case ChampionSpawnType.Arachnid:
					hint = "По трещинам алтаря ползают мелкие пауки, а воздух пропитан ядом...";
					break;
				case ChampionSpawnType.ColdBlood:
					hint = "Поверхность покрыта чешуйчатым узором, от нее веет холодом древних рептилий...";
					break;
				case ChampionSpawnType.ForestLord:
					hint = "Вокруг алтаря кружат светящиеся пылинки, слышен шепот лесных духов...";
					break;
				case ChampionSpawnType.VerminHorde:
					hint = "Из-под основания доносится противный писк и возня бесчисленных полчищ...";
					break;
				case ChampionSpawnType.UnholyTerror:
					hint = "Алтарь излучает могильный холод и шепот неупокоенных мертвецов...";
					break;
				case ChampionSpawnType.SleepingDragon:
					hint = "На камне высечены восточные руны, пробуждающие ярость древнего дракона...";
					break;
				case ChampionSpawnType.Glade:
					hint = "Корни и дикие лозы оплели алтарь, храня тайну лесной чащи...";
					break;
				case ChampionSpawnType.Corrupt:
					hint = "Камень сочится гнилью и смрадом разложения...";
					break;
				case ChampionSpawnType.Terror:
					hint = "Сам воздух вокруг искажается от первобытного демонического ужаса...";
					break;
				case ChampionSpawnType.Infuse:
					hint = "Внутри алтаря пульсирует некротическая магия древнего лича...";
					break;
				case ChampionSpawnType.DragonTurtle:
					hint = "Камень напоминает панцирь гигантского морского чудовища...";
					break;
				case ChampionSpawnType.Khaldun:
					hint = "На алтаре видны следы темных ритуалов культа Калдуна...";
					break;
				case ChampionSpawnType.AvatarTrial:
					hint = "Алтарь сияет чистым светом Добродетелей, ожидая достойного Аватара...";
					break;
				case ChampionSpawnType.MondainTrial:
					hint = "В глубине камня клубится первородная Тьма, зовущая наследника Мондейна...";
					break;
				default:
					hint = "Древний алтарь безмолвствует, ожидая нужных слов силы...";
					break;
			}

			from.SendMessage(0x3B2, hint);
		}


		public static string GetRequiredMantra(ChampionSpawnType type)
		{
			switch (type)
			{
				case ChampionSpawnType.UnholyTerror: return "corp por";
				case ChampionSpawnType.VerminHorde: return "des mani";
				case ChampionSpawnType.ColdBlood: return "an ex por";
				case ChampionSpawnType.Abyss: return "kal vas flam";
				case ChampionSpawnType.Arachnid: return "an mani";
				case ChampionSpawnType.ForestLord: return "vas corp sanct";
				case ChampionSpawnType.Infuse: return "wis corp";
				case ChampionSpawnType.Terror: return "an tym";
				case ChampionSpawnType.SleepingDragon: return "in san por";
				case ChampionSpawnType.Glade: return "drak por";
				case ChampionSpawnType.Corrupt: return "nox por";
				case ChampionSpawnType.DragonTurtle: return "vas ort flam";
				case ChampionSpawnType.Khaldun: return "in nox";
				case ChampionSpawnType.AvatarTrial: return "in vas mani";
				case ChampionSpawnType.MondainTrial: return "vas kal corp";
				default: return null;
			}
		}
	}
}
