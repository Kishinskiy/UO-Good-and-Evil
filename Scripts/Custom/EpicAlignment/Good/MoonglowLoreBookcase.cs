using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.EpicAlignment
{
    public class MoonglowLoreBookcase : Item
    {
        // Тайное слово, которое должен узнать игрок
        public static readonly string SecretWord = "An Kor Lumis";

        // Список игроков, которые уже нашли слово
        private static readonly HashSet<Serial> m_LearnedPlayers = new HashSet<Serial>();
        private static readonly Dictionary<Serial, DateTime> m_Cooldowns = new Dictionary<Serial, DateTime>();

        [Constructable]
        public MoonglowLoreBookcase() : base(0x0A97) // Внешний вид: высокий книжный шкаф с книгами
        {
            Name = "Древний стеллаж Хроник Добродетелей";
            Hue = 2418;
            Movable = false;
        }

        public static bool HasLearnedWord(Mobile m)
        {
            return m != null && m_LearnedPlayers.Contains(m.Serial);
        }

        public static void ResetPlayer(Mobile m)
        {
            if (m != null)
                m_LearnedPlayers.Remove(m.Serial);
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (!(from is PlayerMobile pm) || !pm.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            if (pm.IsDemigod || pm.EpicGood)
            {
                pm.SendMessage(0x35, "Вы уже познали высшую мудрость Света и носите титул Аватара.");
                return;
            }

            if (HasLearnedWord(pm))
            {
                pm.SendMessage(0x35, $"Вы уже знаете Тайное Слово Вознесения: «{SecretWord}». Вернитесь к Великому Магистру и произнесите его!");
                return;
            }

            if (m_Cooldowns.TryGetValue(pm.Serial, out DateTime nextUse) && DateTime.UtcNow < nextUse)
            {
                pm.SendMessage(0x22, "Вы еще перелистываете страницы предыдущего фолианта...");
                return;
            }

            m_Cooldowns[pm.Serial] = DateTime.UtcNow + TimeSpan.FromSeconds(4);
            pm.Animate(32, 5, 1, true, false, 0);
            pm.PlaySound(0x055); // Звук перелистывания страниц

            // 35% шанс найти нужное слово при осмотре шкафа
            if (Utility.RandomDouble() < 0.35)
            {
                m_LearnedPlayers.Add(pm.Serial);
                pm.PlaySound(0x1F7);
                pm.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Waist);

                pm.SendMessage(0x35, "==========================================");
                pm.SendMessage(0x35, "В одном из древних фолиантов вы нашли светящуюся руну!");
                pm.SendMessage(0x35, $"Тайное Слово Вознесения: «{SecretWord}»");
                pm.SendMessage(0x35, "Вернитесь к Магистру в Moonglow и произнесите это слово вслух.");
                pm.SendMessage(0x35, "==========================================");
            }
            else
            {
                string[] flavorTexts =
                {
                    "Вы просмотрели трактат об истории Магии, но не нашли упоминаний об обряде Вознесения.",
                    "Пыльный свиток рассыпался в руках, не раскрыв своей тайны. Поищите в других книгах.",
                    "В этой книге описаны подвиги древних паладинов, но Слово Силы здесь не записано.",
                    "Строки в этом фолианте написаны на забытом наречии и не поддаются прочтению."
                };

                pm.SendMessage(0x59, flavorTexts[Utility.Random(flavorTexts.Length)]);
            }
        }

        public MoonglowLoreBookcase(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.Write(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadInt(); }
    }
}
