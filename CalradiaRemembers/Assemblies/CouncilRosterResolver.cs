// Code written by Gabriel Mailhot, 21/07/2026.
// ASSEMBLY pillar, Council module: the engine side of the seating rules. Reads live Hero state into the flat
// facts CouncilRosterPolicy decides on, so the RULE stays pure and unit-tested while only this thin reader
// touches TaleWorlds. Deliberately has no distance test, matching the policy's own contract: convening your
// own house is abstract, your people answer the ban wherever they stand. That is what keeps this first slice
// clear of the party-travel layer the Political mode will need.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Escort;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Assemblies;
using CalradiaRemembers.Missions;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;

#endregion

namespace CalradiaRemembers.Assemblies
{
   /// <summary>One seated (or refused) member, with the reason so a roster can explain an empty chair.</summary>
   public sealed class CouncilSeat
   {
      public Hero Hero { get; set; }
      public bool Seated { get; set; }
      public CouncilExclusionReason Reason { get; set; }
   }

   /// <summary>Gathers the heroes a council of a given scope would seat, from live campaign state.</summary>
   public static class CouncilRosterResolver
   {
      /// <summary>
      ///   Every hero considered for a council of this scope, seated or not. The caller shows the refusals
      ///   (a companion held prisoner is worth naming, an unrelated lord is not, hence the candidate pool
      ///   below is already scoped before the policy judges availability). <paramref name="parleyTargetFactionId" />
      ///   is the Parley's own extra parameter (ignored by every other scope): the StringId of the specific enemy
      ///   faction the parley was convened against, without which a Parley's candidate pool is empty (there is no
      ///   counterpart to seat).
      /// </summary>
      public static List<CouncilSeat> Resolve(CouncilScope scope, string parleyTargetFactionId = null)
      {
         var seats = new List<CouncilSeat>();

         try
         {
            foreach (Hero hero in CandidatePool(scope, parleyTargetFactionId))
            {
               CouncilEligibility verdict = CouncilRosterPolicy.Evaluate(scope, FactsFor(hero, parleyTargetFactionId));
               seats.Add(new CouncilSeat {Hero = hero, Seated = verdict.Eligible, Reason = verdict.Reason});
            }
         }
         catch (Exception ex)
         {
            ModLog.Error($"[COUNCIL] roster resolve failed: {ex.GetType().Name}: {ex.Message}");
         }

         return seats;
      }

      /// <summary>The seated members only, which is what a session actually opens over.</summary>
      public static List<Hero> Seated(CouncilScope scope, string parleyTargetFactionId = null)
         => Resolve(scope, parleyTargetFactionId).Where(s => s.Seated && s.Hero != null).Select(s => s.Hero).ToList();

      /// <summary>
      ///   Re-checks a SINGLE hero's council eligibility against CURRENT world state, used at the council's
      ///   LIFT, where a member who pledged something at the table may since have died, been taken prisoner,
      ///   or left the roster (dismissed, no longer a clan lord). Wraps the exact same policy the original
      ///   seating (<see cref="Resolve" />) used, so a re-validation and the original seating never diverge.
      ///   <paramref name="parleyTargetFactionId" /> is the Parley's own extra parameter (ignored by every other
      ///   scope, defaults to null): without it, <see cref="FactsFor" /> can never prove <c>IsParleyCounterpart</c>
      ///   true, so EVERY re-validation of a genuine Parley member would wrongly fail (bug fixed alongside
      ///   tribute, the first non-FACTION-CENTRIC Parley resolution to actually reach this ordinary gate -
      ///   MakePeace/DeclareWar bypass it entirely, see CouncilLift.Settle's own dispatch order, which is why
      ///   this gap went unnoticed until now). Callers at the lift MUST pass the council's own stored/carried
      ///   parley target through here for a Parley-scoped re-check to ever pass.
      /// </summary>
      public static CouncilEligibility EvaluateNow(CouncilScope scope, Hero hero, string parleyTargetFactionId = null)
      {
         if (hero == null) return new CouncilEligibility(false, CouncilExclusionReason.NotOfThisCouncil);

         return CouncilRosterPolicy.Evaluate(scope, FactsFor(hero, parleyTargetFactionId));
      }

