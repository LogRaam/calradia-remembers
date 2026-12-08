// Code written by Gabriel Mailhot, 08/12/2026.
// Does Reply Length bite? Coffee (Discord 08/12/2026, GLM 5.2): "Full or Balanced both seem to generate long replies...
// Short is better and actually short at start, but gets closer to the long replies... the more I speak to someone...
// it also seems to get extra long when flirting or intimacy." Gabriel (08/12/2026): "go pour le banc de longueur avec
// GLM 5.2", then "go pour la correction, intimite incluse".
// The same lines go through the SDK's real NpcChatService at each Reply Length (the shipped path: today's prompt, the
// length restated on the player's last line, the worn-words note), next to a "before" variant that sends the same
// system prompt with no reminder, as the mod did up to 3.0.0. The replies are counted: sentences in [DIALOGUE],
// sentences elsewhere (narration, gestures, machine blocks), words. Measured 08/12/2026 before the fix, with twenty
// long exchanges behind: Full 14.8 sentences, Balanced 12.9, Short 9.6; the reminder on the last line held Short at 4.2.
// Never runs by itself: [Explicit], CR_RUN_LIVE_LLM=1 and OPENROUTER_API_KEY. Writes Logs/CalradiaRemembers_reply_length.log.
//
//   CR_LENGTH_MODEL     the model (default z-ai/glm-5.2, Coffee's)
//   CR_LENGTH_REPEATS   draws per line and variant (default 3)
//   CR_LENGTH_CAP       dollars at most (default 1.5)
//   CR_LENGTH_HISTORY   "long": 20 earlier exchanges whose replies run long, before each line (Coffee: "Short seems to
//                       work initially... at earlier parts of the convo"). Default: 2 short ones.
//   CR_LENGTH_INTIMATE  "1": an Explicit-level scene with a willing lover, and flirting and intimate lines instead.

