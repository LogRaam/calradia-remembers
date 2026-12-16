// Code written by Gabriel Mailhot, 16/12/2026.
// The one wait for the world to be back after a conversation (WorldBackPolicy), read off the game. Gabriel (16/12/2026):
// "fusionne les SettleFrames en une seule attente". The house handed to an heir and a tale's question each counted it
// themselves, with the same four checks and the same 30 frames; each now holds one of these.

#region

using CalradiaRemembers.Chat;
using CalradiaRemembers.Logic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>Counts the frames the world has stayed back after a conversation; one per thing that waits.</summary>
   public sealed class WorldBackWait
   {
      private int _settled;

      /// <summary>Starts the count over (a new thing begins to wait).</summary>
      public void Restart() => _settled = 0;

      /// <summary>One frame: reads the game and says whether the world has now stayed back long enough.</summary>
      public bool Settled()
      {
         _settled = WorldBackPolicy.NextSettledCount(ReadFacts(), _settled);

         return WorldBackPolicy.HasSettled(_settled);
      }

      /// <summary>What the game shows this frame.</summary>
      public static WorldBackFacts ReadFacts() => new() {
         ChatOpen = ChatManager.IsOpen,
         MissionRunning = Mission.Current != null,
         GameConversationInProgress = Campaign.Current?.ConversationManager?.IsConversationInProgress == true,
         OnMapState = Game.Current?.GameStateManager?.ActiveState is TaleWorlds.CampaignSystem.GameState.MapState
      };
   }
}
