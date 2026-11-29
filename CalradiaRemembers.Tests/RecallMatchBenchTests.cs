// Code written by Gabriel Mailhot, 29/11/2026.
// Bhelogan (Discord, 29/11/2026, reading 66e9d82) listed what the word search behind Long Memory and the world facts misses:
// "What of the caravans?" shares nothing with "A caravan was robbed" in WorldFactRelevancePolicy, which does not stem; a
// Chinese clause is one token; French goes through English stemming; and "You swore an oath" / "I will swear it", "Where are
// the horses?" / "Your mount is stabled" share no words at all, which only a meaning search (embeddings) could find. His
// proposal: "add paraphrase and non-English cases next to LongMemoryRecallTests and count whether the right passage comes
// back. That costs no LLM credit." Gabriel (29/11/2026): "go pour l'étape 1", measure before deciding anything.
//
// This bench measures; it decides nothing and ships nothing. It runs the REAL LongMemoryRecall.Find on a small archive per
// language (each case's conversation among decoy conversations, some on the same subject), then ranks the same lines with
// BM25 under candidate tokenizers kept here in the test, so the numbers say what each small fix would win before any
// shipped code changes (29/11/2026: the first variant and the first judge became the shipped ones, the old ones stay to
// compare). If its corpus is wrong (cases that favour one tokenizer, decoys that never compete) the numbers
// flatter a fix or bury a gap, and the embedding decision is taken on sand: read the cases before trusting the totals.

