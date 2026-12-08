// Code written by Gabriel Mailhot, 07/12/2026.
// Gabriel 07/12/2026: today the captive Director plays to a fixed loss (the captors take, the player endures). With the
// observation spans and scene injections, the player should be able to TRY to get out -- convince a captor, use real
// leverage, or (later) escape -- and SOMETIMES come out of it. The rule Gabriel named: a win must be POSSIBLE but EARNED
// and UNCERTAIN, decided by game DICE against odds built from concrete facts, never by the model's whim (his Narrator
// pattern: dice + a judge over a closed catalogue). This is increment 1, the pure adjudication: given the lever the player
// reached for, how hard this captor is to move, the player's relevant skill, whether a real lever is actually present, and
// the setup's physical constraints, plus a roll, it returns whether the attempt DE-ESCALATES the scene or FAILS. The full
// four-tier outcome (clean escape, mitigate) and the free-text-to-lever judge come in later increments; this starts, as
// Gabriel accepted, with DE-ESCALATE vs FAIL. The cost of a failed attempt (the captor hardening) is the caller's to apply.

namespace CalradiaRemembers.Logic.Captivity
{
   /// <summary>The kind of thing the captive player reached for. An empty plea is <see cref="None" />: not a lever at all.</summary>
   public enum CaptiveEscapeLever
   {
      /// <summary>Words with no real weight behind them (begging, bluster the captor sees through): never a way out on its own.</summary>
      None = 0,

      /// <summary>Persuasion, a plea, an appeal to the captor's own interest or vanity: open to anyone, but rarely enough alone.</summary>
      Persuasion,

      /// <summary>A real lever: a secret worth trading, a bond, allies near, a ransom. Strong, but only when one is actually present.</summary>
      RealLeverage,

      /// <summary>Setting the band against itself (jealousy over the spoils, a grudge, the chief's authority): a crowd's weakness.</summary>
      SowDiscord,

      /// <summary>Breaking free by the body: impossible when bound, blindfolded or suspended, a real chance only when unbound.</summary>
      PhysicalEscape
   }

   /// <summary>How the attempt resolves. Increment 1 returns only <see cref="DeEscalate" /> or <see cref="Fail" />; the others are the later tiers.</summary>
   public enum CaptiveAttemptOutcome
   {
      /// <summary>The attempt failed; the scene proceeds (and the caller may harden the captor as the cost of trying).</summary>
      Fail = 0,

      /// <summary>
      ///   The attempt LANDED as a real act of defiance/struggle and the scene ANSWERS it (the captor reacts, the men
      ///   close in), but it never frees: the ratified behaviour of a bare physical attempt (CaptiveActionOutcomePolicy),
      ///   folded in so the single per-turn roll can still say "your defiance was real" without a second die.
      /// </summary>
      Lands,

      /// <summary>The attempt landed enough to STALL or soften the captor: a lesser fate or better terms (a later tier).</summary>
      Mitigate,

      /// <summary>The attempt turned the captor: they relent and the scene ends WITHOUT the act.</summary>
      DeEscalate,

      /// <summary>The player gets clean away, unharmed (a later tier, for physical escape or an overwhelming lever).</summary>
      Escape
   }

   /// <summary>Everything the adjudication weighs. The caller maps the game's state (captor temper/appetite, skills, setup) into these plain facts, so the decision stays pure.</summary>
   public sealed class CaptiveAttemptFacts
   {
      /// <summary>The lever the player reached for (a judge classifies the free text into this; here it is given).</summary>
      public CaptiveEscapeLever Lever { get; init; }

      /// <summary>How hard THIS captor is to move, 0 (transactional, persuadable) to 100 (a sadist who savours it): their temper and appetite folded into one bar.</summary>
      public int CaptorResistance { get; init; }

      /// <summary>The player's relevant skill for this lever, 0 to 100 (Charm for a plea, Roguery for discord or a break): the earned part.</summary>
      public int PlayerSkillPercent { get; init; }

      /// <summary>A real lever is actually present and true (a secret that bites, a bond, allies within reach, a ransom): what turns <see cref="CaptiveEscapeLever.RealLeverage" /> from empty words into a threat.</summary>
      public bool RealLeverPresent { get; init; }

      /// <summary>The staging denies a physical break (bound, blindfolded, suspended): a <see cref="CaptiveEscapeLever.PhysicalEscape" /> cannot land.</summary>
      public bool SetupBlocksPhysical { get; init; }
   }

   /// <summary>Decides a captive player's attempt to get out. Pure: the chance is built from the facts, and the roll decides. Every constant is a tuning knob for the bench.</summary>
   public static class CaptiveEscapeAttemptPolicy
   {
      /// <summary>The floor chance any genuine lever starts from before skill, resistance and a real lever move it.</summary>
      public const int BaseChance = 12;

      /// <summary>The most of the bar a maxed relevant skill adds: the attempt is EARNED, but skill alone never makes it a sure thing.</summary>
      public const int SkillWeight = 25;

      /// <summary>A real, present lever is the strongest single thing: a secret or a bond that genuinely bites.</summary>
      public const int RealLeverBonus = 35;

      /// <summary>Reaching for leverage that is NOT there (a bluff the captor can call) is worse than an honest plea.</summary>
      public const int EmptyLeveragePenalty = 20;

      /// <summary>Even the best case is never certain: a captor can always choose otherwise (player experience: earned, not guaranteed).</summary>
      public const int MaxChance = 60;

      /// <summary>Even the worst case leaves a sliver: a wild roll can still catch a captor off guard.</summary>
      public const int MinChance = 2;

      /// <summary>
      ///   Resolves the attempt. None, or a physical escape the staging forbids, fails outright. Otherwise the chance is
      ///   the base plus the player's skill, minus the captor's resistance, adjusted for whether a real lever truly backs a
      ///   leverage play; the <paramref name="roll" /> (0-99) decides. Increment 1: a success DE-ESCALATES, else it FAILS.
      /// </summary>
      public static CaptiveAttemptOutcome Resolve(CaptiveAttemptFacts f, int roll)
      {
         if (f == null || f.Lever == CaptiveEscapeLever.None) return CaptiveAttemptOutcome.Fail;
         if (f.Lever == CaptiveEscapeLever.PhysicalEscape && f.SetupBlocksPhysical) return CaptiveAttemptOutcome.Fail;

         int chance = BaseChance
                    + Clamp(f.PlayerSkillPercent, 0, 100) * SkillWeight / 100
                    - Clamp(f.CaptorResistance, 0, 100); // the captor's resistance subtracts point for point, its own bar

         if (f.Lever == CaptiveEscapeLever.RealLeverage)
            chance += f.RealLeverPresent ? RealLeverBonus : -EmptyLeveragePenalty;

         chance = Clamp(chance, MinChance, MaxChance);

         return roll < chance ? CaptiveAttemptOutcome.DeEscalate : CaptiveAttemptOutcome.Fail;
      }

      private static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
   }
}
