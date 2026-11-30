// Code written by Gabriel Mailhot, 30/11/2026.
// LiaisonSecrecyPolicy decides who may come to know of a romantic act. Kamen (Discord, 30/11/2026): affairs were found
// out too easily, with grievances after; Gabriel chose that an unseen act is known only to the lovers and to the one
// jealous of it. If this is wrong, a lord who saw nothing holds an affair against the player, or the spouse of a private
// affair can never learn of it at all.

#region

using CalradiaRemembers.Logic.Romance;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public sealed class LiaisonSecrecyPolicyTests
   {
      // STAKE (Kamen): an act nobody saw is not news that any nearby lord of the realm comes to know.
      [Test]
      public void GIVEN_an_act_with_no_witness_WHEN_its_rumour_is_laid_down_THEN_it_is_a_secret()
      {
         LiaisonSecrecyPolicy.IsSecret(new LiaisonRumourFacts {HadWitnesses = false, JealousPartyId = "wife"}).Should().BeTrue();
      }

      // STAKE: the spouse of a private affair can still learn of it, by hearing of it as before; nobody else is let in.
      [Test]
      public void GIVEN_a_secret_act_WHEN_asked_who_is_let_in_THEN_only_the_jealous_party()
      {
         LiaisonSecrecyPolicy.LetIn(new LiaisonRumourFacts {HadWitnesses = false, JealousPartyId = "wife"}).Should().Equal("wife");
         LiaisonSecrecyPolicy.LetIn(new LiaisonRumourFacts {HadWitnesses = false}).Should().BeEmpty();
      }

      // STAKE: an act others saw stays news that travels: witnesses carry the tale.
      [Test]
      public void GIVEN_an_act_others_saw_WHEN_its_rumour_is_laid_down_THEN_it_is_ordinary_news()
      {
         var seen = new LiaisonRumourFacts {HadWitnesses = true, JealousPartyId = "wife"};
         LiaisonSecrecyPolicy.IsSecret(seen).Should().BeFalse();
         LiaisonSecrecyPolicy.LetIn(seen).Should().BeEmpty();
      }
   }
}
