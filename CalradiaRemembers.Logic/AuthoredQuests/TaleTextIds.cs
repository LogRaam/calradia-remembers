// Code written by Gabriel Mailhot, 02/12/2026.
// A written tale's player-facing words, translatable (Gabriel, 02/12/2026: "j'ai besoin de tout mettre le texte qui est
// dans CR disponible comme ressources pouvant etre traduites"; the tales were decided in with batch F). A tale is a JSON
// file its author writes in English, so its words carry no id of their own: the id comes from the tale's STRUCTURE, the
// tale id and the key of the stage, choice or ending that holds the line. Nothing is added to the JSON, and a modder's
// tale gets its ids from its own tale id. One place derives them: the display code asks for the id of a line it shows,
// and the English template translators copy is generated from Lines, so the two cannot drift.
//
// What is here is what the player reads. canvas, facts, knowers, memory, consequences, binds, encounters and hazards are
// text for the model: they stay English, as every prompt does.

#region

using System;
using System.Collections.Generic;
using System.Text;

#endregion

namespace CalradiaRemembers.Logic.AuthoredQuests
{
   /// <summary>One line of a tale the player reads: its translation id, its English, and the field it comes from.</summary>
   public sealed class TaleLine
   {
      public string Id { get; init; }
      public string English { get; init; }

      /// <summary>The JSON path the line is written at, for the reader of the template ("stages[the_request].journal").</summary>
      public string Field { get; init; }
   }

   /// <summary>The ids of a tale's player-facing lines, and the list of those lines. Pure.</summary>
   public static class TaleTextIds
   {
      public const string Prefix = "CR_TALE_";

      /// <summary>The tale's part of every id: its id, without a leading "cr_", every character outside A-Z a-z 0-9 made "_".</summary>
      public static string Key(string questId)
      {
         string id = (questId ?? "").Trim();
         if (id.StartsWith("cr_", StringComparison.OrdinalIgnoreCase)) id = id.Substring(3);

         return Clean(id);
      }

      public static string Title(string questId) => Prefix + Key(questId) + "_Title";

      public static string StageJournal(string questId, string stageId) => Stage(questId, stageId) + "_Journal";

      public static string ChoiceLabel(string questId, string stageId, AuthoredChoice choice) => Choice(questId, stageId, choice?.Id) + "_Label";

      public static string ChoiceJournal(string questId, string stageId, AuthoredChoice choice) => Choice(questId, stageId, choice?.Id) + "_Journal";

      public static string SceneTitle(string questId, string stageId) => Stage(questId, stageId) + "_Scene_Title";

      public static string SceneClosing(string questId, string stageId) => Stage(questId, stageId) + "_Scene_Closing";

      public static string FindingText(string questId, string stageId, AuthoredFinding finding) => Stage(questId, stageId) + "_Finding_" + Clean(finding?.Id) + "_Text";

      /// <summary>The band's name on the map: the stage's own band, or the band of <paramref name="choice" /> when one is given.</summary>
      public static string SpawnName(string questId, string stageId, AuthoredChoice choice) => Spawner(questId, stageId, choice?.Id) + "_Spawn_Name";

      /// <summary>The line written in the journal when the player loses to that band.</summary>
      public static string DefeatJournal(string questId, string stageId, AuthoredChoice choice) => Spawner(questId, stageId, choice?.Id) + "_Spawn_Defeat_Journal";

      public static string RewardJournal(string questId) => Prefix + Key(questId) + "_Reward_Journal";

      public static string EndingJournal(string questId, string endingId) => Prefix + Key(questId) + "_Ending_" + Clean(endingId) + "_Journal";

      public static string FailureJournal(string questId) => Prefix + Key(questId) + "_Failure_Journal";

      /// <summary>The popup that offers the tale on the map (on_map) or from a scenario (on_scenario): its text, its yes and its no.</summary>
      public static string Invitation(string questId, bool onMap) => Offer(questId, onMap, "Invitation");

      public static string Accept(string questId, bool onMap) => Offer(questId, onMap, "Accept");

      public static string Decline(string questId, bool onMap) => Offer(questId, onMap, "Decline");

