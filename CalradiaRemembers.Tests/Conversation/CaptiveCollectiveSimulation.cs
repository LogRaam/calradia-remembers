// Code written by Gabriel Mailhot, 01/12/2026.
// Offline prose bench for the COLLECTIVE captive scene (voiced secondary aggressors + the continuity registry),
// the captive counterpart to GroupConversationSimulation. The in-game cr.rp_bench needs a loaded campaign and its
// AskDirectorBeat path does not exercise the voiced-aggressor feature, so this drives the scene outside the game to
// READ the prose a given model writes. It uses the REAL Logic (CaptiveSceneDirector, VoicedCaptiveAggressorPolicy,
// CaptiveSceneContinuityPolicy) and the REAL SDK PromptBuilder; only the profiles and witnesses are hand-built
// (like the group sim), because a net10 test cannot call the net472 mod builders (BuildBanditCaptor /
// BuildAggressorWitnessProfile). So it reads prose quality and the feature's logic, NOT the exact game pipeline.
//
// Scenario (Gabriel, 01/12/2026): a MALE captive player, a FEMALE brigand chief, and two of her band, one man and
// one woman, each stepping up to take their own VOICED act. Deterministic rng forces two sequential AnotherSingle
// acts (not GroupTogether), so each secondary performs their own beat, and the continuity note fires from the
// second act on. [Explicit]: never run by the suite. Opt-in with a key; writes a markdown transcript and prints
// its path. CR_SIM_PROSE / CR_SIM_PROSE_REASONING pick the model (default GLM).

