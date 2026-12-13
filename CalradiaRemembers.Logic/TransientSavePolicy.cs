// Code written by Gabriel Mailhot, 13/12/2026.
// Thoragoros1 (Nexus, 12/12/2026, 2.9.2): "Sometimes when clicking to fight the bounty hunters, the game will crash. If
// saving right before the crash occurs, the save cannot be loaded." The mod's transient parties (couriers, sergeants,
// bounty hunters, a tale's bands) are taken off the map before every save and put back after it
// (TransientPartyRegistry). The game lets the player save from the encounter menu (only a map conversation greys Save
// out, MapScreen 1.5.7), so a band of hunters the player had just met was disbanded inside the encounter: the save
// wrote an encounter pointing at a party that no longer existed (it would not load), and the game, going on, sent the
// player to fight a removed party (the crash). Suspected from the code, not yet proven by a log; the guard is cheap.
//
// Gabriel (13/12/2026: "go"): a party the world is still using stays through the save, written into it as an ordinary
// party of the game, and is retired after a load once nothing uses it any more. "Used" is three cases: a battle (any,
// the player's or not: a courier jumped by bandits is in one too), the player's encounter before a battle starts, and
// the hour a band holds the player before handing them over (ArrestBehavior waits for the same moment).

namespace CalradiaRemembers.Logic
{
   /// <summary>What the world is doing with one transient party at the moment it would be taken off the map.</summary>
   public sealed class TransientSaveFacts
   {
      /// <summary>The party is in a battle (a map event), the player's or anyone's.</summary>
      public bool InABattle { get; init; }

      /// <summary>The party is the one the player's encounter is with (the menu before a battle).</summary>
      public bool InThePlayersEncounter { get; init; }

      /// <summary>The party holds the player prisoner.</summary>
      public bool HoldsThePlayer { get; init; }
   }

   /// <summary>Whether a transient party may be taken off the map now, or must stay because the world still uses it.</summary>
   public static class TransientSavePolicy
   {
      /// <summary>
      ///   True when the party is in use (a battle, the player's encounter, the player held): taken off now, it would
      ///   leave the game pointing at a party that no longer exists.
      /// </summary>
      public static bool IsEngaged(TransientSaveFacts facts)
         => facts != null && (facts.InABattle || facts.InThePlayersEncounter || facts.HoldsThePlayer);
   }
}