#region

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.StoryArchive;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   [Explicit("A measurement for a design decision (Bhelogan's retrieval ideas), not a rule. Run with --filter RecallMatchBenchTests and read the table.")]
   public sealed class RecallMatchBenchTests
   {
      private const string Her = "comp_ira";

      /// <summary>About one five-line passage of these short lines: does the right passage come back FIRST, not just somewhere.</summary>
      private const int OnePassageBudget = 400;

      private sealed class Case
      {
         public string Id { get; init; }
         public string Lang { get; init; }

         /// <summary>literal = shares a word as written; inflection = shares a word in another form; paraphrase = shares no word.</summary>
         public string Kind { get; init; }

         public string Query { get; init; }
         public string Answer { get; init; }
      }

      // ── The cases ────────────────────────────────────────────────────────────────────────────────────────────────────────

      private static readonly Case[] Cases = {
         // English
         C("en1", "en", "literal", "So, about that longsword lesson?", "You said you would teach me the longsword before winter."),
         C("en2", "en", "literal", "Did the smith at Pravend ever finish the shield?", "The smith at Pravend swears the shield will be ready by the feast."),
         C("en3", "en", "literal", "What became of Ira's brother?", "Ira's brother rode north with the caravan guards and never wrote."),
         C("en4", "en", "inflection", "What of the caravans?", "A caravan was robbed on the road to Sargot, three wagons burned."),
         C("en5", "en", "inflection", "About what you promised me that night...", "I give you my promise: I will stand at your side at Epicrotea."),
         C("en6", "en", "inflection", "You swore an oath to me.", "I will swear it before the gods of my house: your enemies are mine."),
         C("en7", "en", "inflection", "Are you still hunting those raiders?", "We hunted the raiders into the hills and lost them at dusk."),
         C("en8", "en", "paraphrase", "Where are the horses?", "Your mount is stabled behind the inn, fed and brushed."),
         C("en9", "en", "paraphrase", "Is your wife well?", "My spouse is with child again; the midwife says spring."),
         C("en10", "en", "paraphrase", "How much coin do I still owe you?", "You borrowed two hundred denars from me at Ortysia."),
         C("en11", "en", "paraphrase", "Did you ever find out who betrayed us?", "It was the steward who sold our route to the Battanians."),
         C("en12", "en", "paraphrase", "Are you afraid of dying?", "Every night before battle I think of the grave waiting for me."),
         C("en13", "en", "paraphrase", "Speak to me of your father.", "The old man taught me to ride before I could walk."),
         // French
         C("fr1", "fr", "literal", "Et cette leçon d'épée longue ?", "Tu avais dit que tu m'apprendrais l'épée longue avant l'hiver."),
         C("fr2", "fr", "literal", "Le forgeron de Pravend a-t-il fini le bouclier ?", "Le forgeron de Pravend jure que le bouclier sera prêt pour la fête."),
         C("fr3", "fr", "inflection", "Et les caravanes ?", "Une caravane a été pillée sur la route de Sargot."),
         C("fr4", "fr", "inflection", "Tu me l'avais promis.", "Je t'en fais la promesse : je serai à tes côtés à Epicrotea."),
         C("fr5", "fr", "inflection", "Où sont les chevaux ?", "Ton cheval est à l'écurie derrière l'auberge, nourri et brossé."),
         C("fr6", "fr", "inflection", "Tu chasses toujours ces pillards ?", "Nous avons chassé les pillards jusque dans les collines."),
         C("fr7", "fr", "paraphrase", "Ta femme va bien ?", "Mon épouse attend un enfant pour le printemps."),
         // Chinese (no spaces between words)
         C("zh1", "zh", "literal", "那把长剑的事呢？", "你说过冬天之前会教我用长剑。"),
         C("zh2", "zh", "literal", "商队怎么样了？", "一支商队在去萨尔戈特的路上被抢了。"),
         C("zh3", "zh", "literal", "你还在追那些强盗吗？", "我们把强盗赶进了山里，黄昏时跟丢了。"),
         C("zh4", "zh", "paraphrase", "马在哪里？", "你的坐骑拴在客栈后面，已经喂过了。"),
         // Turkish (suffixes glue onto the root)
         C("tr1", "tr", "literal", "Uzun kılıç dersi ne oldu?", "Kıştan önce bana uzun kılıç öğreteceğini söylemiştin."),
         C("tr2", "tr", "inflection", "Kervanlar ne oldu?", "Sargot yolunda bir kervan soyuldu, üç araba yandı."),
         C("tr3", "tr", "inflection", "Haydutları hâlâ kovalıyor musun?", "Haydutları tepelere kadar kovaladık, akşam kaybettik."),
         C("tr4", "tr", "inflection", "Atlar nerede?", "Atın hanın arkasındaki ahırda, yemi verildi.")
      };

      // Two quiet lines on each side of the answer, so the answer sits in the middle of its passage like a real line.
      private static readonly Dictionary<string, string[]> Fillers = new() {
         ["en"] = new[] {"Go on, I am listening.", "It was a long day on the road.", "Pass me the bread, would you.", "The fire is burning low."},
         ["fr"] = new[] {"Continue, je t'écoute.", "La journée a été longue sur la route.", "Passe-moi le pain.", "Le feu baisse."},
         ["zh"] = new[] {"说下去，我在听。", "路上走了一整天。", "把面包递给我。", "火快灭了。"},
         ["tr"] = new[] {"Devam et, dinliyorum.", "Yolda uzun bir gündü.", "Ekmeği uzatır mısın.", "Ateş sönüyor."}
      };

      // Decoy conversations, some on the cases' own subjects (horses, family, war, a caravan of wine), so a match has to win.
      private static readonly Dictionary<string, string[][]> Decoys = new() {
         ["en"] = new[] {
            new[] {"The price of horses at the Lageta market is a scandal.", "Grain costs twice what it did last summer.", "The merchants blame the war, as always.", "I bought salt and a new cloak.", "We should leave before the gates close."},
            new[] {"The ale here tastes of wet straw.", "The bard sang the same song three times.", "A drunk mercenary picked a fight with the cook.", "I lost two denars at dice.", "Let us find a quieter table."},
            new[] {"The Vlandians have crossed the river again.", "Our lord gathers his banners at Pravend.", "They say the king will not pay the levies.", "Every village burns its own fields before the enemy comes.", "Keep your sword sharp."},
            new[] {"My sister married a Khuzait horse lord last year.", "Her husband laughs too loudly at supper.", "She writes that the steppe is cold and wide.", "Our mother cried for a week.", "Family is a heavy blessing."},
            new[] {"The road to Sargot is mud up to the knees.", "We will sleep under the wagons tonight.", "Wolves were heard near the ford.", "Keep the fire small.", "Dawn comes late this time of year."},
            new[] {"The tournament at Ortysia drew every knight in the realm.", "I was unhorsed in the second round.", "The winner took a golden cup and a kiss.", "My ribs still ache.", "Next year I will win."},
            new[] {"A wine caravan reached Epicrotea safely this morning.", "The guards were paid double for the trip.", "Nobody dared touch it.", "The innkeeper bought six barrels.", "Prices will drop now."}
         },
         ["fr"] = new[] {
            new[] {"Le prix des chevaux au marché de Lageta est un scandale.", "Le grain coûte deux fois plus cher que l'été dernier.", "Les marchands accusent la guerre, comme toujours.", "J'ai acheté du sel et un manteau neuf.", "Partons avant la fermeture des portes."},
            new[] {"La bière ici a un goût de paille mouillée.", "Le barde a chanté trois fois la même chanson.", "Un mercenaire ivre a cherché querelle au cuisinier.", "J'ai perdu deux deniers aux dés.", "Trouvons une table plus calme."},
            new[] {"Ma sœur a épousé un seigneur khuzait l'an dernier.", "Son mari rit trop fort au souper.", "Elle écrit que la steppe est froide et vaste.", "Notre mère a pleuré une semaine.", "La famille est une lourde bénédiction."},
            new[] {"Une caravane de vin est arrivée à Epicrotea ce matin.", "Les gardes ont été payés double.", "Personne n'a osé y toucher.", "L'aubergiste a acheté six tonneaux.", "Les prix vont baisser."}
         },
         ["zh"] = new[] {
            new[] {"拉格塔市场的马价太离谱了。", "粮食比去年夏天贵了一倍。", "商人们照例怪罪战争。", "我买了盐和一件新斗篷。", "城门关之前我们得走。"},
            new[] {"这里的麦酒有股湿稻草味。", "吟游诗人把同一首歌唱了三遍。", "一个喝醉的佣兵跟厨子打了起来。", "我掷骰子输了两个第纳尔。", "我们找张安静点的桌子吧。"},
            new[] {"一支运酒的商队今早平安到了埃皮克罗提亚。", "护卫拿了双倍的钱。", "没人敢碰它。", "店主买了六桶。", "价钱要降了。"}
         },
         ["tr"] = new[] {
            new[] {"Lageta pazarında at fiyatları rezalet.", "Tahıl geçen yazın iki katı.", "Tüccarlar her zamanki gibi savaşı suçluyor.", "Tuz ve yeni bir pelerin aldım.", "Kapılar kapanmadan çıkalım."},
            new[] {"Buranın birası ıslak saman tadında.", "Ozan aynı şarkıyı üç kez söyledi.", "Sarhoş bir paralı asker aşçıyla kavga etti.", "Zarda iki dinar kaybettim.", "Daha sakin bir masa bulalım."},
            new[] {"Bir şarap kervanı bu sabah Epicrotea'ya sağ salim vardı.", "Muhafızlara iki kat ödendi.", "Kimse dokunmaya cesaret edemedi.", "Hancı altı fıçı aldı.", "Fiyatlar düşecek."}
         }
      };

      private static Case C(string id, string lang, string kind, string query, string answer) => new() {Id = id, Lang = lang, Kind = kind, Query = query, Answer = answer};

      // ── The candidate tokenizers ─────────────────────────────────────────────────────────────────────────────────────────

      private static readonly HashSet<string> FrenchStops = new(StringComparer.OrdinalIgnoreCase) {
         "les", "des", "une", "est", "que", "qui", "pas", "sur", "par", "pour", "dans", "avec", "ton", "tes", "mon", "mes", "son", "ses",
         "nous", "vous", "ils", "elles", "aux", "cette", "été", "avait", "avais", "sont", "fait", "fais", "toujours", "jusque", "bien"
      };

      private static readonly HashSet<string> TurkishStops = new(StringComparer.OrdinalIgnoreCase) {
         "bir", "bu", "şu", "için", "ile", "çok", "daha", "hâlâ", "musun", "mısın", "nerede", "oldu", "kadar", "gibi"
      };

      private static readonly (string Name, Func<string, string, IEnumerable<string>> Tokens)[] Variants = {
         ("shipped since 29/11: RecallWords.Keys", (text, _) => RecallWords.Keys(text)),
         ("before 29/11: LongMemoryRecall.Tokens", (text, _) => LongMemoryRecall.Tokens(text)),
         ("world facts' words, no stem", (text, _) => WorldFactRelevancePolicy.Tokenize(text)),
         ("per language + CJK bigrams (not shipped)", (text, lang) => PerLanguage(text, lang, 0)),
         ("per language + bigrams + 5-letter prefix (not shipped)", (text, lang) => PerLanguage(text, lang, 5))
      };

      private static bool IsCjk(char c) => c >= '぀' && c <= '鿿' || c >= '가' && c <= '힯' || c >= '豈' && c <= '﫿';

      /// <summary>CJK runs become overlapping two-character pieces; other words follow their language (English keeps today's stem).</summary>
      private static IEnumerable<string> PerLanguage(string text, string lang, int prefix)
      {
         var tokens = new List<string>();
         var run = new StringBuilder();
         var word = new StringBuilder();

         void FlushRun()
         {
            if (run.Length == 1) tokens.Add(run.ToString());
            for (var i = 0; i + 1 < run.Length; i++) tokens.Add(run.ToString(i, 2));
            run.Clear();
         }

         void FlushWord()
         {
            string w = word.ToString().ToLowerInvariant();
            word.Clear();
            if (w.Length < 3) return;

            string t;
            switch (lang)
            {
               case "en":
                  t = LongMemoryRecall.Tokens(w).FirstOrDefault();
                  break;
               case "fr":
                  if (FrenchStops.Contains(w)) return;
                  t = w.Length > 4 && (w.EndsWith("s", StringComparison.Ordinal) || w.EndsWith("x", StringComparison.Ordinal)) ? w.Substring(0, w.Length - 1) : w;
                  break;
               case "tr":
                  if (TurkishStops.Contains(w)) return;
                  t = w;
                  break;
               default:
                  t = w;
                  break;
            }

            if (string.IsNullOrEmpty(t)) return;
            tokens.Add(prefix > 0 && t.Length > prefix ? t.Substring(0, prefix) : t);
         }

         foreach (char c in text + " ")
         {
            if (IsCjk(c))
            {
               FlushWord();
               run.Append(c);
               continue;
            }

            FlushRun();
            if (char.IsLetterOrDigit(c)) word.Append(c);
            else FlushWord();
         }

         return tokens;
      }

      // ── The archive and the ranking ──────────────────────────────────────────────────────────────────────────────────────

      private static List<List<string>> Conversations(string lang)
      {
         string[] f = Fillers[lang];
         var episodes = Cases.Where(c => c.Lang == lang).Select(c => new List<string> {f[0], f[1], c.Answer, f[2], f[3]}).ToList();
         episodes.AddRange(Decoys[lang].Select(d => d.ToList()));

         return episodes;
      }

      private static List<StoryArchiveRecord> Archive(string lang)
      {
         var records = new List<StoryArchiveRecord>();
         List<List<string>> episodes = Conversations(lang);
         for (var e = 0; e < episodes.Count; e++)
            for (var i = 0; i < episodes[e].Count; i++)
               records.Add(new StoryArchiveRecord {
                  Id = $"{lang}{e}_{i}", Kind = StoryArchiveKind.Line, EpisodeId = $"{lang}_ep{e}", Time = 10 + e, Text = episodes[e][i],
                  IsPlayer = i % 2 == 1, SpeakerId = i % 2 == 1 ? "main_hero" : Her, Audience = new List<string> {Her}
               });

         return records;
      }

      private static bool Recalled(Case c, int budget)
         => LongMemoryRecall.Find(new LongMemoryRecallFacts {Records = Archive(c.Lang), CharacterId = Her, Query = c.Query, CurrentEpisodeId = "now", BudgetChars = budget})
                            .SelectMany(p => p.Lines).Any(l => l.Text == c.Answer);

      /// <summary>BM25 of every line of a language's archive against a question (the shipped formula: k1 1.2, b 0.75).</summary>
      private static List<double> Scores(string lang, string question, Func<string, string, IEnumerable<string>> tokens, out List<string> lines)
      {
         lines = Conversations(lang).SelectMany(e => e).ToList();
         List<List<string>> docs = lines.Select(l => tokens(l, lang).ToList()).ToList();
         var query = new HashSet<string>(tokens(question, lang));
         double avg = docs.Average(d => Math.Max(1, d.Count));
         Dictionary<string, int> df = query.ToDictionary(t => t, t => docs.Count(d => d.Contains(t)));

         return docs.Select(d =>
         {
            double s = 0;
            foreach (string t in query)
            {
               int tf = d.Count(x => x == t);
               if (tf == 0) continue;
               double idf = Math.Log(1 + (docs.Count - df[t] + 0.5) / (df[t] + 0.5));
               s += idf * tf * 2.2 / (tf + 1.2 * (0.25 + 0.75 * Math.Max(1, d.Count) / avg));
            }

            return s;
         }).ToList();
      }

      /// <summary>The answer's place among every line of its language's archive by BM25: 1 = first; 0 = it shares nothing with the question.</summary>
      private static (int Rank, int Ties) Rank(Case c, Func<string, string, IEnumerable<string>> tokens)
      {
         List<double> scores = Scores(c.Lang, c.Query, tokens, out List<string> lines);
         int answer = lines.IndexOf(c.Answer);
         double mine = scores[answer];
         if (mine <= 0) return (0, 0);

         List<double> others = scores.Where((_, i) => i != answer).ToList();

         return (1 + others.Count(s => s > mine), others.Count(s => Math.Abs(s - mine) < 1e-9));
      }

      // Questions nothing earlier answers: whatever comes back is noise in the prompt.
      private static readonly (string Lang, string Query)[] Unanswered = {
         ("en", "How are you today, my friend?"), ("en", "Will you marry me?"), ("en", "Teach me to use a spear."), ("en", "Do you like the taste of honey?"),
         ("en", "Your daughter is beautiful."), ("en", "I need to rest before the battle."),
         ("fr", "Comment vas-tu aujourd'hui ?"), ("fr", "Veux-tu m'épouser ?"), ("fr", "Apprends-moi à manier la lance."), ("fr", "Aimes-tu le miel ?"),
         ("zh", "你今天好吗？"), ("zh", "你愿意嫁给我吗？"), ("zh", "教我用长矛。"), ("zh", "你喜欢蜂蜜吗？"),
         ("tr", "Bugün nasılsın?"), ("tr", "Benimle evlenir misin?"), ("tr", "Bana mızrak kullanmayı öğret."), ("tr", "Bal sever misin?")
      };

      // STAKE: a looser match finds more right passages but may also pull an unrelated one into every prompt; Long Memory shows
      // whatever scores above zero, so a question nothing answers should bring back nothing.
      [Test]
      public void GIVEN_questions_nothing_earlier_answers_WHEN_each_tokenizer_searches_THEN_the_table_shows_what_comes_back_anyway()
      {
         var sb = new StringBuilder();
         sb.AppendLine($"{"lang",-5}{"question",-40}" + string.Join("", Variants.Select((_, i) => $"V{i + 1,-4}")) + "  best line under the last variant");
         var counts = new int[Variants.Length];
         foreach ((string lang, string query) in Unanswered)
         {
            var cells = new List<string>();
            string best = "";
            for (var i = 0; i < Variants.Length; i++)
            {
               List<double> s = Scores(lang, query, Variants[i].Tokens, out List<string> lines);
               bool any = s.Any(x => x > 0);
               if (any) counts[i]++;
               cells.Add(any ? "hit" : "-");
               if (i == Variants.Length - 1 && any) best = lines[s.IndexOf(s.Max())];
            }

            sb.AppendLine($"{lang,-5}{query,-40}" + string.Join("", cells.Select(x => $"{x,-5}")) + "  " + best);
         }

         sb.AppendLine($"{"recalls something",-45}" + string.Join("", counts.Select(x => $"{x,-5}")) + $"  (of {Unanswered.Length})");
         for (var i = 0; i < Variants.Length; i++) sb.AppendLine($"V{i + 1} = {Variants[i].Name}");
         TestContext.Out.WriteLine(sb.ToString());

         counts.Length.Should().Be(Variants.Length);
      }

      // ── World facts: does the right news count as relevant, and does unrelated talk raise none ─────────────────────────────

      // The world's news as the store words it (English, whatever the game's language).
      private static readonly string[] News = {
         "A caravan bound for Sargot was robbed by forest bandits, and three wagons burned.",
         "A great fire has gutted the granaries of Pravend, and bread grows dear across the land.",
         "A great host gathers at the border, and men whisper of war to come.",
         "Vlandia has declared war on the Western Empire.",
         "Lord Derthert's army besieged Ortysia and took it after nine days.",
         "The Battanians raided the village of Car Banseth and drove off its cattle.",
         "Queen Rhagaea wed her daughter to a Khuzait noble.",
         "Plague has broken out in Epicrotea, and the gates are shut.",
         "A tournament at Lageta was won by a young Sturgian knight.",
         "The king of Sturgia was taken prisoner in battle near Revyl.",
         "Peace was sealed between the Aserai and the Khuzaits after a long war.",
         "Horse thieves struck the herds of Makeb in the night.",
         "A famine grips the villages around Charas, and children go hungry.",
         "Mercenaries deserted Lord Unqid's army before the battle."
      };

      // Questions and the news that answers them (-1: no news answers it).
      private static readonly (string Query, int Answer)[] NewsQuestions = {
         ("What of the caravans?", 0), ("Any news of the fighting at Ortysia?", 4), ("Is it true the king was captured?", 9),
         ("Who raids the villages these days?", 5), ("Has anyone stolen horses lately?", 11), ("Is there sickness in Epicrotea?", 7),
         ("Who won the tournament?", 8), ("Is bread expensive these days?", 1), ("Did the mercenaries desert?", 13), ("Is war coming?", 2),
         ("Et les caravanes ?", 0), ("Qui a gagné le tournoi ?", 8),
         ("How are you today, my friend?", -1), ("Will you marry me?", -1), ("Let me see your sword.", -1), ("I bought a new horse at the market.", -1),
         ("The weather is cold this morning.", -1), ("Do you want to train with me?", -1), ("Your daughter is beautiful.", -1),
         ("Shall we drink to peace?", -1), ("I need to rest before the battle.", -1), ("Do you like wine?", -1), ("Tell me about your childhood.", -1),
         ("I have had a long day on the road.", -1)
      };

      /// <summary>
      ///   WorldFactRelevancePolicy's own weights (a word of 6+ letters 20, shorter 10, relevant at 20) over another tokenizer's
      ///   keys; a word's weight follows its length as the player wrote it, so a five-letter cut does not make every word short.
      /// </summary>
      private static int FactScore(string summary, string question, Func<string, IEnumerable<string>> tokens)
      {
         var summaryKeys = new HashSet<string>(tokens(summary));
         var weights = new Dictionary<string, int>();
         foreach (string word in System.Text.RegularExpressions.Regex.Split(question, @"[^\p{L}]+"))
            foreach (string key in tokens(word))
               weights[key] = Math.Max(weights.TryGetValue(key, out int w) ? w : 0,
                                       word.Length >= WorldFactRelevancePolicy.LongKeywordLength ? WorldFactRelevancePolicy.LongKeywordWeight : WorldFactRelevancePolicy.ShortKeywordWeight);

         return weights.Where(kv => summaryKeys.Contains(kv.Key)).Sum(kv => kv.Value);
      }

      // STAKE: the relevant-facts block is in every player's full prompt; a looser match that finds the caravan for "caravans"
      // must not also hand a character unrelated news for small talk, or characters start reciting the news at every greeting.
      [Test]
      public void GIVEN_world_news_and_questions_WHEN_each_tokenizer_judges_relevance_THEN_the_table_shows_hits_and_false_alarms()
      {
         (string Name, Func<string, IEnumerable<string>> Tokens)[] judges = {
            ("shipped since 29/11: WorldFactRelevancePolicy, by stem", null),
            ("before 29/11: whole words", t => WorldFactRelevancePolicy.Tokenize(t)),
            ("RecallWords.Keys, 5-letter prefix (not shipped: one more false alarm)", t => RecallWords.Keys(t))
         };

         var sb = new StringBuilder();
         sb.AppendLine($"{"question",-40}{"answer",-8}" + string.Join("", judges.Select((_, i) => $"J{i + 1,-24}")));
         var hits = new int[judges.Length];
         var alarms = new int[judges.Length];
         foreach ((string q, int answer) in NewsQuestions)
         {
            var cells = new List<string>();
            for (var j = 0; j < judges.Length; j++)
            {
               List<int> relevant = News.Select((n, i) => (i, s: judges[j].Tokens == null
                                                                ? WorldFactRelevancePolicy.Evaluate(new string[0], n, new string[0], WorldFactRelevancePolicy.Tokenize(q)).Score
                                                                : FactScore(n, q, judges[j].Tokens)))
                                        .Where(x => x.s >= WorldFactRelevancePolicy.RelevanceThreshold).OrderByDescending(x => x.s).Select(x => x.i).ToList();
               if (answer >= 0 && relevant.Count > 0 && relevant[0] == answer) hits[j]++;
               int wrong = relevant.Count(i => i != answer);
               alarms[j] += wrong;
               cells.Add(relevant.Count == 0 ? "-" : string.Join(",", relevant) + (wrong > 0 ? " (!)" : ""));
            }

            sb.AppendLine($"{q,-40}{(answer < 0 ? "none" : answer.ToString(CultureInfo.InvariantCulture)),-8}" + string.Join("", cells.Select(c => $"{c,-25}")));
         }

         int answerable = NewsQuestions.Count(x => x.Answer >= 0);
         sb.AppendLine();
         sb.AppendLine($"{"right news first",-48}" + string.Join("", hits.Select(h => $"{h + "/" + answerable,-25}")));
         sb.AppendLine($"{"news raised that answers nothing (!)",-48}" + string.Join("", alarms.Select(a => $"{a,-25}")));
         for (var j = 0; j < judges.Length; j++) sb.AppendLine($"J{j + 1} = {judges[j].Name}");
         TestContext.Out.WriteLine(sb.ToString());

         hits[1].Should().BeGreaterThan(0, "the old rule finds the literal questions (tournament, Epicrotea), or the bench measures nothing");
      }

      // STAKE: the decision on embeddings (a new MCM role, a vector cache, one more call a turn) is taken from these numbers; the
      // literal cases share a word with their answer, so if today's recall cannot find them the bench is broken, not the recall.
      [Test]
      public void GIVEN_questions_in_four_languages_WHEN_each_tokenizer_ranks_the_archive_THEN_the_table_shows_what_each_finds()
      {
         var sb = new StringBuilder();
         string[] heads = {"Find@4000", "Find@400"};
         sb.AppendLine($"{"case",-6}{"lang",-5}{"kind",-11}{heads[0],-10}{heads[1],-9}" + string.Join("", Variants.Select((v, i) => $"V{i + 1,-7}")) + "world fact");

         var rows = new List<(Case C, bool Wide, bool Narrow, (int Rank, int Ties)[] Ranks, bool Fact)>();
         foreach (Case c in Cases)
         {
            (int, int)[] ranks = Variants.Select(v => Rank(c, v.Tokens)).ToArray();
            bool fact = WorldFactRelevancePolicy.Evaluate(new string[0], c.Answer, new string[0], WorldFactRelevancePolicy.Tokenize(c.Query)).IsRelevant;
            rows.Add((c, Recalled(c, LongMemoryRecall.DefaultBudgetChars), Recalled(c, OnePassageBudget), ranks, fact));
         }

         string Cell((int Rank, int Ties) r) => r.Rank == 0 ? "-" : r.Ties > 0 ? $"{r.Rank}={r.Ties}" : r.Rank.ToString(CultureInfo.InvariantCulture);

         foreach (var r in rows)
            sb.AppendLine($"{r.C.Id,-6}{r.C.Lang,-5}{r.C.Kind,-11}{(r.Wide ? "yes" : "no"),-10}{(r.Narrow ? "yes" : "no"),-9}" +
                          string.Join("", r.Ranks.Select(x => $"{Cell(x),-8}")) + (r.Fact ? "relevant" : "no"));

         sb.AppendLine();
         sb.AppendLine("Rank: the answer's place among all lines of its language (\"-\" = shares nothing with the question; \"2=1\" = second, tied with one).");
         for (var i = 0; i < Variants.Length; i++) sb.AppendLine($"V{i + 1} = {Variants[i].Name}");
         sb.AppendLine();
         sb.AppendLine($"{"group",-22}{"n",-4}{"Find@4000",-11}{"Find@400",-10}" + string.Join("", Variants.Select((_, i) => $"V{i + 1} top1  ")) + "world fact");

         void Total(string name, Func<Case, bool> pick)
         {
            var g = rows.Where(r => pick(r.C)).ToList();
            if (g.Count == 0) return;
            sb.AppendLine($"{name,-22}{g.Count,-4}{g.Count(r => r.Wide),-11}{g.Count(r => r.Narrow),-10}" +
                          string.Join("", Enumerable.Range(0, Variants.Length).Select(i => $"{g.Count(r => r.Ranks[i].Rank == 1 && r.Ranks[i].Ties == 0),-9}")) + g.Count(r => r.Fact));
         }

         Total("all", _ => true);
         foreach (string kind in new[] {"literal", "inflection", "paraphrase"}) Total(kind, c => c.Kind == kind);
         foreach (string lang in new[] {"en", "fr", "zh", "tr"}) Total("lang " + lang, c => c.Lang == lang);

         TestContext.Out.WriteLine(sb.ToString());

         rows.Where(r => r.C.Kind == "literal" && r.C.Lang == "en").Should().OnlyContain(r => r.Wide, "an English line sharing words with the question must come back today, or the bench measures nothing");
      }
   }
}
