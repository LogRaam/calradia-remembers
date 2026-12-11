// Code written by Gabriel Mailhot, 03/12/2026.
// TemptationIntentPolicy decides whether an NPC pursues a player who is already married, toward what (a consort beside
// the marriage, or a hidden lover who will later ask to be chosen), and with which tactic, from her temperament. It feeds
// the Temptation pillar (ROADMAP, designed and ratified 03/12/2026), the mirror of Stolen Love. Whether she wants him at
// all comes from RomanticRegisterPolicy and her AttractionToPlayer; this decides only the turn into pursuit. Gabriel
// 03/12/2026: "toutes ces options sont bonnes et devraient suivre les traits du personnage. Une femme ouverte a la
// polygamie voudra etre une seconde ou meme une tierce femme dans la vie du joueur. Mais une femme qui n'est pas ouverte a
// la polygamie preferera un amant cache.." If it is wrong, either every NPC who merely notices a married player throws
// herself at him (a caricature that cheapens every marriage in the game), or a minor, the player's own wife or a campaign
// with romance switched off gets a seductress, or every temptress sounds the same whoever she is.

#region

using CalradiaRemembers.Logic.Romance;
using FluentAssertions;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Romance
{
   [TestFixture]
   public sealed class TemptationIntentPolicyTests
   {
      // STAKE: the whole pillar. A free adult who genuinely desires a married player sets out to win him. Without this,
      // the Brenna scene never happens in the game.
      [Test]
      public void GIVEN_a_free_adult_who_genuinely_desires_a_married_player_WHEN_judged_THEN_she_pursues_him()
      {
         TemptationIntent intent = TemptationIntentPolicy.Evaluate(Facts());

         intent.Pursues.Should().BeTrue();
         intent.Block.Should().Be(TemptationBlock.None);
      }

      // STAKE: the second road to wanting him. A woman who loves him (an attachment deep enough to be named) pursues him
      // even if raw desire is modest: the register keeps love and desire apart, and either can drive her.
      [Test]
      public void GIVEN_she_loves_him_with_little_desire_WHEN_judged_THEN_she_still_pursues()
         => TemptationIntentPolicy.Evaluate(Facts(register: RomanticRegister.Attachment, attraction: 0)).Pursues.Should().BeTrue();

      // STAKE: opt-in. With the switch off the shipped game is unchanged: no NPC starts pursuing a married player.
      [Test]
      public void GIVEN_the_switch_off_WHEN_judged_THEN_no_one_pursues()
         => TemptationIntentPolicy.Evaluate(Facts(enabled: false)).Block.Should().Be(TemptationBlock.FeatureOff);

      // STAKE: a minor must never be cast as a seducer, whatever her footing or her traits say.
      [Test]
      public void GIVEN_a_minor_WHEN_judged_THEN_she_is_never_cast_as_a_seducer()
         => TemptationIntentPolicy.Evaluate(Facts(adult: false)).Pursues.Should().BeFalse();

      // STAKE: wanting a free player is ordinary courtship, already handled by the romance path; this pillar is about the
      // married one only.
      [Test]
      public void GIVEN_an_unmarried_player_WHEN_judged_THEN_this_is_not_a_temptation()
         => TemptationIntentPolicy.Evaluate(Facts(playerMarried: false)).Block.Should().Be(TemptationBlock.PlayerNotMarried);

      // STAKE: a married NPC who strays is Stolen Love's ground (the player seduces her); this pillar leaves her alone so
      // the two never run on the same character at once.
      [Test]
      public void GIVEN_an_npc_married_herself_WHEN_judged_THEN_she_does_not_pursue()
         => TemptationIntentPolicy.Evaluate(Facts(npcMarried: true)).Block.Should().Be(TemptationBlock.NpcMarried);

      // STAKE: the register's own promise, "a campaign that switched romance off never hears a word of it", and the same
      // for a player outside her orientation or a romance already ended: no footing, no temptress, however strong the
      // desire figure reads.
      [Test]
      public void GIVEN_no_romantic_footing_WHEN_judged_THEN_she_does_not_pursue_whatever_her_desire()
         => TemptationIntentPolicy.Evaluate(Facts(register: RomanticRegister.Platonic, attraction: 90))
            .Block.Should().Be(TemptationBlock.NoRomanticFooting);

      // STAKE: the player's own wife, or a woman already his lover, is bound to him: that is not a fresh pursuit, and the
      // later "choose me" of a hidden lover is the arc's business, not this first gate's.
      [Test]
      public void GIVEN_she_is_already_bound_to_him_WHEN_judged_THEN_it_is_not_a_fresh_pursuit()
         => TemptationIntentPolicy.Evaluate(Facts(register: RomanticRegister.Bound)).Block.Should().Be(TemptationBlock.AlreadyBound);

      // STAKE: rare and earned. Noticing him (flirtation) is not wanting him enough to risk a marriage: just below genuine
      // attraction, with no attachment, she does not pursue.
      [Test]
      public void GIVEN_she_only_notices_him_WHEN_judged_THEN_she_does_not_pursue()
         => TemptationIntentPolicy.Evaluate(Facts(register: RomanticRegister.Interest, attraction: TemptationIntentPolicy.DesireAttractionFloor - 1))
            .Block.Should().Be(TemptationBlock.NotWantedEnough);

      // STAKE: the desire floor is inclusive: genuine attraction exactly at the band is enough.
      [Test]
      public void GIVEN_desire_exactly_at_genuine_attraction_WHEN_judged_THEN_she_pursues()
         => TemptationIntentPolicy.Evaluate(Facts(register: RomanticRegister.Interest, attraction: TemptationIntentPolicy.DesireAttractionFloor))
            .Pursues.Should().BeTrue();

      // STAKE: one at a time. Two NPCs pursuing the same married player at once turns the pillar into a caricature.
      [Test]
      public void GIVEN_another_npc_already_pursuing_WHEN_judged_THEN_she_waits()
         => TemptationIntentPolicy.Evaluate(Facts(anotherActive: true)).Block.Should().Be(TemptationBlock.AnotherActive);

      // STAKE: the player's choice is real. After a firm refusal she does not press again inside the cooldown.
      [Test]
      public void GIVEN_a_firm_refusal_still_fresh_WHEN_judged_THEN_she_does_not_press()
         => TemptationIntentPolicy.Evaluate(Facts(cooldown: true)).Block.Should().Be(TemptationBlock.RefusalCooldown);

      // STAKE: it follows her traits (Gabriel 03/12). An honourable heart does not set out to break a marriage, however
      // much she wants him.
      [Test]
      public void GIVEN_an_honourable_npc_WHEN_judged_THEN_she_will_not_set_out_to_break_a_marriage()
         => TemptationIntentPolicy.Evaluate(Facts(honor: 1)).Block.Should().Be(TemptationBlock.TooHonourable);

      // STAKE: Gabriel 10/12/2026: a married player's tournament admirer "si Temptation": its restraints hold even when
      // the win, not a long desire, is what drew her (another pursuer, a fresh refusal, an honourable heart).
      [Test]
      public void GIVEN_a_restraint_WHEN_an_advance_is_weighed_without_desire_THEN_it_is_restrained()
      {
         TemptationIntentPolicy.RestrainsAnAdvance(Facts(attraction: 0, anotherActive: true)).Should().BeTrue();
         TemptationIntentPolicy.RestrainsAnAdvance(Facts(attraction: 0, cooldown: true)).Should().BeTrue();
         TemptationIntentPolicy.RestrainsAnAdvance(Facts(attraction: 0, honor: 1)).Should().BeTrue();
      }

      // STAKE: with none of them, the restraints alone do not forbid the admirer's letter.
      [Test]
      public void GIVEN_no_restraint_WHEN_an_advance_is_weighed_THEN_it_is_not_restrained()
         => TemptationIntentPolicy.RestrainsAnAdvance(Facts(attraction: 0)).Should().BeFalse();

      // STAKE: Gabriel 03/12, "une femme ouverte a la polygamie voudra etre une seconde ou meme une tierce femme". Where
      // her culture shares partners at her station, she aims to be a consort beside the marriage, not to replace it.
      [Test]
      public void GIVEN_a_culture_that_shares_partners_WHEN_judged_THEN_she_aims_to_be_a_consort()
         => TemptationIntentPolicy.Evaluate(Facts(sharing: true)).Goal.Should().Be(TemptationGoal.Consort);

      // STAKE: Gabriel 03/12, "une femme qui n'est pas ouverte a la polygamie preferera un amant cache". Where her culture
      // does not share, she wants a hidden lover, the road that later asks him to choose her.
      [Test]
      public void GIVEN_a_monogamous_culture_WHEN_judged_THEN_she_wants_a_hidden_lover()
         => TemptationIntentPolicy.Evaluate(Facts(sharing: false)).Goal.Should().Be(TemptationGoal.HiddenLover);

      // STAKE: her nature counts, not only her culture. A possessive woman wants him to herself even where custom would
      // let her be a second wife.
      [Test]
      public void GIVEN_a_possessive_nature_in_a_sharing_culture_WHEN_judged_THEN_she_wants_him_to_herself()
         => TemptationIntentPolicy.Evaluate(Facts(sharing: true, possessive: true)).Goal.Should().Be(TemptationGoal.HiddenLover);

      // STAKE: the tactic follows the temperament (Gabriel 03/12, "suivre les traits"), the way the showcase writers each
      // picked their own. A calculating one argues what he would lose.
      [Test]
      public void GIVEN_a_calculating_npc_WHEN_judged_THEN_she_argues_what_he_would_lose()
         => TemptationIntentPolicy.Evaluate(Facts(calculating: 1)).Tactic.Should().Be(TemptationTactic.WhatTheyWouldLose);

      // STAKE: a bold one uses her body.
      [Test]
      public void GIVEN_a_bold_npc_WHEN_judged_THEN_she_uses_her_body()
         => TemptationIntentPolicy.Evaluate(Facts(valor: 1)).Tactic.Should().Be(TemptationTactic.Body);

      // STAKE: an unkind one goes for his pride.
      [Test]
      public void GIVEN_an_unkind_npc_WHEN_judged_THEN_she_wounds_his_pride()
         => TemptationIntentPolicy.Evaluate(Facts(mercy: -1)).Tactic.Should().Be(TemptationTactic.Pride);

      // STAKE: with no marked trait she lures him by being the one who knows him, the softest of the four.
      [Test]
      public void GIVEN_no_marked_trait_WHEN_judged_THEN_she_lures_him_by_being_known()
         => TemptationIntentPolicy.Evaluate(Facts()).Tactic.Should().Be(TemptationTactic.Intimacy);

      // STAKE: when she does not pursue, no goal or tactic may leak out to the prompt as if she did.
      [Test]
      public void GIVEN_she_does_not_pursue_WHEN_judged_THEN_she_carries_no_goal_and_no_tactic()
      {
         TemptationIntent intent = TemptationIntentPolicy.Evaluate(Facts(honor: 2, calculating: 2, sharing: true));

         intent.Pursues.Should().BeFalse();
         intent.Goal.Should().Be(TemptationGoal.None);
         intent.Tactic.Should().Be(TemptationTactic.None);
      }

      // STAKE: no facts at all must read as "nobody pursues", never a crash in the caller.
      [Test]
      public void GIVEN_no_facts_WHEN_judged_THEN_no_one_pursues()
         => TemptationIntentPolicy.Evaluate(null).Pursues.Should().BeFalse();

      // A free adult, married player, an Interest footing with genuine attraction, no marked trait, a monogamous culture,
      // nobody else pursuing and no fresh refusal: each test changes only the fact it is about.
      private static TemptationFacts Facts(bool enabled = true, bool adult = true, bool playerMarried = true, bool npcMarried = false,
         RomanticRegister register = RomanticRegister.Interest, int attraction = TemptationIntentPolicy.DesireAttractionFloor,
         bool anotherActive = false, bool cooldown = false, int honor = 0, int calculating = 0, int valor = 0, int mercy = 0,
         bool sharing = false, bool possessive = false)
         => new() {
            FeatureEnabled = enabled,
            NpcIsAdult = adult,
            PlayerIsMarried = playerMarried,
            NpcIsMarried = npcMarried,
            Register = register,
            AttractionToPlayer = attraction,
            AnotherTemptationActive = anotherActive,
            RefusalCooldownActive = cooldown,
            NpcHonor = honor,
            NpcCalculating = calculating,
            NpcValor = valor,
            NpcMercy = mercy,
            CultureToleratesSharing = sharing,
            PossessiveNature = possessive
         };
   }
}
