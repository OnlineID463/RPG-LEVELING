using System;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI.Chat;

namespace RPGLeveling.Common.Quests
{
	/// <summary>The Guide's "Quests" button, presented like the Angler's: each press shows the next request in the voice of
	/// the NPC who asked, and hands in a quest when it's ready. The vanilla Help button's tips come after the last request.
	/// Damar (25 Dec): everyone else has a Quest button of their own, under the chat window, for their own quest only.</summary>
	public class GuideQuests : GlobalNPC
	{
		private delegate void SetButtonsOrig(ref string button, ref string button2);
		private delegate void SetButtonsHook(SetButtonsOrig orig, ref string button, ref string button2);

		public override void Load()
		{
			MethodInfo m = typeof(NPCLoader).GetMethod("SetChatButtons", BindingFlags.Public | BindingFlags.Static);
			if (m != null)
				MonoModHooks.Add(m, (SetButtonsHook)SetButtons);
			On_Main.DrawNPCChatButtons += (orig, superColor, chatColor, numLines, focusText, focusText3) =>
			{
				orig(superColor, chatColor, numLines, focusText, focusText3);
				DrawQuestButton(numLines);
			};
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
			if (qp.PendingOffer != null)
				button2 = "Accept"; // Crafting comes back once the offer is taken or the chat closes
		}

		public override bool PreChatButtonClicked(NPC npc, bool firstButton)
		{
			if (npc.type != NPCID.Guide || !QuestPlayer.Enabled)
				return true;
			var qp = Main.LocalPlayer.GetModPlayer<QuestPlayer>();
			if (!firstButton)
			{
				var offer = qp.PendingOffer;
				if (offer == null || !offer.Offered)
					return true; // Crafting as normal
				if (qp.FreeSlots == 0)
				{
					qp.PendingOffer = null;
					Main.npcChatText = SlotsFull;
					return false;
				}
				qp.Accept(offer);
				string from = QuestPlayer.RequesterType(offer.Def) == NPCID.Guide ? Pick(offer.Def, "Thanks! Good luck out there.", "Ah, nice one. Be careful, yeah?", "You're a star. See you in a bit.") : Pick(offer.Def, "Nice one. I'll let {0} know.", "Oh, brilliant. I'll go and tell {0}.", "Cool, {0} will be happy.");
				Main.npcChatText = $"{from}\n\n[c/E2B85A:Quest accepted:] {offer.Def.Name}\n{offer.Def.Objective}\nIt's in your Journal (character panel, K).";
				SoundEngine.PlaySound(SoundID.Grab);
				return false;
			}
			qp.Fill();

			// A ready quest is handed in first (tracked ones before the rest), like the Angler taking your fish.
			var ready = qp.Board.Where(qp.IsReady).OrderByDescending(a => a.Tracked).FirstOrDefault();
			if (ready != null)
			{
				string who = QuestPlayer.RequesterName(ready.Def);
				bool mine = QuestPlayer.RequesterType(ready.Def) == NPCID.Guide;
				string reward = qp.HandIn(ready);
				string thanks = mine ? ready.Def.Chain != null ? StoryLine(qp, ready.Def, false) : Pick(ready.Def, "You did it! Here, take this.", "Nice, I knew you'd sort it. Here you go.", "Oh, that was quick! Here, this is yours.")
					: ready.Def.Chain == null ? Pick(ready.Def, "Nice work! {0} left this for you.", "Here you go, {0} dropped this off for you.", "{0} was so happy! Here, this is yours.")
					: ready.Def.Chain.Narrated ? StoryLine(qp, ready.Def, false)
					: $"Nice! {Capital(who)} left you this and a note:\n{StoryLine(qp, ready.Def, true)}";
				Main.npcChatText = $"{thanks}{(ready.Def.Chain != null && !mine ? "\n" : "\n\n")}[c/96FF78:Quest complete:] {ready.Def.Name}\nReward: {reward}{StoryNext(qp, ready.Def)}";
				SoundEngine.PlaySound(SoundID.Grab);
				return false;
			}

			// Offers first (each can be accepted), then the quests already picked up, with their progress.
			bool full = qp.FreeSlots == 0;
			var open = (full ? new() : qp.GuideOffers()).Concat(qp.Board.Where(a => a.Active)).ToList();
			qp.PendingOffer = null;
			if (open.Count == 0)
			{
				int done = qp.Board.Count(a => a.Done);
				Main.npcChatText = full && done > 0
					? "Wow, you've done loads today. Go and have a sit down! I'll find you some more after dawn."
					: done > 0 ? "Yep, that's the lot for today. Come back after dawn, somebody always wants something."
					: "Nobody needs anything right now, sorry! Try me again after dawn. We get more quests when more people move in, too.";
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
					Main.npcChatText = "And that's everybody! Press Quests again if you want to go through them again.";
				return false;
			}
			var q = open[qp.GuideIndex++];
			string progress = ProgressText(qp, q), diff = Difficulty(q);
			// Damar (23 Dec): the Guide's own requests are in his own words, not relayed about himself. Pets and town
			// slimes can't talk, so the Guide describes them instead of quoting them.
			int asker = QuestPlayer.RequesterType(q.Def);
			bool critter = NPCID.Sets.IsTownPet[asker] || NPCID.Sets.IsTownSlime[asker];
			string intro = asker == NPCID.Guide ? q.Def.Voice
				: critter ? q.Def.Voice
				: $"{Pick(q.Def, "{0} was looking for you:", "So, this one's from {0}:", "Oh, {0} could use a hand:", "{0} asked if you could help:")}\n\"{q.Def.Voice}\"";
			string footer;
			if (q.Offered)
			{
				qp.PendingOffer = q;
				qp.PendingNpc = Main.LocalPlayer.talkNPC;
				footer = $"{diff} {q.Def.Objective}\nReward: {QuestPlayer.RewardText(q.Def)}\n[c/E2B85A:Press Accept], or Quests for the next. ({qp.GuideIndex} of {open.Count})";
			}
			else
				footer = $"{diff} {q.Def.Objective} [c/96FF78:(accepted)]\nProgress: {progress}\nReward: {QuestPlayer.RewardText(q.Def)}\n({qp.GuideIndex} of {open.Count}. Press Quests again for the next.)";
			// The chat window holds ten lines, so a story step passed on by the Guide goes without the empty one.
			Main.npcChatText = $"{intro}{(q.Def.Chain != null && asker != NPCID.Guide ? "\n" : "\n\n")}{footer}";
			SoundEngine.PlaySound(SoundID.MenuTick);
			return false;
		}

