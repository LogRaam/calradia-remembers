// Code written by Gabriel Mailhot, 28/11/2026.
// The greetings a character opens a conversation with, on the game's own dialogue screen and as the first line of the
// chat. A Russian player (dds.txt, 28/11/2026, 2.8.21, game in Russian): characters greeted him in English while
// everything else spoke Russian. These lines were fixed English in LlmDialogFlow, with no translation id and outside
// MCM "Reply Language". Gabriel (28/11/2026): "mets les correctifs dds.txt dans la 2.9.0". Each line now carries an id
// the game's language files can translate (Tagged), and the English template is generated from this list
// (GreetingStringsTests), so a new line can never be left out of it.
//
// The pools moved here unchanged except for their em dashes (the project writes none). Which line is picked, and the
// rank filter on the lines that offer service (GreetingDeferencePolicy), still read the ENGLISH text: only the line
// shown is translated, at the last moment.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Logic.Hashing;

#endregion

namespace CalradiaRemembers.Logic
{
   /// <summary>The register of a greeting, from the character's personal regard (and a live vendetta).</summary>
   public enum GreetingMood
   {
      /// <summary>A friend's greeting.</summary>
      Warm,

      /// <summary>An ordinary greeting.</summary>
      Neutral,

      /// <summary>A hostile or impatient greeting.</summary>
      Cold
   }

   /// <summary>The character's pronounced traits, as the game scores them (negative, zero or positive).</summary>
   public sealed class GreetingTraits
   {
      /// <summary>Calculating trait.</summary>
      public int Calculating { get; init; }

      /// <summary>Honor trait.</summary>
      public int Honor { get; init; }

      /// <summary>Mercy trait.</summary>
      public int Mercy { get; init; }

      /// <summary>Valor trait.</summary>
      public int Valor { get; init; }

      /// <summary>Generosity trait.</summary>
      public int Generosity { get; init; }
   }

   /// <summary>Every greeting line, by mood and trait, and the translation id each one carries. Pure.</summary>
   public static class GreetingLines
   {
      /// <summary>The warm default, also the game's own dialogue line for a warm greeting.</summary>
      public const string WarmDefault = "Ah, it is good to see you. Come, what weighs on your mind?";

      /// <summary>The neutral default, also the game's own dialogue line for a neutral greeting.</summary>
      public const string NeutralDefault = "Yes? What is it you wished to discuss?";

      /// <summary>The cold default, also the game's own dialogue line for a cold greeting.</summary>
      public const string ColdDefault = "You. State your business, and be brief about it.";

      private const string IdPrefix = "CR_GREET_";

      private static readonly string[] Warm = {
         WarmDefault,
         "There you are. I had hoped you would pass this way. Speak freely.",
         "Well met, my friend. Tell me what brings you.",
         "You are a welcome sight. What would you have of me?",
         "Good, it is you. I always have a moment for you. What is it?",
         "It gladdens me to see your face. Sit. What shall we speak of?",
         GreetingDeferencePolicy.HonorMeWithYourCompany,
         "Ha! The very person I would have wished to see. Go on, then.",
         "Come, come, no need to stand on ceremony with me. What is it?",
         "Always a pleasure. Tell me, what brings you to my side today?",
         GreetingDeferencePolicy.WhateverYouNeed,
         GreetingDeferencePolicy.TellMeHowICanHelp,
         GreetingDeferencePolicy.FamiliarFaceWhatCanIDo,
         "Welcome, welcome. My door is open to you. What is it you seek?"
      };

      private static readonly string[] Cold = {
         ColdDefault,
         "What do you want? I have little patience to spare.",
         "Make it quick. I did not ask for your company.",
         "Speak, and do not waste my time.",
         "What now? Say it and be done.",
         "I did not expect you, and I cannot say I am pleased. What is it?",
         "You again. Say what you came to say.",
         "Be brief. I have better things to do than entertain you.",
         "What could you possibly want from me? Out with it.",
         "I will hear you, but spare me the pleasantries.",
         "Whatever it is, say it plainly and then leave me be.",
         "You have some nerve, coming to me. Speak, then.",
         "I have neither time nor goodwill for you. Make this matter.",
         "So. You dare show your face. What is it you want?"
      };

