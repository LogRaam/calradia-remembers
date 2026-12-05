// Code written by Gabriel Mailhot, 07/07/2026.
// Renamed from CaptiveSceneStager on 26/08/2026: it grew from the captive chat to host every CR conversation
// (captive, captor, plain forced meeting, companion audience, post-duel), so the name now reflects that.
// Open(ChatSceneRequest) is the SINGLE DOOR every map-originating CR chat enters, and it upholds the invariant
// that such a chat always opens over a live Mission, never as a bare overlay on the campaign map (which leaks
// VRAM and leaves a background that never repaints). The leaf opens on ChatManager (OpenForCaptorScene, ...)
// remain callable directly, but ONLY from a caller that is already inside a live conversation scene (a
// consequence run from within the running conversation, the captive-escape resume, the console harness); those
// self-certify the invariant. Everything that may run on the bare map goes through Open.

#region

using System;
using System.Collections.Generic;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Conversation;
using CalradiaRemembers.Logic.Duels;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

#endregion

namespace CalradiaRemembers.Chat
{
   /// <summary>
   ///   Opens every CR chat over a 3D conversation scene rather than over the world map. Call
   ///   <see cref="Open" /> (or one of the Stage* builders that wrap it) instead of a ChatManager leaf open; it
   ///   starts a conversation with the partner and, once the scene is loaded (polled by <see cref="Tick" /> from
   ///   the submodule's per-frame hook), opens the chat over it. Falls back to the direct open only when a scene
   ///   is already live (clean) or when there is no partner. At sea, where no scene can load, the conversation
   ///   WAITS FOR LANDFALL (StagingHostPolicy) rather than opening over the live naval map.
   /// </summary>
   public static class ChatSceneStager
   {
      // Fallback: if our intercept line never fires (another mod's start line won the token), open anyway once
      // the conversation has been live this long. ~1 second at 60 fps.
      private const int FallbackFrames = 60;

      // The two graces a staged meeting may be given, and WHY they differ, live in StagingGracePolicy: the
      // rule is about which engine call was made, so it belongs where it can be read against that call and
      // tested, not as a bare number inside a tick loop.

      // Frames to let the conversation scene render after our intercept line fires, so the chat opens over a
      // fully set-up mission screen rather than mid-transition.
      private const int SettleFrames = 3;

      // Close rings tried around the player to seat the companion beside them (a conversational distance, not a duel's).
      private static readonly float[] AudienceRingRadii = {2.5f, 3.5f, 4.5f, 6f};

      private static int _armedFrames;

      /// <summary>
      ///   True while the pending staging is waiting on an INTERIOR MISSION to load rather than on a map
      ///   conversation to register. Read only by <see cref="Tick" />, to pick which of the two graces above
      ///   applies; the two calls fail in different ways and on different clocks.
      /// </summary>
      private static bool _stagedByMissionController;
      private static int _fallbackFrames;
      private static bool _conversationStartTried;
      private static bool _lineReached;

      private static ChatSceneRequest _pending;
      private static int _settleFrames;

      // Conversations asked for at sea, received one at a time once the player is ashore (Windmolen, 28/09/2026).
      // Not saved: a save made at sea loses them, and the moment is simply missed (an envoy is held by its own
      // behaviour and does not come at sea in the first place).
      private static readonly List<ChatSceneRequest> _awaitingLandfall = new List<ChatSceneRequest>();

      /// <summary>StringId of a companion whose staged audience scene should bring them beside the player once its agents exist; null when none is pending.</summary>
      internal static string PendingAudienceCompanionId;

      /// <summary>True while a conversation scene is loading and the chat is waiting to open over it.</summary>
      public static bool IsStaging => _pending != null;

      /// <summary>Forgets a scene staged for a window that will never open (the game ended: lpsalce, 04/12/2026).</summary>
      internal static void Forget() => _pending = null;

      /// <summary>
      ///   True when the currently open chat sits over a mission this stager (or the council twin) opened but
      ///   whose conversation never started (the intercept line lost the "start" token to another mod): with no
      ///   conversation in progress, ChatManager.Close's EndConversation never runs, and it is the conversation
      ///   end that makes the engine tear a conversation mission down, so the player would be stranded in a
      ///   silent scene. Close consults and clears this to end that mission explicitly. Internal get/set: the
      ///   council stager arms it through its own OpenPending mirror.
      /// </summary>
      internal static bool StagedMissionNeedsEnd { get; set; }

      /// <summary>
      ///   Registers the intercept dialogue line: while a scene is staging, this line wins the conversation's
      ///   "start" token (priority above the vanilla first-meeting intro, so "Who are you?" never shows), and
      ///   its consequence hands the conversation over to the chat. Routes to a nonexistent output token so the
      ///   vanilla conversation idles silently behind the chat until ChatManager.Close ends it (the same proven
      ///   pattern as the normal "A word with you" flow).
      /// </summary>
      public static void Register(CampaignGameStarter starter)
      {
         starter.AddDialogLine(
            "cr_captive_stage_intercept",
            "start", "cr_captive_stage_hold",
            "{=CR_STAGER_HereYouAre}So. Here you are.",
            () => IsStaging
               && (_pending?.Kind == ChatSceneKind.VictimEncounter || _pending?.Kind == ChatSceneKind.CaptorScene),
            OnInterceptLineReached,
            200);

         // The same auto-open mechanism, for a plain (non-captive) forced meeting, e.g. a lord who rode out to
         // intercept the player. A neutral throwaway line wins "start" (covered by the chat within a few frames)
         // so the vanilla menu the player could dodge never shows.
         starter.AddDialogLine(
            "cr_intercept_stage_intercept",
            "start", "cr_captive_stage_hold",
            "{=CR_STAGER_AWordBefore}You. A word, before you go any further.",
            () => IsStaging && _pending?.Kind == ChatSceneKind.PlainConversation,
            OnInterceptLineReached,
            200);

         // A companion the player leads, asking for the audience: a courteous opener in their own voice. Gender-
         // neutral (it flashes for a few frames before the chat covers it, but never assumes the player's gender).
         starter.AddDialogLine(
            "cr_audience_stage_intercept",
            "start", "cr_captive_stage_hold",
            "{=CR_STAGER_MomentOfTime}A moment of your time, if I may.",
            () => IsStaging && _pending?.Kind == ChatSceneKind.CompanionAudience,
            OnInterceptLineReached,
            200);

         // A tale that began on the map: the player came to find them. A quiet line, covered by the chat within a few frames.
         starter.AddDialogLine(
            "cr_tale_meeting_stage_intercept",
            "start", "cr_captive_stage_hold",
            "{=CR_STAGER_OhItIsYou}Oh. It is you.",
            () => IsStaging && _pending?.Kind == ChatSceneKind.TaleMeeting,
            OnInterceptLineReached,
            200);

         // An envoy under a flag of truce: a neutral opener in his mouth, covered by the chat within a few frames.
         starter.AddDialogLine(
            "cr_envoy_stage_intercept",
            "start", "cr_captive_stage_hold",
            "{=CR_STAGER_FlagOfTruce}I come under a flag of truce, with a message from my lord.",
            () => IsStaging && _pending?.Kind == ChatSceneKind.EnvoyAudience,
            OnInterceptLineReached,
            200);

         // The meeting a briefing was for. The player asked for a moment and is coming back with his people;
         // the target has been waiting, so the opener is hers, not a fresh greeting.
         starter.AddDialogLine(
            "cr_briefed_return_intercept",
            "start", "cr_captive_stage_hold",
            "{=CR_STAGER_HadYourMoment}You have had your moment. Now, then.",
            () => IsStaging && _pending?.Kind == ChatSceneKind.BriefedReturn,
            OnInterceptLineReached,
            200);

         // The conversation that resumes right after a duel: a neutral opener wins "start" (covered by the chat
         // within a few frames), then the post-duel chat takes over with the victor's or the loser's own words.
         starter.AddDialogLine(
            "cr_postduel_stage_intercept",
            "start", "cr_captive_stage_hold",
            "{=CR_STAGER_MatterSettled}The matter is settled. Now hear me.",
            () => IsStaging && _pending?.Kind == ChatSceneKind.PostDuel,
            OnInterceptLineReached,
            200);
      }

