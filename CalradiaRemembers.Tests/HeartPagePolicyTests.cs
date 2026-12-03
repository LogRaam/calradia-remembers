// Code written by Gabriel Mailhot, 20/10/2026.
// The encyclopedia's Heart section (Gabriel, 20/10/2026): on the page of a character engaged with the player ("seulement les
// npc engages avec le joueur"), the story of the bond told "plus personnel", in the player's second person; on the player's
// own page, one recap line per such person. If this is wrong, a stranger gets a love story, an ex-wife is still called the
// player's wife, a date is invented for a bond an old save never dated, or a hidden lover is revealed on her page.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Logic.Romance;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class HeartPagePolicyTests
   {
      private static string When(int day) => day switch {100 => "spring 1091", 200 => "summer 1093", 300 => "autumn 1094", _ => $"day {day}"};

      // STAKE: "seulement les npc engages avec le joueur": a flirt that went nowhere is not a love story.
      [Test]
      public void GIVEN_a_character_only_curious_about_the_player_WHEN_her_page_opens_THEN_there_is_no_heart_section()
      {
         var f = new HeartFacts {IsFemale = true, Status = RomanticStatus.Curious};

         HeartPagePolicy.Lines(f, When).Should().BeEmpty();
         HeartPagePolicy.RecapLine(f, When).Should().BeNull();
      }

      // STAKE: Gabriel's own example of the tone: the bond told to the player, dated.
      [Test]
      public void GIVEN_a_secret_lover_since_a_day_WHEN_her_page_opens_THEN_it_says_so_to_the_player_with_the_date()
      {
         var f = new HeartFacts {IsFemale = true, Status = RomanticStatus.SecretLover, IsSecretLover = true, SecretLoverSinceDay = 100, LoversSinceDay = 100};

         HeartPagePolicy.Lines(f, When).Should().Equal("She has been your secret lover since spring 1091.");
      }

      // STAKE: a divorce does not reset the romantic state, so it may still read Committed; the page must not call an ex-wife
      // the player's wife.
      [Test]
      public void GIVEN_an_ex_wife_whose_bond_still_reads_committed_WHEN_her_page_opens_THEN_the_marriage_reads_dissolved()
      {
         var f = new HeartFacts {Name = "Ylva", IsFemale = true, Status = RomanticStatus.Committed, IsExSpouse = true, WeddedOnDay = 200};

         HeartPagePolicy.Lines(f, When)[0].Should().Be("She was your wife, wed in summer 1093. The marriage was dissolved.");
         HeartPagePolicy.RecapLine(f, When).Should().Be("Ylva, once your wife (wed in summer 1093)");
      }

      // STAKE: never fake what the player can verify: an old save recorded no day, so the bond is told without one.
      [Test]
      public void GIVEN_a_bond_from_before_dates_were_kept_WHEN_her_page_opens_THEN_it_is_told_without_a_date()
      {
         var f = new HeartFacts {IsFemale = true, Status = RomanticStatus.Intimate};

         HeartPagePolicy.Lines(f, When).Should().Equal("She has been your lover.");
      }

      // STAKE: a wife who was a lover first keeps both moments: the wedding, and when it began.
      [Test]
      public void GIVEN_a_wife_who_was_a_lover_first_WHEN_her_page_opens_THEN_it_tells_the_wedding_and_when_they_became_lovers()
      {
         var f = new HeartFacts {IsFemale = true, Status = RomanticStatus.Committed, IsSpouse = true, WeddedOnDay = 200, LoversSinceDay = 100};

         HeartPagePolicy.Lines(f, When).Should().Equal("She is your wife, wed in summer 1093.", "You first became lovers in spring 1091.");
      }

      // STAKE: a lover's line already gives the day they became lovers; it is not said twice.
      [Test]
      public void GIVEN_lovers_dated_once_WHEN_her_page_opens_THEN_the_day_is_given_once()
      {
         var f = new HeartFacts {IsFemale = true, Status = RomanticStatus.Intimate, LoversSinceDay = 100, StatusSinceDay = 100};

         HeartPagePolicy.Lines(f, When).Should().Equal("She has been your lover since spring 1091.");
      }

      // STAKE: the player can be a woman and the partner a man: the page says he, his and husband.
      [Test]
      public void GIVEN_a_husband_with_a_lover_the_player_knows_of_WHEN_his_page_opens_THEN_it_speaks_of_him_as_a_man()
      {
         var f = new HeartFacts {IsFemale = false, IsSpouse = true, Status = RomanticStatus.Committed, IsOpenArrangement = true, KnownLoverName = "Ylva"};

         HeartPagePolicy.Lines(f, When).Should().Equal("He is your husband.", "You hold each other free to love others.",
            "He has a lover of his own, Ylva, and you know it.");
      }

      // STAKE: her own lover is shown only once the player knows of him; the page must not reveal a hidden affair.
      [Test]
      public void GIVEN_a_lover_the_player_does_not_know_of_WHEN_her_page_opens_THEN_he_is_not_named()
      {
         var hidden = new HeartFacts {IsFemale = true, IsConsort = true, Status = RomanticStatus.Committed};
         var discovered = new HeartFacts {IsFemale = true, IsConsort = true, Status = RomanticStatus.Committed, KnownLoverName = "Erek", AffairDiscovered = true};

         HeartPagePolicy.Lines(hidden, When).Should().Equal("She is your consort.");
         HeartPagePolicy.Lines(discovered, When).Should().Contain("She took Erek as a lover behind your back.");
      }

      // STAKE: a story that ended badly is still a story, told with when it ended.
      [Test]
      public void GIVEN_a_broken_bond_WHEN_her_page_opens_THEN_it_says_it_is_over_and_when_they_were_lovers()
      {
         var f = new HeartFacts {IsFemale = true, Status = RomanticStatus.Broken, StatusSinceDay = 300, LoversSinceDay = 100};

         HeartPagePolicy.Lines(f, When).Should().Equal("What was between you is over. It ended in autumn 1094.", "You first became lovers in spring 1091.");
      }

      // STAKE: "un recap sur la page du joueur": one line per person, with what she is to the player, since when, and the
      // children they have together.
      [Test]
      public void GIVEN_a_wife_with_children_WHEN_the_players_page_opens_THEN_her_recap_names_the_bond_the_date_and_the_children()
      {
         var f = new HeartFacts
         {
            Name = "Ylva", IsFemale = true, IsSpouse = true, Status = RomanticStatus.Committed, WeddedOnDay = 200,
            Children = new List<HeartChild> {new() {Name = "Arven", BornYear = 1094}, new() {Name = "Liena", BornYear = 1096}}
         };

         HeartPagePolicy.RecapLine(f, When).Should().Be("Ylva, your wife since summer 1093; your children: Arven, Liena");
         HeartPagePolicy.Lines(f, When).Should().Contain("Your children together: Arven (1094), Liena (1096).");
      }

      // STAKE: avalanche24 (Nexus, 04/11/2026): Rhagaea was wed to another while the player courted her, and her page said
      // only "grown distant", naming no one. The wedding the whole realm saw is what ended it, so it is told, dated.
      [Test]
      public void GIVEN_a_courtship_ended_by_her_wedding_another_WHEN_her_page_opens_THEN_it_names_him_and_the_wedding()
      {
         var f = new HeartFacts {Name = "Rhagaea", IsFemale = true, Status = RomanticStatus.Estranged, StatusSinceDay = 300,
                                 WedToAnotherName = "Garios", WedToAnotherOnDay = 200};

         HeartPagePolicy.Lines(f, When).Should().Equal("She wed Garios in summer 1093, and has grown distant from you.");
         HeartPagePolicy.RecapLine(f, When).Should().Be("Rhagaea, grown distant from you, wed to Garios in summer 1093");
      }

      // STAKE: a bond the player broke off is over, and her later marriage is told as such, never as a bond still alive.
      [Test]
      public void GIVEN_a_broken_bond_and_her_wedding_another_WHEN_her_page_opens_THEN_it_says_it_is_over()
      {
         var f = new HeartFacts {IsFemale = false, Status = RomanticStatus.Broken, WedToAnotherName = "Ira"};

         HeartPagePolicy.Lines(f, When).Should().Equal("He wed Ira. What was between you is over.");
      }

      // STAKE: a lover still warm toward the player while wed to another: the page must not hide the marriage the player
      // can see in the game, nor tell it as the end of the bond.
      [Test]
      public void GIVEN_a_lover_wed_to_another_WHEN_her_page_opens_THEN_the_bond_comes_first_and_her_marriage_follows()
      {
         var f = new HeartFacts {IsFemale = true, Status = RomanticStatus.Intimate, LoversSinceDay = 100, WedToAnotherName = "Garios", WedToAnotherOnDay = 200};

         HeartPagePolicy.Lines(f, When).Should().Equal("She has been your lover since spring 1091.", "She has been wed to Garios since summer 1093.");
      }

      // STAKE: the encyclopedia translates the Heart section by these keys, never by the English. A bond told by the wrong key
      // would show another sentence in a translation, so each state of the bond is held to the phrase it stands for, and a
      // date the game never recorded stays out of the key.
      [TestCase(RomanticStatus.SecretLover, HeartPhrase.LoverInSecret)]
      [TestCase(RomanticStatus.Intimate, HeartPhrase.IsYourLover)]
      [TestCase(RomanticStatus.Committed, HeartPhrase.BoundToYou)]
      [TestCase(RomanticStatus.Courting, HeartPhrase.Courting)]
      [TestCase(RomanticStatus.Estranged, HeartPhrase.GrownDistant)]
      [TestCase(RomanticStatus.Broken, HeartPhrase.Over)]
      public void GIVEN_each_romantic_state_WHEN_keyed_THEN_the_first_saying_is_the_phrase_it_stands_for(RomanticStatus status, HeartPhrase phrase)
      {
         var f = new HeartFacts {IsFemale = false, Status = status, StatusSinceDay = 100, LoversSinceDay = 100};

         HeartSaying first = HeartPagePolicy.Sayings(f)[0];

         first.Phrase.Should().Be(phrase);
         first.Female.Should().BeFalse();
         HeartPagePolicy.Words(first, When).Should().Be(HeartPagePolicy.Lines(f, When)[0]);
         HeartPagePolicy.Sayings(new HeartFacts {Status = status}).First().Day.Should().BeNull();
      }

      // STAKE: same as the states above, for the bonds that outrank the romantic state (a divorce does not reset it).
      [Test]
      public void GIVEN_a_spouse_an_ex_a_consort_and_a_secret_lover_WHEN_keyed_THEN_each_outranks_the_romantic_state()
      {
         HeartPagePolicy.Sayings(new HeartFacts {IsSpouse = true, Status = RomanticStatus.Broken})[0].Phrase.Should().Be(HeartPhrase.IsYourSpouse);
         HeartPagePolicy.Sayings(new HeartFacts {IsExSpouse = true, Status = RomanticStatus.Committed})[0].Phrase.Should().Be(HeartPhrase.WasYourSpouse);
         HeartPagePolicy.Sayings(new HeartFacts {IsConsort = true})[0].Phrase.Should().Be(HeartPhrase.IsYourConsort);
         HeartPagePolicy.Sayings(new HeartFacts {IsSecretLover = true})[0].Phrase.Should().Be(HeartPhrase.IsYourSecretLover);
      }

      // STAKE: a courtship the game ended by marrying her to another names him and says how it ended; both ends have a key.
      [Test]
      public void GIVEN_a_bond_ended_by_her_wedding_WHEN_keyed_THEN_it_names_the_one_she_wed_and_the_day()
      {
         var f = new HeartFacts {IsFemale = true, Status = RomanticStatus.Estranged, WedToAnotherName = "Lucon", WedToAnotherOnDay = 200};

         HeartSaying first = HeartPagePolicy.Sayings(f)[0];

         first.Phrase.Should().Be(HeartPhrase.WedAnotherAndGrewDistant);
         first.Name.Should().Be("Lucon");
         first.Day.Should().Be(200);
         HeartPagePolicy.Sayings(new HeartFacts {Status = RomanticStatus.Broken, WedToAnotherName = "Lucon"})[0].Phrase.Should().Be(HeartPhrase.WedAnotherAndItIsOver);
      }

      // STAKE: the lines after the first (her own marriage, the first night, the children, the terms, her lover) are keyed in
      // the order the page tells them, with the people and years the translation must carry.
      [Test]
      public void GIVEN_a_marriage_with_children_and_a_known_lover_WHEN_keyed_THEN_the_sayings_follow_the_page_order()
      {
         var f = new HeartFacts {
            IsFemale = true, Status = RomanticStatus.Committed, IsConsort = true, StatusSinceDay = 200, LoversSinceDay = 100, WedToAnotherName = "Lucon",
            Children = new[] {new HeartChild {Name = "Arin", BornYear = 1093}}, IsOpenArrangement = true, KnownLoverName = "Osric", AffairDiscovered = true
         };

         IReadOnlyList<HeartSaying> said = HeartPagePolicy.Sayings(f);

         said.Select(s => s.Phrase).Should().Equal(HeartPhrase.IsYourConsort, HeartPhrase.WedToAnother, HeartPhrase.FirstBecameLovers, HeartPhrase.ChildTogether,
                                                    HeartPhrase.HoldEachOtherFree, HeartPhrase.TookLoverBehindYourBack);
         said[1].Name.Should().Be("Lucon");
         said[2].Day.Should().Be(100);
         said[3].Children[0].BornYear.Should().Be(1093);
         said[5].Name.Should().Be("Osric");
         HeartPagePolicy.Sayings(new HeartFacts {Status = RomanticStatus.Intimate, AcceptsPlayersOtherPartners = true, Children = new[] {new HeartChild(), new HeartChild()}, KnownLoverName = "Osric"})
                        .Select(s => s.Phrase).Should().Equal(HeartPhrase.IsYourLover, HeartPhrase.ChildrenTogether, HeartPhrase.AcceptsYourOthers, HeartPhrase.HasLoverOfOwn);
      }

      // STAKE: the recap line on the player's page is keyed by role and by how it ends, so a translation words each ending
      // as its own sentence, and the English the key renders is the line the page always showed.
      [TestCase(HeartRecapEnd.WedOnDay, "Ylva, once your wife (wed in summer 1093)")]
      [TestCase(HeartRecapEnd.None, "Ylva, once your wife")]
      public void GIVEN_an_ex_wife_WHEN_the_recap_is_keyed_THEN_its_role_and_ending_are_keys(HeartRecapEnd end, string english)
      {
         var f = new HeartFacts {Name = "Ylva", IsFemale = true, IsExSpouse = true, WeddedOnDay = end == HeartRecapEnd.None ? null : 200};

         HeartRecap r = HeartPagePolicy.Recap(f);

         r.Role.Should().Be(HeartRole.OnceYourSpouse);
         r.End.Should().Be(end);
         r.Female.Should().BeTrue();
         HeartPagePolicy.RecapWords(r, When).Should().Be(english);
      }

      // STAKE: same as the recap above, for the ending a wedding to another gives, and the children's names.
      [Test]
      public void GIVEN_a_bond_ended_by_her_wedding_and_children_WHEN_the_recap_is_keyed_THEN_it_names_the_other_and_the_children()
      {
         var f = new HeartFacts {
            Name = "Ylva", IsFemale = true, Status = RomanticStatus.Broken, WedToAnotherName = "Lucon", WedToAnotherOnDay = 300,
            Children = new[] {new HeartChild {Name = "Arin"}, new HeartChild {Name = "Bera"}}
         };

         HeartRecap r = HeartPagePolicy.Recap(f);

         r.End.Should().Be(HeartRecapEnd.WedToOnDay);
         r.OtherName.Should().Be("Lucon");
         r.ChildNames.Should().Equal("Arin", "Bera");
         HeartPagePolicy.RecapWords(r, When).Should().Be("Ylva, your former love, wed to Lucon in autumn 1094; your children: Arin, Bera");
         HeartPagePolicy.Recap(new HeartFacts {Status = RomanticStatus.Curious}).Should().BeNull();
      }
   }
}
