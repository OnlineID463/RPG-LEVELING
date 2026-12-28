using System.Collections.Generic;
using Terraria.ID;

namespace RPGLeveling.Common.Quests
{
	/// <summary>What each NPC says when you take their quest and when you hand it in (Damar, 27 Dec: everyone in their own voice).</summary>
	public static class NpcQuestLines
	{
		private static readonly Dictionary<int, (string Accept, string Thanks)> Lines = new()
		{
			[NPCID.Merchant] = ("Good, good! Bring it here, or leave it with the Guide.", "That's the one! Here, a deal's a deal."),
			[NPCID.Nurse] = ("Great. Try to come back in one piece.", "Thanks. You're not bleeding, are you? Good. Here."),
			[NPCID.Demolitionist] = ("Ha! Knew you'd be up for it!", "That's the stuff! Here, you earned it!"),
			[NPCID.DyeTrader] = ("Wonderful! I will be here, looking at colours.", "Ah, beautiful work, my friend! This is for you."),
			[NPCID.ArmsDealer] = ("All right. Don't mess it up.", "Not bad. Here's your pay."),
			[NPCID.Dryad] = ("Thank you. Be careful out there.", "You did it! Thank you. Please take this."),
			[NPCID.Painter] = ("Oh, brilliant! I'll clean a brush.", "That's brilliant, thank you! Here, mind the wet paint."),
			[NPCID.Golfer] = ("Good on you. I'll be on the green.", "Nice work! Here you go."),
			[NPCID.BestiaryGirl] = ("Yay! You're the best!", "You actually did it! Here, this is for you!"),
			[NPCID.DD2Bartender] = ("Good. I'll keep a seat for you.", "Good work. Sit down for a minute."),
			[NPCID.GoblinTinkerer] = ("Really? Great! I'll be at my bench.", "Oh, you did it! Here, take this."),
			[NPCID.WitchDoctor] = ("Good. I will wait.", "You have done it. This is yours."),
			[NPCID.Mechanic] = ("Thanks! I'll get my tools out.", "You're a star. Here, this is for you."),
			[NPCID.Clothier] = ("Thank you. Mind the dark corners.", "You came back! Not everyone does. Here."),
			[NPCID.Stylist] = ("You're a doll. See you soon!", "You did it, hon! Here, treat yourself."),
			[NPCID.PartyGirl] = ("Yes! You're the best!", "Woo! You did it! Here!"),
			[NPCID.Wizard] = ("Splendid! What was it I asked for?", "You did it! I'd forgotten I asked. Here you are."),
			[NPCID.TaxCollector] = ("Hmph. Don't dawdle.", "About time. I'll go and knock on a few more doors."),
			[NPCID.Pirate] = ("That be the spirit, matey!", "Arr, good work! Here's yer share!"),
			[NPCID.Steampunker] = ("Brilliant! Off you go, then.", "Nice one! Here you go, love."),
			[NPCID.Truffle] = ("Oh, thank you! I'll wait right here.", "You did it! Here, please take this."),
			[NPCID.Cyborg] = ("Great. I'll be here, charging.", "Nice job. Here's your payment."),
			[NPCID.SantaClaus] = ("Ho ho ho! Good of you!", "Ho ho ho! Well done! This is for you."),
			[NPCID.Princess] = ("Yay! Thank you so much!", "You did it! I knew you would! Here!"),
			[NPCID.TravellingMerchant] = ("Good! Be quick, I leave at sundown.", "Just in time! Here, as promised."),
		};

		public static string Accept(int npc) => Lines.TryGetValue(npc, out var l) ? l.Accept : "Thanks! Come back when it's done.";
		public static string Thanks(int npc) => Lines.TryGetValue(npc, out var l) ? l.Thanks : "You did it! Thanks. This is for you.";
	}
}
