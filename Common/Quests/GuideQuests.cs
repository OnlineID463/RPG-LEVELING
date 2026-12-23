using System;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGLeveling.Common.Quests
{
	/// <summary>The Guide's "Quests" button, presented like the Angler's: each press shows the next request in the voice of
	/// the NPC who asked, and hands in a quest when it's ready. The vanilla Help button's tips come after the last request.</summary>
	public class GuideQuests : GlobalNPC
	{
		private delegate void SetButtonsOrig(ref string button, ref string button2);
		private delegate void SetButtonsHook(SetButtonsOrig orig, ref string button, ref string button2);

		public override void Load()
		{
			MethodInfo m = typeof(NPCLoader).GetMethod("SetChatButtons", BindingFlags.Public | BindingFlags.Static);
			if (m != null)
				MonoModHooks.Add(m, (SetButtonsHook)SetButtons);
			var help = typeof(Main).GetMethod("HelpText", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance);
			Mod.Logger.Info($"Guide quests: chat button hook {(m != null ? "on" : "MISSING")}, help tips {(help != null ? "found" : "missing")}, {QuestData.All.Count} quests");
		}

		private static bool TalkingToGuide => Main.LocalPlayer.talkNPC >= 0 && Main.npc[Main.LocalPlayer.talkNPC].type == NPCID.Guide;

		private static void SetButtons(SetButtonsOrig orig, ref string button, ref string button2)
		{
			orig(ref button, ref button2);
			if (!QuestPlayer.Enabled || !TalkingToGuide)
				return;
			var qp = Main.LocalPlayer.GetModPlayer<QuestPlayer>();
			int ready = qp.Board.Count(qp.IsReady);
			button = ready > 0 ? $"Quests ({ready} ready)" : "Quests";
		}

		public override bool PreChatButtonClicked(NPC npc, bool firstButton)
		{
			if (!firstButton || npc.type != NPCID.Guide || !QuestPlayer.Enabled)
				return true;
			var qp = Main.LocalPlayer.GetModPlayer<QuestPlayer>();
			qp.Fill();

			// A ready quest is handed in first (tracked ones before the rest), like the Angler taking your fish.
			var ready = qp.Board.Where(qp.IsReady).OrderByDescending(a => a.Tracked).FirstOrDefault();
			if (ready != null)
			{
				string who = QuestPlayer.RequesterName(ready.Def);
				bool mine = QuestPlayer.RequesterType(ready.Def) == NPCID.Guide;
				string reward = qp.HandIn(ready);
				string thanks = mine ? "Wonderful, thank you! Here's something for your trouble." : $"Wonderful! I'll pass this on to {who}. They asked me to give you this.";
				Main.npcChatText = $"{thanks}\n\n[c/96FF78:Quest complete:] {ready.Def.Objective}\nReward: {reward}";
				SoundEngine.PlaySound(SoundID.Grab);
				return false;
			}

			var open = qp.Board.Where(a => a.Open).ToList();
			if (open.Count == 0)
			{
				int done = qp.Board.Count(a => a.Done);
				Main.npcChatText = done > 0
					? "That's everyone's requests done for today. Come back after dawn and I'll have new ones."
					: "Nobody in town needs anything right now. Requests come in at dawn, and more of them as more people move in.";
				return false;
			}

			// One more press after the last request shows one of the Guide's usual tips.
			if (qp.GuideIndex >= open.Count)
			{
				qp.GuideIndex = 0;
				// The vanilla Help tip (Main.HelpText is private).
				var help = typeof(Main).GetMethod("HelpText", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance);
				if (help != null)
					help.Invoke(help.IsStatic ? null : Main.instance, null);
				else
					Main.npcChatText = "That's every request for now. Press Quests again to hear them from the start.";
				return false;
			}
			var q = open[qp.GuideIndex++];
			var (have, need, detail) = qp.Progress(q);
			string progress = q.Def.Kind switch
			{
				QuestKind.Fetch => detail,
				QuestKind.Kill => $"{have} / {need}",
				_ => need > 1 ? $"{have} / {need}" : "not yet",
			};
			string diff = q.Def.Hard ? "[c/FF8A5A:Hard]" : "[c/96FF78:Easy]";
			// Damar (23 Dec): the Guide's own requests are in his own words, not relayed about himself. Pets and town
			// slimes can't talk, so the Guide describes them instead of quoting them.
			int asker = QuestPlayer.RequesterType(q.Def);
			bool critter = NPCID.Sets.IsTownPet[asker] || NPCID.Sets.IsTownSlime[asker];
			string intro = asker == NPCID.Guide ? $"I could use your help with something.\n\"{q.Def.Voice}\""
				: critter ? q.Def.Voice
				: $"{Capital(QuestPlayer.RequesterName(q.Def))} asked me to pass this on:\n\"{q.Def.Voice}\"";
			Main.npcChatText = $"{intro}\n\n{diff} {q.Def.Objective}\nProgress: {progress}\nReward: {QuestPlayer.RewardText(q.Def)}\n({qp.GuideIndex} of {open.Count}. Press Quests again for the next.)";
			SoundEngine.PlaySound(SoundID.MenuTick);
			return false;
		}

		private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
	}
}
