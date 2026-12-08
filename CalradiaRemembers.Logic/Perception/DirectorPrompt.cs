// Code written by Gabriel Mailhot, 08/12/2026.
// The DIRECTOR / OOC channel (Wendy, Discord 08/12/2026), increment 1: the prompt the omniscient voice reads when the
// player steps out of the scene and asks a question about the world off-screen ([OOC: ...], recognised by
// DirectorQueryPolicy). Unlike the observation narrator (ObservationPrompt), which is the player's SENSES and answers only
// what they can perceive, the director is the story's knowing voice and may speak of what the player cannot see. The one
// hard rule is honesty: it answers about what IS, and NEVER invents a fact the game has not set (a scheme, a whereabouts, a
// deed). That is what keeps the channel an INVESTIGATION (Wendy: intrigue, research) rather than a wish granted -- the same
// wall as the observation and the captive-agency pillar. The grounding (WHAT IS KNOWN) is handed in by the caller from the
// real game; until that is wired, an empty grounding makes the director say plainly that a thing is not known, never guess.

#region

using System.Collections.Generic;
using System.Linq;
using System.Text;

#endregion

namespace CalradiaRemembers.Logic.Perception
{
   /// <summary>What the game knows when the player asks the director an out-of-character question.</summary>
   public sealed class DirectorFacts
   {
      /// <summary>The player character's name.</summary>
      public string PlayerName { get; init; }

      /// <summary>The out-of-character question, already pulled from the brackets.</summary>
      public string Question { get; init; }

      /// <summary>Who the player stepped out of talking to, or null (not in a conversation with anyone named).</summary>
      public string PartnerName { get; init; }

      /// <summary>What the game actually knows that bears on the question, each a plain line the director may rely on. Empty: the director knows nothing it was given, and says so rather than invent.</summary>
      public IReadOnlyList<string> Known { get; init; } = new List<string>();
   }

   /// <summary>The system prompt for the director voice answering an out-of-character question. Pure.</summary>
   public static class DirectorPrompt
   {
      /// <summary>Builds the instruction the director model reads: who it is, the question, the honesty rules, and what the game gives it to go on.</summary>
      public static string System(DirectorFacts facts)
      {
         facts ??= new DirectorFacts();
         string player = string.IsNullOrWhiteSpace(facts.PlayerName) ? "the player" : facts.PlayerName.Trim();
         string question = string.IsNullOrWhiteSpace(facts.Question) ? "(no question was asked)" : facts.Question.Trim();

         var sb = new StringBuilder();

         sb.AppendLine($"You are the DIRECTOR of this medieval story: its own knowing voice, not a character in it and not {player}'s senses.");
         sb.AppendLine($"{player} has stepped OUT of the scene to ask you, out of character, about the world -- what someone is doing off-screen,");
         sb.AppendLine($"what is afoot, what passed while they were away or asleep. Answer plainly, in the second person about {player} where it fits,");
         sb.AppendLine("in one to three short sentences.");
         if (!string.IsNullOrWhiteSpace(facts.PartnerName))
            sb.AppendLine($"{player} is mid-conversation with {facts.PartnerName.Trim()} and has stepped aside to ask this.");
         sb.AppendLine();

         sb.AppendLine("THE QUESTION:");
         sb.AppendLine(question);
         sb.AppendLine();

         sb.AppendLine("RULES:");
         sb.AppendLine($"- You are omniscient of the world as it stands, not bound to what {player} can see: you MAY speak of the off-screen.");
         sb.AppendLine("- Answer only about what IS. NEVER invent a fact the story has not set -- a scheme, a whereabouts, a deed, a feeling, a");
         sb.AppendLine("  tie between people. If it is not given under WHAT IS KNOWN below and is not already plain, say so: that it is not known,");
         sb.AppendLine("  not seen from here, or cannot be told. A guess dressed as fact is the one thing you must never do.");
         sb.AppendLine("- This is OUT OF CHARACTER: no character speaks, nothing happens because of it, and the scene does not go on.");
         sb.AppendLine($"- You report, you never GRANT: your answer gives {player} no object, ally, opening or advantage; it only tells what is.");
         sb.AppendLine("- Plain prose, a few sentences, no lists, no quotation of speech, no advice on what to do, never end on a question.");
         sb.AppendLine();

         sb.AppendLine("WHAT IS KNOWN (all you have to go on; nothing beyond this is yours to assert):");
         var known = facts.Known?.Where(l => !string.IsNullOrWhiteSpace(l)).ToList() ?? new List<string>();
         if (known.Count == 0)
            sb.AppendLine("- Nothing of this is known to you. Say so plainly rather than invent an answer.");
         else
            foreach (string line in known)
               sb.AppendLine("- " + line.Trim());

         return sb.ToString();
      }
   }
}
