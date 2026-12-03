// Code written by Gabriel Mailhot, 17/10/2026.
// The engine side of PairRegardPolicy (docs/design/NPC_REGARD.md, section 9): what lies between a speaker and someone
// the player names, read from the game and the mod's ledgers, each thing weighed and dated. Gabriel, 17/10/2026: every
// friend or enemy carries its reason. Sources whose sides are clear in the code only: a kinsman the other killed (the
// engine's death mark), the speaker's own grudges and appreciations of the other, the campaign's written past (authored:
// actors and those harmed), a capture and a defeat in battle recorded by the game (captive, then captor; winner, then
// loser). A battle or a war naming both, with no side known, is left out.
// kurushimi00 (Nexus, 06/11/2026): a peace made in conversation (PairPeaceBehavior, one per direction) lays to rest what
// its holder held against the other up to that day, as PairPeacePolicy rules; a slain kinsman stays.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Appreciations;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Grudges;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Appreciations;
using CalradiaRemembers.Logic.Grudges;
using CalradiaRemembers.WorldEvents;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>Reads what lies between two characters into PairRegardFacts, and assesses it.</summary>
   internal static class PairRegardReader
   {
      // An authored kind in which the actor did the one named "harmed" a good turn rather than a wrong.
      private static readonly IReadOnlyCollection<string> KindnessKinds = new[] {"kindness", "rescue"};

      // Authored kinds whose sign cannot be read from actors and harmed alone.
      private static readonly IReadOnlyCollection<string> UnsignedKinds = new[] {"marriage", "peace", "war", "rebellion", "debt"};

      /// <summary>What <paramref name="speaker" /> thinks of <paramref name="other" />, and why. Never throws.</summary>
      public static PairRegard Assess(Hero speaker, Hero other)
      {
         try
         {
            if (speaker == null || other == null || speaker == other || other == Hero.MainHero) return new PairRegard();

            return PairRegardPolicy.Assess(Facts(speaker, other, (int) CampaignTime.Now.ToDays));
         }
         catch (Exception ex)
         {
            ModLog.Error($"[REGARD] could not read what lies between {speaker?.Name} and {other?.Name}: {ex.Message}");

            return new PairRegard();
         }
      }

      /// <summary>
      ///   True when <paramref name="speaker" /> still holds against <paramref name="other" /> something a peace made in
      ///   conversation could lay to rest: what reconcile_with is taught for, and refused without. Never throws.
      /// </summary>
      public static bool HoldsPardonableAgainst(Hero speaker, Hero other)
      {
         try
         {
            if (speaker == null || other == null || speaker == other || other == Hero.MainHero) return false;

            var pardonable = new List<PairWrongKind>();
            Facts(speaker, other, (int) CampaignTime.Now.ToDays, pardonable);

            return pardonable.Count > 0;
         }
         catch (Exception ex)
         {
            ModLog.Error($"[REGARD] could not read what {speaker?.Name} holds against {other?.Name}: {ex.Message}");

            return false;
         }
      }

      /// <summary>
      ///   The facts (cr.test all reads them too). <paramref name="pardonable" />, when given, collects each wrong still
      ///   weighing that a peace could lay to rest.
      /// </summary>
      internal static PairRegardFacts Facts(Hero speaker, Hero other, int today, List<PairWrongKind> pardonable = null)
      {
         int? peaceDay = PairPeaceBehavior.Instance?.PeaceDay(speaker.StringId, other.StringId);
         int daysInYear = Math.Max(1, CampaignTime.DaysInSeason * CampaignTime.SeasonsInYear);
         var age = new PastMentionRequest {Today = today, DaysInYear = daysInYear};
         int YearsAgo(int day) => Math.Max(0, (today - day) / daysInYear);

         var traces = new List<PairRegardTrace>();
         AddKinKilled(traces, speaker, other, today, age);
         AddGrudgesAndKindnesses(traces, speaker, other, today, peaceDay, pardonable);
         AddSharedPast(traces, speaker, other, age, YearsAgo, peaceDay, pardonable);

         bool parentOrChild = speaker.Father == other || speaker.Mother == other || other.Father == speaker || other.Mother == speaker;
         bool sibling = speaker.Siblings != null && speaker.Siblings.Contains(other);

         return new PairRegardFacts {
            IsSpouse = speaker.Spouse == other,
            IsParentOrChild = parentOrChild,
            IsSibling = sibling,
            SameClan = speaker.Clan != null && speaker.Clan == other.Clan,
            RealmsAtWar = speaker.MapFaction != null && other.MapFaction != null && FactionManager.IsAtWarAgainstFaction(speaker.MapFaction, other.MapFaction),
            Traces = traces,
            OutsideTraces = CrPairRegard.TracesFor(speaker, other, today),
            MadePeace = peaceDay.HasValue
         };
      }

      // A kinsman of the speaker whom the other killed: the engine's own death mark names the killer.
      private static void AddKinKilled(List<PairRegardTrace> traces, Hero speaker, Hero other, int today, PastMentionRequest age)
      {
         foreach ((Hero kin, PairKin role) in Kin(speaker))
         {
            if (kin == null || !kin.IsDead || kin.DeathMarkKillerHero != other) continue;

            bool executed = ExecutionDetail.IsExecution(kin.DeathMark);
            int deathDay = (int) kin.DeathDay.ToDays;
            bool dated = deathDay > 0 && deathDay <= today;
            int years = dated ? (today - deathDay) / Math.Max(1, age.DaysInYear) : 0;
            string when = dated ? $" ({PastOnMentionPolicy.AgeOf(deathDay, age)})" : "";
            int? yearsAgo = dated ? PastOnMentionPolicy.YearsAgo(deathDay, age) : null;

            // The Line is the speaker's side for the prompt, in English; the PageLine is the page's, in the player's language.
            string word = role.ToString().ToLowerInvariant();
            string kinName = kin.Name?.ToString();
            traces.Add(new PairRegardTrace {
               Weight = executed ? PairRegardPolicy.KinExecuted() : PairRegardPolicy.KinKilledInBattle(years),
               Line = executed ? $"had your {word} {kin.Name} executed{when}" : $"killed your {word} {kin.Name}{when}",
               PageLine = executed ? PairRegardText.KinExecuted(speaker.IsFemale, role, kinName, yearsAgo) : PairRegardText.KinKilled(speaker.IsFemale, role, kinName, yearsAgo),
               KnownToPlayer = true
            });
         }
      }

      private static IEnumerable<(Hero, PairKin)> Kin(Hero h)
      {
         yield return (h.Father, PairKin.Father);
         yield return (h.Mother, PairKin.Mother);
         if (h.Spouse != null) yield return (h.Spouse, h.Spouse.IsFemale ? PairKin.Wife : PairKin.Husband);
         if (h.ExSpouses != null)
            foreach (Hero ex in h.ExSpouses)
               yield return (ex, ex != null && ex.IsFemale ? PairKin.Wife : PairKin.Husband);
         if (h.Children != null)
            foreach (Hero c in h.Children)
               yield return (c, c != null && c.IsFemale ? PairKin.Daughter : PairKin.Son);
         if (h.Siblings != null)
            foreach (Hero s in h.Siblings)
               yield return (s, s != null && s.IsFemale ? PairKin.Sister : PairKin.Brother);
      }

      // The speaker's own grudges against the other and his appreciations of them, as the ledgers weigh them today.
      private static void AddGrudgesAndKindnesses(List<PairRegardTrace> traces, Hero speaker, Hero other, int today, int? peaceDay, List<PairWrongKind> pardonable)
      {
         if (GrudgeBehavior.Instance != null)
         {
            Logic.Grudges.TraitFacts traits = GrudgeBridge.BuildTraitFacts(speaker);
            foreach (Grudge g in GrudgeBehavior.Instance.LiveGrudgesFor(speaker, today).Where(g => g.TargetId == other.StringId))
            {
               var wrong = new PairWrongFacts {Kind = PairWrongKind.Grudge, Day = g.EventDay, Resolution = g.ResolutionKind, PeaceDay = peaceDay};
               if (PairPeacePolicy.Cancels(wrong)) continue;
               if (PairPeacePolicy.Pardonable(wrong.Kind, wrong.Resolution)) pardonable?.Add(wrong.Kind);

               traces.Add(new PairRegardTrace {
                  Weight = -GrudgePolicy.EffectiveMagnitude(g, today, traits), Line = $"your grudge: {g.CauseSummary}", KnownToPlayer = g.KnownToPlayer,
                  PageLine = PairRegardText.Grudge(ShownText.Of(g.CauseSummary))
               });
            }
         }

         if (AppreciationBehavior.Instance != null)
         {
            Logic.Appreciations.TraitFacts traits = AppreciationBridge.BuildTraitFacts(speaker);
            foreach (Appreciation a in AppreciationBehavior.Instance.LiveAppreciationsFor(speaker, today).Where(a => a.TargetId == other.StringId))
               traces.Add(new PairRegardTrace {
                  Weight = AppreciationPolicy.EffectiveMagnitude(a, today, traits), Line = $"you owe them: {a.CauseSummary}", KnownToPlayer = a.KnownToPlayer,
                  PageLine = PairRegardText.Debt(ShownText.Of(a.CauseSummary))
               });
         }
      }

      // What the world remembers of the two: the campaign's written past by its actors and harmed, and the game's own
      // captures and battles by their order (captive then captor; winner then loser).
      private static void AddSharedPast(List<PairRegardTrace> traces, Hero speaker, Hero other, PastMentionRequest age, Func<int, int> yearsAgo,
                                        int? peaceDay, List<PairWrongKind> pardonable)
      {
         WorldEventStore store = WorldEventStore.Instance;
         if (store == null) return;

         string me = speaker.StringId, them = other.StringId;

         foreach (WorldEvent e in store.EventsNamingBoth(me, them))
         {
            if (string.IsNullOrWhiteSpace(e.Summary)) continue;

            string line = $"{e.Summary.Trim().TrimEnd('.')} ({PastOnMentionPolicy.AgeOf(e.Day, age)})";
            bool known = !e.KnownOnlyToThoseInvolved;
            int years = yearsAgo(e.Day);
            List<string> actors = e.ActorIds ?? new List<string>();
            List<string> harmed = e.AggrievedActorIds ?? new List<string>();

            int weight = 0;
            PairWrongKind wrongKind = PairWrongKind.AuthoredWrong;
            SharedPastKind past = SharedPastPolicy.KindOf(e.Status);
            if (past != SharedPastKind.None)
            {
               // A generated past (SharedPastBehavior): the kind's own weight for this side, aged from today.
               if (actors.Count >= 2 && (actors[0] == me || actors[1] == me))
                  weight = SharedPastPolicy.WeightToward(past, actors[0] == me, years);
               wrongKind = PairWrongKind.SharedPastGrievance;
            }
            else if (e.IsAuthored)
            {
               string kind = AuthoredKind(e);
               if (UnsignedKinds.Contains(kind)) continue;

               if (actors.Contains(them) && harmed.Contains(me))
                  weight = KindnessKinds.Contains(kind) ? PairRegardPolicy.HelpedInThePast(years) : PairRegardPolicy.WrongedInThePast(years);
               else if (kind == "feud" && actors.Contains(me) && actors.Contains(them))
                  weight = PairRegardPolicy.WrongedInThePast(years);
            }
            else if (e.Status == LongTermHistoryPolicy.CaptureStatus && actors.Count >= 2 && actors[0] == me && actors[1] == them)
            {
               weight = PairRegardPolicy.TakenCaptive(years);
               wrongKind = PairWrongKind.TakenCaptive;
            }
            else if (e.Type == WorldEventType.Battle && actors.Count >= 2 && actors[0] == them && actors[1] == me)
            {
               weight = PairRegardPolicy.BeatenInBattle(years);
               wrongKind = PairWrongKind.BeatenInBattle;
            }

            if (weight < 0)
            {
               var wrong = new PairWrongFacts {Kind = wrongKind, Day = e.Day, PeaceDay = peaceDay};
               if (PairPeacePolicy.Cancels(wrong)) continue;
               pardonable?.Add(wrongKind);
            }

            if (weight != 0)
               traces.Add(new PairRegardTrace {
                  Weight = weight, Line = line, KnownToPlayer = known, PageLine = PairRegardText.Past(e.Summary.Trim().TrimEnd('.'), PastOnMentionPolicy.YearsAgo(e.Day, age))
               });
         }
      }

      /// <summary>
      ///   Everyone something real ties to <paramref name="hero" />: the killers of his kin, the targets of his grudges and
      ///   appreciations, and those named with him in the world's events (news and long-term memory). The people whose
      ///   regard his encyclopedia page weighs beyond the vanilla lists. In the world, adult lords and wanderers only,
      ///   never the player (whose own page is read from personal regard).
      /// </summary>
      public static IReadOnlyList<Hero> TiedTo(Hero hero)
      {
         var ids = new HashSet<string>();
         if (hero == null) return Array.Empty<Hero>();

         try
         {
            foreach ((Hero kin, PairKin _) in Kin(hero))
               if (kin?.DeathMarkKillerHero != null) ids.Add(kin.DeathMarkKillerHero.StringId);

            int today = (int) CampaignTime.Now.ToDays;
            if (GrudgeBehavior.Instance != null) ids.UnionWith(GrudgeBehavior.Instance.LiveGrudgesFor(hero, today).Select(g => g.TargetId));
            if (AppreciationBehavior.Instance != null) ids.UnionWith(AppreciationBehavior.Instance.LiveAppreciationsFor(hero, today).Select(a => a.TargetId));

            foreach (WorldEvent e in WorldEventStore.Instance?.EventsNaming(hero.StringId) ?? Array.Empty<WorldEvent>())
            {
               if (e.ActorIds != null) ids.UnionWith(e.ActorIds);
               if (e.AggrievedActorIds != null) ids.UnionWith(e.AggrievedActorIds);
            }
         }
         catch (Exception ex) { ModLog.Error($"[REGARD] could not gather who is tied to {hero.Name}: {ex.Message}"); }

         ids.Remove(hero.StringId);

         return ids.Where(id => !string.IsNullOrEmpty(id))
                   .Select(id => Hero.FindFirst(h => h.StringId == id))
                   .Where(h => h != null && h != Hero.MainHero && HeroPresence.IsInTheWorld(h) && !h.IsChild && (h.IsLord || h.IsWanderer))
                   .ToList();
      }

      // The authored kind back from the world event AuthoredHistoryBehavior.ToWorldEvent made of it.
      private static string AuthoredKind(WorldEvent e)
      {
         if (e.Status != null && e.Status.StartsWith(AuthoredHistoryBehavior.AuthoredStatusPrefix, StringComparison.Ordinal))
            return e.Status.Substring(AuthoredHistoryBehavior.AuthoredStatusPrefix.Length);
         if (e.Status == LongTermHistoryPolicy.CaptureStatus) return "capture";
         if (e.Status == LongTermHistoryPolicy.FellInBattleStatus) return "fell_in_battle";

         return e.Type switch
         {
            WorldEventType.Battle => "battle",
            WorldEventType.SettlementCaptured => "fief_taken",
            WorldEventType.Execution => "execution",
            WorldEventType.Marriage => "marriage",
            WorldEventType.Divorce => "divorce",
            WorldEventType.WarDeclared => "war",
            WorldEventType.PeaceDeclared => "peace",
            WorldEventType.Rebellion => "rebellion",
            WorldEventType.Rivalry => "scheme",
            _ => "other"
         };
      }
   }
}
