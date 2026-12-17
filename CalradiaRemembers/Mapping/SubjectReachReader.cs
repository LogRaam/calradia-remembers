// Code written by Gabriel Mailhot, 17/12/2026.
// Reads the facts SubjectReachPolicy weighs, for a speaker and a person or place the player named, and asks the reach sources
// other mods registered (CrKnowledge). tashmetu (Nexus, 17/12/2026); Gabriel (17/12/2026): "il faut effectivement regrouper ça
// pour être plus cohérent". Off in the MCM (Local Knowledge): everything is known, as before 3.0.5, and no source is asked.

#region

using System.Linq;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Conditions;
using CalradiaRemembers.Logic.Relations;
using CalradiaRemembers.Logic.Social;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>Whether a speaker knows a person or place the player named, from the game.</summary>
   internal static class SubjectReachReader
   {
      /// <summary>How much <paramref name="other" /> means to <paramref name="npc" />.</summary>
      internal static SubjectReach OfHero(Hero npc, Hero other)
      {
         if (!ModSettings.LocalKnowledge || npc == null || other == null) return SubjectReach.Known;

         bool tied = IsTied(npc, other);
         Settlement anchor = other.CurrentSettlement ?? other.HomeSettlement;
         SubjectKind kind = other.Clan?.Kingdom != null && other.Clan.Kingdom.Leader == other ? SubjectKind.Ruler
                            : other.IsLord ? SubjectKind.Noble
                            : SubjectKind.Commoner;

         return Decide(npc, other.StringId, kind, tied, IsNear(npc, anchor?.GetPosition2D ?? other.PartyBelongedTo?.GetPosition2D),
            SameRealm(RealmOf(npc), RealmOf(other)));
      }

      /// <summary>How much the place <paramref name="s" /> means to <paramref name="npc" />.</summary>
      internal static SubjectReach OfPlace(Hero npc, Settlement s)
      {
         if (!ModSettings.LocalKnowledge || npc == null || s == null) return SubjectReach.Known;

         bool tied = s == npc.CurrentSettlement || s == npc.HomeSettlement || npc.Clan != null && s.OwnerClan == npc.Clan;
         SubjectKind kind = s.IsTown ? SubjectKind.Town : s.IsCastle ? SubjectKind.Castle : SubjectKind.Village;

         return Decide(npc, s.StringId, kind, tied, IsNear(npc, s.GetPosition2D), SameRealm(RealmOf(npc), s.MapFaction));
      }

      #region private

      private static SubjectReach Decide(Hero npc, string subjectId, SubjectKind kind, bool tied, bool near, bool sameRealm)
      {
         if (tied) return SubjectReach.Known;

         SubjectReach mine = SubjectReachPolicy.Decide(new SubjectReachFacts {
            Breadth = SubjectReachPolicy.BreadthOf(new SpeakerBreadthFacts {
               IsRuler = SocialStationReader.StationOf(npc) == SocialStationPolicy.Ruler,
               IsNoble = npc.IsLord,
               Travels = npc.PartyBelongedTo != null || npc.Occupation == Occupation.Wanderer,
               Age = (int) npc.Age,
               ComingOfAge = ComingOfAge.YearsOr(Campaign.Current?.Models?.AgeModel?.HeroComesOfAge)
            }),
            Kind = kind,
            Near = near,
            SameRealm = sameRealm
         });

         KnowledgeReach? theirs = KnowledgeReachSources.Ask(new KnowledgeReachRequest {
            SpeakerId = npc.StringId, SubjectId = subjectId, Kind = kind.ToString().ToLowerInvariant(), CrDecision = (KnowledgeReach) (int) mine
         });

         return theirs == null ? mine : (SubjectReach) (int) theirs.Value;
      }

      /// <summary>Kin, the same house, a bond either way, the same place now, a shared home, or the prisoner of the speaker's party.</summary>
      private static bool IsTied(Hero npc, Hero other)
      {
         if (npc.Spouse == other || npc.Father == other || npc.Mother == other) return true;
         if (npc.Children != null && npc.Children.Contains(other)) return true;
         if (npc.Siblings != null && npc.Siblings.Contains(other)) return true;
         if (npc.Clan != null && npc.Clan == other.Clan) return true;
         if (PairBondReader.Points(npc, other) != 0) return true;
         if (npc.CurrentSettlement != null && npc.CurrentSettlement == other.CurrentSettlement) return true;
         if (npc.PartyBelongedTo != null && (npc.PartyBelongedTo == other.PartyBelongedTo || npc.PartyBelongedTo.Party == other.PartyBelongedToAsPrisoner)) return true;

         Settlement home = other.HomeSettlement;

         return home != null && (home == npc.HomeSettlement || home == npc.CurrentSettlement);
      }

      /// <summary>Within a short ride (GeographyDescriber.ShortRideMax) of where the speaker is; false when either cannot be placed.</summary>
      private static bool IsNear(Hero npc, Vec2? there)
      {
         Vec2? here = npc.CurrentSettlement?.GetPosition2D ?? npc.PartyBelongedTo?.GetPosition2D ?? npc.HomeSettlement?.GetPosition2D;

         return here != null && there != null && here.Value.Distance(there.Value) < GeographyDescriber.ShortRideMax;
      }

      /// <summary>The realm a person belongs to: their house's, else their home's (a notable has no house).</summary>
      private static IFaction RealmOf(Hero h) => (IFaction) h?.Clan?.Kingdom ?? h?.HomeSettlement?.MapFaction ?? h?.MapFaction;

      private static bool SameRealm(IFaction a, IFaction b) => a != null && a == b;

      #endregion
   }
}
