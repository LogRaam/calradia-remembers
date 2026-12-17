// Code written by Gabriel Mailhot, 29/11/2026.
// The Conversations theme: how characters speak and who shares the scene. Every explanation comes from the setting's hint in
// CrSettings.cs, the player report or ruling written above it, or the code that reads it, and nothing more.

#region

using System.Collections.Generic;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   public static partial class OptionGuides
   {
      /// <summary>How characters talk: reply length and language, the opening, narration, bystanders, long memory, duels.</summary>
      public static OptionGuide Conversations => new() {
         Id = "conversations", Title = SetupText.ConvTitle, Intro = SetupText.ConvIntro,
         Options = new List<OptionSpec> {
            // source: hint + CrSettings.cs:668 comment (RaveN017Mod) + default at CrSettings.cs:675
            Choice("ReplyLength", "Reply Length", SetupText.ConvReplyLength,
               Pick("ReplyLength", "Full", "Full", SetupText.ConvReplyLengthFull),
               Pick("ReplyLength", "Balanced", "Balanced", SetupText.ConvReplyLengthBalanced),
               Pick("ReplyLength", "Short", "Short", SetupText.ConvReplyLengthShort)),
            // source: hint
            Text("ReplyLanguage", "Reply Language", SetupText.ConvReplyLanguage),
            // source: hint + CrSettings.cs:695 comment (Lordfadooboo, Gabriel 22/10/2026)
            Switch("CharactersSetTheScene", "Characters Set The Scene", SetupText.ConvCharactersSetTheScene),
            // source: hint + CrSettings.cs:702 comment (1Enfant, Gabriel 17/11/2026)
            Switch("SceneNarration", "Scene Narration", SetupText.ConvSceneNarration),
            // source: hint
            Switch("NpcCanEndConversation", "NPCs can end conversations", SetupText.ConvNpcCanEndConversation),
            // source: hint + CrSettings.cs comment (tashmetu, EvilPoptart1987, Nobody; Gabriel 17/12/2026) + SubjectReachPolicy
            Switch("LocalKnowledge", "Local Knowledge", SetupText.ConvLocalKnowledge),
            // source: hint + CrSettings.cs:918 comment (player complaint, Bustling passthrough) + default at CrSettings.cs:929
            Choice("WitnessDensity", "Witness Density", SetupText.ConvWitnessDensity,
               Pick("WitnessDensity", "Sparse", "Sparse", SetupText.ConvWitnessDensitySparse),
               Pick("WitnessDensity", "Normal", "Normal", SetupText.ConvWitnessDensityNormal),
               Pick("WitnessDensity", "Bustling", "Bustling", SetupText.ConvWitnessDensityBustling),
               Pick("WitnessDensity", "None", "None", SetupText.ConvWitnessDensityNone)),
            // source: hint + CrSettings.cs:757 comment (player report 2026-08-05, was a hard-coded 3)
            Number("NpcCrossTalkRounds", "NPC Cross-Talk", SetupText.ConvNpcCrossTalkRounds, 0, 3,
               N(0, SetupText.ConvNpcCrossTalkRounds0), N(1, SetupText.ConvNpcCrossTalkRounds1), N(2, SetupText.ConvNpcCrossTalkRounds2),
               N(3, SetupText.ConvNpcCrossTalkRounds3)),
            // source: hint + CrSettings.cs:750 comment (Gabriel 08/10/2026)
            Switch("AskCompanionsAtStart", "Ask Which Companions Come Along", SetupText.ConvAskCompanionsAtStart),
            // source: hint + CrSettings.cs comment (whiskeypatt, Discord 25/11/2026)
            Switch("RequestPrivateSpoken", "Request Private speaks aloud", SetupText.ConvRequestPrivateSpoken),
            // source: hint + CrSettings.cs comment (whiskeypatt, Discord 04/12/2026)
            Switch("SeedVanillaIntro", "Include the vanilla opening in chat", SetupText.ConvSeedVanillaIntro),
            // source: hint + CrSettings.cs comment (Thoragoros1, Nexus 10/12/2026; Gabriel 12/12/2026)
            Switch("DrawSceneSheet", "Draw the scene when a chat opens", SetupText.ConvDrawSceneSheet),
            // source: hint + CrSettings.cs:717 comment (Goeth, Gabriel 17/11/2026)
            Switch("LongMemory", "Long Memory", SetupText.ConvLongMemory),
            // source: hint (4000 is about 1,000 tokens; the other token figures are that ratio)
            NumberWhen(d => On(d, "LongMemory"), "LongMemoryBudget", "Long Memory Budget (characters)", SetupText.ConvLongMemoryBudget, 1000, 12000,
               N(2000, SetupText.ConvLongMemoryBudget2000), N(4000, SetupText.ConvLongMemoryBudget4000), N(8000, SetupText.ConvLongMemoryBudget8000)),
            // source: hint
            Switch("EnablePostDuelConversation", "Post-duel conversation", SetupText.ConvEnablePostDuelConversation)
         }
      };
   }

   public static partial class SetupText
   {
      /// <summary>Conversations: title and button.</summary>
      public static readonly SetupLine ConvTitle = L("ConvTitle", "Conversations setup");

      /// <summary>Conversations: the opening window.</summary>
      public static readonly SetupLine ConvIntro = L("ConvIntro",
         "This guide covers how conversations run: how long characters reply and in what language, how a talk opens, the narration " +
         "around it, who else is in the room, how far back characters remember the words of earlier talks, and the talk after a duel.\n\n" +
         "These change how characters behave in the chat. Some also change how many calls go to your AI in a talk, or how much text " +
         "goes with each call (the prompt, measured in tokens, small pieces of words), and so what a talk costs.\n\n" +
         "Nothing changes until the last window, where you see every change before it is written.");

      /// <summary>Reply Length.</summary>
      public static readonly SetupLine ConvReplyLength = L("ConvReplyLength",
         "How long characters' replies are. Length is counted in sentences, not words, so a reply is never cut off halfway.\n\n" +
         "Change it if replies read too long, like a novel: Balanced or Short gives quicker exchanges. Full is the default, the length " +
         "the mod has always used.");

      /// <summary>Reply Length: Full.</summary>
      public static readonly SetupLine ConvReplyLengthFull = L("ConvReplyLengthFull", "3 to 7 sentences, longer for a story (default).");

      /// <summary>Reply Length: Balanced.</summary>
      public static readonly SetupLine ConvReplyLengthBalanced = L("ConvReplyLengthBalanced", "2 to 4 sentences.");

      /// <summary>Reply Length: Short.</summary>
      public static readonly SetupLine ConvReplyLengthShort = L("ConvReplyLengthShort", "1 to 3 sentences, always.");

      /// <summary>Local Knowledge.</summary>
      public static readonly SetupLine ConvLocalKnowledge = L("ConvLocalKnowledge",
         "Whether a character knows only their own corner of Calradia. When you name someone or somewhere, a lord who rides to war " +
         "or a ruler knows what the mod has always told them; a noble who stays home knows the great names and towns of the realm; " +
         "a commoner, or a noble too young to have ridden out, knows their own neighbourhood and has never heard of far-off " +
         "notables and villages. Kin, friends and enemies, and whoever is in the same place are always known. A character who " +
         "has never heard of someone says so, and may ask you.\n\n" +
         "On is the default. Turn it off if you want every character to know anyone and anywhere you name.");

      /// <summary>Reply Language.</summary>
      public static readonly SetupLine ConvReplyLanguage = L("ConvReplyLanguage",
         "Left blank, characters write in the game's language; in an English game, they answer in whatever language you write in.\n\n" +
         "Change it if you want one language whatever you type: name it (for example Spanish), and every reply, letter, memory and the " +
         "illuminated chronicle uses it. Leave it blank to keep the game's language.");

      /// <summary>Characters Set The Scene.</summary>
      public static readonly SetupLine ConvCharactersSetTheScene = L("ConvCharactersSetTheScene",
         "When you start a conversation, the character opens it: what they were doing and their first words, while you can already " +
         "type. Off, you get only the short greeting.\n\n" +
         "It is on by default, so a conversation does not open cold. Turn it off if you want the short greeting alone.\n\n" +
         "It costs one extra call to your AI per conversation.");

      /// <summary>Scene Narration.</summary>
      public static readonly SetupLine ConvSceneNarration = L("ConvSceneNarration",
         "Short purple descriptions of the place, the light and the sounds appear in conversations. Off, you get only the " +
         "characters' words and gestures.\n\n" +
         "Turn it off if you would rather not read descriptions of the surroundings. It is on by default. Captive scenes keep their " +
         "narration either way.");

      /// <summary>NPCs can end conversations.</summary>
      public static readonly SetupLine ConvNpcCanEndConversation = L("ConvNpcCanEndConversation",
         "When a character says goodbye, the chat closes and you click Leave. This is on by default.\n\n" +
         "Turn it off if you want the last word: their goodbye no longer closes the chat, and you close it yourself. Captivity scenes " +
         "keep their own flow either way.");

      /// <summary>Witness Density.</summary>
      public static readonly SetupLine ConvWitnessDensity = L("ConvWitnessDensity",
         "How many bystanders join a conversation. It never affects the companions you bring yourself.\n\n" +
         "Change it if conversations feel too crowded: Bustling, the default, fills the room as it always has; the others thin it out. " +
         "It applies from your next conversation.");

      /// <summary>Witness Density: Sparse.</summary>
      public static readonly SetupLine ConvWitnessDensitySparse = L("ConvWitnessDensitySparse", "Thins the room fast.");

      /// <summary>Witness Density: Normal.</summary>
      public static readonly SetupLine ConvWitnessDensityNormal = L("ConvWitnessDensityNormal", "A middle ground.");

      /// <summary>Witness Density: Bustling.</summary>
      public static readonly SetupLine ConvWitnessDensityBustling = L("ConvWitnessDensityBustling", "The full room (default).");

      /// <summary>Witness Density: None.</summary>
      public static readonly SetupLine ConvWitnessDensityNone = L("ConvWitnessDensityNone", "Gathers no one.");

      /// <summary>NPC Cross-Talk.</summary>
      public static readonly SetupLine ConvNpcCrossTalkRounds = L("ConvNpcCrossTalkRounds",
         "In a scene with witnesses, characters may talk among themselves, one reacting to another, before it is your turn again. " +
         "This sets how many times.\n\n" +
         "Change it if characters keep talking to each other too long before you can get a word in: lower it to speak sooner. 0 lets " +
         "only the character you spoke to reply. 2 is the default. It applies from your next message.");

      /// <summary>NPC Cross-Talk: 0.</summary>
      public static readonly SetupLine ConvNpcCrossTalkRounds0 = L("ConvNpcCrossTalkRounds0", "Off: only the character you spoke to replies.");

      /// <summary>NPC Cross-Talk: 1.</summary>
      public static readonly SetupLine ConvNpcCrossTalkRounds1 = L("ConvNpcCrossTalkRounds1", "One exchange between them, then your turn.");

      /// <summary>NPC Cross-Talk: 2.</summary>
      public static readonly SetupLine ConvNpcCrossTalkRounds2 = L("ConvNpcCrossTalkRounds2", "Two exchanges (default).");

      /// <summary>NPC Cross-Talk: 3.</summary>
      public static readonly SetupLine ConvNpcCrossTalkRounds3 = L("ConvNpcCrossTalkRounds3", "Three exchanges, as the mod once did always.");

      /// <summary>Ask Which Companions Come Along.</summary>
      public static readonly SetupLine ConvAskCompanionsAtStart = L("ConvAskCompanionsAtStart",
         "Off, the default: a conversation opens with whoever is really there, and you bring in a companion, a lord riding with you " +
         "or a prisoner with the Invite button. On: each conversation first asks which companions join it.\n\n" +
         "Turn it on if you want the old question back, as before 2.7.5, instead of using the Invite button.");

      /// <summary>Request Private speaks aloud.</summary>
      public static readonly SetupLine ConvRequestPrivateSpoken = L("ConvRequestPrivateSpoken",
         "The Request Private button clears onlookers so you can speak alone. On by default, it speaks a small gesture to " +
         "the character, who can agree or refuse: you ask another lord to send their people out, you do not command them.\n\n" +
         "Turn it off if you would rather the button empty the room at once, with no word and no refusal, even onlookers who " +
         "are not your own. Your own companions and prisoners always step away at once either way.");

      /// <summary>Include the vanilla opening in chat.</summary>
      public static readonly SetupLine ConvSeedVanillaIntro = L("ConvSeedVanillaIntro",
         "When you open a conversation, Bannerlord first shows its own standard lines (you introduce yourself, the character "
         + "answers, the 'if you get a chance for glory' sort of thing). On by default, those lines are shown in the chat and "
         + "handed to the character as what was just said, so you do not re-introduce yourself and they do not greet you again.\n\n"
         + "Turn it off if you would rather each chat start fresh, with only the character's own opening and none of the vanilla "
         + "lines. It changes nothing the character remembers afterwards; it only decides what opens the chat.");

      /// <summary>Draw the scene when a chat opens.</summary>
      public static readonly SetupLine ConvDrawSceneSheet = L("ConvDrawSceneSheet",
         "When a conversation opens, the game draws the place from where you really stand (a tavern, a lord's hall, a "
         + "dungeon, the open road...) with a few things in it: a way out, some cover, now and then something you could use. "
         + "Every character reads the same place, so the room stays the same room, and your +...+ observations look at it.\n\n"
         + "Turn it off if you would rather set the scene yourself (\"we talk on the terrace\"): no place is drawn and nothing "
         + "is listed, as before 3.0.0. An observation then finds nothing of use. It changes nothing a character remembers.");

      /// <summary>Long Memory.</summary>
      public static readonly SetupLine ConvLongMemory = L("ConvLongMemory",
         "Before each reply, a character can recall the exact words of earlier talks they were present for, when those words matter " +
         "to what is said now. It works with the Full prompt only.\n\n" +
         "Turn it on if you want characters to bring back what was really said in earlier talks. It adds to the text sent with every " +
         "reply, so each reply costs more tokens (the next setting sets the limit). Off by default; the story is kept either way, this " +
         "only decides what is sent.");

      /// <summary>Long Memory Budget (characters).</summary>
      public static readonly SetupLine ConvLongMemoryBudget = L("ConvLongMemoryBudget",
         "The most earlier words one reply may recall, counted in characters of text.\n\n" +
         "Change it if characters should recall more of what was said (raise it) or replies cost too much (lower it). 4000, the default, " +
         "is about 1,000 tokens per reply.");

      /// <summary>Long Memory Budget: 2000.</summary>
      public static readonly SetupLine ConvLongMemoryBudget2000 = L("ConvLongMemoryBudget2000", "About 500 tokens per reply, at most.");

      /// <summary>Long Memory Budget: 4000.</summary>
      public static readonly SetupLine ConvLongMemoryBudget4000 = L("ConvLongMemoryBudget4000", "About 1,000 tokens per reply, at most (default).");

      /// <summary>Long Memory Budget: 8000.</summary>
      public static readonly SetupLine ConvLongMemoryBudget8000 = L("ConvLongMemoryBudget8000", "About 2,000 tokens per reply, at most.");

      /// <summary>Post-duel conversation.</summary>
      public static readonly SetupLine ConvEnablePostDuelConversation = L("ConvEnablePostDuelConversation",
         "After a duel, the conversation reopens and picks up what led to it. The loser gives in (a beaten character of honour may " +
         "grant a favour you ask), and the winner says what they now expect.\n\n" +
         "It is on by default. Turn it off if you want only the duel's consequences, with no talk afterwards.");
   }
}