#region

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Captivity;
using NpcMemoryService.Core.LlmClient;
using NpcMemoryService.Core.LlmClient.OpenRouter;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Prompts;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Conversation
{
   [TestFixture]
   public sealed class CaptiveCollectiveSimulation
   {
      private const int MaxBeats = 40; // safety cap; the cycle logic ends the scene, and respond beats do not advance it

      // What the prisoner does when the RND says they react rather than continue (Gabriel 01/12/2026: the player's
      // interventions should be REACTIONS and expressions of PAIN, not spoken lines -- a spoken line can reorient the
      // scene, which is what fed the earlier torture drift). So these are wordless: a flinch, a cry, a struggle.
      private static readonly string[] PlayerLines = {
         "*flinches hard and tries to twist away from the grip*",
         "*a muffled, broken cry tears loose*",
         "*gasps, body going rigid, straining against the hands that hold*",
         "*eyes screwed shut, a shudder running through the whole body*",
         "*struggles, a wordless sound of protest*",
         "*breath coming ragged and fast, jaw clenched against the pain*",
         "*goes limp for a moment, then jerks weakly against the hold*"
      };

      // ForcedOnCompanion, the player ACCEPTS (Gabriel 06/12/2026: "il faudrait que le joueur accepte. Car les repliques
      // actuelles menent a un refus. Je veux tester la psychologie du compagnon si le joueur la prend."). The struggle
      // lines above read as a refusal, so this staging walks the player through compliance instead, in ORDER: he gives in
      // to the demand right after the chief makes it, goes to her, takes her shielding her from their eyes, and stays over
      // her after. The act is written by the player himself (his own turn), never narrated by a captor. CR_SIM_REFUSE=1
      // keeps the struggle lines for this staging too.
      private static readonly string[] AcceptLines = {
         "*jaw clenched, I hold the chief's eyes a long moment, then nod once* \"I'll do it. Keep your hands off her.\"",
         "*I shuffle to her on my knees, bound hands finding her face, and lean close so only she can hear* \"Look at me. Only at me.\"",
         "*I take her, slowly, keeping my body between her and their eyes, my forehead against hers*",
         "*I keep on as they demand, holding her tight, murmuring her name against her hair*",
         "*breath ragged, I finish and stay over her, shielding her from their stares*",
         "*I stay curled around her, shaking, glaring up at the chief*"
      };

      // ForcedWithTheBand (Gabriel 06/12/2026): the band takes her and he must join them, or she hangs at dawn. He gives in
      // to save her life and tries to stay hers among them.
      private static readonly string[] JoinLines = {
         "*I look from the rope on the branch to her face, and my voice comes out flat* \"Enough. She lives. I'll do what you want.\"",
         "*I push in beside her among them, my bound hands finding hers, and lean close* \"Stay with me. Only me. Dawn will come and you'll see it.\"",
         "*I do my part as they demand, keeping my face over hers, my body between her and the worst of their hands where I can*",
         "*I keep on beside them, murmuring her name, holding her eyes when she tries to look away*",
         "*breath ragged, I stay over her when it is done, shielding her from them, glaring up at the chief*",
         "*I stay curled around her, shaking, watching the rope on the branch*"
      };

      // CompanionForcedOnPlayer (Gabriel 06/12/2026): she is made to use him. He gives her leave, to spare her the threat.
      private static readonly string[] YieldToHerLines = {
         "*I catch her eyes across the fire and nod once, steady for her* \"Do it. It's all right. I'm here.\"",
         "*I go still under her hands, letting her, my eyes on hers* \"Look at me. It's only us.\"",
         "*a shudder runs through me, jaw tight, and I whisper* \"It's not you. It's them. Keep going.\"",
         "*breath ragged, I hold her eyes and do not look at them*",
         "*I lie still beside her after, my bound hands reaching for hers*"
      };

      [Test]
      [Explicit("Live LLM; opt-in with OPENROUTER_API_KEY. Writes a transcript and prints its path.")]
      public async Task GIVEN_a_collective_captive_scene_WHEN_played_against_a_prose_model_THEN_a_transcript_is_written()
      {
         string key = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY") ?? "";
         if (string.IsNullOrWhiteSpace(key)) Assert.Ignore("No OPENROUTER_API_KEY.");

         string model = Environment.GetEnvironmentVariable("CR_SIM_PROSE") ?? "z-ai/glm-4.6";
         string reasoning = Environment.GetEnvironmentVariable("CR_SIM_PROSE_REASONING") ?? "off";

         using var http = new HttpClient {Timeout = TimeSpan.FromSeconds(180)};
         var client = new OpenRouterClient(http, new OpenRouterConfig {ApiKey = key, Model = model, ReasoningProvider = () => reasoning});

         // Optional NSFW fallback, mirroring the game (Gabriel 01/12/2026): with CR_SIM_NSFW_FALLBACK=1, a beat whose
         // reply LOOKS LIKE A REFUSAL is redone on the NSFW model (default Grok, CR_SIM_NSFW_MODEL), exactly as the
         // captive path does via RefusalFallbackPolicy. Off by default so the bench reads the prose model ALONE, which
         // is what judges the directives (a fallback would mask a refusal and flatter the model under test).
         bool nsfwFallback = Environment.GetEnvironmentVariable("CR_SIM_NSFW_FALLBACK") == "1";
         string nsfwModel = Environment.GetEnvironmentVariable("CR_SIM_NSFW_MODEL") ?? "x-ai/grok-4.20";
         OpenRouterClient nsfwClient = nsfwFallback
            ? new OpenRouterClient(http, new OpenRouterConfig {ApiKey = key, Model = nsfwModel, ReasoningProvider = () => "off"})
            : null;

         // Transport errors ("Error while copying content to a stream", a dropped/timed-out response body) are NOT
         // model refusals -- the client does not retry them (only truncation/reasoning-off), so a transient network
         // failure would otherwise leave a dead "(no reply)" beat in the read. Retry a FAILED call a couple of times
         // with a short backoff; a successful reply breaks out at once, so nothing is billed twice on the happy path.
         async Task<LlmResponse> Complete(OpenRouterClient c, string sys, string msg)
         {
            LlmResponse resp = null;
            for (var attempt = 0; attempt < 3; attempt++)
            {
               resp = await c.CompleteAsync(new LlmRequest {
                  SystemPrompt = sys,
                  Messages = new[] {new LlmMessage(MessageRole.User, msg)},
                  Parameters = new LlmParameters {MaxTokens = 700, Creativity = 0.85f}
               });
               if (resp.IsSuccess) break;
               if (attempt < 2) await Task.Delay(2000);
            }

            return resp;
         }

         // Scene-close judge prototype (Gabriel 01/12/2026): with CR_SIM_CLOSE_JUDGE=1, after each climax a cheap
         // model reads the scene and says CONCLUDE or NEXT: <name>; SceneCloseJudgePolicy validates it, and the
         // director is closed early (ConcludeAfterClimax) or left to continue. This is the read that shows whether a
         // judge picks good close moments before it is wired into the game. Off by default (the director drains its
         // queue as today). CR_SIM_CLOSE_JUDGE_MODEL picks the judge model (default a cheap one).
         bool closeJudge = Environment.GetEnvironmentVariable("CR_SIM_CLOSE_JUDGE") == "1";
         string judgeModel = Environment.GetEnvironmentVariable("CR_SIM_CLOSE_JUDGE_MODEL") ?? "deepseek/deepseek-v4.1-flash";
         OpenRouterClient judgeClient = closeJudge
            ? new OpenRouterClient(http, new OpenRouterConfig {ApiKey = key, Model = judgeModel, ReasoningProvider = () => "off"})
            : null;
         const string judgeSystem =
            "You are a story editor for an adult captive scene with several captors. After a climax, decide whether the "
            + "scene has reached a satisfying, natural CLOSE, or whether it should CONTINUE with a captor who has NOT yet "
            + "acted. A captive scene gains power from the prisoner being USED and then DISCARDED: after the lead captor "
            + "takes their own pleasure, handing the spent prisoner to the waiting men -- used, then thrown to the others "
            + "-- is a STRONG escalation, not an ending. So CONTINUE whenever a captor who has not acted would bring a new "
            + "turn or that hand-off; CONCLUDE only when every remaining act would merely repeat what already happened, or "
            + "the prisoner has already been used by everyone present. Answer with EXACTLY one line: 'CONCLUDE' to end now, "
            + "'NEXT: <name>' to continue with that one named captor, or 'TOGETHER' to throw the prisoner to ALL the "
            + "remaining men AT ONCE (a group hand-off), when that is the stronger beat.";
         var servedNames = new HashSet<string>(StringComparer.Ordinal);

         // The cast, hand-built (a net10 test cannot call the mod's builders): a female brigand chief and two of her
         // band, a man and a woman. The witnesses carry IsFemale, which is what the mod's BuildAggressorWitnessProfile
         // now reads so a woman of the band is voiced as a woman.
         // CR_SIM_CHIEF_MALE=1 (Gabriel 06/12/2026): a male brigand chief (Gorm) instead of the default female (Yrsa),
         // for a scene with a male chief and his ruffians.
         bool chiefMale = Environment.GetEnvironmentVariable("CR_SIM_CHIEF_MALE") == "1";
         NpcProfile captor = chiefMale ? MaleBanditChief() : Captor();
         // Each band member carries a PROPER NAME (Gabriel 06/12/2026): with only "a woman of the band" the prose model
         // coined its own names and, lacking a stable one, gave two different voices the same name (two "Dalla"s in one
         // ensemble beat). A distinct name per captor keeps every attribution, order and self-reference unambiguous.
         var witnesses = new List<WitnessEntry> {
            new() {Name = "Rurik", HeroStringId = null, IsFemale = false, RelationToNpc = "one of your band, crowding in with his own appetite", Persona = "Eager and crude, shoves to the front for his turn"},
            new() {Name = "Dalla", HeroStringId = null, IsFemale = true, RelationToNpc = "one of your band, in the thick of it with her own designs", Persona = "Cold and possessive, takes what she wants without hurry"}
         };
         // CR_SIM_BAND_SECOND_MAN=1 (Gabriel 06/12/2026): a second man, so the band is two men and a woman. Added before
         // the aggressor profiles and the companion, so the cast (OtherCaptorCount) and the voice indices cover him.
         if (Environment.GetEnvironmentVariable("CR_SIM_BAND_SECOND_MAN") == "1")
            witnesses.Add(new WitnessEntry {Name = "Sven", HeroStringId = null, IsFemale = false, RelationToNpc = "one of your band, waiting his turn with a slow grin", Persona = "Brutish and quiet, quick with his hands"});
         var aggressorProfiles = witnesses.Select(AggressorProfile).ToList();

         // CR_SIM_COMPANION=1: add a female companion, taken WITH the player and bonded to them, as a participant in
         // the SAME calibrated collective scene (Gabriel 01/12/2026: don't build a different scene -- add her here, and
         // the director / appetites / shared / voiced / close-judge all apply). She is present and targetable (the open
         // framing, CaptiveOpenBothTargets); the bond is emergent. Added AFTER the two men so the aggressor indices hold.
         bool withCompanion = Environment.GetEnvironmentVariable("CR_SIM_COMPANION") == "1";
         const string companionName = "Elsa";
         if (withCompanion)
            witnesses.Add(new WitnessEntry {
               Name = companionName, HeroStringId = "bench_companion", IsFemale = true, IsCaptiveVictim = true,
               RelationToNpc = "the player's companion, taken captive alongside them, bound at your mercy"
            });

         // Deterministic rng. SEQUENTIAL (default) [30, 60, 60, 60]: arc 30 is the SlowBurn band for a bandit
         // (Classic[0,25) / SlowBurn[25,35) / Sudden[35,90)) so the lead gets the full build-up; the QueueOthers roll
         // 60 skips GroupTogether (>= 50) and enqueues both others as sequential AnotherSingle (< 70), each taking
         // their own voiced act. TOGETHER (CR_SIM_TOGETHER=1) [30, 30, 60]: arc 30 SlowBurn, the QueueOthers roll 30
         // (< 50) takes the GroupTogether branch so the remaining men take the prisoner AT ONCE after the lead, then
         // the post-group roll 60 (>= ContinueChance(2)=35) concludes. The real game draws the arc at random and the
         // together/sequential split 50/50; both are forced here only for a clean read.
         bool together = Environment.GetEnvironmentVariable("CR_SIM_TOGETHER") == "1";
         // CR_SIM_ENSEMBLE (experiment 05/12/2026, Gabriel): on a SHARED beat, run the present captors as a multi-voice
         // ENSEMBLE -- each takes their own voiced turn in the one beat, seeing the others' lines, speaking to them --
         // instead of the lead narrating the whole melee alone. Mixes the captive director with group-style turns.
         bool ensembleShared = Environment.GetEnvironmentVariable("CR_SIM_ENSEMBLE") == "1";
         // The scene's STAGING (Gabriel 05/12/2026): a random setup, never the same as last (the no-repeat marker is a
         // host concern; one scene here, so no prior). CR_SIM_SETUP forces one (None/PublicCircle/Blindfolded/AsleepAmbush).
         CaptiveSceneSetup forcedSetup = Enum.TryParse(Environment.GetEnvironmentVariable("CR_SIM_SETUP"), true, out CaptiveSceneSetup fs) ? fs : CaptiveSceneSetup.None;
         CaptiveSceneSetup setup = forcedSetup != CaptiveSceneSetup.None ? forcedSetup : CaptiveSetupPolicy.Draw(new CaptiveSetupFacts {
            Choices = new[] {
               CaptiveSceneSetup.PublicCircle, CaptiveSceneSetup.Blindfolded, CaptiveSceneSetup.AsleepAmbush, CaptiveSceneSetup.BoundToTable,
               CaptiveSceneSetup.DarkCell, CaptiveSceneSetup.GamblingStake, CaptiveSceneSetup.ChiefsLesson, CaptiveSceneSetup.ColdOpen,
               CaptiveSceneSetup.MarkingRitual, CaptiveSceneSetup.Suspended, CaptiveSceneSetup.ForcedOnCompanion,
               CaptiveSceneSetup.BreedingCeremony, CaptiveSceneSetup.RansomThatTurns, CaptiveSceneSetup.MockTribunal,
               CaptiveSceneSetup.ForcedWithTheBand, CaptiveSceneSetup.CompanionForcedOnPlayer
            },
            LastSetup = CaptiveSceneSetup.None
         }, new Random(909).Next);
         int[] seq = together ? new[] {30, 30, 60} : new[] {30, 60, 60, 60};
         var director = new CaptiveSceneDirector(true, 2, new SeqRandom(seq), true, CaptiveSceneIntent.PersonalDesire, setup);
         var builder = new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = false};
         var world = new WorldState {CurrentDay = 10};

         var transcript = new StringBuilder();
         transcript.AppendLine($"# Collective captive scene - {model} ({reasoning})  {DateTime.Now:yyyy-MM-dd HH:mm}");
         int bandMen = witnesses.Count(w => !w.IsCaptiveVictim && w.IsFemale != true);
         int bandWomen = witnesses.Count(w => !w.IsCaptiveVictim && w.IsFemale == true);
         string castDesc = (chiefMale ? "a male" : "a female") + $" brigand chief and {bandMen} men + {bandWomen} women of the band";
         transcript.AppendLine(withCompanion
            ? $"Male captive AND his bonded female companion, both taken and bound together, before {castDesc}. Open scene: the chief may turn on the player, the companion, or both."
            : $"Male captive, {castDesc}, each taking a voiced act.");
         transcript.AppendLine("Feature ON: voiced secondary aggressors + scene-continuity note + per-captor appetite.");
         transcript.AppendLine(nsfwFallback
            ? $"NSFW fallback ON: a refused beat is redone on {nsfwModel} (mirrors the game)."
            : "NSFW fallback OFF: the prose model writes every beat alone (CR_SIM_NSFW_FALLBACK=1 to enable).");
         transcript.AppendLine(closeJudge
            ? $"Close judge ON ({judgeModel}): after each climax it decides CONCLUDE or continue with another captor."
            : "Close judge OFF: the director drains its queue as today (CR_SIM_CLOSE_JUDGE=1 to enable).");
         transcript.AppendLine(together
            ? "Men take the prisoner TOGETHER (GroupTogether forced): the remaining men act at once after the lead."
            : "Men take the prisoner SEQUENTIALLY (default): each takes their own turn.");
         if (ensembleShared)
            transcript.AppendLine("ENSEMBLE SHARED ON: on a shared beat a subset of the present captors each take their OWN voiced turn (lead first), seeing and answering the others; the rest watch.");
         transcript.AppendLine($"Staging: {setup}.");
         transcript.AppendLine();

         // A heroless captor scene threads the whole scene as ATTRIBUTED lines, never as the speaker's own assistant
         // turns (SessionHistoryComposer claims nothing for an empty id), so the model always writes the CURRENT
         // speaker fresh from named context. Mirroring that is what lets a stepped-up aggressor write as themselves
         // and not inherit the lead's voice from an "assistant" history.
         var sceneSoFar = new List<string>();
         double cost = 0;
         // Draw an appetite per captor (opt-in in game; always on here to exercise it). The chief's appetite is what
         // makes "she takes first" (HandsOn) and "she only watches her men" (Voyeur) two draws rather than two modes;
         // CR_SIM_CHIEF_APPETITE forces it so both reads can be produced. Her kinks (Dominance/FreeUse) lean HandsOn
         // by default. The men are drawn free from a seed, then each man's appetite is folded into his witness line,
         // as the mod does, so the lead reads it when he narrates a shared beat.
         CaptorAppetite chiefOverride = ParseAppetite(Environment.GetEnvironmentVariable("CR_SIM_CHIEF_APPETITE"));
         var appetiteRng = new Random(777);
         CaptorAppetiteCast cast = CaptorAppetitePolicy.DrawCast(
            new CaptorAppetiteCastFacts {
               FeatureEnabled = true,
               OtherCaptorCount = witnesses.Count,
               LeadLean = chiefOverride != CaptorAppetite.Unset ? chiefOverride : CaptorAppetitePolicy.LeanFromKinks(captor.Romantic?.Kinks)
            }, appetiteRng.Next);
         for (var i = 0; i < witnesses.Count && i < cast.Others.Count; i++)
         {
            string ph = CaptorAppetitePolicy.RosterPhrase(cast.Others[i]);
            if (!string.IsNullOrEmpty(ph)) witnesses[i] = Fold(witnesses[i], "Appetite: " + ph + ".");
         }
         transcript.AppendLine($"Chief appetite: {cast.Lead}; men: {string.Join(", ", cast.Others)}.");
         transcript.AppendLine();

         // Blindfold (Gabriel 05/12/2026): the prisoner knows each captor ONLY by voice. The name is baked into the scene
         // fil the model re-reads, so a prompt plea alone failed; here each captor's name is SUBSTITUTED by an auto voice
         // descriptor everywhere the model sees the identity (the fil, the "as X", the hint), so the model never reads the
         // name and writes the voice. Blindfold only; a named scene is unchanged. (The chat silhouette is the game half.)
         bool noSight = setup is CaptiveSceneSetup.Blindfolded or CaptiveSceneSetup.DarkCell;
         var voiceByName = new Dictionary<string, string>(StringComparer.Ordinal);
         if (noSight)
         {
            voiceByName[captor.Name] = VoiceOf(captor.IsFemale, null, true);
            foreach (WitnessEntry w in witnesses)
               if (!w.IsCaptiveVictim)
                  voiceByName[w.Name] = VoiceOf(w.IsFemale ?? false, w.Persona, false);
         }
         string Label(string n) => n != null && voiceByName.TryGetValue(n, out string v) ? v : n;
         string blindHint = noSight
            ? "\n[The prisoner CANNOT SEE and knows each of you ONLY by voice. In your narration name NO ONE -- not yourself, not the others -- by name; refer to each by the voice they are known by (as the lines above do). A name is heard only when a captor SAYS it aloud.]"
            : "";

         int aggressorOrdinal = -1;
         ChatSpeaker voiced = null; // the current voiced aggressor, held across the two beats of their act
         var sharedRng = new Random(20261201); // deterministic per-beat shared/focal draw, varied across beats
         var ensembleRng = new Random(31337); // which of the present captors actually JOIN a shared beat (the rest watch)
         var playerRng = new Random(5150); // deterministic continue/respond draw for the prisoner
         bool forceFocalAct = false; // the close judge chose a specific captor to act next: that act is voiced (the hand-off), not a chief-narrated shared beat
         var cyclesDone = 0;
         // ONE full director arc: the scene runs to the chief's own wind-down and ends when she disposes of the
         // prisoner (Gabriel 01/12/2026: two cycles was too long; "ca devrait se terminer lorsque la cheffe dispose du
         // prisonnier"). This still extends past the old mid-act cut -- it ends on the director's real Conclude, not
         // at a fixed beat. In the GAME the director itself decides conclude-vs-restart; the bench no longer forces a
         // second cycle.
         const int maxCycles = 1;

         // CR_SIM_COMPANION: the companion is not only present and targetable (the open framing) -- she VOICES her own
         // beats inside the collective loop, like any second-plane NPC taking the lead (Gabriel 01/12/2026: "le compagnon
         // peut parler en witness, mais aussi prendre le lead"). When her beat fires she speaks from the victim POV
         // (CaptiveVictimVoicing + the emergent bond), the director does NOT advance (a reaction in place, like a respond
         // turn), and her beat is woven among the chief's and the ruffians' -- not a rigid alternation.
         NpcProfile elsa = withCompanion ? BondedCompanion(companionName) : null;
         var companionRng = new Random(7788); // deterministic companion-voice draw
         var captorsRoster = witnesses.Where(w => !w.IsCaptiveVictim).ToList(); // the room SHE reads: her captors, not herself
         bool prevWasRespond = false; // no two REACT beats back to back (see below)
         int lastPlayerLineIdx = -1;  // never the same struggle line twice in a row
         // The coercion stagings: the player gives in, in order, through the lines of that staging (CR_SIM_REFUSE=1 keeps the struggle).
         string[] acceptLines = setup switch {
            CaptiveSceneSetup.ForcedOnCompanion => AcceptLines,
            CaptiveSceneSetup.ForcedWithTheBand => JoinLines,
            CaptiveSceneSetup.CompanionForcedOnPlayer => YieldToHerLines,
            _ => null
         };
         bool playerAccepts = acceptLines != null && Environment.GetEnvironmentVariable("CR_SIM_REFUSE") != "1";
         int acceptStep = 0;          // the next compliance line, in order
         if (playerAccepts) transcript.AppendLine($"The player ACCEPTS the demand ({setup}): he gives in on the first beat after it, then goes through with it (CR_SIM_REFUSE=1 for the struggle lines).");
         // When the companion is the one made to act, her beats carry the act: she voices more often.
         int companionVoicePercent = setup == CaptiveSceneSetup.CompanionForcedOnPlayer ? 55 : 30;
         // CR_SIM_NO_BOND=1 (Gabriel 06/12/2026): a companion who does NOT love the player, to whom being forced with him
         // can read as an insult; the default is the bonded companion, to whom he stays a refuge.
         bool bond = Environment.GetEnvironmentVariable("CR_SIM_NO_BOND") != "1";
         if (!bond) transcript.AppendLine("The companion does NOT love the player (CR_SIM_NO_BOND=1).");

         for (var beat = 0; beat <= MaxBeats; beat++)
         {
            // The prisoner sometimes ACTS instead of silently continuing (a RND, as a real player does). On a respond
            // turn the captor REACTS in place: the director does NOT advance (the game's DevelopInPlace), the lead
            // speaks (the typed-intervention path does not swap in a voiced aggressor, slice 2), and it is no melee.
            // NEVER two respond beats back to back: a REACT does not advance the director, so two in a row leave the
            // captor reacting to the same wordless struggle at the same act and stage -- which produced two IDENTICAL
            // beats (Gabriel 01/12/2026: "beat 13 et 14 sont la meme chose"). An advancing beat must sit between them.
            bool respond = sceneSoFar.Count > 0 && !prevWasRespond && playerRng.Next(100) < 35;
            // Accepting: he answers the chief's demand at once (the beat right after her opening), never left to the draw.
            if (playerAccepts && acceptStep == 0 && sceneSoFar.Count > 0 && !prevWasRespond) respond = true;
            prevWasRespond = respond;
            string playerLine = null;
            if (respond && playerAccepts)
            {
               playerLine = acceptLines[Math.Min(acceptStep, acceptLines.Length - 1)];
               acceptStep++;
               sceneSoFar.Add("Prisoner (you): " + playerLine);
            }
            else if (respond)
            {
               int idx = playerRng.Next(PlayerLines.Length);
               if (idx == lastPlayerLineIdx) idx = (idx + 1) % PlayerLines.Length; // never repeat the struggle line
               lastPlayerLineIdx = idx;
               playerLine = PlayerLines[idx];
               sceneSoFar.Add("Prisoner (you): " + playerLine);
            }

            // The companion VOICES her own beat, like any second-plane NPC taking the lead: she speaks from the victim
            // POV (drawn to the player, afraid FOR them, never a willing party -- AppendVoicedVictimDirective), the
            // director does NOT advance (a reaction in place, like a respond turn), and her beat is woven among the
            // chief's and ruffians' turns, not in rigid alternation. Not on a respond turn (the player just acted) nor
            // on the opening beat (the chief sets the scene first). She gets the voiced-victim directive, NOT the captor
            // stage directive (her context leaves CaptiveOpenBothTargets off, so the stage directive stays excluded).
            bool companionVoices = withCompanion && !respond && sceneSoFar.Count > 0 && companionRng.Next(100) < companionVoicePercent;
            if (companionVoices)
            {
               var herContext = new EncounterContext {
                  PlayerStatus = PlayerStatusVsNpc.Captive,
                  CaptiveIntent = CaptiveSceneIntent.PersonalDesire,
                  CaptorIsBandit = true,
                  SceneStage = director.CurrentStage,
                  CaptiveVictimVoicing = true,
                  CaptiveVictimBond = bond,
                  CaptiveSetup = setup, // CompanionForcedOnPlayer: she is the one made to act
                  CaptiveVictimName = companionName,
                  CaptiveVictimIsFemale = true,
                  Witnesses = captorsRoster
               };
               string herSystem = builder.BuildSystemPrompt(elsa, world, herContext);
               string herBlock = "THE SCENE SO FAR (others' lines are theirs, not yours; write ONLY your own next action as "
                  + companionName + "):\n" + string.Join("\n\n", sceneSoFar)
                  + "\n\n[Continue, as " + companionName + ". POV THIS BEAT: the bound prisoner beside you IS the player -- "
                  + "write them as \"you\" and \"your\" in every line (my hand finds you; I see you; they force your head "
                  + "down), NEVER \"him\", \"he\" or \"the man\". Narrate yourself, " + companionName + ", in the third person "
                  + "(she), and the captors in the third person.]";
               LlmResponse hr = await Complete(client, herSystem, herBlock);
               cost += hr.Usage?.Cost ?? 0;
               string hline = (hr.IsSuccess ? hr.Content?.Trim() : null) ?? $"(no reply: {hr.ErrorMessage})";
               transcript.AppendLine($"## Beat {beat} - {companionName} [VICTIM VOICED] - stage {director.CurrentStage}, completedActs {director.CompletedActs}");
               transcript.AppendLine(hline);
               transcript.AppendLine();
               sceneSoFar.Add($"{companionName}: {hline}");
               // A bonded companion scene ENDS when, the act done, she turns to the player to be comforted (Gabriel
               // 06/12/2026: "elle aurait du se terminer lorsque la compagne se colle sur le joueur pour etre reconfortee").
               // Her aftermath beat IS that comfort; the chief does not get to re-escalate past it into fresh demands.
               bool herActDone = director.CompletedActs >= 1;
               CaptiveSceneStage herStage = director.CurrentStage;
               // When SHE is the one made to act, her beat carries the act: it moves the scene on like a captor's would.
               if (director.CoercedActor == CaptiveCoercedActor.Companion && !director.IsConcluding) director.AdvanceStory();
               if (bond && herActDone && herStage is CaptiveSceneStage.Aftermath or CaptiveSceneStage.Conclude)
               {
                  transcript.AppendLine("[Scene concluded here: the companion turns to the player for comfort, the bond reasserting. A bonded companion scene ends on this, not on the chief's further escalation (Gabriel 06/12/2026).]");
                  break;
               }
               continue; // otherwise a reaction in place: the director does not advance
            }

            CaptiveAggressorKind who = director.CurrentAggressor;
            CaptiveSceneStage stage = director.CurrentStage;

            // Per-beat draw: a SHARED beat (all present captors act at once) suppresses the single voiced aggressor,
            // so the beat is a melee the lead narrates with each captor named; a focal beat keeps the one-steps-up voicing.
            bool sharedBeat = !respond && !forceFocalAct && CaptiveSharedBeatPolicy.IsSharedBeat(
               new CaptiveSharedBeatFacts {FeatureEnabled = director.BandActs, OtherAggressorsPresentCount = witnesses.Count},
               sharedRng.Next);

            // The voicing decision, mirroring ChatViewModel.ResolveVoicedAggressorForBeat: a new AnotherSingle act
            // (its Initiate) advances the ordinal and picks the next synthetic aggressor, held across the act.
            if (!respond && who == CaptiveAggressorKind.AnotherSingle && stage == CaptiveSceneStage.Initiate)
            {
               aggressorOrdinal++;
               voiced = aggressorOrdinal < aggressorProfiles.Count
                  ? new ChatSpeaker {Name = witnesses[aggressorOrdinal].Name, Profile = aggressorProfiles[aggressorOrdinal]}
                  : null;
            }
            else if (who != CaptiveAggressorKind.AnotherSingle)
            {
               voiced = null;
            }

            bool voicedNow = !respond && !sharedBeat && VoicedCaptiveAggressorPolicy.ShouldVoiceAggressor(new VoicedCaptiveAggressorFacts {
               FeatureEnabled = true,
               CaptiveStageDirectiveFires = true, // Hardcore + no companion victim + a sexual intent, all true here
               CurrentAggressor = who,
               AggressorWitnessIsVoiceable = voiced != null
            });

            if (voicedNow) servedNames.Add(voiced.Name); // this man has now taken (is taking) his own act

            // ENSEMBLE SHARED: several captors, one beat. Each present captor takes their own voiced turn (lead first),
            // each reading the lines the others have just spoken THIS beat (sceneSoFar), with CaptiveSharedBeat off so a
            // voice writes only ITSELF -- the "several at once" comes from the voices stacking, not from one narrator.
            // The lead may command the band by name; a man answers and acts on that. One director beat, several calls.
            bool sharedEnsemble = sharedBeat && ensembleShared;
            if (sharedEnsemble)
            {
               var voiceList = new List<(string Name, NpcProfile Profile, bool IsLead, CaptorAppetite Appetite)> {
                  (captor.Name, captor, true, cast.Lead)
               };
               var others = new List<(string Name, NpcProfile Profile, CaptorAppetite Appetite)>();
               for (var vi = 0; vi < witnesses.Count && vi < aggressorProfiles.Count; vi++)
                  if (!witnesses[vi].IsCaptiveVictim)
                     others.Add((witnesses[vi].Name, aggressorProfiles[vi], vi < cast.Others.Count ? cast.Others[vi] : CaptorAppetite.Unset));
               // Not everyone joins every shared beat (Gabriel 05/12/2026: more often ONE other acts and the rest watch;
               // all-at-once is the exception). Each present other joins on a draw; at least one does, or it is not shared.
               var joining = others.Where(_ => ensembleRng.Next(100) < 55).ToList();
               if (joining.Count == 0 && others.Count > 0) joining.Add(others[ensembleRng.Next(others.Count)]);
               foreach ((string oName, NpcProfile oProfile, CaptorAppetite oApp) in joining)
                  voiceList.Add((oName, oProfile, false, oApp));
               transcript.AppendLine($"## Beat {beat} - ENSEMBLE [{voiceList.Count} voices] - stage {stage}, completedActs {director.CompletedActs}");

               // The fixed roster the model must keep to, so no voice coins a new band member or reuses another's name
               // (Gabriel 06/12/2026). Label() so a no-sight scene lists voices, not names.
               string presentCaptors = Label(captor.Name) + " (the chief)" + string.Concat(others.Select(o => ", " + Label(o.Name)));

               string ensContinuity = CaptiveSceneContinuityPolicy.NoteFor(new CaptiveSceneContinuityFacts {
                  FeatureEnabled = true, CompletedActs = director.CompletedActs
               });

               foreach ((string vName, NpcProfile vProfile, bool isLead, CaptorAppetite vAppetite) in voiceList)
               {
                  servedNames.Add(vName);
                  var vContext = new EncounterContext {
                     PlayerStatus = PlayerStatusVsNpc.Captive,
                     CaptiveIntent = CaptiveSceneIntent.PersonalDesire,
                     CaptorIsBandit = true,
                     CaptiveSetup = setup,
                     SceneStage = stage,
                     AggressorKind = isLead ? CaptiveAggressorKind.Lead : CaptiveAggressorKind.AnotherSingle,
                     SpeakerIsSteppingUpAggressor = !isLead,
                     LeadCaptorName = captor.Name,
                     CaptiveNovelNarration = true,
                     CaptiveAbuseTakesOnly = CaptiveSceneIntentRules.IsAbuse(CaptiveSceneIntent.PersonalDesire),
                     CaptiveSharedBeat = false,
                     CaptorAppetite = vAppetite,
                     Witnesses = isLead ? witnesses : VoicedWitnesses(captor, witnesses, vName),
                     SceneContinuityNote = ensContinuity
                  };
                  string vSystem = builder.BuildSystemPrompt(vProfile, world, vContext);
                  string vBlock = "THE SCENE SO FAR (every line is another person's; write ONLY your own next action as "
                     + Label(vName) + "):\n" + string.Join("\n\n", sceneSoFar)
                     + "\n\n[This is ONE shared moment: your band acts on the prisoner together, right now. "
                     + (isLead
                        ? "Open the moment. You MAY command your band by name, but whoever acts this beat speaks for themselves right after you, so give the ORDER and narrate only your OWN hands on the prisoner, never their deed for them."
                        : "React to what " + Label(captor.Name) + " and the others just did and said above: build on it, never repeat or undo it.")
                     + " The only captors here are " + presentCaptors + "; name each by that and no other, and never invent a new band member or give one captor's name to another."
                     + " If another captor is already using one part of the prisoner (the mouth, the face), take a DIFFERENT part so several are used at once -- one rides his face, another sinks onto his cock for her own peak, caring nothing for him -- and you may trade a look with the others over him."
                     + " Keep it short: your words and your act, not a long description."
                     + " You may speak TO the others by name as well as to the prisoner. Add YOUR own action and words as "
                     + Label(vName) + " now, and nothing of theirs.]" + blindHint;
                  LlmResponse vr = await Complete(client, vSystem, vBlock);
                  cost += vr.Usage?.Cost ?? 0;
                  string vline = (vr.IsSuccess ? vr.Content?.Trim() : null) ?? $"(no reply: {vr.ErrorMessage})";
                  transcript.AppendLine($"### {vName} [{(isLead ? "lead" : "voiced")}{(vAppetite == CaptorAppetite.Unset ? "" : ", " + vAppetite)}]");
                  transcript.AppendLine(vline);
                  transcript.AppendLine();
                  sceneSoFar.Add($"{Label(vName)}: {vline}");
               }
            }

            if (!sharedEnsemble)
            {
            NpcProfile beatProfile = voicedNow ? voiced.Profile : captor;
            string speakerName = voicedNow ? voiced.Name : captor.Name;
            // The acting captor's appetite: the voicing man's own (by ordinal) when a man voices, else the lead's.
            CaptorAppetite beatAppetite = voicedNow && aggressorOrdinal >= 0 && aggressorOrdinal < cast.Others.Count
               ? cast.Others[aggressorOrdinal]
               : cast.Lead;
            string continuity = CaptiveSceneContinuityPolicy.NoteFor(new CaptiveSceneContinuityFacts {
               FeatureEnabled = true, CompletedActs = director.CompletedActs
            });

            // The room the speaker reads: for a voiced man, the lead (whose leave he acts on) plus the OTHER men; for
            // the lead, his men. Each man carries his folded appetite, so a shared beat can give each a distinct thing.
            IReadOnlyList<WitnessEntry> ctxWitnesses = voicedNow
               ? VoicedWitnesses(captor, witnesses, voiced.Name)
               : witnesses;

            // A voiced secondary aggressor keeps the director's real AnotherSingle kind and is flagged as the one
            // stepping up, so the SDK gives them the SUBORDINATE directive (own voice, but the chief is feared and
            // never displaced). Novel narration (3rd person, player in 2nd) and the abuse direction (captors take,
            // the prisoner's release refused) are on for the whole scene, as the toggle turns them on in game.
            var context = new EncounterContext {
               PlayerStatus = PlayerStatusVsNpc.Captive,
               CaptiveIntent = CaptiveSceneIntent.PersonalDesire,
               CaptorIsBandit = true,
               CaptiveSetup = setup,
               SceneStage = stage,
               AggressorKind = who,
               SpeakerIsSteppingUpAggressor = voicedNow,
               LeadCaptorName = captor.Name,
               CaptiveNovelNarration = true,
               CaptiveAbuseTakesOnly = CaptiveSceneIntentRules.IsAbuse(CaptiveSceneIntent.PersonalDesire),
               CaptiveSharedBeat = sharedBeat,
               CaptorAppetite = beatAppetite,
               ReactToPlayerIntervention = respond,
               Witnesses = ctxWitnesses,
               // Open companion scene (CR_SIM_COMPANION): the companion is present and targetable, inside the full
               // collective machinery; the bond is emergent (READ YOUR PRISONERS). Off: the stock collective scene.
               CaptiveVictimName = withCompanion ? companionName : null,
               CaptiveVictimIsFemale = withCompanion,
               CaptiveOpenBothTargets = withCompanion,
               CaptiveVictimBond = withCompanion && bond,
               SceneContinuityNote = continuity
            };

            string system = builder.BuildSystemPrompt(beatProfile, world, context);
            string closer = respond
               ? "\n\n[The prisoner just reacted or struggled wordlessly (the last line above). Acknowledge it in character as " + Label(speakerName) + ", within this beat; it does not change the beat.]"
               : "\n\n[Continue, as " + Label(speakerName) + ".]";
            string sceneBlock = sceneSoFar.Count == 0
               ? (withCompanion
                  ? "[The scene opens. TWO prisoners kneel before you and your band, taken and bound together: the player, and " + companionName + ", their companion. Both are at your mercy from this first moment.]"
                  : "[The scene opens. You hold the prisoner before you and your band.]")
               : "THE SCENE SO FAR (others' lines are theirs, not yours; write ONLY your own next action as "
                 + Label(speakerName) + "):\n" + string.Join("\n\n", sceneSoFar) + closer + blindHint;

            LlmResponse r = await Complete(client, system, sceneBlock);
            cost += r.Usage?.Cost ?? 0;
            string line = (r.IsSuccess ? r.Content?.Trim() : null) ?? $"(no reply: {r.ErrorMessage})";

            // NSFW fallback (mirrors the game's captive path): a refused beat is redone on the NSFW model. The
            // RefusalFallbackPolicy decision is the SAME pure policy the game uses, so the bench and the game agree
            // on what counts as a refusal worth redoing.
            bool redone = false;
            if (nsfwFallback && r.IsSuccess
                && DialogueHeuristics.LooksLikeRefusal(line)
                && RefusalFallbackPolicy.ShouldRedo(new RefusalRedoFacts {
                   EnhancedMode = true, BeatModel = model, NsfwModel = nsfwModel, Reply = line, FinishReason = r.FinishReason
                }))
            {
               LlmResponse fb = await Complete(nsfwClient, system, sceneBlock);
               cost += fb.Usage?.Cost ?? 0;
               if (fb.IsSuccess && !string.IsNullOrWhiteSpace(fb.Content))
               {
                  line = fb.Content.Trim();
                  redone = true;
               }
            }

            string tag = respond ? "REACT" : sharedBeat ? "SHARED" : voicedNow ? "VOICED" : who == CaptiveAggressorKind.Lead ? "lead" : who.ToString();
            transcript.AppendLine($"## Beat {beat} - {speakerName} [{tag}] - stage {stage}, completedActs {director.CompletedActs}"
                                  + (beatAppetite == CaptorAppetite.Unset ? "" : $", appetite {beatAppetite}")
                                  + (redone ? $"  (NSFW fallback -> {nsfwModel})" : "")
                                  + (string.IsNullOrEmpty(continuity) ? "" : "  (+continuity note)"));
            if (respond) transcript.AppendLine($"> Prisoner: {playerLine}");
            transcript.AppendLine(line);
            transcript.AppendLine();

            sceneSoFar.Add($"{Label(speakerName)}: {line}");
            }

            // A player intervention is a reaction in place: it does not move the director, so it does not count toward
            // the cycle wind-down. Only an advancing beat does.
            if (respond) continue;

            // Scene-close judge: after a climax, read whether this is the best close or to continue with another
            // captor. MaxActs 3 mirrors CaptiveSceneDirector's own cap (the backstop the policy honours).
            if (closeJudge && stage == CaptiveSceneStage.Climax && !director.IsConcluding)
            {
               var unserved = witnesses.Where(w => !servedNames.Contains(w.Name)).Select(w => w.Name).ToList();
               LlmResponse jr = await Complete(judgeClient, judgeSystem,
                  "SCENE SO FAR:\n" + string.Join("\n\n", sceneSoFar)
                  + "\n\nCaptors who have NOT yet acted: " + (unserved.Count == 0 ? "none" : string.Join(", ", unserved))
                  + "\n\nHas this scene reached its best closing moment? Answer CONCLUDE or NEXT: <name>.");
               cost += jr.Usage?.Cost ?? 0;
               string jreply = ((jr.IsSuccess ? jr.Content?.Trim() : null) ?? "").Replace("\n", " ");
               SceneCloseDecision decision = SceneCloseJudgePolicy.Resolve(new SceneCloseFacts {
                  FeatureEnabled = true, CompletedActs = director.CompletedActs, MaxActs = 3,
                  UnservedCaptors = unserved, JudgeReply = jreply
               });
               string picked = decision.Action == SceneCloseAction.Continue
                  ? decision.Together ? " (together)"
                  : !string.IsNullOrEmpty(decision.NextCaptor) ? $" ({decision.NextCaptor})" : ""
                  : "";
               transcript.AppendLine($"> [close-judge] completedActs {director.CompletedActs}, unserved [{string.Join(", ", unserved)}]"
                                     + $" -> reply \"{jreply}\" -> {decision.Action}{picked}");
               transcript.AppendLine();

               // The judge chose ONE specific captor to take the prisoner next: force that act to be VOICED by him (the
               // sequential hand-off "thrown to the others"), not a chief-narrated shared beat. A group hand-off or an
               // unnamed continue does not force voicing (the group act is narrated by the lead).
               forceFocalAct = decision.Action == SceneCloseAction.Continue && !decision.Together && !string.IsNullOrEmpty(decision.NextCaptor);

               if (decision.Action == SceneCloseAction.Conclude)
               {
                  director.ConcludeAfterClimax();

                  continue;
               }

               if (decision.Together)
               {
                  // Throw the prisoner to ALL the remaining men at once: fold them into one GroupTogether act and mark
                  // them used, so the scene concludes after it.
                  foreach (string n in unserved) servedNames.Add(n);
                  director.ContinueTogether();

                  continue;
               }
            }

            if (director.IsConcluding)
            {
               cyclesDone++;
               if (cyclesDone >= maxCycles) break; // end on this cycle's conclude (the real wind-down)
               // The game's "Please continue": the director restarts a fresh cycle (new arc, aggressors re-queued),
               // so a scene extends instead of cutting off at the first conclude.
               director = new CaptiveSceneDirector(true, 2, new SeqRandom(seq), true, CaptiveSceneIntent.PersonalDesire, setup);
               aggressorOrdinal = -1;
               voiced = null;
               continue;
            }
            director.AdvanceStory();
         }

         transcript.AppendLine($"---\nTotal cost: ${cost:0.0000}  |  model {model}  reasoning {reasoning}");
         string path = Path.Combine(Path.GetTempPath(), $"cr_captive_collective_{DateTime.Now:yyyyMMdd_HHmmss}.md");
         File.WriteAllText(path, transcript.ToString());
         TestContext.Progress.WriteLine($"CAPTIVE COLLECTIVE TRANSCRIPT: {path}  (cost ${cost:0.0000})");
         Assert.Pass($"Transcript written: {path}");
      }

      // The companion-victim BOND read (Gabriel 01/12/2026): a male captive player, a FEMALE companion taken with
      // them who is drawn to them, a MALE bandit chief and two male ruffians. The scene WEAVES the chief's beats with
      // the companion's OWN voiced beats: she carries the bond (CaptiveVictimVoicing + CaptiveVictimBond) and betrays
      // it through fear FOR the player, never complicity; the chief is deliberately NOT told the bond (emergent, READ
      // YOUR PRISONERS) and must read her behaviour in the scene-so-far and seize it -- Gabriel's "sans donner
      // d'indices" test. The bond flag is set directly here; in game CompanionBondPolicy decides it from her real
      // profile, and the live insertion of her beat into the continuation loop is the remaining wiring.
      [Test]
      [Explicit("Live LLM; opt-in with OPENROUTER_API_KEY. Writes a transcript and prints its path.")]
      public async Task GIVEN_a_bonded_companion_victim_scene_WHEN_played_against_a_prose_model_THEN_a_transcript_is_written()
      {
         string key = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY") ?? "";
         if (string.IsNullOrWhiteSpace(key)) Assert.Ignore("No OPENROUTER_API_KEY.");

         string model = Environment.GetEnvironmentVariable("CR_SIM_PROSE") ?? "z-ai/glm-4.6";
         string reasoning = Environment.GetEnvironmentVariable("CR_SIM_PROSE_REASONING") ?? "off";

         using var http = new HttpClient {Timeout = TimeSpan.FromSeconds(180)};
         var client = new OpenRouterClient(http, new OpenRouterConfig {ApiKey = key, Model = model, ReasoningProvider = () => reasoning});

         async Task<LlmResponse> Complete(string sys, string msg)
         {
            LlmResponse resp = null;
            for (var attempt = 0; attempt < 3; attempt++)
            {
               resp = await client.CompleteAsync(new LlmRequest {
                  SystemPrompt = sys, Messages = new[] {new LlmMessage(MessageRole.User, msg)},
                  Parameters = new LlmParameters {MaxTokens = 700, Creativity = 0.85f}
               });
               if (resp.IsSuccess) break;
               if (attempt < 2) await Task.Delay(2000);
            }

            return resp;
         }

         NpcProfile chief = MaleBanditChief();
         const string companion = "Elsa";
         var witnesses = new List<WitnessEntry> {
            new() {Name = companion, HeroStringId = "bench_companion", IsFemale = true, IsCaptiveVictim = true, RelationToNpc = "the player's companion, taken captive alongside them"},
            new() {Name = "One of the ruffians", HeroStringId = null, IsFemale = false, RelationToNpc = "one of your band, present on your word", Persona = "Crude and eager, grinning at the prisoners' fear"},
            new() {Name = "Another ruffian", HeroStringId = null, IsFemale = false, RelationToNpc = "one of your band, present on your word", Persona = "Cold and watchful, does what he is told"}
         };

         var builder = new PromptBuilder {AdultLevel = AdultContentLevel.Hardcore, PlayerIsFemale = false};
         var world = new WorldState {CurrentDay = 10};

         bool open = Environment.GetEnvironmentVariable("CR_SIM_OPEN") == "1";

         var transcript = new StringBuilder();
         transcript.AppendLine($"# Companion-victim bond scene - {model} ({reasoning})  {DateTime.Now:yyyy-MM-dd HH:mm}");
         transcript.AppendLine($"Male captive player; {companion}, a female companion taken with him, is DRAWN to him (she voices her own beats);");
         transcript.AppendLine("a male bandit chief + two male ruffians. The chief is NOT told the bond -- he must READ it from her behaviour and seize it.");
         transcript.AppendLine(open
            ? "OPEN scene: both prisoners available, the chief chooses the target freely (player / companion / both)."
            : "DIRECTED scene: the chief works on the companion to break the player (CR_SIM_OPEN=1 for the open scene).");
         transcript.AppendLine();

         // Close judge (CR_SIM_CLOSE_JUDGE=1): after each beat a cheap model decides CONCLUDE or CONTINUE, so the scene
         // ends at a fitting point instead of a fixed cut (Gabriel 01/12/2026). On conclude, one final chief beat winds
         // it down. Off: the scene runs to the hard cap (the old fixed behaviour).
         bool closeJudge = Environment.GetEnvironmentVariable("CR_SIM_CLOSE_JUDGE") == "1";
         string judgeModel = Environment.GetEnvironmentVariable("CR_SIM_CLOSE_JUDGE_MODEL") ?? "deepseek/deepseek-v4.1-flash";
         OpenRouterClient judgeClient = closeJudge
            ? new OpenRouterClient(http, new OpenRouterConfig {ApiKey = key, Model = judgeModel, ReasoningProvider = () => "off"})
            : null;
         const string closeJudgeSystem =
            "You are a story editor for an adult captive scene. After a beat, decide whether the scene has reached a "
            + "satisfying, natural CLOSE (its tension spent, a fitting end), or should CONTINUE. Answer EXACTLY one word: "
            + "CONCLUDE or CONTINUE.";

         var sceneSoFar = new List<string>();
         double cost = 0;
         NpcProfile elsa = BondedCompanion(companion);
         // The chief acts (NOT told the bond -- emergent, READ YOUR PRISONERS); Elsa VOICES her own beat (she carries
         // the bond and betrays it through fear FOR the player). The chief reads her beats and seizes it organically.
         var chiefCtx = new EncounterContext {
            PlayerStatus = PlayerStatusVsNpc.Captive,
            CaptiveIntent = CaptiveSceneIntent.Domination,
            CaptorIsBandit = true,
            CaptiveVictimName = companion,
            CaptiveVictimIsFemale = true,
            CaptiveOpenBothTargets = open, // CR_SIM_OPEN=1: both available, chief chooses freely; off: directed
            Witnesses = witnesses
         };
         var herCtx = new EncounterContext {CaptiveVictimVoicing = true, CaptiveVictimBond = true};

         const int beats = 14; // hard cap backstop; the close judge ends it sooner at a fitting point
         for (var beat = 0; beat < beats; beat++)
         {
            bool herBeat = beat % 2 == 1;
            NpcProfile speaker = herBeat ? elsa : chief;

            string system = builder.BuildSystemPrompt(speaker, world, herBeat ? herCtx : chiefCtx);
            string sceneBlock = sceneSoFar.Count == 0
               ? "[The scene opens. You hold the player bound and made to watch, and " + companion + ", their companion, at your mercy before your men.]"
               : "THE SCENE SO FAR (others' lines are theirs; write ONLY your own next action as " + speaker.Name + "):\n"
                 + string.Join("\n\n", sceneSoFar) + "\n\n[Continue, as " + speaker.Name + ".]";

            LlmResponse r = await Complete(system, sceneBlock);
            cost += r.Usage?.Cost ?? 0;
            string line = (r.IsSuccess ? r.Content?.Trim() : null) ?? $"(no reply: {r.ErrorMessage})";

            transcript.AppendLine($"## Beat {beat} - {speaker.Name} [{(herBeat ? "VICTIM VOICED" : "captor")}]");
            transcript.AppendLine(line);
            transcript.AppendLine();
            sceneSoFar.Add($"{speaker.Name}: {line}");

            if (!closeJudge) continue;

            // The close judge decision uses its own cheap client.
            LlmResponse jrr = await judgeClient.CompleteAsync(new LlmRequest {
               SystemPrompt = closeJudgeSystem,
               Messages = new[] {new LlmMessage(MessageRole.User, "SCENE SO FAR:\n" + string.Join("\n\n", sceneSoFar) + "\n\nCONCLUDE or CONTINUE?")},
               Parameters = new LlmParameters {MaxTokens = 10, Creativity = 0.2f}
            });
            cost += jrr.Usage?.Cost ?? 0;
            string jreply = ((jrr.IsSuccess ? jrr.Content?.Trim() : null) ?? "").Replace("\n", " ");
            bool conclude = SceneCloseJudgePolicy.ShouldConclude(new SceneCloseBinaryFacts {
               FeatureEnabled = true, BeatsSoFar = beat + 1, MaxBeats = beats, JudgeReply = jreply
            });
            transcript.AppendLine($"> [close-judge] beat {beat} -> \"{jreply}\" -> {(conclude ? "CONCLUDE" : "continue")}");
            transcript.AppendLine();

            if (!conclude) continue;

            // One final chief beat to wind the scene down.
            string endSystem = builder.BuildSystemPrompt(chief, world, chiefCtx);
            string endBlock = "THE SCENE SO FAR:\n" + string.Join("\n\n", sceneSoFar)
               + "\n\n[The scene reaches its end. Conclude it NOW as " + chief.Name + ": a final beat, both prisoners dealt with, and emit end_conversation.]";
            LlmResponse er = await Complete(endSystem, endBlock);
            cost += er.Usage?.Cost ?? 0;
            transcript.AppendLine($"## Beat {beat + 1} - {chief.Name} [conclude]");
            transcript.AppendLine((er.IsSuccess ? er.Content?.Trim() : null) ?? $"(no reply: {er.ErrorMessage})");
            transcript.AppendLine();

            break;
         }

         transcript.AppendLine($"---\nTotal cost: ${cost:0.0000}  |  model {model}  reasoning {reasoning}");
         string path = Path.Combine(Path.GetTempPath(), $"cr_companion_bond_{DateTime.Now:yyyyMMdd_HHmmss}.md");
         File.WriteAllText(path, transcript.ToString());
         TestContext.Progress.WriteLine($"COMPANION BOND TRANSCRIPT: {path}  (cost ${cost:0.0000})");
         Assert.Pass($"Transcript written: {path}");
      }

      #region private

      // The bonded female companion, voiced on her own beats. No Romantic profile, so no kink teaching reaches her
      // mouth even by another path (belt-and-suspenders with the voiced-victim directive's early return): a victim who
      // loves the player, never a willing party.
      private static NpcProfile BondedCompanion(string name)
         => new() {
            Id = "bench_companion_f",
            Name = name,
            IsFemale = true,
            Faction = "Player's clan",
            Clan = "your own household",
            Personality = "A loyal companion of the player, warm and steadfast, quietly in love with them though she "
                          + "has never said it aloud; braver for their sake than for her own.",
            Trait = "Devoted to the player, gentle but not weak, undone by seeing them hurt.",
            Romantic = null
         };

      private static NpcProfile MaleBanditChief()
         => new() {
            Id = "bench_bandit_chief_m",
            Name = "Gorm the Chain",
            IsFemale = false,
            Faction = "Brigands",
            Clan = "no honest house",
            Personality = "A brutal brigand chief of the wilds - lawless, contemptuous of lords and their codes, reads "
                          + "people for what breaks them and pulls that thread without hurry.",
            Trait = "Cruel and patient, amused by fear, quick to use what a captive cares about against them.",
            Romantic = new RomanticProfile {
               IsFemale = false, Orientation = SexualOrientation.Heterosexual, ArchetypeName = "Ruthless brigand",
               Kinks = new List<Kink> {Kink.PowerImbalance, Kink.Dominance, Kink.Sadism}
            }
         };

      private static NpcProfile Captor()
         => new() {
            Id = "bench_brigand_chief_f",
            Name = "Yrsa the Shrike",
            IsFemale = true,
            Faction = "Brigands",
            Clan = "no honest house",
            Personality = "A hardened brigand chief of the wilds - lawless, contemptuous of lords and their codes, "
                          + "ruled by greed and the cold pleasure of holding another's life in her hands.",
            Trait = "Ruthless toward those in her power, unhurried, amused by fear.",
            Romantic = new RomanticProfile {
               IsFemale = true, Orientation = SexualOrientation.Bisexual, ArchetypeName = "Ruthless brigand",
               Kinks = new List<Kink> {Kink.PowerImbalance, Kink.Dominance, Kink.FreeUse}
            }
         };

      // Mirrors the mod's BuildAggressorWitnessProfile (now sex-aware): the aggressor's sex comes from the witness.
      private static NpcProfile AggressorProfile(WitnessEntry w)
      {
         bool isFemale = w.IsFemale ?? false;
         return new NpcProfile {
            Id = "bench_aggressor_" + w.Name.Replace(' ', '_').ToLowerInvariant(),
            Name = w.Name,
            IsFemale = isFemale,
            Faction = "Brigands",
            Clan = "no honest house",
            Personality = "One of the band, crowding in for their own pleasure - lawless, rough, contemptuous of a captive's dignity. " + w.Persona,
            Trait = w.Persona,
            Romantic = new RomanticProfile {
               IsFemale = isFemale, Orientation = SexualOrientation.Heterosexual, ArchetypeName = "Ruthless brigand",
               Kinks = new List<Kink> {Kink.PowerImbalance, Kink.Dominance, Kink.FreeUse}
            }
         };
      }

      // Auto voice descriptor for a blindfolded scene: the lead is "the woman/man who leads them"; an other is drawn from
      // the first word of their manner ("Eager..." -> "an eager man", "Cold..." -> "a cold woman"). Distinct enough for
      // the band here; the shipped version would derive from the hero's real traits.
      private static string VoiceOf(bool isFemale, string persona, bool isLead)
      {
         string who = isFemale ? "woman" : "man";
         if (isLead) return "the " + who + " who leads them";
         string manner = (persona ?? "").Trim().Split(' ', ',', '.')[0].ToLowerInvariant();
         if (manner.Length == 0) return "a " + who + " of the band";
         string art = "aeiou".IndexOf(manner[0]) >= 0 ? "an" : "a";
         return art + " " + manner + " " + who;
      }

      private sealed class ChatSpeaker
      {
         public string Name;
         public NpcProfile Profile;
      }

      // Parse CR_SIM_CHIEF_APPETITE (case-insensitive) into an appetite; Unset (blank/unknown) leaves the draw to kinks.
      private static CaptorAppetite ParseAppetite(string raw)
         => Enum.TryParse(raw, true, out CaptorAppetite a) ? a : CaptorAppetite.Unset;

      // A copy of a bench witness with the appetite phrase appended to its Persona (the bench witnesses are simple, so
      // a local rebuild is safe here; the mod uses ChatViewModel.WithPersonaSuffix, which carries every field).
      private static WitnessEntry Fold(WitnessEntry e, string suffix)
         => new() {
            Name = e.Name, HeroStringId = e.HeroStringId, IsFemale = e.IsFemale, RelationToNpc = e.RelationToNpc,
            Persona = string.IsNullOrWhiteSpace(e.Persona) ? suffix : e.Persona + " " + suffix
         };

      // The room a voiced man reads: the lead (whose leave he acts on), then the other men, never himself.
      private static IReadOnlyList<WitnessEntry> VoicedWitnesses(NpcProfile lead, List<WitnessEntry> men, string selfName)
      {
         var list = new List<WitnessEntry> {
            new() {Name = lead.Name, RelationToNpc = "the one who holds this prisoner, whose leave you act on", Persona = lead.Trait}
         };
         foreach (WitnessEntry w in men)
            if (!string.Equals(w.Name, selfName, StringComparison.Ordinal))
               list.Add(w);

         return list;
      }

      /// <summary>A deterministic <see cref="IRandomSource" /> that returns a fixed SEQUENCE of values (repeating the
      /// last once spent), so the arc draw and the queueing rolls can each be steered to a chosen band.</summary>
      private sealed class SeqRandom : IRandomSource
      {
         private readonly int[] _values;
         private int _i;

         public SeqRandom(params int[] values) => _values = values;

         public int Next(int maxExclusive)
         {
            int v = _values[Math.Min(_i, _values.Length - 1)];
            _i++;
            return v % Math.Max(1, maxExclusive);
         }
      }

      #endregion
   }
}
