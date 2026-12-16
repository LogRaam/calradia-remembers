// Code written by Gabriel Mailhot, 16/12/2026.
// When the player is asked to take on a tale a character raised. Coffee (Discord, 16/12/2026): "I ended the convo then I
// got it over a black screen. I couldnt accept or reject. It was unresponsive until I had to click esc and returned to
// campaign map. That made me refuse it I believe, and I lost the quest because of this." The question was put the moment
// the conversation ended, before the chat window, the conversation's scene and the encounter were taken down and the map
// drawn again; the take-down then ran under it. Gabriel (16/12/2026): ask once the world is back. The same wait as the
// house handed to an heir (LeaveHouseForRulerBehavior): no chat, no scene, no game conversation, the map state, held for
// some frames so the last of the take-down has passed.

namespace CalradiaRemembers.Logic.AuthoredQuests
{
   /// <summary>What the game shows this frame, to know whether a tale's question can be put.</summary>
   public sealed class TaleOfferAskFacts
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

   /// <summary>Decides when the question "will you take it on?" may be put. Pure.</summary>
   public static class TaleOfferAskPolicy
   {
      /// <summary>Frames the world must stay back before the question is put.</summary>
      public const int SettleFrames = 30;

      /// <summary>The conversation is fully taken down and the map is the game's state.</summary>
      public static bool WorldIsBack(TaleOfferAskFacts facts)
         => facts != null && !facts.ChatOpen && !facts.MissionRunning && !facts.GameConversationInProgress && facts.OnMapState;

      /// <summary>The frames the world has stayed back, counted on from the last frame's; any frame not back starts over.</summary>
      public static int NextSettledCount(TaleOfferAskFacts facts, int settledSoFar)
         => WorldIsBack(facts) ? settledSoFar + 1 : 0;

      /// <summary>The question may be put now.</summary>
      public static bool MayAsk(int settledFrames) => settledFrames >= SettleFrames;
   }
}
