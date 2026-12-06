using System;
using System.Collections.Generic;
using Server;
using Server.Engines.Harvest;
using Server.Items;
using Server.Mobiles;
using Server.Regions;
using Server.Targeting;

namespace Server.Custom.BotNPC.Abilities
{
	public static class BotMiningAbility
	{
		private class MiningState
		{
			public Point3D TownExitTarget = Point3D.Zero;
			public Point3D TargetVein = Point3D.Zero;
			public Point3D LastPos = Point3D.Zero;
			public int StuckTicks = 0;

			public DateTime NextSwing = DateTime.MinValue;
			public DateTime SearchCooldown = DateTime.MinValue;
			public Dictionary<Point2D, DateTime> BlockedPoints = new Dictionary<Point2D, DateTime>();
			public int SwingsAtCurrentVein = 0;
		}

		private static readonly Dictionary<Serial, MiningState> _states = new Dictionary<Serial, MiningState>();

		private static MiningState GetState(Mobile bot)
		{
			if (!_states.TryGetValue(bot.Serial, out MiningState state))
			{
				state = new MiningState();
				_states[bot.Serial] = state;
			}

			return state;
		}

		public static void EnsurePickaxe(BaseCreature bot)
		{
			if (bot == null || bot.Backpack == null)
				return;

			Item held = bot.FindItemOnLayer(Layer.OneHanded);
			if (held is Pickaxe)
				return;

			Pickaxe packPick = bot.Backpack.FindItemByType<Pickaxe>();
			if (packPick == null)
			{
				packPick = new Pickaxe();
				bot.Backpack.DropItem(packPick);
			}
		}

		// Проверяем, находится ли точка внутри города или охраняемой зоны
		public static bool IsInsideTown(Point3D loc, Map map)
		{
			if (map == null || map == Map.Internal)
				return false;

			Region reg = Region.Find(loc, map);
			if (reg == null)
				return false;

			return reg.IsPartOf(typeof(TownRegion)) || reg.IsPartOf(typeof(GuardedRegion));
		}

		public static void Process(BaseCreature bot, int searchRange = 30)
		{
			if (bot == null || bot.Deleted || !bot.Alive || bot.Backpack == null)
			{
				if (bot != null)
					_states.Remove(bot.Serial);
				return;
			}

			// Если бот вступил в бой — прекращаем копание и возвращаем оружие в руки
			if (bot.Combatant != null)
			{
				EquipCombatWeapon(bot);
				return;
			}

			MiningState state = GetState(bot);
			DateTime now = DateTime.UtcNow;

			// 1. Проверка перегруза (если вес >= 85%, возвращаемся к ближайшей кузнице для переплавки)
			if (bot.TotalWeight >= (bot.MaxWeight * 0.85))
			{
				TrySmeltNearby(bot);
				return;
			}

			// 2. Если бот находится в городе — сначала ищем выход за его пределы
			if (IsInsideTown(bot.Location, bot.Map))
			{
				state.TargetVein = Point3D.Zero; // Сбрасываем городские камни

				if (state.TownExitTarget == Point3D.Zero || !IsInsideTown(bot.Location, bot.Map))
				{
					if (now < state.SearchCooldown)
						return;

					state.TownExitTarget = FindExitFromTown(bot, state);
					if (state.TownExitTarget == Point3D.Zero)
					{
						state.SearchCooldown = now + TimeSpan.FromSeconds(5.0);
						return;
					}
				}

				// Идем к точке выхода за пределы города
				if (bot.GetDistanceToSqrt(state.TownExitTarget) > 2.0)
				{
					if (CheckIfStuck(bot, state, state.TownExitTarget, now))
						state.TownExitTarget = Point3D.Zero;
					else
						bot.AIObject?.MoveTo(new LandTarget(state.TownExitTarget, bot.Map), false, 1);

					return;
				}

				state.TownExitTarget = Point3D.Zero;
			}
			else
			{
				state.TownExitTarget = Point3D.Zero;
			}

			EnsurePickaxe(bot);

			// 3. Бот за пределами города — ищем ближайшую горную жилу
			if (state.TargetVein == Point3D.Zero)
			{
				if (now < state.SearchCooldown)
					return;

				state.TargetVein = FindNearestVein(bot, state, searchRange);
				state.SwingsAtCurrentVein = 0;

				if (state.TargetVein == Point3D.Zero)
				{
					// Если рядом гор нет — делаем случайный переход в сторону, чтобы исследовать местность
					Point3D wanderTarget = FindExplorePointOutsideTown(bot, state);
					if (wanderTarget != Point3D.Zero)
						bot.AIObject?.MoveTo(new LandTarget(wanderTarget, bot.Map), false, 1);

					state.SearchCooldown = now + TimeSpan.FromSeconds(4.0);
					return;
				}
			}

			// 4. Подходим к выбранной жиле
			double dist = bot.GetDistanceToSqrt(state.TargetVein);
			if (dist > 2.0)
			{
				if (CheckIfStuck(bot, state, state.TargetVein, now))
					state.TargetVein = Point3D.Zero;
				else
					bot.AIObject?.MoveTo(new LandTarget(state.TargetVein, bot.Map), false, 1);

				return;
			}

			// 5. Добываем руду
			if (now < state.NextSwing)
				return;

			state.NextSwing = now + TimeSpan.FromSeconds(2.0);
			bot.Direction = bot.GetDirectionTo(state.TargetVein);

			EquipPickaxe(bot);

			bot.Animate(11, 5, 1, true, false, 0);
			bot.PlaySound(Utility.RandomBool() ? 0x125 : 0x126);

			state.SwingsAtCurrentVein++;

			double miningSkill = bot.Skills[SkillName.Mining].Value;
			if (Utility.RandomDouble() < Math.Max(0.25, miningSkill / 110.0))
			{
				BaseOre ore = CreateOreBySkill(miningSkill);
				if (ore != null)
				{
					bot.Backpack.DropItem(ore);
				}
			}

			if (state.SwingsAtCurrentVein >= Utility.RandomMinMax(5, 8))
			{
				Point2D key = new Point2D(state.TargetVein.X, state.TargetVein.Y);
				state.BlockedPoints[key] = now + TimeSpan.FromMinutes(5.0);
				state.TargetVein = Point3D.Zero;
			}
		}

