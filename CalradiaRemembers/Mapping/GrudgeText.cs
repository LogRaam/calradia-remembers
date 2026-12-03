// Code written by Gabriel Mailhot, 02/12/2026.
// Localization (Gabriel, 02/12/2026): the Grievances and Kindnesses rows of a character's page, in the player's language.
// GrudgeNarrator and AppreciationNarrator (Logic) write the English and feed the prompts and the tests, so they stay as
// they are; this edge words the keys they expose (GrudgeDisplay, AppreciationDisplay) with CrText.T. One id per sentence
// and per band, and for a grievance whether the stored cause is a whole sentence (after a colon) or a bare matter (after
// "over"). The stored cause is DATA, written once in English when it happened: it is a variable in the sentence, never
// tagged. "you" and "them" are the two words that stand for the target.

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Appreciations;
using CalradiaRemembers.Logic.Grudges;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>The Grievances and Kindnesses rows as the player reads them: the keys of the Logic narrators, worded in the player's language.</summary>
   internal static class GrudgeText
   {
      /// <summary>One grievance line, or null when there is nothing to show.</summary>
      internal static string Grievance(Grudge grudge, bool targetIsPlayer, string targetName, int effectiveMagnitude, GrudgeResolutionKind resolutionKind)
         => Words(GrudgeNarrator.DisplayKey(grudge, targetIsPlayer, targetName, effectiveMagnitude, resolutionKind));

      /// <summary>One kindness line, or null when there is nothing to show.</summary>
      internal static string Kindness(Appreciation appreciation, bool targetIsPlayer, string targetName, int effectiveMagnitude)
         => Words(AppreciationNarrator.DisplayKey(appreciation, targetIsPlayer, targetName, effectiveMagnitude));

      /// <summary>One grievance in the player's language.</summary>
      internal static string Words(GrudgeDisplay d)
      {
         if (d == null) return null;

         var vars = new (string, object)[] {("TARGET", Target(d)), ("CAUSE", d.Cause ?? CrText.T("{=CR_ENC_GrudgeCauseFallback}an old matter"))};
         string sentence;
         switch (d.Band)
         {
            case RigidityBand.Passing:
               return d.CauseIsSentence ? CrText.T("{=CR_ENC_GrudgePassingSentence}Bears a passing grievance against {TARGET}: {CAUSE}.", vars) : CrText.T("{=CR_ENC_GrudgePassingOver}Bears a passing grievance against {TARGET}, over {CAUSE}.", vars);
            case RigidityBand.FreshWound:
               return d.CauseIsSentence ? CrText.T("{=CR_ENC_GrudgeFreshWoundSentence}Nurses a fresh wound against {TARGET}: {CAUSE}.", vars) : CrText.T("{=CR_ENC_GrudgeFreshWoundOver}Nurses a fresh wound against {TARGET}, over {CAUSE}.", vars);
            case RigidityBand.OldBitterness:
               return d.CauseIsSentence ? CrText.T("{=CR_ENC_GrudgeOldBitternessSentence}Holds an old bitterness against {TARGET}: {CAUSE}.", vars) : CrText.T("{=CR_ENC_GrudgeOldBitternessOver}Holds an old bitterness against {TARGET}, over {CAUSE}.", vars);
            case RigidityBand.DeepGrudge:
               return d.CauseIsSentence ? CrText.T("{=CR_ENC_GrudgeDeepGrudgeSentence}Carries a deep grudge against {TARGET}: {CAUSE}.", vars) : CrText.T("{=CR_ENC_GrudgeDeepGrudgeOver}Carries a deep grudge against {TARGET}, over {CAUSE}.", vars);
            case RigidityBand.Unforgivable:
               return d.CauseIsSentence ? CrText.T("{=CR_ENC_GrudgeUnforgivableSentence}Harbors unforgivable against {TARGET}: {CAUSE}.", vars) : CrText.T("{=CR_ENC_GrudgeUnforgivableOver}Harbors unforgivable against {TARGET}, over {CAUSE}.", vars);
            default: sentence = d.Band.ToString(); break;
         }

         return d.Hint == null ? sentence : sentence + " " + Hint(d.Hint.Value);
      }

      /// <summary>One kindness in the player's language.</summary>
      internal static string Words(AppreciationDisplay d)
      {
         if (d == null) return null;

         var vars = new (string, object)[] {
            ("TARGET", d.TowardThePlayer ? CrText.T("{=CR_ENC_TargetYou}you") : d.TargetName ?? CrText.T("{=CR_ENC_TargetThem}them")),
            ("CAUSE", d.Cause ?? CrText.T("{=CR_ENC_KindCauseFallback}a kindness from before")), ("REPEAT", Repetition(d.Occurrences))
         };
         switch (d.Band)
         {
            case WarmthBand.Fleeting: return CrText.T("{=CR_ENC_KindFleeting}Feels a fleeting warmth toward {TARGET}, for {CAUSE}{REPEAT}.", vars);
            case WarmthBand.SmallKindness: return CrText.T("{=CR_ENC_KindSmallKindness}Carries a small kindness remembered toward {TARGET}, for {CAUSE}{REPEAT}.", vars);
            case WarmthBand.GenuineDebt: return CrText.T("{=CR_ENC_KindGenuineDebt}Holds a genuine debt of gratitude toward {TARGET}, for {CAUSE}{REPEAT}.", vars);
            case WarmthBand.DeepGratitude: return CrText.T("{=CR_ENC_KindDeepGratitude}Cherishes a deep and lasting gratitude toward {TARGET}, for {CAUSE}{REPEAT}.", vars);
            default: return d.Band.ToString();
         }
      }

      /// <summary>How often the same kindness happened, as the clause that follows its cause; empty for once.</summary>
      internal static string Repetition(int occurrences)
      {
         if (occurrences <= 1) return "";
         if (occurrences > AppreciationNarrator.ManyTimesThreshold) return CrText.T("{=CR_ENC_KindRepeatMany}, many times over");

         switch (occurrences)
         {
            case 2: return CrText.T("{=CR_ENC_KindRepeatTwice}, twice over");
            case 3: return CrText.T("{=CR_ENC_KindRepeatThree}, three times over");
            case 4: return CrText.T("{=CR_ENC_KindRepeatFour}, four times over");
            case 5: return CrText.T("{=CR_ENC_KindRepeatFive}, five times over");
            case 6: return CrText.T("{=CR_ENC_KindRepeatSix}, six times over");
            default: return CrText.T("{=CR_ENC_KindRepeatMany}, many times over");
         }
      }

      /// <summary>The resolution hint sentence, once discovered.</summary>
      internal static string Hint(GrudgeResolutionKind kind)
      {
         switch (kind)
         {
            case GrudgeResolutionKind.Amends: return CrText.T("{=CR_ENC_GrudgeHintAmends}A sincere amend might yet mend it.");
            case GrudgeResolutionKind.Gift: return CrText.T("{=CR_ENC_GrudgeHintGift}A worthy gift might soften it.");
            case GrudgeResolutionKind.Deed: return CrText.T("{=CR_ENC_GrudgeHintDeed}Only a deed in their favour would answer for it.");
            case GrudgeResolutionKind.Time: return CrText.T("{=CR_ENC_GrudgeHintTime}Time may be the only balm.");
            case GrudgeResolutionKind.Unforgivable: return CrText.T("{=CR_ENC_GrudgeHintUnforgivable}There is no mending this.");
            default: return "";
         }
      }

      private static string Target(GrudgeDisplay d)
         => d.Target == GrudgeTargetKind.You ? CrText.T("{=CR_ENC_TargetYou}you") : d.Target == GrudgeTargetKind.Unnamed ? CrText.T("{=CR_ENC_TargetThem}them") : d.TargetName;
   }
}