      /// <summary>
      ///   THE SINGLE DOOR. Opens the chat described by <paramref name="request" /> over a live Mission. When a
      ///   scene is already live, the chat opens directly over it (clean: it repaints each frame). Otherwise a
      ///   conversation scene is staged first, so the chat never opens over the bare map. Every entry point that
      ///   may run on the map routes here rather than calling a ChatManager leaf open directly.
      /// </summary>
      public static void Open(ChatSceneRequest request)
      {
         if (request == null) return;

         StagingRoute route = StagingHostPolicy.Route(new StagingHostFacts {
            MissionLive = Mission.Current != null,
            PartnerConversationLive = request.Partner != null && Hero.OneToOneConversationHero == request.Partner,
            PlayerAtSea = MobileParty.MainParty?.IsCurrentlyAtSea == true,
            Invited = IsInvitation(request.Kind),
            OtherConversationLive = OtherConversationLive(request.Partner),
            AnotherSceneStaging = _pending != null,
            ScreenElsewhere = ScreenElsewhere()
         });

         // AN ANSWERED INVITATION WAITS ITS TURN (Lordfadooboo, Nexus, 21/10/2026: Zorika's word accepted in Sibir while
         // Radagos came up, "endless loading screen"; Maifailun, 22/10/2026: another mod's popup at the same time as
         // ours). The only check for a live conversation ran when the popup was RAISED; by the time it was answered
         // another conversation could be starting, and the door staged a second scene over it.
         if (route == StagingRoute.WaitForTheScreen)
         {
            WaitForTheScreen(request);

            return;
         }

         // AT SEA, WAIT FOR LANDFALL (Windmolen, Nexus, 28/09/2026: "the chat window opens but flickers a few
         // seconds and then my game crashes. The last time it was a naval move."). No conversation scene can load
         // on open water (the endless loading screen of 1.30.16), and the answer to that until 2.6.7 was to open
         // the chat straight over the naval map, which keeps ticking underneath: the one host this door exists to
         // refuse. Held here, it is received as soon as the player is ashore, over a scene like any other.
         if (route == StagingRoute.WaitForLandfall)
         {
            WaitForLandfall(request);

            return;
         }

         // A scene is already live: the chat opens cleanly over it, so there is nothing to stage. This is the
         // one generalization the door makes over the old per-path code (which only the companion audience did).
         if (Mission.Current != null)
         {
            OpenNow(request);

            return;
         }

         // THE SECOND HOST (13/09/2026). A Mission is not the only thing the chat can open over: a MAP
         // conversation is a live conversation with no Mission behind it, and the chat sits on it perfectly
         // well - it is what the companion briefing itself opened over, backdrop "MapConversation" on the map
         // screen. Reading only Mission.Current, this door concluded "nothing live" about a meeting the player
         // was standing in and STAGED one, which opens an interior mission from the campaign map: the native
         // crash of 13/09/2026, and before it the loading screen that went nowhere.
         //
         // Deliberately narrow: only when the live conversation is with THE VERY PERSON this request is for.
         // A live conversation with somebody else is not a host for this chat, it is a collision, and staging
         // remains the right answer there. That is why this asks about the partner rather than reusing the
         // stager's own looser "conversationActive" fallback (which is answering a different question: whether
         // a conversation IT started has registered yet).
         if (request.Partner != null && Hero.OneToOneConversationHero == request.Partner)
         {
            ModLog.Info($"[STAGE] {request.Kind}: a map conversation with {request.Partner.Name} is already "
                      + "live; opening over it rather than staging a scene.");
            OpenNow(request);

            return;
         }

         // Nothing live behind us (the world map or a settlement menu): stage a scene so the chat opens over a
         // rendered mission, never the bare map (the VRAM-leak / ghost-pixel class).
         BeginStagedConversation(request);
      }

      /// <summary>
      ///   Builds a VICTIM captive encounter request and stages it. <paramref name="captor" /> is the real captor
      ///   hero (nemesis / lord); <paramref name="portraitCharacter" /> is the fallback troop face for a faceless
      ///   bandit captor. One of them must be non-null to load a scene; otherwise the door opens directly.
      /// </summary>
      public static void StageCaptiveEncounter(
         Hero captor,
         NpcProfile captorProfile,
         List<WitnessEntry> witnesses,
         bool isCollective,
         CaptiveSceneIntent intent,
         CharacterObject portraitCharacter = null,
         Hero victimCompanionHero = null,
         bool playerCoerced = false)
      {
         Open(new ChatSceneRequest {
            Kind = ChatSceneKind.VictimEncounter,
            Partner = captor,
            Profile = captorProfile,
            PortraitCharacter = portraitCharacter,
            // A captor with a field party attaches the scene to it; a captor with none (or a bandit) attaches to
            // whichever party is actually holding the player prisoner, or to the place holding them in its dungeon.
            AttachParty = captor?.PartyBelongedTo?.Party ?? Hero.MainHero?.PartyBelongedToAsPrisoner?.MobileParty?.Party ?? captor?.CurrentSettlement?.Party,
            Captive = new CaptiveScenePayload {
               Witnesses = witnesses,
               IsCollective = isCollective,
               Intent = intent,
               VictimCompanion = victimCompanionHero,
               PlayerCoerced = playerCoerced
            }
         });
      }