		// Поиск ближайшей проходимой точки за границами города
		private static Point3D FindExitFromTown(BaseCreature bot, MiningState state)
		{
			Map map = bot.Map;
			if (map == null || map == Map.Internal)
				return Point3D.Zero;

			DateTime now = DateTime.UtcNow;

			// Сканируем расширяющимися кольцами от 15 до 130 тайлов от текущей позиции
			for (int radius = 15; radius <= 130; radius += 10)
			{
				Point3D bestExit = Point3D.Zero;
				double bestDist = double.MaxValue;

				for (int angle = 0; angle < 360; angle += 15)
				{
					double rad = angle * Math.PI / 180.0;
					int tx = bot.X + (int)Math.Round(Math.Cos(rad) * radius);
					int ty = bot.Y + (int)Math.Round(Math.Sin(rad) * radius);

					Point2D p2d = new Point2D(tx, ty);
					if (state.BlockedPoints.TryGetValue(p2d, out DateTime exp) && now < exp)
						continue;

					int tz = map.GetAverageZ(tx, ty);
					Point3D candidate = new Point3D(tx, ty, tz);

					if (!IsInsideTown(candidate, map) && map.CanSpawnMobile(tx, ty, tz))
					{
						double d = bot.GetDistanceToSqrt(candidate);
						if (d < bestDist)
						{
							bestDist = d;
							bestExit = candidate;
						}
					}
				}

				if (bestExit != Point3D.Zero)
					return bestExit;
			}

			return Point3D.Zero;
		}

		// Поиск точки для прогулки за городом, если в радиусе 30 тайлов еще не видно скал
		private static Point3D FindExplorePointOutsideTown(BaseCreature bot, MiningState state)
		{
			Map map = bot.Map;
			for (int attempt = 0; attempt < 12; attempt++)
			{
				int tx = bot.X + Utility.RandomMinMax(-25, 25);
				int ty = bot.Y + Utility.RandomMinMax(-25, 25);
				int tz = map.GetAverageZ(tx, ty);
				Point3D candidate = new Point3D(tx, ty, tz);

				if (!IsInsideTown(candidate, map) && map.CanSpawnMobile(tx, ty, tz))
					return candidate;
			}

			return Point3D.Zero;
		}

		private static bool CheckIfStuck(BaseCreature bot, MiningState state, Point3D target, DateTime now)
		{
			if (bot.Location == state.LastPos)
			{
				state.StuckTicks++;
				if (state.StuckTicks >= 8)
				{
					state.BlockedPoints[new Point2D(target.X, target.Y)] = now + TimeSpan.FromMinutes(2.0);
					state.StuckTicks = 0;
					return true;
				}
			}
			else
			{
				state.LastPos = bot.Location;
				state.StuckTicks = 0;
			}

			return false;
		}

		private static void EquipPickaxe(BaseCreature bot)
		{
			Item oneHand = bot.FindItemOnLayer(Layer.OneHanded);
			if (oneHand is Pickaxe)
				return;

			if (oneHand != null)
				bot.Backpack.DropItem(oneHand);

			Item twoHand = bot.FindItemOnLayer(Layer.TwoHanded);
			if (twoHand != null)
				bot.Backpack.DropItem(twoHand);

			Item pick = bot.Backpack.FindItemByType(typeof(Pickaxe));
			if (pick != null)
				bot.EquipItem(pick);
		}