      /// <summary>
      ///   A seated member's true whereabouts relative to the player, in a short honest phrase (bug c: a
      ///   member seated purely on availability, with no distance test by design, could otherwise be voiced as
      ///   though they travelled at the player's side while actually staying behind). Reads the same live Hero
      ///   state the roster already touches into the pure <see cref="MemberPresenceDescriber" />, so the wording
      ///   itself stays unit-tested. Never throws: any resolution gap degrades to the "abroad" phrase rather
      ///   than surface an exception into the prompt-building path.
      /// </summary>
      public static string DescribePresence(Hero hero)
      {
         try
         {
            MobileParty party = hero?.PartyBelongedTo;
            bool inMainParty = party != null && party == MobileParty.MainParty;
            bool leadsOwnParty = !inMainParty && party != null && party.LeaderHero == hero;
            string settlementName = party == null ? hero?.CurrentSettlement?.Name?.ToString() : null;
            bool alongside = !inMainParty && (IsEscortingPlayer(hero) || IsInPlayersArmy(hero));

            return MemberPresenceDescriber.Describe(new MemberPresenceFacts(inMainParty, leadsOwnParty, settlementName) {RidesAlongside = alongside});
         }
         catch (Exception ex)
         {
            ModLog.Error($"[COUNCIL] DescribePresence failed for {hero?.Name}: {ex.GetType().Name}: {ex.Message}");

            return MemberPresenceDescriber.Describe(new MemberPresenceFacts(false, false, null));
         }
      }

      /// <summary>True when this hero's own party escorts the player's on the map right now (follow_me), whatever their faction.</summary>
      internal static bool IsEscortingPlayer(Hero hero)
         => hero != null && hero.PartyBelongedTo != MobileParty.MainParty && FollowMeBehavior.Instance?.IsEscorting(hero.StringId) == true;

      /// <summary>True when this hero's party marches in the same army as the player's own party.</summary>
      internal static bool IsInPlayersArmy(Hero hero)
      {
         Army army = MobileParty.MainParty?.Army;

         return army != null && hero?.PartyBelongedTo?.Army == army;
      }

      #region private

      // Who is even considered. Scoped BEFORE the policy runs so the refusal list stays meaningful: every
      // living lord in Calradia is "not of this council", and listing them all as refusals would be noise.
      private static IEnumerable<Hero> CandidatePool(CouncilScope scope, string parleyTargetFactionId = null)
      {
         // Parley is parameterized by a specific ENEMY faction, not the player's own house, so it is resolved
         // before the player-clan null-guard below (which every OTHER scope needs, but a parley does not: its
         // one candidate comes from the target faction, never Clan.PlayerClan).
         if (scope == CouncilScope.Parley) return ParleyCandidates(parleyTargetFactionId);

         Clan clan = Clan.PlayerClan;

         if (clan == null) return Enumerable.Empty<Hero>();

         switch (scope)
         {
            case CouncilScope.Companions:
               return clan.Companions?.Where(h => h != null) ?? Enumerable.Empty<Hero>();
            case CouncilScope.Family:
               return ImmediateFamily();
            case CouncilScope.ClanLords:
               return clan.Heroes?.Where(h => h is {IsLord: true} && h != Hero.MainHero
                                              && CouncilRosterPolicy.IsOldEnoughToSit((int) h.Age)) ?? Enumerable.Empty<Hero>();
            case CouncilScope.WarCouncil:
               return WarCouncilCandidates(clan);
            case CouncilScope.Party:
               return PartyMembers();
            default:
               return Enumerable.Empty<Hero>();
         }
      }