		/// <summary>One of a few ways the Guide says something, always the same one for the same quest. {0} is who asked.</summary>
		private static string Pick(QuestDef q, params string[] ways) => Capital(string.Format(ways[q.Id.Sum(c => c) % ways.Length], QuestPlayer.RequesterName(q)));

		private const string SlotsFull = "Whoa, you've got plenty on already! Finish or abandon a quest first. You can take another one after the next dawn.";

		/// <summary>What the asker says about a finished chain step, with the line for a lucky extra. Quoted when the Guide passes it on.</summary>
		private static string StoryLine(QuestPlayer qp, QuestDef q, bool quoted)
		{
			string luck = q.LastStep ? qp.LuckSaid : null;
			return quoted ? q.Chain.Quoted(q.Step, luck) : luck == null ? q.Chain.StoryAt(q.Step) : $"{q.Chain.StoryAt(q.Step)} {luck}";
		}

		/// <summary>When the story goes on, or that it's finished. Empty for ordinary quests.</summary>
		private static string StoryNext(QuestPlayer qp, QuestDef q) => q.Chain == null ? ""
			: "\n" + (q.LastStep ? $"[c/96FF78:Story finished:] {q.Chain.Title}" : qp.Waiting(q.Chain));

		private static string Difficulty(ActiveQuest q) => (q.Def.Chain == null ? $"[c/7FD6FF:{q.Def.Name}]\n" : $"[c/7FD6FF:{q.Def.Chain.Title}, {q.Def.Step + 1}/{q.Def.Chain.Steps.Count}: {q.Def.Name}]\n") + (q.Def.Hard ? "[c/FF8A5A:Hard]" : "[c/96FF78:Easy]");

		private static string ProgressText(QuestPlayer qp, ActiveQuest q)
		{
			var (have, need, detail) = qp.Progress(q);
			return q.Def.Kind == QuestKind.Fetch ? detail : q.Def.Kind == QuestKind.Kill || need > 1 ? $"{have} / {need}" : "not yet";
		}

