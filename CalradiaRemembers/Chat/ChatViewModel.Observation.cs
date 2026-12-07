// Code written by Gabriel Mailhot, 06/12/2026.
// THE OBSERVATIONS (3.0.0). Gabriel 06/12/2026: "la possibilite de 'regarder' ou 'd'agir' sans que le NPC reponde... une
// commande comme +observer quelque chose+... la reponse du LLM ne devrait pas etre un beat de la conversation"; "le ++ ne
// devrait pas se melanger a la conversation"; "si le joueur utilise une observation ET une narration/action dans la meme
// replique, nous devrions afficher un textbox qui dit que seul l'observation sera envoye et que le reste est perdu.. le
// joueur pourra accepter ou annuler son appel pour modifier ensuite son texte". So a `+...+` line never reaches the
// characters: the perception narrator answers it from the scene sheet and the player's skills, in its own colour, and
// nothing of it enters the transcript, the characters' prompts or their memories. Works in the captive scenes too (the
// same window). Gabriel 07/12/2026 (3.0.1): in a tale's scene and in a council too. A tale's observation reads only what
// the scene shows anyone (AuthoredQuestPrompt.Seen), never a finding still to be found; a council's reads everyone at
// the table.
#region
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Chat;
using CalradiaRemembers.Logic.Perception;
using NpcMemoryService.Core.LlmClient;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.Library;
#endregion
namespace CalradiaRemembers.Chat
{
   public sealed partial class ChatViewModel
   {
      /// <summary>The observations' own colour: a cool grey-green, apart from speech (cream) and gestures (violet).</summary>
      internal const string ObservationColor = "#a8c4bcFF";

      /// <summary>Test seam: the narrator's client (null = the prose model's, like the composed opening).</summary>
      internal static ILlmClient ObservationNarratorForDiagnostics;

      /// <summary>
      ///   Test seam: asks the player about a mixed line (accept, cancel). The default shows the game's inquiry one frame later,
      ///   so it never opens inside the send handler.
      /// </summary>
      internal static Action<Action, Action> AskAboutMixedObservation { get; set; } = ShowMixedObservationInquiry;

      private bool _observing;

      /// <summary>True while an observation waits for its answer (cr.test observation).</summary>
      internal bool IsObservingForDiagnostics => _observing;

      /// <summary>Test seam (cr.test observation): makes this window a tale's scene, or none again with null. Opens nothing.</summary>
      internal void UseTaleSceneForDiagnostics(ExplorationSession session) => _exploration = session;

      /// <summary>How many lines the conversation's record holds (cr.test observation: an observation adds none).</summary>
      internal int TranscriptLineCountForDiagnostics => _transcript?.Lines?.Count ?? 0;

      /// <summary>
      ///   Takes an observation off the ordinary send: a pure `+...+` line is answered at once; a line mixing it with speech or a
      ///   gesture asks first. False for an ordinary line.
      /// </summary>
      internal bool TryHandleObservation(string sent)
      {
         PlayerMessageKind kind = PlayerTextLayoutPolicy.KindOf(sent);
         if (kind == PlayerMessageKind.Conversation) return false;

         string question = PlayerTextLayoutPolicy.ObservationPart(sent);
         if (string.IsNullOrWhiteSpace(question)) return false;
         if (_observing) return true;

         if (kind == PlayerMessageKind.Observation)
         {
            InputText = "";
            _ = RunObservationAsync(question);

            return true;
         }

         // Mixed: the box keeps the text until the player decides.
         AskAboutMixedObservation(() =>
         {
            if (ChatManager.ActiveViewModel != null && !ReferenceEquals(ChatManager.ActiveViewModel, this)) return;
            InputText = "";
            _ = RunObservationAsync(question);
         }, () => ModLog.Info("[OBSERVE] a mixed line was kept in the box to be edited."));

         return true;
      }

