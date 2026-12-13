// Code written by Gabriel Mailhot, 13/12/2026.
// Coffee (Discord, 13/12/2026): "There are usually few npc's present during a talk. I want to talk but without a certain
// person. Instead of asking for private and re-inviting someone, perhaps we can ask an npc to leave." Gabriel (13/12/2026):
// "Je propose qu'on puisse demander a quelqu'un de quitter en lui demandant en chat. Si la personne est sous les ordres du
// NPC principal, alors le NPC principal doit accepter et lui demander de partir. En fait c'est plutot le jeu de pouvoir qui
// doit determiner comment ca se passe. Meme chose si un NPC demande a un compagnon du joueur de quitter, c'est le joueur qui
// decidera."
//
// So whose word sends a witness out is read from the power between those present, and stated in the prompt before the model
// writes. Until now only the player's own companion could be sent out one by one (witness_leaves), and the only road for
// anyone else was Request Private, which empties the whole room.
//
// The order, closest bond first: the player's own people (companion, brought prisoner, a member of the player's clan) answer
// to the player; then the head of the witness's clan; then the ruler of their realm; then the lord of the hall the talk is in.
// The speaker's half of this is the rule WitnessDismissalPolicy already holds for Request Private (Modslave, 07/12/2026: a
// liege, or one's own hall); it is kept as it is for that path. One who answers to no one present (a peer, a stranger, someone
// above the speaker) decides for themselves: the default Claude took for the case Gabriel did not name, 13/12/2026.

#region

using System;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic.Conversation
{
   /// <summary>Whose word sends a witness out of the conversation.</summary>
   public enum WitnessAnswersTo
   {
      /// <summary>No one present commands them: they go only if they choose to.</summary>
      NoOneHere,

      /// <summary>The character speaking commands them: they go at that character's word.</summary>
      TheSpeaker,

      /// <summary>They are the player's own: they go only at the player's word.</summary>
      ThePlayer
   }

   /// <summary>The ties between one witness, the character speaking and the player.</summary>
   public sealed class WitnessAuthorityFacts
   {
      /// <summary>The player's own: their companion, a prisoner they brought, or a member of the player's clan.</summary>
      public bool IsThePlayersOwn { get; init; }

      /// <summary>The character speaking heads the witness's clan.</summary>
      public bool SpeakerLeadsTheirClan { get; init; }

      /// <summary>The character speaking rules the witness's realm.</summary>
      public bool SpeakerRulesTheirRealm { get; init; }

      /// <summary>The player rules the witness's realm.</summary>
      public bool PlayerRulesTheirRealm { get; init; }

      /// <summary>The talk is in a settlement the speaker's clan holds: their own hall.</summary>
      public bool SpeakerOwnsTheVenue { get; init; }
   }

   /// <summary>What decides whether a witness's departure, written in a reply, is carried out.</summary>
   public sealed class WitnessDepartureFacts
   {
      /// <summary>Whose word sends this witness out.</summary>
      public WitnessAnswersTo AnswersTo { get; init; }

      /// <summary>The player's companion held captive in this scene: they cannot walk out.</summary>
      public bool IsCaptiveVictim { get; init; }

      /// <summary>A prisoner the player brought into the scene as leverage: the prompt tells everyone they are unable to leave.</summary>
      public bool IsBroughtCaptive { get; init; }

      /// <summary>The player's latest line names this witness.</summary>
      public bool PlayerNamedThem { get; init; }
   }

   /// <summary>Decides whose word sends a witness out, and whether a departure the reply wrote is carried out. Pure.</summary>
   public static class WitnessAuthorityPolicy
   {
      private static readonly string[] Titles =
         {"sir", "lord", "lady", "count", "countess", "king", "queen", "prince", "princess", "master", "mistress", "dame"};

      /// <summary>Whose word sends this witness out, closest bond first.</summary>
      public static WitnessAnswersTo AnswersTo(WitnessAuthorityFacts f)
      {
         if (f == null) return WitnessAnswersTo.NoOneHere;
         if (f.IsThePlayersOwn) return WitnessAnswersTo.ThePlayer;
         if (f.SpeakerLeadsTheirClan || f.SpeakerRulesTheirRealm) return WitnessAnswersTo.TheSpeaker;
         if (f.PlayerRulesTheirRealm) return WitnessAnswersTo.ThePlayer;

         return f.SpeakerOwnsTheVenue ? WitnessAnswersTo.TheSpeaker : WitnessAnswersTo.NoOneHere;
      }

      /// <summary>
      ///   Whether a departure the reply wrote is carried out. The player's own leave only when the player's own line named
      ///   them (Gabriel: "c'est le joueur qui decidera"), never on a character's say; a captive victim and a prisoner the
      ///   player brought never walk out (neither could before 13/12/2026, and the prompt calls the prisoner unable to leave). Anyone
      ///   else goes when the reply shows them going: the prompt told the speaker whose word it is, and the speaker wrote it.
      /// </summary>
      public static bool MayLeave(WitnessDepartureFacts f)
      {
         if (f == null || f.IsCaptiveVictim || f.IsBroughtCaptive) return false;

         return f.AnswersTo != WitnessAnswersTo.ThePlayer || f.PlayerNamedThem;
      }

      /// <summary>
      ///   The player's line names this witness: their whole name, or the first word of it when that word is a name and not a
      ///   title ("Halla" for "Halla the Swift", never "Sir" for "Sir Oros"; then the next word is tried). Whole words,
      ///   any case.
      /// </summary>
      public static bool NamesThem(string playerLine, string witnessName)
      {
         if (string.IsNullOrWhiteSpace(playerLine) || string.IsNullOrWhiteSpace(witnessName)) return false;

         string[] lineWords = Words(playerLine);
         string[] nameWords = Words(witnessName);
         if (nameWords.Length == 0) return false;
         if (ContainsRun(lineWords, nameWords)) return true;

         string given = nameWords.FirstOrDefault(w => w.Length >= 3 && !Titles.Contains(w));

         return given != null && lineWords.Contains(given);
      }

      private static string[] Words(string text)
         => new string(text.ToLowerInvariant().Select(c => char.IsLetter(c) || c == '\'' ? c : ' ').ToArray())
            .Split(new[] {' '}, StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.EndsWith("'s", StringComparison.Ordinal) ? w.Substring(0, w.Length - 2) : w.Trim('\''))
            .Where(w => w.Length > 0)
            .ToArray();

      private static bool ContainsRun(string[] words, string[] run)
      {
         for (var i = 0; i + run.Length <= words.Length; i++)
            if (!run.Where((w, j) => words[i + j] != w).Any())
               return true;

         return false;
      }
   }
}