      private static readonly string[] Neutral = {
         NeutralDefault,
         "You have my ear. Speak.",
         "What brings you to me?",
         "Say your piece, then.",
         "I am listening. What is it?",
         "Well? What would you have of me?",
         "Go on, I have a moment. What is it?",
         "Speak your mind. I will hear it.",
         "You wished to see me? Here I am.",
         GreetingDeferencePolicy.WhatCanIDoForYou,
         "Out with it, then. What do you need?",
         GreetingDeferencePolicy.AtYourDisposal,
         "State your business and I will give you my answer.",
         "You have my attention. Use it well."
      };

      /// <summary>The default line of a mood: the game's own dialogue line, and the fallback when no pool can be read.</summary>
      public static string Default(GreetingMood mood) => mood switch {
         GreetingMood.Warm => WarmDefault,
         GreetingMood.Cold => ColdDefault,
         _ => NeutralDefault
      };

      /// <summary>The relation-keyed pool of a mood: the variety that does not depend on traits.</summary>
      public static IReadOnlyList<string> Base(GreetingMood mood) => mood switch {
         GreetingMood.Warm => Warm,
         GreetingMood.Cold => Cold,
         _ => Neutral
      };

      /// <summary>
      ///   The lines a character's pronounced traits add in this mood: a calculating lord and a generous one open differently
      ///   even at the same regard. Cold keeps only the traits that read plausibly cold.
      /// </summary>
      public static List<string> ForTraits(GreetingMood mood, GreetingTraits t)
      {
         var lines = new List<string>();
         if (t == null) return lines;

         if (mood == GreetingMood.Cold)
         {
            if (t.Calculating > 0) lines.Add("You want something; everyone does. Name it, and we shall see.");
            if (t.Calculating > 0) lines.Add("Whatever you want, it will cost you. Speak.");
            if (t.Mercy < 0) lines.Add("What is it? Make it worth the interruption.");
            if (t.Mercy < 0) lines.Add("Quickly. My patience is a short road, and you are testing it.");
            if (t.Valor > 0) lines.Add("Speak up. I have no use for hesitation.");
            if (t.Honor < 0) lines.Add("Hah. And what scheme brings you to me this time?");

            return lines;
         }

         // Warm and Neutral share a calmer register.
         if (t.Calculating > 0) lines.Add("Yes? I trust you have not come to waste either of our time. What is it?");
         if (t.Calculating > 0) lines.Add("Let us be efficient about this. What is it you want?");
         if (t.Honor > 0) lines.Add("Speak plainly with me, and you will have a plain answer.");
         if (t.Honor > 0) lines.Add("I will deal with you straight, as I always have. What is it?");
         if (t.Generosity > 0) lines.Add("Come now, what is it you need? I will hear you out.");
         if (t.Generosity > 0) lines.Add(GreetingDeferencePolicy.WhateverICanSpare);
         if (t.Valor > 0) lines.Add("Out with it, then. I respect one who comes straight to the point.");
         if (t.Mercy > 0) lines.Add("You look as though something weighs on you. Tell me of it.");
         if (t.Calculating < 0) lines.Add("Ha, no need for cleverness here. Just tell me what you need.");

         return lines;
      }

      /// <summary>Every greeting that can be shown, each once, in a stable order (the translators' template reads it).</summary>
      public static IReadOnlyList<string> All()
      {
         var high = new GreetingTraits {Calculating = 2, Honor = 2, Mercy = 2, Valor = 2, Generosity = 2};
         var low = new GreetingTraits {Calculating = -2, Honor = -2, Mercy = -2, Valor = -2, Generosity = -2};
         var all = new List<string>();
         foreach (GreetingMood mood in new[] {GreetingMood.Warm, GreetingMood.Neutral, GreetingMood.Cold})
         {
            all.AddRange(Base(mood));
            all.AddRange(ForTraits(mood, high));
            all.AddRange(ForTraits(mood, low));
         }

         return all.Distinct().ToList();
      }

      /// <summary>
      ///   The translation id of a line, from its English text: a line whose English is reworded gets a new id, so a
      ///   translation of the old words is never shown for the new ones.
      /// </summary>
      public static string Id(string english) => IdPrefix + StableHash.Of(english ?? "").ToString("x8");

      /// <summary>The line as the game's TextObject reads it: its id, then its English as the fallback.</summary>
      public static string Tagged(string english) => "{=" + Id(english) + "}" + (english ?? "");
   }
}
