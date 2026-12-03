// Code written by Gabriel Mailhot, 20/10/2026.
// The encyclopedia's Heart section. Gabriel (20/10/2026), asked whether love stories were documented in CR: they were
// kept (courtship, lovers, consorts, marriages, open terms, her own lover) and shown nowhere on the page. His rulings:
// "seulement les npc engages avec le joueur", "oui pour un recap sur la page du joueur", "le ton pourrait etre plus
// personnel", all of it "sous une section COEUR". So: on the page of a character the player is engaged with, the story of
// the bond in the second person ("She has been your secret lover since spring 1091"); on the player's own page, one line
// per such person. Nothing is shown the player does not already know: her own lover only once the player knows of him,
// and no date the game did not record (an old save's bond is told without one).

#region

using System;
using System.Collections.Generic;
using System.Linq;
using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Romance
{
   /// <summary>A child the player and this character have together, as the page names it.</summary>
   public sealed class HeartChild
   {
      /// <summary>The child's name.</summary>
      public string Name { get; init; }

      /// <summary>The calendar year the child was born.</summary>
      public int BornYear { get; init; }
   }

   /// <summary>What the player knows of one character's bond with them. Days are in-game days; null when never recorded.</summary>
   public sealed class HeartFacts
   {
      /// <summary>The character's name, for the recap on the player's page.</summary>
      public string Name { get; init; }

      /// <summary>She, rather than he: the pronouns and wife rather than husband.</summary>
      public bool IsFemale { get; init; }

      /// <summary>The romantic state of the bond, as the conversations and the game's actions left it.</summary>
      public RomanticStatus Status { get; init; }

      /// <summary>The day the state last changed.</summary>
      public int? StatusSinceDay { get; init; }

      /// <summary>The day they first became lovers.</summary>
      public int? LoversSinceDay { get; init; }

      /// <summary>She is the player's spouse now. Outranks the romantic state, which a divorce does not reset.</summary>
      public bool IsSpouse { get; init; }

      /// <summary>She was the player's spouse and is no longer. Outranks the romantic state.</summary>
      public bool IsExSpouse { get; init; }

      /// <summary>The day she wed the player, when the game recorded it.</summary>
      public int? WeddedOnDay { get; init; }

      /// <summary>She is the player's consort: a committed bond the law does not recognise.</summary>
      public bool IsConsort { get; init; }

      /// <summary>She is the player's secret lover, a bond kept hidden by choice.</summary>
      public bool IsSecretLover { get; init; }

      /// <summary>The day the secret bond began.</summary>
      public int? SecretLoverSinceDay { get; init; }

      /// <summary>She and the player hold each other free to love others.</summary>
      public bool IsOpenArrangement { get; init; }

      /// <summary>She accepts the player's other partners and keeps to the player alone.</summary>
      public bool AcceptsPlayersOtherPartners { get; init; }

      /// <summary>Her own lover's name, ONLY when the player knows of him; null otherwise.</summary>
      public string KnownLoverName { get; init; }

      /// <summary>Her own lover was a hidden affair the player discovered, rather than one held openly.</summary>
      public bool AffairDiscovered { get; init; }

      /// <summary>
      ///   The name of the one she is wed to when it is not the player, or null. A lord's marriage is known to all, so the
      ///   page may name it.
      /// </summary>
      public string WedToAnotherName { get; init; }

      /// <summary>The day she wed that other, when the game recorded it.</summary>
      public int? WedToAnotherOnDay { get; init; }

      /// <summary>The children she and the player have together, never a hidden one.</summary>
      public IReadOnlyList<HeartChild> Children { get; init; } = Array.Empty<HeartChild>();
   }

   /// <summary>One thing the Heart section says. The encyclopedia words it by this key in the player's language.</summary>
   public enum HeartPhrase
   {
      IsYourSpouse,
      WasYourSpouse,
      IsYourConsort,
      IsYourSecretLover,
      WedAnotherAndGrewDistant,
      WedAnotherAndItIsOver,
      LoverInSecret,
      IsYourLover,
      BoundToYou,
      Courting,
      GrownDistant,
      Over,
      WedToAnother,
      FirstBecameLovers,
      ChildTogether,
      ChildrenTogether,
      HoldEachOtherFree,
      AcceptsYourOthers,
      TookLoverBehindYourBack,
      HasLoverOfOwn
   }

   /// <summary>What the player is to the character on the recap line of the player's page.</summary>
   public enum HeartRole
   {
      YourSpouse,
      OnceYourSpouse,
      YourConsort,
      YourSecretLover,
      YourLoverInSecret,
      YourLover,
      BoundToYou,
      CourtingYou,
      GrownDistantFromYou,
      YourFormerLove
   }

   /// <summary>How a recap line ends after the role.</summary>
   public enum HeartRecapEnd
   {
      None,
      WedTo,
      WedToOnDay,
      WedOnDay,
      EndedOnDay,
      SinceDay
   }

   /// <summary>One saying of the Heart section: the phrase and its variable parts (only those the phrase uses are set).</summary>
   public sealed class HeartSaying
   {
      /// <summary>What is said.</summary>
      public HeartPhrase Phrase { get; init; }

      /// <summary>The character is a woman: the pronouns and wife rather than husband.</summary>
      public bool Female { get; init; }

      /// <summary>The other person named (the one she wed, her own lover).</summary>
      public string Name { get; init; }

      /// <summary>The in-game day the phrase dates, or null when none was recorded.</summary>
      public int? Day { get; init; }

      /// <summary>The children named, for the two children phrases.</summary>
      public IReadOnlyList<HeartChild> Children { get; init; } = Array.Empty<HeartChild>();
   }

   /// <summary>One recap line of the player's page, as a key.</summary>
   public sealed class HeartRecap
   {
      /// <summary>The character's name.</summary>
      public string Name { get; init; }

      /// <summary>The character is a woman.</summary>
      public bool Female { get; init; }

      /// <summary>What the player is to them.</summary>
      public HeartRole Role { get; init; }

      /// <summary>How the line ends after the role.</summary>
      public HeartRecapEnd End { get; init; }

      /// <summary>The one she wed, for the wed-to endings.</summary>
      public string OtherName { get; init; }

      /// <summary>The in-game day the ending dates.</summary>
      public int? Day { get; init; }

      /// <summary>The names of the children the two have.</summary>
      public IReadOnlyList<string> ChildNames { get; init; } = Array.Empty<string>();
   }

   /// <summary>Tells a character's bond with the player for the Heart section, and the recap line on the player's page.</summary>
   public static class HeartPagePolicy
   {
      /// <summary>
      ///   True when the character is engaged with the player and has a Heart section: a spouse now or before, a consort,
      ///   a lover, a courtship, or a bond that soured or broke (a story that ended badly is still a story). A passing
      ///   curiosity is not.
      /// </summary>
      public static bool IsEngaged(HeartFacts f)
         => f != null && (f.IsSpouse || f.IsExSpouse || f.IsConsort || f.IsSecretLover
                          || f.Status is RomanticStatus.Courting or RomanticStatus.Intimate or RomanticStatus.SecretLover
                                or RomanticStatus.Committed or RomanticStatus.Estranged or RomanticStatus.Broken);

      /// <summary>The Heart section of the character's page, in the player's second person. Empty when not engaged.</summary>
      public static IReadOnlyList<string> Lines(HeartFacts f, Func<int, string> when)
         => Sayings(f).Select(s => Words(s, when)).ToList();

      /// <summary>
      ///   The same section as keys: what is said, to whom, and the variable parts. The encyclopedia words these in the
      ///   player's language; <see cref="Words" /> is the English, which prompts and the tests read.
      /// </summary>
      public static IReadOnlyList<HeartSaying> Sayings(HeartFacts f)
      {
         if (!IsEngaged(f)) return Array.Empty<HeartSaying>();

         var said = new List<HeartSaying> {Bond(f)};

         // A bond still alive while she is wed to another: her marriage is part of the story (a lapsed one leads with it).
         if (WedToAnother(f) && !EndedByHerWedding(f) && f.Status != RomanticStatus.SecretLover)
            said.Add(new HeartSaying {Phrase = HeartPhrase.WedToAnother, Female = f.IsFemale, Name = f.WedToAnotherName, Day = f.WedToAnotherOnDay});

         // When they became lovers, if it is not already what the first line dates.
         if (f.LoversSinceDay is int lovers && Dates(f) != lovers && (f.IsSpouse || f.IsExSpouse || f.IsConsort || f.Status is RomanticStatus.Estranged or RomanticStatus.Broken))
            said.Add(new HeartSaying {Phrase = HeartPhrase.FirstBecameLovers, Female = f.IsFemale, Day = lovers});

         if (f.Children.Count > 0)
            said.Add(new HeartSaying {Phrase = f.Children.Count == 1 ? HeartPhrase.ChildTogether : HeartPhrase.ChildrenTogether, Female = f.IsFemale, Children = f.Children});

         if (f.IsOpenArrangement) said.Add(new HeartSaying {Phrase = HeartPhrase.HoldEachOtherFree, Female = f.IsFemale});
         else if (f.AcceptsPlayersOtherPartners) said.Add(new HeartSaying {Phrase = HeartPhrase.AcceptsYourOthers, Female = f.IsFemale});

         if (!string.IsNullOrWhiteSpace(f.KnownLoverName))
            said.Add(new HeartSaying {Phrase = f.AffairDiscovered ? HeartPhrase.TookLoverBehindYourBack : HeartPhrase.HasLoverOfOwn, Female = f.IsFemale, Name = f.KnownLoverName});

         return said;
      }

      /// <summary>One saying of the Heart section in English.</summary>
      public static string Words(HeartSaying s, Func<int, string> when)
      {
         var p = new Pronouns(s.Female);
         string At(string lead) => s.Day is int d ? $"{lead} {when(d)}" : "";

         switch (s.Phrase)
         {
            case HeartPhrase.IsYourSpouse: return $"{p.She} is your {p.Wife}{At(", wed in")}.";
            case HeartPhrase.WasYourSpouse: return $"{p.She} was your {p.Wife}{At(", wed in")}. The marriage was dissolved.";
            case HeartPhrase.IsYourConsort: return $"{p.She} is your consort{At(" since")}.";
            case HeartPhrase.IsYourSecretLover: return $"{p.She} has been your secret lover{At(" since")}.";
            case HeartPhrase.WedAnotherAndGrewDistant: return $"{p.She} wed {s.Name}{At(" in")}, and has grown distant from you.";
            case HeartPhrase.WedAnotherAndItIsOver: return $"{p.She} wed {s.Name}{At(" in")}. What was between you is over.";
            case HeartPhrase.LoverInSecret: return $"{p.She} has been your lover in secret{At(" since")}.";
            case HeartPhrase.IsYourLover: return $"{p.She} has been your lover{At(" since")}.";
            case HeartPhrase.BoundToYou: return $"{p.She} is bound to you{At(" since")}.";
            case HeartPhrase.Courting: return $"You and {p.Her} have been courting{At(" since")}.";
            case HeartPhrase.GrownDistant: return $"{p.She} has grown distant from you{At(" since")}.";
            case HeartPhrase.Over: return $"What was between you is over{At(". It ended in")}.";
            case HeartPhrase.WedToAnother: return s.Day is int w ? $"{p.She} has been wed to {s.Name} since {when(w)}." : $"{p.She} is wed to {s.Name}.";
            case HeartPhrase.FirstBecameLovers: return $"You first became lovers in {when(s.Day.GetValueOrDefault())}.";
            case HeartPhrase.ChildTogether:
            case HeartPhrase.ChildrenTogether:
               return $"Your {(s.Phrase == HeartPhrase.ChildTogether ? "child" : "children")} together: {string.Join(", ", s.Children.Select(c => $"{c.Name} ({c.BornYear})"))}.";
            case HeartPhrase.HoldEachOtherFree: return "You hold each other free to love others.";
            case HeartPhrase.AcceptsYourOthers: return $"{p.She} accepts that you have others, and keeps to you alone.";
            case HeartPhrase.TookLoverBehindYourBack: return $"{p.She} took {s.Name} as a lover behind your back.";
            default: return $"{p.She} has a lover of {p.His} own, {s.Name}, and you know it.";
         }
      }

      /// <summary>One line on the player's page: who, what to the player, since when, and the children.</summary>
      public static string RecapLine(HeartFacts f, Func<int, string> when)
      {
         HeartRecap r = Recap(f);

         return r == null ? null : RecapWords(r, when);
      }

      /// <summary>The recap line as a key: who, the role, how the tail reads, and the variable parts. Null when not engaged.</summary>
      public static HeartRecap Recap(HeartFacts f)
      {
         if (!IsEngaged(f)) return null;

         int? day = Dates(f);
         HeartRecapEnd end = HeartRecapEnd.None;
         if (EndedByHerWedding(f)) end = day != null ? HeartRecapEnd.WedToOnDay : HeartRecapEnd.WedTo;
         else if (day != null)
            end = f.IsExSpouse ? HeartRecapEnd.WedOnDay
                  : !f.IsSpouse && !f.IsConsort && !f.IsSecretLover && f.Status == RomanticStatus.Broken ? HeartRecapEnd.EndedOnDay
                  : HeartRecapEnd.SinceDay;

         return new HeartRecap {
            Name = f.Name, Female = f.IsFemale, Role = RoleOf(f), End = end, OtherName = f.WedToAnotherName, Day = day,
            ChildNames = f.Children.Select(c => c.Name).ToList()
         };
      }

      /// <summary>The recap line in English.</summary>
      public static string RecapWords(HeartRecap r, Func<int, string> when)
      {
         var p = new Pronouns(r.Female);
         string date = r.Day is int d ? when(d) : null;
         string line = $"{r.Name}, {RoleWords(r.Role, p)}";
         switch (r.End)
         {
            case HeartRecapEnd.WedTo: line += $", wed to {r.OtherName}"; break;
            case HeartRecapEnd.WedToOnDay: line += $", wed to {r.OtherName} in {date}"; break;
            case HeartRecapEnd.WedOnDay: line += $" (wed in {date})"; break;
            case HeartRecapEnd.EndedOnDay: line += $" (it ended in {date})"; break;
            case HeartRecapEnd.SinceDay: line += $" since {date}"; break;
         }

         if (r.ChildNames.Count > 0) line += $"; your {(r.ChildNames.Count == 1 ? "child" : "children")}: {string.Join(", ", r.ChildNames)}";

         return line;
      }

      /// <summary>
      ///   The day the bond as told began (the wedding, the consort's day, the lovers' day...), or null when none was
      ///   recorded. The first line tells it, so the lovers' day is not said twice; RomanceBondPolicy hands it to other mods.
      /// </summary>
      public static int? Dates(HeartFacts f)
      {
         if (EndedByHerWedding(f)) return f.WedToAnotherOnDay ?? f.StatusSinceDay;
         if (f.IsSpouse || f.IsExSpouse) return f.WeddedOnDay;
         if (f.IsConsort) return f.StatusSinceDay;
         if (f.IsSecretLover) return f.SecretLoverSinceDay ?? f.StatusSinceDay;
         if (f.Status is RomanticStatus.Intimate or RomanticStatus.SecretLover) return f.LoversSinceDay ?? f.StatusSinceDay;

         return f.StatusSinceDay;
      }

      private static HeartSaying Bond(HeartFacts f)
      {
         HeartSaying Said(HeartPhrase phrase) => new() {Phrase = phrase, Female = f.IsFemale, Name = f.WedToAnotherName, Day = Dates(f)};

         if (f.IsSpouse) return Said(HeartPhrase.IsYourSpouse);
         if (f.IsExSpouse) return Said(HeartPhrase.WasYourSpouse);
         if (f.IsConsort) return Said(HeartPhrase.IsYourConsort);
         if (f.IsSecretLover) return Said(HeartPhrase.IsYourSecretLover);

         // avalanche24 (Nexus, 04/11/2026): a courtship the game ended by marrying her to someone else read only "grown
         // distant", naming no one. CourtshipLapseBehavior moves the bond to Estranged on that wedding.
         if (EndedByHerWedding(f))
            return Said(f.Status == RomanticStatus.Estranged ? HeartPhrase.WedAnotherAndGrewDistant : HeartPhrase.WedAnotherAndItIsOver);

         return Said(f.Status switch
         {
            RomanticStatus.SecretLover => HeartPhrase.LoverInSecret,
            RomanticStatus.Intimate => HeartPhrase.IsYourLover,
            RomanticStatus.Committed => HeartPhrase.BoundToYou,
            RomanticStatus.Courting => HeartPhrase.Courting,
            RomanticStatus.Estranged => HeartPhrase.GrownDistant,
            _ => HeartPhrase.Over
         });
      }

      private static bool WedToAnother(HeartFacts f) => !f.IsSpouse && !string.IsNullOrWhiteSpace(f.WedToAnotherName);

      // The bond soured or broke and she is wed to another: told as her wedding, whichever came first, since both are true
      // and the wedding is what the player can see.
      private static bool EndedByHerWedding(HeartFacts f)
         => WedToAnother(f) && !f.IsExSpouse && !f.IsConsort && !f.IsSecretLover && f.Status is RomanticStatus.Estranged or RomanticStatus.Broken;

      private static HeartRole RoleOf(HeartFacts f)
      {
         if (f.IsSpouse) return HeartRole.YourSpouse;
         if (f.IsExSpouse) return HeartRole.OnceYourSpouse;
         if (f.IsConsort) return HeartRole.YourConsort;
         if (f.IsSecretLover) return HeartRole.YourSecretLover;

         return f.Status switch
         {
            RomanticStatus.SecretLover => HeartRole.YourLoverInSecret,
            RomanticStatus.Intimate => HeartRole.YourLover,
            RomanticStatus.Committed => HeartRole.BoundToYou,
            RomanticStatus.Courting => HeartRole.CourtingYou,
            RomanticStatus.Estranged => HeartRole.GrownDistantFromYou,
            _ => HeartRole.YourFormerLove
         };
      }

      private static string RoleWords(HeartRole role, Pronouns p)
         => role switch
         {
            HeartRole.YourSpouse => $"your {p.Wife}",
            HeartRole.OnceYourSpouse => $"once your {p.Wife}",
            HeartRole.YourConsort => "your consort",
            HeartRole.YourSecretLover => "your secret lover",
            HeartRole.YourLoverInSecret => "your lover in secret",
            HeartRole.YourLover => "your lover",
            HeartRole.BoundToYou => "bound to you",
            HeartRole.CourtingYou => "courting you",
            HeartRole.GrownDistantFromYou => "grown distant from you",
            _ => "your former love"
         };

      private readonly struct Pronouns
      {
         public Pronouns(bool female)
         {
            She = female ? "She" : "He";
            Her = female ? "her" : "him";
            His = female ? "her" : "his";
            Wife = female ? "wife" : "husband";
         }

         public string She { get; }
         public string Her { get; }
         public string His { get; }
         public string Wife { get; }
      }
   }
}
