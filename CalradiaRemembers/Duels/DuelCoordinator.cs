// Code written by Gabriel Mailhot, 22/07/2026.
// Duels pillar, task D: bridges the in-chat duel decision to the real duel mission and its map-side
// consequence, the same two-phase shape CaptiveEscapeCoordinator already validates. A mission cannot be
// opened from inside the chat screen, so the chat only ARMS a duel; this coordinator stages it once the
// chat has closed and the map is live again, then applies the finished fight's consequence on a LATER
// tick (the mission's own onDuelEnd callback fires just before the return to the map, while Mission.Current
// may still be non-null). Subscribed to TickEvent at session launch; the pending state is process-only (a
// duel never spans a save).

#region

using System;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Chat;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Conversation;
using CalradiaRemembers.Logic.Duels;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

#endregion

namespace CalradiaRemembers.Duels
{
   /// <summary>Bridges the in-chat duel decision to the real duel mission and its map-side consequence.</summary>
   public static class DuelCoordinator
   {
      // ── Armed from chat, consumed by Phase 1 ────────────────────────────────
      private static Hero _pendingOpponent;        // set when the chat arms a duel; null = nothing pending

      /// <summary>A duel is armed and waits for the chat to close.</summary>
      internal static bool IsArmed => _pendingOpponent != null;
      private static DuelReason _pendingReason;
      private static DuelKind _pendingKind;           // steel or fists (Gabriel, 28/10/2026: the duel is noble, the brawl a settling of scores)
      private static DuelVenue _pendingVenue;
      private static bool _pendingNpcIssuedChallenge; // true = the NPC called the player out (player must answer)
      private static int _pendingWitnessCount;
      private static Hero _pendingCourtedHero;      // only meaningful for DuelReason.CourtshipRivalry
      private static ConversationTranscript _pendingTranscript; // the chat that led to the duel, carried into the post-duel scene; null from the console
      private static int _pendingWager;                // gold staked at the challenge, both purses checked (Aporo, 18/11/2026); 0 = honour alone
      private static bool _endedSettlementMissionForStaging; // guards the once-only EndMission on the per-frame tick
      private static int _framesSinceMissionGone;             // frames since the last mission closed; the town square waits on it
      private static int _framesSinceChatClosed;              // frames since CR's chat closed; the town square waits on it too (Thoragoros1)

      // ── Fought, consumed by Phase 2 ──────────────────────────────────────────
      private static DuelResolution? _pendingResolution;
      private static Hero _outcomeOpponent;
      private static DuelReason _outcomeReason;
      private static DuelKind _outcomeKind;

      /// <summary>The kind of the fight being staged now, read by the missions that stage it (fists strip the weapons).</summary>
      internal static DuelKind StagedKind { get; private set; }

      /// <summary>The gold wager of the duel now being staged; 0 for honour alone.</summary>
      internal static int StagedWager { get; private set; }
      private static Hero _outcomeCourtedHero;
      private static int _outcomeWitnessCount;
      private static ConversationTranscript _outcomeTranscript; // survives to Phase 2 so the post-duel chat can resume the pre-duel conversation
      private static int _outcomeWager;

      /// <summary>
      ///   Arms a duel from the chat: stores the decision and returns immediately. Must NOT open anything
      ///   itself (a mission cannot be opened from inside the chat screen); <see cref="OnTick" /> stages it
      ///   once the chat has closed. <paramref name="npcIssuedChallenge" /> is true when the NPC called the
      ///   PLAYER out (the player must still answer, accept/refuse), false when the player called the NPC
      ///   out and the NPC has already accepted (the chat's own acceptance policy already ran).
      ///   <paramref name="courtedHero" /> is only meaningful for <see cref="DuelReason.CourtshipRivalry" />.
      /// </summary>
      public static void Arm(Hero opponent, DuelReason reason, DuelVenue venue, bool npcIssuedChallenge, int witnessCount, Hero courtedHero,
         ConversationTranscript transcript = null, DuelKind kind = DuelKind.Honour, int wager = 0)
      {
         _pendingOpponent = opponent;
         _pendingWager = wager > 0 ? wager : 0;
         _pendingReason = reason;
         _pendingKind = kind;
         _pendingVenue = venue;
         _pendingNpcIssuedChallenge = npcIssuedChallenge;
         _pendingWitnessCount = witnessCount;
         _pendingCourtedHero = courtedHero;
         // The conversation that led here, so the post-duel scene resumes it seamlessly (null from the console,
         // where no chat preceded the duel). A process reference: a duel never spans a save.
         _pendingTranscript = transcript;
         ModLog.Info($"[DUEL] armed from chat: opponent={opponent?.Name?.ToString() ?? "(null)"}, reason={reason}, " +
                     $"venue={venue}, npcIssuedChallenge={npcIssuedChallenge}, witnesses={witnessCount}, wager={_pendingWager}. Waiting for the chat to close.");
      }

