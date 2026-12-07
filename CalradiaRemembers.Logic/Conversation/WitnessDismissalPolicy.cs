// Code written by Gabriel Mailhot, 07/12/2026.
// Modslave (Discord, 07/12/2026): in Rhagaea's hall the player asked her for a private word; she acknowledged it, but a
// lesser lord (Oros) refused to leave and inserted himself into the whole conversation. Nothing in the privacy path
// modelled standing, so a witness could simply keep talking and no rule sent him out. Gabriel's ruling: when the one
// granting privacy OUTRANKS a witness, that witness leaves at their word, no refusal. "Outranks" here is the narrow,
// deterministic pair Gabriel named: the main character is the witness's LIEGE (their ruler, sworn to), OR the talk is
// in the main character's OWN hall (a settlement they hold). A peer, or a rival in his own seat, is NOT dismissed by
// this and still decides for himself (the ordinary ask). This only names the lesser lords the main character can send
// out; the whole-room clear (the player's own company, a prisoner, the silent-clear setting) is decided elsewhere.

namespace CalradiaRemembers.Logic.Conversation
{
   /// <summary>Per-witness facts weighed to decide whether the main character's authority forces that witness out of a private audience.</summary>
   public sealed class WitnessDismissalFacts
   {
      /// <summary>The main character (the one the player seeks privacy with) is this witness's liege or ruler: a vassal leaves at their word.</summary>
      public bool MainIsWitnessLiege { get; init; }

      /// <summary>The conversation is in a settlement the main character holds -- their own hall, where a lesser guest has no standing to stay.</summary>
      public bool MainOwnsTheVenue { get; init; }
   }

   /// <summary>Decides, per witness, whether the main character's authority sends them out of a requested private audience. Pure.</summary>
   public static class WitnessDismissalPolicy
   {
      /// <summary>
      ///   True when the main character outranks this witness enough to dismiss them outright: they are the witness's
      ///   liege, or it is their own hall. Otherwise the witness is not forced out by authority (a peer or a rival in
      ///   his own seat stays and the ordinary ask decides).
      /// </summary>
      public static bool MustLeave(WitnessDismissalFacts f)
         => f != null && (f.MainIsWitnessLiege || f.MainOwnsTheVenue);
   }
}
