using System;
using System.Collections.Generic;
using Server;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.SkillHandlers;
using Server.Custom.JewelryCrafting;

namespace Server.Gumps
{
    public class ImbueGemSelectGump : Gump
    {
        private readonly Mobile m_From;
        private readonly Item m_TargetItem;
        private readonly int m_ImbueId;
        private readonly int m_BaseValue;
        private readonly JewelryGem[] m_AvailableGems;
        private readonly bool m_HasVanillaGems;
        private readonly int m_VanillaGemAmount;
        private readonly string m_VanillaGemName;

        public ImbueGemSelectGump(Mobile from, Item targetItem, int imbueId, int baseValue,
            JewelryGem[] availableGems, bool hasVanillaGems, int vanillaAmount, string vanillaName)
            : base(120, 120)
        {
            m_From = from;
            m_TargetItem = targetItem;
            m_ImbueId = imbueId;
            m_BaseValue = baseValue;
            m_AvailableGems = availableGems;
            m_HasVanillaGems = hasVanillaGems;
            m_VanillaGemAmount = vanillaAmount;
            m_VanillaGemName = vanillaName;

            int rowCount = m_AvailableGems.Length + (m_HasVanillaGems ? 1 : 0);
            int height = 130 + (rowCount * 42);

            AddPage(0);
            AddBackground(0, 0, 520, height, 9270);
            AddAlphaRegion(12, 12, 496, height - 24);

            AddHtml(20, 20, 480, 25,
                "<CENTER><BASEFONT COLOR=#FFD700>ВЫБОР КАМНЯ ДЛЯ НАЛОЖЕНИЯ ЧАР (IMBUING)</BASEFONT></CENTER>",
                false, false);

            AddHtml(25, 48, 470, 22,
                $"<BASEFONT COLOR=#CCCCCC>Базовая сила выбранного свойства: <BASEFONT COLOR=#FFFFFF>{baseValue}</BASEFONT></BASEFONT>",
                false, false);

            int y = 82;

            if (m_HasVanillaGems)
            {
                AddButton(25, y + 4, 4005, 4007, 1, GumpButtonType.Reply, 0);
                AddHtml(62, y, 430, 36,
                    $"<BASEFONT COLOR=#AAAAAA>Обычные камни: {m_VanillaGemName} ({m_VanillaGemAmount} шт.)</BASEFONT><BR>" +
                    $"<BASEFONT COLOR=#FFFFFF>Результат: стандартная сила ({m_BaseValue}) без усиления</BASEFONT>",
                    false, false);
                y += 42;
            }

            for (int i = 0; i < m_AvailableGems.Length; i++)
            {
                JewelryGem gem = m_AvailableGems[i];
                int boostedValue = Imbuing.CalculateBoostedValue(m_BaseValue, gem);
                int qualityPct = (int)Math.Round(gem.GemQuality * 100);
                string resTag = gem.HasResonance ? " <BASEFONT COLOR=#00FF7F>[Резонанс]</BASEFONT>" : "";

                AddButton(25, y + 4, 4005, 4007, 100 + i, GumpButtonType.Reply, 0);
                AddHtml(62, y, 430, 38,
                    $"<BASEFONT COLOR=#FFD700>{gem.Name}</BASEFONT> ({qualityPct}%){resTag}<BR>" +
                    $"<BASEFONT COLOR=#00E5FF>Результат: усиление чар до {boostedValue} (+{gem.Tier * 5}% шанс успеха)</BASEFONT>",
                    false, false);
                y += 42;
            }

            AddButton(25, height - 42, 4017, 4019, 0, GumpButtonType.Reply, 0);
            AddHtml(62, height - 40, 150, 22, "<BASEFONT COLOR=#FF6666>Отмена</BASEFONT>", false, false);
        }

        public override void OnResponse(NetState sender, RelayInfo info)
        {
            if (info.ButtonID == 0)
            {
                m_From.EndAction(typeof(Imbuing));
                return;
            }

            if (info.ButtonID == 1 && m_HasVanillaGems)
            {
                Imbuing.ExecuteImbueWithChosenGem(m_From, m_TargetItem, m_ImbueId, m_BaseValue, null);
                if (m_From is PlayerMobile pm)
                    ImbueGump.SendGumpDelayed(pm);
                return;
            }

            int gemIndex = info.ButtonID - 100;
            if (gemIndex >= 0 && gemIndex < m_AvailableGems.Length)
            {
                JewelryGem chosen = m_AvailableGems[gemIndex];
                if (chosen == null || chosen.Deleted || !chosen.IsChildOf(m_From.Backpack))
                {
                    m_From.SendMessage(0x22, "Выбранный камень больше не находится в вашем рюкзаке.");
                    m_From.EndAction(typeof(Imbuing));
                    return;
                }

                Imbuing.ExecuteImbueWithChosenGem(m_From, m_TargetItem, m_ImbueId, m_BaseValue, chosen);
                if (m_From is PlayerMobile pm)
                    ImbueGump.SendGumpDelayed(pm);
                return;
            }

            m_From.EndAction(typeof(Imbuing));
        }
    }
}
