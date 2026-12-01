// Code written by Gabriel Mailhot, 01/12/2026.
// CompanionBondPolicy decides whether a companion held alongside the captive player is BONDED to them (Gabriel
// 01/12/2026: the attraction should come from "le personal regard et la memoire intimite"). What matters to a player:
// a bond changes the whole scene -- her beats become fear FOR the player, and the captors seize on the bond to punish
// harder; without one it is a plain co-victim scene. So the boundary (deep regard OR an intimacy memory) is what
// decides whether that darker, more personal scene is unlocked, and it must stay off when the switch is off.

#region

using CalradiaRemembers.Logic.Captivity;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   public class CompanionBondPolicyTests
   {
      private static CompanionBondFacts Facts(int regard = 0, bool intimate = false, bool on = true)
         => new() {FeatureEnabled = on, RegardWithPlayer = regard, HasIntimateHistory = intimate};

      // Stake: with the switch off the scene must behave as the plain co-victim one does today, so no bond is reported
      // even for a companion who clearly loves the player.
      [Test]
      public void GIVEN_the_switch_is_off_WHEN_asked_THEN_no_bond_even_with_deep_regard_and_intimacy()
         => CompanionBondPolicy.HasBond(Facts(regard: 80, intimate: true, on: false)).Should().BeFalse();

      // Stake: deep regard (the "deep trust" band) is the ache that makes the captors' cruelty land through her; below
      // it, esteem alone is not enough to turn the scene personal.
      [Test]
      public void GIVEN_deep_regard_WHEN_asked_THEN_a_bond_exists()
         => CompanionBondPolicy.HasBond(Facts(regard: 30)).Should().BeTrue();

      [Test]
      public void GIVEN_only_ordinary_regard_and_no_intimacy_WHEN_asked_THEN_no_bond()
         => CompanionBondPolicy.HasBond(Facts(regard: 20)).Should().BeFalse();

      // Stake: an intimacy memory carries its own longing whatever the current ledger, so it is a bond on its own -- a
      // companion who shared a night with the player but whose regard has since cooled is still bonded for this scene.
      [Test]
      public void GIVEN_an_intimacy_memory_WHEN_asked_THEN_a_bond_exists_regardless_of_regard()
         => CompanionBondPolicy.HasBond(Facts(regard: -5, intimate: true)).Should().BeTrue();

      // Stake: a stranger-companion with no regard and no history is a plain co-victim, not a lover; the darker scene
      // must not fire for them.
      [Test]
      public void GIVEN_no_regard_and_no_intimacy_WHEN_asked_THEN_no_bond()
         => CompanionBondPolicy.HasBond(Facts()).Should().BeFalse();
   }
}