      /// <summary>
      ///   Builds a PLAYER-AS-CAPTOR request (the inversion: <paramref name="prisonerHero" /> is the player's own
      ///   prisoner) and stages it over the same VRAM-safe scene as <see cref="StageCaptiveEncounter" />. Prefer
      ///   this over <see cref="ChatManager.OpenForCaptorScene" /> whenever a real prisoner is involved; the leaf
      ///   open remains fine for a caller already inside a live conversation scene and for the console harness.
      /// </summary>
      public static void StageCaptorScene(
         Hero prisonerHero,
         NpcProfile prisonerProfile,
         CaptiveSceneIntent intent = CaptiveSceneIntent.Interrogation)
      {
         Open(new ChatSceneRequest {
            Kind = ChatSceneKind.CaptorScene,
            Partner = prisonerHero,
            Profile = prisonerProfile,
            // The prisoner has no party of their own (they are held IN the player's), so the scene attaches to
            // whichever PartyBase is actually holding them captive.
            AttachParty = prisonerHero?.PartyBelongedToAsPrisoner ?? PartyBase.MainParty,
            Captive = new CaptiveScenePayload {Intent = intent}
         });
      }

      /// <summary>
      ///   Builds a PLAIN (non-captive) forced meeting with <paramref name="lord" /> (a lord who rode out to
      ///   intercept the player, a fief audience) and stages it. Opens the ordinary CR conversation chat
      ///   AUTOMATICALLY over a VRAM-safe scene, so the player cannot dodge the meeting by backing out of a
      ///   vanilla menu. The interception opener is consumed when the chat's context is built.
      /// </summary>
      /// <summary>
      ///   Stages an envoy's audience (prisoner exchange, increment 3): no hero, <paramref name="portrait" /> (a troop of
      ///   the lord's people) is the one in the shot, and the scene attaches to the player's own party, since the envoy
      ///   came to him. Falls back to the direct open like every staged kind when no scene can load.
      /// </summary>
      public static void StageEnvoyAudience(string envoyName, CharacterObject portrait, EnvoyAudience envoy)
      {
         Open(new ChatSceneRequest {
            Kind = ChatSceneKind.EnvoyAudience,
            Partner = null,
            PortraitCharacter = portrait,
            AttachParty = PartyBase.MainParty,
            Envoy = envoy,
            EnvoyName = envoyName
         });
      }

      /// <summary>A written tale that began on the map: the conversation with its giver, who travels with the player.</summary>
      public static void StageTaleMeeting(Hero giver)
      {
         Open(new ChatSceneRequest {
            Kind = ChatSceneKind.TaleMeeting,
            Partner = giver,
            // The giver rides in the player's own party, as a companion does.
            AttachParty = giver?.PartyBelongedTo?.Party ?? PartyBase.MainParty
         });
      }

      public static void StagePlainConversation(Hero lord)
      {
         Open(new ChatSceneRequest {
            Kind = ChatSceneKind.PlainConversation,
            Partner = lord,
            // A road pursuer rides a field party; a fief audience target (a notable, a lady, a garrisoned lord
            // with no field party) has none, so attach the scene to the settlement they stand in.
            AttachParty = lord?.PartyBelongedTo?.Party ?? lord?.CurrentSettlement?.Party
         });
      }

      /// <summary>
      ///   Builds a COMPANION AUDIENCE request (a companion the player already leads asks for a word) and stages
      ///   it over the same VRAM-safe scene as the captive paths. Prefer this over
      ///   <see cref="ChatManager.OpenForCompanionAudience" />: opening the audience over the suspended map left
      ///   hidden sub-panels (Memories/Compose) painting ghost pixels, because nothing repaints behind them. Over
      ///   a staged scene the overlay redraws each frame, and the companion stands present in the shot.
      /// </summary>
      public static void StageCompanionAudience(
         Hero companion, NpcProfile profile, CompanionAudienceReason reason, bool landed, string topicDetail = null)
      {
         Open(new ChatSceneRequest {
            Kind = ChatSceneKind.CompanionAudience,
            Partner = companion,
            Profile = profile,
            // A companion rides in the player's own party, so the scene attaches to the main party.
            AttachParty = companion?.PartyBelongedTo?.Party,
            Audience = new CompanionAudiencePayload {Reason = reason, Landed = landed, TopicDetail = topicDetail}
         });
      }

      /// <summary>
      ///   Builds the BRIEFED-RETURN request: the meeting the player asked leave for, reopened with the
      ///   companions he drew aside already at his side.
      ///   <para>
      ///     Staged rather than opened directly, for the reason every other map-side entry is staged: the
      ///     briefing chat is closed and the conversation the player left was ENDED by the engine's own
      ///     close_window token, so there is nothing left to ride on. Staging also picks the map path from the
      ///     settlement path, which is not a nicety - staging a map conversation from inside a settlement
      ///     crashed natively (see StageOverSettlement).
      ///   </para>
      /// </summary>
      public static void StageBriefedReturn(Hero target, List<Hero> briefed)
         => Open(BuildBriefedReturn(target, briefed));

      /// <summary>
      ///   The request a briefed return stages, built apart from staging it. Separated so the live sweep can
      ///   assert WHAT the return asks for without a mission actually loading: the scene is the part only play
      ///   can prove, the request is the part that can be wrong quietly.
      /// </summary>
      public static ChatSceneRequest BuildBriefedReturn(Hero target, List<Hero> briefed)
         => new() {
            Kind = ChatSceneKind.BriefedReturn,
            Partner = target,
            AttachParty = target?.PartyBelongedTo?.Party ?? target?.CurrentSettlement?.Party,
            BriefedCompanions = briefed
         };

