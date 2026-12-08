// Code written by Gabriel Mailhot, 08/12/2026.
// The DIRECTOR / OOC channel (Wendy, Discord 08/12/2026), increment 1: the prompt the omniscient voice reads when the
// player steps out of the scene and asks a question about the world off-screen ([OOC: ...], recognised by
// DirectorQueryPolicy). Unlike the observation narrator (ObservationPrompt), which is the player's SENSES and answers only
// what they can perceive, the director is the story's knowing voice and may speak of what the player cannot see. The wall
// splits along Gabriel's ruling (feedback_invented_personal_memories, 27/11/2026): it NEVER invents a GAME fact (a party's
// position, a war, kinship, a death, a fief, a real plot, a recorded deed -- the game can contradict those), but it MAY
// colour untracked PRIVATE life (a mood, a habit, an idle evening), which the game does not track and cannot contradict.
// That keeps the channel an honest INVESTIGATION (Wendy: intrigue, research) without refusing its own use case. The grounding
// (WHAT IS KNOWN) is the game facts the caller hands in; with none, the director asserts no game fact and colours the private.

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

      /// <summary>The tail of the conversation so far, oldest first ("Name: words"), so the director answers in keeping with what was said and can tell what has just passed. Empty when there is no talk yet.</summary>
      public IReadOnlyList<string> RecentTalk { get; init; } = new List<string>();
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

         var talk = facts.RecentTalk?.Where(l => !string.IsNullOrWhiteSpace(l)).ToList() ?? new List<string>();
         if (talk.Count > 0)
         {
            sb.AppendLine("THE TALK SO FAR (what has already been said; keep your answer in keeping with it, and you may tell what it shows has just passed):");
            foreach (string line in talk)
               sb.AppendLine(line.Trim());
            sb.AppendLine();
         }

         sb.AppendLine("RULES:");
         sb.AppendLine($"- You are omniscient of the world as it stands, not bound to what {player} can see: you MAY speak of the off-screen.");
         // Gabriel's ruling (feedback_invented_personal_memories, 27/11/2026): the game models politics, war, kin and deeds,
         // NOT private life. Invented private texture enriches characters and contradicts nothing; an invented GAME fact can be
         // contradicted by the game, so it is the one thing forbidden. The wall splits along that line, not a blanket "never invent".
         sb.AppendLine("- Keep faith with GAME FACTS and never invent one. Where a party or a person is, who is at war or allied,");
         sb.AppendLine("  kinship and marriages, deaths, fiefs and titles, the real plots the game is playing out, the battles and deeds");
         sb.AppendLine("  it records: state these only from WHAT IS KNOWN below or what the talk has already made plain. If such a fact");
         sb.AppendLine("  was not given to you, say it is not known or cannot be told from here rather than invent one. A game fact");
         sb.AppendLine("  guessed and dressed as true is the one thing you must never do.");
         sb.AppendLine("- Private life is yours to colour. The game does not track the quiet hours: a mood, a habit, what someone does of");
         sb.AppendLine("  an idle evening, a small off-screen moment. You MAY give such texture when it fits, so long as it contradicts");
         sb.AppendLine("  nothing known and nothing already said, and you keep it consistent with the talk so far. This is where a question");
         sb.AppendLine("  like what someone is doing while the player sleeps is answered: with the ordinary and the private, not a game event.");
         sb.AppendLine("- This is OUT OF CHARACTER: no character speaks, nothing happens because of it, and the scene does not go on.");
         sb.AppendLine($"- You report, you never GRANT: your answer gives {player} no object, ally, opening or advantage; it only tells or colours.");
         sb.AppendLine("- Plain prose, a few sentences, no lists, no quotation of speech, no advice on what to do, never end on a question.");
         sb.AppendLine();

         sb.AppendLine("WHAT IS KNOWN (the game facts you have to go on; beyond these assert no game fact, though you may colour the private):");
         var known = facts.Known?.Where(l => !string.IsNullOrWhiteSpace(l)).ToList() ?? new List<string>();
         if (known.Count == 0)
            sb.AppendLine("- No game facts were handed to you here. Hold to what the talk has made plain, and colour only the private.");
         else
            foreach (string line in known)
               sb.AppendLine("- " + line.Trim());

         return sb.ToString();
      }
   }
}