      /// <summary>TickEvent handler (subscribed at session launch): stages the armed duel and, later, applies its outcome.</summary>
      public static void OnTick(float dt)
      {
         try
         {
            if (Campaign.Current == null) return;

            // Phase 2: the duel mission has ended -> apply the consequence on the live map.
            if (_pendingResolution.HasValue && Mission.Current == null)
            {
               DuelResolution resolution = _pendingResolution.Value;
               Hero opponent = _outcomeOpponent;
               DuelReason reason = _outcomeReason;
               DuelKind fightKind = _outcomeKind;
               Hero courtedHero = _outcomeCourtedHero;
               int witnessCount = _outcomeWitnessCount;
               ConversationTranscript transcript = _outcomeTranscript;
               int wager = _outcomeWager;
               _outcomeWager = 0;
               _pendingResolution = null;
               _outcomeOpponent = null;
               _outcomeCourtedHero = null;
               _outcomeTranscript = null;

               string wagerPaid = DuelOutcomeApplier.Apply(reason, resolution, opponent, courtedHero, witnessCount, fightKind, wager);
               if (wagerPaid != null)
               {
                  InformationManager.DisplayMessage(new InformationMessage(wagerPaid));
                  // Aporo (18/11/2026): the conversation after the fight knows the wager is paid, so no one asks for it again.
                  transcript?.Record(new TranscriptLine {SpeakerName = "Scene", SpeakerHeroId = opponent?.StringId, Text = wagerPaid, IsNarration = true});
               }

               // Self-esteem (30/09/2026): a duel with the player is won or lost in front of others.
               if (resolution == DuelResolution.PlayerWon) Standing.SelfEsteemService.Record(opponent, Logic.SelfEsteemEvent.DuelLostToPlayer);
               else if (resolution == DuelResolution.NpcWon) Standing.SelfEsteemService.Record(opponent, Logic.SelfEsteemEvent.DuelWonAgainstPlayer);

               // A duel actually FOUGHT resumes as a conversation: the loser hears the victor, and a victorious
               // player may press the beaten NPC for a favour. Only a real fight opens it (a forfeit was already
               // resolved dryly). Staged over a mission (never a bare map overlay), resuming the pre-duel chat.
               if ((resolution == DuelResolution.PlayerWon || resolution == DuelResolution.NpcWon)
                   && opponent != null && ModSettings.EnablePostDuelConversation)
               {
                  bool playerWon = resolution == DuelResolution.PlayerWon;
                  NpcProfile profile = NpcMemoryCampaignBehavior.Instance?.Store?.Get(opponent.StringId);
                  ChatSceneStager.StagePostDuel(opponent, profile, playerWon, reason, courtedHero, transcript);
               }

               return;
            }

            // A settlement conversation leaves the player in the town's walkabout LOCATION mission when the chat
            // closes, so Mission.Current never clears on its own and the duel would wait until the player left the
            // town by hand (player report: "closing the conversation just ended the conversation, no duel"). End
            // that location mission now so the duel can stage at the gates next tick. It never touches a field
            // battle: LocationComplex.Current is null on the open map, so this only fires inside a settlement.
            if (_pendingOpponent != null && !_pendingResolution.HasValue && !ChatManager.IsOpen
                && Mission.Current != null && Settlement.CurrentSettlement != null && LocationComplex.Current != null)
            {
               // This runs every FRAME now (OnApplicationTick), so end the mission exactly once and then wait for
               // it to finalize (Mission.Current stays non-null for a few frames); calling EndMission repeatedly
               // would be wrong. The flag clears once the mission is gone (below), letting Phase 1 stage.
               if (!_endedSettlementMissionForStaging)
               {
                  _endedSettlementMissionForStaging = true;
                  ModLog.Info("[DUEL] ending the settlement walkabout mission so the armed duel can stage.");
                  Mission.Current.EndMission();
               }

               return;
            }

            _endedSettlementMissionForStaging = false; // no settlement mission is holding us up now
            if (Mission.Current == null) _framesSinceMissionGone++;
            else _framesSinceMissionGone = 0;
            if (ChatManager.IsOpen) _framesSinceChatClosed = 0;
            else _framesSinceChatClosed++;

            // Phase 1: the chat has closed and no mission is running -> stage the duel exactly once.
            if (_pendingOpponent != null && Mission.Current == null && !ChatManager.IsOpen)
            {
               // The town square waits for the town menu to be back and settled (Zivkyn 23/09, Maifailun 29/09/2026:
               // crashes inside some settlements, not others; defensive, no log yet confirms it). Only a duel that
               // will be held in town waits; a long wait with no menu gives up and says so.
               bool inTown = DuelEligibilityResolver.PlayerCanFightADuelHere(Settlement.CurrentSettlement)
                             && MobileParty.MainParty?.IsCurrentlyAtSea != true;
               bool menuBack = Campaign.Current.CurrentMenuContext != null
                               && TaleWorlds.Core.Game.Current?.GameStateManager?.ActiveState is TaleWorlds.CampaignSystem.GameState.MapState;
               // Thoragoros1 (08/10/2026, reproduced by Gabriel): opened in the second the chat closed, while the game's map
               // conversation was still unwinding, the square crashed the engine loading the scene. It waits for that
               // conversation to be over, and counts its settling from the chat's close as well as the last mission's.
               bool gameConversation = Campaign.Current.ConversationManager?.IsConversationInProgress == true;
               var readiness = new SquareReadinessFacts {
                  TownMenuActive = menuBack, FramesSinceMissionEnded = _framesSinceMissionGone,
                  FramesSinceChatClosed = _framesSinceChatClosed, GameConversationOpen = gameConversation
               };
               if (inTown && !DuelStagingSupport.ReadyToOpenTheSquare(readiness))
               {
                  if (Math.Min(_framesSinceMissionGone, _framesSinceChatClosed) < GiveUpWaitingForTheTownFrames) return;

                  ModLog.Error($"[DUEL] the town menu never came back ({_framesSinceMissionGone} frames); the duel with {_pendingOpponent?.Name} is dropped.");
                  InformationManager.DisplayMessage(new InformationMessage(CrText.T("{=CR_DUEL_CouldNotStage}The duel with {OPPONENT} could not be staged here.", ("OPPONENT", _pendingOpponent?.Name))));
                  _pendingOpponent = null;
                  _pendingTranscript = null;

                  return;
               }

               if (inTown)
                  ModLog.Info($"[DUEL] the square opens: {_framesSinceChatClosed} frame(s) since the chat closed, "
                              + $"{_framesSinceMissionGone} since the last mission, the game's conversation over.");

               Hero opponent = _pendingOpponent;
               DuelReason reason = _pendingReason;
               StagedKind = _pendingKind;
               StagedWager = _pendingWager;
               _pendingWager = 0;
               bool npcIssuedChallenge = _pendingNpcIssuedChallenge;
               int witnessCount = _pendingWitnessCount;
               Hero courtedHero = _pendingCourtedHero;
               ConversationTranscript transcript = _pendingTranscript;
               _pendingOpponent = null; // one-shot, whichever way this turns out
               _pendingTranscript = null;

               // Resolve the venue from where the player stands NOW, not where they were when the duel was armed:
               // one who armed a duel in a town but has since walked out onto the map fights in the wilderness,
               // not a stale town duel whose guard fails silently (player report: "hit yes, nothing happened").
               bool atSea = MobileParty.MainParty?.IsCurrentlyAtSea == true;

               // The SAME test that decides whether the duel is offered at all, and it now really is the same
               // one. Two earlier readings of "can a duel be held here" disagreed about a player standing on
               // a town on the MAP: this one chose a town venue, which asks the engine to open an interior
               // from outside the walls, and it crashed loading the scene (yozakura12, 17 and 18/09/2026).
               DuelVenue venue = DuelVenuePolicy.Choose(
                  atSea, DuelEligibilityResolver.PlayerCanFightADuelHere(Settlement.CurrentSettlement));

               // The only unstageable case is at sea: tell the player rather than dropping it in silence.
               if (!DuelStagingSupport.CanStage(venue))
               {
                  InformationManager.DisplayMessage(new InformationMessage(
                     CrText.T("{=CR_DUEL_NowhereToHold}There is nowhere to hold a duel with {OPPONENT} out here; it must wait until you are ashore.", ("OPPONENT", opponent?.Name))));
                  ModLog.Info($"[DUEL] armed venue {venue} cannot be staged; cleared.");

                  return;
               }

               if (npcIssuedChallenge)
                  AskPlayerToAnswer(opponent, reason, venue, courtedHero, witnessCount, transcript);
               else
                  LaunchDuel(opponent, reason, venue, courtedHero, witnessCount, transcript);
            }
         }
         catch (Exception ex) { ModLog.Error($"[DUEL] coordinator tick failed: {ex.GetType().Name}: {ex.Message}"); }
      }