      /// <summary>
      ///   Builds a POST-DUEL request (the conversation that resumes right after a fought duel) and stages it.
      ///   <paramref name="opponent" /> is the surviving foe (duels are non-lethal); <paramref name="playerWon" />
      ///   colours the scene (the NPC concedes or prevails). <paramref name="priorConversation" /> is the exchange
      ///   that led to the duel, seeded into the new chat so it resumes seamlessly (null from a console-forced duel).
      /// </summary>
      public static void StagePostDuel(
         Hero opponent, NpcProfile profile, bool playerWon, DuelReason reason, Hero courtedHero, ConversationTranscript priorConversation)
      {
         Open(new ChatSceneRequest {
            Kind = ChatSceneKind.PostDuel,
            Partner = opponent,
            Profile = profile,
            // The opponent stands where they fought: attach to their field party, or to the settlement if they have none.
            AttachParty = opponent?.PartyBelongedTo?.Party ?? opponent?.CurrentSettlement?.Party,
            SeedTranscript = priorConversation,
            PostDuel = new PostDuelPayload {PlayerWon = playerWon, Reason = reason, CourtedHero = courtedHero}
         });
      }

      /// <summary>
      ///   Pumped every frame from the submodule. Once the conversation scene is loaded (a Mission is live) and
      ///   the chat is not already open, opens the chat over the scene. Fail-soft: any error opens directly so
      ///   the encounter is never lost.
      /// </summary>
      public static void Tick()
      {
         ReceiveOneAwaitingLandfall();
         if (_pending == null) return;
         if (ChatManager.IsOpen)
         {
            // SAID OUT LOUD (Lordfadooboo, 2.5.8: "i enter a city and it says (companion) wants to talk to
            // you, i say yes, and nothing happens"). This drop was silent, and a silent drop on this path is
            // indistinguishable from the popup never having been answered. If IsOpen is ever TRUE wrongly -
            // the ghost-layer class this mod has already been bitten by once - the staged scene dies here and
            // nothing whatever is written down.
            ModLog.Info($"[CHAT STAGE {_pending.Kind}] dropped: the chat is already open, so something else "
                      + "claimed this scene first.");
            // ALWAYS-ON, because the two men who reported this could not see the line above it: logging is
            // off by default on Nexus, so the mod's whole account of what became of their answer was written
            // where they would never read it. This one sentence is what turns the next report into a fix.
            ModLog.Notice("a conversation was already open, so the private word you accepted was dropped. "
                        + "If no window appeared at all, cr.reset clears a stuck one.");
            // Dropped, not heard: nothing the yes promised is spent, so the companion asks again (EnjoyingHydra).
            ChatManager.AudiencePromises.Break(_pending.Partner?.StringId);
            _pending = null;

            return;
         }

         // Primary path: our intercept line fired, meaning the conversation is set up and displaying. Give the
         // screen a few frames to settle, then open the chat over the loaded scene.
         if (_lineReached)
         {
            if (++_settleFrames < SettleFrames) return;
            OpenPending("intercept line");

            return;
         }

         // Fallback: the conversation is live (scene loading/loaded) but our line never fired (another mod's
         // start line may have won the token). Open anyway after a grace period so the encounter is never lost.
         // A conversation with SOMEONE ELSE is not ours (Lordfadooboo, 21/10/2026): read as ours, it kept the bound
         // below from ever firing, so the watchdog that exists to un-jam a staging was blind in the collision itself.
         bool conversationActive = (Hero.OneToOneConversationHero != null || Mission.Current != null) && !OtherConversationLive(_pending.Partner);

         // The STATE that says the call failed, checked before the conversation-active guard below: a
         // successful OpenMapConversation registers its conversation immediately and only then loads a
         // scene, so "the call returned and no conversation exists" IS the failure, not a slow load. React
         // to that rather than to a stopwatch: it fires in a fraction of a second instead of ten, and it
         // cannot mistake a slow scene load on a tired machine for a failure, because a slow load has
         // already set the conversation by this point.
         // TWO CALLS ARRIVE HERE AND ONLY ONE OF THEM REGISTERS AT ONCE. The grace above is reasoned about
         // OpenMapConversation, whose success is observable in a few frames. The settlement twin calls
         // CreateAndOpenMissionController, which has an interior scene to load first, so "the call returned
         // and no conversation exists" is its normal state for most of a second. Judging that by a rule
         // written for the other call declares a healthy staging dead in a sixth of a second, opens the chat
         // over the town menu, and lets the arriving scene carry it off: the player answers the popup and
         // nothing appears. Both paths keep a bound; they do not share a clock.
         int grace = StagingGracePolicy.FramesFor(_stagedByMissionController);

         if (!conversationActive && ++_armedFrames >= grace)
         {
            ModLog.Error(_stagedByMissionController
                            ? "[STAGE] the interior scene never came up; opening directly so the staging cannot jam every later meeting."
                            : "[STAGE] OpenMapConversation registered no conversation; opening directly so the staging cannot jam every later meeting.");
            OpenPending("nothing was ever staged");

            return;
         }

         if (!conversationActive) return;
         if (++_fallbackFrames < FallbackFrames) return;

         // Gabriel's play test (08/10/2026): in the town square the game never began the conversation with the staged
         // person, the chat opened with none, and he walked off. Begin it ourselves, once, as the game does when one
         // clicks on someone: our intercept line then fires and the chat opens over a real conversation.
         Agent partnerAgent = PartnerAgent(_pending.Partner);
         if (StagingGracePolicy.ShouldStartTheConversation(new StagedStartFacts {
                WaitingOnAnInteriorScene = _stagedByMissionController, ConversationLive = Hero.OneToOneConversationHero != null,
                PartnerInTheScene = partnerAgent != null, AlreadyTried = _conversationStartTried
             }))
         {
            _conversationStartTried = true;
            _fallbackFrames = 0;
            try
            {
               SandBox.Conversation.MissionLogics.MissionConversationLogic logic = Mission.Current?.GetMissionBehavior<SandBox.Conversation.MissionLogics.MissionConversationLogic>();
               if (logic != null)
               {
                  logic.StartConversation(partnerAgent, false);
                  ModLog.Info($"[CHAT STAGE {_pending.Kind}] the game began no conversation with {_pending.Partner?.Name}; began it.");

                  return;
               }
            }
            catch (Exception ex) { ModLog.Error($"[CHAT STAGE] beginning the conversation failed: {ex.GetType().Name}: {ex.Message}"); }
         }

         OpenPending("fallback (intercept line never fired)");
      }

      /// <summary>The staged person's agent in the live scene, or null.</summary>
      private static Agent PartnerAgent(Hero partner)
      {
         if (partner == null || Mission.Current == null) return null;
         foreach (Agent a in Mission.Current.Agents)
            if (a?.Character is CharacterObject co && co.HeroObject == partner && a.IsActive())
               return a;

         return null;
      }