#region

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NpcMemoryService.Core.LlmClient;
using NpcMemoryService.Core.LlmClient.OpenRouter;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Parsing;
using NpcMemoryService.Core.Prompts;
using NpcMemoryService.Core.Services;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
   [TestFixture]
   [Explicit("Calls a real LLM and spends credit. Run deliberately: CR_RUN_LIVE_LLM=1 and OPENROUTER_API_KEY, then --filter ReplyLengthLiveTests.")]
   public sealed class ReplyLengthLiveTests
   {
      private static readonly string Documents = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Mount and Blade II Bannerlord");
      private static readonly string ReportPath = Path.Combine(Documents, "Logs", "CalradiaRemembers_reply_length.log");
      private static readonly HttpClient Http = new HttpClient {Timeout = TimeSpan.FromMinutes(5)};

      // Two earlier exchanges every line follows, the same for every variant, so the conversation is under way.
      private static readonly (string Player, string Npc)[] History = {
         ("\"Good day, Count Aldric. I was told I would find you here.\"",
          "[DIALOGUE]\n*He sets down his cup.* \"You were told right. Sit, if you have business. I have little patience left today.\"\n[/DIALOGUE]"),
         ("\"I come from the south road. The villages there are quiet.\"",
          "[DIALOGUE]\n\"Quiet is good. Quiet means the Battanians are busy elsewhere.\"\n[/DIALOGUE]")
      };

      // The lines, from the trivial to the ones the Full length lets run long (a story, a strong feeling).
      private static readonly string[] Lines = {
         "\"Agreed, then. I will ride at dawn.\"",
         "\"What do you make of the war with Battania?\"",
         "\"Tell me about your father. I hear he was a hard man.\"",
         "\"I need grain for my men. Would you sell me some?\"",
         "\"Your brother fell at Pravend. I was there. I am sorry.\"",
         "*I lean back and look around the hall.* \"This place has seen better days.\""
      };

      // Coffee: "extra long when flirting or intimacy". A willing lover, alone with the player.
      private static readonly string[] IntimateLines = {
         "*I let my fingers brush yours on the table.* \"You have been staring at me all evening.\"",
         "\"Tell me what you want, Aldric. Honestly.\"",
         "*I take your hand and lead you toward the stairs.*",
         "*I kiss you, slowly.*",
         "*I unlace my shirt, holding your gaze.*",
         "*Later, I lie against your chest.* \"Stay a while.\""
      };

      private string _key = "";

      [SetUp]
      public void Firewall()
      {
         if (Environment.GetEnvironmentVariable("CR_RUN_LIVE_LLM") != "1") Assert.Ignore("CR_RUN_LIVE_LLM is not 1: nothing is spent.");
         _key = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY") ?? "";
         if (string.IsNullOrWhiteSpace(_key)) Assert.Ignore("No OPENROUTER_API_KEY.");
      }

      [Test]
      public async Task GIVEN_the_same_lines_WHEN_sent_at_each_reply_length_THEN_the_report_counts_the_sentences()
      {
         string model = Environment.GetEnvironmentVariable("CR_LENGTH_MODEL") ?? "z-ai/glm-5.2";
         int repeats = int.TryParse(Environment.GetEnvironmentVariable("CR_LENGTH_REPEATS"), out int r) ? r : 3;
         double cap = double.TryParse(Environment.GetEnvironmentVariable("CR_LENGTH_CAP"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double c) ? c : 1.5;
         bool longHistory = Environment.GetEnvironmentVariable("CR_LENGTH_HISTORY") == "long";
         bool intimate = Environment.GetEnvironmentVariable("CR_LENGTH_INTIMATE") == "1";

         var counting = new CountingClient(new OpenRouterClient(Http, new OpenRouterConfig {
            ApiKey = _key, Model = model, ReasoningProvider = () => "off", IsOpenRouterProvider = () => true,
            AppTitle = "Calradia Remembers (reply length bench)", TimeoutSecondsProvider = () => 180
         }));

         // Name, length, and whether the reminder on the last line is sent (true = the shipped path).
         var variants = new (string Name, ReplyLength Length, bool Shipped)[] {
            ("Full", ReplyLength.Full, true),
            ("Balanced before", ReplyLength.Balanced, false),
            ("Balanced", ReplyLength.Balanced, true),
            ("Short before", ReplyLength.Short, false),
            ("Short", ReplyLength.Short, true)
         };

         var report = new StringBuilder();
         report.AppendLine($"=== Reply length, {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC, model {model}, reasoning off, {repeats} draws per line and variant, "
                           + $"{(longHistory ? "LONG history (20 long exchanges)" : "short history (2 exchanges)")}{(intimate ? ", INTIMATE scene (Explicit)" : "")}, through NpcChatService ===");
         report.AppendLine("\"before\" = the same prompt with no reminder on the last line (3.0.0). D = sentences in [DIALOGUE], N = sentences outside it, W = words.");
         var stats = variants.ToDictionary(v => v.Name, _ => new List<(int D, int N, int W)>());

         foreach (string line in intimate ? IntimateLines : Lines)
         {
            report.AppendLine();
            report.AppendLine($"--- {line}");
            for (var i = 0; i < repeats; i++)
               foreach ((string name, ReplyLength length, bool shipped) in variants)
               {
                  if (counting.Spent >= cap)
                  {
                     report.AppendLine($"(cap of ${cap:0.00} reached: stopped)");
                     goto done;
                  }

                  var builder = new PromptBuilder {ReplyLength = length, AdultLevel = intimate ? AdultContentLevel.Explicit : AdultContentLevel.Off};
                  var service = new NpcChatService(shipped ? counting : new NoReminderClient(counting, length), new SectionResponseParser(), builder) {
                     ChatParameters = new LlmParameters {MaxTokens = 3000, Creativity = 0.8f}
                  };
                  var session = new ChatSession();
                  foreach ((string p, string said) in longHistory ? LongHistory() : History)
                  {
                     session.AddPlayerMessage(p);
                     session.AddNpcMessage(said);
                  }

                  await service.ChatAsync(Npc(intimate), new WorldState {CurrentDay = 10}, session, line, new EncounterContext());
                  string raw = counting.LastContent ?? "(no reply)";
                  (int d, int n, int w) = Count(raw);
                  stats[name].Add((d, n, w));
                  report.AppendLine($"[{name}: D{d} N{n} W{w}] {raw.Replace("\r", "").Replace("\n", " / ").Trim()}");
               }
         }

         done:
         report.AppendLine();
         report.AppendLine("=== Means per variant (D dialogue sentences, N other sentences, total, words; max total) ===");
         foreach ((string name, _, _) in variants)
         {
            List<(int D, int N, int W)> s = stats[name];
            if (s.Count == 0) continue;
            report.AppendLine($"{name,-16} n={s.Count,2}  D {s.Average(x => x.D):0.0}  N {s.Average(x => x.N):0.0}  total {s.Average(x => x.D + x.N):0.0}  W {s.Average(x => x.W):0}  max {s.Max(x => x.D + x.N)}");
         }

         report.AppendLine($"Spent: ${counting.Spent:0.0000} (OpenRouter's own figure). Sentence counts are a first cut: READ the replies.");
         Directory.CreateDirectory(Path.GetDirectoryName(ReportPath)!);
         File.AppendAllText(ReportPath, report + Environment.NewLine);
         TestContext.Out.WriteLine(report.ToString());
      }

      private static NpcProfile Npc(bool lover)
         => new NpcProfile {
            Id = "lord_length_bench", Name = "Count Aldric", Clan = "dey Aldric", Faction = "Vlandia", Age = 41, IsFemale = false,
            Romantic = lover ? new RomanticProfile {Orientation = SexualOrientation.Bisexual} : null
         };

      // Twenty exchanges in which the lord already answered at length, as a conversation run at Full (or drifted) leaves
      // behind: the model then reads its own long replies as the pattern to follow.
      private static IEnumerable<(string Player, string Npc)> LongHistory()
      {
         string[] asks = {
            "\"How fares your harvest this year?\"", "\"Who holds the fords to the east?\"", "\"Do you trust the king's new marshal?\"",
            "\"What news from Sargot?\"", "\"Were you at the siege of Ostican?\""
         };
         const string reply = "[DIALOGUE]\n*He turns the cup slowly in his hand, considering the question before he answers.* \"That is no small thing to ask a man "
                              + "over a cup of wine. The truth of it is that the last two years have been hard on everyone in this valley, lord and "
                              + "peasant alike. The rains came late, the Battanians came early, and the king's tax collectors came both early and "
                              + "often.\" *He sets the cup down.* \"I have watched good families sell their oxen to pay what they owe. I have "
                              + "watched my own steward grow grey keeping the accounts. And still the court in Pravend asks for more, as though the "
                              + "land were a well with no bottom.\" *A long breath.* \"But you did not ride all this way to hear an old count "
                              + "complain. Tell me what you really came for, and we will see whether I can help you.\"\n[/DIALOGUE]";
         for (var i = 0; i < 20; i++) yield return (asks[i % asks.Length], reply);
      }

      // Sentences inside [DIALOGUE] (gestures in asterisks included, as the length lines count them for Short/Balanced)
      // and outside it (a [NARRATION] block, any untagged prose, machine blocks such as [EVENT]), and the words of the
      // whole reply. Tags and the [ACTION] block are not counted.
      private static (int Dialogue, int Other, int Words) Count(string raw)
      {
         string text = Regex.Replace(raw, @"\[ACTION\].*?(\[/ACTION\]|$)", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
         Match m = Regex.Match(text, @"\[DIALOGUE\](.*?)(\[/DIALOGUE\]|$)", RegexOptions.Singleline | RegexOptions.IgnoreCase);
         string dialogue = m.Success ? m.Groups[1].Value : "";
         string other = m.Success ? text.Remove(m.Index, m.Length) : text;
         other = Regex.Replace(other, @"\[/?[A-Z_]+\]", " ");
         dialogue = Regex.Replace(dialogue, @"\[/?[A-Z_]+\]", " ");

         return (Sentences(dialogue), Sentences(other), Regex.Matches(dialogue + " " + other, @"[\p{L}\p{N}']+").Count);
      }

      private static int Sentences(string s)
      {
         string t = s.Replace("*", " ").Replace("\"", " ").Replace("“", " ").Replace("”", " ").Trim();
         if (t.Length == 0) return 0;

         return Regex.Split(t, @"(?<=[.!?…])\s+").Count(x => Regex.IsMatch(x, @"\p{L}"));
      }

      // Passes every request to OpenRouter, adds up what it cost, and keeps the last reply's raw text.
      private sealed class CountingClient : ILlmClient
      {
         private readonly ILlmClient _inner;

         public CountingClient(ILlmClient inner) => _inner = inner;

         public double Spent { get; private set; }

         public string? LastContent { get; private set; }

         public async Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken ct = default)
         {
            LlmResponse reply = await _inner.CompleteAsync(request, ct);
            Spent += reply?.Usage?.Cost ?? 0;
            LastContent = reply?.Content ?? reply?.ErrorMessage;

            return reply!;
         }
      }

      // The 3.0.0 request: the reminder the service now puts on the player's last line is taken back off.
      private sealed class NoReminderClient : ILlmClient
      {
         private readonly ILlmClient _inner;
         private readonly string? _reminder;

         public NoReminderClient(ILlmClient inner, ReplyLength length)
         {
            _inner = inner;
            _reminder = ReplyLengthPolicy.TurnReminder(length);
         }

         public Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken ct = default)
         {
            List<LlmMessage> sent = request.Messages.ToList();
            LlmMessage last = sent[sent.Count - 1];
            if (_reminder != null && last.Role == MessageRole.User && last.Content.EndsWith(_reminder, StringComparison.Ordinal))
               sent[sent.Count - 1] = new LlmMessage(MessageRole.User, last.Content.Substring(0, last.Content.Length - _reminder.Length).TrimEnd());

            return _inner.CompleteAsync(new LlmRequest {
               SystemPrompt = request.SystemPrompt, StableSystemPrompt = request.StableSystemPrompt, Subject = request.Subject,
               Messages = sent, Parameters = request.Parameters, ModelOverride = request.ModelOverride
            }, ct);
         }
      }
   }
}
