using System;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Custom.BotNPC.Abilities;

namespace Server.Custom.BotNPC
{
    public class PlayerBot : BaseCreature
    {
        [Constructable]
        public PlayerBot() : base(AIType.AI_Melee, FightMode.Aggressor, 10, 1, 0.2, 0.4)
        {
            InitStats(100, 100, 100);
            SetHits(100);
            SetStam(100);
            SetMana(100);

            Female = Utility.RandomBool();
            Race = Race.Human;
            Hue = Race.RandomSkinHue();

            if (Female)
            {
                Body = 0x191;
                Name = NameList.RandomName("female");
            }
            else
            {
                Body = 0x190;
                Name = NameList.RandomName("male");
                Utility.AssignRandomFacialHair(this, HairHue);
            }

            Utility.AssignRandomHair(this);

            SetSkill(SkillName.Swords, 80.0, 100.0);
            SetSkill(SkillName.Tactics, 80.0, 100.0);
            SetSkill(SkillName.Anatomy, 80.0, 100.0);
            SetSkill(SkillName.Parry, 80.0, 100.0);
            SetSkill(SkillName.Healing, 80.0, 100.0);
            SetSkill(SkillName.Mining, 80.0, 100.0);

            EquipStartingGear();
            BotSurvivalAbility.RestockSupplies(this);

            RangeHome = 15;
        }

        private void EquipStartingGear()
        {
            Container pack = new Backpack();
            pack.Movable = false;
            AddItem(pack);

            AddItem(new Shirt(Utility.RandomNeutralHue()));
            AddItem(new LongPants(Utility.RandomNeutralHue()));
            AddItem(new Boots(Utility.RandomNeutralHue()));

            AddItem(new RingmailChest());
            AddItem(new RingmailArms());
            AddItem(new RingmailGloves());
            AddItem(new RingmailLegs());

            AddItem(new VikingSword());
            AddItem(new MetalShield());
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from.InRange(Location, 18))
            {
                DisplayPaperdollTo(from);
            }
            else
            {
                from.SendLocalizedMessage(500446);
            }
        }

        public override bool AllowEquipFrom(Mobile from)
        {
            return from.AccessLevel >= AccessLevel.GameMaster;
        }

        public override void OnThink()
        {
            base.OnThink();

            // Подключаем способность выживания из botNPC/abilities
            BotSurvivalAbility.Process(this);
            BotMiningAbility.Process(this);
        }

        public PlayerBot(Serial serial) : base(serial)
        {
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