      /// <summary>
      ///   Run from the Mission.AfterStart postfix (agents now exist): a staged interior conversation opens the
      ///   mission with the other party as the talk-to character, but the intercept-line hijack skips the
      ///   vanilla walk-up, leaving them at their spawn point out of view while the player stands at the scene
      ///   entrance. Teleport them to a reachable spot beside the player so the meeting reads as a face-to-face.
      ///   <para>
      ///     Applies to every staged kind that hijacks the walk-up, not only a companion audience - the case
      ///     mysticwolf92 reported (14/09/2026) was a FIEF audience, staged as PlainConversation.
      ///   </para>
      ///   No-op unless one is pending; fail-soft (on any trouble they simply stay where the engine put them).
      ///   One-shot: the pending id is consumed here.
      /// </summary>
      public static void PlaceAudienceCompanionIfPending(Mission mission)
      {
         string id = PendingAudienceCompanionId;
         PendingAudienceCompanionId = null; // one-shot, whatever happens below

         if (string.IsNullOrEmpty(id) || mission?.MainAgent == null) return;

         try
         {
            Agent companion = null;
            foreach (Agent a in mission.Agents)
               if (a?.Character is CharacterObject co && co.HeroObject?.StringId == id)
               {
                  companion = a;

                  break;
               }

            if (companion == null) return; // the engine did not place them; nothing to reposition

            if (TryFindPointNearPlayer(mission.Scene, mission.MainAgent.GetWorldPosition(), out Vec3 dest))
            {
               companion.TeleportToPosition(dest);
               ModLog.Info($"[AUDIENCE STAGE] brought {companion.Name} beside the player for the audience.");
            }
         }
         catch (Exception ex) { ModLog.Info($"[AUDIENCE STAGE] could not place the companion ({ex.GetType().Name}); left where they stand."); }
      }

      /// <summary>
      ///   Drops every conversation held for landfall, receiving none. Called when a campaign starts or loads: a held
      ///   request carries heroes of the campaign it was asked in, and must never be received in another.
      /// </summary>
      public static void ForgetAwaitingLandfall()
      {
         _awaitingLandfall.Clear();
         _awaitingTheScreen.Clear();
         _lastSeenAtSea = CampaignTime.Zero; // another campaign's clock means nothing here
      }

      /// <summary>Test seam (cr.test all): how many conversations are held for landfall.</summary>
      internal static int DebugAwaitingLandfallCount => _awaitingLandfall.Count;

      /// <summary>Test seam (cr.test all): holds <paramref name="request" /> for landfall exactly as the door does at sea.</summary>
      internal static void DebugWaitForLandfall(ChatSceneRequest request) => WaitForLandfall(request, announce: false);

      /// <summary>Test seam (cr.test all): drops every held conversation, receiving none.</summary>
      internal static void DebugClearAwaitingLandfall() => ForgetAwaitingLandfall();

      /// <summary>Test seam (cr.test all): how many answered invitations wait for the screen.</summary>
      internal static int DebugAwaitingTheScreenCount => _awaitingTheScreen.Count;

      /// <summary>Test seam (cr.test all): the route the door would take for <paramref name="request" /> right now.</summary>
      internal static StagingRoute DebugRouteFor(ChatSceneRequest request, bool otherConversationLive)
         => StagingHostPolicy.Route(new StagingHostFacts {
            MissionLive = Mission.Current != null,
            PartnerConversationLive = request.Partner != null && Hero.OneToOneConversationHero == request.Partner,
            PlayerAtSea = MobileParty.MainParty?.IsCurrentlyAtSea == true,
            Invited = IsInvitation(request.Kind),
            OtherConversationLive = otherConversationLive || OtherConversationLive(request.Partner),
            AnotherSceneStaging = _pending != null,
            ScreenElsewhere = ScreenElsewhere()
         });

      /// <summary>Test seam (cr.test all): holds <paramref name="request" /> for the screen exactly as the door does.</summary>
      internal static void DebugWaitForTheScreen(ChatSceneRequest request) => WaitForTheScreen(request);

      #region private

      // When the player's party was last seen at sea: a held conversation waits for the landing to settle (CarolusIV).
      private static CampaignTime _lastSeenAtSea = CampaignTime.Zero;

      /// <summary>Holds <paramref name="request" /> until the player is ashore, once per kind and person, and says so.</summary>
      private static void WaitForLandfall(ChatSceneRequest request, bool announce = true)
      {
         bool alreadyHeld = _awaitingLandfall.Exists(r => r.Kind == request.Kind && r.Partner == request.Partner && r.EnvoyName == request.EnvoyName);
         if (!alreadyHeld) _awaitingLandfall.Add(request);

         string who = request.Partner?.Name?.ToString() ?? request.EnvoyName ?? "Someone";
         ModLog.Info($"[CHAT STAGE {request.Kind}] the player is at sea, where no conversation scene can load: {who} waits for landfall{(alreadyHeld ? " (already waiting)" : "")}.");
         if (announce && !alreadyHeld) ModLog.Notice($"{who} will speak with you once you make landfall.");
      }

      // An invitation answered while another conversation held the screen, with where and when it was answered.
      private sealed class HeldForTheScreen
      {
         internal ChatSceneRequest Request;
         internal CampaignTime HeldAt;
         internal string SettlementId;
      }

      // Invitations answered while the screen was taken, received one at a time once it is free (Lordfadooboo). Not
      // saved, like the landfall list: a save made in that moment simply misses the word, and the person asks again.
      private static readonly List<HeldForTheScreen> _awaitingTheScreen = new List<HeldForTheScreen>();

      /// <summary>The kinds the player was invited to and answered, which can wait their turn (StagingHostFacts.Invited).</summary>
      private static bool IsInvitation(ChatSceneKind kind)
         => kind is ChatSceneKind.PlainConversation or ChatSceneKind.CompanionAudience or ChatSceneKind.EnvoyAudience or ChatSceneKind.TaleMeeting;

      /// <summary>A conversation with someone other than <paramref name="partner" /> is live or starting.</summary>
      private static bool OtherConversationLive(Hero partner)
      {
         ConversationManager manager = Campaign.Current?.ConversationManager;
         if (manager == null) return false;

         bool anyLive = Hero.OneToOneConversationHero != null || manager.IsConversationFlowActive || manager.IsConversationInProgress;

         return anyLive && (partner == null || Hero.OneToOneConversationHero != partner);
      }

