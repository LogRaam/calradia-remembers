// Code written by Gabriel Mailhot, 23/10/2026.
// The Heart section's intimate lines. Gabriel (23/10/2026), after cr.heart_seed showed a love story with nothing of its
// nights: "j'aimerais tester les relations sexuelles consensuelles et CNC.. elles doivent s'afficher dans le profil du joueur
// et des NPC impliques. En mode Hardcore uniquement." His rulings: CNC means the forced captive scenes; "les scenes forcees
// subies par le joueur ne sont pas affichees sur la page du joueur. Les actes que le joueur a fait subir peuvent apparaitre.
// Les scenes intimes consentantes apparaissent sur la page du joueur"; a sober detail, "du genre de quelque chose que le
// joueur aurait pu ecrire dans son journal intime"; lines added to Heart. So: the nights counted and dated, never their
// content. The prisoners the player took by force were first told here too; Gabriel (23/10/2026): "Heart doit etre une
// section sur l'amour et le desir. L'evenement 'take by force' devrait etre une autre section avec des actions
// reprehensibles", so they moved to the player's Misdeeds section (MisdeedsPagePolicy).
// The tastes the player has learned of a character in bed (IntimateActReading) are named here too; Gabriel (27/10/2026):
// "pour les preferences il faudrait le nommer car le joueur pourrait ne pas s'en souvenir". Only what the player learned,
// never a taste still undiscovered.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Romance
{
   /// <summary>The nights the player shared with one character, as the page tells them.</summary>
   public sealed class HeartNightsFacts
   {
      /// <summary>The character's name, for the player's page.</summary>
      public string Name { get; init; }

      /// <summary>The in-game days of the character's intimate memories with the player; a day held twice is one night.</summary>
      public IReadOnlyList<int> NightDays { get; init; } = Array.Empty<int>();
   }

   /// <summary>What the player has learned of a character's tastes in bed.</summary>
   public sealed class HeartTastesFacts
   {
      /// <summary>The character is a woman (the line's pronouns).</summary>
      public bool IsFemale { get; init; }

      /// <summary>The gestures they love.</summary>
      public IReadOnlyList<IntimateAct> Loved { get; init; } = Array.Empty<IntimateAct>();

      /// <summary>The gestures they dislike.</summary>
      public IReadOnlyList<IntimateAct> Disliked { get; init; } = Array.Empty<IntimateAct>();

      /// <summary>The gestures they are less fond of.</summary>
      public IReadOnlyList<IntimateAct> LessFond { get; init; } = Array.Empty<IntimateAct>();

      /// <summary>The tastes the player has learned (RomanticProfile.KnownActs).</summary>
      public IReadOnlyList<IntimateAct> Known { get; init; } = Array.Empty<IntimateAct>();
   }

   /// <summary>The nights the player shared with one character, as a key: how many and when.</summary>
   public sealed class HeartNights
   {
      /// <summary>The character's name.</summary>
      public string Name { get; init; }

      /// <summary>How many nights (a day held twice is one).</summary>
      public int Count { get; init; }

      /// <summary>The day of the first night.</summary>
      public int FirstDay { get; init; }

      /// <summary>The day of the last night.</summary>
      public int LastDay { get; init; }
   }

   /// <summary>How a clause of the tastes line speaks of its gestures.</summary>
   public enum HeartTasteKind
   {
      Loves,
      LessFond,
      Dislikes
   }

   /// <summary>One clause of the tastes line: how they feel, and the gestures.</summary>
   public sealed class HeartTasteClause
   {
      /// <summary>How they feel about the gestures.</summary>
      public HeartTasteKind Kind { get; init; }

      /// <summary>The gestures, in their own order.</summary>
      public IReadOnlyList<IntimateAct> Acts { get; init; } = Array.Empty<IntimateAct>();
   }

   /// <summary>The tastes line as a key.</summary>
   public sealed class HeartTastes
   {
      /// <summary>The character is a woman.</summary>
      public bool Female { get; init; }

      /// <summary>The clauses, in the order the line tells them (loves, less fond, dislikes).</summary>
      public IReadOnlyList<HeartTasteClause> Clauses { get; init; } = Array.Empty<HeartTasteClause>();
   }

   /// <summary>The intimate lines of the Heart section: their gate and their words.</summary>
   public static class HeartIntimacyPolicy
   {
      private static readonly string[] Numbers = {"", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve"};

      /// <summary>Shown only at Hardcore (Gabriel, 23/10/2026).</summary>
      public static bool Shows(AdultContentLevel level) => level == AdultContentLevel.Hardcore;

      /// <summary>The line on the character's page, in the player's second person; null when they never shared a night.</summary>
      public static string NightsLine(HeartNightsFacts f, Func<int, string> when)
      {
         HeartNights n = Nights(f);

         return n == null ? null : NightsWords(n, when);
      }

      /// <summary>The line on the player's page for one partner; null when they never shared a night.</summary>
      public static string NightsRecapLine(HeartNightsFacts f, Func<int, string> when)
      {
         HeartNights n = Nights(f);

         return n == null ? null : NightsRecapWords(n, when);
      }

      /// <summary>The nights as a key (how many, the first and the last day), or null when they never shared one. The encyclopedia words it in the player's language.</summary>
      public static HeartNights Nights(HeartNightsFacts f)
      {
         IReadOnlyList<int> days = (f?.NightDays ?? Array.Empty<int>()).Distinct().OrderBy(d => d).ToList();

         return days.Count == 0 ? null : new HeartNights {Name = f.Name, Count = days.Count, FirstDay = days[0], LastDay = days[days.Count - 1]};
      }

      /// <summary>The line of the character's page in English.</summary>
      public static string NightsWords(HeartNights n, Func<int, string> when)
         => n.Count == 1 ? $"You shared a night together in {when(n.FirstDay)}." : $"You have shared {CountWord(n.Count)} nights together, {Span(n, when)}.";

      /// <summary>The line of the player's page in English.</summary>
      public static string NightsRecapWords(HeartNights n, Func<int, string> when)
         => n.Count == 1 ? $"A night with {n.Name}, in {when(n.FirstDay)}." : $"{Capitalised(CountWord(n.Count))} nights with {n.Name}, {Span(n, when)}.";

      /// <summary>The number as the English line writes it: a word up to twelve, digits after.</summary>
      public static string CountWord(int n) => n < Numbers.Length ? Numbers[n] : n.ToString();

      /// <summary>The largest count the English line writes as a word.</summary>
      public static int LargestCountWord => Numbers.Length - 1;

      /// <summary>
      ///   The line on the character's page naming the tastes the player has learned: "In bed she loves being on top, is
      ///   less fond of crude words, and does not like being handled roughly." Null when nothing has been learned.
      /// </summary>
      public static string TastesLine(HeartTastesFacts f)
      {
         HeartTastes t = Tastes(f);
         if (t == null) return null;

         string her = t.Female ? "her" : "him";
         string Said(HeartTasteClause c)
         {
            string acts = Joined(c.Acts.Select(a => Taste(a, t.Female, her)).ToList());

            return c.Kind switch {HeartTasteKind.Loves => "loves " + acts, HeartTasteKind.LessFond => "is less fond of " + acts, _ => "does not like " + acts};
         }

         List<string> clauses = t.Clauses.Select(Said).ToList();
         string said = clauses.Count == 1 ? clauses[0] : string.Join(", ", clauses.Take(clauses.Count - 1)) + ", and " + clauses[clauses.Count - 1];

         return $"In bed {(t.Female ? "she" : "he")} {said}.";
      }

      /// <summary>The tastes the player has learned as a key (the clauses in their order, each with its gestures), or null when nothing has been learned.</summary>
      public static HeartTastes Tastes(HeartTastesFacts f)
      {
         if (f == null) return null;
         IReadOnlyList<IntimateAct> known = f.Known ?? Array.Empty<IntimateAct>();
         List<IntimateAct> loved = Learned(f.Loved, known, new List<IntimateAct>());
         List<IntimateAct> disliked = Learned(f.Disliked, known, loved);
         List<IntimateAct> lessFond = Learned(f.LessFond, known, loved.Concat(disliked).ToList());

         var clauses = new List<HeartTasteClause>();
         if (loved.Count > 0) clauses.Add(new HeartTasteClause {Kind = HeartTasteKind.Loves, Acts = loved});
         if (lessFond.Count > 0) clauses.Add(new HeartTasteClause {Kind = HeartTasteKind.LessFond, Acts = lessFond});
         if (disliked.Count > 0) clauses.Add(new HeartTasteClause {Kind = HeartTasteKind.Dislikes, Acts = disliked});

         return clauses.Count == 0 ? null : new HeartTastes {Female = f.IsFemale, Clauses = clauses};
      }

      // The tastes of one list the player learned, in the gestures' own order, never one already told in another list.
      private static List<IntimateAct> Learned(IReadOnlyList<IntimateAct> tastes, IReadOnlyList<IntimateAct> known, List<IntimateAct> already)
         => (tastes ?? Array.Empty<IntimateAct>()).Where(a => a != IntimateAct.None && known.Contains(a) && !already.Contains(a))
                                                   .Distinct().OrderBy(a => (int) a).ToList();

      // A gesture as the player reads it on the character's page, in the player's second person.
      private static string Taste(IntimateAct a, bool female, string her) => a switch {
         IntimateAct.Kissing => "long, deep kisses",
         IntimateAct.OralGiving => $"taking you in {(female ? "her" : "his")} mouth",
         IntimateAct.OralReceiving => $"your mouth on {her}",
         IntimateAct.AnalGiving => "taking you anally",
         IntimateAct.AnalReceiving => "being taken anally",
         IntimateAct.OnTop => "being on top",
         IntimateAct.Beneath => "lying beneath you",
         IntimateAct.FromBehind => "being taken from behind",
         IntimateAct.HandsAndFingers => $"your hands and fingers on {her}",
         IntimateAct.RoughHandling => "being handled roughly",
         IntimateAct.DirtyTalk => "crude words",
         IntimateAct.Teasing => "being teased and made to wait",
         IntimateAct.BodyKisses => $"your kisses on {(female ? "her" : "his")} body",
         IntimateAct.Massage => "a slow massage",
         IntimateAct.SweetWords => "tender words",
         IntimateAct.LingeringAfter => "lingering in your arms afterwards",
         IntimateAct.TakingTheLead => "taking the lead",
         IntimateAct.BeingLed => "being led",
         IntimateAct.Restrained => "being held down or bound",
         IntimateAct.Spanking => "being spanked",
         IntimateAct.Urgency => "haste",
         IntimateAct.FaceToFace => "facing you, eyes held",
         IntimateAct.BeingUndressed => "being undressed slowly",
         IntimateAct.Bathing => "a bath together",
         _ => "something"
      };

      private static string Joined(IReadOnlyList<string> parts)
         => parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[parts.Count - 1];

      // "the first in spring 1091, the last in summer 1092", or "in spring 1091" when both fall in one season.
      private static string Span(HeartNights n, Func<int, string> when)
      {
         string first = when(n.FirstDay);
         string last = when(n.LastDay);

         return first == last ? $"in {first}" : $"the first in {first}, the last in {last}";
      }

      private static string Capitalised(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
   }
}
