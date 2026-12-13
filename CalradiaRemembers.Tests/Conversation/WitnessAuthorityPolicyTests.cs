// Code written by Gabriel Mailhot, 13/12/2026.
// Whose word sends a witness out, and whether a departure a reply wrote is carried out. Coffee (Discord, 13/12/2026) wanted
// to talk "without a certain person" instead of emptying the room with Request Private and inviting people back. Gabriel
// (13/12/2026): asked in the chat; one under the main character's orders is sent out by the main character; "c'est plutot le
// jeu de pouvoir qui doit determiner comment ca se passe"; and when a character asks the player's companion to leave, "c'est
// le joueur qui decidera". What breaks if it is wrong: a lord sends the player's companion away on his own say, a vassal
// ignores his liege, or a peer obeys a request nobody present had the standing to make.

#region

using CalradiaRemembers.Logic.Conversation;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Conversation
{
   [TestFixture]
   public sealed class WitnessAuthorityPolicyTests
   {
      // STAKE: the player's companion is the player's to send away; whatever else holds, no character commands them.
      [Test]
      public void GIVEN_the_players_own_companion_WHEN_read_THEN_they_answer_to_the_player_even_in_the_speakers_hall()
      {
         WitnessAuthorityPolicy.AnswersTo(new WitnessAuthorityFacts {IsThePlayersOwn = true, SpeakerOwnsTheVenue = true})
            .Should().Be(WitnessAnswersTo.ThePlayer);
      }

      // STAKE: Gabriel's own case: one under the main character's orders is sent out by the main character.
      [Test]
      public void GIVEN_the_speaker_heads_the_witness_clan_WHEN_read_THEN_they_answer_to_the_speaker()
      {
         WitnessAuthorityPolicy.AnswersTo(new WitnessAuthorityFacts {SpeakerLeadsTheirClan = true})
            .Should().Be(WitnessAnswersTo.TheSpeaker);
      }

      // STAKE: a vassal answers to his sovereign; a queen asked to send her lord out must be the one who decides.
      [Test]
      public void GIVEN_the_speaker_rules_the_witness_realm_WHEN_read_THEN_they_answer_to_the_speaker()
      {
         WitnessAuthorityPolicy.AnswersTo(new WitnessAuthorityFacts {SpeakerRulesTheirRealm = true})
            .Should().Be(WitnessAnswersTo.TheSpeaker);
      }

      // STAKE: a player who rules a realm commands its lords; a host's lesser word must not outrank the player's.
      [Test]
      public void GIVEN_the_player_rules_the_witness_realm_and_the_talk_is_in_the_speakers_hall_WHEN_read_THEN_they_answer_to_the_player()
      {
         WitnessAuthorityPolicy.AnswersTo(new WitnessAuthorityFacts {PlayerRulesTheirRealm = true, SpeakerOwnsTheVenue = true})
            .Should().Be(WitnessAnswersTo.ThePlayer);
      }

      // STAKE: the closest bond comes first: a man whose clan head is the speaker answers to him, even in a realm the player rules.
      [Test]
      public void GIVEN_the_speaker_heads_their_clan_and_the_player_rules_their_realm_WHEN_read_THEN_they_answer_to_the_speaker()
      {
         WitnessAuthorityPolicy.AnswersTo(new WitnessAuthorityFacts {SpeakerLeadsTheirClan = true, PlayerRulesTheirRealm = true})
            .Should().Be(WitnessAnswersTo.TheSpeaker);
      }

      // STAKE: a guest in the speaker's own hall goes at the host's word (the rule Request Private already holds, Modslave).
      [Test]
      public void GIVEN_a_guest_in_the_speakers_own_hall_WHEN_read_THEN_they_answer_to_the_speaker()
      {
         WitnessAuthorityPolicy.AnswersTo(new WitnessAuthorityFacts {SpeakerOwnsTheVenue = true})
            .Should().Be(WitnessAnswersTo.TheSpeaker);
      }

      // STAKE: a peer on neutral ground is nobody's to send out: he goes only if he chooses to.
      [Test]
      public void GIVEN_no_tie_WHEN_read_THEN_they_answer_to_no_one_here()
      {
         WitnessAuthorityPolicy.AnswersTo(new WitnessAuthorityFacts()).Should().Be(WitnessAnswersTo.NoOneHere);
      }

      // STAKE: Gabriel: "si un NPC demande a un compagnon du joueur de quitter, c'est le joueur qui decidera". A reply in
      // which the lord sends Halla out, with the player never naming her, must leave her in the room.
      [Test]
      public void GIVEN_the_players_own_and_the_player_did_not_name_them_WHEN_the_reply_has_them_leave_THEN_they_stay()
      {
         WitnessAuthorityPolicy.MayLeave(new WitnessDepartureFacts {AnswersTo = WitnessAnswersTo.ThePlayer, PlayerNamedThem = false})
            .Should().BeFalse();
      }

      // STAKE: the old road keeps working: "Halla, leave us" sends her out.
      [Test]
      public void GIVEN_the_players_own_and_the_player_named_them_WHEN_the_reply_has_them_leave_THEN_they_go()
      {
         WitnessAuthorityPolicy.MayLeave(new WitnessDepartureFacts {AnswersTo = WitnessAnswersTo.ThePlayer, PlayerNamedThem = true})
            .Should().BeTrue();
      }

      // STAKE: Coffee's ask: a lord's own man, or a peer who agrees to go, leaves when the reply shows it; the speaker was told
      // beforehand whose word it is, so the mod carries out what was written.
      [TestCase(WitnessAnswersTo.TheSpeaker)]
      [TestCase(WitnessAnswersTo.NoOneHere)]
      public void GIVEN_one_who_is_not_the_players_WHEN_the_reply_has_them_leave_THEN_they_go(WitnessAnswersTo answersTo)
      {
         WitnessAuthorityPolicy.MayLeave(new WitnessDepartureFacts {AnswersTo = answersTo}).Should().BeTrue();
      }

      // STAKE: the companion held captive in a captor's scene cannot walk out of it, whoever says so.
      [Test]
      public void GIVEN_the_captive_victim_WHEN_the_reply_has_them_leave_THEN_they_stay()
      {
         WitnessAuthorityPolicy.MayLeave(new WitnessDepartureFacts {AnswersTo = WitnessAnswersTo.ThePlayer, IsCaptiveVictim = true, PlayerNamedThem = true})
            .Should().BeFalse();
      }

      // STAKE: a prisoner the player brought is told to everyone as "unable to leave"; sending them off would contradict the
      // scene the prompt describes, and before 13/12/2026 no road let them go.
      [Test]
      public void GIVEN_a_prisoner_the_player_brought_WHEN_the_reply_has_them_leave_THEN_they_stay_even_when_named()
      {
         WitnessAuthorityPolicy.MayLeave(new WitnessDepartureFacts {AnswersTo = WitnessAnswersTo.ThePlayer, IsBroughtCaptive = true, PlayerNamedThem = true})
            .Should().BeFalse();
      }

      // STAKE: the player rarely types a full name with its epithet; the given name must be enough, and a title alone never.
      [TestCase("Halla, leave us for a moment.", "Halla the Swift", true)]
      [TestCase("*turns to Oros* Give us the room.", "Sir Oros", true)]
      [TestCase("Yes, sir, I understand.", "Sir Oros", false)]
      [TestCase("Leave us, Halla the Swift.", "Halla the Swift", true)]
      [TestCase("Hallam, wait outside.", "Halla", false)]
      [TestCase("Very well.", "Halla", false)]
      [TestCase("Ajin's place is outside.", "Ajin", true)]
      public void GIVEN_a_player_line_WHEN_it_is_read_for_a_name_THEN_only_the_witness_named_counts(string line, string name, bool named)
      {
         WitnessAuthorityPolicy.NamesThem(line, name).Should().Be(named);
      }
   }
}
