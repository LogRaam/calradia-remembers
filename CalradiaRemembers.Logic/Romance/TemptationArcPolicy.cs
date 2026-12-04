// Code written by Gabriel Mailhot, 03/12/2026.
// Increment 3 of the Temptation pillar (ROADMAP): the arc across conversations, around the intent policy of increment 1.
// The ROADMAP guards, ratified by Gabriel 03/12/2026: "rare and earned: a high attraction floor, a temperament that dares,
// a cooldown, one such NPC at a time", and "the player's choice is real: she persuades, never forces. A firm refusal is
// respected". This decides the two arc facts TemptationIntentPolicy reads (is another NPC already pursuing the player, is
// a refusal still fresh) and when a pursuit has run long enough to end on its own.
//
// The backstop exists because a pursuit must END: without it, a woman whose advances the player simply never answers
// would steer every conversation for the rest of the campaign, the caricature the guards forbid. A pursuit that has run
// its course is closed like a refusal (she lets go), so one cooldown rule covers both ways it ends.
// The cooldown and the pursuit's length are given in days by the host from the game's own calendar (a season and a year),
// never written here: the calendar belongs to the engine.

namespace CalradiaRemembers.Logic.Romance
{
   /// <summary>The arc's state as it stands for one NPC, read from the save by the host.</summary>
   public sealed class TemptationArcFacts
   {
      /// <summary>The NPC being judged (a hero string id).</summary>
      public string NpcId { get; init; }

      /// <summary>The NPC currently pursuing the player, or null/empty when nobody does.</summary>
      public string ActivePursuerId { get; init; }

      /// <summary>The day the current pursuit began (meaningful only when someone pursues).</summary>
      public int ActiveSinceDay { get; init; }

      /// <summary>The day this NPC was last refused or let go, or null when never.</summary>
      public int? EndedOnDay { get; init; }

      /// <summary>Today, in campaign days.</summary>
      public int Today { get; init; }

      /// <summary>How long a refusal keeps her from pressing again (the host passes one season of the game's calendar).</summary>
      public int CooldownDays { get; init; }

      /// <summary>How long a pursuit may run before it ends on its own (the host passes one year of the game's calendar).</summary>
      public int PursuitLastsDays { get; init; }
   }

   /// <summary>The arc rules: one pursuer at a time, the cooldown after a refusal, and the end of a pursuit gone stale.</summary>
   public static class TemptationArcPolicy
   {
      /// <summary>
      ///   Another NPC pursues the player and that pursuit still stands: this one waits. A stale pursuit no longer blocks
      ///   anyone, so a pursuer who was never closed (a load across versions, a death the host missed) cannot lock the
      ///   feature for the rest of the campaign.
      /// </summary>
      public static bool AnotherIsPursuing(TemptationArcFacts facts)
      {
         if (facts == null || string.IsNullOrEmpty(facts.ActivePursuerId)) return false;
         if (facts.ActivePursuerId == facts.NpcId) return false;

         return !PursuitHasRunItsCourse(facts);
      }

      /// <summary>She was refused, or let go, within the cooldown: she does not press again yet.</summary>
      public static bool RefusalIsFresh(TemptationArcFacts facts)
         => facts?.EndedOnDay != null && facts.Today - facts.EndedOnDay.Value < facts.CooldownDays;

      /// <summary>The standing pursuit has lasted its full length: it ends on its own and is closed like a refusal.</summary>
      public static bool PursuitHasRunItsCourse(TemptationArcFacts facts)
         => facts != null && !string.IsNullOrEmpty(facts.ActivePursuerId) && facts.Today - facts.ActiveSinceDay >= facts.PursuitLastsDays;

      /// <summary>
      ///   What she remembers of the plain refusal she accepted (increment 3c), in her own words, so the next conversation
      ///   meets a woman who knows she was turned away rather than one starting over. Names the player when known.
      /// </summary>
      public static string RefusalMemoryLine(string playerName)
      {
         string who = string.IsNullOrWhiteSpace(playerName) ? "The player" : playerName.Trim();

         return $"{who} turned me away plainly, for the sake of their marriage. I took the answer and let them be.";
      }
   }
}
