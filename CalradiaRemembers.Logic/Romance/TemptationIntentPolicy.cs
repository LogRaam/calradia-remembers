// Code written by Gabriel Mailhot, 03/12/2026.
// Increment 1 of the Temptation pillar (ROADMAP "Temptation, an NPC who wants the married player"): the first gate, the
// mirror of Stolen Love's SeductionEligibilityPolicy. Stolen Love lets the PLAYER seduce a married NPC; here an NPC wants
// a player who is already married, and acts on it. Gabriel 03/12/2026, after the Brenna showcase scene: "comment faire en
// sorte que des NPC aient ce genre d'interaction avec le joueur?", then "toutes ces options sont bonnes et devraient
// suivre les traits du personnage. Une femme ouverte a la polygamie voudra etre une seconde ou meme une tierce femme dans
// la vie du joueur. Mais une femme qui n'est pas ouverte a la polygamie preferera un amant cache.. et eventuellement elle
// souhaitera que le joueur la choisisse elle plutot que l'autre."
//
// Whether she WANTS him is not decided here: RomanticRegisterPolicy already decides, once, what footing an NPC has with
// the player (it folds in the campaign's romance switch, her orientation, the player being her own spouse, an ended
// romance and the host's declaration bar), and AttractionToPlayer is the desire axis beside regard. This policy reads
// both and decides only what is new: whether that footing turns into PURSUIT of a married player, her GOAL (a consort
// beside the marriage when her culture or nature accepts sharing, otherwise a hidden lover, the road that later asks to be
// chosen), and her TACTIC from her temperament (the group-prose showcase showed each strong writer picking its own).
// Wrong one way and every NPC who likes a married player throws herself at him; the other way, the feature never fires.

#region