		/// <summary>The Quest button of every NPC but the Guide. It hangs under the chat window because some NPCs already use
		/// all of the vanilla buttons. Shown only while they have something for the player.</summary>
		private static void DrawQuestButton(int numLines)
		{
			Player p = Main.LocalPlayer;
			if (!QuestPlayer.Enabled || p.talkNPC < 0 || Main.npc[p.talkNPC].type == NPCID.Guide)
				return;
			NPC npc = Main.npc[p.talkNPC];
			var qp = p.GetModPlayer<QuestPlayer>();
			var q = qp.From(npc);
			if (q == null)
				return;
			bool ready = qp.IsReady(q), pending = qp.PendingOffer == q;
			string label = ready ? "Hand in quest" : pending ? "Accept quest" : q.Accepted ? "Quest progress" : "Quest";

			var font = FontAssets.MouseText.Value;
			Vector2 size = ChatManager.GetStringSize(font, label, new Vector2(0.9f));
			int right = Main.screenWidth / 2 + TextureAssets.ChatBack.Width() / 2;
			var box = new Rectangle(right - (int)size.X - 32, 100 + (numLines + 2) * 30 + 4, (int)size.X + 32, 34);
			bool hover = box.Contains(Main.mouseX, Main.mouseY) && !PlayerInput.IgnoreMouseInterface;
			Utils.DrawInvBG(Main.spriteBatch, box, new Color(63, 65, 151, 255) * (hover ? 1f : 0.8f));
			Color text = hover ? Color.White : ready ? new Color(150, 255, 120) : q.Accepted ? new Color(200, 200, 200) : new Color(226, 184, 90);
			ChatManager.DrawColorCodedStringWithShadow(Main.spriteBatch, font, label, new Vector2(box.X + 16, box.Y + 7), text, 0f, Vector2.Zero, new Vector2(0.9f));
			if (!hover)
				return;
			p.mouseInterface = true;
			if (!Main.mouseLeft || !Main.mouseLeftRelease)
				return;
			Main.mouseLeftRelease = false;
			p.releaseUseItem = false;
			PressQuest(qp, npc, q);
		}

		/// <summary>One press of an NPC's Quest button: hand in, accept the offer on show, or read it out.</summary>
		internal static void PressQuest(QuestPlayer qp, NPC npc, ActiveQuest q)
		{
			bool critter = NPCID.Sets.IsTownPet[npc.type] || NPCID.Sets.IsTownSlime[npc.type];
			Main.npcChatCornerItem = 0;
			if (qp.IsReady(q))
			{
				string reward = qp.HandIn(q);
				Main.npcChatText = $"{(q.Def.Chain != null ? StoryLine(qp, q.Def, false) : critter ? $"{npc.GivenOrTypeName} looks very happy with you." : NpcQuestLines.Thanks(npc.type))}\n\n[c/96FF78:Quest complete:] {q.Def.Name}\nReward: {reward}{StoryNext(qp, q.Def)}";
				SoundEngine.PlaySound(SoundID.Grab);
				return;
			}
			if (q.Offered && qp.PendingOffer == q)
			{
				if (qp.FreeSlots == 0)
				{
					qp.PendingOffer = null;
					Main.npcChatText = SlotsFull;
					return;
				}
				qp.Accept(q);
				Main.npcChatText = $"{(critter ? $"{npc.GivenOrTypeName} watches you go." : NpcQuestLines.Accept(npc.type))}\n\n[c/E2B85A:Quest accepted:] {q.Def.Name}\n{q.Def.Objective}\nHand it in here or to the Guide. It's in your Journal (character panel, K).";
				SoundEngine.PlaySound(SoundID.Grab);
				return;
			}
			string footer = $"{Difficulty(q)} {q.Def.Objective}";
			if (q.Accepted)
				footer += $" [c/96FF78:(accepted)]\nProgress: {ProgressText(qp, q)}\nReward: {QuestPlayer.RewardText(q.Def)}";
			else if (qp.FreeSlots == 0)
				footer += $"\nReward: {QuestPlayer.RewardText(q.Def)}\n[c/E6A05A:Your quest slots are full until dawn.]";
			else
			{
				qp.PendingOffer = q;
				qp.PendingNpc = npc.whoAmI;
				footer += $"\nReward: {QuestPlayer.RewardText(q.Def)}\n[c/E2B85A:Press Accept quest to take it on.]";
			}
			Main.npcChatText = $"{q.Def.Voice}\n\n{footer}";
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
	}
}