      /// <summary>Shows the question, asks the narrator, shows the answer; nothing is recorded anywhere.</summary>
      internal async Task RunObservationAsync(string question)
      {
         _observing = true;
         ChatMessageViewModel waiting = null;
         try
         {
            _messages.Add(new ChatMessageViewModel(CrText.T("{=CR_CHAT_ObserveLine}You observe:") + " " + question.Trim(), ObservationColor));
            // Gabriel 07/12/2026: without a sign that the senses are at work, "on a l'impression que le jeu a un probleme". The
            // waiting line becomes the answer, as an NPC's "(considering...)" becomes his words.
            waiting = new ChatMessageViewModel(CrText.T("{=CR_CHAT_ObserveWaiting}(observing...)"), ObservationColor);
            _messages.Add(waiting);
            ChatManager.ScrollToBottom();

            ObservationFacts facts = ReadObservationFacts(question);
            ILlmClient narrator = ObservationNarratorForDiagnostics ?? NpcMemoryCampaignBehavior.Instance?.LlmServices?.LlmClient;
            string answer = null;
            string error = null;
            if (narrator == null) error = "no model client";
            else
            {
               var request = new LlmRequest {
                  SystemPrompt = ObservationPrompt.System(facts),
                  Messages = new[] {new LlmMessage(MessageRole.User, ObservationPrompt.User(facts))},
                  // A ceiling, not a target: a reasoning model spends part of it thinking (the council's lesson, fkasad 26/09/2026).
                  Parameters = new LlmParameters {MaxTokens = 1500, Creativity = 0.6f}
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
               ModLog.Error($"[OBSERVE] the observation got no answer: {error ?? "empty"}");
               waiting.DisplayText = CrText.T("{=CR_CHAT_ObserveFailed}Nothing comes clear; you may look again.");
            }
            else
            {
               ModLog.Info($"[OBSERVE] answered ({answer.Length} chars).");
               waiting.DisplayText = answer;
            }

            ChatManager.ScrollToBottom();
         }
         catch (Exception ex)
         {
            ModLog.Error($"[OBSERVE] failed: {ex.GetType().Name}: {ex.Message}");
            // Never leave the waiting line hanging.
            if (waiting != null) waiting.DisplayText = CrText.T("{=CR_CHAT_ObserveFailed}Nothing comes clear; you may look again.");
         }
         finally
         {
            _observing = false;
         }
      }

      /// <summary>What the game knows as the player observes: the sheet, his skills, who is here, the last words.</summary>
      internal ObservationFacts ReadObservationFacts(string question)
      {
         Hero me = Hero.MainHero;
         var people = new List<ObservedPerson>();
         if (_councilScope != null)
         {
            // A council: everyone at the table, each read by their own nature; the dramaturge reads no one here.
            foreach (CouncilParticipantViewModel seat in _councilParticipants)
            {
               Hero h = string.IsNullOrEmpty(seat?.HeroStringId) ? null : Hero.FindFirst(x => x.StringId == seat.HeroStringId);
               if (h != null && h != me) people.Add(PersonOf(h, h.Name?.ToString(), null));
            }
         }
         else
         {
            ChatSpeaker main = MainSpeaker();
            // Only what the character lets show, never what it hides.
            if (main?.Hero != null) people.Add(PersonOf(main.Hero, main.Name ?? main.Hero.Name?.ToString(), string.IsNullOrWhiteSpace(_dramaState?.Showing) ? null : _dramaState.Showing));
         }

         IReadOnlyList<string> taleScene = null;
         try { taleScene = _exploration?.Seen?.Invoke(); }
         catch (Exception ex) { ModLog.Error($"[OBSERVE] the tale's scene could not be read: {ex.GetType().Name}: {ex.Message}"); }

         return new ObservationFacts {
            Question = question,
            PlayerName = me?.Name?.ToString(),
            Sheet = _exploration != null ? null : SceneSheetStore.SheetNow(),
            TaleScene = taleScene,
            PlayerScouting = me?.GetSkillValue(DefaultSkills.Scouting) ?? 0,
            PlayerCharm = me?.GetSkillValue(DefaultSkills.Charm) ?? 0,
            PlayerRoguery = me?.GetSkillValue(DefaultSkills.Roguery) ?? 0,
            IsNight = CampaignTime.Now.IsNightTime,
            PlayerIsCaptive = PlayerCaptivity.IsCaptive || IsCaptiveEncounter,
            People = people,
            RecentLines = (_transcript?.Lines ?? new List<Logic.TranscriptLine>())
                          .Where(l => l != null && !string.IsNullOrWhiteSpace(l.Text))
                          .Select(l => (l.IsNarration ? "(narration)" : l.IsPlayer ? me?.Name?.ToString() ?? "Player" : l.SpeakerName ?? "Someone") + ": " + l.Text.Trim())
                          .ToList()
         };
      }

      #region private

      private static ObservedPerson PersonOf(Hero hero, string name, string shows)
      {
         DayMoodNowOf(hero, out string mood);

         return new ObservedPerson {Name = name, Calculating = hero.GetTraitLevel(DefaultTraits.Calculating), Mood = mood, Shows = shows};
      }

      private static void DayMoodNowOf(Hero hero, out string words)
      {
         words = null;
         try
         {
            var day = Mapping.DayMoodReader.DrawDay(hero);
            NpcMemoryService.Core.Mood.DayMood? now = ConversationMood.NowFor(hero.StringId, day.Mood) ?? day.Mood;
            if (now == null || now == NpcMemoryService.Core.Mood.DayMood.Even) return;

            // "ShortTempered" -> "short tempered".
            words = string.Concat(now.Value.ToString().Select((c, i) => i > 0 && char.IsUpper(c) ? " " + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));
         }
         catch (Exception ex)
         {
            ModLog.Error($"[OBSERVE] the day's mood could not be read for {hero?.Name}: {ex.GetType().Name}: {ex.Message}");
         }
      }

      private static void ShowMixedObservationInquiry(Action accept, Action cancel)
         => MainThreadDispatcher.EnqueueForCampaign(() => InformationManager.ShowInquiry(new InquiryData(
               CrText.T("{=CR_CHAT_MixedObserveTitle}Only the observation is sent"),
               CrText.T("{=CR_CHAT_MixedObserveText}Your line mixes an observation (+...+) with words or a gesture. Only the observation will be sent, and the rest is lost. Send it anyway, or go back to edit your line?"),
               true, true, CrText.T("{=CR_CHAT_MixedObserveSend}Send the observation"), CrText.T("{=CR_CHAT_MixedObserveEdit}Edit my line"), accept, cancel), true));

      #endregion
   }
}
