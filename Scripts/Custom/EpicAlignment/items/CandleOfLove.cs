using System;
using Server;
using Server.Items;

namespace Server.Custom.VirtueQuests
{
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
}