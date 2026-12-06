// Code written by Gabriel Mailhot, 06/12/2026.
// A notable with a trouble of their own ground asks the player for a word when they walk in (the LocalNeed trigger).
// CatWithFourEyes (Discord, 04/12/2026) wanted notables with "local interests - like disperse a band or clear a hideout in
// their sight range, or bring them some products, not represented on market"; Gabriel (06/12/2026), asked whether notables
// should raise those asks themselves: "oui". If this is wrong, a notable never asks unprompted, asks again for a task the player
// already carries, every notable of a town queues up to ask about the same bandits, or a notable rides out on the road with no
// party to ride with.

#region

using CalradiaRemembers.Logic;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class LocalNeedAudienceTests
   {
      // THE RULING ("oui"): a notable with a trouble of their own ground asks for a word, as the least urgent reason.
      [Test]
      public void GIVEN_a_notable_with_a_local_need_and_nothing_else_WHEN_the_reason_is_chosen_THEN_it_is_local_need_in_a_fief()
      {
         var f = new InterceptionFacts {HoldsLocalNeed = true};

         InterceptionPolicy.Choose(f).Should().Be(InterceptionTrigger.LocalNeed);
         FiefAudiencePolicy.ChooseFiefValid(f).Should().Be(InterceptionTrigger.LocalNeed);
      }

      // STAKE: news of the player's deed, a grudge or a kindness owed come first; the trouble waits a visit.
      [Test]
      public void GIVEN_a_local_need_and_a_fresh_deed_WHEN_the_reason_is_chosen_THEN_the_deed_comes_first()
      {
         InterceptionPolicy.Choose(new InterceptionFacts {HoldsLocalNeed = true, HeardRecentPlayerDeed = true}).Should().Be(InterceptionTrigger.HeardOfDeed);
         InterceptionPolicy.Choose(new InterceptionFacts {HoldsLocalNeed = true, HoldsSignificantAppreciation = true}).Should().Be(InterceptionTrigger.AppreciationOwed);
      }

      // STAKE: a notable has no party: he never rides out after the player on the road.
      [Test]
      public void GIVEN_the_local_need_reason_WHEN_road_validity_is_read_THEN_it_is_fief_only()
      {
         InterceptionPolicy.IsRoadValid(InterceptionTrigger.LocalNeed).Should().BeFalse();
         FiefAudiencePolicy.IsFiefValid(InterceptionTrigger.LocalNeed).Should().BeTrue();
      }

      // STAKE: the player already carries her task: she does not ask again; nor does she ask with nothing to ask.
      [Test]
      public void GIVEN_a_task_already_carried_or_no_need_WHEN_asked_whether_she_raises_it_THEN_she_does_not()
      {
         FiefAudiencePolicy.RaisesLocalNeed(new LocalNeedAudienceFacts {HasPressingNeed = true, MayGiveTasks = true}).Should().BeTrue();
         FiefAudiencePolicy.RaisesLocalNeed(new LocalNeedAudienceFacts {HasPressingNeed = true, MayGiveTasks = true, CarriesTaskFromThem = true}).Should().BeFalse();
         FiefAudiencePolicy.RaisesLocalNeed(new LocalNeedAudienceFacts()).Should().BeFalse();
         FiefAudiencePolicy.RaisesLocalNeed(null).Should().BeFalse();
      }

      // STAKE: where no task may be given at all (an intimate mode, two at war), she would be told to ask one the talk cannot hold.
      [Test]
      public void GIVEN_no_task_may_be_given_in_the_talk_WHEN_asked_whether_she_raises_it_THEN_she_does_not()
      {
         FiefAudiencePolicy.RaisesLocalNeed(new LocalNeedAudienceFacts {HasPressingNeed = true}).Should().BeFalse();
      }

      // STAKE: the bandits around a town are every notable's there: once one asked, the others do not queue up to ask again.
      [Test]
      public void GIVEN_the_same_trouble_asked_lately_WHEN_another_notable_would_raise_it_THEN_he_does_not()
      {
         FiefAudiencePolicy.RaisesLocalNeed(new LocalNeedAudienceFacts {HasPressingNeed = true, MayGiveTasks = true, TroubleAskedRecently = true}).Should().BeFalse();
         FiefAudiencePolicy.TroubleKey(" bandits around Pravend ").Should().Be(FiefAudiencePolicy.TroubleKey("bandits around Pravend"));
      }
   }
}
