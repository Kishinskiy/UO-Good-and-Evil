using System;
using Server;
using Server.Items;

namespace Server.Custom.EpicAlignment
{
    public class EssenceOfAbyssLord : Item
    {
        [Constructable]
        public EssenceOfAbyssLord() : base(0x1F1C)
        {
            Name = "Сердце Малкора: Эссенция Бездны";
            Hue = 1175;
            Weight = 1.0;
            LootType = LootType.Blessed;
        }

        public override void GetProperties(ObjectPropertyList list)
        {
            base.GetProperties(list);
            list.Add(1060658, "Квестовый предмет\tОтнесите Великому Магистру в Moonglow");
        }

        public EssenceOfAbyssLord(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.Write(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadInt(); }
    }
}
