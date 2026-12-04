using System;
using Server;
using Server.Items;
using Server.Targeting;

namespace Server.Custom.VirtueQuests
{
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
}