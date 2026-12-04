// Code written by Gabriel Mailhot, 04/12/2026.
// How an escort or a joint army ends, in the player's language. AdaletNamluda55 (Discord, 04/12/2026, Turkish translation,
// v2.9.1) met English after translating every file: these sentences were composed by a Logic formatter, out of reach of the
// game's translation, and the untranslated-text map could not see them until 82f22fa. This renders the same sentences by key,
// as QuestOfferView does for the task offer (batch J2).
//
// EscortContinuationPolicy.Describe and JointAttackPolicy.DescribeEnd stay the English specification (their tests pin what
// they say); EscortContinuationPolicyTranslationTests checks that every key's English, filled, is what they write, so the
// copies cannot drift apart.

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Escort;

#endregion

namespace CalradiaRemembers.Escort
{
    /// <summary>The notices of an escort or a joint army coming to an end, in the player's language.</summary>
    internal static class EscortTextView
    {
        /// <summary>The sentence for the reason an escort ended; empty while it has not.</summary>
        internal static string Describe(EscortEndReason reason, string lordName)
        {
            string who = string.IsNullOrWhiteSpace(lordName) ? CrText.T("{=CR_ESCORT_YourEscort}Your escort") : lordName.Trim();

            switch (reason)
            {
                case EscortEndReason.SummonedByLiege:
                    return CrText.T("{=CR_ESCORT_EndSummoned}{WHO} breaks off: his liege has called the muster, and he must answer it. He rides for the war.", ("WHO", who));
                case EscortEndReason.WarWithPlayer:
                    return CrText.T("{=CR_ESCORT_EndWar}{WHO} turns away. There is war between your realms now, and no promise outlives that.", ("WHO", who));
                case EscortEndReason.LordCaptured:
                    return CrText.T("{=CR_ESCORT_EndCaptured}{WHO} has been taken prisoner and rides with you no longer.", ("WHO", who));
                case EscortEndReason.LordDead:
                    return CrText.T("{=CR_ESCORT_EndDead}{WHO} rides with you no longer.", ("WHO", who));
                case EscortEndReason.TermExpired:
                    return CrText.T("{=CR_ESCORT_EndTerm}{WHO} has ridden with you as long as he agreed to, and returns to his own business.", ("WHO", who));
                default:
                    return "";
            }
        }

        /// <summary>The sentence for the way a joint army ended; empty while it has not.</summary>
        internal static string DescribeEnd(JointAttackEnd end, string lordName)
        {
            string who = string.IsNullOrWhiteSpace(lordName) ? CrText.T("{=CR_ESCORT_YourAlly}Your ally") : lordName.Trim();

            switch (end)
            {
                case JointAttackEnd.TargetDone: return CrText.T("{=CR_ESCORT_JointDone}The attack is done. {WHO} returns to other business.", ("WHO", who));
                case JointAttackEnd.Peace: return CrText.T("{=CR_ESCORT_JointPeace}Peace was made with the enemy. {WHO} returns to other business.", ("WHO", who));
                case JointAttackEnd.ArmyGone:
                case JointAttackEnd.SomeoneDown: return CrText.T("{=CR_ESCORT_JointBrokenUp}The army you raised with {WHO} has broken up.", ("WHO", who));
                case JointAttackEnd.TermOver: return CrText.T("{=CR_ESCORT_JointTermOver}The days promised are spent, and {WHO} returns to other business.", ("WHO", who));
                default: return "";
            }
        }
    }
}
