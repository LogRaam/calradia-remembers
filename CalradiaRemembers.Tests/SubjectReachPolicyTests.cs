// Code written by Gabriel Mailhot, 17/12/2026.
// Whether a character knows a person or place the player named (SubjectReachPolicy). tashmetu (Nexus, 17/12/2026), from
// EvilPoptart1987 and Nobody: "why would a sixteen-year-old Vlandian girl know a notable from a rural village in Nordvyg?
// [...] A sheltered young noble should know her family, her town and its neighbours, the great lords of her realm and a few
// famous names from abroad. A lord who travels and fights would know much more." Gabriel (17/12/2026): one rule for it, the
// coming of age (18) ends a sheltered noble's youth, on by default. The answer decides what the prompt says of the name: told
// as before, said to be known only by hearsay, or said to be unknown. If it is wrong, a sheltered girl recites a far village's
// headman, or a lord who rides to war is told he never heard of a neighbouring castle.

#region

using CalradiaRemembers.Logic.Social;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class SubjectReachPolicyTests
   {
      private static SubjectReach Reach(SpeakerBreadth breadth, SubjectKind kind, bool sameRealm = false, bool near = false, bool tied = false)
         => SubjectReachPolicy.Decide(new SubjectReachFacts {Breadth = breadth, Kind = kind, SameRealm = sameRealm, Near = near, Tied = tied});

      // THE REPORT: a sixteen-year-old noble girl who has not ridden out has never heard of a notable in a far foreign village.
      [Test]
      public void GIVEN_a_young_noble_at_home_WHEN_the_player_names_a_far_foreign_notable_THEN_she_has_never_heard_of_them()
      {
         SpeakerBreadth girl = SubjectReachPolicy.BreadthOf(new SpeakerBreadthFacts {IsNoble = true, Age = 16, ComingOfAge = 18});

         Reach(girl, SubjectKind.Commoner).Should().Be(SubjectReach.Unknown);
         Reach(girl, SubjectKind.Village).Should().Be(SubjectReach.Unknown);
      }

      // tashmetu: "the great lords of her realm and a few famous names from abroad".
      [Test]
      public void GIVEN_a_young_noble_at_home_WHEN_the_player_names_great_names_THEN_she_knows_her_realm_and_famous_names_abroad()
      {
         SpeakerBreadth girl = SubjectReachPolicy.BreadthOf(new SpeakerBreadthFacts {IsNoble = true, Age = 16, ComingOfAge = 18});

         Reach(girl, SubjectKind.Ruler, sameRealm: true).Should().Be(SubjectReach.Known);
         Reach(girl, SubjectKind.Ruler).Should().Be(SubjectReach.ByName);
         Reach(girl, SubjectKind.Noble, sameRealm: true).Should().Be(SubjectReach.ByName);
         Reach(girl, SubjectKind.Town).Should().Be(SubjectReach.ByName);
      }

      // Gabriel (17/12/2026): "18 ans". At the coming of age a noble at home has the court's breadth.
      [Test]
      public void GIVEN_a_noble_at_home_WHEN_they_come_of_age_THEN_they_know_the_great_names_of_the_realm()
      {
         SubjectReachPolicy.BreadthOf(new SpeakerBreadthFacts {IsNoble = true, Age = 17, ComingOfAge = 18}).Should().Be(SpeakerBreadth.Local);
         SubjectReachPolicy.BreadthOf(new SpeakerBreadthFacts {IsNoble = true, Age = 18, ComingOfAge = 18}).Should().Be(SpeakerBreadth.Court);

         Reach(SpeakerBreadth.Court, SubjectKind.Noble, sameRealm: true).Should().Be(SubjectReach.Known);
         Reach(SpeakerBreadth.Court, SubjectKind.Castle, sameRealm: true).Should().Be(SubjectReach.Known);
      }

      // tashmetu: "lords who travel and fight keep what CR gives them". A far notable was already named without trade or
      // home to someone with no tie; hearsay says exactly that. Places are told as before.
      [Test]
      public void GIVEN_a_lord_who_rides_to_war_WHEN_the_player_names_far_foreign_places_and_people_THEN_he_keeps_what_he_was_told()
      {
         SpeakerBreadth lord = SubjectReachPolicy.BreadthOf(new SpeakerBreadthFacts {IsNoble = true, Age = 40, Travels = true});

         lord.Should().Be(SpeakerBreadth.Wide);
         Reach(lord, SubjectKind.Village).Should().Be(SubjectReach.Known);
         Reach(lord, SubjectKind.Castle).Should().Be(SubjectReach.Known);
         Reach(lord, SubjectKind.Noble).Should().Be(SubjectReach.Known);
         Reach(lord, SubjectKind.Commoner).Should().Be(SubjectReach.ByName);
      }

      // tashmetu: "close kin, the person they're talking to, and anyone in the same place are always known".
      [Test]
      public void GIVEN_any_speaker_WHEN_the_named_one_is_tied_to_them_or_nearby_THEN_they_are_known()
      {
         Reach(SpeakerBreadth.Local, SubjectKind.Commoner, tied: true).Should().Be(SubjectReach.Known);
         Reach(SpeakerBreadth.Local, SubjectKind.Village, near: true).Should().Be(SubjectReach.Known);
         Reach(SpeakerBreadth.Local, SubjectKind.Noble, tied: true).Should().Be(SubjectReach.Known);
      }

      // STAKE: a commoner at home knows her own realm's lords by name; a stranger lord of another realm far off is unknown.
      [Test]
      public void GIVEN_a_commoner_at_home_WHEN_lords_are_named_THEN_her_own_realms_are_names_and_far_foreign_ones_unknown()
      {
         SpeakerBreadth headman = SubjectReachPolicy.BreadthOf(new SpeakerBreadthFacts {Age = 50});

         Reach(headman, SubjectKind.Noble, sameRealm: true).Should().Be(SubjectReach.ByName);
         Reach(headman, SubjectKind.Noble).Should().Be(SubjectReach.Unknown);
         Reach(headman, SubjectKind.Castle, sameRealm: true).Should().Be(SubjectReach.ByName);
      }

      // STAKE: a ruler hears of everyone; a companion or a wanderer travels. Neither is narrowed.
      [Test]
      public void GIVEN_a_ruler_or_a_traveller_WHEN_their_breadth_is_read_THEN_it_is_the_widest()
      {
         SubjectReachPolicy.BreadthOf(new SpeakerBreadthFacts {IsRuler = true, IsNoble = true, Age = 60}).Should().Be(SpeakerBreadth.Wide);
         SubjectReachPolicy.BreadthOf(new SpeakerBreadthFacts {Travels = true, Age = 25}).Should().Be(SpeakerBreadth.Wide);
      }

      // CamelThumb (11/12/2026): a port must stay a port; SuperGraham339 (10/07/2026): where a place lies is given, never
      // invented. A place known by name keeps both and loses its holder and its description.
      [Test]
      public void GIVEN_a_place_known_by_name_WHEN_worded_THEN_it_keeps_its_kind_and_bearing_and_says_it_is_hearsay()
      {
         string line = SubjectReachPolicy.ByNamePlaceLine(new NamedPlaceFacts {Name = "Lageta", Culture = "Imperial", Kind = "port town", Bearing = "a long way to the south"});

         line.Should().Contain("Imperial port town").And.Contain("a long way to the south").And.Contain("only by name and hearsay");
      }

      // The knowledge packs' rule: a bare prohibition is obeyed by silence or filled in; the unknown gets a way out.
      [Test]
      public void GIVEN_an_unknown_name_WHEN_worded_THEN_the_character_may_say_so_and_ask_and_never_invent()
      {
         SubjectReachPolicy.UnknownLabel.Should().Contain("never heard of");
         SubjectReachPolicy.UnknownWayOut.Should().Contain("say so plainly").And.Contain("ask the player").And.Contain("Never invent");
      }
   }
}
