// Code written by Gabriel Mailhot, 04/12/2026.
// TemptationAimPolicy decides whether the woman who pursues the married player also writes to him and seeks him out, and
// what that standing aim says (ROADMAP increment 3b, ratified by Gabriel 03/12/2026: letters and audiences only, its own
// source, withdrawn whenever she stops pursuing; Gabriel 04/12/2026: "tu peux faire 3b et 3c"). Its answer feeds the host's
// daily sync with the CrAims book, which the mailbox and the audience paths read. If it is wrong, a letter of desire
// reaches a player who turned the feature or adult content off, a dead or refused woman keeps writing, or the aim speaks
// of the spouse in ways the game never established.

#region

using CalradiaRemembers.Logic.Aims;
using CalradiaRemembers.Logic.Romance;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Romance
{
   [TestFixture]
   public sealed class TemptationAimPolicyTests
   {
      // STAKE: the pursuer of an active pursuit, with every switch on, is the one case where she writes and seeks him out.
      [Test]
      public void GIVEN_the_pursuer_with_every_switch_on_WHEN_judged_THEN_she_may_write_and_seek_him_out()
         => TemptationAimPolicy.HoldsAnAim(Pursuing()).Should().BeTrue();

      // STAKE: "Enable Temptation" off means nobody pursues the player: no letter of desire may still arrive.
      [Test]
      public void GIVEN_the_feature_turned_off_WHEN_judged_THEN_she_writes_nothing()
         => TemptationAimPolicy.HoldsAnAim(Pursuing(featureEnabled: false)).Should().BeFalse();

      // STAKE: adult content off silences the pursuit everywhere (the pillar's guard), letters and audiences included.
      [Test]
      public void GIVEN_adult_content_off_WHEN_judged_THEN_she_writes_nothing()
         => TemptationAimPolicy.HoldsAnAim(Pursuing(adultContentOn: false)).Should().BeFalse();

      // STAKE: one pursuer at a time: a woman who is not the arc's pursuer (refused, or waiting her turn) does not write.
      [Test]
      public void GIVEN_she_is_not_the_pursuer_WHEN_judged_THEN_she_writes_nothing()
         => TemptationAimPolicy.HoldsAnAim(Pursuing(isThePursuer: false)).Should().BeFalse();

      // STAKE: a letter or an audience from someone dead or gone from the world.
      [Test]
      public void GIVEN_she_is_gone_from_the_world_WHEN_judged_THEN_she_writes_nothing()
         => TemptationAimPolicy.HoldsAnAim(Pursuing(inTheWorld: false)).Should().BeFalse();

      // STAKE: the one gate for a character acting toward the player (age, captivity) holds for her letters too.
      [Test]
      public void GIVEN_the_gate_refuses_her_WHEN_judged_THEN_she_writes_nothing()
         => TemptationAimPolicy.HoldsAnAim(Pursuing(mayAct: false)).Should().BeFalse();

      // STAKE: a pursuit must end (the arc's year): after it, she stops seeking him out.
      [Test]
      public void GIVEN_a_pursuit_that_has_run_its_year_WHEN_judged_THEN_she_writes_nothing()
         => TemptationAimPolicy.HoldsAnAim(Pursuing(runItsCourse: true)).Should().BeFalse();

      // STAKE: she no longer wants him (her intent found no goal): nothing to write about.
      [Test]
      public void GIVEN_no_goal_left_WHEN_judged_THEN_she_writes_nothing()
         => TemptationAimPolicy.HoldsAnAim(Pursuing(goal: TemptationGoal.None)).Should().BeFalse();

      // STAKE: ROADMAP 3b, letters and audiences only. In a conversation the temptation section already carries her
      // desire; voicing the aim there too would say it twice in the same prompt.
      [Test]
      public void GIVEN_her_aim_WHEN_its_channels_are_read_THEN_it_reaches_him_by_letter_and_audience_never_in_conversation()
      {
         TemptationAimPolicy.Channels.HasFlag(AimChannels.Letter).Should().BeTrue();
         TemptationAimPolicy.Channels.HasFlag(AimChannels.Audience).Should().BeTrue();
         TemptationAimPolicy.Channels.HasFlag(AimChannels.Conversation).Should().BeFalse();
      }

      // STAKE: Gabriel's ruling, a woman whose custom shares partners wants to be a consort: her letters say so, as her
      // people allow it, rather than asking for secrecy.
      [Test]
      public void GIVEN_a_consort_goal_WHEN_her_want_is_written_THEN_it_asks_for_a_bond_beside_the_marriage()
         => TemptationAimPolicy.Want(TemptationGoal.Consort).Should().Contain("beside their marriage").And.Contain("custom");

      // STAKE: the hidden lover writes discreetly: a letter of hers that asked for a public bond would contradict her.
      [Test]
      public void GIVEN_a_hidden_lover_goal_WHEN_her_want_is_written_THEN_it_asks_for_secrecy()
         => TemptationAimPolicy.Want(TemptationGoal.HiddenLover).Should().Contain("away from their spouse's eyes").And.Contain("discreetly");

      // STAKE: the pillar's guard, "she never invents a fact about your spouse", reaches her letters too.
      [TestCase(TemptationGoal.Consort)]
      [TestCase(TemptationGoal.HiddenLover)]
      public void GIVEN_any_goal_WHEN_her_want_is_written_THEN_it_forbids_claims_about_the_spouse(TemptationGoal goal)
         => TemptationAimPolicy.Want(goal).Should().Contain("claim nothing about their spouse");

      // STAKE: the aim door cuts a want past its bound mid-sentence; hers must fit whole, guard included.
      [TestCase(TemptationGoal.Consort)]
      [TestCase(TemptationGoal.HiddenLover)]
      public void GIVEN_any_goal_WHEN_her_aim_is_written_THEN_it_fits_the_aim_door_whole(TemptationGoal goal)
      {
         TemptationAimPolicy.Want(goal).Length.Should().BeLessThanOrEqualTo(AimRules.MaxWantChars);
         TemptationAimPolicy.PlayerPart(goal).Length.Should().BeLessThanOrEqualTo(AimRules.MaxPlayerPartChars);
      }

      // STAKE: the aim door refuses an empty want; no goal must give no aim to register at all.
      [Test]
      public void GIVEN_no_goal_WHEN_her_want_is_written_THEN_there_is_nothing_to_write()
         => TemptationAimPolicy.Want(TemptationGoal.None).Should().BeNull();

      private static TemptationAimFacts Pursuing(
         bool featureEnabled = true, bool adultContentOn = true, bool isThePursuer = true, bool inTheWorld = true,
         bool mayAct = true, bool runItsCourse = false, TemptationGoal goal = TemptationGoal.HiddenLover)
         => new() {
            FeatureEnabled = featureEnabled, AdultContentOn = adultContentOn, IsThePursuer = isThePursuer, InTheWorld = inTheWorld,
            MayActTowardPlayer = mayAct, PursuitHasRunItsCourse = runItsCourse, Goal = goal
         };
   }
}
