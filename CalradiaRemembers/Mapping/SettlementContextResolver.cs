// Code written by Gabriel Mailhot, 10/07/2026.
// Player report (SuperGraham339, 2026-07-10): NPCs have a poor sense of geography and invent where places sit
// (a lord described a Vlandian border castle as lying "toward Empire territory" when the game's own encyclopedia
// says its pass leads to Battania). The game already holds authoritative, always-current geography, so rather
// than a hand-authored lorebook that would drift, this grounds the NPC from the engine: the encyclopedia blurb
// of where they stand, plus, for any settlement the player names, its blurb and a bearing computed from the map.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Social;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>
   ///   Builds a ready-to-inject geography note for the LLM prompt from live map data. Includes the encyclopedia
   ///   blurb of the settlement the NPC currently stands in, and for each settlement named in the player's
   ///   message a compact fact line (culture, holder, bearing from the NPC) followed by its own blurb. Returns
   ///   null when nothing concrete can be said. The prompt header and the "treat as fact" rule are added by the
   ///   SDK's <c>PromptBuilder</c>; this returns only the body.
   /// </summary>
   public static class SettlementContextResolver
   {
      private const int MinTokenLength = 3;

      // Cap the mentioned-place facts so a message full of place names cannot bloat the prompt.
      private const int MaxMentionedPlaces = 3;

      // A place name rarely collides with a common word, but a few guards stop "town"/"ville" and the like
      // from matching every hamlet named that.
      private static readonly HashSet<string> StopWords =
         new(StringComparer.OrdinalIgnoreCase) {
            "the", "and", "for", "you", "your", "this", "that", "with", "from", "have", "are", "was",
            "les", "des", "que", "une", "est", "pour", "dans", "avec",
            "town", "castle", "village", "ville", "place", "here", "there"
         };

      /// <summary>
      ///   The geography-grounding body, or null when the NPC has no current settlement blurb and the player
      ///   named no recognisable place. <paramref name="playerMessage" /> may be null (only the self-blurb
      ///   is then produced).
      /// </summary>
      public static string Resolve(Hero npc, string playerMessage)
      {
         if (npc == null) return null;

         var sb = new StringBuilder();

         Settlement here = npc.CurrentSettlement;
         if (here != null)
         {
            // The kind of place comes first, port included (CamelThumb, 11/12/2026: lords denied the port of Lageta, which
            // War Sails gave it and its encyclopedia text never mentions).
            string blurb = Blurb(here);
            sb.AppendLine(string.IsNullOrEmpty(blurb)
               ? $"You stand in {here.Name}, a {KindOf(here)}."
               : $"You stand in {here.Name}, a {KindOf(here)}: {blurb}");

            // Nobody (Discord, 13/12/2026): "Epicrotea being steppe adjacent or Hvalvik being a couple day ride from Vlandia".
            string nearby = NearbyPlacesText.Line(Nearest(npc, here));
            if (nearby != null) sb.AppendLine(nearby);
         }

         // tashmetu (17/12/2026): a place far off means what the speaker's life lets it mean (SubjectReachPolicy).
         bool anyUnknown = false;
         foreach (Settlement s in MatchMentioned(playerMessage, here))
         {
            switch (SubjectReachReader.OfPlace(npc, s))
            {
               case SubjectReach.Unknown:
                  anyUnknown = true;
                  sb.AppendLine($"- {SubjectReachPolicy.UnknownPlaceLine(s.Name?.ToString())}");
                  break;
               case SubjectReach.ByName:
                  sb.AppendLine($"- {SubjectReachPolicy.ByNamePlaceLine(new NamedPlaceFacts {Name = s.Name?.ToString(), Culture = s.Culture?.Name?.ToString(), Kind = KindOf(s), Bearing = Bearing(npc, s)})}");
                  break;
               default:
                  sb.AppendLine($"- {FactLine(npc, s)}");
                  break;
            }
         }

         if (anyUnknown) sb.AppendLine(SubjectReachPolicy.UnknownWayOut);

         string note = sb.ToString().TrimEnd();

         return string.IsNullOrWhiteSpace(note) ? null : note;
      }

      /// <summary>"port town", "town", "castle with a harbour", "castle", "village" or "holding", from the engine.</summary>
      internal static string KindOf(Settlement s)
         => SettlementKindWording.Of(s == null ? null : new SettlementKindFacts {IsTown = s.IsTown, IsCastle = s.IsCastle, IsVillage = s.IsVillage, HasPort = s.HasPort});

      #region private

      /// <summary>The towns and castles nearest <paramref name="here" />, closest first, with kind, holder and bearing.</summary>
      private static List<NearbyPlace> Nearest(Hero npc, Settlement here)
      {
         Vec2 from = here.GetPosition2D;

         return Settlement.All
                          .Where(s => s != null && s != here && (s.IsTown || s.IsCastle))
                          .OrderBy(s => from.Distance(s.GetPosition2D))
                          .Take(NearbyPlacesText.Count)
                          .Select(s => new NearbyPlace {Name = s.Name?.ToString(), Kind = KindOf(s), HeldBy = s.MapFaction?.Name?.ToString(), Bearing = Bearing(npc, s)})
                          .ToList();
      }

      /// <summary>A settlement's authoritative encyclopedia blurb, trimmed, or null when it has none.</summary>
      private static string Blurb(Settlement s)
      {
         string ency = s.EncyclopediaText?.ToString();

         return string.IsNullOrWhiteSpace(ency) ? null : ency.Trim();
      }

      /// <summary>Culture, kind and holder, a bearing from the NPC, then the settlement's own blurb.</summary>
      private static string FactLine(Hero npc, Settlement s)
      {
         string kind = KindOf(s);
         string culture = s.Culture?.Name?.ToString();
         string cultureClause = string.IsNullOrEmpty(culture) ? $"a {kind}" : $"a {culture} {kind}";

         string faction = s.MapFaction?.Name?.ToString();
         string holder = string.IsNullOrEmpty(faction) ? "" : $" held by {faction}";

         string bearing = Bearing(npc, s);
         string bearingClause = string.IsNullOrEmpty(bearing) ? "" : $", {bearing}";

         string blurb = Blurb(s);
         string blurbClause = string.IsNullOrEmpty(blurb) ? "" : $" {blurb}";

         return $"{s.Name}: {cultureClause}{holder}{bearingClause}.{blurbClause}";
      }

      /// <summary>
      ///   A human bearing (direction + coarse distance) of <paramref name="target" /> from where the NPC
      ///   stands. Null when the NPC is not in a settlement (no fixed reference point) or the target IS that
      ///   settlement.
      /// </summary>
      private static string Bearing(Hero npc, Settlement target)
      {
         Settlement basis = npc.CurrentSettlement;

         if (basis == null || basis == target) return null;

         Vec2 from = basis.GetPosition2D;
         Vec2 to = target.GetPosition2D;

         return GeographyDescriber.Bearing(new MapPoint(from.X, from.Y).StepTo(new MapPoint(to.X, to.Y)), from.Distance(to));
      }

      /// <summary>
      ///   Settlements whose name shares a token with the player's message (capped, deduped). Internal (not
      ///   private) so <c>ExternalVerbAdapter</c>'s pre-response entity resolution (Extension Surface actions
      ///   guidance) reuses this exact matching instead of reimplementing it.
      /// </summary>
      internal static List<Settlement> MatchMentioned(string playerMessage, Settlement exclude)
      {
         var result = new List<Settlement>();

         if (string.IsNullOrWhiteSpace(playerMessage)) return result;

         HashSet<string> tokens = ExtractTokens(playerMessage);

         if (tokens.Count == 0) return result;

         var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

         foreach (Settlement s in Settlement.All)
         {
            if (s == null || s == exclude) continue;
            if (!(s.IsTown || s.IsCastle || s.IsVillage)) continue;

            var name = s.Name?.ToString();

            if (string.IsNullOrEmpty(name)) continue;
            if (!seen.Add(s.StringId)) continue;
            if (!NameSharesToken(name, tokens)) continue;

            result.Add(s);
            if (result.Count >= MaxMentionedPlaces) break;
         }

         // CamelThumb (11/12/2026) wrote "Legata" for Lageta: a capitalised word that names no place exactly finds the
         // map's name one or two letters off (PlaceNameMatch), the closest one, once.
         if (result.Count < MaxMentionedPlaces) AddMisspelt(playerMessage, exclude, result);

         return result;
      }

      private static void AddMisspelt(string playerMessage, Settlement exclude, List<Settlement> result)
      {
         var places = Settlement.All.Where(s => s != null && s != exclude && (s.IsTown || s.IsCastle || s.IsVillage) && !string.IsNullOrEmpty(s.Name?.ToString())).ToList();
         var exactParts = new HashSet<string>(places.SelectMany(s => NameParts(s.Name.ToString())).Select(NameNormalization.Fold), StringComparer.OrdinalIgnoreCase);

         foreach (string word in Regex.Split(playerMessage, @"[^\p{L}]+"))
         {
            if (word.Length < PlaceNameMatch.MinLooseLength || StopWords.Contains(word) || exactParts.Contains(NameNormalization.Fold(word))) continue;

            Settlement best = places.Where(s => !result.Contains(s))
                                    .Select(s => (s, edits: NameParts(s.Name.ToString()).Where(part => PlaceNameMatch.IsNear(word, part))
                                                                                       .Select(part => PlaceNameMatch.Edits(NameNormalization.Fold(word).ToLowerInvariant(), NameNormalization.Fold(part).ToLowerInvariant()))
                                                                                       .DefaultIfEmpty(int.MaxValue).Min()))
                                    .Where(x => x.edits < int.MaxValue)
                                    .OrderBy(x => x.edits)
                                    .Select(x => x.s)
                                    .FirstOrDefault();
            if (best == null) continue;

            result.Add(best);
            if (result.Count >= MaxMentionedPlaces) return;
         }
      }

      private static IEnumerable<string> NameParts(string name)
         => name.Split(new[] {' ', '-'}, StringSplitOptions.RemoveEmptyEntries).Where(part => part.Length >= MinTokenLength && !StopWords.Contains(part));

      private static HashSet<string> ExtractTokens(string message)
      {
         var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

         foreach (string word in Regex.Split(message, @"[^\p{L}]+"))
         {
            if (word.Length < MinTokenLength) continue;
            if (StopWords.Contains(word)) continue;

            // Diacritic-folded so a place typed plainly still matches its accented map name (same folding
            // ContextualNameResolver applies to hero names).
            tokens.Add(NameNormalization.Fold(word));
         }

         return tokens;
      }

      private static bool NameSharesToken(string name, HashSet<string> tokens)
      {
         foreach (string part in name.Split(new[] {' ', '-'}, StringSplitOptions.RemoveEmptyEntries))
         {
            if (part.Length < MinTokenLength) continue;
            if (StopWords.Contains(part)) continue;
            if (tokens.Contains(NameNormalization.Fold(part))) return true;
         }

         return false;
      }

      #endregion
   }
}
