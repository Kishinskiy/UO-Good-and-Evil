using System;
using Server;
using Server.Items;
using Server.Targeting;

namespace Server.Custom.VirtueQuests
{
	// 5. Лунный Шар / Забытый Лунный Камень (Центральный катализатор для открытия Moongate)
	public class OrbOfTheMoons : Item
	{
		private int m_Charges;
		private const int MaxCharges = 5; // Максимальное количество зарядов

		[CommandProperty(AccessLevel.GameMaster)]
		public int Charges
		{
			get { return m_Charges; }
			set
			{
				m_Charges = Math.Max(0, Math.Min(MaxCharges, value));
				InvalidateProperties();
			}
		}

		[Constructable]
		public OrbOfTheMoons() : base(0x0E2E)
		{
			Name = "Лунный Шар Аватара";
			Hue = 1154;
			Light = LightType.Circle225;
			Weight = 1.0;
			LootType = LootType.Regular;
			m_Charges = 0; // По умолчанию шар разряжен
		}

		public OrbOfTheMoons(Serial serial) : base(serial) { }

		public override void OnDoubleClick(Mobile from)
		{
			if (!IsChildOf(from.Backpack) && !from.InRange(GetWorldLocation(), 2))
			{
				from.SendLocalizedMessage(500446); // That is too far away.
				return;
			}

			// Если шар не заряжен полностью и игрок стоит у SoulForge — предлагаем зарядить
			if (m_Charges < MaxCharges && IsNearSoulForge(from, 3))
			{
				from.SendMessage(1154, "Вы чувствуете резонанс Кузни Душ. Укажите на Kotl Power Core, чтобы зарядить шар.");
				from.Target = new ChargeTarget(this);
				return;
			}

			if (m_Charges <= 0)
			{
				from.SendMessage(33, "Лунный шар тускл и полностью разряжен.");
				return;
			}

			from.SendMessage(1154, $"В глубине шара вращаются две луны Сосарии (Зарядов: {m_Charges}/{MaxCharges}).");
			from.PlaySound(0x1ED);
		}

		public override void AddNameProperties(ObjectPropertyList list)
		{
			base.AddNameProperties(list);
			list.Add(1060658, "Заряды\t{0}/{1}", m_Charges, MaxCharges);
			list.Add(1060659, "Катализатор Лунных Врат\tЦентр Пентаграммы");
		}

		// Проверка наличия SoulForge в радиусе range тайлов от игрока
		public static bool IsNearSoulForge(Mobile from, int range)
		{
			if (from == null || from.Map == null || from.Map == Map.Internal)
				return false;

			IPooledEnumerable eable = from.Map.GetItemsInRange(from.Location, range);

			foreach (Item item in eable)
			{
				// Проверка как самого аддона, так и его отдельных компонентов (включая Queen's Soulforge)
				if (item is SoulForge || (item is AddonComponent ac && ac.Addon is SoulForge))
				{
					eable.Free();
					return true;
				}
			}

			eable.Free();
			return false;
		}

		private class ChargeTarget : Target
		{
			private readonly OrbOfTheMoons m_Orb;

			public ChargeTarget(OrbOfTheMoons orb) : base(2, false, TargetFlags.None)
			{
				m_Orb = orb;
			}

			protected override void OnTarget(Mobile from, object targeted)
			{
				if (m_Orb == null || m_Orb.Deleted)
					return;

				if (!m_Orb.IsChildOf(from.Backpack) && !from.InRange(m_Orb.GetWorldLocation(), 2))
				{
					from.SendLocalizedMessage(500446);
					return;
				}

				if (!IsNearSoulForge(from, 3))
				{
					from.SendMessage(33, "Вы отошли слишком далеко от SoulForge! Зарядка невозможна.");
					return;
				}

				if (targeted is KotlPowerCore core)
				{
					if (!core.IsChildOf(from.Backpack))
					{
						from.SendMessage(33, "Kotl Power Core должен находиться в вашем рюкзаке.");
						return;
					}

					if (m_Orb.Charges >= MaxCharges)
					{
						from.SendMessage(1154, "Лунный шар уже заряжен на максимум.");
						return;
					}

					core.Consume(); // Поглощаем 1 Kotl Power Core
					m_Orb.Charges = MaxCharges; // Добавляем 1 заряд (можно изменить на MaxCharges, если 1 ядро заряжает полностью)

					from.SendMessage(1154, $"Энергия Kotl Power Core перетекает в шар! Текущий заряд: {m_Orb.Charges}/{MaxCharges}.");
					from.PlaySound(0x208);
					from.FixedParticles(0x376A, 9, 32, 5005, EffectLayer.Waist);
				}
				else
				{
					from.SendMessage(33, "Для зарядки шара необходимо выбрать Kotl Power Core.");
				}
			}
		}

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(1); // Версия сериализации увеличена до 1
			writer.Write(m_Charges);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();

			switch (version)
			{
				case 1:
				{
					m_Charges = reader.ReadInt();
					break;
				}
			}
		}
	}
}
