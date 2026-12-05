// Code written by Gabriel Mailhot, 04/12/2026.
// How an escort or a joint army ends, in the player's language. AdaletNamluda55 (Discord, 04/12/2026, Turkish translation,
// v2.9.1) met English after translating every file: these sentences were composed by a Logic formatter, out of reach of the
// game's translation, and the untranslated-text map could not see them until 82f22fa. This renders the same sentences by key,
// as QuestOfferView does for the task offer (batch J2).
//
// EscortContinuationPolicy.Describe, JointAttackPolicy.DescribeEnd, .Describe and .Question stay the English specification (their tests pin what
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

        /// <summary>What a lord tells the player when the joint army cannot be raised; empty when it can.</summary>
        internal static string Refusal(JointAttackRefusal refusal, string lordName)
        {
            string who = string.IsNullOrWhiteSpace(lordName) ? CrText.T("{=CR_ESCORT_JointHe}He") : lordName.Trim();

            switch (refusal)
            {
                case JointAttackRefusal.NoPartyOfHisOwn: return CrText.T("{=CR_ESCORT_JointNoParty}({WHO} leads no company to march with yours.)", ("WHO", who));
                case JointAttackRefusal.NotTheSameRealm: return CrText.T("{=CR_ESCORT_JointOtherRealm}({WHO} can only share an army with a lord of the same realm.)", ("WHO", who));
                case JointAttackRefusal.CommittedElsewhere: return CrText.T("{=CR_ESCORT_JointCommitted}({WHO} is already in an army, a siege or a battle.)", ("WHO", who));
                case JointAttackRefusal.PlayerNotFree: return CrText.T("{=CR_ESCORT_JointPlayerNotFree}(You are already in an army, a siege or a battle, or not free to march.)");
                case JointAttackRefusal.NoOneMayLead: return CrText.T("{=CR_ESCORT_JointNoLeader}(Neither of you may lead an army: mercenaries cannot.)");
                case JointAttackRefusal.NoTarget: return CrText.T("{=CR_ESCORT_JointNoTarget}(No enemy within reach could be named for the attack.)");
                default: return "";
            }
        }

        /// <summary>The refusal when the player already marches in a joint army.</summary>
        internal static string AlreadyInArmy() => CrText.T("{=CR_ESCORT_JointAlready}(You already march in a joint army.)");

        /// <summary>The notice when the enemy a lord meant to attack can no longer be found as the army was to be raised.</summary>
        internal static string EnemyGone(string lordName)
            => CrText.T("{=CR_ESCORT_JointEnemyGone}The enemy {NAME} meant to attack can no longer be found.", ("NAME", lordName));

        /// <summary>The notice when the player did not set out in time and the army was never raised.</summary>
        internal static string NotSetOutInTime() => CrText.T("{=CR_ESCORT_JointNotSetOut}You did not set out in time; the army was never raised.");

        /// <summary>The Y/n question before the army forms, saying who commands and against what.</summary>
        internal static string Question(JointAttackLeader leader, string lordName, string targetName)
        {
            string who = string.IsNullOrWhiteSpace(lordName) ? CrText.T("{=CR_ESCORT_JointThem}them") : lordName.Trim();
            string what = string.IsNullOrWhiteSpace(targetName) ? CrText.T("{=CR_ESCORT_JointTheEnemy}the enemy") : targetName.Trim();

            return leader == JointAttackLeader.Npc
                ? CrText.T("{=CR_ESCORT_JointAskMarch}March in {WHO}'s army against {WHAT}? Your party follows theirs until it is done.", ("WHO", who), ("WHAT", what))
                : CrText.T("{=CR_ESCORT_JointAskRaise}Raise an army with {WHO} against {WHAT}, under your command?", ("WHO", who), ("WHAT", what));
        }

        /// <summary>What the player is told after the yes: the army forms once they are back on the open map.</summary>
        internal static string RaisedLater(JointAttackLeader leader, string lordName, string targetName)
            => leader == JointAttackLeader.Npc
                ? CrText.T("{=CR_ESCORT_JointMarchLater}Once you are back on the road, you march in {NAME}'s army against {TARGET}.", ("NAME", lordName), ("TARGET", targetName))
                : CrText.T("{=CR_ESCORT_JointJoinLater}Once you are back on the road, {NAME} joins your army against {TARGET}.", ("NAME", lordName), ("TARGET", targetName));
    }
}
