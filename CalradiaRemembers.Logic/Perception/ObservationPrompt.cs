// Code written by Gabriel Mailhot, 06/12/2026.
// WHY: the observation mode (Gabriel 06/12/2026): "la possibilite de 'regarder' ou 'd'agir' sans que le NPC reponde...
// +j'observe Bob, est-ce qu'il semble nerveux?+ la reponse du LLM ne devrait pas etre un beat de la conversation". A
// perception narrator answers it: the player's senses, never a character, never a turn of the scene. It reads the scene
// sheet drawn when the conversation opened ("un objet ne compte pas": a story fact, no modifier) and the player's skills
// ("les competences aident"). The eye's depth decides what the narrator is GIVEN, not only what it is told to do with it:
// a hidden object the player cannot notice, or a mood a clumsy reader cannot read, never reaches the prompt, so it
// cannot leak. NPCs never lie, and neither do the senses: vague is allowed, false is not.

#region

using System.Collections.Generic;
using System.Linq;
using System.Text;

#endregion

namespace CalradiaRemembers.Logic.Perception
{
   /// <summary>Someone in the scene the player may watch.</summary>
   public sealed class ObservedPerson
   {
      /// <summary>The name as the scene uses it.</summary>
      public string Name { get; init; }

      /// <summary>The Calculating trait (-2 to 2): above 0, the feelings are better hidden.</summary>
      public int Calculating { get; init; }

      /// <summary>The mood of the day in plain words ("grim", "short-tempered"), or null on an ordinary day.</summary>
      public string Mood { get; init; }

      /// <summary>What the character truly lets show right now (the dramaturge's reading), or null when nothing is kept.</summary>
      public string Shows { get; init; }
   }

   /// <summary>What the game knows when the player observes.</summary>
   public sealed class ObservationFacts
   {
      /// <summary>The player's observation, without its plus signs.</summary>
      public string Question { get; init; }

      /// <summary>The player character's name.</summary>
      public string PlayerName { get; init; }

      /// <summary>The scene sheet drawn when the conversation opened, or null.</summary>
      public SceneSheet Sheet { get; init; }

      /// <summary>
      ///   What a tale's scene shows anyone at this point (its setting, what was already found, who is with the player), or
      ///   null outside a tale. When set it stands in place of the sheet: a tale's place is the tale's own.
      /// </summary>
      public IReadOnlyList<string> TaleScene { get; init; }

      /// <summary>The player's Scouting skill.</summary>
      public int PlayerScouting { get; init; }

      /// <summary>The player's Charm skill.</summary>
      public int PlayerCharm { get; init; }

      /// <summary>The player's Roguery skill.</summary>
      public int PlayerRoguery { get; init; }

      /// <summary>True at night.</summary>
      public bool IsNight { get; init; }

      /// <summary>True when the player is held prisoner (he can look, not walk about).</summary>
      public bool PlayerIsCaptive { get; init; }

      /// <summary>The people in the scene.</summary>
      public IReadOnlyList<ObservedPerson> People { get; init; } = new List<ObservedPerson>();

      /// <summary>The last lines of the conversation, oldest first ("Name: words").</summary>
      public IReadOnlyList<string> RecentLines { get; init; } = new List<string>();
   }

   /// <summary>The perception narrator's prompt. Pure.</summary>
   public static class ObservationPrompt
   {
      /// <summary>TUNE: how many of the last lines of the conversation the narrator reads.</summary>
      public const int RecentLineCount = 8;

