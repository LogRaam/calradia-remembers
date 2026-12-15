// Code written by Gabriel Mailhot, 15/12/2026.
// What prompt-pipelines.md says about the files a player may edit: which member holds each one, and who reads it. A player
// told "(no reader found)" for a file the mod does read stops editing it, and a modder looking for where a station text
// enters the prompt finds nothing. Found 15/12/2026: the station definitions began to load on first ask (8b18beb), the
// member that loads them called ReadFile, and the generator took any such member for the loader itself; every
// stations/{key}.txt showed no reader though three asked for it. Gabriel's maps skill: "for each source the header claims,
// plant one example and check it appears".

#region

using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Maps
{
   [TestFixture]
   public sealed class PromptPipelinesMapTests
   {
      private const string Loader = @"
namespace CalradiaRemembers.Mapping
{
   public static class NarrativeLoader
   {
      private static string _world;
      private static string _lore;
      private static readonly Dictionary<string, string> _defs = new();

      public static string World => _world;

      public static void Load()
      {
         _world = ReadFile(""world.txt"", ""world"");
         Warm(""first"");
      }

      public static string Lore()
      {
         if (_lore != null) return _lore;
         return _lore = ReadFile(""lore.txt"", ""lore"");
      }

      public static string Definition(string key)
         => _defs.TryGetValue(key, out string d) ? d : LoadDefinition(key);

      private static void Warm(string key) => LoadDefinition(key);

      private static string LoadDefinition(string key)
         => _defs[key] = ReadFile($""defs/{key}.txt"", key);

      private static string ReadFile(string name, string label) => """";
   }
}";

      private const string Glue = @"
namespace CalradiaRemembers.Chat
{
   internal sealed class Teller
   {
      private string Tell(string key) => NarrativeLoader.World + NarrativeLoader.Lore() + NarrativeLoader.Definition(key);
   }
}";

      private static string Map()
         => PromptPipelinesMap.Generate(new[] {
            new SourceFile(Layer.Mod, "CalradiaRemembers/Mapping/NarrativeLoader.cs", Loader),
            new SourceFile(Layer.Mod, "CalradiaRemembers/Chat/Teller.cs", Glue)
         });

      // STAKE: a file loaded on first ask (a station a mod names, 8b18beb) showed "(no reader found)", so the map told players
      // and modders that the text they edit reaches no prompt.
      [Test]
      public void GIVEN_files_loaded_on_first_ask_directly_or_through_a_private_member_WHEN_the_map_is_generated_THEN_their_readers_are_listed()
      {
         string map = Map();

         map.Should().Contain("| `lore.txt` | `Lore` | `Teller.Tell` |");
         map.Should().Contain("| `defs/{key}.txt` | `Definition` | `Teller.Tell` |");
      }

      // STAKE: the member that fills the loader at start is a door in, not out; listed as a door, every file would seem read
      // by whoever calls Load, and a file nothing reads would never show.
      [Test]
      public void GIVEN_the_member_that_fills_the_loader_WHEN_the_map_is_generated_THEN_it_is_not_a_door()
      {
         string map = Map();

         map.Should().Contain("| `world.txt` | `World` | `Teller.Tell` |");
         map.Should().NotContain("`Load`");
      }

      // STAKE: a file the mod ships that no code reads is either dead text a player will edit in vain, or this generator gone
      // blind again (15/12/2026). Either way it is red, never a line to regenerate past.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_editable_files_are_mapped_THEN_every_one_has_a_reader()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         List<string> unread = PromptPipelinesMap.Generate(SourceTree.Production)
                                                 .Split('\n')
                                                 .Where(l => l.Contains(PromptPipelinesMap.NoReader))
                                                 .Select(l => l.Trim())
                                                 .ToList();

         unread.Should().BeEmpty("a file NarrativeLoader reads has no reader outside it. Read it where it belongs, stop shipping it, "
                               + "or fix PromptPipelinesMap if the reader is there and unseen. All of them: " + string.Join("; ", unread));
      }
   }
}