      /// <summary>Every player-facing line of the tale that is written, in the order the file tells them.</summary>
      public static IReadOnlyList<TaleLine> Lines(AuthoredQuest q)
      {
         var lines = new List<TaleLine>();
         if (q == null) return lines;

         string t = q.Id;
         void Add(string id, string english, string field)
         {
            if (!string.IsNullOrWhiteSpace(english)) lines.Add(new TaleLine {Id = id, English = english, Field = field});
         }

         Add(Title(t), q.Title, "title");
         Offered(q, q.OnMap?.Invitation, q.OnMap?.Accept, q.OnMap?.Decline, true, "on_map", Add);
         Offered(q, q.OnScenario?.Invitation, q.OnScenario?.Accept, q.OnScenario?.Decline, false, "on_scenario", Add);

         foreach (AuthoredStage s in q.Stages ?? new List<AuthoredStage>())
         {
            if (s == null || string.IsNullOrWhiteSpace(s.Id)) continue;

            string at = $"stages[{s.Id}]";
            Add(StageJournal(t, s.Id), s.Journal, at + ".journal");
            AuthoredScene scene = s.Objective?.Scene;
            if (scene != null)
            {
               Add(SceneTitle(t, s.Id), scene.Title, at + ".objective.scene.title");
               foreach (AuthoredFinding f in scene.Findings ?? new List<AuthoredFinding>())
                  if (f != null && !string.IsNullOrWhiteSpace(f.Id)) Add(FindingText(t, s.Id, f), f.Text, $"{at}.objective.scene.findings[{f.Id}].text");
               Add(SceneClosing(t, s.Id), scene.Closing, at + ".objective.scene.closing");
            }

            AuthoredSpawn spawn = s.Objective?.Spawn;
            if (spawn != null)
            {
               Add(SpawnName(t, s.Id, null), spawn.Name, at + ".objective.spawn.name");
               Add(DefeatJournal(t, s.Id, null), spawn.OnDefeat?.Journal, at + ".objective.spawn.on_defeat.journal");
            }

            foreach (AuthoredChoice c in s.Choices ?? new List<AuthoredChoice>())
            {
               if (c == null || string.IsNullOrWhiteSpace(c.Id)) continue;

               string chosen = $"{at}.choices[{c.Id}]";
               Add(ChoiceLabel(t, s.Id, c), c.Label, chosen + ".label");
               Add(ChoiceJournal(t, s.Id, c), c.Journal, chosen + ".journal");
               AuthoredSpawn own = c.Objective?.Spawn;
               if (own == null) continue;

               Add(SpawnName(t, s.Id, c), own.Name, chosen + ".objective.spawn.name");
               Add(DefeatJournal(t, s.Id, c), own.OnDefeat?.Journal, chosen + ".objective.spawn.on_defeat.journal");
            }
         }

         Add(RewardJournal(t), q.Reward?.Journal, "reward.journal");
         foreach (KeyValuePair<string, AuthoredOutcome> e in q.Endings ?? new Dictionary<string, AuthoredOutcome>())
            if (!string.IsNullOrWhiteSpace(e.Key)) Add(EndingJournal(t, e.Key), e.Value?.Journal, $"endings.{e.Key}.journal");
         Add(FailureJournal(t), q.Failure?.Journal, "failure.journal");

         return lines;
      }

      #region private

      private static void Offered(AuthoredQuest q, string invitation, string accept, string decline, bool onMap, string field, Action<string, string, string> add)
      {
         // The popup is shown only with its invitation: an accept or decline of a tale with none is never read.
         if (string.IsNullOrWhiteSpace(invitation)) return;

         add(Invitation(q.Id, onMap), invitation, field + ".invitation");
         add(Accept(q.Id, onMap), accept, field + ".accept");
         add(Decline(q.Id, onMap), decline, field + ".decline");
      }

      private static string Offer(string questId, bool onMap, string part) => Prefix + Key(questId) + (onMap ? "_OnMap_" : "_OnScenario_") + part;

      private static string Stage(string questId, string stageId) => Prefix + Key(questId) + "_Stage_" + Clean(stageId);

      private static string Choice(string questId, string stageId, string choiceId) => Stage(questId, stageId) + "_Choice_" + Clean(choiceId);

      private static string Spawner(string questId, string stageId, string choiceId)
         => string.IsNullOrEmpty(choiceId) ? Stage(questId, stageId) : Choice(questId, stageId, choiceId);

      private static string Clean(string text)
      {
         var sb = new StringBuilder();
         foreach (char c in (text ?? "").Trim()) sb.Append(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' ? c : '_');

         return sb.ToString();
      }

      #endregion
   }
}
