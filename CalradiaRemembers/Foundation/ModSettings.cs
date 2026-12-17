// Code written by Gabriel Mailhot, 01/07/2026.

#region

using System;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Chat;
using CalradiaRemembers.Logic.Companions;
using CalradiaRemembers.Logic.Marriage;
using CalradiaRemembers.Logic.Providers;
using CalradiaRemembers.Logic.Witnesses;
using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Foundation
{
   /// <summary>
   ///   Mod-wide settings façade. Sprint 16 backs <see cref="AdultContentLevel" /> with
   ///   the MCM menu (<see cref="CrSettings" />) so callers are unchanged; the sound
   ///   paths remain hard-coded fallbacks.
   /// </summary>
   public static class ModSettings
   {
      /// <summary>
      ///   How much of the romantic profile is injected into the LLM system prompt.
      ///   Read live from the MCM menu. Falls back to <c>Mature</c> (romance, nothing
      ///   explicit) when MCM has not loaded — the release-safe default, never Hardcore.
      /// </summary>
      public static AdultContentLevel AdultContentLevel
      {
         get
         {
            CrSettings s = CrSettings.Instance;

            if (s?.AdultContentLevel == null)
               return AdultContentLevel.Mature;

            switch (s.AdultContentLevel.Choice())
            {
               case "Off": return AdultContentLevel.Off;
               case "Explicit": return AdultContentLevel.Explicit;
               case "Hardcore": return AdultContentLevel.Hardcore;
               default: return AdultContentLevel.Mature;
            }
         }
      }

      /// <summary>
      ///   Whether a captor may, at their own deliberate choice deep in a Hardcore captive scene, end the
      ///   player's character for real (player request via the "AI Executes" mod, COUNCIL_ACTIONS.md 10.6).
      ///   Read live from the MCM menu; OFF by default, since this is IRREVERSIBLE: game over, or the
      ///   player's clan heir succeeds them. See <see cref="Logic.PlayerExecutionPolicy" /> for the full gate
      ///   the bridge re-checks before it ever calls KillCharacterAction.
      /// </summary>
      public static bool AllowCaptorExecutions => CrSettings.Instance?.AllowCaptorExecutions ?? false;

      /// <summary>Whether the chat shows the "report a problem" button (Gabriel, 14/11/2026: optional in MCM). On by default.</summary>
      public static bool ShowReportButton => CrSettings.Instance?.ShowReportButton ?? true;

      /// <summary>Whether each chat writes a conversation log as it closes (Gabriel, 28/11/2026). Off by default.</summary>
      public static bool WriteConversationLog => CrSettings.Instance?.WriteConversationLog ?? false;

      /// <summary>Whether some soldiers in battle are women, per women_in_ranks.json (Gabriel, 14/11/2026). On by default.</summary>
      public static bool WomenInRanks => CrSettings.Instance?.WomenInRanks ?? true;

      /// <summary>
      ///   Whether a lord may promise one of their own clan's fiefs, or a marriage into their house (or
      ///   themselves), as the delivered PRICE of a quest reward (COUNCIL_ACTIONS.md Partie 5, the "Caladog"
      ///   case). Read live from the MCM menu; OFF by default, which keeps the existing "never promise a fief
      ///   or marriage as the price of a task" guardrail fully intact. See
      ///   <see cref="CalradiaRemembers.Logic.Quests.QuestRewardGatePolicy" /> for the emission/payout gates this only unlocks, never
      ///   bypasses.
      /// </summary>
      public static bool AllowFiefAndMarriageQuestRewards => CrSettings.Instance?.AllowFiefAndMarriageQuestRewards ?? false;

      /// <summary>
      ///   When true, letter couriers are never intercepted: they stay un-auto-targeted AND no bandit band is
      ///   ever rolled against them (see CourierService.ScanForWaylayers). The total opt-out for a player who
      ///   never wants to lose a letter. Read live from the MCM menu; OFF by default, which keeps today's
      ///   vulnerable-courier behaviour (then subject to the distance-independent
      ///   <see cref="CalradiaRemembers.Logic.Letters.CourierWaylayPolicy.MaxWaylayAttemptsPerCourier" /> cap).
      /// </summary>
      public static bool InvulnerableCouriers => CrSettings.Instance?.InvulnerableCouriers ?? false;

      /// <summary>Riders carry letters to the player across the map; off, letters reach the box by their date (on without MCM).</summary>
      public static bool LetterRidersOnMap => CrSettings.Instance?.LetterRidersOnMap ?? true;

      /// <summary>A lord who holds the player may send for them to talk, at every content level (on without MCM).</summary>
      public static bool CaptorConversations => CrSettings.Instance?.CaptorConversations ?? true;

      /// <summary>A friend or relative at war with the player may spare the player's villages (on without MCM).</summary>
      public static bool RaidRestraint => CrSettings.Instance?.RaidRestraint ?? true;

      /// <summary>Extraordinary battles become legends that characters tell (on without MCM).</summary>
      public static bool Legends => CrSettings.Instance?.Legends ?? true;

      /// <summary>A married lord may take a hidden lover (Gabriel, 01/11/2026). Never at adult content Off.</summary>
      public static bool HiddenAffairs => CrSettings.Instance?.HiddenAffairs ?? true;

      /// <summary>Characters write to the player of their own accord; off, only the letters that matter still come (on without MCM).</summary>
      public static bool UnaskedLetters => CrSettings.Instance?.UnaskedLetters ?? true;

      /// <summary>How often characters may write of their own accord (Dutch [CHIM], 10/12/2026); one in five days without MCM.</summary>
      public static Logic.Letters.UnaskedLetterPace UnaskedLetterPace => CrSettings.Instance?.UnaskedLetterPace?.Choice() switch {
         "One in Ten Days" => Logic.Letters.UnaskedLetterPace.Rarely,
         "One in Two Days" => Logic.Letters.UnaskedLetterPace.Often,
         "No Limit" => Logic.Letters.UnaskedLetterPace.NoLimit,
         _ => Logic.Letters.UnaskedLetterPace.Balanced
      };

      /// <summary>Each letter is written as it reaches the box (SgtAlexGreen, 04/11/2026); off: written when opened.</summary>
      public static bool WriteLettersOnArrival => CrSettings.Instance?.WriteLettersOnArrival ?? false;


      /// <summary>
      ///   The chat window style chosen in the MCM menu ("Chat Window Style"), as its label ("Origin", "Dark Leather"),
      ///   or null when MCM has not loaded. <see cref="CrSettings" /> holds it; Chat's ChatManager.MenuSkinPrefab maps it
      ///   to a prefab, so the settings never name the chat's prefabs.
      /// </summary>
      public static string ChatSkinChoice => CrSettings.Instance?.ChatSkin?.Choice();

      /// <summary>
      ///   True when the MCM "Narrative style" is Novel (stage 5, Gabriel 28/11/2026): characters are taught quoted speech
      ///   and third-person gestures (PromptBuilder.EnableNovelStyle) and the chat reads and shows their lines that way
      ///   (NovelStylePolicy). Roleplay by default; with no MCM, Roleplay.
      /// </summary>
      public static bool NovelStyle => CrSettings.Instance?.NarrativeStyle?.Choice()?.StartsWith("Novel", System.StringComparison.Ordinal) == true;

      /// <summary>
      ///   When true, the companion-contentment loop runs (restlessness, audiences, farewell-letter
      ///   departures). When false the whole system is inert. Read live from the MCM menu; on by default.
      /// </summary>
      public static bool CompanionContentment => CrSettings.Instance?.CompanionContentment ?? true;

      /// <summary>The MCM "Prompt Profile" list (the Prompt Composer), filled and read by Mapping.PromptProfileService; null without MCM.</summary>
      public static MCM.Common.Dropdown<string> PromptProfile => CrSettings.Instance?.PromptProfile;

      /// <summary>When ON (default), the player can convene a council from a settlement menu and the campaign-map button; OFF hides those entry points (console still works).</summary>
      public static bool EnableCouncil => CrSettings.Instance?.EnableCouncil ?? true;

      /// <summary>When ON (default), the Balance of Power Strategic Assessment is an AI counsel from a companion/soldier; OFF (or alone) uses an offline summary.</summary>
      public static bool EnableStrategicAssessment => CrSettings.Instance?.EnableStrategicAssessment ?? true;

      /// <summary>
      ///   Whether an idle other-clan lord may ride IN the player's own party as a retainer (ride_with_me). Read
      ///   live from the MCM menu ("Lords can ride in your party"); ON by default (the party-screen/UI feel was
      ///   validated in-game 2026-08-11) and default-safe (treated as ON) when MCM has not loaded. See
      ///   <see cref="Retainer.RetainerBehavior.Enabled" />, which layers a session-only console override
      ///   (cr.retainer enable [on|off]) on top of this live default.
      /// </summary>
      public static bool EnableRideWithMe => CrSettings.Instance?.EnableRideWithMe ?? true;

      /// <summary>
      ///   Whether a fact a character invents may become a real rumour others can hear (Gabriel, 2026-09-12).
      ///   Falls back to FALSE rather than to the usual "on" default: this one writes permanent rows into the
      ///   player's save, so a settings screen that has not loaded yet must not be read as consent.
      /// </summary>
      public static bool EnableNpcWorldClaims => CrSettings.Instance?.EnableNpcWorldClaims ?? false;

      /// <summary>Whether another mod may send its own LLM requests through the player's CR connection (CrLlm). Default on.</summary>
      public static bool AllowOtherModsLlm => CrSettings.Instance?.AllowOtherModsLlm ?? true;

      /// <summary>
      ///   When ON (default), an NPC's end_conversation closes an ordinary Chatroom conversation (input locks,
      ///   Leave button). OFF leaves the chat open so the player keeps the last word and closes it themselves.
      ///   Captive/captor scenes ignore this: they always end on their own Continue/resume flow.
      /// </summary>
      public static bool NpcCanEndConversation => CrSettings.Instance?.NpcCanEndConversation ?? true;

      /// <summary>
      ///   When ON (default), a fought duel reopens as a conversation resuming what led to it (the loser concedes,
      ///   the victor presses their point); OFF ends a fought duel silently with only its consequences applied.
      ///   Read live from MCM, default-safe (treated as ON) when MCM has not loaded.
      /// </summary>
      public static bool EnablePostDuelConversation => CrSettings.Instance?.EnablePostDuelConversation ?? true;

      /// <summary>
      ///   Master switch for the whole jealousy system (the daily competition loop AND event-triggered
      ///   reactions). Read live from the MCM menu; ON by default, and default-safe (treated as ON) when MCM
      ///   has not loaded. When false, <see cref="Jealousy.JealousyBehavior" /> early-returns from its daily
      ///   tick and its marriage hook, so no jealousy of any kind ever fires.
      /// </summary>
      public static bool EnableJealousy => CrSettings.Instance?.EnableJealousy ?? true;

      /// <summary>
      ///   A clan's standing gives its one-time warm start to personal regard (see <see cref="Logic.ClanStandingSeedPolicy" />).
      ///   On by default.
      /// </summary>
      public static bool ClanStandingWarmsFirstMeetings => CrSettings.Instance?.ClanStandingWarmsFirstMeetings ?? true;

      /// <summary>
      ///   Whether a mercenary's (or fiefless vassal's) departure is judged by the realm's lords, the player's and the
      ///   game's companies alike (MCM "Mercenary departures are judged", default on; Fakade, 04/10/2026).
      /// </summary>
      public static bool JudgeMercenaryDepartures => CrSettings.Instance?.JudgeMercenaryDepartures ?? true;

      /// <summary>
      ///   Stolen Love pillar toggle, read live from the MCM menu. Off (default) keeps the shipped affair rule for
      ///   a married NPC; on turns the personality-gated seduction path on (see <see cref="Logic.SeductionEligibilityPolicy" />).
      /// </summary>
      public static bool EnableStolenLove => CrSettings.Instance?.EnableStolenLove ?? false;
      public static bool EnableTemptation => CrSettings.Instance?.EnableTemptation ?? false;

      /// <summary>Vassal war duty (Maifailun, Gabriel, 15/10/2026): off by default; gates what the ruler does, not the ledger.</summary>
      public static bool EnableWarDuty => CrSettings.Instance?.EnableWarDuty ?? false;

      /// <summary>Edicts by the world's lords (Gabriel, 21/10/2026: "les PNJ peuvent aussi"): off by default for the first build.</summary>
      public static bool EnableNpcEdicts => CrSettings.Instance?.EnableNpcEdicts ?? false;

      /// <summary>Lords play the realm's strategy against a realm grown too strong, and plot against houses grown too strong (30/10/2026). Off by default.</summary>
      public static bool EnableLordStrategy => CrSettings.Instance?.EnableLordStrategy ?? false;

      /// <summary>Days of war a sworn vassal may go without serving (clamped by WarDutyPolicy.Window).</summary>
      public static int WarDutyWindowDays => Logic.WarDuty.WarDutyPolicy.Window(CrSettings.Instance?.WarDutyWindowDays ?? Logic.WarDuty.WarDutyPolicy.DefaultWindowDays);

      /// <summary>The levy multiplier (1 = as designed), from the MCM percentage.</summary>
      public static double WarLevyScale => (CrSettings.Instance?.WarLevyScalePercent ?? 100) / 100.0;

      /// <summary>
      ///   Player violence (player request 2026-09-06): OFF by default, and it governs KILLING ONLY. Robbery and
      ///   assault are always available; while this is off, no exchange can end a character's life, whatever the
      ///   model narrates. Read by <see cref="Logic.Violence.ViolencePolicy.IsPermitted" /> at BOTH teaching and
      ///   execution time, so the prompt never dangles a deed the bridge would refuse. Defaults to false when MCM
      ///   is unavailable, which keeps the safe answer the safe one.
      /// </summary>
      public static bool AllowKillingCharacters => CrSettings.Instance?.AllowKillingCharacters ?? false;

      /// <summary>
      ///   Arrests and outlaws (Gabriel, 26/09/2026): OFF by default. Gates only what opens a case (a warrant, a
      ///   brigandage); a case already open runs to its end. Off when MCM is unavailable.
      /// </summary>
      public static bool EnableArrests => CrSettings.Instance?.EnableArrests ?? false;

      /// <summary>
      ///   The player-chosen base folder for prompt/style overrides (MCM), or "" for the default ModuleData/Custom.
      ///   Read by <see cref="Mapping.NarrativeLoader.CustomBaseFolder" /> so a player can keep their edits outside
      ///   the module and survive an update that replaces it (player report v1.33.5).
      /// </summary>
      public static string CustomFolderPath => CrSettings.Instance?.CustomFolderPath?.Trim() ?? "";

      /// <summary>
      ///   Player-chosen zoom factor for the Dark Leather (Manuscript) chat window ("Dark Leather Size (%)"),
      ///   read live from the MCM menu. 1.0 (100%) reproduces the shipped look; clamped to [0.8, 1.4] to match
      ///   the slider's own bounds even if a stale/edited config carries something outside them. Falls back to
      ///   1.0 when MCM has not loaded. No effect on the Origin skin (see Chat's <c>ChatManager</c>).
      /// </summary>
      public static float DarkLeatherScale
      {
         get
         {
            int pct = CrSettings.Instance?.DarkLeatherZoomPercent ?? 100;
            if (pct < 80) pct = 80;
            if (pct > 140) pct = 140;
            return pct / 100f;
         }
      }

      /// <summary>
      ///   How large the council (round-table) window is drawn, INDEPENDENTLY of the chat's Dark Leather size: the
      ///   council book is much wider than a chat window, so on a high-resolution screen it can overflow at the same
      ///   percent the chat fits at (player report, 2026-08-25). 1.0 (100%) is the shipped council size; clamped to
      ///   [0.6, 1.4] to match the slider even if a stale config carries something outside it; 1.0 when MCM has not
      ///   loaded. Applies to the NEXT council opened (the fixed book size is read when the window is built).
      /// </summary>
      public static float CouncilScale
      {
         get
         {
            int pct = CrSettings.Instance?.CouncilZoomPercent ?? 100;
            if (pct < 60) pct = 60;
            if (pct > 140) pct = 140;
            return pct / 100f;
         }
      }

      /// <summary>
      ///   The self-esteem falloff exponent (fkasad, 01/10/2026; Gabriel: an MCM slider): 0 keeps every gain whole, the
      ///   shipped 2 makes a gain worth a quarter half way up. Clamped to the menu's own 0..4; the shipped value when MCM
      ///   has not loaded.
      /// </summary>
      public static int SelfEsteemClimb
      {
         get
         {
            int v = CrSettings.Instance?.SelfEsteemClimb ?? SelfEsteemPolicy.DefaultClimbExponent;

            return v < 0 ? 0 : v > 4 ? 4 : v;
         }
      }

      /// <summary>The probability (0 to 1) that an act able to conceive does (MCM Conception Chance, 15% shipped).</summary>
      public static float ConceptionChance => ConceptionChancePolicy.Chance(CrSettings.Instance?.ConceptionChancePercent);

      /// <summary>
      ///   The regard a candidate must hold for a LOVE-MATCH marriage to be allowed (personal ledger OR vanilla
      ///   relation, whichever is higher), read live from the MCM menu. Lets a player soften the courtship (player
      ///   report 2026-08-25: reaching the shipped bar of 50 by conversation felt impossible). Defaults to and is
      ///   capped at the shipped bar (<see cref="CalradiaRemembers.Logic.Marriage.MarriageEligibility.MarriageEligibilityThreshold" />, 50) so
      ///   the setting can only make marriage EASIER, never harder (which also keeps the self-test's regard seed
      ///   valid); floored at 10 so a wedding is never entirely free. 50 when MCM has not loaded. The family's
      ///   blessing still opens a match below this bar (a political union), exactly as before.
      /// </summary>
      public static int MarriageRegardThreshold
      {
         get
         {
            int v = CrSettings.Instance?.MarriageRegardNeeded ?? MarriageEligibility.MarriageEligibilityThreshold;
            if (v < 10) v = 10;
            if (v > MarriageEligibility.MarriageEligibilityThreshold) v = MarriageEligibility.MarriageEligibilityThreshold;

            return v;
         }
      }

      /// <summary>
      ///   Progressive-regard model: in-game days for one step of a character's warmth resistance to relax (see
      ///   <see cref="RelationGate" />). Defaults to the shipped 7 when MCM has not loaded; clamped to a sane band
      ///   so a hand-edited config cannot absurdly stretch it. ZERO IS ALLOWED and means the cooldown is off: the
      ///   resistance never builds, so warmth costs the same on the hundredth conversation as on the first.
      /// </summary>
      public static int RegardDecayDays
      {
         get
         {
            int v = CrSettings.Instance?.RegardDecayDays ?? (int) RelationGate.DefaultDecayDays;
            // 0 is a real choice, not a broken config: it is the "cooldown off" the v2.5.1 changelog promised,
            // and clamping it to 1 is why no player could ever take it (FloatingMammal, 2026-09-10).
            if (v < 0) v = 0;
            if (v > 30) v = 30;

            return v;
         }
      }


      /// <summary>
      ///   How large the chat DIALOGUE TEXT is drawn, independently of the window size: since the window scale
      ///   scales the whole book (font included), text-per-line stayed constant however the player sized the
      ///   window (player report, 2026-08-25). This scales only the message font, so a smaller value fits more
      ///   words per line. Returned as a snapped 10% step in [70, 130] because the size reaches the widget as a
      ///   sized BRUSH NAME (see <see cref="SnapTextSizeStep" />); 100 when MCM has not loaded. Applies to the
      ///   next conversation (the brush name is read when each message binds).
      /// </summary>
      public static int ChatTextSizeStep => SnapTextSizeStep(CrSettings.Instance?.ChatTextSizePercent ?? 100);

      /// <summary>
      ///   How large the council (round-table) DIALOGUE TEXT is drawn, INDEPENDENTLY of the chat text size
      ///   above. Same snapping and apply-on-next-window semantics as <see cref="ChatTextSizeStep" />.
      /// </summary>
      public static int CouncilTextSizeStep => SnapTextSizeStep(CrSettings.Instance?.CouncilTextSizePercent ?? 100);

      /// <summary>
      ///   Brush.FontSize is NOT a valid Gauntlet bind target (binding it crashed the message list, revert
      ///   b55af7e), so the dialogue font size reaches the MessageText widget as a sized brush NAME, which IS
      ///   bindable (the letter brushes prove the pattern). Sized brushes exist only per 10% step
      ///   (GUI/Brushes/CalradiaRemembersChatText.xml), so the continuous MCM percent is snapped to the nearest
      ///   step after clamping to the slider's own [70, 130] bounds (a stale/edited config can carry anything).
      /// </summary>
      private static int SnapTextSizeStep(int pct)
      {
         if (pct < 70) pct = 70;
         if (pct > 130) pct = 130;
         return (int)Math.Round(pct / 10.0, MidpointRounding.AwayFromZero) * 10;
      }

      /// <summary>
      ///   Whether an NPC may stop the player over news that does not concern them
      ///   (<c>RecentMatterRegister.WorldGossip</c>). Off by default: see CrSettings for the three reports.
      ///   Nothing else about approaching is touched by it.
      /// </summary>
      public static bool NpcsRaiseWorldNews => CrSettings.Instance?.NpcsRaiseWorldNews ?? false;

      /// <summary>
      ///   Whether a character knows only their own corner of Calradia (tashmetu, 17/12/2026; SubjectReachPolicy). On by
      ///   default; off, every name the player gives is told to everyone, as before 3.0.5.
      /// </summary>
      public static bool LocalKnowledge => CrSettings.Instance?.LocalKnowledge ?? true;

      /// <summary>
      ///   Whether a conversation the player starts opens with the character setting the scene (Lordfadooboo, 21/10/2026).
      ///   On by default; with no MCM, on as well.
      /// </summary>
      public static bool CharactersSetTheScene => CrSettings.Instance?.CharactersSetTheScene ?? true;

      /// <summary>MCM "Your Description Replaces The Game's": the player's own appearance note is the whole description.</summary>
      public static bool YourDescriptionReplaces => CrSettings.Instance?.YourDescriptionReplaces ?? false;

      /// <summary>
      ///   Whether ordinary conversations carry the purple scene narration (1Enfant, Nexus, 16/11/2026). Read by the
      ///   prompt (PromptBuilder.EnableSceneNarration) and the chat (SceneNarrationPolicy). On by default; with no MCM, on.
      /// </summary>
      public static bool SceneNarration => CrSettings.Instance?.SceneNarration ?? true;

      /// <summary>
      ///   MCM "Composed opening scene" (Stage 3 of the group-scene plan, 28/11/2026): the scene opener's call becomes a composer
      ///   reading what the game knows, checked against the facts. Off by default; with no MCM, off.
      /// </summary>
      public static bool ComposedOpening => CrSettings.Instance?.ComposedOpening ?? false;

      /// <summary>
      ///   MCM "Voiced captive aggressors" (Gabriel, 30/11/2026): in a collective captive scene a stepped-up
      ///   secondary aggressor performs his own beat in his own voice, instead of the lead captor narrating him.
      ///   Off by default; with no MCM, off.
      /// </summary>
      public static bool VoicedCaptiveAggressors => CrSettings.Instance?.VoicedCaptiveAggressors ?? false;

      /// <summary>Whether a reply recalls the words of earlier talks (Goeth, 17/11/2026). Off by default; with no MCM, off.</summary>
      public static bool LongMemory => CrSettings.Instance?.LongMemory ?? false;

      /// <summary>
      ///   MCM "Lasting memory of meetings" (Stage 2 of the group-scene plan, 28/11/2026): a chat's close updates what the
      ///   character carries away from the player, and the prompt shows it. Off by default; with no MCM, off.
      /// </summary>
      public static bool MeetingMemory => CrSettings.Instance?.MeetingMemory ?? false;

      /// <summary>
      ///   MCM "Deeper characters" (Stage 4 of the group-scene plan, 28/11/2026): a character with no depth is given one, once,
      ///   in the background, and the prompt shows it. Off by default; with no MCM, off.
      /// </summary>
      public static bool GeneratedDepth => CrSettings.Instance?.GeneratedDepth ?? false;

      /// <summary>The most characters of earlier words one reply may recall (LongMemoryRecall budget).</summary>
      public static int LongMemoryBudget => CrSettings.Instance?.LongMemoryBudget ?? 4000;

      /// <summary>
      ///   A lord riding out to the player is held on course (on, the 2.6.8 behaviour Lordfadooboo asked for) or only
      ///   given the order, his own AI free to change its mind (off, as before; Fakade, 03/10/2026). On when MCM has
      ///   not loaded.
      /// </summary>
      public static bool LordsHoldTheirCourse => CrSettings.Instance?.LordsHoldTheirCourse ?? true;

      /// <summary>A conversation opens by asking which companions come along (off by default since 2.7.5: the Invite button does it).</summary>
      public static bool AskCompanionsAtStart => CrSettings.Instance?.AskCompanionsAtStart ?? false;

      /// <summary>
      ///   Request Private speaks a gesture to the character, who may clear onlookers or refuse (on, the default and the
      ///   behaviour before MCM loads); off clears the room silently, even onlookers who are not the player's own
      ///   (whiskeypatt, Discord 25/11/2026). Read by <see cref="CalradiaRemembers.Chat.ChatViewModel" />.PrivacyVerdict.
      /// </summary>
      public static bool RequestPrivateSpoken => CrSettings.Instance?.RequestPrivateSpoken ?? true;

      /// <summary>
      ///   The vanilla opening the engine just showed (the player's intro, the NPC's lines) is carried into the CR chat
      ///   as history and shown in the window (on, the default and the behaviour before MCM loads); off starts the chat
      ///   fresh without it (whiskeypatt, Discord 04/12/2026). Read by <see cref="CalradiaRemembers.Dialogue.LlmDialogFlow" />.
      /// </summary>
      public static bool SeedVanillaIntro => CrSettings.Instance?.SeedVanillaIntro ?? true;

      /// <summary>
      ///   A conversation's scene sheet (the place and what it holds) is drawn when the chat opens (on, the default and the
      ///   behaviour before MCM loads); off draws none and the player sets the scene (Thoragoros1, Nexus 10/12/2026). Read by
      ///   <see cref="CalradiaRemembers.Chat.SceneSheetStore" />.
      /// </summary>
      public static bool DrawSceneSheet => CrSettings.Instance?.DrawSceneSheet ?? true;

      /// <summary>
      ///   A line that is only <c>[OOC: ...]</c> steps out of the scene and the omniscient director answers it, instead of
      ///   reaching the character (Wendy, Discord 08/12/2026). Off by default, and off when MCM has not loaded, until it is
      ///   verified to beat the plain line it replaces. Read by <see cref="CalradiaRemembers.Chat.ChatViewModel" />.
      /// </summary>
      public static bool DirectorChannelEnabled => CrSettings.Instance?.DirectorChannelEnabled ?? false;

      /// <summary>Characters may offer a written tale (authored quests); on when MCM has not loaded. Off stops new offers only.</summary>
      public static bool AuthoredQuests => CrSettings.Instance?.AuthoredQuests ?? false;

      /// <summary>The world's initiative is Off: every system paces itself as before (Gabriel, 28/10/2026). Occasionally without MCM.</summary>
      public static bool WorldInitiativeOff => CrSettings.Instance?.WorldInitiativePace?.Choice() == "Off";

      /// <summary>
      ///   The director's settings (Gabriel, 28/10/2026): the pace's preset for the timing, or the player's own values in
      ///   Custom; the variety, expiry, letters' cost, urgent matters and the family weights apply at every pace. The
      ///   shipped Occasionally when MCM has not loaded.
      /// </summary>
      public static Logic.Initiative.InitiativeSettings WorldInitiative
      {
         get
         {
            CrSettings s = CrSettings.Instance;
            string pace = s?.WorldInitiativePace?.Choice();
            Logic.Initiative.InitiativeSettings timing = pace switch {
               "Rarely" => Logic.Initiative.WorldInitiativePolicy.Preset(Logic.Initiative.InitiativePace.Rarely),
               "Often" => Logic.Initiative.WorldInitiativePolicy.Preset(Logic.Initiative.InitiativePace.Often),
               _ => Logic.Initiative.WorldInitiativePolicy.Preset(Logic.Initiative.InitiativePace.Occasionally)
            };
            if (s == null) return timing;

            bool custom = pace == "Custom";

            return new Logic.Initiative.InitiativeSettings {
               AtOnce = custom ? InitiativeAtOnce : timing.AtOnce,
               PerWindow = custom ? InitiativePerWindow : timing.PerWindow,
               WindowDays = custom ? InitiativeWindowDays : timing.WindowDays,
               MinGapHours = custom ? InitiativeGapHours : timing.MinGapHours,
               SettlingDelayHours = custom ? InitiativeSettlingHours : timing.SettlingDelayHours,
               QuietAfterOwnTalkHours = custom ? InitiativeQuietHours : timing.QuietAfterOwnTalkHours,
               Variety = s.InitiativeVariety?.Choice() switch {
                  "Low" => Logic.Initiative.InitiativeVariety.Low,
                  "Strong" => Logic.Initiative.InitiativeVariety.Strong,
                  _ => Logic.Initiative.InitiativeVariety.Normal
               },
               ExpireDays = InitiativeExpireDays,
               LettersCountAs = s.InitiativeLettersCountAs?.Choice() switch {
                  "A Full Interruption" => Logic.Initiative.LetterCost.Full,
                  "Nothing" => Logic.Initiative.LetterCost.None,
                  _ => Logic.Initiative.LetterCost.Half
               },
               UrgentMattersWait = s.InitiativeUrgentWait,
               FamilyWeights = new System.Collections.Generic.Dictionary<Logic.Initiative.InitiativeFamily, int> {
                  // The older dials are the player's word too: read as weights on their family (InitiativeDials, 29/10/2026).
                  [Logic.Initiative.InitiativeFamily.Lords] = Logic.Initiative.InitiativeDials.Combined(InitiativeWeightLords, Logic.Initiative.InitiativeDials.WeightPercent(LordsApproaching)),
                  [Logic.Initiative.InitiativeFamily.Companions] = Logic.Initiative.InitiativeDials.Combined(InitiativeWeightCompanions, Logic.Initiative.InitiativeDials.WeightPercent(CompanionAudienceCadence)),
                  [Logic.Initiative.InitiativeFamily.Household] = InitiativeWeightHousehold,
                  [Logic.Initiative.InitiativeFamily.Tales] = InitiativeWeightTales,
                  [Logic.Initiative.InitiativeFamily.WarAndLaw] = InitiativeWeightWarAndLaw,
                  [Logic.Initiative.InitiativeFamily.Aims] = InitiativeWeightAims
               }
            };
         }
      }

      /// <summary>The world's initiative: how many may be at the player at once, in Custom, as the player set it (1 without MCM).</summary>
      public static int InitiativeAtOnce => CrSettings.Instance?.InitiativeAtOnce ?? 1;

      /// <summary>The world's initiative: the turns per window, in Custom, as the player set it (3 without MCM).</summary>
      public static int InitiativePerWindow => CrSettings.Instance?.InitiativePerWindow ?? 3;

      /// <summary>The world's initiative: the window's days, in Custom, as the player set it (7 without MCM).</summary>
      public static int InitiativeWindowDays => CrSettings.Instance?.InitiativeWindowDays ?? 7;

      /// <summary>The world's initiative: the hours between two turns, in Custom, as the player set it (12 without MCM).</summary>
      public static int InitiativeGapHours => CrSettings.Instance?.InitiativeGapHours ?? 12;

      /// <summary>The world's initiative: the settling delay, in Custom, as the player set it (2 without MCM).</summary>
      public static int InitiativeSettlingHours => CrSettings.Instance?.InitiativeSettlingHours ?? 2;

      /// <summary>The world's initiative: the quiet after the player's own talk, in Custom, as the player set it (24 without MCM).</summary>
      public static int InitiativeQuietHours => CrSettings.Instance?.InitiativeQuietHours ?? 24;

      /// <summary>The world's initiative: the days a request waits before it is dropped, as the player set it (10 without MCM).</summary>
      public static int InitiativeExpireDays => CrSettings.Instance?.InitiativeExpireDays ?? 10;

      /// <summary>The world's initiative: the lords' weight in the draw, as the player set it (100 without MCM).</summary>
      public static int InitiativeWeightLords => CrSettings.Instance?.InitiativeWeightLords ?? 100;

      /// <summary>The world's initiative: the companions' weight in the draw, as the player set it (100 without MCM).</summary>
      public static int InitiativeWeightCompanions => CrSettings.Instance?.InitiativeWeightCompanions ?? 100;

      /// <summary>The world's initiative: the household's weight in the draw, as the player set it (100 without MCM).</summary>
      public static int InitiativeWeightHousehold => CrSettings.Instance?.InitiativeWeightHousehold ?? 100;


      /// <summary>The world's initiative: the tales' weight in the draw, as the player set it (100 without MCM).</summary>
      public static int InitiativeWeightTales => CrSettings.Instance?.InitiativeWeightTales ?? 100;

      /// <summary>The world's initiative: war and law's weight in the draw, as the player set it (100 without MCM).</summary>
      public static int InitiativeWeightWarAndLaw => CrSettings.Instance?.InitiativeWeightWarAndLaw ?? 100;

      /// <summary>The world's initiative: the lords' aims' weight in the draw, as the player set it (100 without MCM).</summary>
      public static int InitiativeWeightAims => CrSettings.Instance?.InitiativeWeightAims ?? 100;

      /// <summary>
      ///   How readily lords ride out to have a word with the player on the road (player request, Fakade). Read
      ///   live from the MCM menu; Occasionally (the shipped feel) when MCM has not loaded, so nothing changes for
      ///   a player who never touches it.
      /// </summary>
      public static InterceptionPacing LordsApproaching
      {
         get
         {
            string v = CrSettings.Instance?.InterceptionPacing?.Choice();

            switch (v)
            {
               case "Never": return InterceptionPacing.Never;
               case "Rarely": return InterceptionPacing.Rarely;
               case "Often": return InterceptionPacing.Often;
               default: return InterceptionPacing.Occasionally;
            }
         }
      }

      /// <summary>
      ///   The PERSISTED DEFAULT for how a NEWLY opened council speaks: <see cref="CouncilVoiceMode.WholeTable" />
      ///   (one call, cohesive, other members voiced from little more than a name) or
      ///   <see cref="CouncilVoiceMode.PerMember" /> (each seated member's own full dossier, at the cost of one
      ///   round-trip per member). Read live from the MCM menu; WholeTable when MCM has not loaded. The
      ///   in-window toggle on an open council is session state and never writes back to this setting.
      /// </summary>
      public static CouncilVoiceMode DefaultCouncilVoiceMode
      {
         get
         {
            string v = CrSettings.Instance?.CouncilVoices?.Choice();

            return v == "One call per member"
               ? CouncilVoiceMode.PerMember
               : CouncilVoiceMode.WholeTable;
         }
      }

      /// <summary>
      ///   How many times, at most, the NPCs may bounce a remark off each other (an NPC reacts to a witness who
      ///   reacts back) before the turn returns to the player. 2 by default; 0 switches the cross-talk off
      ///   entirely, so the main NPC answers and the witnesses fall silent until the player types again. Read
      ///   live from the MCM menu; clamped to [0, 3] to match the slider even on a stale config. Falls back to 2
      ///   when MCM has not loaded. This is the old hard-coded <c>WitnessExchangeCap</c> made adjustable after a
      ///   player report that multi-NPC scenes ran on too long before he could reply.
      /// </summary>
      public static int NpcCrossTalkRounds
      {
         get
         {
            int n = CrSettings.Instance?.NpcCrossTalkRounds ?? 2;
            if (n < 0) n = 0;
            if (n > 3) n = 3;
            return n;
         }
      }

      /// <summary>
      ///   The OpenRouter providers the player has pinned (comma-separated slugs), or blank for OpenRouter's own
      ///   routing. Read live from the MCM menu. Lets a player avoid providers that moderate their own output
      ///   and cut a reply mid-sentence.
      /// </summary>
      public static string OpenRouterProviderPin => CrSettings.Instance?.ProviderPin?.Trim() ?? "";

      /// <summary>
      ///   The OpenRouter providers pinned for NSFW mode specifically, or blank to reuse
      ///   <see cref="OpenRouterProviderPin" />. Read live from the MCM menu. Lets a player route ordinary
      ///   roleplay to the cheapest provider while pinning a specific uncensored provider for explicit scenes.
      /// </summary>
      public static string OpenRouterNsfwProviderPin => CrSettings.Instance?.NsfwProviderPin?.Trim() ?? "";

      /// <summary>
      ///   Whether a pinned OpenRouter request may still fall back to providers outside the pin. Off by default,
      ///   so pinning actually forces. Read live from the MCM menu.
      /// </summary>
      public static bool AllowOpenRouterProviderFallbacks => CrSettings.Instance?.AllowProviderFallbacks ?? false;

      /// <summary>
      ///   How often a character's habit of speech shows (Thoragoros1, Nexus, 05/12/2026: "please, let us turn this off").
      ///   Read live from the MCM menu; Rare when MCM has not loaded.
      /// </summary>
      public static CalradiaRemembers.Logic.Character.SpeechHabitFrequency SpeechHabits
      {
         get
         {
            switch (CrSettings.Instance?.SpeechHabits?.Choice())
            {
               case "Off": return CalradiaRemembers.Logic.Character.SpeechHabitFrequency.Off;
               case "Normal": return CalradiaRemembers.Logic.Character.SpeechHabitFrequency.Normal;
               default: return CalradiaRemembers.Logic.Character.SpeechHabitFrequency.Rare;
            }
         }
      }

      /// <summary>
      ///   How readily companions recover from a grievance: the player's own taste. Read live from the MCM menu;
      ///   Balanced when MCM has not loaded. Affects the recovery half of the loop only, never what a slight
      ///   costs, and no setting lets mere idleness carry a companion out of your service.
      /// </summary>
      public static ContentmentPacing CompanionPacing
      {
         get
         {
            string v = CrSettings.Instance?.ContentmentPacing?.Choice();

            switch (v)
            {
               case "Forgiving": return ContentmentPacing.Forgiving;
               case "Exacting": return ContentmentPacing.Exacting;
               default: return ContentmentPacing.Balanced;
            }
         }
      }

      /// <summary>
      ///   How often a travelling companion asks for a private word, on the road as well as entering a
      ///   settlement (player report, 2026-09-08: "unless I remember to routinely engage with my travel
      ///   buddies, they never say anything on their own"). Named distinctly from the
      ///   <see cref="CompanionAudiencePacing" /> enum it returns (same reason <see cref="LordsApproaching" />
      ///   is not called InterceptionPacing) so the getter body never has to fight its own name for the type.
      ///   Read live from the MCM menu; Occasionally (the shipped settlement feel, plus a road chance) when MCM
      ///   has not loaded, so nothing changes for a player who never touches it.
      /// </summary>
      public static CompanionAudiencePacing CompanionAudienceCadence
      {
         get
         {
            string v = CrSettings.Instance?.CompanionAudiencePacing?.Choice();

            switch (v)
            {
               case "Never": return CompanionAudiencePacing.Never;
               case "Rarely": return CompanionAudiencePacing.Rarely;
               case "Often": return CompanionAudiencePacing.Often;
               default: return CompanionAudiencePacing.Occasionally;
            }
         }
      }

      /// <summary>
      ///   How the OpenAI-Compatible endpoint shapes its sampling parameters. Read live from the MCM menu;
      ///   falls back to <c>Auto</c> (detect reasoning models from the id) when MCM has not loaded. Lets a
      ///   player force the classic or reasoning contract for a strict endpoint (e.g. api.openai.com on a
      ///   gpt-5 model, which rejects the classic <c>max_tokens</c>).
      /// </summary>
      public static LlmCompatibilityMode CustomParameterCompatibility
      {
         get
         {
            string v = CrSettings.Instance?.CustomParameterCompatibility?.Choice();

            switch (v)
            {
               case "Standard": return LlmCompatibilityMode.Standard;
               case "Reasoning": return LlmCompatibilityMode.Reasoning;
               default: return LlmCompatibilityMode.Auto;
            }
         }
      }

      /// <summary>
      ///   When true, the system prompt is trimmed to fit a small / short-context model (the "Compact prompt for
      ///   small models" option). Read live from the MCM menu; OFF by default (full prompt for capable models).
      /// </summary>
      // Also on once CR had to turn to the compact prompt to fit the local model's declared window (fkasad, 13/10/2026):
      // it stays compact for the session, so the prompt does not flip back and forth (and a local server does not
      // re-read ~20k tokens of prefix on every flip). See LocalContextState.
      public static bool LeanPrompt => (CrSettings.Instance?.LeanPrompt ?? false) || LocalContextState.CompactThisSession;

      /// <summary>
      ///   The player's own Compact toggle, without the session's forced compact. For a caller on ANOTHER endpoint than
      ///   the chat (the action interpreter), which fits its own window and must not lose quality to the chat's.
      /// </summary>
      public static bool LeanPromptChosen => CrSettings.Instance?.LeanPrompt ?? false;

      /// <summary>The local model's context window in tokens, as the player declared it; 0 when none (cloud models).</summary>
      public static int LocalContextTokens => Math.Max(0, CrSettings.Instance?.LocalContextTokens ?? 0);

      /// <summary>
      ///   Whether characters may compress their own old memories (folding superseded events into a background
      ///   outline) to keep the prompt from growing without bound over a long campaign. ON by default, and
      ///   deliberately switchable: a third-party mod that injects and curates memories itself (the extension
      ///   API's AddMemory door) would otherwise find CR quietly dropping what it just wrote.
      /// </summary>
      public static bool MemoryCompression => CrSettings.Instance?.MemoryCompression ?? true;

      /// <summary>The most memories of the player a prompt shows (the latest); 0 when the player set none (avalanche24, 07/11/2026).</summary>
      public static int PromptMemoryLimit => Math.Max(0, CrSettings.Instance?.PromptMemoryLimit ?? 0);

      /// <summary>How many memories a character holds before compression folds the old ones; the shipped 24 when MCM has not loaded.</summary>
      public static int MemoryCompressionThreshold => CrSettings.Instance?.MemoryCompressionThreshold ?? MemoryCompressionPolicy.DefaultThreshold;

      /// <summary>
      ///   How long (seconds) to wait for an LLM reply before timing out. Read live from the MCM
      ///   menu; falls back to 120 when MCM has not loaded. Drives the per-request timeout so a slow
      ///   local/reasoning model on a long prompt no longer hits the opaque 100s HttpClient default.
      /// </summary>
      public static int LlmResponseTimeoutSeconds => CrSettings.Instance?.LlmTimeoutSeconds ?? 120;

      /// <summary>
      ///   The temperature a conversation turn is sampled at (the "Chat Temperature" MCM slider, default 0.7), held
      ///   in range by <see cref="CalradiaRemembers.Logic.Chat.ChatTemperaturePolicy" />. Read live; the chat service rebuilds when it moves.
      /// </summary>
      public static float ChatTemperature => CalradiaRemembers.Logic.Chat.ChatTemperaturePolicy.Clamp(CrSettings.Instance?.ChatTemperature ?? CalradiaRemembers.Logic.Chat.ChatTemperaturePolicy.Default);

      /// <summary>The conversation reply budget the player chose ("Reply Token Budget"), or null on Auto. Read live; the chat service rebuilds when it moves.</summary>
      public static int? ReplyTokenBudget => CalradiaRemembers.Logic.Chat.ReplyBudgetPolicy.Chosen(CrSettings.Instance?.ReplyTokenBudget ?? CalradiaRemembers.Logic.Chat.ReplyBudgetPolicy.Auto);

      /// <summary>The conversation presence penalty ("Presence Penalty", default 0.5). Read live; the chat service rebuilds when it moves.</summary>
      public static float PresencePenalty => CalradiaRemembers.Logic.Chat.PresencePenaltyPolicy.Clamp(CrSettings.Instance?.PresencePenalty ?? CalradiaRemembers.Logic.Chat.PresencePenaltyPolicy.Default);

      /// <summary>
      ///   The model id for consensual-intimate scenes (the "NSFW Consensual model" MCM field). Its stored value
      ///   lives under the legacy <c>CrSettings.NsfwModel</c> persistence identity (see that property's comment), so
      ///   an existing config that set the old single "NSFW model" is preserved as the consensual model after an
      ///   upgrade. Read live from the MCM menu. Blank (the default) means the roleplay model serves these scenes.
      /// </summary>
      public static string ConsensualModel => CrSettings.Instance?.NsfwModel?.Trim() ?? "";

      /// <summary>
      ///   The model id for CNC / captive scenes. Its own MCM field when set; otherwise it falls back to
      ///   <see cref="ConsensualModel" /> (and thus to the roleplay model when that too is blank), so a config that
      ///   set only the consensual (old NSFW) model keeps serving CNC scenes exactly as before.
      /// </summary>
      public static string CncModel
      {
         get
         {
            string v = CrSettings.Instance?.CncModel?.Trim();

            return string.IsNullOrWhiteSpace(v)
               ? ConsensualModel
               : v;
         }
      }

      /// <summary>
      ///   The optional small/cheap model that reads structured actions out of the prose in the Prose + Interpreter
      ///   composition mode. Blank (the default) means the scene's own model does the interpretation. Read live from
      ///   the MCM menu.
      /// </summary>
      public static string ActionInterpreterModel => CrSettings.Instance?.ActionInterpreterModel?.Trim() ?? "";

      /// <summary>
      ///   The model that completes a beat the PROSE model cut off mid-sentence (Prose + Interpreter mode only,
      ///   see <see cref="Logic.TruncationFallbackPolicy" />): the "Prose fallback model" MCM field. Blank (the
      ///   default) means "use the Action Interpreter model" (resolved by
      ///   <see cref="Services.LlmServices.ResolveProseFallbackModel" />), so no new config is needed to get the
      ///   safety net. Read live from the MCM menu.
      /// </summary>
      public static string ProseFallbackModel => CrSettings.Instance?.ProseFallbackModel?.Trim() ?? "";

      /// <summary>
      ///   The RAW provider value for the roleplay / prose role: the "Roleplay / Prose provider" MCM field, whose
      ///   property is still named <c>Provider</c> for save compatibility (it was the released global provider). This
      ///   role is the BASE the other three inherit when left on "(default)"; it carries no "(default)" itself, so a
      ///   concrete provider value is always returned (OpenRouter when MCM has not loaded).
      /// </summary>
      public static string RoleplayProviderSelection =>
         CrSettings.Instance?.Provider?.SelectedValue ?? ProviderRolePolicy.OpenRouterValue;

      /// <summary>
      ///   The RAW per-role provider dropdown value for the consensual-intimate role (the "Consensual provider" MCM
      ///   field), or <see cref="CalradiaRemembers.Logic.Providers.ProviderRolePolicy.DefaultSelection" /> when MCM has not loaded.
      /// </summary>
      public static string ConsensualProviderSelection =>
         CrSettings.Instance?.ConsensualProvider?.SelectedValue ?? ProviderRolePolicy.DefaultSelection;

      /// <summary>
      ///   The RAW per-role provider dropdown value for the CNC / captive role (the "CNC provider" MCM field), or
      ///   <see cref="CalradiaRemembers.Logic.Providers.ProviderRolePolicy.DefaultSelection" /> when MCM has not loaded.
      /// </summary>
      public static string CncProviderSelection =>
         CrSettings.Instance?.CncProvider?.SelectedValue ?? ProviderRolePolicy.DefaultSelection;

      /// <summary>
      ///   The RAW per-role provider dropdown value for the action-interpreter role (the "Actions Interpreter
      ///   provider" MCM field), or <see cref="CalradiaRemembers.Logic.Providers.ProviderRolePolicy.DefaultSelection" /> when MCM has not loaded.
      /// </summary>
      public static string ActionInterpreterProviderSelection =>
         CrSettings.Instance?.ActionInterpreterProvider?.SelectedValue ?? ProviderRolePolicy.DefaultSelection;

      /// <summary>Which provider the mod's BACKGROUND work is sent to; "(default)" inherits the prose provider.</summary>
      public static string HousekeepingProviderSelection =>
         CrSettings.Instance?.HousekeepingProvider?.SelectedValue ?? ProviderRolePolicy.DefaultSelection;

      /// <summary>
      ///   The model for the mod's background work (summaries, compression, extraction), or blank to use the
      ///   prose model, which is what every install did before this existed. See ServiceRole.Housekeeping.
      /// </summary>
      public static string HousekeepingModel => CrSettings.Instance?.HousekeepingModel ?? "";

      /// <summary>
      ///   How a chat reply is composed: <see cref="CalradiaRemembers.Logic.Providers.ChatCompositionMode.Standard" /> (one call, today's
      ///   behaviour) or <see cref="CalradiaRemembers.Logic.Providers.ChatCompositionMode.Enhanced" /> (prose then a separate action-
      ///   interpreter call). Read live from the MCM menu; defaults to Integrated on anything unexpected.
      /// </summary>
      public static ChatCompositionMode ChatCompositionMode =>
         ChatCompositionModePolicy.Parse(CrSettings.Instance?.ChatCompositionModeSetting?.Choice());

      /// <summary>
      ///   Whether the MCM "Chat Composition" says Dramaturge (28/11/2026). It composes as Enhanced
      ///   (<see cref="ChatCompositionMode" /> reads Enhanced); this only says the Dramaturge machinery may run, and only
      ///   while the in-chat switch holds the Enhanced position (DramaturgeModePolicy).
      /// </summary>
      public static bool DramaturgeMode =>
         ChatCompositionModePolicy.IsDramaturge(CrSettings.Instance?.ChatCompositionModeSetting?.Choice());

      /// <summary>The Dramaturge model as typed, or blank (the PROSE model). See ServiceRole.Dramaturge.</summary>
      public static string DramaturgeModel => CrSettings.Instance?.DramaturgeModel ?? "";

      /// <summary>Which provider the Dramaturge model is sent to; "(default)" inherits the prose provider.</summary>
      public static string DramaturgeProviderSelection =>
         CrSettings.Instance?.DramaturgeProvider?.SelectedValue ?? ProviderRolePolicy.DefaultSelection;

      /// <summary>
      ///   The reasoning-effort keyword for NSFW mode, read live from the MCM menu. The default
      ///   sentinel ("Same as roleplay") makes NSFW reuse <see cref="ReasoningEffort" />; players
      ///   typically set it LOWER than roleplay (fewer moralizing refusals, faster scene beats).
      /// </summary>
      public static string NsfwReasoningEffort
      {
         get
         {
            string v = CrSettings.Instance?.NsfwReasoningEffort?.Choice();

            return string.IsNullOrWhiteSpace(v)
               ? ModelModePolicy.SameAsProse
               : v;
         }
      }

      /// <summary>
      ///   The model's reasoning-effort keyword (Default/Off/Minimal/Low/Medium/High), read
      ///   live from the MCM menu. Lowering or disabling reasoning cuts moralizing refusals on
      ///   adult/CNC content. Falls back to <c>Low</c> (the default) when MCM has not loaded.
      /// </summary>
      public static string ReasoningEffort
      {
         get
         {
            string v = CrSettings.Instance?.ReasoningEffort?.Choice();

            return string.IsNullOrWhiteSpace(v)
               ? "Low"
               : v;
         }
      }

      /// <summary>
      ///   The reasoning-effort keyword for a local/OpenAI-Compatible endpoint (Default/Off/Minimal/Low/Medium/
      ///   High), read live from the MCM menu. Sent on the wire as the top-level <c>reasoning_effort</c> string
      ///   (which Ollama honors), unlike the OpenRouter <c>reasoning</c> object. Falls back to <c>Default</c>
      ///   (send nothing) so an untouched local setup is unchanged: this is a separate dial from the OpenRouter
      ///   <see cref="ReasoningEffort" /> precisely because that one defaults to Low.
      /// </summary>
      public static string CustomReasoningEffort
      {
         get
         {
            string v = CrSettings.Instance?.CustomReasoningEffort?.Choice();

            return string.IsNullOrWhiteSpace(v)
               ? "Default"
               : v;
         }
      }

      // Blank means the game's own language since 2.7.14 (RaveN017Mod, 17/10/2026: "Is there a way for your mod to
      // detect the base language that the user has selected for Bannerlord?"); an English game keeps the mirror.
      /// <summary>How long characters' replies run (MCM Reply Length); Full when unset.</summary>
      public static NpcMemoryService.Core.Prompts.ReplyLength ReplyLength
      {
         get
         {
            switch (CrSettings.Instance?.ReplyLength?.Choice())
            {
               case "Balanced": return NpcMemoryService.Core.Prompts.ReplyLength.Balanced;
               case "Short": return NpcMemoryService.Core.Prompts.ReplyLength.Short;
               default: return NpcMemoryService.Core.Prompts.ReplyLength.Full;
            }
         }
      }

      /// <summary>
      ///   Explicit reply language name (e.g. "Spanish"), or blank for the auto-detect mirror. Read live from
      ///   the MCM menu. A player report (2026-07-21, Spanish + DeepSeek V3) showed the mirror's abstract rule
      ///   goes unfollowed by a weaker model, or a language absent from its worked examples, when the rest of
      ///   an English prompt outweighs it, so naming the language explicitly removes the guesswork.
      /// </summary>
      public static string ReplyLanguage => Logic.ReplyLanguagePolicy.Resolve(CrSettings.Instance?.ReplyLanguage, GameLanguage());

      private static string GameLanguage()
      {
         try { return TaleWorlds.MountAndBlade.BannerlordConfig.Language; }
         catch { return ""; }
      }

      /// <summary>
      ///   Sound event path played when a negative relation change occurs.
      ///   Vanilla fallback — replace with "event:/CR_Negative" once the custom
      ///   soundbank strings-loading issue is resolved in FMOD Studio.
      /// </summary>
      public static string RelationDecreaseSound { get; set; } = "event:/ui/persuasion/critical_fail";

      /// <summary>
      ///   Sound event path played when a positive relation change occurs.
      ///   Vanilla fallback — replace with "event:/CR_Positive" once the custom
      ///   soundbank strings-loading issue is resolved in FMOD Studio.
      /// </summary>
      public static string RelationIncreaseSound { get; set; } = "event:/ui/persuasion/success";

      /// <summary>
      ///   How readily NPCs grow to like the player through conversation. Read live from
      ///   the MCM menu. Falls back to <c>Normal</c> (the balanced default) when MCM has
      ///   not loaded. Only loosens positive regard — negatives are unaffected.
      /// </summary>
      public static RelationWarmth RelationWarmth
      {
         get
         {
            CrSettings s = CrSettings.Instance;

            if (s?.RelationshipWarmth == null) return RelationWarmth.Normal;

            switch (s.RelationshipWarmth.Choice())
            {
               // Current labels (experience-oriented — tester feedback: this is a
               // philosophy of interaction, not a difficulty).
               case "Warm": return RelationWarmth.Easier;
               case "Storyteller": return RelationWarmth.VeryEasy;
               // Pre-rename labels — MCM may have persisted these for existing users.
               case "Easier": return RelationWarmth.Easier;
               case "Very Easy": return RelationWarmth.VeryEasy;
               default: return RelationWarmth.Normal;
            }
         }
      }

      /// <summary>
      ///   When true, hand-authored personalities from <c>character_overrides.json</c> replace the
      ///   vanilla traits of the NPCs they name. Read live from the MCM menu; off by default.
      /// </summary>
      public static bool UseCustomTraits => CrSettings.Instance?.UseCustomTraits ?? false;

      /// <summary>
      ///   When true, the full system prompt and NPC response are logged on every LLM
      ///   exchange. Read live from the MCM menu; off by default.
      /// </summary>
      public static bool VerboseLogging => CrSettings.Instance?.VerboseLogging ?? false;

      /// <summary>
      ///   When true, the chat shows a sober report hint after the immersive notice whenever the AI attempts an
      ///   [ACTION] type the mod does not support (an invented verb). The attempt is logged to
      ///   CalradiaRemembers_unknown_actions.log regardless of this toggle; this only gates the in-chat hint.
      ///   Read live from the MCM menu; off by default. See <see cref="Logic.UnknownActionNotice" />.
      /// </summary>
      public static bool ReportUnsupportedActions => CrSettings.Instance?.ReportUnsupportedActions ?? false;

      /// <summary>
      ///   When true, the chat's Memories panel lists the secrets other mods give a character, marked secret; off by
      ///   default, they stay out of it (tashmetu, 20/10/2026). See <see cref="Logic.Chat.MemoryPanelPolicy" />.
      /// </summary>
      public static bool ShowSecretMemories => CrSettings.Instance?.ShowSecretMemories ?? false;

      /// <summary>
      ///   How many ambient hero witnesses a conversation gathers (player complaint: conversations are always
      ///   crowded). Read live from the MCM menu; falls back to <see cref="CalradiaRemembers.Logic.Witnesses.WitnessDensity.Bustling" />
      ///   when MCM has not loaded, which is an EXACT passthrough (see
      ///   <see cref="CalradiaRemembers.Logic.Witnesses.WitnessPresencePolicy" />) reproducing today's live behaviour unchanged. Applied
      ///   only to AMBIENT hero witnesses (<see cref="Witnesses.WitnessResolver.ResolveAutoWitnesses" />),
      ///   NEVER to the player's own companions (<see cref="Witnesses.WitnessResolver.ResolveSceneCompanions" />).
      /// </summary>
      public static WitnessDensity WitnessDensity
      {
         get
         {
            string v = CrSettings.Instance?.WitnessDensity?.Choice();

            switch (v)
            {
               case "None": return WitnessDensity.None;
               case "Sparse": return WitnessDensity.Sparse;
               case "Normal": return WitnessDensity.Normal;
               default: return WitnessDensity.Bustling;
            }
         }
      }
   }
}