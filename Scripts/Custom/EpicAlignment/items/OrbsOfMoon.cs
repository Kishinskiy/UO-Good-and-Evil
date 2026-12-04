using System;
using System.Collections.Generic;
using Server;
using Server.ContextMenus;
using Server.Items;
using Server.Mobiles;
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

		// Добавляем пункт "Activate" в контекстное меню при одиночном клике
		public override void GetContextMenuEntries(Mobile from, List<ContextMenuEntry> list)
		{
			base.GetContextMenuEntries(from, list);

			if (from.Alive && (IsChildOf(from.Backpack) || from.InRange(GetWorldLocation(), 2)))
			{
				list.Add(new ActivateOrbEntry(from, this));
			}
		}

		private class ActivateOrbEntry : ContextMenuEntry
		{
			private readonly Mobile m_From;
			private readonly OrbOfTheMoons m_Orb;

			// 3006114 — стандартный cliloc для слова "Activate"
			public ActivateOrbEntry(Mobile from, OrbOfTheMoons orb) : base(3006114, 2)
			{
				m_From = from;
				m_Orb = orb;

				// Делаем пункт неактивным (серым), если зарядов 0
				Enabled = orb != null && !orb.Deleted && orb.Charges > 0;
			}

			public override void OnClick()
			{
				if (m_Orb == null || m_Orb.Deleted || m_From == null || !m_From.CheckAlive())
					return;

				if (!m_Orb.IsChildOf(m_From.Backpack) && !m_From.InRange(m_Orb.GetWorldLocation(), 2))
				{
					m_From.SendLocalizedMessage(500446); // That is too far away.
					return;
				}

				m_Orb.ActivateMoongate(m_From);
			}
		}

		// Логика создания Лунных врат перед игроком
		public void ActivateMoongate(Mobile from)
		{
			if (m_Charges <= 0)
			{
				from.SendMessage(33, "Лунный шар разряжен. Для зарядки встаньте рядом с SoulForge и используйте Kotl Power Core.");
				return;
			}

			if (from.Map == null || from.Map == Map.Internal)
				return;

			// Вычисляем координаты на 1 тайл перед игроком по направлению его взгляда
			int x = from.X;
			int y = from.Y;
			Movement.Movement.Offset(from.Direction, ref x, ref y);
			int z = from.Map.GetAverageZ(x, y);
			Point3D gateLoc = new Point3D(x, y, z);

			// Проверяем, можно ли поставить врата в эту точку (нет ли стены/препятствия)
			if (!from.Map.CanFit(gateLoc, 16, false, false))
			{
				from.SendMessage(33, "Перед вами недостаточно свободного места для открытия Лунных врат.");
				return;
			}

			// Тратим 1 заряд
			Charges--;

			// Создаём стандартные общественные лунные врата (PublicMoongate) на 30 секунд
			TemporaryAvatarMoongate gate = new TemporaryAvatarMoongate(TimeSpan.FromSeconds(30));
			gate.MoveToWorld(gateLoc, from.Map);

			from.SendMessage(1154, $"Лунный шар вспыхивает, открывая врата! Осталось зарядов: {m_Charges}/{MaxCharges}.");
			from.PlaySound(0x20E);
			Effects.SendLocationParticles(EffectItem.Create(gateLoc, from.Map, EffectItem.DefaultDuration), 0x376A, 9, 32, 5008);
		}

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
		}

		// Проверка наличия SoulForge в радиусе range тайлов от игрока
		public static bool IsNearSoulForge(Mobile from, int range)
		{
			if (from == null || from.Map == null || from.Map == Map.Internal)
				return false;

			IPooledEnumerable eable = from.Map.GetItemsInRange(from.Location, range);

			foreach (Item item in eable)
			{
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

					core.Consume();
					m_Orb.Charges = MaxCharges;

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
			writer.Write(1);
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

	// Временные общественные лунные врата с меню выбора городов
	public class TemporaryAvatarMoongate : PublicMoongate
	{
		private Timer m_DeleteTimer;

		public TemporaryAvatarMoongate(TimeSpan duration) : base()
		{
			Hue = 1154;
			Name = "Лунные врата Аватара";

			m_DeleteTimer = Timer.DelayCall(duration, () =>
			{
				if (!Deleted)
					Delete();
			});
		}

		public TemporaryAvatarMoongate(Serial serial) : base(serial) { }

		public override void OnDelete()
		{
			if (m_DeleteTimer != null)
			{
				m_DeleteTimer.Stop();
				m_DeleteTimer = null;
			}

			base.OnDelete();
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
			Delete(); // Удаляем временные врата при рестарте сервера
		}
	}
}
