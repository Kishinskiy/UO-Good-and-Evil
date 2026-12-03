using System;
using Server;
using Server.Items;

namespace Server.Custom.VirtueQuests
{
	// 1. Книга Истины (Принцип Истины — Луч #1)
	public class BookOfTruth : Item
	{
		[Constructable]
		public BookOfTruth() : base(0x2253) // Древний фолиант
		{
			Name = "Книга Истины";
			Hue = 1152; // Чистый сапфирово-синий оттенок Истины
			Weight = 2.0;
			LootType = LootType.Regular;
		}

		public BookOfTruth(Serial serial) : base(serial) { }

		public override void OnDoubleClick(Mobile from)
		{
			if (!IsChildOf(from.Backpack) && !from.InRange(GetWorldLocation(), 2))
			{
				from.SendLocalizedMessage(500446);
				return;
			}

			from.SendMessage(1152, "Страницы фолианта сияют холодным светом, развеивая любые иллюзии.");
			from.PlaySound(0x249);
		}

		public override void AddNameProperties(ObjectPropertyList list)
		{
			base.AddNameProperties(list);
			list.Add(1060658, "Реликвия Аватара\tПринцип Истины");
			list.Add(1060659, "Происхождение\tСвятыня Лицея Мунглоу");
		}

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();
		}
	}

	// 2. Свеча Любви (Принцип Любви — Луч #2)
	public class CandleOfLove : Item
	{
		[Constructable]
		public CandleOfLove() : base(0x1433) // Горящая свеча на подставке
		{
			Name = "Свеча Любви";
			Hue = 1166; // Теплый золотисто-янтарный оттенок
			Light = LightType.Circle150;
			Weight = 1.0;
			LootType = LootType.Regular;
		}

		public CandleOfLove(Serial serial) : base(serial) { }

		public override void OnDoubleClick(Mobile from)
		{
			if (!IsChildOf(from.Backpack) && !from.InRange(GetWorldLocation(), 2))
			{
				from.SendLocalizedMessage(500446);
				return;
			}

			from.SendMessage(1166, "Негасимое пламя свечи наполняет душу теплом и состраданием.");
			from.PlaySound(0x225);
		}

		public override void AddNameProperties(ObjectPropertyList list)
		{
			base.AddNameProperties(list);
			list.Add(1060658, "Реликвия Аватара\tПринцип Любви");
			list.Add(1060659, "Происхождение\tАббатство Эмпат");
		}

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();
		}
	}

	// 3. Колокол Храбрости (Принцип Храбрости — Луч #3)
	public class BellOfCourage : Item
	{
		[Constructable]
		public BellOfCourage() : base(0x1C12) // Ритуальный колокол
		{
			Name = "Колокол Храбрости";
			Hue = 1157; // Алый оттенок Доблести
			Weight = 2.0;
			LootType = LootType.Regular;
		}

		public BellOfCourage(Serial serial) : base(serial) { }

		public override void OnDoubleClick(Mobile from)
		{
			if (!IsChildOf(from.Backpack) && !from.InRange(GetWorldLocation(), 2))
			{
				from.SendLocalizedMessage(500446);
				return;
			}

			from.SendMessage(1157, "Чистый, гулкий звон колокола разрушает страх и пробуждает отвагу.");
			from.PlaySound(0x0F5); // Звон колокола
		}

		public override void AddNameProperties(ObjectPropertyList list)
		{
			base.AddNameProperties(list);
			list.Add(1060658, "Реликвия Аватара\tПринцип Храбрости");
			list.Add(1060659, "Происхождение\tЗмеиная Крепость");
		}

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();
		}
	}


	// 5. Лунный Шар / Забытый Лунный Камень (Центральный катализатор для открытия Moongate)
	public class OrbOfTheMoons : Item
	{
		[Constructable]
		public OrbOfTheMoons() : base(0x0E2E) // Магический хрустальный шар (или 0x0F8B для камня)
		{
			Name = "Лунный Шар Аватара";
			Hue = 1154; // Мистическое лунное сияние
			Light = LightType.Circle225;
			Weight = 1.0;
			LootType = LootType.Regular;
		}

		public OrbOfTheMoons(Serial serial) : base(serial) { }

		public override void OnDoubleClick(Mobile from)
		{
			if (!IsChildOf(from.Backpack) && !from.InRange(GetWorldLocation(), 2))
			{
				from.SendLocalizedMessage(500446);
				return;
			}

			from.SendMessage(1154, "В глубине шара вращаются две луны Сосарии. Поместите его в центр пентаграммы Аватара.");
			from.PlaySound(0x1ED);
		}

		public override void AddNameProperties(ObjectPropertyList list)
		{
			base.AddNameProperties(list);
			list.Add(1060658, "Катализатор Лунных Врат\tЦентр Пентаграммы");
			list.Add(1060659, "Происхождение\tДар Лорда Бритиша");
		}

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();
		}
	}
}
