// Code written by Gabriel Mailhot, 29/11/2026.
// Bhelogan (Discord, 29/11/2026): "In Chinese, a whole clause becomes one token, so two sentences about a red cloak share
// nothing. French gets English stemming and stop words." Measured the same day (RecallMatchBenchTests, 28 questions in
// English, French, Chinese and Turkish among decoy talks): the right line came first 9 times in 28 with LongMemoryRecall.Tokens,
// 15 with these keys; Chinese 0 of 4 to 3 of 4. Gabriel (29/11/2026) put it in 2.9.0.
//
// The keys need no game language: a player may write English in a French game. Chinese, Japanese and Korean have no spaces,
// so a run of those characters gives its overlapping two-character pieces (a bigram holding a character that only glues the
// sentence, I, you, of, give, says nothing of the subject and is dropped: without that, "will you marry me" found "pass me
// the bread"). Every other word loses the English, French and Turkish stop words, takes the English stem, then is cut to
// five letters, which joins "chevaux" with "cheval" and "kervanlar" with "kervan" in any language without a dictionary.
//
// If this is wrong: a character recalls nothing for a question in her own words, or recalls an unrelated talk for small talk
// (on the bench, questions nothing answers recalled something 7 times in 18, against 5 before; the two new ones touch the
// subject: "marry me" finds "my wife", "teach me the spear" finds "teach me the longsword").

#region

using System;
using System.Collections.Generic;
using System.Text;

#endregion

namespace CalradiaRemembers.Logic.StoryArchive
{
   /// <summary>The words of a text that a search for earlier words matches on, in any language. Pure.</summary>
   public static class RecallWords
   {
      /// <summary>A word is cut to this many letters: plural and case endings fall away in most languages.</summary>
      public const int KeyLength = 5;

      // French and Turkish words that carry no subject; the English ones are LongMemoryRecall's.
      private static readonly HashSet<string> OtherStopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
         "les", "des", "une", "est", "que", "qui", "pas", "sur", "par", "pour", "dans", "avec", "ton", "tes", "mon", "mes", "son", "ses",
         "nous", "vous", "ils", "elles", "aux", "cette", "été", "avait", "avais", "sont", "fait", "fais", "toujours", "jusque", "bien",
         "bir", "bu", "şu", "için", "ile", "çok", "daha", "hâlâ", "musun", "mısın", "nerede", "oldu", "kadar", "gibi"
      };

      // Characters that glue a Chinese sentence together (I, you, he, she, it, plural, of, done, question marks, is, at, have,
      // and, give, take, by, also, then, all, this, that, not).
      private static readonly HashSet<char> CjkGlue = new HashSet<char>("我你他她它们的了吗呢吧是在有和给把被也就都这那不");

      /// <summary>The keys of <paramref name="text" />, in order, repeats kept (BM25 counts them).</summary>
      public static IEnumerable<string> Keys(string text)
      {
         var keys = new List<string>();
         if (string.IsNullOrWhiteSpace(text)) return keys;

         var run = new StringBuilder();
         var word = new StringBuilder();
         foreach (char c in text + " ")
         {
            if (IsCjk(c))
            {
               AddWord(word, keys);
               run.Append(c);

               continue;
            }

            AddRun(run, keys);
            if (char.IsLetterOrDigit(c)) word.Append(char.ToLowerInvariant(c));
            else AddWord(word, keys);
         }

         return keys;
      }

      private static bool IsCjk(char c) => c >= '぀' && c <= '鿿' || c >= '가' && c <= '힯' || c >= '豈' && c <= '﫿';

      private static void AddRun(StringBuilder run, List<string> keys)
      {
         if (run.Length == 1 && !CjkGlue.Contains(run[0])) keys.Add(run.ToString());
         for (var i = 0; i + 1 < run.Length; i++)
            if (!CjkGlue.Contains(run[i]) && !CjkGlue.Contains(run[i + 1]))
               keys.Add(run.ToString(i, 2));
         run.Clear();
      }

      private static void AddWord(StringBuilder word, List<string> keys)
      {
         string w = word.ToString();
         word.Clear();
         if (w.Length < 3 || LongMemoryRecall.IsStopWord(w) || OtherStopWords.Contains(w)) return;

         string stem = LongMemoryRecall.Stem(w);
         keys.Add(stem.Length > KeyLength ? stem.Substring(0, KeyLength) : stem);
      }
   }
}