		private static void EquipCombatWeapon(BaseCreature bot)
		{
			Item oneHand = bot.FindItemOnLayer(Layer.OneHanded);
			if (oneHand is Pickaxe)
			{
				bot.Backpack.DropItem(oneHand);

				Item weapon = bot.Backpack.FindItemByType(typeof(BaseWeapon));
				if (weapon != null && !(weapon is Pickaxe))
					bot.EquipItem(weapon);

				Item shield = bot.Backpack.FindItemByType(typeof(BaseShield));
				if (shield != null)
					bot.EquipItem(shield);
			}
		}

		private static Point3D FindNearestVein(BaseCreature bot, MiningState state, int range)
		{
			Map map = bot.Map;
			if (map == null || map == Map.Internal)
				return Point3D.Zero;
			DateTime now = DateTime.UtcNow;
			Point3D bestPoint = Point3D.Zero;
			double bestDist = double.MaxValue;
			int[] validTiles = Mining.System.OreAndStone.Tiles;
			for (int x = bot.X - range; x <= bot.X + range; x++)
			{
				for (int y = bot.Y - range; y <= bot.Y + range; y++)
				{
					Point2D p2d = new Point2D(x, y);
					if (state.BlockedPoints.TryGetValue(p2d, out DateTime expire) && now < expire)
						continue;
					LandTile land = map.Tiles.GetLandTile(x, y);
					Point3D landPoint = new Point3D(x, y, land.Z);
					if (Math.Abs(land.Z - bot.Z) <= 16 && !IsInsideTown(landPoint, map) &&
					    IsMiningTile(land.ID, validTiles))
					{
						double d = bot.GetDistanceToSqrt(p2d);
						if (d < bestDist)
						{
							bestDist = d;
							bestPoint = landPoint;
						}
					}

					StaticTile[] statics = map.Tiles.GetStaticTiles(x, y, true);
					for (int i = 0; i < statics.Length; i++)
					{
						Point3D staticPoint = new Point3D(x, y, statics[i].Z);
						if (Math.Abs(statics[i].Z - bot.Z) <= 16 && !IsInsideTown(staticPoint, map) &&
						    IsMiningTile(statics[i].ID | 0x4000, validTiles))
						{
							double d = bot.GetDistanceToSqrt(p2d);
							if (d < bestDist)
							{
								bestDist = d;
								bestPoint = staticPoint;
							}
						}
					}
				}
			}

			return bestPoint;
		}

		private static bool IsMiningTile(int tileID, int[] validTiles)
		{
			for (int i = 0; i < validTiles.Length; i++)
			{
				if (validTiles[i] == tileID)
					return true;
			}

			return false;
		}

		private static BaseOre CreateOreBySkill(double skill)
		{
			int amount = Utility.RandomMinMax(2, 5);
			double roll = Utility.RandomDouble();
			if (skill >= 99.0 && roll < 0.08) return new ValoriteOre(amount);
			if (skill >= 95.0 && roll < 0.14) return new VeriteOre(amount);
			if (skill >= 90.0 && roll < 0.22) return new AgapiteOre(amount);
			if (skill >= 85.0 && roll < 0.32) return new GoldOre(amount);
			if (skill >= 80.0 && roll < 0.45) return new BronzeOre(amount);
			if (skill >= 75.0 && roll < 0.60) return new CopperOre(amount);
			if (skill >= 70.0 && roll < 0.75) return new ShadowIronOre(amount);
			if (skill >= 65.0 && roll < 0.88) return new DullCopperOre(amount);
			return new IronOre(amount);
		}

		private static void TrySmeltNearby(BaseCreature bot)
		{
			IPooledEnumerable items = bot.Map.GetItemsInRange(bot.Location, 25);
			Item nearestForge = null;
			double bestDist = double.MaxValue;
			foreach (Item item in items)
			{
				if (item.GetType().Name.IndexOf("Forge", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					double d = bot.GetDistanceToSqrt(item);
					if (d < bestDist)
					{
						bestDist = d;
						nearestForge = item;
					}
				}
			}

			items.Free();
			if (nearestForge == null)
				return;
			if (bestDist > 2.0)
			{
				bot.AIObject?.MoveTo(nearestForge, false, 1);
				return;
			}

			Item[] ores = bot.Backpack.FindItemsByType(typeof(BaseOre));
			foreach (Item item in ores)
			{
				if (item is BaseOre ore)
				{
					BaseIngot ingot = ore.GetIngot();
					ingot.Amount = ore.Amount * 2;
					ore.Delete();
					bot.Backpack.DropItem(ingot);
					bot.PlaySound(0x2B);
				}
			}
		}
	}
}