      /// <summary>About ten seconds at sixty frames: past this with no town menu, the duel is dropped rather than forced.</summary>
      private const int GiveUpWaitingForTheTownFrames = 600;

      #region private

      /// <summary>
      ///   The NPC called the player out: the player answers with the same accept/refuse inquiry shape
      ///   ModCheats.ForceDuelChallenge already uses. "Draw your sword" launches the fight; "Decline" records
      ///   a PlayerForfeited outcome (no blades crossed).
      /// </summary>
      private static void AskPlayerToAnswer(Hero opponent, DuelReason reason, DuelVenue venue, Hero courtedHero, int witnessCount,
         ConversationTranscript transcript)
      {
         bool brawl = StagedKind == DuelKind.Brawl;
         InformationManager.ShowInquiry(new InquiryData(
            brawl ? CrText.T("{=CR_DUEL_CalledOut}Called Out") : CrText.T("{=CR_DUEL_Challenge}A Challenge"),
            brawl
               ? CrText.T("{=CR_DUEL_BrawlAsk}{OPPONENT} wants to settle this with fists. Do you step outside?", ("OPPONENT", opponent.Name))
               : CrText.T("{=CR_DUEL_SteelAsk}{OPPONENT} demands satisfaction of you: only steel will answer this. Do you take up the challenge?", ("OPPONENT", opponent.Name)),
            true, true,
            brawl ? CrText.T("{=CR_DUEL_RaiseFists}Raise your fists") : CrText.T("{=CR_DUEL_DrawSword}Draw your sword"), CrText.T("{=CR_COMMON_Decline}Decline"),
            () => LaunchDuel(opponent, reason, venue, courtedHero, witnessCount, transcript),
            () =>
            {
               DuelOutcomeApplier.Apply(reason, DuelResolution.PlayerForfeited, opponent, courtedHero, witnessCount, StagedKind);
               InformationManager.DisplayMessage(new InformationMessage(brawl ? CrText.T("{=CR_DUEL_NoBlows}You would not trade blows with {OPPONENT}.", ("OPPONENT", opponent.Name)) : CrText.T("{=CR_DUEL_NoDraw}You would not draw on {OPPONENT}.", ("OPPONENT", opponent.Name))));
            }), true);
      }

