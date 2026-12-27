using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Abilities
{
	public enum PetFx { Defense, DamageReduction, MaxLife, LifeRegen, MaxMana, ManaCost, Crit, Thorns, Move, Jump, Flight, SafeFall, Breath, LavaTime, Mining, Building, Reach, Grab, Fishing, Luck, Immune, NightVision, Danger }

	public enum PetWhen { Always, Day, Night, Water, Snow, Desert, Jungle, Evil, Mushroom, Dungeon, Underground }

	/// <summary>One small bonus from a pet. For Immune, Value is the debuff's type.</summary>
	public readonly record struct PetBonus(PetFx Fx, float Value, PetWhen When = PetWhen.Always)
	{
		public bool Active(Player p) => When switch
		{
			PetWhen.Day => Main.dayTime,
			PetWhen.Night => !Main.dayTime,
			PetWhen.Water => p.wet && !p.lavaWet && !p.honeyWet,
			PetWhen.Snow => p.ZoneSnow,
			PetWhen.Desert => p.ZoneDesert || p.ZoneUndergroundDesert,
			PetWhen.Jungle => p.ZoneJungle,
			PetWhen.Evil => p.ZoneCorrupt || p.ZoneCrimson,
			PetWhen.Mushroom => p.ZoneGlowshroom,
			PetWhen.Dungeon => p.ZoneDungeon,
			PetWhen.Underground => p.ZoneDirtLayerHeight || p.ZoneRockLayerHeight || p.ZoneUnderworldHeight,
			_ => true,
		};

		private static string Percent(float v) => $"+{Math.Round(v * 100f)}%";

		public string Text => (Fx switch
		{
			PetFx.Defense => $"+{Value} defense",
			PetFx.DamageReduction => $"{Math.Round(Value * 100f)}% less damage taken",
			PetFx.MaxLife => $"+{Value} max life",
			PetFx.LifeRegen => $"+{Value / 2f} life per second",
			PetFx.MaxMana => $"+{Value} max mana",
			PetFx.ManaCost => $"{Math.Round(Value * 100f)}% less mana used",
			PetFx.Crit => $"+{Value}% critical strike chance",
			PetFx.Thorns => $"attackers take {Math.Round(Value * 100f)}% of their damage back",
			PetFx.Move => Percent(Value) + " movement speed",
			PetFx.Jump => Percent(Value) + " jump speed",
			PetFx.Flight => Percent(Value) + " flight time",
			PetFx.SafeFall => $"fall {Value} tiles further without damage",
			PetFx.Breath => Percent(Value) + " breath",
			PetFx.LavaTime => $"+{Value} s in lava without damage",
			PetFx.Mining => Percent(Value) + " mining speed",
			PetFx.Building => Percent(Value) + " block placement speed",
			PetFx.Reach => $"+{Value} tile{(Value == 1 ? "" : "s")} of block reach",
			PetFx.Grab => $"pick items up from {Value} tiles further away",
			PetFx.Fishing => $"+{Value} fishing power",
			PetFx.Luck => $"+{Value:0.00} luck",
			PetFx.Immune => $"immune to {Lang.GetBuffName((int)Value)}",
			PetFx.NightVision => "see better in the dark",
			PetFx.Danger => "traps and other dangers are highlighted",
			_ => "",
		}) + When switch
		{
			PetWhen.Always => "",
			PetWhen.Day => " during the day",
			PetWhen.Night => " at night",
			PetWhen.Water => " in water",
			PetWhen.Snow => " in the snow",
			PetWhen.Desert => " in the desert",
			PetWhen.Jungle => " in the jungle",
			PetWhen.Evil => " in the Corruption or Crimson",
			PetWhen.Mushroom => " in glowing mushroom areas",
			PetWhen.Dungeon => " in the Dungeon",
			PetWhen.Underground => " underground",
			_ => "",
		};
	}

	/// <summary>Tamer (Damar): every pet and light pet has its own small bonus, utility for light pets. No weapon damage.</summary>
	public static class PetData
	{
		/// <summary>For pets this list doesn't know, such as ones from other mods.</summary>
		public static readonly PetBonus[] AnyPet = { new(PetFx.Defense, 1) };
		public static readonly PetBonus[] AnyLightPet = { new(PetFx.Move, 0.03f) };

		public static readonly Dictionary<int, PetBonus[]> Of = new()
		{
			[BuffID.PetBunny] = B(new PetBonus(PetFx.Jump, 0.10f)),
			[BuffID.BabyPenguin] = B(new PetBonus(PetFx.Move, 0.08f, PetWhen.Snow)),
			[BuffID.PetTurtle] = B(new PetBonus(PetFx.Defense, 2), new(PetFx.Breath, 0.25f)),
			[BuffID.BabyEater] = B(new PetBonus(PetFx.Defense, 4, PetWhen.Evil)),
			[BuffID.BabySkeletronHead] = B(new PetBonus(PetFx.Defense, 4, PetWhen.Dungeon)),
			[BuffID.BabyHornet] = B(new PetBonus(PetFx.Immune, BuffID.Poisoned)),
			[BuffID.TikiSpirit] = B(new PetBonus(PetFx.LifeRegen, 2, PetWhen.Jungle)),
			[BuffID.PetLizard] = B(new PetBonus(PetFx.Defense, 4, PetWhen.Jungle)),
			[BuffID.PetParrot] = B(new PetBonus(PetFx.Flight, 0.08f)),
			[BuffID.BabyTruffle] = B(new PetBonus(PetFx.LifeRegen, 2, PetWhen.Mushroom)),
			[BuffID.PetSapling] = B(new PetBonus(PetFx.LifeRegen, 1, PetWhen.Day)),
			[BuffID.BabyDinosaur] = B(new PetBonus(PetFx.Defense, 3)),
			[BuffID.EyeballSpring] = B(new PetBonus(PetFx.Jump, 0.06f), new(PetFx.SafeFall, 5)),
			[BuffID.BabySnowman] = B(new PetBonus(PetFx.Immune, BuffID.Chilled)),
			[BuffID.PetSpider] = B(new PetBonus(PetFx.Move, 0.08f, PetWhen.Underground)),
			[BuffID.Squashling] = B(new PetBonus(PetFx.LifeRegen, 1, PetWhen.Night)),
			[BuffID.BlackCat] = B(new PetBonus(PetFx.Luck, 0.05f)),
			[BuffID.CursedSapling] = B(new PetBonus(PetFx.Thorns, 0.15f)),
			[BuffID.Puppy] = B(new PetBonus(PetFx.Grab, 3)),
			[BuffID.BabyGrinch] = B(new PetBonus(PetFx.Crit, 2)),
			[BuffID.ZephyrFish] = B(new PetBonus(PetFx.Fishing, 5)),
			[BuffID.MiniMinotaur] = B(new PetBonus(PetFx.DamageReduction, 0.02f, PetWhen.Underground)),
			[BuffID.BabyFaceMonster] = B(new PetBonus(PetFx.LifeRegen, 2, PetWhen.Evil)),
			[BuffID.CompanionCube] = B(new PetBonus(PetFx.MaxLife, 10)),
			[BuffID.PetDD2Gato] = B(new PetBonus(PetFx.Flight, 0.05f), new(PetFx.SafeFall, 5)),
			[BuffID.PetDD2Dragon] = B(new PetBonus(PetFx.Immune, BuffID.OnFire)),
			[BuffID.UpbeatStar] = B(new PetBonus(PetFx.MaxMana, 20)),
			[BuffID.SugarGlider] = B(new PetBonus(PetFx.SafeFall, 15)),
			[BuffID.SharkPup] = B(new PetBonus(PetFx.Breath, 0.50f)),
			[BuffID.BabyRedPanda] = B(new PetBonus(PetFx.Move, 0.04f), new(PetFx.Jump, 0.04f)),
			[BuffID.BabyImp] = B(new PetBonus(PetFx.LavaTime, 1)),
			[BuffID.LilHarpy] = B(new PetBonus(PetFx.Flight, 0.10f)),
			[BuffID.FennecFox] = B(new PetBonus(PetFx.Move, 0.08f, PetWhen.Desert)),
			[BuffID.GlitteryButterfly] = B(new PetBonus(PetFx.Flight, 0.05f), new(PetFx.Luck, 0.02f)),
			[BuffID.Plantero] = B(new PetBonus(PetFx.MaxLife, 5), new(PetFx.Thorns, 0.05f)),
			[BuffID.DynamiteKitten] = B(new PetBonus(PetFx.Mining, 0.05f)),
			[BuffID.BabyWerewolf] = B(new PetBonus(PetFx.Move, 0.05f, PetWhen.Night), new(PetFx.Defense, 2, PetWhen.Night)),
			[BuffID.ShadowMimic] = B(new PetBonus(PetFx.Luck, 0.03f), new(PetFx.Defense, 1)),
			[BuffID.VoltBunny] = B(new PetBonus(PetFx.Move, 0.06f)),
			[BuffID.KingSlimePet] = B(new PetBonus(PetFx.Jump, 0.08f), new(PetFx.SafeFall, 5)),
			[BuffID.EyeOfCthulhuPet] = B(new PetBonus(PetFx.Move, 0.08f, PetWhen.Night)),
			[BuffID.EaterOfWorldsPet] = B(new PetBonus(PetFx.Mining, 0.04f), new(PetFx.Defense, 1)),
			[BuffID.BrainOfCthulhuPet] = B(new PetBonus(PetFx.Immune, BuffID.Confused)),
			[BuffID.SkeletronPet] = B(new PetBonus(PetFx.Defense, 4, PetWhen.Night)),
			[BuffID.QueenBeePet] = B(new PetBonus(PetFx.LifeRegen, 1)),
			[BuffID.DestroyerPet] = B(new PetBonus(PetFx.DamageReduction, 0.01f), new(PetFx.Defense, 1)),
			[BuffID.TwinsPet] = B(new PetBonus(PetFx.Flight, 0.06f), new(PetFx.Move, 0.03f)),
			[BuffID.SkeletronPrimePet] = B(new PetBonus(PetFx.Defense, 4)),
			[BuffID.PlanteraPet] = B(new PetBonus(PetFx.Thorns, 0.10f), new(PetFx.LifeRegen, 1, PetWhen.Jungle)),
			[BuffID.DukeFishronPet] = B(new PetBonus(PetFx.Fishing, 3), new(PetFx.Defense, 3, PetWhen.Water)),
			[BuffID.LunaticCultistPet] = B(new PetBonus(PetFx.MaxMana, 10), new(PetFx.ManaCost, 0.02f)),
			[BuffID.MoonLordPet] = B(new PetBonus(PetFx.MaxLife, 10), new(PetFx.MaxMana, 10)),
			[BuffID.EverscreamPet] = B(new PetBonus(PetFx.Defense, 4, PetWhen.Snow)),
			[BuffID.IceQueenPet] = B(new PetBonus(PetFx.Immune, BuffID.Frostburn)),
			[BuffID.MartianPet] = B(new PetBonus(PetFx.Move, 0.08f)),
			[BuffID.DD2OgrePet] = B(new PetBonus(PetFx.MaxLife, 15)),
			[BuffID.DD2BetsyPet] = B(new PetBonus(PetFx.Flight, 0.12f)),
			[BuffID.QueenSlimePet] = B(new PetBonus(PetFx.Jump, 0.06f), new(PetFx.Flight, 0.06f)),
			[BuffID.BerniePet] = B(new PetBonus(PetFx.Immune, BuffID.Darkness)),
			[BuffID.GlommerPet] = B(new PetBonus(PetFx.MaxMana, 10), new(PetFx.LifeRegen, 1, PetWhen.Night)),
			[BuffID.DeerclopsPet] = B(new PetBonus(PetFx.Immune, BuffID.Slow)),
			[BuffID.PigPet] = B(new PetBonus(PetFx.Immune, BuffID.Weak)),
			[BuffID.ChesterPet] = B(new PetBonus(PetFx.Grab, 2), new(PetFx.Luck, 0.02f)),
			[BuffID.DualSlimePet] = B(new PetBonus(PetFx.Jump, 0.08f), new(PetFx.Flight, 0.04f)),
			[BuffID.JunimoPet] = B(new PetBonus(PetFx.Grab, 2), new(PetFx.LifeRegen, 1, PetWhen.Day)),
			[BuffID.BlueChickenPet] = B(new PetBonus(PetFx.SafeFall, 10), new(PetFx.Luck, 0.02f)),
			[BuffID.Spiffo] = B(new PetBonus(PetFx.Immune, BuffID.Bleeding)),
			[BuffID.CavelingGardener] = B(new PetBonus(PetFx.Mining, 0.04f), new(PetFx.Defense, 2, PetWhen.Underground)),
			[BuffID.DirtiestBlock] = B(new PetBonus(PetFx.Building, 0.10f)),

			// Light pets: utility only (Damar).
			[BuffID.ShadowOrb] = B(new PetBonus(PetFx.Danger, 1)),
			[BuffID.CrimsonHeart] = B(new PetBonus(PetFx.Grab, 4)),
			[BuffID.FairyBlue] = B(new PetBonus(PetFx.Fishing, 4)),
			[BuffID.FairyRed] = B(new PetBonus(PetFx.Fishing, 4)),
			[BuffID.FairyGreen] = B(new PetBonus(PetFx.Fishing, 4)),
			[BuffID.Wisp] = B(new PetBonus(PetFx.Move, 0.05f)),
			[BuffID.MagicLantern] = B(new PetBonus(PetFx.Mining, 0.08f)),
			[BuffID.SuspiciousTentacle] = B(new PetBonus(PetFx.Move, 0.05f), new(PetFx.Grab, 2)),
			[BuffID.PetDD2Ghost] = B(new PetBonus(PetFx.Reach, 1)),
			[BuffID.GolemPet] = B(new PetBonus(PetFx.Mining, 0.05f), new(PetFx.Building, 0.10f)),
			[BuffID.FairyQueenPet] = B(new PetBonus(PetFx.Flight, 0.08f), new(PetFx.SafeFall, 10)),
			[BuffID.PumpkingPet] = B(new PetBonus(PetFx.NightVision, 1)),
		};

		private static PetBonus[] B(params PetBonus[] b) => b;

		public static bool IsPet(int buff) => buff > 0 && buff < Main.vanityPet.Length && (Main.vanityPet[buff] || Main.lightPet[buff]);

		public static PetBonus[] Get(int buff) => Of.TryGetValue(buff, out var b) ? b : Main.lightPet[buff] ? AnyLightPet : AnyPet;

		public static string Describe(int buff) => string.Join(", ", Get(buff).Select(b => b.Text));
	}

	public class TamerPlayer : ModPlayer
	{
		private AbilityPlayer AP => Player.GetModPlayer<AbilityPlayer>();

		/// <summary>The bonuses of the pet and the light pet that are out, while Tamer is equipped.</summary>
		private IEnumerable<PetBonus> Bonuses()
		{
			if (!AP.Has(AbilityId.Tamer))
				yield break;
			bool pet = false, light = false;
			for (int i = 0; i < Player.MaxBuffs; i++)
			{
				int type = Player.buffType[i];
				if (Player.buffTime[i] <= 0 || !PetData.IsPet(type))
					continue;
				// One of each at most, also if another mod lets you have more out.
				if (Main.lightPet[type] ? light : pet)
					continue;
				if (Main.lightPet[type]) light = true; else pet = true;
				foreach (var b in PetData.Get(type))
					if (b.Active(Player))
						yield return b;
			}
		}

		public float Total(PetFx fx)
		{
			float total = 0f;
			foreach (var b in Bonuses())
				if (b.Fx == fx)
					total += b.Value;
			return total;
		}

		public override void PostUpdateBuffs()
		{
			if (Player.whoAmI == Main.myPlayer)
				for (int i = 0; i < Player.MaxBuffs; i++)
				{
					int type = Player.buffType[i];
					if (Player.buffTime[i] <= 0 || !PetData.IsPet(type))
						continue;
					string key = "pet:" + BuffID.Search.GetName(type);
					if (AP.Count(key) == 0)
					{
						AP.Add(key);
						AP.Add("petsUsed");
					}
				}

			foreach (var b in Bonuses())
				switch (b.Fx)
				{
					case PetFx.Defense: Player.statDefense += (int)b.Value; break;
					case PetFx.DamageReduction: Player.endurance += b.Value; break;
					case PetFx.MaxLife: Player.statLifeMax2 += (int)b.Value; break;
					case PetFx.LifeRegen: Player.lifeRegen += (int)b.Value; break;
					case PetFx.MaxMana: Player.statManaMax2 += (int)b.Value; break;
					case PetFx.ManaCost: Player.manaCost -= b.Value; break;
					case PetFx.Crit: Player.GetCritChance(DamageClass.Generic) += b.Value; break;
					case PetFx.Thorns: Player.thorns += b.Value; break;
					case PetFx.Move: Player.moveSpeed += b.Value; break;
					// The base jump speed is 5.01.
					case PetFx.Jump: Player.jumpSpeedBoost += 5.01f * b.Value; break;
					case PetFx.SafeFall: Player.extraFall += (int)b.Value; break;
					case PetFx.Breath: Player.breathMax += (int)(200 * b.Value); break;
					case PetFx.LavaTime: Player.lavaMax += (int)(b.Value * 60); break;
					case PetFx.Mining: Player.pickSpeed -= b.Value; break;
					case PetFx.Building: Player.tileSpeed += b.Value; Player.wallSpeed += b.Value; break;
					case PetFx.Reach: Player.blockRange += (int)b.Value; break;
					case PetFx.Fishing: Player.fishingSkill += (int)b.Value; break;
					case PetFx.Immune: Player.buffImmune[(int)b.Value] = true; break;
					case PetFx.NightVision: Player.nightVision = true; break;
					case PetFx.Danger: Player.dangerSense = true; break;
				}
		}

		public override void PostUpdateMiscEffects()
		{
			if (Player.wingTimeMax > 0)
				Player.wingTimeMax = (int)(Player.wingTimeMax * (1f + Total(PetFx.Flight)));
		}

		public override void ModifyLuck(ref float luck) => luck += Total(PetFx.Luck);
	}

	public class TamerItem : GlobalItem
	{
		public override void GrabRange(Item item, Player player, ref int grabRange) =>
			grabRange += (int)(player.GetModPlayer<TamerPlayer>().Total(PetFx.Grab) * 16f);

		/// <summary>With Tamer equipped, pet items say what their pet gives.</summary>
		public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
		{
			if (PetData.IsPet(item.buffType) && AbilityPlayer.Has(Main.LocalPlayer, AbilityId.Tamer))
				tooltips.Add(new TooltipLine(Mod, "Tamer", "Tamer: " + PetData.Describe(item.buffType)) { OverrideColor = new Color(170, 230, 150) });
		}
	}
}
