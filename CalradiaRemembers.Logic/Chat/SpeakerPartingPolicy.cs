// Code written by Gabriel Mailhot, 16/12/2026.
// Who leaves when the one speaking takes their leave. bdionysis80 (Discord, 16/12/2026, v3.0.3): talking with Vasilia, he
// asked Bianca and Hamindar, two of those present, to leave so he could speak with Vasilia alone. Bianca was the one
// answering; Hamindar left, then "Dame Bianca has ended the conversation" and the whole chat closed. "I expected to continue
// with Vasilia." A parting from someone present who is not the one the conversation is with is that person leaving the
// room, not the end of the conversation; the same rule the request for privacy already follows (a witness cannot answer for
// a room that is not theirs, whiskeypatt 25/11/2026). Gabriel (16/12/2026): "oui, fais le temoin".
// A captive scene keeps its own rules (its premature ends are ignored, its close is the scene's): unchanged here.

namespace CalradiaRemembers.Logic.Chat
{
   /// <summary>What a parting in this turn does.</summary>
   public enum SpeakerParting
   {
      /// <summary>Nobody took their leave this turn.</summary>
      None,

      /// <summary>The conversation ends (the one it is with took their leave), as the conversation-end rules then decide.</summary>
      EndsTheConversation,

      /// <summary>The speaker, someone else present, leaves the room; the conversation goes on.</summary>
      TheSpeakerLeaves
   }

   /// <summary>The turn a parting is judged on.</summary>
   public sealed class SpeakerPartingFacts
   {
      /// <summary>The one speaking this turn is the one the conversation is with (not a witness drawn in).</summary>
      public bool SpeakerIsMain { get; init; }

      /// <summary>The reply carried an end of conversation (end_conversation).</summary>
      public bool EndEmitted { get; init; }

      /// <summary>The reply's event is a farewell.</summary>
      public bool Farewell { get; init; }

      /// <summary>A captive scene (the player held, or holding), whose close follows its own rules.</summary>
      public bool CaptiveScene { get; init; }
   }

   /// <summary>Decides who leaves when the one speaking takes their leave. Pure.</summary>
   public static class SpeakerPartingPolicy
   {
      /// <summary>The parting this turn: none, the end of the conversation, or the speaker alone leaving the room.</summary>
      public static SpeakerParting Decide(SpeakerPartingFacts facts)
      {
         if (facts == null || !(facts.EndEmitted || facts.Farewell)) return SpeakerParting.None;

         return facts.SpeakerIsMain || facts.CaptiveScene ? SpeakerParting.EndsTheConversation : SpeakerParting.TheSpeakerLeaves;
      }
   }
}
