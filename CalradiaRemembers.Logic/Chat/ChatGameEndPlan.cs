// Code written by Gabriel Mailhot, 05/12/2026.
// lpsalce (Nexus, 04/12/2026, CR 2.9.x, Bannerlord 1.5.7 + War Sails): "Open a CR conversation with any NPC. Without ending
// it, quit to the main menu. Sometimes the header above the NPC, the one that shows regard, stays stuck on screen. Load a
// save (any save) and open a CR conversation: the game crashes. Reloading doesn't help. [...] A full restart of the game
// fixes it."
//
// Traced: the chat's only teardown is its own close (End, Escape), and quitting to the menu never calls it. The window's
// layer stayed on the screen it was opened over (the title bar, regard line included, kept being drawn), and the next
// load only forgot the references (ResetForSession), so a second chat window was built beside the dead one with the old
// queued work and statics still live. This decides what the game-end teardown may touch in the engine: everything that
// is still alive, and NOTHING on a screen the engine has already torn down (touching a finalized screen's layer is how a
// cleanup becomes a native crash). The forgetting always happens, whatever was touched.

#region

using System.Collections.Generic;

#endregion

namespace CalradiaRemembers.Logic.Chat
{
   /// <summary>What is true of the chat window at the moment the game ends.</summary>
   public sealed class ChatGameEndFacts
   {
      /// <summary>A chat window is recorded as open (a layer is held).</summary>
      public bool WindowRecorded { get; init; }

      /// <summary>The window was pushed on a screen of its own (the council), rather than laid over another screen.</summary>
      public bool OnItsOwnScreen { get; init; }

      /// <summary>The screen holding the layer (the host, or the chat's own screen) has not been torn down by the engine.</summary>
      public bool ScreenAlive { get; init; }

      /// <summary>The layer is still in that screen's layer list.</summary>
      public bool LayerOnScreen { get; init; }

      /// <summary>The chat's own screen is the top screen (only then is popping it ours to do).</summary>
      public bool OwnScreenOnTop { get; init; }
   }

   /// <summary>One step of the game-end teardown, in the order it runs.</summary>
   public enum ChatGameEndStep
   {
      /// <summary>Stop the replies still being written for the conversation that is ending.</summary>
      CancelReplies,

      /// <summary>Stop the scene video player.</summary>
      StopVideo,

      /// <summary>Free the portraits' tableaux (message list and council seats).</summary>
      ReleasePortraits,

      /// <summary>Release the window's movie from its layer.</summary>
      ReleaseMovie,

      /// <summary>Take the layer off the screen holding it, so nothing of the window is drawn any more.</summary>
      RemoveLayer,

      /// <summary>Pop the chat's own screen (only when it is on top: never someone else's).</summary>
      PopOwnScreen,

      /// <summary>Forget every reference, queued continuation and flag the window left behind, so the next load starts clean.</summary>
      ForgetEverything
   }

   /// <summary>The game-end teardown of a chat window left open (see the file header).</summary>
   public static class ChatGameEndPlan
   {
      /// <summary>The steps for <paramref name="facts" />: what is alive is torn down, what is dead is left alone, and all is forgotten.</summary>
      public static IReadOnlyList<ChatGameEndStep> For(ChatGameEndFacts facts)
      {
         var steps = new List<ChatGameEndStep>();
         if (facts is {WindowRecorded: true})
         {
            steps.Add(ChatGameEndStep.CancelReplies);
            steps.Add(ChatGameEndStep.StopVideo);
            steps.Add(ChatGameEndStep.ReleasePortraits);

            if (facts.ScreenAlive && facts.LayerOnScreen)
            {
               steps.Add(ChatGameEndStep.ReleaseMovie);
               steps.Add(ChatGameEndStep.RemoveLayer);
            }

            if (facts.OnItsOwnScreen && facts.ScreenAlive && facts.OwnScreenOnTop) steps.Add(ChatGameEndStep.PopOwnScreen);
         }

         steps.Add(ChatGameEndStep.ForgetEverything);

         return steps;
      }
   }
}