      /// <summary>The screen is neither the campaign map (its menus included) nor a live scene: something else is on its way in.</summary>
      private static bool ScreenElsewhere()
         => Mission.Current == null && GameStateManager.Current?.ActiveState is not MapState && Campaign.Current != null;

      private static string SettlementHere() => MobileParty.MainParty?.CurrentSettlement?.StringId ?? "";

      /// <summary>Holds an answered invitation until the screen is free, once per kind and person, and says so in the log.</summary>
      private static void WaitForTheScreen(ChatSceneRequest request)
      {
         bool alreadyHeld = _awaitingTheScreen.Exists(h => h.Request.Kind == request.Kind && h.Request.Partner == request.Partner && h.Request.EnvoyName == request.EnvoyName);
         if (!alreadyHeld) _awaitingTheScreen.Add(new HeldForTheScreen {Request = request, HeldAt = CampaignTime.Now, SettlementId = SettlementHere()});

         string who = request.Partner?.Name?.ToString() ?? request.EnvoyName ?? "Someone";
         ModLog.Info($"[CHAT STAGE {request.Kind}] another conversation holds the screen (with {Hero.OneToOneConversationHero?.Name?.ToString() ?? "no hero"}, "
                   + $"staging: {_pending != null}, state: {GameStateManager.Current?.ActiveState?.GetType().Name ?? "none"}): {who} waits for it{(alreadyHeld ? " (already waiting)" : "")}.");
      }

      /// <summary>Receives the oldest invitation held for the screen once it is free; lets it go when stale.</summary>
      private static void ReceiveOneAwaitingTheScreen()
      {
         if (_awaitingTheScreen.Count == 0) return;

         bool mayReceive = StagingHostPolicy.MayReceiveWaiting(new LandfallFacts {
            PlayerAtSea = MobileParty.MainParty?.IsCurrentlyAtSea == true,
            MissionLive = Mission.Current != null,
            ConversationLive = Hero.OneToOneConversationHero != null || Campaign.Current?.ConversationManager?.IsConversationFlowActive == true,
            ChatOpen = ChatManager.IsOpen,
            AnotherSceneStaging = _pending != null,
            HoursAshore = double.MaxValue, // on land: no landing to settle
            EncounterStarting = PlayerEncounter.Current != null && !PlayerEncounter.InsideSettlement,
            ScreenElsewhere = ScreenElsewhere()
         });
         if (!mayReceive) return;

         HeldForTheScreen held = _awaitingTheScreen[0];
         _awaitingTheScreen.RemoveAt(0);
         ChatSceneRequest request = held.Request;
         string who = request.Partner?.Name?.ToString() ?? request.EnvoyName ?? "Someone";

         bool worth = StagingHostPolicy.StillWorthReceiving(new ScreenHoldFacts {
            HoursHeld = (CampaignTime.Now - held.HeldAt).ToHours, StillWhereAnswered = held.SettlementId == SettlementHere()
         });
         bool able = request.Partner == null || Mapping.ActionGate.Allows(request.Partner, Logic.ActionKind.HeldScene);
         if (!worth || !able)
         {
            ModLog.Info($"[CHAT STAGE {request.Kind}] the word {who} asked for is let go ({(able ? "the moment has passed" : "they can no longer meet")}).");
            // Not heard: nothing the yes promised is spent, so they ask again (as when a staging is dropped).
            ChatManager.AudiencePromises.Break(request.Partner?.StringId);

            return;
         }

         ModLog.Info($"[CHAT STAGE {request.Kind}] the screen is free: receiving the word {who} asked for.");
         Open(request);
      }

      /// <summary>Receives the oldest conversation held for landfall once the player is ashore and the screen is free.</summary>
      private static void ReceiveOneAwaitingLandfall()
      {
         // Pumped every frame, the main menu included: no campaign, no clock to read (CampaignTime.Now threw there and
         // the game would not start, 05/10/2026).
         if (Campaign.Current == null) return;

         bool atSea = MobileParty.MainParty?.IsCurrentlyAtSea == true;
         if (atSea) _lastSeenAtSea = CampaignTime.Now;
         ReceiveOneAwaitingTheScreen();
         if (_awaitingLandfall.Count == 0) return;

         bool mayReceive = StagingHostPolicy.MayReceiveWaiting(new LandfallFacts {
            PlayerAtSea = MobileParty.MainParty?.IsCurrentlyAtSea == true,
            MissionLive = Mission.Current != null,
            ConversationLive = Hero.OneToOneConversationHero != null,
            ChatOpen = ChatManager.IsOpen,
            AnotherSceneStaging = _pending != null,
            HoursAshore = _lastSeenAtSea == CampaignTime.Zero ? double.MaxValue : (CampaignTime.Now - _lastSeenAtSea).ToHours,
            EncounterStarting = PlayerEncounter.Current != null && !PlayerEncounter.InsideSettlement
         });
         if (!mayReceive) return;

         ChatSceneRequest request = _awaitingLandfall[0];
         _awaitingLandfall.RemoveAt(0);

         // A person who died or was taken in the meantime is not received; an envoy has no hero and always is. A prisoner
         // is received when the player holds him: a conversation with the player's own captive is exactly that
         // (Gabriel, 30/09/2026: the captive rule must never block talking to a prisoner).
         bool takenBySomeoneElse = request.Partner is {IsPrisoner: true}
                                   && request.Partner.PartyBelongedToAsPrisoner != MobileParty.MainParty?.Party;
         if (request.Partner != null && (!Mapping.ActionGate.Allows(request.Partner, Logic.ActionKind.HeldScene) || takenBySomeoneElse))
         {
            ModLog.Info($"[CHAT STAGE {request.Kind}] {request.Partner.Name} is no longer able to meet; the landfall meeting is dropped.");

            return;
         }

         ModLog.Info($"[CHAT STAGE {request.Kind}] ashore: receiving the conversation held for landfall.");
         Open(request);
      }

