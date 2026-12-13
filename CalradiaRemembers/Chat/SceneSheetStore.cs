// Code written by Gabriel Mailhot, 06/12/2026.
// THE SCENE SHEET of one conversation (the observations, 3.0.0). Gabriel 06/12/2026: the scene "pourrait en fait etre
// composee d'avance comme on le fait avec un Tale. Comme ca les objets seraient determines a l'ouverture de la
// conversation, base sur le contexte du jeu"; "tout envoye ne coute pas cher si on pense au CACHE"; and the composer "doit
// fonctionner pour le chat et le captivity event". So the sheet is drawn ONCE per chat window, at its first prompt (by
// then the game knows whether the player is a captive and who holds him), and every character of the scene reads the same
// block on every turn, in the cached prefix. A tale's scene is left out: it has its own findings, and a second list of
// "everything of use here" would contradict them.
#region
using System;
using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Perception;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
#endregion
namespace CalradiaRemembers.Chat
{
   /// <summary>The scene sheet of the open chat window: drawn once at its first prompt, cleared when it closes.</summary>
   internal static class SceneSheetStore
   {
      private static bool _open;
      private static bool _drawn;
      private static SceneSheet _sheet;
      private static string _text;

      /// <summary>A chat window opens: its sheet will be drawn at its first prompt.</summary>
      internal static void Open()
      {
         _open = true;
         _drawn = false;
         _sheet = null;
         _text = null;
      }

      /// <summary>The window is gone: no prompt built after it carries its sheet.</summary>
      internal static void Close()
      {
         _open = false;
         _drawn = false;
         _sheet = null;
         _text = null;
      }

      /// <summary>The sheet drawn for this conversation, or null (no window, a tale's scene, the switch off, nothing drawn yet).</summary>
      internal static SceneSheet SheetNow()
      {
         EnsureDrawn();

         return InATale() || !ModSettings.DrawSceneSheet ? null : _sheet;
      }

      /// <summary>The block for every character's prompt, or null.</summary>
      internal static string TextNow()
      {
         EnsureDrawn();

         return InATale() || !ModSettings.DrawSceneSheet ? null : _text;
      }

      /// <summary>Test seam: draws now from these facts, as the first prompt would.</summary>
      internal static void DrawFrom(SceneSheetFacts facts)
      {
         _open = true;
         _drawn = true;
         _sheet = SceneSheetPolicy.Draw(facts, MBRandomSource.Instance);
         _text = SceneSheetText.Compose(_sheet);
      }

      /// <summary>The entries of the open scene, for listing (cr.scene), or null when there is no editable sheet.</summary>
      internal static IReadOnlyList<SceneSheetEntry> EntriesNow()
      {
         EnsureDrawn();
         return InATale() || !ModSettings.DrawSceneSheet ? null : _sheet?.Entries;
      }

      /// <summary>
      ///   Adds a detail to the open scene (cr.scene add): a plain furnishing by default, a few paces off, so the
      ///   narrator and the characters see it from the next turn. Recomposes the shared block. False when no sheet is open.
      /// </summary>
      internal static bool AddDetail(string words, SceneObjectKind kind, SceneDistance distance)
      {
         EnsureDrawn();
         if (_sheet == null || InATale() || !ModSettings.DrawSceneSheet || string.IsNullOrWhiteSpace(words)) return false;

         var entry = new SceneSheetEntry {
            Spec = new SceneObjectSpec {Key = KeyFrom(words), Words = words.Trim(), Kind = kind},
            Distance = distance
         };
         var entries = new List<SceneSheetEntry>(_sheet.Entries) {entry};
         _sheet = new SceneSheet {Place = _sheet.Place, Entries = entries};
         _text = SceneSheetText.Compose(_sheet);
         ModLog.Info($"[SCENE] console added: {words.Trim()} ({kind}, {distance}); {entries.Count} object(s).");

         return true;
      }

      /// <summary>Removes every detail of the open scene whose words or key contain <paramref name="match" /> (cr.scene remove). Returns how many went.</summary>
      internal static int RemoveDetail(string match)
      {
         EnsureDrawn();
         if (_sheet == null || InATale() || !ModSettings.DrawSceneSheet || string.IsNullOrWhiteSpace(match)) return 0;

         string m = match.Trim();
         var kept = _sheet.Entries.Where(e => !MatchesEntry(e, m)).ToList();
         int removed = _sheet.Entries.Count - kept.Count;
         if (removed > 0)
         {
            _sheet = new SceneSheet {Place = _sheet.Place, Entries = kept};
            _text = SceneSheetText.Compose(_sheet);
            ModLog.Info($"[SCENE] console removed {removed} matching '{m}'; {kept.Count} object(s).");
         }

         return removed;
      }

      /// <summary>Where the player stands, as the game knows it now.</summary>
      internal static ScenePlaceFacts PlaceFactsNow()
      {
         PartyBase captor = PlayerCaptivity.IsCaptive ? PlayerCaptivity.CaptorParty : null;
         Settlement settlement = captor?.Settlement ?? Hero.MainHero?.CurrentSettlement ?? PlayerEncounter.LocationEncounter?.Settlement;

         return new ScenePlaceFacts {
            PlayerIsCaptive = PlayerCaptivity.IsCaptive,
            HeldInASettlement = captor?.IsSettlement == true,
            CaptorIsBandit = captor?.MobileParty?.IsBandit == true || captor?.Settlement?.IsHideout == true,
            InSettlement = settlement != null,
            IsTown = settlement?.IsTown == true,
            IsVillage = settlement?.IsVillage == true,
            IsCastle = settlement?.IsCastle == true,
            IsHideout = settlement?.IsHideout == true,
            RoomId = settlement != null ? GameState.BannerlordGameStateBridge.CurrentLocationId() : null,
            InArmy = MobileParty.MainParty?.Army != null
         };
      }

      #region private

      private static bool MatchesEntry(SceneSheetEntry e, string match)
         => e?.Spec != null
            && ((e.Spec.Key != null && e.Spec.Key.IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0)
                || (e.Spec.Words != null && e.Spec.Words.IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0));

      private static string KeyFrom(string words)
         => "console_" + new string(words.Trim().ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());

      private static bool InATale() => ChatManager.ActiveViewModel?.IsExplorationScene == true;

      private static void EnsureDrawn()
      {
         // Thoragoros1 (Nexus, 10/12/2026): the player who sets the scene himself turns this off. Not marked drawn, so a
         // switch turned back on mid-conversation draws at the next prompt.
         if (!_open || _drawn || InATale() || !ModSettings.DrawSceneSheet) return;

         _drawn = true;
         try
         {
            ScenePlace place = ScenePlaceRules.From(PlaceFactsNow());
            DrawFrom(new SceneSheetFacts {Place = place, Surroundings = Quests.AuthoredQuestBehavior.Surroundings()});
            ModLog.Info($"[SCENE] the sheet is drawn for {place}: {_sheet?.Entries.Count ?? 0} object(s).");
         }
         catch (Exception ex)
         {
            _sheet = null;
            _text = null;
            ModLog.Error($"[SCENE] the scene sheet could not be drawn: {ex.GetType().Name}: {ex.Message}");
         }
      }

      #endregion
   }
}
