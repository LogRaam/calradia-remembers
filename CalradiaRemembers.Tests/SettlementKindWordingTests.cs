// Code written by Gabriel Mailhot, 12/12/2026.
// What a character is told a place IS: a town, a castle, a village, and since War Sails whether it has a port. The word
// goes into the lay of the land (SettlementContextResolver, "treat as fact") and into what the commoners of a place know.
// If it is wrong, the model fills the gap with the Calradia it learned before War Sails: CamelThumb (Discord 11/12/2026)
// spoke of the port of Lageta and lords answered "like im crazy and there is no real water or ports anywhere near".

#region

using CalradiaRemembers.Logic;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class SettlementKindWordingTests
    {
        // STAKE: CamelThumb's report. A lord in a port town must be told it has a port, or he denies the sea at his own gate.
        [Test]
        public void GIVEN_a_town_with_a_port_WHEN_worded_THEN_it_is_a_port_town()
        {
            SettlementKindWording.Of(new SettlementKindFacts {IsTown = true, HasPort = true}).Should().Be("port town");
        }

        // STAKE: the other way round, an inland town must never be handed a harbour the model could then describe.
        [Test]
        public void GIVEN_an_inland_town_WHEN_worded_THEN_it_is_a_plain_town()
        {
            SettlementKindWording.Of(new SettlementKindFacts {IsTown = true}).Should().Be("town");
        }

        // STAKE: War Sails gives ports to 15 castles too; the castellan of one must know his walls stand on the water.
        [Test]
        public void GIVEN_a_castle_with_a_port_WHEN_worded_THEN_it_has_a_harbour()
        {
            SettlementKindWording.Of(new SettlementKindFacts {IsCastle = true, HasPort = true}).Should().Be("castle with a harbour");
        }

        // STAKE: the words before War Sails stay as they were for every place without a port (and for every place
        // when the DLC is absent), so nothing changes for a player without it.
        [TestCase(false, true, false, "castle")]
        [TestCase(false, false, true, "village")]
        [TestCase(false, false, false, "holding")]
        public void GIVEN_a_place_without_a_port_WHEN_worded_THEN_it_keeps_its_old_word(bool town, bool castle, bool village, string expected)
        {
            SettlementKindWording.Of(new SettlementKindFacts {IsTown = town, IsCastle = castle, IsVillage = village}).Should().Be(expected);
        }
    }
}