      /// <summary>
      ///   Staging core: opens a map conversation with the request's partner (their <see cref="ChatSceneRequest.AttachParty" />
      ///   for scene attachment) and arms the pending state <see cref="Tick" /> polls; falls back to the direct
      ///   (unstaged) open when there is no partner to converse with, no <see cref="Campaign.ConversationManager" />,
      ///   or the conversation fails to start. Inside a settlement it hands off to the interior-mission twin.
      /// </summary>
      private static void BeginStagedConversation(ChatSceneRequest request)
      {
         CharacterObject partner = request.Partner?.CharacterObject ?? request.PortraitCharacter;

         if (partner == null || Campaign.Current?.ConversationManager == null)
         {
            ModLog.Info($"[CHAT STAGE {request.Kind}] no conversation partner available, opening directly on the map.");
            OpenNow(request);

            return;
         }

         // Never ask the engine for a conversation scene while the player is at sea: there is no scene for open
         // water and the load never completes (two player reports on v1.30.16). Open() holds such a request for
         // landfall before it gets here (2.6.7); this is the safety net should anything call in another way.
         if (MobileParty.MainParty?.IsCurrentlyAtSea == true)
         {
            WaitForLandfall(request);

            return;
         }

         // Inside a settlement, never a MAP conversation: vanilla never starts one there (in-settlement talks
         // ride the settlement's own scene), and tearing that untested engine state down a frame after
         // ChatManager.Close crashes NATIVELY (player reports CarolusIV/Windmolen, 2026-08-25/26: a hard crash
         // on LEAVING an NPC-requested private audience, nothing in the log, still present on v2.2.4). Stage the
         // settlement's own interior mission instead, so the chat still gets a live Mission behind it (never the
         // bare map/menu overlay, the ghost-pixels class) and the close becomes the proven keep-talk one.
         if (PlayerEncounter.InsideSettlement)
         {
            BeginSettlementMissionConversation(request, partner);

            return;
         }

         try
         {
            var playerData = new ConversationCharacterData(CharacterObject.PlayerCharacter, PartyBase.MainParty);
            var partnerData = new ConversationCharacterData(partner, request.AttachParty);

            _pending = request;
            _lineReached = false;
            _settleFrames = 0;
            _fallbackFrames = 0;
            _conversationStartTried = false;
            _armedFrames = 0;
            _stagedByMissionController = false; // this path waits on a conversation, not on a scene
            StagedMissionNeedsEnd = false;
            Campaign.Current.ConversationManager.OpenMapConversation(playerData, partnerData);
            ModLog.Info($"[CHAT STAGE {request.Kind}] conversation started with {partner.StringId}; awaiting the scene to load.");
         }
         catch (Exception ex)
         {
            ModLog.Error($"[CHAT STAGE {request.Kind}] OpenMapConversation failed: {ex.GetType().Name}: {ex.Message}, opening directly on the map.");
            _pending = null;
            OpenNow(request);
         }
      }

      /// <summary>
      ///   The settlement twin of <see cref="BeginStagedConversation" /> (player reports CarolusIV/Windmolen,
      ///   2026-08-25/26: staging a MAP conversation from inside a settlement crashes natively when the chat
      ///   closes; vanilla never does that). Opens the settlement's OWN interior mission with the partner as the
      ///   talk-to character, the same engine path vanilla uses from settlement menus (the retirement retreat,
      ///   the arena, the alley quests): the conversation starts in the scene, our intercept line fires there
      ///   exactly like over the map, and ending it returns the player to the settlement menu, never ejecting
      ///   them from town. Falls back to the direct open only when no usable location/encounter exists or the
      ///   open throws.
      /// </summary>
      private static void BeginSettlementMissionConversation(ChatSceneRequest request, CharacterObject partner)
      {
         // A companion asking for a private word belongs in the TAVERN, not the lord's hall (their audience is a
         // personal matter, not court business); everyone else keeps the hall/centre.
         bool preferTavern = request.Kind == ChatSceneKind.CompanionAudience;
         Location location = ResolveAudienceLocation(preferTavern, partner?.HeroObject);

         if (location == null || PlayerEncounter.LocationEncounter == null)
         {
            ModLog.Info($"[CHAT STAGE {request.Kind}] no interior location available in this settlement, opening directly.");
            OpenNow(request);

            return;
         }

         try
         {
            _pending = request;
            _lineReached = false;
            _settleFrames = 0;
            _fallbackFrames = 0;
            _conversationStartTried = false;
            _armedFrames = 0;
            _stagedByMissionController = true; // this path waits on an interior scene, which takes its time
            StagedMissionNeedsEnd = false;
            // Remember whom to bring beside the player once the scene's agents exist. The reason is in the
            // line above this one: our intercept line hijacks the conversation's "start" token, which SKIPS
            // the vanilla walk-up, so the engine leaves both parties at their spawn points - the player at the
            // scene entrance and the person who asked for him somewhere else entirely.
            //
            // That hijack is shared by every staged kind, but until 14/09/2026 only a COMPANION audience was
            // brought over. mysticwolf92: "When someone asks to speak with me in a town/castle it places me in
            // the scene at the entrance but nowhere close to the NPC that wants to talk to me." He is
            // describing a FIEF audience, which stages as PlainConversation, so the one line that fixes this
            // had been excluding his case by name.
            //
            // The captive kinds are left out deliberately: those scenes are arranged by their own director,
            // and dropping a prisoner at arm's length from their captor is a staging decision that belongs to
            // it, not to this general remedy.
            PendingAudienceCompanionId = request.Kind is ChatSceneKind.CompanionAudience
                                                      or ChatSceneKind.PlainConversation
                                                      or ChatSceneKind.PostDuel
                                                      or ChatSceneKind.BriefedReturn
               ? partner?.HeroObject?.StringId
               : null;
            PlayerEncounter.LocationEncounter.CreateAndOpenMissionController(location, null, partner, null);
            ModLog.Info($"[CHAT STAGE {request.Kind}] interior mission opening at {location.StringId} with {partner.StringId}; awaiting the scene to load.");
         }
         catch (Exception ex)
         {
            ModLog.Error($"[CHAT STAGE {request.Kind}] interior mission open failed: {ex.GetType().Name}: {ex.Message}, opening directly.");
            _pending = null;
            OpenNow(request);
         }
      }

