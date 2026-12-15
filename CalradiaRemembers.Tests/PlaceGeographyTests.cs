// Code written by Gabriel Mailhot, 15/12/2026.
// What a character knows of the land around them. PlaceNameMatch decides whether a word the player typed is a place
// on the map misspelt; NearbyPlacesText writes the line naming the towns and castles nearest the speaker. If the first
// is too loose, ordinary words turn into towns in the prompt; too tight, and "Legata" still finds no Lageta, so a lord
// denies the port War Sails gave it (CamelThumb, 11/12/2026). If the second is missing, the model places towns from the
// Calradia it knew before War Sails ("Epicrotea being steppe adjacent", Nobody, 13/12/2026).

#region

using System.Collections.Generic;
using CalradiaRemembers.Logic;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class PlaceGeographyTests
    {
        // STAKE (CamelThumb): he wrote "Legata"; with no match the lord never heard that Lageta is a port town.
        [Test]
        public void GIVEN_Legata_typed_WHEN_matched_against_Lageta_THEN_it_is_the_same_place()
        {
            PlaceNameMatch.IsNear("Legata", "Lageta").Should().BeTrue();
        }

        // STAKE: a common word must never become a town in the prompt; "pretend" is two letters from Pravend.
        [Test]
        public void GIVEN_an_ordinary_word_in_lower_case_WHEN_matched_THEN_it_is_no_place()
        {
            PlaceNameMatch.IsNear("pretend", "Pravend").Should().BeFalse();
        }

        // STAKE: a short name cannot be told from other words by spelling alone; only an exact match counts.
        [Test]
        public void GIVEN_a_short_word_one_letter_off_WHEN_matched_THEN_no_loose_match()
        {
            PlaceNameMatch.IsNear("Amor", "Amar").Should().BeFalse();
            PlaceNameMatch.IsNear("Amar", "Amar").Should().BeTrue();
        }

        // STAKE: a different first letter is a different name, not a slip of the hand.
        [Test]
        public void GIVEN_a_word_with_another_first_letter_WHEN_matched_THEN_no_match()
        {
            PlaceNameMatch.IsNear("Pageta", "Lageta").Should().BeFalse();
        }

        // STAKE: two letters off is allowed for a name of six letters or more, one for five, never three.
        [TestCase("Ortysa", "Ortysia", true)]
        [TestCase("Sanala", "Sanala", true)]
        [TestCase("Epicrotia", "Epicrotea", true)]
        [TestCase("Danustika", "Danustica", true)]
        [TestCase("Husna", "Husn", false)]
        [TestCase("Lxgxtx", "Lageta", false)]
        public void GIVEN_a_typed_name_WHEN_matched_THEN_the_edit_allowance_decides(string typed, string name, bool expected)
        {
            PlaceNameMatch.IsNear(typed, name).Should().Be(expected);
        }

        // STAKE: a swap of two neighbouring letters is the commonest slip and counts as one edit.
        [Test]
        public void GIVEN_two_letters_swapped_WHEN_counted_THEN_it_is_one_edit()
        {
            PlaceNameMatch.Edits("lgaeta", "lageta").Should().Be(1);
        }

        // STAKE (Nobody): the speaker must know the towns around them, with the port and the way to each.
        [Test]
        public void GIVEN_three_neighbours_WHEN_written_THEN_each_carries_kind_holder_and_bearing()
        {
            NearbyPlacesText.Line(new List<NearbyPlace> {
                new() {Name = "Lageta", Kind = "port town", HeldBy = "the Northern Empire", Bearing = "a short ride to the west"},
                new() {Name = "Castle of the Rock", Kind = "castle", Bearing = "a few days' ride to the north"}
            }).Should().Be("Nearest towns and castles: Lageta, a port town held by the Northern Empire, a short ride to the west; Castle of the Rock, a castle, a few days' ride to the north.");
        }

        // STAKE: with no neighbour the prompt must be what it was, not an empty heading.
        [Test]
        public void GIVEN_no_neighbour_WHEN_written_THEN_no_line()
        {
            NearbyPlacesText.Line(new List<NearbyPlace>()).Should().BeNull();
            NearbyPlacesText.Line(null).Should().BeNull();
        }

        // STAKE: the line stays short for every turn, whatever the host passes.
        [Test]
        public void GIVEN_more_neighbours_than_the_count_WHEN_written_THEN_only_the_first_are_named()
        {
            var many = new List<NearbyPlace>();
            for (int i = 0; i < 6; i++) many.Add(new NearbyPlace {Name = "P" + i});

            NearbyPlacesText.Line(many).Should().Be("Nearest towns and castles: P0; P1; P2.");
        }
    }
}
