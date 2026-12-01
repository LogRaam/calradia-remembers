// Code written by Gabriel Mailhot, 01/12/2026.
// WHY: Gabriel 01/12/2026, designing the voiced companion-victim scene (a companion held alongside the captive
// player, who is drawn to them): "pour l'attirance envers le joueur, je crois qu'il y a le personal regard et la
// memoire intimite qui fonctionnerait", and "si les ravisseurs se rendent compte que le joueur et le compagnon
// comptent les uns pour les autres, ils pourraient vouloir s'en servir pour punir davantage." This pure policy reads
// the companion's EXISTING bond with the player -- her own regard ledger (NpcProfile.ReputationWithPlayer) and
// whether she carries an intimacy memory -- and answers whether a bond exists worth playing on. A bond is what makes
// her beats fear FOR the player (never complicity), and what the captors can seize on to punish harder. No bond: the
// scene is the plain co-victim it is today. The captors are told only that a bond is THERE to notice, never her
// private history (the prompt side carries that split; this policy only decides there is a bond).

#region

using NpcMemoryService.Core.Standing;

#endregion

namespace CalradiaRemembers.Logic.Captivity
{
   /// <summary>What the caller knows about the companion-victim's bond with the captive player.</summary>
   public sealed class CompanionBondFacts
   {
      /// <summary>The opt-in switch is on. False: no bond is reported and the scene is the plain co-victim one.</summary>
      public bool FeatureEnabled { get; init; }

      /// <summary>The companion's OWN regard for the player (NpcProfile.ReputationWithPlayer), her personal ledger.</summary>
      public int RegardWithPlayer { get; init; }

      /// <summary>True when the companion carries an intimacy memory with the player (a NotableEventType.Intimacy event).</summary>
      public bool HasIntimateHistory { get; init; }
   }

   /// <summary>Decides whether the companion-victim has a bond with the player worth playing on (see the file header).</summary>
   public static class CompanionBondPolicy
   {
      // The bond needs a CONFIDING regard (Regard.ConfidingTier): below it, regard alone is ordinary esteem, not the
      // ache that makes the captors' cruelty land through her. Pointed at the shared rung, not a bare number, so the
      // two ledgers keep one definition each (decisions-regard ratchet). An intimacy memory counts on its own,
      // whatever the current regard, because the longing it carries does not need a high ledger.
      private const int DeepBondRegard = Regard.ConfidingTier;

      /// <summary>True when the companion is bonded to the player: deep regard, or any intimacy memory, with the switch on.</summary>
      public static bool HasBond(CompanionBondFacts facts)
         => facts != null
            && facts.FeatureEnabled
            && (facts.RegardWithPlayer >= DeepBondRegard || facts.HasIntimateHistory);
   }
}