      /// <summary>
      ///   The interior location an in-settlement staged scene opens at: the lord's hall of a town or castle,
      ///   the village center of a village, the tavern as a last resort (every town has one). Null when the
      ///   settlement exposes no usable interior (a hideout camp, an exotic custom settlement), which the caller
      ///   turns into the direct-open fallback. Internal so the council stager reuses the exact same pick.
      /// </summary>
      internal static Location ResolveAudienceLocation(bool preferTavern = false, Hero partner = null)
      {
         LocationComplex complex = LocationComplex.Current;

         if (complex == null) return null;

         // Gabriel's play test (08/10/2026): a post-duel conversation with a notable opened in the lord's hall, where he
         // never stands, so the game's conversation with him never began and the chat opened without him. Where the
         // game places the character comes first (AudienceLocationPolicy); the former order stands in.
         string where = null;
         try { where = partner == null ? null : complex.GetLocationOfCharacter(partner)?.StringId; }
         catch (Exception ex) { ModLog.Error($"[CHAT STAGE] where {partner?.Name} stands could not be read: {ex.GetType().Name}: {ex.Message}"); }

         string id = AudienceLocationPolicy.Choose(new AudienceLocationFacts {
            WhereTheCharacterIs = where, PreferTavern = preferTavern,
            Available = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(complex.GetListOfLocations(), l => l.StringId))
         });
         if (where != null) ModLog.Info($"[CHAT STAGE] {partner?.Name} stands in '{where}'; the scene opens at '{id}'.");

         return id == null ? null : complex.GetLocationWithId(id);
      }

      /// <summary>A reachable navmesh point a conversational distance from the player, rung around them; false when none is standable.</summary>
      private static bool TryFindPointNearPlayer(Scene scene, WorldPosition centre, out Vec3 dest)
      {
         dest = default;
         if (scene == null) return false;

         Vec2 origin = centre.AsVec2;

         for (var j = 0; j < 8; j++)
         {
            double angle = 2.0 * Math.PI * j / 8.0;

            foreach (float r in AudienceRingRadii)
            {
               var target = new Vec2(origin.x + r * (float) Math.Cos(angle), origin.y + r * (float) Math.Sin(angle));

               WorldPosition candidate = centre;
               candidate.SetVec2(target);

               if (candidate.GetNavMesh() == UIntPtr.Zero) continue; // a wall or a building, not standable

               dest = candidate.GetGroundVec3();

               return true;
            }
         }

         return false;
      }

      /// <summary>Consequence of the intercept line: the conversation is ready; the tick opens the chat next frame.</summary>
      private static void OnInterceptLineReached()
      {
         _lineReached = true;
         ModLog.Info("[CHAT STAGE] intercept line reached, the conversation is ready for the chat.");
      }

      /// <summary>
      ///   The leaf dispatch: opens the actual chat for <paramref name="r" /> over whatever scene is now live
      ///   (staged or already-live) by routing to the matching ChatManager open. This is the only place the
      ///   leaf opens are reached from the door; direct callers of those leaves are the ones that already sit
      ///   inside a live conversation scene.
      /// </summary>
      private static void OpenNow(ChatSceneRequest r)
      {
         switch (r.Kind)
         {
            case ChatSceneKind.PlainConversation:
               // Open the ordinary CR conversation for the lord, exactly as clicking "A word with you." would, but
               // programmatically so the meeting cannot be dodged. OneToOneConversationHero is the lord here.
               NpcMemoryCampaignBehavior.Instance?.DialogFlow?.OpenChatForInterceptingHero(r.Partner);

               return;

            case ChatSceneKind.CaptorScene:
               ChatManager.OpenForCaptorScene(r.Partner, r.Profile, r.Captive?.Intent ?? CaptiveSceneIntent.Interrogation);

               return;

            case ChatSceneKind.CompanionAudience:
               // The DIRECT open: the choke that routed us here (ChatManager.OpenForCompanionAudience) stages, so
               // going back through it would re-arm the stager instead of opening the chat.
               ChatManager.OpenForCompanionAudienceDirect(r.Partner, r.Profile, r.Audience.Reason, r.Audience.Landed, r.Audience.TopicDetail);

               return;

            case ChatSceneKind.VictimEncounter:
               ChatManager.OpenForCaptiveEncounter(
                  r.Partner, r.Profile, r.Captive?.Witnesses, r.Captive?.IsCollective ?? false,
                  r.Captive?.Intent ?? CaptiveSceneIntent.Interrogation,
                  r.PortraitCharacter, r.Captive?.VictimCompanion, r.Captive?.PlayerCoerced ?? false);

               return;

            case ChatSceneKind.BriefedReturn:
               NpcMemoryCampaignBehavior.Instance?.DialogFlow?.OpenChatForBriefedReturn(
                  r.Partner, r.BriefedCompanions);

               return;

            case ChatSceneKind.EnvoyAudience:
               ChatManager.OpenForEnvoyAudienceDirect(r.EnvoyName, r.PortraitCharacter, r.Envoy);

               return;

            case ChatSceneKind.TaleMeeting:
               NpcMemoryCampaignBehavior.Instance?.DialogFlow?.OpenChatForTaleMeeting(r.Partner);

               return;

            case ChatSceneKind.PostDuel:
               ChatManager.OpenForPostDuel(
                  r.Partner, r.Profile, r.PostDuel?.PlayerWon ?? false,
                  r.PostDuel?.Reason ?? DuelReason.HonourAffront, r.PostDuel?.CourtedHero, r.SeedTranscript);

               return;

            default:
               // PostDuel and any future kind not yet wired: log rather than silently drop, so a missing branch
               // is visible instead of a scene that opens onto nothing.
               ModLog.Error($"[CHAT STAGE] no open wired for kind {r.Kind}; nothing opened.");
               ModLog.Notice("that meeting could not be opened. Nothing was lost but the moment; they will ask again.");

               return;
         }
      }

      private static void OpenPending(string via)
      {
         ChatSceneRequest request = _pending;
         _pending = null;
         _lineReached = false;
         _settleFrames = 0;
         _fallbackFrames = 0;
         _conversationStartTried = false;
         _armedFrames = 0;
         _stagedByMissionController = false;

         // If the chat opens over a mission whose conversation never started (the fallback path: our intercept
         // line lost the "start" token to another mod), no conversation exists for ChatManager.Close to end, and
         // it is the conversation end that makes the engine tear a conversation mission down. Flag the mission
         // as OURS so Close ends it explicitly instead of stranding the player in a silent scene.
         StagedMissionNeedsEnd = Mission.Current != null && Hero.OneToOneConversationHero == null;

         try
         {
            ModLog.Info($"[CHAT STAGE] opening the chat over the scene via {via} " +
                        $"(Mission.Current={Mission.Current != null}, " +
                        $"convoHero={Hero.OneToOneConversationHero?.Name?.ToString() ?? "none"}).");
            OpenNow(request);
         }
         catch (Exception ex)
         {
            ModLog.Error($"[CHAT STAGE] opening over scene failed: {ex.GetType().Name}: {ex.Message}");
         }
      }

      #endregion
   }
}
