using System;
using Server;
using Server.Items;

namespace Server.Custom.VirtueQuests
{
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
	
}
