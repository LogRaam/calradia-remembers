// Code written by Gabriel Mailhot, 02/12/2026.
// Localization (Gabriel, 02/12/2026): the Heart section of the encyclopedia and of the chat's dossier, in the player's language.
// HeartPagePolicy and HeartIntimacyPolicy (Logic) write the English and feed the tests, so they stay as they are; this edge
// words the KEYS they expose (HeartSaying, HeartRecap, HeartNights, HeartTastes) with CrText.T. One id per sentence: a
// translator reorders a whole sentence, never glues fragments, so the woman's and the man's forms and the dated and the
// undated forms are separate texts. Names and years stay as the page already tells them.

#region

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Romance;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>The Heart section as the player reads it: the keys of the Logic policies, worded in the player's language.</summary>
   internal static class HeartText
   {
      /// <summary>The Heart lines of one character's page. Empty when not engaged.</summary>
      internal static IReadOnlyList<string> Lines(HeartFacts facts) => HeartPagePolicy.Sayings(facts).Select(Words).ToList();

      /// <summary>The recap line of one person on the player's page; null when not engaged.</summary>
      internal static string RecapLine(HeartFacts facts)
      {
         HeartRecap r = HeartPagePolicy.Recap(facts);

         return r == null ? null : RecapWords(r);
      }

      /// <summary>The nights line of the character's page; null when they never shared a night.</summary>
      internal static string NightsLine(HeartNightsFacts facts)
      {
         HeartNights n = HeartIntimacyPolicy.Nights(facts);
         if (n == null) return null;

         return n.Count == 1
            ? CrText.T("{=CR_ENC_HeartNightOne}You shared a night together in {WHEN}.", ("WHEN", When(n.FirstDay)))
            : CrText.T("{=CR_ENC_HeartNightsMany}You have shared {COUNT} nights together, {SPAN}.", ("COUNT", CountWord(n.Count)), ("SPAN", Span(n)));
      }

      /// <summary>The nights line of one partner on the player's page; null when they never shared a night.</summary>
      internal static string NightsRecapLine(HeartNightsFacts facts)
      {
         HeartNights n = HeartIntimacyPolicy.Nights(facts);
         if (n == null) return null;

         return n.Count == 1
            ? CrText.T("{=CR_ENC_HeartRecapNightOne}A night with {NAME}, in {WHEN}.", ("NAME", n.Name), ("WHEN", When(n.FirstDay)))
            : CrText.T("{=CR_ENC_HeartRecapNightsMany}{COUNT} nights with {NAME}, {SPAN}.", ("COUNT", Capitalised(CountWord(n.Count))), ("NAME", n.Name), ("SPAN", Span(n)));
      }

      /// <summary>The tastes line of the character's page; null when the player has learned none.</summary>
      internal static string TastesLine(HeartTastesFacts facts)
      {
         HeartTastes t = HeartIntimacyPolicy.Tastes(facts);
         if (t == null) return null;

         List<string> clauses = t.Clauses.Select(c => Clause(c, t.Female)).ToList();
         string said = clauses.Count == 1
            ? clauses[0]
            : CrText.T("{=CR_ENC_HeartClausesAnd}{LIST}, and {LAST}", ("LIST", string.Join(", ", clauses.Take(clauses.Count - 1))), ("LAST", clauses[clauses.Count - 1]));

         return t.Female
            ? CrText.T("{=CR_ENC_HeartInBedShe}In bed she {SAID}.", ("SAID", said))
            : CrText.T("{=CR_ENC_HeartInBedHe}In bed he {SAID}.", ("SAID", said));
      }

      /// <summary>A game day as the page names it: "spring 1091" in English.</summary>
      internal static string When(int day)
      {
         CampaignTime t = CampaignTime.Days(day);

         return CrText.T("{=CR_ENC_HeartWhen}{SEASON} {YEAR}", ("SEASON", Season(t.GetSeasonOfYear.ToString())), ("YEAR", t.GetYear));
      }

      /// <summary>One saying of the Heart section in the player's language.</summary>
      internal static string Words(HeartSaying s)
      {
         switch (s.Phrase)
         {
            case HeartPhrase.IsYourSpouse:
               return Said(s, "{=CR_ENC_HeartIsYourSpouseSheDated}She is your wife, wed in {WHEN}.", "{=CR_ENC_HeartIsYourSpouseShe}She is your wife.",
                           "{=CR_ENC_HeartIsYourSpouseHeDated}He is your husband, wed in {WHEN}.", "{=CR_ENC_HeartIsYourSpouseHe}He is your husband.");
            case HeartPhrase.WasYourSpouse:
               return Said(s, "{=CR_ENC_HeartWasYourSpouseSheDated}She was your wife, wed in {WHEN}. The marriage was dissolved.", "{=CR_ENC_HeartWasYourSpouseShe}She was your wife. The marriage was dissolved.",
                           "{=CR_ENC_HeartWasYourSpouseHeDated}He was your husband, wed in {WHEN}. The marriage was dissolved.", "{=CR_ENC_HeartWasYourSpouseHe}He was your husband. The marriage was dissolved.");
            case HeartPhrase.IsYourConsort:
               return Said(s, "{=CR_ENC_HeartIsYourConsortSheDated}She is your consort since {WHEN}.", "{=CR_ENC_HeartIsYourConsortShe}She is your consort.",
                           "{=CR_ENC_HeartIsYourConsortHeDated}He is your consort since {WHEN}.", "{=CR_ENC_HeartIsYourConsortHe}He is your consort.");
            case HeartPhrase.IsYourSecretLover:
               return Said(s, "{=CR_ENC_HeartIsYourSecretLoverSheDated}She has been your secret lover since {WHEN}.", "{=CR_ENC_HeartIsYourSecretLoverShe}She has been your secret lover.",
                           "{=CR_ENC_HeartIsYourSecretLoverHeDated}He has been your secret lover since {WHEN}.", "{=CR_ENC_HeartIsYourSecretLoverHe}He has been your secret lover.");
            case HeartPhrase.WedAnotherAndGrewDistant:
               return Said(s, "{=CR_ENC_HeartWedAnotherAndGrewDistantSheDated}She wed {NAME} in {WHEN}, and has grown distant from you.", "{=CR_ENC_HeartWedAnotherAndGrewDistantShe}She wed {NAME}, and has grown distant from you.",
                           "{=CR_ENC_HeartWedAnotherAndGrewDistantHeDated}He wed {NAME} in {WHEN}, and has grown distant from you.", "{=CR_ENC_HeartWedAnotherAndGrewDistantHe}He wed {NAME}, and has grown distant from you.");
            case HeartPhrase.WedAnotherAndItIsOver:
               return Said(s, "{=CR_ENC_HeartWedAnotherAndItIsOverSheDated}She wed {NAME} in {WHEN}. What was between you is over.", "{=CR_ENC_HeartWedAnotherAndItIsOverShe}She wed {NAME}. What was between you is over.",
                           "{=CR_ENC_HeartWedAnotherAndItIsOverHeDated}He wed {NAME} in {WHEN}. What was between you is over.", "{=CR_ENC_HeartWedAnotherAndItIsOverHe}He wed {NAME}. What was between you is over.");
            case HeartPhrase.LoverInSecret:
               return Said(s, "{=CR_ENC_HeartLoverInSecretSheDated}She has been your lover in secret since {WHEN}.", "{=CR_ENC_HeartLoverInSecretShe}She has been your lover in secret.",
                           "{=CR_ENC_HeartLoverInSecretHeDated}He has been your lover in secret since {WHEN}.", "{=CR_ENC_HeartLoverInSecretHe}He has been your lover in secret.");
            case HeartPhrase.IsYourLover:
               return Said(s, "{=CR_ENC_HeartIsYourLoverSheDated}She has been your lover since {WHEN}.", "{=CR_ENC_HeartIsYourLoverShe}She has been your lover.",
                           "{=CR_ENC_HeartIsYourLoverHeDated}He has been your lover since {WHEN}.", "{=CR_ENC_HeartIsYourLoverHe}He has been your lover.");
            case HeartPhrase.BoundToYou:
               return Said(s, "{=CR_ENC_HeartBoundToYouSheDated}She is bound to you since {WHEN}.", "{=CR_ENC_HeartBoundToYouShe}She is bound to you.",
                           "{=CR_ENC_HeartBoundToYouHeDated}He is bound to you since {WHEN}.", "{=CR_ENC_HeartBoundToYouHe}He is bound to you.");
            case HeartPhrase.Courting:
               return Said(s, "{=CR_ENC_HeartCourtingSheDated}You and her have been courting since {WHEN}.", "{=CR_ENC_HeartCourtingShe}You and her have been courting.",
                           "{=CR_ENC_HeartCourtingHeDated}You and him have been courting since {WHEN}.", "{=CR_ENC_HeartCourtingHe}You and him have been courting.");
            case HeartPhrase.GrownDistant:
               return Said(s, "{=CR_ENC_HeartGrownDistantSheDated}She has grown distant from you since {WHEN}.", "{=CR_ENC_HeartGrownDistantShe}She has grown distant from you.",
                           "{=CR_ENC_HeartGrownDistantHeDated}He has grown distant from you since {WHEN}.", "{=CR_ENC_HeartGrownDistantHe}He has grown distant from you.");
            case HeartPhrase.Over:
               return s.Day != null
                  ? CrText.T("{=CR_ENC_HeartOverDated}What was between you is over. It ended in {WHEN}.", Vars(s))
                  : CrText.T("{=CR_ENC_HeartOver}What was between you is over.");
            case HeartPhrase.WedToAnother:
               return Said(s, "{=CR_ENC_HeartWedToAnotherSheDated}She has been wed to {NAME} since {WHEN}.", "{=CR_ENC_HeartWedToAnotherShe}She is wed to {NAME}.",
                           "{=CR_ENC_HeartWedToAnotherHeDated}He has been wed to {NAME} since {WHEN}.", "{=CR_ENC_HeartWedToAnotherHe}He is wed to {NAME}.");
            case HeartPhrase.FirstBecameLovers:
               return CrText.T("{=CR_ENC_HeartFirstBecameLovers}You first became lovers in {WHEN}.", Vars(s));
            case HeartPhrase.ChildTogether:
               return CrText.T("{=CR_ENC_HeartChildTogether}Your child together: {CHILDREN}.", ("CHILDREN", Children(s)));
            case HeartPhrase.ChildrenTogether:
               return CrText.T("{=CR_ENC_HeartChildrenTogether}Your children together: {CHILDREN}.", ("CHILDREN", Children(s)));
            case HeartPhrase.HoldEachOtherFree:
               return CrText.T("{=CR_ENC_HeartHoldEachOtherFree}You hold each other free to love others.");
            case HeartPhrase.AcceptsYourOthers:
               return s.Female
                  ? CrText.T("{=CR_ENC_HeartAcceptsYourOthersShe}She accepts that you have others, and keeps to you alone.")
                  : CrText.T("{=CR_ENC_HeartAcceptsYourOthersHe}He accepts that you have others, and keeps to you alone.");
            case HeartPhrase.TookLoverBehindYourBack:
               return s.Female
                  ? CrText.T("{=CR_ENC_HeartTookLoverBehindYourBackShe}She took {NAME} as a lover behind your back.", Vars(s))
                  : CrText.T("{=CR_ENC_HeartTookLoverBehindYourBackHe}He took {NAME} as a lover behind your back.", Vars(s));
            case HeartPhrase.HasLoverOfOwn:
               return s.Female
                  ? CrText.T("{=CR_ENC_HeartHasLoverOfOwnShe}She has a lover of her own, {NAME}, and you know it.", Vars(s))
                  : CrText.T("{=CR_ENC_HeartHasLoverOfOwnHe}He has a lover of his own, {NAME}, and you know it.", Vars(s));
            default: return s.Phrase.ToString();
         }
      }

      /// <summary>One recap line in the player's language.</summary>
      internal static string RecapWords(HeartRecap r)
      {
         var vars = new (string, object)[] {("NAME", r.Name), ("ROLE", Role(r)), ("OTHER", r.OtherName), ("WHEN", r.Day is int d ? When(d) : ""), ("CHILDREN", RecapChildren(r))};
         switch (r.End)
         {
            case HeartRecapEnd.WedTo: return CrText.T("{=CR_ENC_HeartRecapWedTo}{NAME}, {ROLE}, wed to {OTHER}{CHILDREN}", vars);
            case HeartRecapEnd.WedToOnDay: return CrText.T("{=CR_ENC_HeartRecapWedToOnDay}{NAME}, {ROLE}, wed to {OTHER} in {WHEN}{CHILDREN}", vars);
            case HeartRecapEnd.WedOnDay: return CrText.T("{=CR_ENC_HeartRecapWedOnDay}{NAME}, {ROLE} (wed in {WHEN}){CHILDREN}", vars);
            case HeartRecapEnd.EndedOnDay: return CrText.T("{=CR_ENC_HeartRecapEndedOnDay}{NAME}, {ROLE} (it ended in {WHEN}){CHILDREN}", vars);
            case HeartRecapEnd.SinceDay: return CrText.T("{=CR_ENC_HeartRecapSinceDay}{NAME}, {ROLE} since {WHEN}{CHILDREN}", vars);
            default: return CrText.T("{=CR_ENC_HeartRecapPlain}{NAME}, {ROLE}{CHILDREN}", vars);
         }
      }

      /// <summary>What the player is to them, in the player's language.</summary>
      internal static string Role(HeartRecap r)
      {
         switch (r.Role)
         {
            case HeartRole.YourSpouse: return r.Female ? CrText.T("{=CR_ENC_HeartRoleYourSpouseShe}your wife") : CrText.T("{=CR_ENC_HeartRoleYourSpouseHe}your husband");
            case HeartRole.OnceYourSpouse: return r.Female ? CrText.T("{=CR_ENC_HeartRoleOnceYourSpouseShe}once your wife") : CrText.T("{=CR_ENC_HeartRoleOnceYourSpouseHe}once your husband");
            case HeartRole.YourConsort: return CrText.T("{=CR_ENC_HeartRoleYourConsort}your consort");
            case HeartRole.YourSecretLover: return CrText.T("{=CR_ENC_HeartRoleYourSecretLover}your secret lover");
            case HeartRole.YourLoverInSecret: return CrText.T("{=CR_ENC_HeartRoleYourLoverInSecret}your lover in secret");
            case HeartRole.YourLover: return CrText.T("{=CR_ENC_HeartRoleYourLover}your lover");
            case HeartRole.BoundToYou: return CrText.T("{=CR_ENC_HeartRoleBoundToYou}bound to you");
            case HeartRole.CourtingYou: return CrText.T("{=CR_ENC_HeartRoleCourtingYou}courting you");
            case HeartRole.GrownDistantFromYou: return CrText.T("{=CR_ENC_HeartRoleGrownDistantFromYou}grown distant from you");
            case HeartRole.YourFormerLove: return CrText.T("{=CR_ENC_HeartRoleYourFormerLove}your former love");
            default: return r.Role.ToString();
         }
      }

      /// <summary>One gesture as the player reads it on the character's page, in the player's language.</summary>
      internal static string Taste(IntimateAct act, bool female)
      {
         switch (act)
         {
            case IntimateAct.Kissing: return CrText.T("{=CR_ENC_HeartTasteKissing}long, deep kisses");
            case IntimateAct.OralGiving: return female ? CrText.T("{=CR_ENC_HeartTasteOralGivingShe}taking you in her mouth") : CrText.T("{=CR_ENC_HeartTasteOralGivingHe}taking you in his mouth");
            case IntimateAct.OralReceiving: return female ? CrText.T("{=CR_ENC_HeartTasteOralReceivingShe}your mouth on her") : CrText.T("{=CR_ENC_HeartTasteOralReceivingHe}your mouth on him");
            case IntimateAct.AnalGiving: return CrText.T("{=CR_ENC_HeartTasteAnalGiving}taking you anally");
            case IntimateAct.AnalReceiving: return CrText.T("{=CR_ENC_HeartTasteAnalReceiving}being taken anally");
            case IntimateAct.OnTop: return CrText.T("{=CR_ENC_HeartTasteOnTop}being on top");
            case IntimateAct.Beneath: return CrText.T("{=CR_ENC_HeartTasteBeneath}lying beneath you");
            case IntimateAct.FromBehind: return CrText.T("{=CR_ENC_HeartTasteFromBehind}being taken from behind");
            case IntimateAct.HandsAndFingers: return female ? CrText.T("{=CR_ENC_HeartTasteHandsAndFingersShe}your hands and fingers on her") : CrText.T("{=CR_ENC_HeartTasteHandsAndFingersHe}your hands and fingers on him");
            case IntimateAct.RoughHandling: return CrText.T("{=CR_ENC_HeartTasteRoughHandling}being handled roughly");
            case IntimateAct.DirtyTalk: return CrText.T("{=CR_ENC_HeartTasteDirtyTalk}crude words");
            case IntimateAct.Teasing: return CrText.T("{=CR_ENC_HeartTasteTeasing}being teased and made to wait");
            case IntimateAct.BodyKisses: return female ? CrText.T("{=CR_ENC_HeartTasteBodyKissesShe}your kisses on her body") : CrText.T("{=CR_ENC_HeartTasteBodyKissesHe}your kisses on his body");
            case IntimateAct.Massage: return CrText.T("{=CR_ENC_HeartTasteMassage}a slow massage");
            case IntimateAct.SweetWords: return CrText.T("{=CR_ENC_HeartTasteSweetWords}tender words");
            case IntimateAct.LingeringAfter: return CrText.T("{=CR_ENC_HeartTasteLingeringAfter}lingering in your arms afterwards");
            case IntimateAct.TakingTheLead: return CrText.T("{=CR_ENC_HeartTasteTakingTheLead}taking the lead");
            case IntimateAct.BeingLed: return CrText.T("{=CR_ENC_HeartTasteBeingLed}being led");
            case IntimateAct.Restrained: return CrText.T("{=CR_ENC_HeartTasteRestrained}being held down or bound");
            case IntimateAct.Spanking: return CrText.T("{=CR_ENC_HeartTasteSpanking}being spanked");
            case IntimateAct.Urgency: return CrText.T("{=CR_ENC_HeartTasteUrgency}haste");
            case IntimateAct.FaceToFace: return CrText.T("{=CR_ENC_HeartTasteFaceToFace}facing you, eyes held");
            case IntimateAct.BeingUndressed: return CrText.T("{=CR_ENC_HeartTasteBeingUndressed}being undressed slowly");
            case IntimateAct.Bathing: return CrText.T("{=CR_ENC_HeartTasteBathing}a bath together");
            default: return CrText.T("{=CR_ENC_HeartTasteSomething}something");
         }
      }

      /// <summary>The number of nights: a word up to twelve (as the English line writes it), digits after.</summary>
      internal static string CountWord(int n)
      {
         switch (n)
         {
            case 2: return CrText.T("{=CR_ENC_HeartNumberTwo}two");
            case 3: return CrText.T("{=CR_ENC_HeartNumberThree}three");
            case 4: return CrText.T("{=CR_ENC_HeartNumberFour}four");
            case 5: return CrText.T("{=CR_ENC_HeartNumberFive}five");
            case 6: return CrText.T("{=CR_ENC_HeartNumberSix}six");
            case 7: return CrText.T("{=CR_ENC_HeartNumberSeven}seven");
            case 8: return CrText.T("{=CR_ENC_HeartNumberEight}eight");
            case 9: return CrText.T("{=CR_ENC_HeartNumberNine}nine");
            case 10: return CrText.T("{=CR_ENC_HeartNumberTen}ten");
            case 11: return CrText.T("{=CR_ENC_HeartNumberEleven}eleven");
            case 12: return CrText.T("{=CR_ENC_HeartNumberTwelve}twelve");
            default: return n.ToString(CultureInfo.InvariantCulture);
         }
      }

      #region private

      private static string Clause(HeartTasteClause c, bool female)
      {
         List<string> parts = c.Acts.Select(a => Taste(a, female)).ToList();
         string acts = parts.Count == 1
            ? parts[0]
            : CrText.T("{=CR_ENC_HeartJoinAnd}{LIST} and {LAST}", ("LIST", string.Join(", ", parts.Take(parts.Count - 1))), ("LAST", parts[parts.Count - 1]));

         switch (c.Kind)
         {
            case HeartTasteKind.Loves: return CrText.T("{=CR_ENC_HeartTastesLoves}loves {TASTES}", ("TASTES", acts));
            case HeartTasteKind.LessFond: return CrText.T("{=CR_ENC_HeartTastesLessFond}is less fond of {TASTES}", ("TASTES", acts));
            case HeartTasteKind.Dislikes: return CrText.T("{=CR_ENC_HeartTastesDislikes}does not like {TASTES}", ("TASTES", acts));
            default: return acts;
         }
      }

      private static string Span(HeartNights n) => Span(n.FirstDay, n.LastDay);

      /// <summary>"in spring 1091" when both days fall in one season, else "the first in ..., the last in ...": the span of a count of acts.</summary>
      internal static string Span(int firstDay, int lastDay)
      {
         string first = When(firstDay);
         string last = When(lastDay);

         return first == last
            ? CrText.T("{=CR_ENC_HeartSpanWithin}in {WHEN}", ("WHEN", first))
            : CrText.T("{=CR_ENC_HeartSpanBetween}the first in {FIRST}, the last in {LAST}", ("FIRST", first), ("LAST", last));
      }

      private static string Season(string name)
      {
         switch (name)
         {
            case "Spring": return CrText.T("{=CR_ENC_HeartSeasonSpring}spring");
            case "Summer": return CrText.T("{=CR_ENC_HeartSeasonSummer}summer");
            case "Autumn": return CrText.T("{=CR_ENC_HeartSeasonAutumn}autumn");
            case "Winter": return CrText.T("{=CR_ENC_HeartSeasonWinter}winter");
            default: return name.ToLowerInvariant();
         }
      }

      private static string RecapChildren(HeartRecap r)
      {
         if (r.ChildNames.Count == 0) return "";

         string names = string.Join(", ", r.ChildNames);

         return r.ChildNames.Count == 1
            ? CrText.T("{=CR_ENC_HeartRecapChild}; your child: {NAMES}", ("NAMES", names))
            : CrText.T("{=CR_ENC_HeartRecapChildren}; your children: {NAMES}", ("NAMES", names));
      }

      private static string Children(HeartSaying s) => string.Join(", ", s.Children.Select(c => $"{c.Name} ({c.BornYear})"));

      private static (string, object)[] Vars(HeartSaying s) => new (string, object)[] {("NAME", s.Name), ("WHEN", s.Day is int d ? When(d) : "")};

      // The four forms of a sentence told of a woman or a man, with or without a day: the texts are picked, then worded.
      private static string Said(HeartSaying s, string sheDated, string she, string heDated, string he)
         => CrText.T(s.Female ? s.Day != null ? sheDated : she : s.Day != null ? heDated : he, Vars(s));

      // Capitalised with the player's language's own casing: only translated words come through here.
      private static string Capitalised(string s)
         => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0], CultureInfo.CurrentCulture) + s.Substring(1);

      #endregion
   }
}
