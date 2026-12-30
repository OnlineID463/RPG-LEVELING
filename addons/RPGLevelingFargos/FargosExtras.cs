using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RPGLeveling.Common.Abilities;
using RPGLeveling.Common.NPCs;
using RPGLeveling.Common.Players;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace RPGLevelingFargos
{
	/// <summary>An ability, a title and two easter eggs for Fargo's players (Damar, 30 Dec). Keep the title and the easter
	/// eggs out of the README, the patch notes and every tooltip.</summary>
	public class FargosExtras : ModSystem
	{
		// The Champion of Timber can end in either of its forms.
		private static readonly string[][] Champions =
		{
			new[] { "TimberChampion", "TimberChampionHead" }, new[] { "TerraChampion" }, new[] { "EarthChampion" }, new[] { "NatureChampion" },
			new[] { "LifeChampion" }, new[] { "ShadowChampion" }, new[] { "SpiritChampion" }, new[] { "WillChampion" },
		};

		public static AbilityId? UnbrokenWill, CrowdControl, Enchanter;
		public const string SwarmKey = "fargosSwarmSummons";

		/// <summary>NPC types, or -1.</summary>
		public static int MutantBoss { get; private set; } = -1;
		public static int MutantTownie { get; private set; } = -1;

		public override void Load() => On_Player.DropTombstone += KeepScore;

		public override void PostSetupContent()
		{
			Mod souls = ModLoader.GetMod("FargowiltasSouls");
			MutantBoss = TypeOf(souls, "MutantBoss");
			MutantTownie = ModLoader.TryGetMod("Fargowiltas", out Mod fargowiltas) ? TypeOf(fargowiltas, "Mutant") : -1;

			int will = TypeOf(souls, "WillChampion");
			if (will >= 0)
				UnbrokenWill = ModSupport.AddAbility(Mod, "UnbrokenWill", "Unbroken Will", AbilityCategory.Defense, AbilityTag.Defense, 3, ItemID.AnkhShield,
					"Once a minute, a hit for more than 40% of your max life deals 25% less damage", true,
					Requirement.Flag(AbilityData.BossKey(will), "Beat the Champion of Will"));
			if (FargosSwarm.Find())
				CrowdControl = ModSupport.AddAbility(Mod, "CrowdControl", "Crowd Control", AbilityCategory.Combat, AbilityTag.Offense | AbilityTag.Events, 3, ItemID.Megaphone,
					"+1.5% damage for each summon used in the swarm you're fighting, or +3% for each extra copy of a boss alive, up to +15%", false,
					Requirement.Count(SwarmKey, 50, "Beat swarms made with 50 summons in all"));
			else
				Mod.Logger.Warn("Fargo's swarm values weren't found, so Crowd Control is left out.");
			ModSupport.AddHitChange((player, damage) => player.GetModPlayer<FargosPlayer>().TakeHit(damage));

			string[][] keys = Champions.Select(forms => forms.Select(f => AbilityData.BossKey(TypeOf(souls, f))).ToArray()).ToArray();
			if (FargosEnchantments.Find(souls))
				Enchanter = ModSupport.AddAbility(Mod, "Enchanter", "Enchanter", AbilityCategory.Combat, AbilityTag.Offense, 3, ItemID.CrystalBall,
					"+1.5% damage for each different Enchantment you're wearing, up to +12%. The ones inside a Force, the Soul of Terraria or the Soul of Eternity count too", true,
					new Requirement { Text = "Beat 4 different Champions", Target = 4, Current = a => keys.Count(forms => forms.Any(k => a.Count(k) > 0)) });
			else
				Mod.Logger.Warn("Fargo's Enchantments weren't found, so Enchanter is left out.");
			ModSupport.BossBeaten += (player, type) =>
			{
				player.GetModPlayer<FargosPlayer>().BeatSwarm();
				if (type == MutantBoss)
					player.GetModPlayer<FargosPlayer>().BeatMutant();
				var ap = player.GetModPlayer<AbilityPlayer>();
				if (keys.All(forms => forms.Any(k => ap.Count(k) > 0)))
					player.GetModPlayer<TitlePlayer>().Earn("Champion of Champions");
			};
		}

		private static int TypeOf(Mod mod, string npc) => mod.TryFind(npc, out ModNPC m) ? m.Type : -1;

		private static void KeepScore(On_Player.orig_DropTombstone orig, Player self, long coinsOwned, NetworkText deathText, int hitDirection)
		{
			if (self.GetModPlayer<FargosPlayer>().Score() is string score)
				deathText = NetworkText.FromLiteral($"{deathText}\n{score}");
			orig(self, coinsOwned, deathText, hitDirection);
		}

		public override void Unload()
		{
			UnbrokenWill = CrowdControl = Enchanter = null;
			FargosEnchantments.Clear();
			MutantBoss = MutantTownie = -1;
		}
	}

	/// <summary>Fargo's swarms: one boss, made stronger by using up to 10 of its summons at once.</summary>
	public static class FargosSwarm
	{
		private static FieldInfo active, used;

		public static bool Find()
		{
			Type mod = ModLoader.TryGetMod("Fargowiltas", out Mod fargowiltas) ? fargowiltas.GetType() : null;
			active = mod?.GetField("SwarmActive", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
			used = mod?.GetField("SwarmItemsUsed", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
			return active?.FieldType == typeof(bool) && used?.FieldType == typeof(int);
		}

		/// <summary>Summons used in the swarm being fought, or 0. At least 1, as Fargo's doesn't send the number to other players.</summary>
		public static int Size => (bool)active.GetValue(null) ? Math.Clamp((int)used.GetValue(null), 1, 10) : 0;

		/// <summary>How many more of the same boss are alive than one of each.</summary>
		public static int ExtraCopies()
		{
			int extra = 0;
			var seen = new HashSet<int>();
			foreach (NPC n in Main.ActiveNPCs)
				if (BossUtil.IsBoss(n) && !LevelGlobalNPC.IsBossPart(n) && (n.realLife < 0 || n.realLife == n.whoAmI) && !seen.Add(n.type))
					extra++;
			return extra;
		}
	}

	public class FargosPlayer : ModPlayer
	{
		private const float BigHit = 0.4f, BigHitCut = 0.25f;
		private const int BigHitRest = 60 * 60;
		private const int DeathsToCount = 10;

		private const float PerSummon = 0.015f, PerCopy = 0.03f, MostCrowd = 0.15f;
		private const int SwarmGrace = 60;

		private int swarmSize, swarmTimer;
		private bool swarmCounted;
		private float crowd;
		private int hitRest;
		private int deaths, wins;
		private bool lostToMutant;

		/// <summary>Unbroken Will.</summary>
		public int TakeHit(int damage)
		{
			if (hitRest > 0 || damage <= Player.statLifeMax2 * BigHit || FargosExtras.UnbrokenWill is not AbilityId id || !Player.GetModPlayer<AbilityPlayer>().Has(id))
				return damage;
			hitRest = BigHitRest;
			return (int)(damage * (1f - BigHitCut));
		}

		public override void PostUpdate()
		{
			if (hitRest > 0)
				hitRest--;
			if (Player.whoAmI == Main.myPlayer && FargosExtras.CrowdControl is AbilityId id)
				UpdateCrowd(id);
		}

		private void UpdateCrowd(AbilityId id)
		{
			int size = FargosSwarm.Size;
			if (size > 0)
			{
				if (swarmTimer < SwarmGrace)
					swarmCounted = false; // a new swarm
				(swarmSize, swarmTimer) = (size, SwarmGrace);
			}
			else if (swarmTimer > 0)
				swarmTimer--;
			crowd = Player.GetModPlayer<AbilityPlayer>().Has(id)
				? Math.Min(MostCrowd, Math.Max(size * PerSummon, FargosSwarm.ExtraCopies() * PerCopy)) : 0f;
		}

		/// <summary>A boss was beaten: if it was a swarm (which can already be over by a moment), its summons count once.</summary>
		public void BeatSwarm()
		{
			if (swarmTimer <= 0 || swarmCounted)
				return;
			swarmCounted = true;
			Player.GetModPlayer<AbilityPlayer>().Add(FargosExtras.SwarmKey, swarmSize);
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (crowd > 0f)
				modifiers.SourceDamage *= 1f + crowd;
		}

		// Runs on the server too, which makes the tombstone right after.
		public override void Kill(double damage, int hitDirection, bool pvp, PlayerDeathReason damageSource)
		{
			lostToMutant = !pvp && FargosExtras.MutantBoss >= 0 && NPC.AnyNPCs(FargosExtras.MutantBoss);
			if (lostToMutant)
				deaths++;
		}

		/// <summary>The line for the tombstone, or null for a normal one.</summary>
		public string Score() => lostToMutant && deaths >= DeathsToCount ? $"Mutant {deaths}, {Player.name} {wins}" : null;

		public void BeatMutant()
		{
			wins++;
			Send();
		}

		public void SetScore(int deaths, int wins) => (this.deaths, this.wins) = (deaths, wins);

		public override void SyncPlayer(int toWho, int fromWho, bool newPlayer) => Send();

		private void Send()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer)
				((RPGLevelingFargos)Mod).SendScore(deaths, wins);
		}

		public override void SaveData(TagCompound tag)
		{
			if (deaths > 0) tag["mutantDeaths"] = deaths;
			if (wins > 0) tag["mutantWins"] = wins;
		}

		public override void LoadData(TagCompound tag) => (deaths, wins) = (tag.GetInt("mutantDeaths"), tag.GetInt("mutantWins"));
	}

	public class FargosChat : GlobalNPC
	{
		public override void GetChat(NPC npc, ref string chat)
		{
			if (npc.type == FargosExtras.MutantTownie && Utils.CoinsCount(out _, Main.LocalPlayer.inventory) == 1)
				chat = "I can see one copper coin on you. Is that meant to be a tip?";
		}
	}
}
