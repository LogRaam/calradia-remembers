// Code written by Gabriel Mailhot, 16/12/2026.
// Whether a task offer asks the player to strike their own side (OwnSideDeedPolicy); when it does, no task is recorded and
// the giver is told why. whiskeypatt (Discord, 16/12/2026): asking a council to relieve his raided village, he was set the
// task of raiding it himself. If this is wrong, the player is handed a raid or a siege on his own land the game will never
// let him carry out, or a fair deed against a foreign realm is refused.

#region

using CalradiaRemembers.Logic.Quests;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class OwnSideDeedPolicyTests
    {
        private static OwnSideDeedFacts Facts(QuestType deed, string target, string player = "empire_w")
            => new() {Deed = deed, TargetSideId = target, PlayerSideId = player};

        // THE REPORT: a raid on a village of the player's own realm.
        [Test]
        public void GIVEN_a_raid_on_a_village_of_the_players_own_realm_WHEN_offered_THEN_it_aims_at_his_own_side()
        {
            OwnSideDeedPolicy.AimsAtOwnSide(Facts(QuestType.RaidVillage, "empire_w")).Should().BeTrue();
        }

        // STAKE: the same mistake with a siege, an attack on the realm, its caravans, or a war on it.
        [TestCase(QuestType.Siege)]
        [TestCase(QuestType.AttackFaction)]
        [TestCase(QuestType.AttackCaravan)]
        [TestCase(QuestType.DeclareWar)]
        public void GIVEN_another_deed_against_the_players_own_side_WHEN_offered_THEN_it_aims_at_his_own_side(QuestType deed)
        {
            OwnSideDeedPolicy.AimsAtOwnSide(Facts(deed, "empire_w")).Should().BeTrue();
        }

        // STAKE: a raid on a foreign realm's village is an ordinary war task and must still be set.
        [Test]
        public void GIVEN_a_raid_on_a_foreign_village_WHEN_offered_THEN_it_does_not_aim_at_his_own_side()
        {
            OwnSideDeedPolicy.AimsAtOwnSide(Facts(QuestType.RaidVillage, "sturgia")).Should().BeFalse();
        }

        // STAKE: a player in no realm owns villages through his clan; his clan is his side.
        [Test]
        public void GIVEN_a_player_in_no_realm_WHEN_a_raid_targets_his_clans_village_THEN_it_aims_at_his_own_side()
        {
            OwnSideDeedPolicy.AimsAtOwnSide(Facts(QuestType.RaidVillage, "player_faction", "player_faction")).Should().BeTrue();
        }

        // STAKE: a deed aimed at a person may target a rival inside the player's own realm; this rule leaves it alone.
        [TestCase(QuestType.AttackLord)]
        [TestCase(QuestType.CapturePrisoner)]
        [TestCase(QuestType.ExecuteEnemy)]
        public void GIVEN_a_deed_against_a_person_of_the_players_realm_WHEN_offered_THEN_this_rule_does_not_refuse_it(QuestType deed)
        {
            OwnSideDeedPolicy.AimsAtOwnSide(Facts(deed, "empire_w")).Should().BeFalse();
        }

        // STAKE: when a side cannot be read, nothing is refused on a guess.
        [Test]
        public void GIVEN_an_unknown_side_WHEN_offered_THEN_it_is_not_refused_on_a_guess()
        {
            OwnSideDeedPolicy.AimsAtOwnSide(Facts(QuestType.RaidVillage, null)).Should().BeFalse();
            OwnSideDeedPolicy.AimsAtOwnSide(Facts(QuestType.RaidVillage, "empire_w", null)).Should().BeFalse();
        }

        // STAKE: the player learns why no task came, and the giver is told this is not the deed, so it does not offer it again.
        [Test]
        public void GIVEN_a_deed_against_the_players_own_side_WHEN_refused_THEN_both_are_told_why()
        {
            var facts = new QuestRefusalFacts {Reason = QuestRefusal.OwnSide, GiverName = "Lord Aldric"};

            QuestRefusalText.ForThePlayer(facts).Should().Be("No task was recorded: Lord Aldric asked a deed against your own realm or house.");
            QuestRefusalText.ForTheCharacter(facts).Should().StartWith("Your last task offer was NOT recorded")
                .And.Contain("the player's own realm or house");
        }
    }
}
