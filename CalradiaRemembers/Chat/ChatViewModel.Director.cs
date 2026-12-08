// Code written by Gabriel Mailhot, 08/12/2026.
// THE DIRECTOR / OOC CHANNEL (3.0.1), increment 2: the wiring. Wendy (Discord 08/12/2026) found that [OOC: ...] answered
// off-screen questions ("what is the NPC doing while I sleep") reliably where an in-character look (+...+) wavered, because
// CR did not special-case [OOC:]: it reached the NPC's own model with its full context. The pillar turns [OOC: ...] into a
// first-class DIRECTOR query: a line that is only [OOC: your question] steps OUT of the scene and the story's omniscient
// voice answers it in the out-of-character colour, never as a beat. Like an observation, nothing of it enters the
// transcript, the characters' prompts or their memories. Unlike an observation, the director is NOT bound to the player's
// senses: it is grounded in the game facts the game readily has (the partner's clan and realm, war with the player, where
// the talk is) and the transcript tail, and it colours untracked private life (Gabriel's ruling) without inventing a game
// fact. Routed only on a WHOLE [OOC: ...] line; a line mixing speech and [OOC:] reaches the NPC as before. OFF by default
// (ModSettings.DirectorChannelEnabled) until it is verified in play to beat the plain [OOC: ...] line it replaces.
#region
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Perception;
using NpcMemoryService.Core.LlmClient;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;
#endregion
namespace CalradiaRemembers.Chat
{
   public sealed partial class ChatViewModel
   {
      /// <summary>A test may stand a stub director in for the real model client; null in play.</summary>
      internal static ILlmClient DirectorNarratorForDiagnostics;

      private bool _consultingDirector;

      /// <summary>True while a director query is out, so the self-test can see the channel is at work.</summary>
      internal bool IsConsultingDirectorForDiagnostics => _consultingDirector;

      /// <summary>A test may seed a line of talk, so the grounding the director reads (the transcript tail) can be checked.</summary>
      internal void AddTranscriptLineForDiagnostics(bool isPlayer, string name, string text)
         => RecordTranscript(isPlayer, name, isPlayer ? Hero.MainHero?.StringId : null, text);

      /// <summary>
      ///   Takes a whole-line <c>[OOC: ...]</c> off the ordinary send and answers it as the director, when the channel is on.
      ///   False for an ordinary line, for a line that only mixes <c>[OOC:]</c> with speech, or when the channel is off: those
      ///   reach the character as before.
      /// </summary>
      internal bool TryHandleDirectorQuery(string sent)
      {
         if (!ModSettings.DirectorChannelEnabled) return false;
         if (!DirectorQueryPolicy.IsDirectorQuery(sent)) return false;

         string question = DirectorQueryPolicy.Extract(sent);
         if (string.IsNullOrWhiteSpace(question)) return false;
         if (_consultingDirector) return true;

         InputText = "";
         _ = RunDirectorAsync(question);

         return true;
      }

      /// <summary>Shows the question, asks the director, shows the answer in the OOC colour; nothing is recorded anywhere.</summary>
      internal async Task RunDirectorAsync(string question)
      {
         _consultingDirector = true;
         ChatMessageViewModel waiting = null;
         try
         {
            _messages.Add(new ChatMessageViewModel(CrText.T("{=CR_CHAT_DirectorLine}You step out and ask the director:") + " " + question.Trim(), OocColor));
            waiting = new ChatMessageViewModel(CrText.T("{=CR_CHAT_DirectorWaiting}(the director considers...)"), OocColor);
            _messages.Add(waiting);
            ChatManager.ScrollToBottom();

            DirectorFacts facts = ReadDirectorFacts(question);
            ILlmClient narrator = DirectorNarratorForDiagnostics ?? NpcMemoryCampaignBehavior.Instance?.LlmServices?.LlmClient;
            string answer = null;
            string error = null;
            if (narrator == null) error = "no model client";
            else
            {
               var request = new LlmRequest {
                  SystemPrompt = DirectorPrompt.System(facts),
                  Messages = new[] {new LlmMessage(MessageRole.User, facts.Question)},
                  // A ceiling, not a target (the council's lesson): a reasoning model spends part of it thinking.
                  Parameters = new LlmParameters {MaxTokens = 1500, Creativity = 0.7f}
               };
               using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(Math.Max(15, ModSettings.LlmResponseTimeoutSeconds) + 10)))
               {
                  try
                  {
                     LlmResponse resp = await Task.Run(() => narrator.CompleteAsync(request, cts.Token)).ConfigureAwait(false);
                     if (resp is {IsSuccess: true}) answer = resp.Content?.Trim();
                     else error = resp?.ErrorMessage ?? "no result";
                  }
                  catch (Exception ex) { error = $"{ex.GetType().Name}: {ex.Message}"; }
               }
            }

