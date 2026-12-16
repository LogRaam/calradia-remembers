// Code written by Gabriel Mailhot, 16/12/2026.
// When the world is back after a conversation: something that must run on the map (a question put to the player, a house
// handed to an heir) waits until the chat window, the conversation's scene and the game's own conversation are taken down
// and the map is the game's state, held for some frames so the last of the take-down has passed.
// Coffee (Discord, 16/12/2026): a tale's question "over a black screen. I couldnt accept or reject." It had been put the
// moment the conversation ended, before the take-down. The house handed to an heir had learned the same lesson from the
// duel (a scene opened in the second the chat closed crashed the engine while the game's conversation was still
// unwinding). Gabriel (16/12/2026): "fusionne les SettleFrames en une seule attente": one wait, one number, here.
// Not this wait: the stagers' 3 frames (ChatSceneStager, CouncilConversationStager) let a scene that has just come IN
// render before the chat opens over it; that is the opposite moment.

namespace CalradiaRemembers.Logic
{
   /// <summary>What the game shows this frame, to know whether the world is back after a conversation.</summary>
   public sealed class WorldBackFacts
   {
      /// <summary>The mod's chat window is open.</summary>
      public bool ChatOpen { get; init; }

      /// <summary>A scene (mission) is running.</summary>
      public bool MissionRunning { get; init; }

      /// <summary>The game's own conversation is still in progress.</summary>
      public bool GameConversationInProgress { get; init; }

      /// <summary>The game's active state is the campaign map (a town or castle menu included).</summary>
      public bool OnMapState { get; init; }
   }

   /// <summary>Decides when the world is back after a conversation, so what must run on the map may run. Pure.</summary>
   public static class WorldBackPolicy
   {
      /// <summary>Frames the world must stay back before what waits for it runs (about half a second).</summary>
      public const int SettleFrames = 30;

      /// <summary>The conversation is fully taken down and the map is the game's state.</summary>
      public static bool IsBack(WorldBackFacts facts)
         => facts != null && !facts.ChatOpen && !facts.MissionRunning && !facts.GameConversationInProgress && facts.OnMapState;

      /// <summary>The frames the world has stayed back, counted on from the last frame's; any frame not back starts over.</summary>
      public static int NextSettledCount(WorldBackFacts facts, int settledSoFar)
         => IsBack(facts) ? settledSoFar + 1 : 0;

      /// <summary>The world has stayed back long enough.</summary>
      public static bool HasSettled(int settledFrames) => settledFrames >= SettleFrames;
   }
}
