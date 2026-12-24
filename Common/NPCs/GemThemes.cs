using System.Collections.Generic;
using RPGLeveling.Content.Imbues;
using Terraria;
using Terraria.ID;

namespace RPGLeveling.Common.NPCs
{
	/// <summary>
	/// Damar (24 Dec): enemies drop gems that suit them. Any enemy can still drop any gem, but the gems of its family
	/// are weighted up (config ThemedGemWeightPercent). Families are found from the enemy's internal name, so variants
	/// (Big Skeleton, Spiked Jungle Slime...) and modded enemies with fitting names join in. First match wins.
	/// </summary>
	public static class GemThemes
	{
		private static readonly (string[] Words, ImbueType[] Gems)[] Families =
		{
			(new[] { "Vampire", "Bat", "Chupacabra", "Blood", "Drippler", "Leech" }, new[] { ImbueType.Lifesteal, ImbueType.HealingReceived }),
			(new[] { "Skeleton", "Bone", "Granite", "Armored", "Paladin", "Mummy", "Possessed" }, new[] { ImbueType.DamageReduction, ImbueType.Defense }),
			(new[] { "Slime" }, new[] { ImbueType.LifeRegen, ImbueType.MaxLife }),
			(new[] { "Zombie", "Ghoul", "Corpse" }, new[] { ImbueType.MaxLife, ImbueType.Thorns }),
			(new[] { "Eye", "Servant" }, new[] { ImbueType.Crit, ImbueType.CritDamage }),
			(new[] { "Caster", "Mage", "Necromancer", "Diabolist", "Sorcerer", "Tim", "Nebula", "Wizard", "Shaman" }, new[] { ImbueType.MaxMana, ImbueType.Damage }),
			(new[] { "Harpy", "Bird", "Wyvern", "Moth", "Bee", "Hornet", "Pixie", "Fly" }, new[] { ImbueType.MoveSpeed, ImbueType.AttackSpeed }),
			(new[] { "Worm", "Digger", "Devourer", "Tomb", "Crawler", "Burrower", "Mole" }, new[] { ImbueType.MiningSpeed, ImbueType.Reach }),
			(new[] { "Shark", "Fish", "Piranha", "Crab", "Jelly", "Squid", "Arapaima", "Angler", "Eel" }, new[] { ImbueType.FishingPower, ImbueType.Luck }),
			(new[] { "Spider", "Recluse", "Cactus", "Antlion", "Thorn", "ManEater", "Snatcher", "Spike" }, new[] { ImbueType.Thorns, ImbueType.Damage }),
			(new[] { "Wolf", "Unicorn", "Minotaur", "Yeti", "Rock", "Golem", "Giant", "Brute" }, new[] { ImbueType.Knockback, ImbueType.FlatDamage }),
			(new[] { "Ghost", "Wraith", "Poltergeist", "Reaper", "Spirit", "Phantom", "Pumpking" }, new[] { ImbueType.Experience, ImbueType.Luck }),
		};

		private static readonly Dictionary<int, ImbueType[]> cache = new();

		/// <summary>The gem types this enemy is themed to, or null.</summary>
		public static ImbueType[] For(NPC npc)
		{
			if (cache.TryGetValue(npc.type, out var hit))
				return hit;
			string name = npc.ModNPC?.Name ?? (NPCID.Search.TryGetName(npc.type, out string n) ? n : "");
			ImbueType[] found = null;
			foreach (var (words, gems) in Families)
			{
				foreach (string w in words)
					if (name.Contains(w))
					{
						found = gems;
						break;
					}
				if (found != null)
					break;
			}
			cache[npc.type] = found;
			return found;
		}
	}
}
