// Code written by Gabriel Mailhot, 11/12/2026.
// ONE answer to "are these two kin". Gabriel 10/12/2026 (maps feedback): a second close-kin test was written beside
// CourtActionResolver.IsCloseKin because nothing showed the first one; the new predicates map then found the same
// question answered in five places (IsCloseKin three times, IsBloodKinOfPlayer twice, AreKin). Gabriel 11/12/2026: "go"
// to merge them. Two questions really exist and both are kept, side by side: blood kin (parent, child, sibling: who can
// never court or marry each other) and close kin (blood kin or spouse: whom a lord will not pledge against, sway or
// scheme on). The wider family of three generations (BannerlordGameStateBridge.IsPlayersFamily) and the engine's own
// "related" test for marriage (LeaveHouseForRulerBehavior) answer other questions and stay where they are.

#region

using System.Linq;
using TaleWorlds.CampaignSystem;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>Whether two heroes are kin, read from the engine's own family tree, in either direction.</summary>
   public static class Kinship
   {
      /// <summary>
      ///   Parent and child, either way round, or siblings. Who can never court or marry each other: a rival suitor,
      ///   a companion the player would wed, an admirer.
      /// </summary>
      public static bool IsBloodKin(Hero a, Hero b)
      {
         if (a == null || b == null || a == b) return false;

         return a.Father == b || a.Mother == b || b.Father == a || b.Mother == a
                || (a.Children != null && a.Children.Contains(b))
                || (b.Children != null && b.Children.Contains(a))
                || (a.Siblings != null && a.Siblings.Contains(b));
      }

      /// <summary>
      ///   Blood kin, or married to each other. Whom a lord will not pledge against, sway or scheme on, and who is
      ///   family rather than a stranger to a pair bond.
      /// </summary>
      public static bool IsCloseKin(Hero a, Hero b)
         => a != null && b != null && a != b && (a.Spouse == b || b.Spouse == a || IsBloodKin(a, b));
   }
}
