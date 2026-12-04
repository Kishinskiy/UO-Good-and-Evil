using System;
using Server;
using Server.Engines.Quests;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.EpicAlignment
{
    // =========================================================================
    // 📜 ЭТАП 2 ЦЕПОЧКИ: ПОИСК ТАЙНОГО СЛОВА И ВОЗНЕСЕНИЕ
    // =========================================================================
    public class AvatarAscensionQuest : BaseQuest
    {
        // Делаем квест частью цепочки (он не выдается просто так без первого этапа)
        public override QuestChain ChainID => QuestChain.None;

        public override object Title => "Обряд Вознесения: Забытое Слово";

        public override object Description =>
            "Эссенция Бездны у меня, и я готов начать ритуал твоего перерождения. Но без ключа к древней магии сила Света не откликнется.<br><br>" +
            "Отправляйся в Великую Библиотеку Moonglow, изучи древние книжные шкафы и отыщи забытое " +
            "<BASEFONT COLOR=#FFD700>Слово Вознесения</BASEFONT>. Как только узнаешь его — вернись ко мне и произнеси вслух.";

        public override object Refuse => "Без Тайного Слова ритуал невозможен. Возвращайся, когда будешь готов.";

        public override object Uncomplete => "Ты еще не нашел Тайное Слово в книжных шкафах библиотеки Moonglow и не произнес его передо мной.";

        public override object Complete =>
            "Древняя руна отозвалась на твой голос! Ритуал завершен!<br><br>" +
            "Отныне ты — Аватар Света. Прими эти священные реликвии: Книгу Судьбы и Клинок Добродетелей.";

        public AvatarAscensionQuest() : base()
        {
            // Единственная цель второго этапа — найти слово и произнести его
            AddObjective(new SimpleObjective("Найти Тайное Слово в библиотеке Moonglow и произнести его Великому Магистру"));

            AddReward(new BaseReward(typeof(EpicBookOfDestiny), "Книга Судьбы: Эпический Гримуар Аватара"));
            AddReward(new BaseReward(typeof(EpicSwordOfVirtues), "Клинок Добродетелей: Высшее Сияние Света"));
        }

        public override bool CanOffer()
        {
            if (Owner == null)
                return false;

            if (Owner.IsDemigod || Owner.EpicGood || Owner.EpicEvil)
                return false;

            if (Owner.Karma < 5000)
            {
                Owner.SendMessage(0x22, "Твоей силы света недостаточно для этого испытания (требуется карма от +5000).");
                return false;
            }

            return true;
        }

        public override void GiveRewards()
        {
            base.GiveRewards();

            PlayerMobile pm = Owner;
            if (pm == null || pm.Deleted)
                return;

            pm.IsDemigod = true;
            pm.EpicGood = true;
            MoonglowLoreBookcase.ResetPlayer(pm);

            int statCapBonus = Config.Get("EpicAlignment.StatCapBonus", 105);
            int statInstantBonus = Config.Get("EpicAlignment.StatInstantBonus", 25);
            int minStatCap = Config.Get("EpicAlignment.MinIndividualStatCap", 150);
            int totalSkillCapBonus = Config.Get("EpicAlignment.TotalSkillCapBonus", 1000);
            double skillCapBonus = Config.Get("EpicAlignment.EpicSkillCapBonus", 30.0);

            pm.StatCap += statCapBonus;

            if (pm.StrMaxCap < minStatCap) pm.StrMaxCap = minStatCap;
            if (pm.DexMaxCap < minStatCap) pm.DexMaxCap = minStatCap;
            if (pm.IntMaxCap < minStatCap) pm.IntMaxCap = minStatCap;

            pm.RawStr = Math.Min(pm.StrMaxCap, pm.RawStr + statInstantBonus);
            pm.RawDex = Math.Min(pm.DexMaxCap, pm.RawDex + statInstantBonus);
            pm.RawInt = Math.Min(pm.IntMaxCap, pm.RawInt + statInstantBonus);

            pm.SkillsCap += totalSkillCapBonus;

            IncreaseSkillCap(pm, SkillName.Magery, skillCapBonus);
            IncreaseSkillCap(pm, SkillName.EvalInt, skillCapBonus);
            IncreaseSkillCap(pm, SkillName.Tactics, skillCapBonus);
            IncreaseSkillCap(pm, SkillName.MagicResist, skillCapBonus);
            IncreaseSkillCap(pm, SkillName.Chivalry, skillCapBonus);
            IncreaseSkillCap(pm, SkillName.Healing, skillCapBonus);

            World.Broadcast(0x35, true, $"[Триумф Света] Герой {pm.Name} познал Тайное Слово, сокрушил Темного Лорда и стал Аватаром!");
            pm.SendMessage(0x35, $"Поздравляем! Вы стали Аватаром Света! Ваш Stat Cap увеличен на +{statCapBonus}, общий Skill Cap увеличен на +{totalSkillCapBonus / 10.0:F1}!");

            Effects.PlaySound(pm.Location, pm.Map, 0x5C9);
            pm.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Waist);
        }

        private void IncreaseSkillCap(PlayerMobile pm, SkillName skillName, double bonus)
        {
            Skill skill = pm.Skills[skillName];
            if (skill != null)
                skill.Cap += bonus;
        }

        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.Write(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadInt(); }
    }

    public class SimpleObjective : BaseObjective
    {
        private readonly string m_Description;

        public SimpleObjective(string description) : base(1)
        {
            m_Description = description;
        }

        public override object ObjectiveDescription => m_Description;

        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.Write(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadInt(); }
    }

    // =========================================================================
    // 🧙‍♂️ ВЕЛИКИЙ МАГИСТР В MOONGLOW
    // =========================================================================
    public class MoonglowAvatarGuildmaster : MondainQuester
    {
        // Оставляем пустым, чтобы Магистр не выдавал второй квест напрямую без сдачи сердца,
        // но принимал сдачу первого квеста и автоматически запускал второй через NextQuest!
        public override Type[] Quests => new Type[] { typeof(AvatarAscensionQuest) };

        [Constructable]
        public MoonglowAvatarGuildmaster() : base("Аурелиус", "Великий Магистр Света")
        {
            CantWalk = true;
            Direction = Direction.South;
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from is PlayerMobile pm)
            {
                // Если игрок еще не сдал сердце и у него нет активного второго квеста — не даем ему сразу второй квест
                bool hasFirstQuest = QuestHelper.GetQuest(pm, typeof(DeliverHeartQuest)) != null;
                bool hasSecondQuest = QuestHelper.GetQuest(pm, typeof(AvatarAscensionQuest)) != null;

                if (!hasFirstQuest && !hasSecondQuest)
                {
                    SayTo(pm, "Если ты одолеешь Владыку Бездны и добудешь его сердце — принеси его мне.");
                    return;
                }
            }

            base.OnDoubleClick(from);
        }

        public override bool HandlesOnSpeech(Mobile from)
        {
            return from is PlayerMobile && from.InRange(Location, 4);
        }

        public override void OnSpeech(SpeechEventArgs e)
        {
            base.OnSpeech(e);

            if (e.Handled || !(e.Mobile is PlayerMobile pm) || !pm.InRange(Location, 4))
                return;

            if (e.Speech.IndexOf(MoonglowLoreBookcase.SecretWord, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                e.Handled = true;

                AvatarAscensionQuest quest = QuestHelper.GetQuest(pm, typeof(AvatarAscensionQuest)) as AvatarAscensionQuest;

                if (quest == null)
                {
                    SayTo(pm, "Сначала принеси мне Сердце Малкора и прими испытание.");
                    return;
                }

                if (!MoonglowLoreBookcase.HasLearnedWord(pm))
                {
                    SayTo(pm, "Ты произносишь эти звуки без понимания их сути. Сначала отыщи знание в книгах библиотеки!");
                    return;
                }

                foreach (BaseObjective obj in quest.Objectives)
                {
                    if (obj is SimpleObjective simple && !simple.Completed)
                    {
                        simple.CurProgress = 1;
                        SayTo(pm, "Верно! Древняя руна отозвалась на твой голос. Поговори со мной, чтобы завершить ритуал!");
                        pm.PlaySound(0x1F7);
                        pm.FixedParticles(0x375A, 9, 20, 5027, EffectLayer.Waist);
                        return;
                    }
                }

                SayTo(pm, "Ты уже подтвердил знание Тайного Слова. Поговори со мной, чтобы завершить ритуал!");
            }
        }

        public override void InitBody()
        {
            InitStats(100, 100, 25);
            Female = false;
            Race = Race.Human;
            Hue = Race.RandomSkinHue();
            HairItemID = 0x203C;
            HairHue = 1153;
            FacialHairItemID = 0x204B;
            FacialHairHue = 1153;
        }

        public override void InitOutfit()
        {
            AddItem(new Robe(2418));
            AddItem(new Sandals(1153));
            AddItem(new GnarledStaff { Hue = 2418 });
        }

        public MoonglowAvatarGuildmaster(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.Write(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadInt(); }
    }
}