      /// <summary>The system prompt: who the narrator is, what the player can perceive, and the rules.</summary>
      public static string System(ObservationFacts facts)
      {
         facts ??= new ObservationFacts();
         string player = string.IsNullOrWhiteSpace(facts.PlayerName) ? "the player" : facts.PlayerName.Trim();
         var sb = new StringBuilder();

         sb.AppendLine($"You are {player}'s senses in a scene of a medieval world. You are not a character and you take no turn in the scene.");
         sb.AppendLine($"{player} looks, listens or takes something in without a word. Tell {player}, in the second person and the present tense, what they perceive, in one to three short sentences.");
         sb.AppendLine();
         sb.AppendLine("RULES:");
         sb.AppendLine("- Describe only what the senses take in. Nobody speaks, moves, notices the look or answers it: the scene does not go on.");
         sb.AppendLine("- Things: only those listed below are there to be found. Anything else of use asked for is not there, or not seen.");
         sb.AppendLine("- People: read them only as deeply as allowed below. Where it says a feeling cannot be told, say it is hard to tell.");
         sb.AppendLine("- Never contradict what was said or done in the conversation. Vague is allowed; false never is.");
         // Wendy (Discord, 08/12/2026): left the tavern mid-talk; the look still described the tavern.
         sb.AppendLine("- If the talk has moved to another place since it opened (outside, another room, the road), the senses are of "
                       + "WHERE IT IS NOW; the things listed below stayed at the opening place, so do not set the scene back there.");
         // whiskeypatt (Discord 07/12/2026): "+I glance at his angry expression+". A model tends to echo what a question takes
         // for granted; the player would then read an anger the character does not feel. Gabriel: "oui".
         sb.AppendLine($"- {player}'s line may take for granted what it expects to see (an angry face, a knife under a cloak). That is a guess, "
                       + "never a fact: confirm it only if what is listed below says so; otherwise describe what is really there, or say it is hard to tell.");
         // Gabriel 08/12/2026, on whiskeypatt setting his own scene: honour the player's COLOUR (the mood, not the facts).
         // A thing of use, a person, or a way out stays only what is listed (the deny-in-fiction rules above hold); but
         // incidental atmosphere the player brings and that contradicts nothing may be taken as true -- never a meta note.
         sb.AppendLine($"- Incidental colour {player}'s own line brings, that contradicts nothing listed -- the chill of the hall, a smell, the "
                       + "cast of the light, the hush or din of the place -- you may take as true and weave in. It never conjures a thing of use, "
                       + "a person, or a way out; those are only what is listed.");
         sb.AppendLine("- Plain prose only: no quotation of speech, no tags, no lists, no advice on what to do.");
         sb.AppendLine($"- Never ask {player} what they do next, and never end on a question.");
         // Gabriel 07/12/2026: "une observation ne devrait pas permettre d'actions". Measured the same day (3 models, 3 deeds,
         // 3 tries each): told only to look, the narrator still slipped the dagger into the boot and opened the chest, inventing
         // what it held. Gabriel then: the deed as "une projection de son intention que se fait le joueur dans sa tete". Measured
         // (GLM 4.6, DeepSeek V4.1 Flash): pictured, no deed was told as done; but the narrator invented a door the scene did
         // not hold and decided whether the lord was watching, which the character, played by another call, never hears of.
         // The last two sentences stopped both. An interpreter call classifying the deed first added nothing measurable.
         sb.AppendLine($"- {player} stays where they stand and touches nothing. A line worded as a deed (taking, opening, walking over, touching, "
                       + $"saying) is only what {player} pictures doing, not what they do: say in a few words that they picture it, then "
                       + "tell what the senses take in that bears on it, drawn only from what is listed below (who is here, how far things "
                       + "are, the light). Never tell it as done, never say whether it would work, and never call it risky or safe. "
                       + "Something the line names that is not listed below is not seen from here: say so plainly. Where anyone is looking "
                       + $"is not given: never say whether they watch {player} or the thing pictured. A plain look is answered as a look.");
         bool tale = facts.TaleScene != null && facts.TaleScene.Count > 0;
         // Gabriel 07/12/2026 (3.0.1): observations in a tale's scene too. The tale's findings are its progress, turned up by
         // the player's actions through the tale's own narrator; a look never hands one over.
         if (tale)
            sb.AppendLine("- This scene belongs to a tale: what is listed below is all there is to see now. Something looked for and not listed "
                          + "does not show; turning things up takes searching, and this is only a look. Never reveal or invent a find.");
         if (facts.PlayerIsCaptive) sb.AppendLine($"- {player} is held prisoner: they can look about, not walk over to anything.");
         if (facts.IsNight) sb.AppendLine("- It is night: shapes and colours are poor at any distance.");
         sb.AppendLine();

         sb.AppendLine($"WHAT {player.ToUpperInvariant()} CAN SEE OF THE PLACE:");
         if (tale)
            foreach (string line in facts.TaleScene.Where(l => !string.IsNullOrWhiteSpace(l)))
               sb.AppendLine("- " + line.Trim());
         else
         {
            PerceptionDepth eye = PerceptionPolicy.Noticing(new NoticingFacts {PlayerScouting = facts.PlayerScouting, IsNight = facts.IsNight});
            IReadOnlyList<SceneSheetEntry> seen = PerceptionPolicy.Noticed(facts.Sheet, eye);
            if (seen.Count == 0) sb.AppendLine("- nothing of use stands out.");
            foreach (SceneSheetEntry e in seen)
               sb.AppendLine("- " + e.Spec.Words + ", " + SceneSheetText.DistanceWords(e.Distance) + (e.Spec.Hidden ? " (half hidden; noticed only because the eye is good)" : ""));
         }
         sb.AppendLine();

         if (facts.People.Count > 0)
         {
            sb.AppendLine("THE PEOPLE, AND HOW DEEPLY THEY CAN BE READ:");
            foreach (ObservedPerson p in facts.People.Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name)))
               sb.AppendLine("- " + PersonLine(p, facts));
            sb.AppendLine();
         }