            await MainThreadDispatcher.SwitchToMainThread();
            // Another window replaced this one while the call was out: nothing of it belongs there.
            if (ChatManager.ActiveViewModel != null && !ReferenceEquals(ChatManager.ActiveViewModel, this)) return;

            if (string.IsNullOrWhiteSpace(answer))
            {
               ModLog.Error($"[DIRECTOR] the query got no answer: {error ?? "empty"}");
               waiting.DisplayText = CrText.T("{=CR_CHAT_DirectorFailed}The director is silent; you may ask again.");
            }
            else
            {
               ModLog.Info($"[DIRECTOR] answered ({answer.Length} chars).");
               waiting.DisplayText = answer;
            }

            ChatManager.ScrollToBottom();
         }
         catch (Exception ex)
         {
            ModLog.Error($"[DIRECTOR] failed: {ex.GetType().Name}: {ex.Message}");
            if (waiting != null) waiting.DisplayText = CrText.T("{=CR_CHAT_DirectorFailed}The director is silent; you may ask again.");
         }
         finally
         {
            _consultingDirector = false;
         }
      }

      /// <summary>
      ///   The game facts the director may rely on (the partner's clan and realm, war with the player, where the talk is) and
      ///   the transcript tail. Beyond these it asserts no game fact; private colour it may add on its own (DirectorPrompt).
      /// </summary>
      internal DirectorFacts ReadDirectorFacts(string question)
      {
         Hero me = Hero.MainHero;
         var known = new List<string>();
         Hero partner = _npcHero;
         string partnerName = partner != null ? _npcName : null;

         if (partner != null)
         {
            if (partner.Clan != null)
               known.Add(partner.Clan.Kingdom != null
                            ? $"{_npcName} is of {partner.Clan.Name}, of the realm of {partner.Clan.Kingdom.Name}."
                            : $"{_npcName} is of {partner.Clan.Name}, of no realm.");

            try
            {
               IFaction mine = me?.MapFaction;
               IFaction theirs = partner.MapFaction;
               if (mine != null && theirs != null && mine != theirs && FactionManager.IsAtWarAgainstFaction(mine, theirs))
                  known.Add($"{_npcName}'s side is at war with yours.");
            }
            catch (Exception ex) { ModLog.Error($"[DIRECTOR] war state could not be read: {ex.GetType().Name}: {ex.Message}"); }

            string place = partner.CurrentSettlement?.Name?.ToString();
            if (!string.IsNullOrWhiteSpace(place)) known.Add($"This conversation is at {place}.");
         }

         // Third parties the player names in the question: the SAME knowledge-gated resolver the NPC prompts use, read from
         // the PLAYER's perspective, so whereabouts and ties come out as what the player has EARNED to know (What You Know,
         // knowledge packs, courier secrets), never free intel. Gabriel's ruling (08/12/2026): the director stays within
         // earned knowledge for game secrets. Prisoner status is a public fact and comes through plainly.
         try
         {
            string named = Mapping.ContextualNameResolver.Resolve(me, question, NpcMemoryCampaignBehavior.Instance?.GameStateBridge);
            if (!string.IsNullOrWhiteSpace(named)) known.Add(named.Trim());
         }
         catch (Exception ex) { ModLog.Error($"[DIRECTOR] the people named could not be read: {ex.GetType().Name}: {ex.Message}"); }

         List<string> talk = (_transcript?.Lines ?? new List<Logic.TranscriptLine>())
                             .Where(l => l != null && !string.IsNullOrWhiteSpace(l.Text))
                             .Select(l => (l.IsNarration ? "(narration)" : l.IsPlayer ? me?.Name?.ToString() ?? "You" : l.SpeakerName ?? "Someone") + ": " + l.Text.Trim())
                             .ToList();
         const int tail = 20;
         if (talk.Count > tail) talk = talk.Skip(talk.Count - tail).ToList();

         return new DirectorFacts {
            PlayerName = me?.Name?.ToString(),
            Question = question,
            PartnerName = partnerName,
            Known = known,
            RecentTalk = talk
         };
      }
   }
}