      /// <summary>
      ///   Opens the duel at the armed venue and stashes what Phase 2 needs to apply the outcome once the
      ///   mission ends. The two venues are genuinely different missions, not two skins of one: the open field
      ///   spawns both fighters into a fresh battle scene, while the town injects the opponent into the living
      ///   town-centre crowd. They share only this callback, which is the point of keeping the outcome in
      ///   Phase 2 rather than in either mission.
      /// </summary>
      private static void LaunchDuel(Hero opponent, DuelReason reason, DuelVenue venue, Hero courtedHero, int witnessCount,
         ConversationTranscript transcript)
      {
         void Report(bool playerWon)
         {
            _outcomeOpponent = opponent;
            _outcomeReason = reason;
            _outcomeKind = StagedKind;
            _outcomeWager = StagedWager;
            _outcomeCourtedHero = courtedHero;
            _outcomeWitnessCount = witnessCount;
            _outcomeTranscript = transcript; // carried to Phase 2 so the post-duel chat resumes the pre-duel conversation
            _pendingResolution = playerWon ? DuelResolution.PlayerWon : DuelResolution.NpcWon;
         }

         string result = venue == DuelVenue.TownGates
            ? TownDuelBehavior.Arm(opponent, Report)
            : DuelMissionLauncher.StartWildernessDuel(opponent, Report);

         // Show the outcome of the launch to the player (a confirmation on success, or the reason on failure)
         // rather than only logging it: a silent no-op on "Draw your sword" was the reported bug.
         if (!string.IsNullOrWhiteSpace(result))
            InformationManager.DisplayMessage(new InformationMessage(result));

         ModLog.Info($"[DUEL] staging at {venue}: {result}");
      }

      #endregion
   }
}