         IEnumerable<string> lines = (facts.RecentLines ?? new List<string>()).Where(l => !string.IsNullOrWhiteSpace(l));
         List<string> recent = lines.Skip(global::System.Math.Max(0, lines.Count() - RecentLineCount)).ToList();
         if (recent.Count > 0)
         {
            sb.AppendLine("THE LAST WORDS OF THE CONVERSATION (for what is going on; never quote them):");
            foreach (string l in recent) sb.AppendLine(l.Trim());
         }

         return sb.ToString().TrimEnd();
      }

      /// <summary>
      ///   The user message: the observation itself, framed as a look from where the player stands (07/12/2026: worded "observes",
      ///   a line such as "I take the dagger" still read as a deed to narrate).
      /// </summary>
      public static string User(ObservationFacts facts)
         => "(" + (facts?.PlayerName ?? "The player") + " only looks, from where they stand) " + (facts?.Question ?? "").Trim();

      /// <summary>The line about one person, cut to what this reader can see.</summary>
      public static string PersonLine(ObservedPerson person, ObservationFacts facts)
      {
         PerceptionDepth depth = PerceptionPolicy.ReadingPeople(new PeopleReadingFacts {
            PlayerCharm = facts?.PlayerCharm ?? 0, PlayerRoguery = facts?.PlayerRoguery ?? 0, TargetCalculating = person?.Calculating ?? 0
         });
         string name = person?.Name?.Trim() ?? "someone";

         switch (depth)
         {
            case PerceptionDepth.Keen:
               string keen = name + ": the small tells can be read.";
               if (!string.IsNullOrWhiteSpace(person?.Mood)) keen += " Their mood today: " + person.Mood.Trim() + ".";
               if (!string.IsNullOrWhiteSpace(person?.Shows)) keen += " What they let show: " + person.Shows.Trim();
               return string.IsNullOrWhiteSpace(person?.Mood) && string.IsNullOrWhiteSpace(person?.Shows) ? keen + " Nothing unusual shows." : keen;
            case PerceptionDepth.Fair:
               return name + ": only the plain mood can be read" + (string.IsNullOrWhiteSpace(person?.Mood) ? "; nothing unusual shows." : ": " + person.Mood.Trim() + ".");
            default:
               return name + ": what they feel cannot be told; only what anyone would see.";
         }
      }
   }
}
