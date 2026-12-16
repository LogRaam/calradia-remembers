// Code written by Gabriel Mailhot, 15/12/2026.
// Whether a character near the player still writes to him. Gabriel (15/12/2026): "une lettre c'est pour couvrir de la
// distance. Pas de lettre si dans la même armée, les gens peuvent se parler parce qu'ils sont à proximité", and of a letter
// already on the road when they come near: deliver it anyway, but drop the ones that only talk. The answer decides, at the
// courier's departure, at its arrival and at the date-based delivery, whether a letter is dropped. Wrong, and an army-mate
// congratulates the player by courier on the battle they fought side by side (whiskeypatt, Discord 15/12/2026), or a marriage
// proposal or a war summons is lost because its sender happened to ride close.

#region

using CalradiaRemembers.Logic.Letters;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class LetterNearnessPolicyTests
    {
        // whiskeypatt (Discord, 15/12/2026): in the same army as the player, a lord sent word of the battle they had both
        // fought and asked to be found elsewhere. STAKE: a courier between two who march together.
        [Test]
        public void GIVEN_a_victory_letter_from_someone_in_the_players_army_WHEN_it_would_reach_him_THEN_it_is_dropped()
        {
            LetterNearnessPolicy.DropsAsNear(LetterReason.BattleVictory, new LetterNearnessFacts {Beside = true, TravelDays = 0f})
                                .Should().BeTrue();
        }

        // Gabriel (15/12/2026): "il faudrait que le joueur et le NPC soient à une certaine distance"; one courier day.
        // STAKE: a lord camped just outside the walls, not in the same town, still writing instead of riding over.
        [Test]
        public void GIVEN_a_sender_less_than_a_days_ride_away_WHEN_judged_THEN_he_is_near_enough_to_talk()
        {
            LetterNearnessPolicy.IsNear(new LetterNearnessFacts {TravelDays = LetterNearnessPolicy.NearWithinDays - 0.1f}).Should().BeTrue();
        }

        // STAKE: a letter from a day's ride or more is what letters are for.
        [Test]
        public void GIVEN_a_sender_a_days_ride_away_or_more_WHEN_judged_THEN_he_writes()
        {
            LetterNearnessPolicy.IsNear(new LetterNearnessFacts {TravelDays = LetterNearnessPolicy.NearWithinDays}).Should().BeFalse();
            LetterNearnessPolicy.DropsAsNear(LetterReason.BattleVictory, new LetterNearnessFacts {TravelDays = 6f}).Should().BeFalse();
        }

        // STAKE: a sender whose position cannot be read (no party, no settlement) is not taken for near; his letter goes.
        [Test]
        public void GIVEN_a_sender_whose_position_cannot_be_read_WHEN_judged_THEN_he_is_not_near()
        {
            LetterNearnessPolicy.IsNear(new LetterNearnessFacts {TravelDays = -1f}).Should().BeFalse();
        }

        // Gabriel (15/12/2026): "plutôt que de retenir on devrait livrer quand même". STAKE: a proposal, a summons, a demand,
        // a birth lost because the sender came close; what the letter sets in motion would never happen.
        [Test]
        public void GIVEN_a_letter_that_sets_something_in_motion_WHEN_its_sender_is_near_THEN_it_is_delivered_anyway()
        {
            var beside = new LetterNearnessFacts {Beside = true, TravelDays = 0f};
            foreach (LetterReason reason in new[] {
                        LetterReason.MarriageProposal, LetterReason.WarSummons, LetterReason.WarLevyDemand, LetterReason.SpouseDivorceDemand,
                        LetterReason.BirthAnnouncement, LetterReason.PrisonerOffer, LetterReason.ServiceOffer, LetterReason.JealousThreat,
                        LetterReason.FromAnotherMod
                     })
                LetterNearnessPolicy.DropsAsNear(reason, beside).Should().BeFalse(reason.ToString());
        }

        // STAKE: the player wrote first; the answer he waits for never comes because the two met on the road.
        [Test]
        public void GIVEN_a_reply_to_a_letter_the_player_wrote_WHEN_its_sender_is_near_THEN_it_is_delivered()
        {
            LetterNearnessPolicy.DropsAsNear(LetterReason.PlayerLetterReply, new LetterNearnessFacts {Beside = true}).Should().BeFalse();
        }

        // Gabriel (15/12/2026): "on jette les lettres qui ne font que parler". STAKE: longing, news or congratulations by
        // courier from someone standing beside the player.
        [Test]
        public void GIVEN_letters_that_only_talk_WHEN_their_sender_is_near_THEN_they_are_dropped()
        {
            var near = new LetterNearnessFacts {TravelDays = 0.5f};
            foreach (LetterReason reason in new[] {
                        LetterReason.TournamentVictory, LetterReason.RealmTidings, LetterReason.RomanticCorrespondence,
                        LetterReason.SpouseCorrespondence, LetterReason.AwaitingReply, LetterReason.PatrolReport
                     })
                LetterNearnessPolicy.DropsAsNear(reason, near).Should().BeTrue(reason.ToString());
        }

        // Gabriel (15/12/2026): "plutot que de retenir on devrait livrer quand meme". A confession of love or a tournament
        // admirer's note used to wait until the sender rode away. STAKE: a declaration held back for weeks, or never
        // read, because the one who wrote it travels in the player's army.
        [Test]
        public void GIVEN_a_love_confession_or_an_admirers_note_WHEN_the_sender_is_beside_THEN_it_is_kept_for_delivery()
        {
            var beside = new LetterNearnessFacts {Beside = true, TravelDays = 0f};
            LetterNearnessPolicy.DropsAsNear(LetterReason.LoveConfession, beside).Should().BeFalse();
            LetterNearnessPolicy.DropsAsNear(LetterReason.TournamentAdmirer, beside).Should().BeFalse();
        }
    }
}
