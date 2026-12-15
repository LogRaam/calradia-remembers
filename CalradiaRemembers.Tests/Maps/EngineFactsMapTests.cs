// Code written by Gabriel Mailhot, 14/12/2026.
// What engine-facts.md reads, checked on planted examples, one per shape its header claims. The map is where a duplicated
// concept is found before a rule is added ("look here before adding a rule"), so a shape it silently misses is a rule nobody
// sees when looking for what already reads the same fact. Found 14/12/2026: every facts object built target-typed
// ("=> new() { ... }") was missing (BirthLetterFacts, LoveConfessionFacts, SecretBondFacts among 24), and a reader building a
// whole facts object stood in for what it reads ("BirthLetterFactsReader.For" credited to HoldsThePlayerDear in place of
// Hero.Spouse). Gabriel's maps skill: "for each source the header claims, plant one example and check it appears".

#region

using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Maps
{
   [TestFixture]
   public sealed class EngineFactsMapTests
   {
      private const string Logic = @"
namespace CalradiaRemembers.Logic
{
   public sealed class PlantedFacts { public bool Wed { get; init; } }
   public sealed class PatternFacts { public bool A { get; init; } public bool B { get; init; } public bool C { get; init; } public bool D { get; init; } }
   public sealed class Stature { }
   public static class PlantedPolicy
   {
      public static bool Decide(PlantedFacts facts) => facts.Wed;
      public static int Rank(Stature stature) => 0;
   }
}";

      private const string Mod = @"
namespace CalradiaRemembers.Mapping
{
   internal static class PlantedFactsReader
   {
      internal static PlantedFacts For(Hero hero) => new() { Wed = hero.Spouse != null };
   }
   internal static class StatureReader
   {
      internal static Stature Of(Hero hero) => null;
   }
   internal sealed class Glue
   {
      private void Run(Hero hero)
      {
         PlantedPolicy.Decide(PlantedFactsReader.For(hero));
         PlantedPolicy.Rank(StatureReader.Of(hero));
         PlantedFacts direct = new() { Wed = hero.IsFemale };
         PatternFacts patterns = new() {
            A = hero is not {IsPrisoner: true},
            B = Hero.MainHero is {Clan: {Tier: 3}},
            C = hero is {Clan.Kingdom: null},
            D = hero switch { {IsLord: true, Age: > 18} => true, _ => false }
         };
      }
   }
}";

      private static string Map()
         => EngineFactsMap.Generate(new[] {
            new SourceFile(Layer.Logic, "CalradiaRemembers.Logic/Planted.cs", Logic),
            new SourceFile(Layer.Mod, "CalradiaRemembers/Mapping/Planted.cs", Mod)
         });

      // STAKE: a facts object built "=> new() { ... }" reads the game unseen, so a second rule reading the same fact is added
      // without the first ever showing up beside it (BirthLetterFacts and 23 more, missing until 14/12/2026).
      [Test]
      public void GIVEN_a_facts_object_built_target_typed_WHEN_the_map_is_generated_THEN_what_fills_it_is_listed()
      {
         Map().Should().Contain("- `PlantedFacts`: `Hero.IsFemale`, `Hero.Spouse`");
      }

      // STAKE: a rule handed a reader's whole facts object shows the reader's name instead of the spouse it reads, and a search
      // for every rule reading Hero.Spouse misses it.
      [Test]
      public void GIVEN_a_reader_that_builds_a_facts_object_WHEN_the_map_is_generated_THEN_the_rule_is_credited_with_what_it_reads()
      {
         string map = Map();

         map.Should().Contain("- `PlantedPolicy.Decide`: `Hero.Spouse`");
         map.Should().NotContain("PlantedFactsReader.For");
      }

      // STAKE: "h is not {IsPrisoner: true}" reads the captivity as surely as "!h.IsPrisoner"; unseen, rewriting one into the
      // other dropped Hero.IsPrisoner from 93 rules to 91 with no read removed (b9cd653, 15/12/2026), and a rule written in the
      // pattern form never shows beside the others reading the same fact.
      [Test]
      public void GIVEN_property_patterns_of_every_shape_WHEN_the_map_is_generated_THEN_each_property_they_test_is_listed()
      {
         Map().Should().Contain("- `PatternFacts`: `Clan.Kingdom`, `Clan.Tier`, `Hero.Age`, `Hero.IsLord`, `Hero.IsPrisoner`");
      }

      // STAKE: rank was compared as a prestige score, a stature, a station and a tier (28/09/2026); a reader giving one concept
      // must stay ONE key, or the rules reading rank scatter over whatever that reader happens to read today.
      [Test]
      public void GIVEN_a_reader_that_gives_one_concept_WHEN_the_map_is_generated_THEN_it_stays_one_key()
      {
         Map().Should().Contain("- `PlantedPolicy.Rank`: `StatureReader.Of`");
      }
   }
}
