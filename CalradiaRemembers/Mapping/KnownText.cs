// Code written by Gabriel Mailhot, 02/12/2026.
// Localization (Gabriel, 02/12/2026): the What You Know lines of a character's page (what matters most to them, their fear,
// their superstition, the gifts they love or are cold to), in the player's language. MattersMostPolicy, NaturePolicy and
// GiftTastePolicy (Logic) write the English and feed the prompts and the tests, so they stay as they are; this edge words
// the KEYS they expose (MattersMostSaying, NatureSaying, GiftSaying) with CrText.T. One id per sentence, the woman's and
// the man's forms apart: a translator reorders a whole sentence, never glues fragments. The one fragment is the list of
// gift kinds inside its sentence, each kind its own id.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Character;
using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>The What You Know section as the player reads it: the keys of the Logic policies, worded in the player's language.</summary>
   internal static class KnownText
   {
      /// <summary>What matters most to them, or null while the player has not learned it (or it would tell a secret).</summary>
      internal static string Matters(MattersMostPageFacts facts) => Words(MattersMostPolicy.Saying(facts));

      /// <summary>The fear, superstition and gift lines of their page, only what the player has learned.</summary>
      internal static IReadOnlyList<string> Nature(NaturePageFacts nature, GiftPageFacts gifts)
         => NaturePolicy.Sayings(nature).Select(Words).Concat(GiftTastePolicy.Sayings(gifts).Select(Words)).ToList();

      /// <summary>One "what matters most" line in the player's language.</summary>
      internal static string Words(MattersMostSaying f)
      {
         if (f == null) return null;

         switch (f.What)
         {
            case MattersMost.Children:
               return f.Female ? CrText.T("{=CR_ENC_MattersMostChildrenShe}What matters most to her: her children.") : CrText.T("{=CR_ENC_MattersMostChildrenHe}What matters most to him: his children.");
            case MattersMost.Spouse:
               return f.Female ? CrText.T("{=CR_ENC_MattersMostSpouseShe}What matters most to her: her husband.") : CrText.T("{=CR_ENC_MattersMostSpouseHe}What matters most to him: his wife.");
            case MattersMost.ThePlayer:
               return f.Female ? CrText.T("{=CR_ENC_MattersMostThePlayerShe}What matters most to her: you.") : CrText.T("{=CR_ENC_MattersMostThePlayerHe}What matters most to him: you.");
            case MattersMost.Kin:
               return f.Female ? CrText.T("{=CR_ENC_MattersMostKinShe}What matters most to her: her family.") : CrText.T("{=CR_ENC_MattersMostKinHe}What matters most to him: his family.");
            case MattersMost.HouseHonor:
               return f.Female ? CrText.T("{=CR_ENC_MattersMostHouseHonorShe}What matters most to her: the honour of her house.") : CrText.T("{=CR_ENC_MattersMostHouseHonorHe}What matters most to him: the honour of his house.");
            case MattersMost.Wealth:
               return f.Female ? CrText.T("{=CR_ENC_MattersMostWealthShe}What matters most to her: wealth.") : CrText.T("{=CR_ENC_MattersMostWealthHe}What matters most to him: wealth.");
            case MattersMost.Power:
               return f.Female ? CrText.T("{=CR_ENC_MattersMostPowerShe}What matters most to her: power.") : CrText.T("{=CR_ENC_MattersMostPowerHe}What matters most to him: power.");
            case MattersMost.Glory:
               return f.Female ? CrText.T("{=CR_ENC_MattersMostGloryShe}What matters most to her: glory in battle.") : CrText.T("{=CR_ENC_MattersMostGloryHe}What matters most to him: glory in battle.");
            case MattersMost.Lands:
               return f.Female ? CrText.T("{=CR_ENC_MattersMostLandsShe}What matters most to her: her lands and the people on them.") : CrText.T("{=CR_ENC_MattersMostLandsHe}What matters most to him: his lands and the people on them.");
            case MattersMost.Freedom:
               return f.Female ? CrText.T("{=CR_ENC_MattersMostFreedomShe}What matters most to her: her freedom.") : CrText.T("{=CR_ENC_MattersMostFreedomHe}What matters most to him: his freedom.");
            case MattersMost.Vengeance:
               return f.Female ? CrText.T("{=CR_ENC_MattersMostVengeanceShe}What matters most to her: a score she means to settle.") : CrText.T("{=CR_ENC_MattersMostVengeanceHe}What matters most to him: a score he means to settle.");
            case MattersMost.Lover:
               if (f.LoverKnown) return f.Female ? CrText.T("{=CR_ENC_MattersMostLoverShe}What matters most to her: her lover.") : CrText.T("{=CR_ENC_MattersMostLoverHe}What matters most to him: his lover.");

               return f.Female ? CrText.T("{=CR_ENC_MattersMostLoverUnknownShe}What matters most to her: someone she loves.") : CrText.T("{=CR_ENC_MattersMostLoverUnknownHe}What matters most to him: someone he loves.");
            default: return null;
         }
      }

      /// <summary>One fear or superstition line in the player's language.</summary>
      internal static string Words(NatureSaying s)
      {
         if (s.Fear != Fear.None)
            switch (s.Fear)
            {
            case Fear.TheSea:
               return s.Female ? CrText.T("{=CR_ENC_FearTheSeaShe}She fears the sea.") : CrText.T("{=CR_ENC_FearTheSeaHe}He fears the sea.");
            case Fear.Fire:
               return s.Female ? CrText.T("{=CR_ENC_FearFireShe}She fears fire.") : CrText.T("{=CR_ENC_FearFireHe}He fears fire.");
            case Fear.Wolves:
               return s.Female ? CrText.T("{=CR_ENC_FearWolvesShe}She fears wolves.") : CrText.T("{=CR_ENC_FearWolvesHe}He fears wolves.");
            case Fear.TheDark:
               return s.Female ? CrText.T("{=CR_ENC_FearTheDarkShe}She fears the dark.") : CrText.T("{=CR_ENC_FearTheDarkHe}He fears the dark.");
            case Fear.Sickness:
               return s.Female ? CrText.T("{=CR_ENC_FearSicknessShe}She fears sickness.") : CrText.T("{=CR_ENC_FearSicknessHe}He fears sickness.");
            case Fear.Heights:
               return s.Female ? CrText.T("{=CR_ENC_FearHeightsShe}She fears heights.") : CrText.T("{=CR_ENC_FearHeightsHe}He fears heights.");
            case Fear.Snakes:
               return s.Female ? CrText.T("{=CR_ENC_FearSnakesShe}She fears snakes.") : CrText.T("{=CR_ENC_FearSnakesHe}He fears snakes.");
            case Fear.ClosedSpaces:
               return s.Female ? CrText.T("{=CR_ENC_FearClosedSpacesShe}She fears closed, narrow places.") : CrText.T("{=CR_ENC_FearClosedSpacesHe}He fears closed, narrow places.");
               default: return null;
            }

         switch (s.Superstition)
         {
            case Superstition.Omens:
               return s.Female ? CrText.T("{=CR_ENC_BeliefOmensShe}She reads omens in birds and signs before a battle or a journey.") : CrText.T("{=CR_ENC_BeliefOmensHe}He reads omens in birds and signs before a battle or a journey.");
            case Superstition.Charms:
               return s.Female ? CrText.T("{=CR_ENC_BeliefCharmsShe}She never goes without a lucky charm.") : CrText.T("{=CR_ENC_BeliefCharmsHe}He never goes without a lucky charm.");
            case Superstition.Ancestors:
               return s.Female ? CrText.T("{=CR_ENC_BeliefAncestorsShe}She believes the dead watch and judge the living.") : CrText.T("{=CR_ENC_BeliefAncestorsHe}He believes the dead watch and judge the living.");
            case Superstition.EvilEye:
               return s.Female ? CrText.T("{=CR_ENC_BeliefEvilEyeShe}She fears the evil eye and ill-wishing.") : CrText.T("{=CR_ENC_BeliefEvilEyeHe}He fears the evil eye and ill-wishing.");
            case Superstition.Dreams:
               return s.Female ? CrText.T("{=CR_ENC_BeliefDreamsShe}She takes dreams for portents.") : CrText.T("{=CR_ENC_BeliefDreamsHe}He takes dreams for portents.");
            case Superstition.Rituals:
               return s.Female ? CrText.T("{=CR_ENC_BeliefRitualsShe}She keeps a small ritual before every fight or journey.") : CrText.T("{=CR_ENC_BeliefRitualsHe}He keeps a small ritual before every fight or journey.");
            case Superstition.Moon:
               return s.Female ? CrText.T("{=CR_ENC_BeliefMoonShe}She holds that the moon decides good days and bad.") : CrText.T("{=CR_ENC_BeliefMoonHe}He holds that the moon decides good days and bad.");
            case Superstition.Thresholds:
               return s.Female ? CrText.T("{=CR_ENC_BeliefThresholdsShe}She keeps iron or salt at the door against ill luck.") : CrText.T("{=CR_ENC_BeliefThresholdsHe}He keeps iron or salt at the door against ill luck.");
            default: return null;
         }
      }

      /// <summary>One gift line in the player's language.</summary>
      internal static string Words(GiftSaying s)
      {
         List<string> kinds = s.Kinds.Select(Noun).ToList();
         string list = kinds.Count == 1
            ? kinds[0]
            : CrText.T("{=CR_ENC_HeartJoinAnd}{LIST} and {LAST}", ("LIST", string.Join(", ", kinds.Take(kinds.Count - 1))), ("LAST", kinds[kinds.Count - 1]));
         var vars = new (string, object)[] {("KINDS", list)};

         if (s.Delights)
            return s.Female ? CrText.T("{=CR_ENC_GiftsDelightShe}Gifts that delight her: {KINDS}.", vars) : CrText.T("{=CR_ENC_GiftsDelightHe}Gifts that delight him: {KINDS}.", vars);

         return s.Female ? CrText.T("{=CR_ENC_GiftsColdShe}Gifts that leave her cold: {KINDS}.", vars) : CrText.T("{=CR_ENC_GiftsColdHe}Gifts that leave him cold: {KINDS}.", vars);
      }

      /// <summary>One kind of gift, as a noun, in the player's language.</summary>
      internal static string Noun(GiftKind k)
      {
         switch (k)
         {
            case GiftKind.Furs: return CrText.T("{=CR_ENC_GiftNounFurs}furs");
            case GiftKind.Wine: return CrText.T("{=CR_ENC_GiftNounWine}wine");
            case GiftKind.Ale: return CrText.T("{=CR_ENC_GiftNounAle}ale");
            case GiftKind.Jewelry: return CrText.T("{=CR_ENC_GiftNounJewelry}jewelry");
            case GiftKind.Velvet: return CrText.T("{=CR_ENC_GiftNounVelvet}velvet");
            case GiftKind.FineCloth: return CrText.T("{=CR_ENC_GiftNounFineCloth}fine cloth");
            case GiftKind.Horses: return CrText.T("{=CR_ENC_GiftNounHorses}horses");
            case GiftKind.Weapons: return CrText.T("{=CR_ENC_GiftNounWeapons}weapons");
            case GiftKind.Armor: return CrText.T("{=CR_ENC_GiftNounArmor}armour");
            case GiftKind.Delicacies: return CrText.T("{=CR_ENC_GiftNounDelicacies}delicacies");
            default: return k.ToString();
         }
      }
   }
}
