using System;
using Server.Items;
using Server.Mobiles;

namespace Server.Misc
{
	public class SkillCapLootHook
	{
		public static void Initialize()
		{
			EventSink.CreatureDeath += OnCreatureDeath;
		}

		private static void OnCreatureDeath(CreatureDeathEventArgs e)
		{
			BaseCreature bc = e.Creature as BaseCreature;
			Container corpse = e.Corpse;

			if (bc == null || corpse == null || bc.Controlled || bc.Summoned)
				return;

			double chance = 0.0;

			if (bc.IsParagon)
			{
				chance = Config.Get("PlayerCaps.ParagonScrollDropChance", 0.03);
			}

			if (bc is BaseChampion || bc is BasePeerless || bc.Fame >= 24000)
			{
				chance = Math.Max(chance, Config.Get("PlayerCaps.BossScrollDropChance", 0.15));
			}
			else if (bc.Fame >= 15000)
			{
				chance = Math.Max(chance, Config.Get("PlayerCaps.MiniBossScrollDropChance", 0.04));
			}

			if (chance > 0 && Utility.RandomDouble() < chance)
			{
				corpse.DropItem(SkillCapScroll.CreateRandomScroll());
			}
		}
	}
}
