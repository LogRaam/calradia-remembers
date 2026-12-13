// Code written by Gabriel Mailhot, 21/09/2026.
// What these pin: that the generated views of the system are the views of THIS code, not of last week's.
//
// Gabriel, 21/09/2026: "ces cartes doivent etre regenerees a chaque changement de code. Normalement ce serait un
// trigger dans un pipeline." There is no pipeline that can build this mod, so the suite is the trigger: each test
// regenerates one map from the source and fails if the committed copy differs. He also named the limit himself: "il
// se peut qu'un changement dans le code n'affecte pas les seuils mais un autre mecanisme". So the first two maps are
// the generic net (every type, every edge between namespaces), and the specialised ones come after.
//
// A failure here is never a bug in the code under test. It means the code moved and the map did not: regenerate
// (see ApprovedMap) and commit the map with the change. Its diff is the architectural summary of that change.

#region

using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Maps
{
   [TestFixture]
   public sealed class MapsAreCurrentTests
   {
      // THE GENERIC NET, first half: a concept that already exists is findable BEFORE a second one is written.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_inventory_is_regenerated_THEN_it_matches_the_committed_map()
         => ApprovedMap.Verify(InventoryMap.Path, Generated(InventoryMap.Generate));

      // THE GENERIC NET, second half: a namespace that starts to know another shows up as one new line.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_dependencies_are_regenerated_THEN_they_match_the_committed_map()
         => ApprovedMap.Verify(DependencyMap.Path, Generated(DependencyMap.Generate));

      // ONE LEVEL DOWN: a namespace that splits into separate parts, or a type whose users all live elsewhere.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_placement_is_regenerated_THEN_it_matches_the_committed_map()
         => ApprovedMap.Verify(PlacementMap.Path, Generated(PlacementMap.Generate));

      // THE BEHAVIOUR INDEX. A change inside a method leaves no structural trace, but a behaviour that matters is held
      // by a test, so it shows here. This file existed already and sat ten days stale, for want of exactly this test.
      [Test]
      public void GIVEN_the_mod_suite_as_it_stands_WHEN_the_rules_are_regenerated_THEN_they_match_RULES_md()
         => ApprovedMap.Verify(RulesMap.ModPath, SourceTree.IsReachable ? RulesMap.GenerateForMod(SourceTree.ModTests) : "");

      [Test]
      public void GIVEN_the_sdk_suite_as_it_stands_WHEN_the_rules_are_regenerated_THEN_they_match_the_committed_map()
         => ApprovedMap.Verify(RulesMap.SdkPath, SourceTree.IsReachable ? RulesMap.GenerateForSdk(SourceTree.SdkTests) : "");

      // THE LENSES, one per family of bug this project has actually had. Each header says which report it answers.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_constants_are_regenerated_THEN_they_match_the_committed_map()
         => ApprovedMap.Verify(ConstantsMap.Path, Generated(ConstantsMap.Generate));

      // THE CONCEPT LENS (Gabriel, 28/09/2026): a duplicated concept hides under other names, but reads the same fact of
      // the game. Rank was a prestige score, a stature, a station and a tier, and only a lucky search found it.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_engine_facts_are_regenerated_THEN_they_match_the_committed_map()
         => ApprovedMap.Verify(EngineFactsMap.Path, Generated(EngineFactsMap.Generate));

      // THE INITIATIVE LENS (Gabriel, 30/09/2026, after a baby son asked to discuss warfare): every path where a
      // character acts toward the player, and the one gate each asks.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_initiatives_are_regenerated_THEN_they_match_the_committed_map()
         => ApprovedMap.Verify(ActionsMap.Path, Generated(ActionsMap.Generate));

      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_event_listeners_are_regenerated_THEN_they_match_the_committed_map()
         => ApprovedMap.Verify(EventListenersMap.Path, Generated(EventListenersMap.Generate));

      // Lordfadooboo (Nexus, 16/11/2026): "NPCs Raise World News" off, and companions still brought news; the third switch
      // obeyed by one road and not another. Every MCM setting and every place that reads it, rules and glue alike.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_settings_readers_are_regenerated_THEN_they_match_the_committed_map()
         => ApprovedMap.Verify(SettingsReadersMap.Path, Generated(SettingsReadersMap.Generate));

      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_prompt_sections_are_regenerated_THEN_they_match_the_committed_map()
         => ApprovedMap.Verify(PromptSectionsMap.Path, Generated(PromptSectionsMap.Generate));

      // CatWithFourEyes (Discord, 12/11/2026): "can we have something like manual with prompt pipelines for different
      // things?" Every call to the model, what writes its prompt, and where each editable file goes.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_prompt_pipelines_are_regenerated_THEN_they_match_the_committed_map()
         => ApprovedMap.Verify(PromptPipelinesMap.Path, Generated(PromptPipelinesMap.Generate));

      // Thoragoros1 (Nexus, 10/12/2026) and Gabriel (12/12/2026): a rule added to the turn where a character answers a
      // witness moved no golden prompt, because none rendered that turn. Every headed rule of the prompts and its goldens.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_prompt_rules_are_regenerated_THEN_they_match_the_committed_map()
         => ApprovedMap.Verify(PromptRulesMap.Path, Generated(PromptRulesMap.Generate));

      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_verbs_are_regenerated_THEN_they_match_the_committed_map()
         => ApprovedMap.Verify(VerbsMap.Path, Generated(VerbsMap.Generate));

      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_shared_state_is_regenerated_THEN_it_matches_the_committed_map()
         => ApprovedMap.Verify(SharedStateMap.Path, Generated(SharedStateMap.Generate));

      // Gabriel, 14/11/2026: Tell Don't Ask in this project's terms, the glue deciding with a bare number (GlueDecisionsMap).
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_glue_decisions_are_regenerated_THEN_they_match_the_committed_map()
         => ApprovedMap.Verify(GlueDecisionsMap.Path, Generated(GlueDecisionsMap.Generate));

      // THE PAIRING LENS, asked for by Gabriel on 22/09/2026 after a triage that needed five separate reads to
      // settle whether one audit line meant anything: what TEACHES a verb, what the bridge DEMANDS of it, and
      // which other verbs can change the answer between the two.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_gates_are_regenerated_THEN_they_match_the_committed_map()
         => ApprovedMap.Verify(GatesMap.Path, Generated(GatesMap.Generate));

      // THE TWO READERS (Gabriel, 25/10/2026): Enhanced and Standard are two ways of reading a conversation's actions and
      // must not differ. What each reader is taught, rendered by the real builders from one context.
      [Test]
      public void GIVEN_both_compositions_as_they_stand_WHEN_their_teaching_is_rendered_THEN_it_matches_the_committed_map()
         => ApprovedMap.Verify(CompositionParityMap.Path, Generated(CompositionParityMap.Generate));

      // THE DECISION TABLE. Not a list of declarations but a sweep of the real rules across the whole scale, so a
      // changed cell is a changed behaviour. It is the view Gabriel asked for (one page, two minutes) and the safety
      // net for giving regard a type: see ROADMAP.md.
      [Test]
      public void GIVEN_the_rules_as_they_stand_WHEN_the_regard_scale_is_swept_THEN_every_decision_matches_the_committed_table()
         => ApprovedMap.Verify(RegardDecisionsMap.Path, SourceTree.IsReachable ? RegardDecisionsMap.Generate() : "");

      #region the two contracts

      // These two are not views of the code, they are promises made to people outside it: every player with a
      // campaign in progress, and every modder with a bridge already shipped.
      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_save_format_is_regenerated_THEN_it_matches_the_committed_map()
      {
         // The guard runs HERE as well as in its own test below, because in update mode this test rewrites the
         // committed map, and no runner promises which of the two goes first. A vanished key must be refused before
         // the evidence of it is overwritten.
         RefuseAVanishedSaveKey();
         ApprovedMap.Verify(SaveFormatMap.Path, Generated(SaveFormatMap.Generate));
      }

      [Test]
      public void GIVEN_the_source_as_it_stands_WHEN_the_modder_api_is_regenerated_THEN_it_matches_the_committed_map()
      {
         // Same reasoning as the save format: refuse before update mode can rewrite anything, then record the released
         // snapshot if this run is a release cut.
         RefuseAVanishedApiMember();
         ApprovedMap.Verify(ModderApiMap.Path, Generated(ModderApiMap.Generate));
         RecordTheReleasedApiIfAsked();
      }

      // THE SECOND CHANGE A REGENERATION MAY NOT ABSORB (23/09/2026). A public member that SHIPPED and is no longer
      // there is a bridge already on Nexus failing on a player's machine. The baseline is the surface as released, not
      // the committed map, so a member added and withdrawn between two releases passes freely.
      [Test]
      public void GIVEN_a_released_modder_api_member_WHEN_the_code_no_longer_has_it_THEN_the_suite_refuses_it()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         RefuseAVanishedApiMember();
      }

      // THE ONE CHANGE A REGENERATION MAY NOT ABSORB. Every other map accepts whatever the code now says; that is
      // what regenerating means. A save key that vanishes is a player's letters, grudges or marriage silently never
      // read again on their next load, and nothing else in the suite would notice. Gabriel's hard rule is additive
      // keys only, so this fails in update mode too, until the removal is declared on purpose.
      [Test]
      public void GIVEN_a_save_key_in_the_committed_map_WHEN_the_code_no_longer_writes_it_THEN_the_suite_refuses_it()
      {
         if (!SourceTree.IsReachable) Assert.Ignore($"Cannot see {SourceTree.MissingAnchor}; run `dotnet test`.");

         RefuseAVanishedSaveKey();
      }

      private static void RefuseAVanishedSaveKey()
      {
         if (!SourceTree.IsReachable) return;

         string committedPath = Path.Combine(SourceTree.ModRepo!, SaveFormatMap.Path.Replace('/', Path.DirectorySeparatorChar));
         if (!File.Exists(committedPath)) return; // nothing committed yet, nothing to protect
         if (Environment.GetEnvironmentVariable(AllowSaveKeyRemoval) == "1") return; // declared on purpose

         HashSet<string> before = SaveFormatMap.KeysListedIn(File.ReadAllText(committedPath));
         HashSet<string> now = SaveFormatMap.KeysListedIn(SaveFormatMap.Generate(SourceTree.Production));
         List<string> gone = before.Where(k => !now.Contains(k)).OrderBy(k => k, StringComparer.Ordinal).ToList();

         Assert.That(gone, Is.Empty,
            "These save keys were written by a shipped version and are no longer written: " + string.Join(", ", gone)
          + $". Every campaign in progress loses that data on its next load. If that is truly intended, set {AllowSaveKeyRemoval}=1 "
          + "for the regeneration and say why in the commit.");
      }

      private const string AllowSaveKeyRemoval = "CR_ALLOW_SAVE_KEY_REMOVAL";

      private static void RefuseAVanishedApiMember()
      {
         if (!SourceTree.IsReachable) return;

         string releasedPath = RepoPath(ModderApiGuard.ReleasedPath);
         if (!File.Exists(releasedPath)) return; // no release recorded yet, nothing to protect
         if (Environment.GetEnvironmentVariable(ModderApiGuard.AllowRemovalVariable) == "1") return; // declared on purpose

         string released = File.ReadAllText(releasedPath);
         List<string> gone = ModderApiGuard.Vanished(released, ModderApiMap.Generate(SourceTree.Production));

         Assert.That(gone, Is.Empty,
            $"These public members shipped in {ModderApiGuard.ReleasedVersionOf(released)} and are no longer there:\n  "
          + string.Join("\n  ", gone)
          + "\nA bridge built on them breaks on a player's machine. Put the member back (mark it [Obsolete] and keep it working "
          + $"if it must go), or, if removing it is truly intended, set {ModderApiGuard.AllowRemovalVariable}=1 "
          + "(Tools/Update-Maps.ps1 -AllowApiRemoval), name it under \"For modders\" in the release notes, and say why in the commit.");
      }

      private static void RecordTheReleasedApiIfAsked()
      {
         if (!SourceTree.IsReachable || Environment.GetEnvironmentVariable(ModderApiGuard.RecordVariable) != "1") return;

         string version = ModderApiGuard.VersionIn(File.ReadAllText(RepoPath("SubModule.xml")));
         File.WriteAllText(RepoPath(ModderApiGuard.ReleasedPath),
                           ModderApiGuard.Snapshot(ModderApiMap.Generate(SourceTree.Production).Replace("\r\n", "\n"), version));
      }

      private static string RepoPath(string repoRelativePath)
         => Path.Combine(SourceTree.ModRepo!, repoRelativePath.Replace('/', Path.DirectorySeparatorChar));

      #endregion

      #region private

      /// <summary>Under a runner that cannot see the sources there is nothing to generate; Verify turns that into Ignore.</summary>
      private static string Generated(Func<IReadOnlyList<SourceFile>, string> generate)
         => SourceTree.IsReachable ? generate(SourceTree.Production) : "";

      #endregion
   }
}
