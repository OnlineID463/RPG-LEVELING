using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using Terraria.UI.Chat;
using Terraria.UI.Gamepad;

namespace RPGLeveling.Common.Quests
{
	/// <summary>The Guide's "Quests" button, presented like the Angler's: each press shows the next request in the voice of
	/// the NPC who asked, and hands in a quest when it's ready. The vanilla Help button's tips come after the last request.
	/// Damar (25 Dec): everyone else has a Quest button of their own, for their own quest only.
	/// Damar (29 Dec): a proper button beside Shop, Close and Happiness, always there.
	/// Damar (29 Dec): the window holds only what the NPC says. An offer has Accept and Decline, everything else is in the Journal.</summary>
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
				offerShown = DrawOffer(superColor, chatColor, numLines);
				if (offerShown)
					return;
				orig(superColor, chatColor, numLines, focusText, focusText3);
				DrawQuestButton(superColor, numLines, focusText, focusText3);
			};
			// The Tax Collector's coins are drawn beside his Collect button right after the row: not over Accept and Decline.
			On_ItemSlot.DrawMoney += (orig, sb, text, x, y, coins, horizontal) =>
			{
				if (offerShown && Main.LocalPlayer.talkNPC >= 0 && Main.npc[Main.LocalPlayer.talkNPC].type == NPCID.TaxCollector)
				{
					offerShown = false;
					return;
				}
				orig(sb, text, x, y, coins, horizontal);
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
		}

		public override bool PreChatButtonClicked(NPC npc, bool firstButton)
		{
			if (npc.type != NPCID.Guide || !QuestPlayer.Enabled)
				return true;
			if (!firstButton)
				return true; // Crafting as normal
			PressGuide(Main.LocalPlayer.GetModPlayer<QuestPlayer>());
			return false;
		}

		/// <summary>One press of the Guide's Quests button, or of Next on an offer: hands in a finished quest, reads out the next offer, or gives a tip.</summary>
		internal static void PressGuide(QuestPlayer qp)
		{
			Main.npcChatCornerItem = 0;
			qp.PendingOffer = null;
			qp.Fill();

			// A ready quest is handed in first like the Angler taking your fish.
			var ready = qp.Board.FirstOrDefault(qp.IsReady);
			if (ready != null)
			{
				string who = QuestPlayer.RequesterName(ready.Def);
				bool mine = QuestPlayer.RequesterType(ready.Def) == NPCID.Guide;
				string reward = qp.HandIn(ready);
				Main.npcChatText = mine ? ready.Def.Chain != null ? StoryLine(qp, ready.Def, false) : Pick(ready.Def, "You did it! Here, take this.", "Nice, I knew you'd sort it. Here you go.", "Oh, that was quick! Here, this is yours.")
					: ready.Def.Chain == null ? Pick(ready.Def, "Nice work! {0} left this for you.", "Here you go, {0} dropped this off for you.", "{0} was so happy! Here, this is yours.")
					: ready.Def.Chain.Narrated ? StoryLine(qp, ready.Def, false)
					: $"Nice! {Capital(who)} left you this and a note:\n{StoryLine(qp, ready.Def, true)}";
				SayComplete(qp, ready.Def, reward);
				return;
			}

			// The offers one by one, then one of the Guide's usual tips. With no offers he says why first.
			bool full = qp.FreeSlots == 0;
			var open = full ? new() : qp.GuideOffers();
			if (qp.GuideIndex >= Math.Max(1, open.Count))
			{
				qp.GuideIndex = 0;
				// The vanilla Help tip (Main.HelpText is private).
				var help = typeof(Main).GetMethod("HelpText", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance);
				if (help != null)
					help.Invoke(help.IsStatic ? null : Main.instance, null);
				else
					Main.npcChatText = "And that's everybody! Press Quests again if you want to go through them again.";
				return;
			}
			if (open.Count == 0)
			{
				qp.GuideIndex = 1;
				bool busy = qp.Board.Any(a => a.Active);
				Main.npcChatText = full && busy ? SlotsFull
					: full ? "Wow, you've done loads today. Go and have a sit down! I'll find you some more after dawn."
					: busy ? "That's everybody for now! Have a look in your Journal if you've forgotten what you're doing."
					: qp.Board.Any(a => a.Done) ? "Yep, that's the lot for today. Come back after dawn, somebody always wants something."
					: "Nobody needs anything right now, sorry! Try me again after dawn. We get more quests when more people move in, too.";
				return;
			}
			var q = open[qp.GuideIndex++];
			// Damar (23 Dec): the Guide's own requests are in his own words, not relayed about himself. Pets and town
			// slimes can't talk, so the Guide describes them instead of quoting them.
			int asker = QuestPlayer.RequesterType(q.Def);
			bool critter = NPCID.Sets.IsTownPet[asker] || NPCID.Sets.IsTownSlime[asker];
			Main.npcChatText = asker == NPCID.Guide || critter ? q.Def.Voice
				: $"{Pick(q.Def, "{0} was looking for you:", "So, this one's from {0}:", "Oh, {0} could use a hand:", "{0} asked if you could help:")}\n\"{q.Def.Voice}\"";
			qp.PendingOffer = q;
			qp.PendingNpc = Main.LocalPlayer.talkNPC;
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		/// <summary>Takes the offer on show, from its NPC or through the Guide.</summary>
		internal static void AcceptOffer(QuestPlayer qp, NPC npc)
		{
			var q = qp.PendingOffer;
			qp.PendingOffer = null;
			qp.GuideIndex = 0;
			if (q == null || !q.Offered)
				return;
			if (qp.FreeSlots == 0)
			{
				Main.npcChatText = SlotsFull;
				return;
			}
			qp.Accept(q);
			bool critter = NPCID.Sets.IsTownPet[npc.type] || NPCID.Sets.IsTownSlime[npc.type];
			Main.npcChatText = npc.type != NPCID.Guide ? critter ? $"{npc.GivenOrTypeName} watches you go." : NpcQuestLines.Accept(npc.type)
				: QuestPlayer.RequesterType(q.Def) == NPCID.Guide ? Pick(q.Def, "Thanks! Good luck out there.", "Ah, nice one. Be careful, yeah?", "You're a star. See you in a bit.")
				: Pick(q.Def, "Nice one. I'll let {0} know.", "Oh, brilliant. I'll go and tell {0}.", "Cool, {0} will be happy.");
			Main.NewText($"Quest accepted: {q.Def.Name}. The details are in your Journal.", new Color(226, 184, 90));
			SoundEngine.PlaySound(SoundID.Grab);
		}

		/// <summary>What a finished quest paid goes in the chat log, so the window keeps to the NPC's words.</summary>
		private static void SayComplete(QuestPlayer qp, QuestDef q, string reward)
		{
			Main.NewText($"Quest complete: {q.Name}. You got {reward}.", new Color(150, 255, 120));
			if (q.Chain != null)
				Main.NewText(q.LastStep ? $"Story finished: {q.Chain.Title}" : qp.Waiting(q.Chain), new Color(127, 214, 255));
			SoundEngine.PlaySound(SoundID.Grab);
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

		private static bool offerShown;
		private static readonly bool[] offerHover = new bool[3];

		/// <summary>While an offer is on show its buttons take the whole row: Accept and Decline, with Next at the Guide.</summary>
		private static bool DrawOffer(int superColor, Color chatColor, int numLines)
		{
			Player p = Main.LocalPlayer;
			var qp = p.GetModPlayer<QuestPlayer>();
			if (!QuestPlayer.Enabled || p.talkNPC < 0 || qp.PendingOffer is not { Offered: true } || qp.PendingNpc != p.talkNPC)
			{
				Array.Clear(offerHover);
				return false;
			}
			NPC npc = Main.npc[p.talkNPC];
			Main.npcChatFocus1 = Main.npcChatFocus2 = Main.npcChatFocus3 = Main.npcChatFocus4 = false;
			questHover = false;
			var at = new Vector2(180 + (Main.screenWidth - 800) / 2, 130 + numLines * 30);
			bool guide = npc.type == NPCID.Guide;
			UILinkPointNavigator.Shortcuts.NPCCHAT_ButtonsLeft = UILinkPointNavigator.Shortcuts.NPCCHAT_ButtonsMiddle = true;
			UILinkPointNavigator.Shortcuts.NPCCHAT_ButtonsRight = guide;
			UILinkPointNavigator.Shortcuts.NPCCHAT_ButtonsRight2 = false;
			bool accept = TextButton("Accept", ref at, Pulse(new Color(150, 255, 120), superColor), ref offerHover[0], 2500);
			bool decline = TextButton("Decline", ref at, chatColor, ref offerHover[1], 2501);
			bool next = guide && TextButton("Next", ref at, chatColor, ref offerHover[2], 2502);
			if (accept)
				AcceptOffer(qp, npc);
			else if (decline)
			{
				qp.PendingOffer = null; // it stays on offer until dawn
				qp.GuideIndex = 0;
				Main.CloseNPCChatOrSign();
			}
			else if (next)
				PressGuide(qp);
			return true;
		}

		private static Color Pulse(Color c, int superColor)
		{
			c *= superColor / 255f;
			c.A = (byte)superColor;
			return c;
		}

		/// <summary>A button like the game's own in this window. Moves at to where the next one goes. True when clicked.</summary>
		private static bool TextButton(string label, ref Vector2 at, Color color, ref bool wasHover, int linkPoint = 0)
		{
			var font = FontAssets.MouseText.Value;
			Vector2 size = ChatManager.GetStringSize(font, label, new Vector2(0.9f));
			bool hover = Main.MouseScreen.Between(at, at + size) && !PlayerInput.IgnoreMouseInterface;
			if (hover != wasHover)
				SoundEngine.PlaySound(SoundID.MenuTick);
			wasHover = hover;
			ChatManager.DrawColorCodedStringWithShadow(Main.spriteBatch, font, label, at + size * 0.5f, color, hover ? Color.Brown : Color.Black, 0f, size * 0.5f / 0.9f, new Vector2(hover ? 1.08f : 0.9f));
			if (linkPoint > 0)
				UILinkPointNavigator.SetPosition(linkPoint, at + size * 0.5f);
			at.X += size.X + 30f;
			if (!hover)
				return false;
			Main.LocalPlayer.mouseInterface = true;
			Main.LocalPlayer.releaseUseItem = false;
			if (!Main.mouseLeft || !Main.mouseLeftRelease)
				return false;
			Main.mouseLeftRelease = false;
			return true;
		}

		private static bool questHover;
		private static HashSet<int> givers;

		/// <summary>Everyone who ever asks for something, so the Old Man and the like get no button.</summary>
		internal static bool GivesQuests(int npcType)
		{
			givers ??= QuestData.All.SelectMany(q => q.Requesters).Concat(QuestChains.All.SelectMany(c => c.Requesters)).ToHashSet();
			return givers.Contains(npcType);
		}

		public override void Unload() => givers = null;

		/// <summary>The Quest button of every NPC but the Guide, drawn like the game's own and after the last of them in the row.
		/// If the row is too full for it, it goes on the line below, at the right end of the window.</summary>
		private static void DrawQuestButton(int superColor, int numLines, string first, string second)
		{
			Player p = Main.LocalPlayer;
			if (!QuestPlayer.Enabled || p.talkNPC < 0 || Main.npc[p.talkNPC].type == NPCID.Guide || !GivesQuests(Main.npc[p.talkNPC].type))
			{
				questHover = false;
				return;
			}
			NPC npc = Main.npc[p.talkNPC];
			var qp = p.GetModPlayer<QuestPlayer>();
			var q = qp.From(npc);
			bool ready = q != null && qp.IsReady(q);
			string label = ready ? "Hand in" : "Quest";

			var font = FontAssets.MouseText.Value;
			float Width(string t) => ChatManager.GetStringSize(font, t, new Vector2(0.9f)).X;
			// The same steps as Main.DrawNPCChatButtons: 30 pixels between buttons, the first one at most 260 wide.
			float x = 180 + (Main.screenWidth - 800) / 2 + Math.Min(260f, Width(first ?? "")) + 30f + Width(Lang.inter[52].Value) + 30f;
			if (!string.IsNullOrWhiteSpace(second))
				x += Width(second) + 30f;
			if (!Main.remixWorld && p.currentShoppingSettings.HappinessReport != "")
				x += Width(Language.GetTextValue("UI.NPCCheckHappiness")) + 30f;
			float y = 130 + numLines * 30;
			Vector2 size = ChatManager.GetStringSize(font, label, new Vector2(0.9f));
			int right = Main.screenWidth / 2 + TextureAssets.ChatBack.Width() / 2;
			if (x + size.X > right - 10)
			{
				var box = new Rectangle(right - (int)size.X - 32, 100 + (numLines + 2) * 30 + 4, (int)size.X + 32, 34);
				Utils.DrawInvBG(Main.spriteBatch, box, new Color(63, 65, 151, 255) * 0.9f);
				x = box.X + 16;
				y = box.Y + 5;
			}
			var at = new Vector2(x, y);
			// Gold with something to offer, green when it's ready, grey with nothing new. It pulses like the others.
			Color color = Pulse(ready ? new Color(150, 255, 120) : q != null && !q.Accepted ? new Color(255, 205, 90) : new Color(190, 190, 190), superColor);
			if (!TextButton(label, ref at, color, ref questHover))
				return;
			if (q == null)
			{
				qp.Fill(); // somebody who has only just arrived
				q = qp.From(npc);
			}
			if (q != null)
				PressQuest(qp, npc, q);
			else
			{
				Main.npcChatCornerItem = 0;
				Main.npcChatText = NothingToday(npc);
				SoundEngine.PlaySound(SoundID.MenuTick);
			}
		}

		internal static string NothingToday(NPC npc) => NPCID.Sets.IsTownPet[npc.type] || NPCID.Sets.IsTownSlime[npc.type]
			? $"{npc.GivenOrTypeName} has nothing for you today. Try again after dawn."
			: "I have nothing for you today. Ask me again after dawn.";

		/// <summary>One press of an NPC's Quest button: hand in, or say what they want. A new request can then be accepted or declined.</summary>
		internal static void PressQuest(QuestPlayer qp, NPC npc, ActiveQuest q)
		{
			Main.npcChatCornerItem = 0;
			if (qp.IsReady(q))
			{
				string reward = qp.HandIn(q);
				bool critter = NPCID.Sets.IsTownPet[npc.type] || NPCID.Sets.IsTownSlime[npc.type];
				Main.npcChatText = q.Def.Chain != null ? StoryLine(qp, q.Def, false) : critter ? $"{npc.GivenOrTypeName} looks very happy with you." : NpcQuestLines.Thanks(npc.type);
				SayComplete(qp, q.Def, reward);
				return;
			}
			if (q.Offered)
			{
				qp.PendingOffer = q;
				qp.PendingNpc = npc.whoAmI;
			}
			Main.npcChatText = q.Def.Voice;
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
	}
}