      // Everyone riding WITH the player right now: every hero in the main party's roster (companions and any kin
      // or lord travelling along), except the player, old enough to sit. Gathered from PRESENCE, so a council of
      // the party seats exactly who is at hand, unlike Family/ClanLords which answer the ban wherever they stand.
      // whiskeypatt (07/12/2026): "if you have multiple lords follow you out into the field and you talk to one,
      // would love the option to include the ones around too". So the lords escorting the player with their own
      // men (follow_me), whatever their faction, and the leaders of the parties in the player's army ride with
      // them too. How close they kept is CouncilAttendancePolicy's to judge.
      private static IEnumerable<Hero> PartyMembers()
      {
         MobileParty main = MobileParty.MainParty;
         if (main?.MemberRoster == null) yield break;

         var seen = new HashSet<Hero>();
         foreach (TroopRosterElement el in main.MemberRoster.GetTroopRoster())
         {
            Hero h = el.Character?.HeroObject;
            if (CanRideToTheTable(h) && seen.Add(h)) yield return h;
         }

         foreach (string id in FollowMeBehavior.Instance?.EscortingLordIds ?? Enumerable.Empty<string>())
         {
            Hero h = Hero.FindFirst(x => x.StringId == id);
            if (CanRideToTheTable(h) && seen.Add(h)) yield return h;
         }

         foreach (MobileParty p in main.Army?.Parties ?? Enumerable.Empty<MobileParty>())
         {
            Hero h = p == main ? null : p?.LeaderHero;
            if (CanRideToTheTable(h) && seen.Add(h)) yield return h;
         }
      }

      private static bool CanRideToTheTable(Hero h)
         => h is {IsAlive: true} && h != Hero.MainHero && CouncilRosterPolicy.IsOldEnoughToSit((int) h.Age);

      // A parley's roster (author's decision): a single-seat pool, the LEADER of the specific enemy faction the
      // parley was convened against, the negotiating counterpart. No target stored (or it no longer resolves,
      // e.g. an eliminated faction) yields an empty pool: a parley with nobody to negotiate with cannot open.
      private static IEnumerable<Hero> ParleyCandidates(string parleyTargetFactionId)
      {
         IFaction target = ParleyFactionLookup.ByStringId(parleyTargetFactionId);
         Hero leader = target?.Leader;

         if (leader == null) yield break;

         yield return leader;
      }

      // Roster default (author's decision): the war council gathers the player's ALLIES, i.e. the leaders of
      // the OTHER clans in the player's kingdom. When there are NO allies to gather (an independent clan, or a
      // kingdom that holds no OTHER clan), it FALLS BACK to the player's own house, his companions AND his clan's
      // lords, so a war council still convenes on someone rather than seat nobody at all (Gabriel 2026-08-23).
      private static IEnumerable<Hero> WarCouncilCandidates(Clan clan)
      {
         if (!WarCouncilFallsBackToHouse())
            return clan.Kingdom.Clans?
                      .Where(c => c != null && c != clan)
                      .Select(c => c.Leader)
                      .Where(h => h != null)
                  ?? Enumerable.Empty<Hero>();

         return PlayerHouseCandidates(clan);
      }

      // True when a war council has no allies to gather and must fall back to the player's own house: an
      // independent clan (no kingdom), or a kingdom that holds no OTHER clan whose leader could be seated.
      private static bool WarCouncilFallsBackToHouse()
      {
         Clan clan = Clan.PlayerClan;

         if (clan == null) return false;
         if (clan.Kingdom == null) return true;

         return !(clan.Kingdom.Clans?.Any(c => c != null && c != clan && c.Leader != null) ?? false);
      }

      // The player's own house as a war-council fallback pool: his companions first, then his clan's other lords,
      // de-duplicated (a clan lord is never also a companion, but the guard keeps the pool clean regardless).
      private static IEnumerable<Hero> PlayerHouseCandidates(Clan clan)
      {
         var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

         foreach (Hero h in (clan.Companions ?? Enumerable.Empty<Hero>()).Where(h => h != null))
            if (seen.Add(h.StringId)) yield return h;

         foreach (Hero h in (clan.Heroes ?? Enumerable.Empty<Hero>()).Where(h => h is {IsLord: true} && h != Hero.MainHero
                                                                                 && CouncilRosterPolicy.IsOldEnoughToSit((int) h.Age)))
            if (seen.Add(h.StringId)) yield return h;
      }

