using System.Linq;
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

		public static AbilityId? UnbrokenWill;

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
			ModSupport.AddHitChange((player, damage) => player.GetModPlayer<FargosPlayer>().TakeHit(damage));

			string[][] keys = Champions.Select(forms => forms.Select(f => AbilityData.BossKey(TypeOf(souls, f))).ToArray()).ToArray();
			ModSupport.BossBeaten += (player, type) =>
			{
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
			UnbrokenWill = null;
			MutantBoss = MutantTownie = -1;
		}
	}

	public class FargosPlayer : ModPlayer
	{
		private const float BigHit = 0.4f, BigHitCut = 0.25f;
		private const int BigHitRest = 60 * 60;
		private const int DeathsToCount = 10;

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