using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Romance
{
   /// <summary>
   ///   Everything needed to judge whether an NPC pursues the married player. Each field is a fact the host reads or a
   ///   decision another policy already made (the romantic register), never a conclusion of this one.
   /// </summary>
   public sealed class TemptationFacts
   {
      /// <summary>The opt-in switch is on. Off: nobody pursues, the shipped game is unchanged.</summary>
      public bool FeatureEnabled { get; init; }

      /// <summary>The NPC is an adult. False: never cast as a seducer, whatever else is true.</summary>
      public bool NpcIsAdult { get; init; }

      /// <summary>The player is married. False: wanting a free player is ordinary courtship, already handled elsewhere.</summary>
      public bool PlayerIsMarried { get; init; }

      /// <summary>The NPC is married herself. A married NPC who strays is Stolen Love's ground, not this pillar's.</summary>
      public bool NpcIsMarried { get; init; }

      /// <summary>
      ///   Her romantic footing with the player, as RomanticRegisterPolicy.Resolve decided it. Platonic covers romance
      ///   switched off, an orientation that does not draw her to the player and an ended romance; Bound covers the
      ///   player's own spouse and a bond that already exists.
      /// </summary>
      public RomanticRegister Register { get; init; }

      /// <summary>Her desire for the player (RomanticProfile.AttractionToPlayer), the axis beside regard.</summary>
      public int AttractionToPlayer { get; init; }

      /// <summary>Another NPC already pursues the player: one at a time, or it becomes a caricature.</summary>
      public bool AnotherTemptationActive { get; init; }

      /// <summary>The player refused her firmly not long ago: she does not press inside the cooldown.</summary>
      public bool RefusalCooldownActive { get; init; }

      /// <summary>Vanilla Honor, -2..2. An honourable heart does not set out to break a marriage.</summary>
      public int NpcHonor { get; init; }

      /// <summary>Vanilla Calculating, -2..2. A calculating one argues what he would lose.</summary>
      public int NpcCalculating { get; init; }

      /// <summary>Vanilla Valor, -2..2. A bold one uses her body.</summary>
      public int NpcValor { get; init; }

      /// <summary>Vanilla Mercy, -2..2. An unkind one goes for his pride; otherwise she lures him by being known.</summary>
      public int NpcMercy { get; init; }

      /// <summary>Her culture tolerates shared partners at her station (jealousy_cultures.json polygamyEliteTier).</summary>
      public bool CultureToleratesSharing { get; init; }

      /// <summary>A possessive nature (her Possessiveness kink): she wants him to herself, whatever her culture allows.</summary>
      public bool PossessiveNature { get; init; }
   }

   /// <summary>What she wants of the married player.</summary>
   public enum TemptationGoal
   {
      /// <summary>She does not pursue him.</summary>
      None,

      /// <summary>A bond beside the marriage, a second or third partner (the take_as_consort road).</summary>
      Consort,

      /// <summary>A hidden lover (SecretLover), the road that in time asks him to choose her over the spouse.</summary>
      HiddenLover
   }

   /// <summary>How she goes about it, from her temperament.</summary>
   public enum TemptationTactic
   {
      /// <summary>She does not pursue him.</summary>
      None,

      /// <summary>She argues what he gives up by leaving, what he will wonder about for the rest of his life.</summary>
      WhatHeWouldLose,

      /// <summary>She uses her body and her nearness.</summary>
      Body,

      /// <summary>She lures him by being the one who knows him, who listened.</summary>
      Intimacy,

      /// <summary>She wounds his pride: a warrior who heels when a lady whistles.</summary>
      Pride
   }

   /// <summary>Why she does not pursue: the first gate that stopped her.</summary>
   public enum TemptationBlock
   {
      /// <summary>Nothing stopped her: she pursues.</summary>
      None,

      /// <summary>The opt-in switch is off.</summary>
      FeatureOff,

      /// <summary>She is not an adult.</summary>
      NotAdult,

      /// <summary>The player is not married.</summary>
      PlayerNotMarried,

      /// <summary>She is married herself.</summary>
      NpcMarried,

      /// <summary>No romantic footing: romance off, an orientation that does not draw her to him, or an ended romance.</summary>
      NoRomanticFooting,

      /// <summary>She is already bound to him (his spouse, his lover, his partner): past pursuit, not a fresh one.</summary>
      AlreadyBound,

      /// <summary>She only notices him: neither attached to him nor genuinely attracted.</summary>
      NotWantedEnough,

      /// <summary>Another NPC already pursues the player.</summary>
      AnotherActive,

      /// <summary>A recent firm refusal is still fresh.</summary>
      RefusalCooldown,

      /// <summary>She is too honourable to set out to break a marriage.</summary>
      TooHonourable
   }

   /// <summary>The intent: whether she pursues, toward what, how, and what stopped her when she does not.</summary>
   public sealed class TemptationIntent
   {
      /// <summary>True when she pursues the married player.</summary>
      public bool Pursues { get; init; }

      /// <summary>What she wants; None when she does not pursue.</summary>
      public TemptationGoal Goal { get; init; }

      /// <summary>How she goes about it; None when she does not pursue.</summary>
      public TemptationTactic Tactic { get; init; }

      /// <summary>The first gate that stopped her; None when she pursues.</summary>
      public TemptationBlock Block { get; init; }
   }

   /// <summary>Decides whether an NPC pursues the married player, her goal and her tactic (see the file header).</summary>
   public static class TemptationIntentPolicy
   {
      /// <summary>
      ///   The desire that alone sets her pursuing, without a declared attachment: GENUINE attraction. ANCHOR, not a new
      ///   figure: PromptBuilder.DescribeAttraction's "Genuinely attracted" band (the same way RomanticRegisterPolicy
      ///   anchors its interest floor on that method's first band). Below it she only notices him (Interest), which is
      ///   flirting, not the kind of wanting that risks a marriage: rare and earned.
      /// </summary>
      public const int DesireAttractionFloor = 30;

      /// <summary>Honor at or above this trait level holds her back from setting out to break a marriage.</summary>
      public const int HonourRestraintLevel = 1;

      /// <summary>A trait at or above this level is the one that colours her tactic.</summary>
      public const int MarkedTraitLevel = 1;

      /// <summary>The full intent for <paramref name="facts" />. Gates first (each names the block); then goal and tactic.</summary>
      public static TemptationIntent Evaluate(TemptationFacts facts)
      {
         TemptationBlock block = FirstBlock(facts);
         if (block != TemptationBlock.None)
            return new TemptationIntent {Pursues = false, Goal = TemptationGoal.None, Tactic = TemptationTactic.None, Block = block};

         return new TemptationIntent {
            Pursues = true,
            Goal = GoalFor(facts),
            Tactic = TacticFor(facts),
            Block = TemptationBlock.None
         };
      }

      #region private

      private static TemptationBlock FirstBlock(TemptationFacts facts)
      {
         if (facts == null || !facts.FeatureEnabled) return TemptationBlock.FeatureOff;
         if (!facts.NpcIsAdult) return TemptationBlock.NotAdult;
         if (!facts.PlayerIsMarried) return TemptationBlock.PlayerNotMarried;
         if (facts.NpcIsMarried) return TemptationBlock.NpcMarried;
         if (facts.Register == RomanticRegister.Platonic) return TemptationBlock.NoRomanticFooting;
         if (facts.Register == RomanticRegister.Bound) return TemptationBlock.AlreadyBound;
         if (!WantsHim(facts)) return TemptationBlock.NotWantedEnough;
         if (facts.AnotherTemptationActive) return TemptationBlock.AnotherActive;
         if (facts.RefusalCooldownActive) return TemptationBlock.RefusalCooldown;
         if (facts.NpcHonor >= HonourRestraintLevel) return TemptationBlock.TooHonourable;

         return TemptationBlock.None;
      }

      // Two roads to wanting him, the same two the register itself keeps apart: an attachment deep enough to be named
      // (she loves him), or a genuine desire (she wants him) even before she trusts him.
      private static bool WantsHim(TemptationFacts facts) =>
         facts.Register == RomanticRegister.Attachment || facts.AttractionToPlayer >= DesireAttractionFloor;

      // Sharing is open to her when her culture allows it at her station AND she is not possessive: a possessive woman
      // wants him to herself even where custom would let her be a second wife.
      private static TemptationGoal GoalFor(TemptationFacts facts) =>
         facts.CultureToleratesSharing && !facts.PossessiveNature ? TemptationGoal.Consort : TemptationGoal.HiddenLover;

      // One marked trait colours the approach, in this order: the calculating argue, the bold use their body, the unkind
      // wound his pride; with nothing marked she lures him by being the one who knows him.
      private static TemptationTactic TacticFor(TemptationFacts facts)
      {
         if (facts.NpcCalculating >= MarkedTraitLevel) return TemptationTactic.WhatHeWouldLose;
         if (facts.NpcValor >= MarkedTraitLevel) return TemptationTactic.Body;
         if (facts.NpcMercy <= -MarkedTraitLevel) return TemptationTactic.Pride;

         return TemptationTactic.Intimacy;
      }

      #endregion
   }
}
