// Code written by Gabriel Mailhot, 06/12/2026.
// WHY: the scene sheet is drawn "base sur le contexte du jeu" (Gabriel 06/12/2026), and it must work "pour le chat et le
// captivity event" (Gabriel 06/12/2026): the same composer for an ordinary conversation and for a captive scene. This
// rule reads where the player stands, as the game knows it, into the kind of place the catalogue is filtered by. A
// captive is where his captor holds him: a settlement's dungeon, a bandit hideout, a bandit band on the move, a lord's
// party in the field. A free player is in the room the game put him in (tavern, lord's hall, dungeon), else in the
// settlement's streets, else on the open road.

namespace CalradiaRemembers.Logic.Perception
{
   /// <summary>Where the player stands, as the game knows it, when a conversation opens.</summary>
   public sealed class ScenePlaceFacts
   {
      /// <summary>True when the player is held prisoner.</summary>
      public bool PlayerIsCaptive { get; init; }

      /// <summary>For a captive: true when a settlement (its dungeon) holds him rather than a moving party.</summary>
      public bool HeldInASettlement { get; init; }

      /// <summary>For a captive: true when bandits hold him (in their hideout or on the move).</summary>
      public bool CaptorIsBandit { get; init; }

      /// <summary>True when the player stands in (or is held in) a settlement.</summary>
      public bool InSettlement { get; init; }

      /// <summary>The settlement is a town.</summary>
      public bool IsTown { get; init; }

      /// <summary>The settlement is a village.</summary>
      public bool IsVillage { get; init; }

      /// <summary>The settlement is a castle.</summary>
      public bool IsCastle { get; init; }

      /// <summary>The settlement is a bandit hideout.</summary>
      public bool IsHideout { get; init; }

      /// <summary>The room the game assigned the player to ("tavern", "lordshall", "prison", "center"...), or null.</summary>
      public string RoomId { get; init; }

      /// <summary>True when the player's party marches with an army (its camp in the field).</summary>
      public bool InArmy { get; init; }
   }

   /// <summary>The kind of place a conversation or a captive scene happens in. Pure.</summary>
   public static class ScenePlaceRules
   {
      /// <summary>The kind of place, from what the game knows.</summary>
      public static ScenePlace From(ScenePlaceFacts facts)
      {
         if (facts == null) return ScenePlace.Unknown;

         if (facts.PlayerIsCaptive)
         {
            if (facts.IsHideout) return ScenePlace.BanditCamp;
            if (facts.HeldInASettlement) return ScenePlace.Dungeon;

            // A moving band: bandits drag him along the road, a lord keeps him in his party's camp.
            return facts.CaptorIsBandit ? ScenePlace.OpenCountry : ScenePlace.ArmyCamp;
         }

         if (!facts.InSettlement) return facts.InArmy ? ScenePlace.ArmyCamp : ScenePlace.OpenCountry;
         if (facts.IsHideout) return ScenePlace.BanditCamp;

         switch (facts.RoomId)
         {
            case "tavern": return ScenePlace.Tavern;
            case "lordshall": return ScenePlace.LordsHall;
            case "prison": return ScenePlace.Dungeon;
         }

         if (facts.IsVillage) return ScenePlace.Village;
         if (facts.IsTown) return ScenePlace.TownStreet;

         // A castle has no streets: whoever receives the player there does it in the keep.
         return facts.IsCastle ? ScenePlace.LordsHall : ScenePlace.Unknown;
      }
   }
}
