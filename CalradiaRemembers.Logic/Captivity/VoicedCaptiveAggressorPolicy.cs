// Code written by Gabriel Mailhot, 30/11/2026.
// WHY: in a collective captive scene the lead captor speaks and the other aggressors (a brigand, a soldier)
// are only ever NARRATED by him -- today they are faceless "another of the band" directives with no voice of
// their own (Gabriel, 30/11/2026: "un soldat pourrait prendre le lead de la scene, etc."). This policy is the
// single gate that decides when a stepped-up secondary aggressor should instead PERFORM his beat in his own
// voice. It stays strictly inside the existing Hardcore gate and behind an opt-in MCM switch, so with the
// switch off the scene behaves exactly as before (Gabriel, 30/11/2026: "un toggle pour ne pas briser le
// systeme actuel au cas ou ca ne fonctionnerait pas").

#region

using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Captivity
{
   /// <summary>The facts of a captive beat that decide whether a secondary aggressor voices it himself.</summary>
   public sealed class VoicedCaptiveAggressorFacts
   {
      /// <summary>The opt-in MCM switch is on. False: the scene behaves exactly as it does today.</summary>
      public bool FeatureEnabled { get; init; }

      /// <summary>
      ///   The captive stage directive actually fires for this beat. Mirrors <c>ShouldAppendCaptiveStageDirective</c>
      ///   (Hardcore or above, no companion victim, a sexual intent): when it does not fire, the lead's own beat
      ///   carries no "THE BEAT TO PERFORM" directive, so a stepped-up aggressor would have nothing to perform.
      ///   The feature nests strictly inside that existing gate and never makes a secondary aggressor act where
      ///   the lead captor himself would not.
      /// </summary>
      public bool CaptiveStageDirectiveFires { get; init; }

      /// <summary>
      ///   Who the director says acts this beat. Only a single stepped-up aggressor
      ///   (<see cref="CaptiveAggressorKind.AnotherSingle" />) is voiced in this increment; the lead owns his
      ///   own beats, and <see cref="CaptiveAggressorKind.GroupTogether" /> is a collective sub-act with no
      ///   single voice to carry.
      /// </summary>
      public CaptiveAggressorKind CurrentAggressor { get; init; }

      /// <summary>
      ///   A synthetic (heroless) secondary-aggressor witness is mapped to this act and can carry his own
      ///   voice. False when no witness maps to the act (bounds), or when the mapped aggressor is a real hero
      ///   (deferred to a later increment: a real lord still falls back to the lead narrating him).
      /// </summary>
      public bool AggressorWitnessIsVoiceable { get; init; }
   }

   /// <summary>
   ///   Decides, for one captive beat, whether a stepped-up secondary aggressor PERFORMS it in his own voice
   ///   instead of the lead captor narrating him. Pure: the one junction the engine asks before it composes an
   ///   <see cref="CaptiveAggressorKind.AnotherSingle" /> beat.
   ///   <para>
   ///     When this returns true the engine composes the beat under FOUR deliberate state rules, each owned by
   ///     the engine and pinned by the <c>cr.test all</c> self-test (not by this pure gate), because getting
   ///     any of them wrong corrupts the lead's scene rather than the gate's answer:
   ///   </para>
   ///   <list type="number">
   ///     <item>
   ///       HISTORY: the aggressor's call reuses the scene's OWN session, so he sees the earlier beats and his
   ///       line lands in the lead's transcript. A fresh empty session would restart the arc from undressing.
   ///     </item>
   ///     <item>
   ///       ACTIONS: his reply is prose only; his <c>[ACTION]</c> tags are not applied, so he cannot move the
   ///       lead's regard ledger or end a scene the director alone owns.
   ///     </item>
   ///     <item>MEMORY: his lines are attributed to HIM, never folded into the lead captor's record.</item>
   ///     <item>DISPLAY: the beat renders under his own name and portrait.</item>
   ///   </list>
   /// </summary>
   public static class VoicedCaptiveAggressorPolicy
   {
      /// <summary>
      ///   True when the stepped-up secondary aggressor should perform this beat in his own voice. Every
      ///   condition must hold; any one false falls back to today's behaviour (the lead captor narrates him).
      /// </summary>
      public static bool ShouldVoiceAggressor(VoicedCaptiveAggressorFacts facts)
         => facts != null
            && facts.FeatureEnabled
            && facts.CaptiveStageDirectiveFires
            && facts.CurrentAggressor == CaptiveAggressorKind.AnotherSingle
            && facts.AggressorWitnessIsVoiceable;
   }
}
