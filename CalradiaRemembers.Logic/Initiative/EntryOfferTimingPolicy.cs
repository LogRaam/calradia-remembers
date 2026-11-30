// Code written by Gabriel Mailhot, 30/11/2026.
// Juddon (Nexus bug tracker, 13/11/2026, Bannerlord 1.4.8 + War Sails 1.2.8): "During the War Sails story, when I sail
// into Omor, the game goes straight into a cutscene and never finishes loading [...] every time I arrive at Omor a yes/no
// popup opens at the exact same moment. I think the popup ends up hidden behind the loading screen [...] I turned off Lords
// Approaching You before docking, and that fixed it." The audience offered on entering a settlement (a fief lord or a
// companion asking for a word) was raised the instant the game reported the entry, and its guards (no conversation, no
// mission) could not see a story scene starting in the same frame. Gabriel (30/11/2026): "oui fait le correctif". The offer
// now waits until the player has stood on the campaign map, with no loading screen, for a short while; if a scene or a
// conversation starts first, or the player has left, or it waits too long, the offer is simply dropped for this entry.

namespace CalradiaRemembers.Logic.Initiative
{
   /// <summary>What the game shows, one frame after a settlement entry, while an audience offer waits.</summary>
   public sealed class EntryOfferFrame
   {
      /// <summary>The campaign map is the screen in front (not a scene, a menu screen of another state, or a loading).</summary>
      public bool OnTheMap { get; init; }

      /// <summary>A loading screen is up.</summary>
      public bool Loading { get; init; }

      /// <summary>A scene (mission) or a conversation has started.</summary>
      public bool SceneOrConversation { get; init; }

      /// <summary>The player is still in the settlement he entered.</summary>
      public bool StillThere { get; init; }

      /// <summary>Clean frames in a row before this one.</summary>
      public int CleanFramesInARow { get; init; }

      /// <summary>Frames waited since the entry.</summary>
      public int FramesWaited { get; init; }
   }

   /// <summary>What to do with a waiting offer this frame.</summary>
   public enum EntryOfferStep
   {
      /// <summary>Wait one more frame.</summary>
      Wait,

      /// <summary>Raise the offer now.</summary>
      Offer,

      /// <summary>Drop it for this entry.</summary>
      GiveUp
   }

   /// <summary>When an audience offered on entering a settlement may be raised. Pure.</summary>
   public static class EntryOfferTimingPolicy
   {
      /// <summary>Clean frames in a row before the offer is raised (about a third of a second).</summary>
      public const int StableFrames = 20;

      /// <summary>The longest an offer waits for the map to settle (some ten seconds); after it, the entry passes without one.</summary>
      public const int MaxFrames = 600;

      /// <summary>The step for this frame.</summary>
      public static EntryOfferStep Next(EntryOfferFrame f)
      {
         if (f == null || !f.StillThere || f.SceneOrConversation || f.FramesWaited >= MaxFrames) return EntryOfferStep.GiveUp;
         if (!f.OnTheMap || f.Loading) return EntryOfferStep.Wait;

         return f.CleanFramesInARow + 1 >= StableFrames ? EntryOfferStep.Offer : EntryOfferStep.Wait;
      }

      /// <summary>The clean-frame count to carry to the next frame.</summary>
      public static int CleanFramesAfter(EntryOfferFrame f) => f != null && f.OnTheMap && !f.Loading ? f.CleanFramesInARow + 1 : 0;
   }
}