      // The player's spouse, siblings, and children old enough to sit (CouncilRosterPolicy.MinSeatAge). Younger
      // children are excluded here rather than in the policy: a small child is not refused a seat, they were never
      // a candidate for one, so they stay out of the refusal list entirely.
      private static IEnumerable<Hero> ImmediateFamily()
      {
         var player = Hero.MainHero;

         if (player == null) yield break;

         if (player.Spouse is {IsAlive: true}) yield return player.Spouse;

         if (player.Siblings != null)
            foreach (Hero sibling in player.Siblings.Where(s => s is {IsAlive: true}))
               yield return sibling;

         if (player.Children != null)
            foreach (Hero child in player.Children.Where(c => c is {IsAlive: true} && CouncilRosterPolicy.IsOldEnoughToSit((int) c.Age)))
               yield return child;
      }

      private static CouncilMembershipFacts FactsFor(Hero hero, string parleyTargetFactionId = null)
      {
         Clan clan = Clan.PlayerClan;
         var player = Hero.MainHero;
         bool isFamily = player != null
                       && (hero == player.Spouse
                        || (player.Siblings?.Contains(hero) ?? false)
                        || ((player.Children?.Contains(hero) ?? false) && CouncilRosterPolicy.IsOldEnoughToSit((int) hero.Age)));

         // Mirrors WarCouncilCandidates exactly (a hero seated by that pool must also read true here): when allies
         // can be gathered, an allied leader is a DIFFERENT clan's own leader within the player's kingdom; when
         // none can (independent clan, or a kingdom with no other clan), the war council falls back to the
         // player's own house, so a companion OR an own-clan lord reads as a war-council seat instead.
         bool isAlliedLeader = clan != null
                             && (WarCouncilFallsBackToHouse()
                                ? hero.IsPlayerCompanion || (hero.Clan == clan && hero.IsLord && hero != player && CouncilRosterPolicy.IsOldEnoughToSit((int) hero.Age))
                                : hero.Clan != null && hero.Clan != clan && hero.Clan.Kingdom == clan.Kingdom && hero.Clan.Leader == hero);

         // Mirrors ParleyCandidates exactly (the one hero that pool ever returns must also read true here): the
         // leader of the stored parley target faction, resolved by StringId (never by name, unlike declare_war's
         // free-text target).
         bool isParleyCounterpart = ParleyFactionLookup.ByStringId(parleyTargetFactionId)?.Leader == hero;

         // Party roster: riding in the main party right now, not the player, old enough to sit.
         bool isPartyMember = hero.PartyBelongedTo == MobileParty.MainParty && hero != player
                            && CouncilRosterPolicy.IsOldEnoughToSit((int) hero.Age);

         return new CouncilMembershipFacts {IsEscortingPlayer = IsEscortingPlayer(hero) && CanRideToTheTable(hero), IsInPlayersArmy = IsInPlayersArmy(hero) && CanRideToTheTable(hero), IsAlive = hero.IsAlive, IsPrisoner = hero.IsPrisoner, IsInBattle = hero.PartyBelongedTo?.MapEvent != null, IsCompanion = hero.IsPlayerCompanion, IsImmediateFamily = isFamily, IsClanLord = clan != null && hero.Clan == clan && hero.IsLord && hero != player && CouncilRosterPolicy.IsOldEnoughToSit((int) hero.Age), IsInArmy = hero.PartyBelongedTo?.Army != null, IsOnMission = CompanionMissionBehavior.Instance?.IsAway(hero.StringId) ?? false, IsAlliedLeader = isAlliedLeader, IsParleyCounterpart = isParleyCounterpart, IsPartyMember = isPartyMember};
      }

      #endregion
   }
}
