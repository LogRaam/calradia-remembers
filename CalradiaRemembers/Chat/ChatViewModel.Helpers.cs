// Code written by Gabriel Mailhot, 03/07/2026.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Diagnostics;
using CalradiaRemembers.Duels;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Grudges;
using CalradiaRemembers.Letters;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Assemblies;
using CalradiaRemembers.Logic.Captivity;
using CalradiaRemembers.Logic.Conversation;
using CalradiaRemembers.Logic.Duels;
using CalradiaRemembers.Logic.StoryArchive;
using CalradiaRemembers.Logic.Witnesses;
using CalradiaRemembers.Stance;
using CalradiaRemembers.Witnesses;
using CalradiaRemembers.GameState;
using NpcMemoryService.Core.Memory;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

#endregion

namespace CalradiaRemembers.Chat
{
   public sealed partial class ChatViewModel
   {
      #region private

      /// <summary>
      ///   On a failed LLM call, surface a ONE-TIME-per-session actionable hint to the player. The
      ///   in-character "(My words escape me...)" line alone hides that this is an LLM SETUP issue (a
      ///   failed request — bad endpoint, a model that returned nothing, or a small local model whose
      ///   context is too short for the prompt). The exact error is in the log; this points a player who
      ///   has not enabled logging at the likely cause without spamming them every failure.
      /// </summary>
      private static void NotifyLlmFailure(string reason = null, string knownCause = null)
      {
         // YubYub02 (24/11/2026): a model loaded with a short context refused every message at once, and the player
         // read only "did not reach the AI". A refusal for length is named, every time, with the knob to turn.
         knownCause ??= Logic.Providers.ContextLengthPolicy.ExplainOverflow(reason, ModSettings.LocalContextTokens);

         // A cause CR can name (a provider pin with no endpoint left) is said plainly, every time, in place of the
         // generic advice: Windmolen (29/09/2026) was told to check his model and endpoint while his pin was the fault.
         if (!string.IsNullOrWhiteSpace(knownCause))
         {
            ModLog.Notice(knownCause);

            return;
         }

         if (_llmFailureHintShown) return;
         _llmFailureHintShown = true;
         // Surface the client's OWN reason when it has one (a timeout, a context-length or rate-limit error):
         // it is already player-facing and tells them WHICH knob to turn, where the generic guidance alone left
         // a player guessing "check your model and endpoint" at what was really a timeout on a long prompt.
         string detail = string.IsNullOrWhiteSpace(reason) ? "" : $" ({reason.Trim()})";
         InformationManager.DisplayMessage(new InformationMessage(
            CrText.T("{=CR_CHAT_LlmFailed}Calradia Remembers: the AI did not respond, an LLM call failed.{DETAIL} Check your model and endpoint; for a small local model, raise its context length and max output tokens. Enable File Logging (Mod Options -> Calradia Remembers) for the exact error.", ("DETAIL", detail)),
            Colors.Red));
      }

      private static string Pick(string[] pool)
         => pool[MBRandom.RandomInt(pool.Length)];

      // ── Captive escape resolution ──────────────────────────────────────────


      private void ApplyEscapeOutcomeFallback(ChatSpeaker speaker, bool freed, NpcProfile profile)
      {
         ChatMessageViewModel placeholder = MakeSpeakerMessage(speaker, PlaceholderText);
         _messages.Add(placeholder);
         ReplacePlaceholder(placeholder, freed
            ? Pick(EscapeSuccessFallbacks)
            : Pick(EscapeFailureFallbacks), speaker);
         if (freed) EndSceneAfterEscape(profile);
         else IsSendEnabled = true;
      }

      /// <summary>
      ///   Applies the standing penalty for being abased before witnesses and surfaces it
      ///   in the chat. The bridge only mutates the real campaign when the player is truly
      ///   a prisoner; console test scenes still show the message for verification.
      /// </summary>
      private void ApplyPublicHumiliationPenalty()
      {
         // Only the captor's MEN form the shaming audience; the bound victim companion does not count.
         int witnessCount = CountAggressorWitnesses();

         if (witnessCount <= 0) return;

         var behavior = NpcMemoryCampaignBehavior.Instance;

         if (behavior?.GameStateBridge == null) return;

         (int renownLoss, int influenceLoss) = behavior.GameStateBridge.ApplyPlayerPublicHumiliation(witnessCount);

         if (renownLoss <= 0 && influenceLoss <= 0) return;

         AppendSystemMessage(
            CrText.T("{=CR_CHAT_Humiliation}Word of this will spread. Your standing suffers: renown -{RENOWN}, influence -{INFLUENCE}.", ("RENOWN", renownLoss), ("INFLUENCE", influenceLoss)),
            false);
      }

      /// <summary>
      ///   Gives each heroless (synthetic bandit) witness a distinct bandit-troop portrait so the
      ///   chief's men are not blank avatars. No-op for lord scenes (their witnesses are real
      ///   heroes that already have portraits).
      /// </summary>
      private void AssignBanditWitnessPortraits(bool captorIsBandit)
      {
         _witnessPortraits.Clear();

         if (!captorIsBandit || _witnesses == null || _witnesses.Count == 0) return;

         List<WitnessEntry> heroless = _witnesses.Where(w => string.IsNullOrEmpty(w.HeroStringId)).ToList();

         if (heroless.Count == 0) return;

         List<CharacterObject> faces =
            CaptiveEncounterService.ResolveBanditWitnessFaces(null, heroless.Count);

         for (var i = 0; i < heroless.Count && i < faces.Count; i++)
            if (faces[i] != null)
               _witnessPortraits[heroless[i].Name] = faces[i];
      }

      private string BuildCaptiveBaseSummary(string intentVerb)
      {
         string player = Hero.MainHero?.Name?.ToString() ?? "the player";
         string audience = _captiveEncounterIsCollective && CountAggressorWitnesses() > 0
            ? ", before my soldiers"
            : ", in private";

         return $"Held {player} as my captive and {intentVerb} them{audience}.";
      }

      /// <summary>How many of a witness's own memory events to give the main speaker's turn: the compression-folded
      /// summary (kept) plus the most recent few, so a group scene voices each witness true to what THEY recall.</summary>
      private const int WitnessMemoryEventCap = 8;

      /// <summary>
      ///   How many remembered summaries a COUNCIL seat carries. Two, not the witness path's eight: a council
      ///   renders every seat at once, so this cost is multiplied by the size of the table rather than by the
      ///   handful of people in a room. At two the digest keeps the oldest kept memory AND the most recent
      ///   (WitnessMemoryDigest.Compose's own rule), which is the pair worth having — where this began, and
      ///   what happened last.
      /// </summary>
      private const int CouncilSeatMemoryEventCap = 2;

      /// <summary>
      ///   Builds the witness list to inject into <paramref name="speaker" />'s prompt:
      ///   every other participant. When a witness holds the floor, the main NPC is
      ///   added as a witness so the speaker knows whose audience they share.
      /// </summary>
      private IReadOnlyList<WitnessEntry> BuildContextWitnesses(ChatSpeaker speaker)
      {
         if (speaker.IsMain)
            return _witnesses.Count == 0 ? null : WithStandings(WithMemories(_witnesses), _npcHero);

         // Round-table audit D2: entries were built once from the HOST's angle and handed unchanged to every
         // other speaker, so a participant read the room through someone else's eyes ("Aldric (your vassal)"
         // in the prompt of a lord who is not Aldric's liege). Each speaker now gets the room described from
         // THEIR side, which is what WitnessEntry.RelationToNpc always claimed to be.
         var store = NpcMemoryCampaignBehavior.Instance?.Store;
         var list = new List<WitnessEntry>();

         foreach (WitnessEntry w in _witnesses)
            if (w.HeroStringId != speaker.Hero?.StringId)
               list.Add(WitnessResolver.ForObserver(w, speaker.Hero, store));

         WitnessEntry host = WitnessResolver.HostForObserver(_npcHero, speaker.Hero, store);
         if (host != null) list.Add(host);

         return list.Count > 0
            ? WithStandings(WithMemories(list), speaker.Hero)
            : null;
      }

      /// <summary>
      ///   Resolves the stepped-up secondary aggressor who should VOICE this captive beat himself, or null to
      ///   leave the beat to the lead captor (today's behaviour). Opt-in; only ever on an AnotherSingle beat whose
      ///   captive stage directive actually fires. A new AnotherSingle act is detected on its Initiate beat: the
      ///   act ordinal advances and the Nth act maps to the Nth synthetic (heroless) aggressor witness, built once
      ///   and reused across the act's two beats. The decision itself is the pure
      ///   <see cref="VoicedCaptiveAggressorPolicy" />.
      /// </summary>
      private ChatSpeaker ResolveVoicedAggressorForBeat(bool captorIsBandit)
      {
         if (!ModSettings.VoicedCaptiveAggressors) return null;

         CaptiveAggressorKind who = _director?.CurrentAggressor ?? CaptiveAggressorKind.Lead;
         CaptiveSceneStage stage = _director?.CurrentStage ?? CaptiveSceneStage.Intensify;

         if (who == CaptiveAggressorKind.AnotherSingle && stage == CaptiveSceneStage.Initiate)
         {
            _voicedAggressorActOrdinal++;
            _voicedAggressorSpeaker = BuildVoicedAggressorSpeaker(_voicedAggressorActOrdinal, captorIsBandit);
         }
         else if (who != CaptiveAggressorKind.AnotherSingle)
         {
            _voicedAggressorSpeaker = null; // any non-AnotherSingle beat reverts to the lead
         }

         // The continuation path is always the player-captive scene (never a captor scene, PlayerStatus = Captive),
         // so the stage-directive gate reduces to: Hardcore, no companion victim, a sexual intent. Mirrors
         // PromptBuilder.ShouldAppendCaptiveStageDirective, the one reader of the beat directive the man performs.
         var facts = new VoicedCaptiveAggressorFacts {
            FeatureEnabled = true,
            CaptiveStageDirectiveFires = ModSettings.AdultContentLevel >= AdultContentLevel.Hardcore
                                         && string.IsNullOrEmpty(_captiveVictimName)
                                         && CaptiveSceneIntentRules.IsSexual(_captiveEncounterIntent),
            CurrentAggressor = who,
            AggressorWitnessIsVoiceable = _voicedAggressorSpeaker != null
         };

         return VoicedCaptiveAggressorPolicy.ShouldVoiceAggressor(facts)
            ? _voicedAggressorSpeaker
            : null;
      }

      /// <summary>
      ///   Builds the heroless speaker for the Nth AnotherSingle act: the Nth synthetic (heroless) aggressor
      ///   witness. Returns null when the ordinal runs past the synthetic men (a real-hero lord witness is
      ///   deferred, so his act falls back to the lead narrating). Carries his own troop face so his beat does not
      ///   render under the chief's portrait.
      /// </summary>
      private ChatSpeaker BuildVoicedAggressorSpeaker(int ordinal, bool captorIsBandit)
      {
         List<WitnessEntry> men = _witnesses
                                  .Where(w => w != null && !w.IsCaptiveVictim && string.IsNullOrEmpty(w.HeroStringId))
                                  .ToList();

         if (ordinal < 0 || ordinal >= men.Count) return null;

         WitnessEntry witness = men[ordinal];
         _witnessPortraits.TryGetValue(witness.Name, out CharacterObject face);

         return new ChatSpeaker {
            IsMain = false,
            Hero = null,
            Name = witness.Name,
            Profile = CaptiveEncounterService.BuildAggressorWitnessProfile(witness, captorIsBandit),
            PortraitCharacter = face ?? CaptiveEncounterService.ResolveBanditTroop(null)
         };
      }

      /// <summary>
      ///   The room as the stepped-up man reads it: the lead captor whose leave he acts on (synthesized, because a
      ///   bandit chief has no Hero to become a witness entry), plus the other men and the victim companion, never
      ///   himself. Replaces <see cref="BuildContextWitnesses" /> for his turn, whose !IsMain branch excludes by
      ///   hero id and so would mishandle a room of heroless men.
      /// </summary>
      private IReadOnlyList<WitnessEntry> BuildVoicedAggressorWitnesses(ChatSpeaker voiceSpeaker)
      {
         var list = new List<WitnessEntry> {
            new() {
               Name = _npcName,
               HeroStringId = _npcHero?.StringId,
               RelationToNpc = "the one who holds this prisoner, whose leave you act on",
               IsPlayerCompanion = false,
               Persona = _captiveEncounterProfile?.Trait ?? ""
            }
         };

         foreach (WitnessEntry w in _witnesses)
            if (w != null && !string.Equals(w.Name, voiceSpeaker.Name, StringComparison.Ordinal))
               list.Add(w);

         return list;
      }

      /// <summary>
      ///   The scene-continuity note for this captive beat, or null. Non-null only on a REPEAT act with the switch
      ///   on (the lead's own repeat act too, not just a voiced aggressor's), so the beat continues from where the
      ///   scene stands instead of restarting the approach. Fed to the captive context; the prompt renders it only
      ///   when set, so with the switch off nothing changes.
      /// </summary>
      private string SceneContinuityNoteNow()
         => CaptiveSceneContinuityPolicy.NoteFor(new CaptiveSceneContinuityFacts {
            FeatureEnabled = ModSettings.VoicedCaptiveAggressors,
            CompletedActs = _director?.CompletedActs ?? 0
         });

      /// <summary>
      ///   Draws, per beat, whether this captive beat is SHARED (the present captors all act on the prisoner at
      ///   once) or focal (one leads). Opt-in, and only when there is another captor to join in; a shared beat
      ///   suppresses the single voiced aggressor so the beat is a melee narrated with every captor named.
      /// </summary>
      private bool SharedBeatNow()
         => CaptiveSharedBeatPolicy.IsSharedBeat(
            new CaptiveSharedBeatFacts {
               FeatureEnabled = ModSettings.VoicedCaptiveAggressors,
               OtherAggressorsPresentCount = CountAggressorWitnesses()
            },
            max => MBRandomSource.Instance.Next(max));

      /// <summary>
      ///   True when the captive companion-victim is BONDED to the player (deep regard or an intimacy memory in her
      ///   own profile), read through the pure <see cref="CompanionBondPolicy" />. Feeds EncounterContext.CaptiveVictimBond
      ///   so the scene turns personal (her fear is FOR the player, the captors weaponize the bond). Opt-in; false with
      ///   the switch off or no companion-victim, so a stock scene is unchanged.
      /// </summary>
      private bool CaptiveVictimBondNow()
      {
         if (!ModSettings.VoicedCaptiveAggressors || string.IsNullOrEmpty(_captiveVictimName)) return false;

         WitnessEntry victim = _witnesses.FirstOrDefault(w => w != null && w.IsCaptiveVictim && !string.IsNullOrEmpty(w.HeroStringId));
         NpcProfile vp = victim != null ? NpcMemoryCampaignBehavior.Instance?.Store?.Get(victim.HeroStringId) : null;
         if (vp == null) return false;

         return CompanionBondPolicy.HasBond(new CompanionBondFacts {
            FeatureEnabled = true,
            RegardWithPlayer = vp.ReputationWithPlayer,
            HasIntimateHistory = vp.Events?.Any(e => e != null && e.type == NotableEventType.Intimacy) ?? false
         });
      }

      /// <summary>The captor's MEN who can take a turn: the synthetic (heroless) aggressors, never the bound victim.</summary>
      private List<WitnessEntry> AggressorMen()
         => _witnesses.Where(w => w != null && !w.IsCaptiveVictim && string.IsNullOrEmpty(w.HeroStringId)).ToList();

      /// <summary>
      ///   Draws, ONCE at scene start, an appetite for the lead and each man (Gabriel 01/12/2026, "enrichir chaque
      ///   NPC [...] un caractere propre qui influencera leurs actions"). The lead's kinks lean the draw; the men are
      ///   drawn free (a faceless brigand has no kinks). Drawn jointly so the cast is coherent (the lead leads, at
      ///   most one voyeur, someone always acts). It survives a "Please continue" director restart on purpose: it is
      ///   the same people. Then each man's appetite is folded into his witness line so the lead can narrate a shared
      ///   beat with each man doing his own thing. Opt-in; with the switch off every captor is Unset and nothing changes.
      /// </summary>
      private void DrawCaptorAppetites()
      {
         _captiveCast = CaptorAppetitePolicy.DrawCast(
            new CaptorAppetiteCastFacts {
               FeatureEnabled = ModSettings.VoicedCaptiveAggressors,
               OtherCaptorCount = AggressorMen().Count,
               LeadLean = CaptorAppetitePolicy.LeanFromKinks(_captiveEncounterProfile?.Romantic?.Kinks)
            },
            max => MBRandomSource.Instance.Next(max));

         ApplyCaptorAppetitesToWitnesses();
      }

      /// <summary>Folds each man's drawn appetite into his witness Persona, so the lead who narrates a shared beat reads it.</summary>
      private void ApplyCaptorAppetitesToWitnesses()
      {
         if (_captiveCast?.Others == null || _captiveCast.Others.Count == 0) return;

         List<WitnessEntry> men = AggressorMen();
         for (var i = 0; i < men.Count && i < _captiveCast.Others.Count; i++)
         {
            string phrase = CaptorAppetitePolicy.RosterPhrase(_captiveCast.Others[i]);
            if (string.IsNullOrEmpty(phrase)) continue;

            int idx = _witnesses.IndexOf(men[i]);
            if (idx >= 0) _witnesses[idx] = WithPersonaSuffix(men[i], "Appetite: " + phrase + ".");
         }
      }

      /// <summary>
      ///   The acting captor's appetite for this beat: the voicing man's own (by his act ordinal) when a man voices,
      ///   otherwise the lead's (a lead beat or a shared beat the lead narrates). Unset with the switch off.
      /// </summary>
      private CaptorAppetite CaptorAppetiteForBeat(ChatSpeaker voiceSpeaker)
      {
         if (!ModSettings.VoicedCaptiveAggressors || _captiveCast == null) return CaptorAppetite.Unset;

         if (voiceSpeaker != null && _captiveCast.Others != null
             && _voicedAggressorActOrdinal >= 0 && _voicedAggressorActOrdinal < _captiveCast.Others.Count)
            return _captiveCast.Others[_voicedAggressorActOrdinal];

         return _captiveCast.Lead;
      }

      /// <summary>A copy of <paramref name="e" /> with <paramref name="suffix" /> appended to its Persona. Every field
      /// must be carried or it is silently dropped (cf. <see cref="WithWitnessMemory" />, where Gear once was).</summary>
      private static WitnessEntry WithPersonaSuffix(WitnessEntry e, string suffix)
      {
         string persona = string.IsNullOrWhiteSpace(e.Persona) ? suffix : e.Persona + " " + suffix;

         return new WitnessEntry {
            Name = e.Name,
            RelationToNpc = e.RelationToNpc,
            Standing = e.Standing,
            IsPlayerCompanion = e.IsPlayerCompanion,
            IsFemale = e.IsFemale,
            IsCaptiveVictim = e.IsCaptiveVictim,
            IsBroughtCaptive = e.IsBroughtCaptive,
            HeroStringId = e.HeroStringId,
            Persona = persona,
            PresenceStatus = e.PresenceStatus,
            Memory = e.Memory,
            Gear = e.Gear
         };
      }

      /// <summary>
      ///   Tells the speaker of the turn who each person present is to them: kin and rank (fearente, Nexus, 29/10/2026).
      ///   Last, so every copy made before it cannot drop it, and from the speaker's own side of the room.
      /// </summary>
      private static IReadOnlyList<WitnessEntry> WithStandings(IReadOnlyList<WitnessEntry> entries, Hero observer)
         => entries?.Select(w => WitnessResolver.WithStanding(w, observer)).ToList();

      /// <summary>The room as the one the conversation is with will read it this turn. For cr.test.</summary>
      public IReadOnlyList<WitnessEntry> MainSpeakerWitnessesForDiagnostics() => BuildContextWitnesses(MainSpeaker());

      /// <summary>
      ///   Gives every person in the room their OWN memory (player report 2026-08-23: the call that voices a
      ///   [WITNESS_REACTION] otherwise sees only a name, a persona and a relation, so a companion forgot an
      ///   agreement struck one-on-one). Their profile events are already compression-folded, durable and compact.
      ///   <para>
      ///     This is the SINGLE exit path of <see cref="BuildContextWitnesses" /> on purpose. The enrichment used to
      ///     live inside the main-speaker branch alone, so the moment the player addressed a witness DIRECTLY, that
      ///     speaker saw a room full of people with no past (player report 2026-09-07: "one or both NPCs may lose
      ///     the necessary context of the conversation"). A group conversation is precisely the act of addressing
      ///     one person and then another, so the branch that forgot was the one a group scene leans on.
      ///   </para>
      /// </summary>
      internal static IReadOnlyList<WitnessEntry> WithMemories(IReadOnlyList<WitnessEntry> entries)
      {
         if (entries == null || entries.Count == 0) return entries;

         var store = NpcMemoryCampaignBehavior.Instance?.Store;
         var enriched = new List<WitnessEntry>(entries.Count);

         foreach (WitnessEntry w in entries)
         {
            NpcProfile profile = store != null && !string.IsNullOrEmpty(w.HeroStringId) ? store.Get(w.HeroStringId) : null;
            enriched.Add(WithWitnessMemory(w, BuildWitnessMemory(profile, WitnessMemoryEventCap)));
         }

         return enriched;
      }

      /// <summary>
      ///   cr.test all seam: the compact recall a group scene would give this hero as a witness, read from their
      ///   profile through the SAME path (<see cref="BuildWitnessMemory" /> + <see cref="WitnessMemoryEventCap" />)
      ///   the live turn uses. Null when the hero has no profile or no events.
      /// </summary>
      public static string DebugWitnessMemory(string heroId)
      {
         var store = NpcMemoryCampaignBehavior.Instance?.Store;
         NpcProfile p = store != null && !string.IsNullOrEmpty(heroId) ? store.Get(heroId) : null;

         // A diagnostic reads the TEXT; only the prompt paths carry the typed recall. Flattening here is safe
         // because the filter has already run - this is the far side of SharedRecall.From, not a way round it.
         return BuildWitnessMemory(p, WitnessMemoryEventCap)?.Text;
      }

      /// <summary>A copy of <paramref name="e" /> carrying <paramref name="memory" />, or the original when there is no memory to add.</summary>
      private static WitnessEntry WithWitnessMemory(WitnessEntry e, SharedRecall memory)
      {
         if (e == null || string.IsNullOrWhiteSpace(memory?.Text)) return e;

         return new WitnessEntry {
            Name = e.Name,
            RelationToNpc = e.RelationToNpc,
            IsPlayerCompanion = e.IsPlayerCompanion,
            IsCaptiveVictim = e.IsCaptiveVictim,
            IsBroughtCaptive = e.IsBroughtCaptive,
            HeroStringId = e.HeroStringId,
            Persona = e.Persona,
            PresenceStatus = e.PresenceStatus,
            IsFemale = e.IsFemale,
            // Gear was dropped here whenever the person had a memory, so the gear line never reached a room of
            // people with a past (found 29/10/2026 while threading Standing through this copy).
            Gear = e.Gear,
            Standing = e.Standing,
            Memory = memory
         };
      }

      /// <summary>
      ///   A recall this character may be shown to hold IN FRONT OF OTHERS, bounded to <paramref name="cap" />
      ///   summaries. Null when there is nothing they could say in company.
      ///
      ///   The filter and the bound both live in SharedRecall.From now, beside NotableEvent.IsPrivate, and the
      ///   return TYPE is what carries the guarantee. This used to be a private method holding the only copy of
      ///   the rule, with a comment explaining why it mattered - which is a rule kept by care, and it very
      ///   nearly failed while the council was being wired: reading profile.Events there would have been
      ///   shorter, would have compiled, and would have put a confidence in front of a whole table.
      /// </summary>
      private static SharedRecall BuildWitnessMemory(NpcProfile profile, int cap)
         => SharedRecall.From(profile?.Events, cap);

      /// <summary>
      ///   Bring-participants-to-a-captor-scene, increment 1: true when THIS turn's speaker is a brought
      ///   companion the player has addressed or handed the prisoner to (the sticky addressed-speaker routing
      ///   already resolved in <paramref name="speaker" />), inside a player-as-captor scene. Feeds
      ///   <see cref="NpcMemoryService.Core.Models.EncounterContext.CompanionActingOnCaptive" />. Excludes the
      ///   main NPC (the prisoner's own turn already has its own framing, <c>AppendPlayerCaptorSceneRules</c>),
      ///   the bound companion-victim entry (present as the VICTIM, not as one of the captors), and (increment 2)
      ///   any <see cref="WitnessEntry.IsBroughtCaptive" /> entry: a brought captive is never an acting captor,
      ///   even if the player addresses them, so only a real <see cref="WitnessEntry.IsPlayerCompanion" />
      ///   qualifies.
      /// </summary>
      private bool IsCompanionActingOnCaptiveTurn(ChatSpeaker speaker)
      {
         if (!_captorScene || speaker.IsMain || speaker.Hero == null) return false;

         return _witnesses.Any(w =>
            w.HeroStringId == speaker.Hero.StringId && w.IsPlayerCompanion && !w.IsCaptiveVictim && !w.IsBroughtCaptive);
      }

      /// <summary>
      ///   Bring-participants-to-a-captor-scene, increment 2 (2026-08-21): the mirror of
      ///   <see cref="IsCompanionActingOnCaptiveTurn" /> for a BROUGHT CAPTIVE, another of the player's own
      ///   prisoners brought into the scene as leverage (<see cref="WitnessEntry.IsBroughtCaptive" />). True when
      ///   the player has just addressed that captive, inside a player-as-captor scene. Feeds
      ///   <see cref="NpcMemoryService.Core.Models.EncounterContext.IsBroughtCaptiveTurn" />, which drives the
      ///   coerced-captive framing rather than the acting-companion or free-witness teachings.
      /// </summary>
      private bool IsBroughtCaptiveTurn(ChatSpeaker speaker)
      {
         if (!_captorScene || speaker.IsMain || speaker.Hero == null) return false;

         return _witnesses.Any(w => w.HeroStringId == speaker.Hero.StringId && w.IsBroughtCaptive);
      }

      /// <summary>Diagnostics (cr.roundtable): the names currently in the room, in display order.</summary>
      internal IReadOnlyList<string> DebugWitnessNames()
         => _witnesses.Select(w => w.Name).ToList();

      /// <summary>Diagnostics (cr.roundtable): who hosts this conversation.</summary>
      internal string DebugMainSpeakerName() => _npcName ?? "(unknown)";

      /// <summary>
      ///   Renders the attributed transcript as plain text for a summarizer.
      ///   <paramref name="playerLabel" /> names the player's lines ("Prisoner" in
      ///   captive scenes, their actual name in ordinary conversations).
      /// </summary>
      private string BuildSceneTranscriptText(string playerLabel) => _transcript.ToPlainText(playerLabel);

      /// <param name="speaker"></param>
      /// <param name="excludeLastN">
      ///   When non-zero, skips the last N entries of the transcript.
      ///   Used by Sprint 15C to build the NPC's session before the witness reactions
      ///   are committed, so those reactions appear only as the stimulus playerMessage
      ///   and are not double-counted in the session history.
      /// </param>
      private ChatSession BuildSessionFor(ChatSpeaker speaker, int excludeLastN = 0)
      {
         // What each entry becomes (audit C4, including the narration-bearing run rebuilt as one tagged
         // assistant turn) is decided by the transcript itself, where a net10 test can reach it. All that is
         // left here is replaying the result onto the engine's ChatSession.
         IReadOnlyList<SessionTurn> turns = _transcript.ComposeSessionFor(speaker.Hero?.StringId, excludeLastN);

         var session = new ChatSession();

         foreach (SessionTurn turn in turns)
            switch (turn.Role)
            {
               case SessionTurnRole.Player:
                  session.AddPlayerMessage(turn.Text);

                  break;
               case SessionTurnRole.Witness when turn.SpeakerName == ConversationTranscript.SummaryLabel:
                  session.AddRunningSummary(turn.SpeakerName, turn.Text); // the recap: kept when a request is fitted to a small window

                  break;
               case SessionTurnRole.Witness:
                  session.AddWitnessStatement(turn.SpeakerName, turn.Text); // anyone else, attributed

                  break;
               default:
                  session.AddNpcMessage(turn.Text); // this speaker's own prior output

                  break;
            }

         return session;
      }

      /// <summary>
      ///   Extracts witness reactions from a <see cref="ParsedResponse" />, resolving
      ///   each witness's hero id from the current session's witness list and NPC hero.
      ///   Returns an empty list when there are no reactions.
      /// </summary>
      private List<(string name, string heroId, string text)>
         CollectWitnessReactions(ParsedResponse response)
      {
         var result = new List<(string name, string heroId, string text)>();

         if (response?.WitnessReactions == null) return result;

         // No one is present to react — ignore any reactions the model invents. This is the
         // "the NPC talks to themselves" bug, most visible right after a privacy request clears
         // the room: with the witnesses gone, a smaller model may still emit witness lines.
         if (_witnesses == null || _witnesses.Count == 0) return result;

         // Which lines may be voiced is a decision, and it now lives in WitnessReactionGate where a net10
         // test can reach it: everything below is engine plumbing (who is present, what each was last heard
         // saying, resolving the hero id) around that one call.
         List<string> presentNames = _witnesses.Select(w => w.Name).ToList();

         foreach (WitnessReaction wr in response.WitnessReactions)
         {
            WitnessReactionDecision decision =
               WitnessReactionGate.Decide(new WitnessReactionGate.WitnessReactionFacts {EmittedName = wr.Name, Text = wr.Text, MainSpeakerName = _npcName, PresentNames = presentNames, LastLines = _lastWitnessReaction});

            if (!decision.IsKept)
            {
               if (decision.Verdict != WitnessReactionVerdict.DropBlank)
                  ModLog.Info($"[WITNESS] dropped a reaction from '{decision.CanonicalName}': {decision.Verdict}.");

               continue;
            }

            string canonicalName = decision.CanonicalName;
            string heroId = _witnesses.FirstOrDefault(w => string.Equals(w.Name, canonicalName, StringComparison.OrdinalIgnoreCase))?.HeroStringId;

            _lastWitnessReaction[canonicalName] = wr.Text;

            result.Add((canonicalName, heroId, wr.Text));
         }

         return result;
      }

      private string ColorForWitness(WitnessEntry entry)
      {
         string key = entry.HeroStringId ?? entry.Name ?? "";
         int hash = Math.Abs(key.GetHashCode());

         return WitnessPalette[hash % WitnessPalette.Length];
      }

      /// <summary>
      ///   Closes a captive scene gracefully after a model refusal: replaces the would-be
      ///   refusal line with a terse, non-graphic in-character ending, then ends the scene so
      ///   the player never sees the guardrail. The end-of-scene toll and memory still run at
      ///   window close. Gender-neutral wording so it fits a male or female prisoner.
      /// </summary>
      private void ConcludeCaptiveSceneAfterRefusal(
         ChatMessageViewModel placeholder,
         ChatSpeaker speaker,
         NpcProfile profile)
      {
         const string closingLine = "Enough. Throw the prisoner back with the rest — we are done here.";
         const string closingNarration =
            "When they have finally had their fill, you are hauled up by the arms and dragged, " + "bound and spent, back into the dark. The ordeal is over — for now.";

         ReplacePlaceholder(placeholder, closingLine, speaker);
         RecordTranscript(false, speaker.Name, speaker.Hero?.StringId, closingLine);
         // The record keeps the English (the next prompt reads it); the window shows the player's language.
         AppendNarrationShown(closingNarration,
            CrText.T("{=CR_CHAT_RefusalClosing}When they have finally had their fill, you are hauled up by the arms and dragged, bound and spent, back into the dark. The ordeal is over, for now."));

         _conversationEnded = true;
         _sceneContinuations = 0;
         IsScenePaused = false;
         IsPrivateRequestVisible = false;
         CloseButtonText = CrText.T("{=CR_COMMON_Leave}Leave");
         IsPleaseContinueVisible = true;
         NotifyConversationEndedChanged();
         AppendSystemMessage(CrText.T("{=CR_CHAT_HasEnded}{NAME} has ended the conversation.", ("NAME", profile?.Name)), false);
         ModLog.Info($"[SCENE] model refusal intercepted — scene concluded in character for {profile?.Name}.");
      }

      // ── Address detection ─────────────────────────────────────────────────
      // Heuristics live in AddressedSpeakerDetector (pure, testable); this method
      // only assembles the current participants (main NPC + hero witnesses).

      /// <summary>
      ///   Returns the hero id of the participant the player is addressing, or null when
      ///   none is explicitly addressed (caller keeps the sticky addressee). A bare
      ///   mention is NOT an address — only a stage direction or a vocative counts.
      /// </summary>
      private string DetectAddressedParticipant(string text)
      {
         var participants = new List<AddressedSpeakerDetector.Participant>();
         if (_npcHero != null)
            participants.Add(new AddressedSpeakerDetector.Participant(
               _npcHero.StringId, AddressedSpeakerDetector.DistinctiveNameTokens(_npcName)));
         foreach (WitnessEntry w in _witnesses)
            if (!string.IsNullOrEmpty(w.HeroStringId))
               participants.Add(new AddressedSpeakerDetector.Participant(
                  w.HeroStringId, AddressedSpeakerDetector.DistinctiveNameTokens(w.Name)));

         return AddressedSpeakerDetector.Detect(text, participants);
      }

      /// <summary>
      ///   Ends a captive scene cleanly once the director's final Conclude beat has played: the
      ///   captor already wrote its own ending, so we only lock input to a Leave button — no extra
      ///   summary narration on top of it.
      /// </summary>
      private void EndCaptiveSceneSoftly(NpcProfile profile)
      {
         _conversationEnded = true;
         _sceneContinuations = 0;
         IsScenePaused = false;
         IsPrivateRequestVisible = false;
         CloseButtonText = CrText.T("{=CR_COMMON_Leave}Leave");
         IsPleaseContinueVisible = true;
         NotifyConversationEndedChanged();
         ModLog.Info($"[SCENE] director reached Conclude — scene ended after {_captiveBeatCount} beat(s).");
      }

      /// <summary>
      ///   A tale's arc played its final beat: the conversation is over, the input locks to a Leave button so the player reads
      ///   the last reply. The arc's close holds whatever the MCM says of characters ending conversations: it is the tale's
      ///   structure, not a character's whim (ROADMAP, the arc's proposed close).
      /// </summary>
      private void EndTaleArcSoftly()
      {
         _conversationEnded = true;
         IsSendEnabled = false;
         IsPrivateRequestVisible = false;
         CloseButtonText = CrText.T("{=CR_COMMON_Leave}Leave");
         NotifyConversationEndedChanged();
         // As an ordinary close does (Gabriel, 18/07/2026: a greyed input alone reads as the chat going dead).
         AppendSystemNotice(SceneCloseNotice());
         ModLog.Info($"[TALE] the arc's last reply is in; the conversation with {_npcName} ends.");
      }

      // Gabriel (26/10/2026): "lorsque le stage est termine, il faudrait indiquer 'close this conversation to continue'".
      private static string SceneCloseNotice() => CrText.T("{=CR_CHAT_SceneClose}The scene has come to its close. Close this conversation to continue...");

      /// <summary>A tale's scene has ended by itself: the input locks to a Leave button, and the player is told to close.</summary>
      private void EndExplorationSoftly()
      {
         _conversationEnded = true;
         IsSendEnabled = false;
         IsPrivateRequestVisible = false;
         CloseButtonText = CrText.T("{=CR_COMMON_Leave}Leave");
         NotifyConversationEndedChanged();
         AppendSystemNotice(SceneCloseNotice());
      }

      /// <summary>Ends the scene after a successful escape — input locks to a Leave button.</summary>
      private void EndSceneAfterEscape(NpcProfile profile)
      {
         _conversationEnded = true;
         _sceneContinuations = 0;
         IsScenePaused = false;
         IsPrivateRequestVisible = false;
         CloseButtonText = CrText.T("{=CR_COMMON_Leave}Leave");
         NotifyConversationEndedChanged();
         AppendSystemMessage(CrText.T("{=CR_CHAT_TearFree}You tear free and escape into the night. (The actual release applies as you leave.)"), true);
         ModLog.Info($"[ESCAPE] scene ended — player escaped from {profile?.Name}.");
      }

      // -- Story archive (Gabriel, 17/11/2026) --------------------------------------------------------------
      // Every line, narration, note and deed of a conversation enters the story archive, always, whatever the switches
      // say: "le joueur peut activer, desactiver, reactiver"; a switch governs only what reaches a prompt. The episode is
      // the conversation's session (CrConversation.SessionId, the id LineSpoken and ShowPicture carry). Who heard a line
      // is written on the line: the room changes inside a scene (a private audience clears it, a companion steps out).

      private string _archiveEpisodeOpenedFor;
      private string _archiveFallbackEpisodeId;
      private bool _archiveComplained;
      private StoryArchiveStore _archiveOverride;

      /// <summary>cr.test seam: this chat writes into <paramref name="store" /> instead of the campaign's archive.</summary>
      internal void ArchiveToForDiagnostics(StoryArchiveStore store) => _archiveOverride = store;

      /// <summary>
      ///   cr.test: makes this window a council sitting of <paramref name="scope" /> without opening it (no opener call to the
      ///   model, no saved council session), so a self-test can drive a council turn's bookkeeping.
      /// </summary>
      internal void SeatAsCouncilForDiagnostics(CouncilScope scope)
      {
         _mode = ChatMode.Conversation;
         _councilScope = scope;
      }

      /// <summary>The story archive episode this conversation writes into: the long memory never recalls it.</summary>
      internal string ArchiveEpisodeForRecall => _archiveEpisodeOpenedFor ?? CrConversation.OpenSessionId;

      private string ArchiveEpisodeId => CrConversation.OpenSessionId ?? _archiveEpisodeOpenedFor ?? (_archiveFallbackEpisodeId ??= "chat-" + Guid.NewGuid().ToString("N").Substring(0, 12));

      private string ArchiveSceneKind()
         => _envoy != null ? "envoy"
            : _exploration != null ? "exploration"
            : _councilParticipants.Count > 0 ? "council"
            : _mode == ChatMode.CaptiveEncounter || IsCaptiveEncounter ? "captive"
            : _mode == ChatMode.Commoner ? "commoner"
            : "conversation";

      private static string ArchivePlaceId()
      {
         try { return (MobileParty.MainParty?.CurrentSettlement ?? Hero.MainHero?.CurrentSettlement)?.StringId; }
         catch { return null; }
      }

      /// <summary>The heroes in the room right now, the player excepted: the host, then each witness.</summary>
      private List<string> ArchiveAudience()
      {
         var heard = new List<string>();
         if (!string.IsNullOrEmpty(_npcHero?.StringId)) heard.Add(_npcHero.StringId);
         // A brigand captor has no hero, but a recurring nemesis keeps a profile: he heard every word of his own scene.
         else if (!string.IsNullOrEmpty(_captiveEncounterProfile?.Id)) heard.Add(_captiveEncounterProfile.Id);
         foreach (WitnessEntry w in _witnesses)
            if (!string.IsNullOrEmpty(w?.HeroStringId) && !heard.Contains(w.HeroStringId))
               heard.Add(w.HeroStringId);

         return heard;
      }

      /// <summary>Opens this conversation's episode in the archive once: the scene, the place, who is present and why.</summary>
      private void EnsureArchiveEpisode(StoryArchiveStore store)
      {
         string episode = ArchiveEpisodeId;
         if (_archiveEpisodeOpenedFor == episode) return;

         _archiveEpisodeOpenedFor = episode;
         var present = new List<StoryArchiveParticipant>();
         string hostName = _mode == ChatMode.Commoner ? _commonerProfile?.Name : _npcName;
         if (!string.IsNullOrWhiteSpace(hostName) && _envoy == null && _exploration == null)
            present.Add(new StoryArchiveParticipant {HeroId = _npcHero?.StringId ?? _captiveEncounterProfile?.Id, Name = hostName, Role = "host"});
         foreach (WitnessEntry w in _witnesses)
            if (w != null)
               present.Add(new StoryArchiveParticipant {
                  HeroId = w.HeroStringId, Name = w.Name,
                  Role = w.IsCaptiveVictim || w.IsBroughtCaptive ? "captive" : w.IsPlayerCompanion ? "companion" : "witness"
               });

         List<string> audience = ArchiveAudience();
         store.Append(new StoryArchiveRecord {
            Kind = StoryArchiveKind.EpisodeStart, EpisodeId = episode, SceneKind = ArchiveSceneKind(), Time = CampaignTime.Now.ToDays,
            PlaceId = ArchivePlaceId(), PlaceName = _storyLocation, Participants = present, Audience = audience,
            Tags = new List<string>(audience), Text = _envoy != null || _exploration != null ? _npcName : null
         });
      }

      /// <summary>Writes one record of this conversation into the story archive. Never throws.</summary>
      private void ArchiveRecord(StoryArchiveKind kind, bool isPlayer, string name, string heroId, string text, string actionType = null, bool refused = false)
      {
         try
         {
            StoryArchiveStore store = _archiveOverride ?? NpcMemoryCampaignBehavior.Instance?.StoryArchive;
            if (store == null || Campaign.Current == null || string.IsNullOrWhiteSpace(text)) return;

            EnsureArchiveEpisode(store);
            List<string> audience = ArchiveAudience();
            var tags = new List<string>(audience);
            string speakerId = isPlayer ? Hero.MainHero?.StringId : heroId;
            if (!string.IsNullOrEmpty(speakerId) && !tags.Contains(speakerId)) tags.Add(speakerId);
            store.Append(new StoryArchiveRecord {
               Kind = kind, EpisodeId = ArchiveEpisodeId, SceneKind = ArchiveSceneKind(), Time = CampaignTime.Now.ToDays,
               PlaceId = ArchivePlaceId(), PlaceName = _storyLocation, SpeakerId = speakerId,
               SpeakerName = isPlayer ? Hero.MainHero?.Name?.ToString() ?? name : name, IsPlayer = isPlayer, Text = text,
               Audience = audience, ActionType = actionType, Refused = refused, Tags = tags,
               // The people and places it names: what links this talk to others about the same matter (Gabriel, 17/11/2026).
               Threads = kind == StoryArchiveKind.Line || kind == StoryArchiveKind.Action ? Mapping.StoryThreadKeys.For(_npcHero, text) : null
            });
         }
         catch (Exception ex)
         {
            if (_archiveComplained) return;

            _archiveComplained = true;
            ModLog.Error($"[STORY ARCHIVE] recording failed (said once per conversation): {ex.GetType().Name}: {ex.Message}");
         }
      }

      /// <summary>
      ///   Threads this conversation is on, learned after its lines were written: the memories a reply spoke of
      ///   ([DISCUSSED]), so a later talk that brings up the same memory recalls this one too. Never throws.
      /// </summary>
      private void ArchiveThreads(IEnumerable<string> keys)
      {
         try
         {
            List<string> list = keys?.Where(k => !string.IsNullOrEmpty(k)).Distinct().ToList();
            StoryArchiveStore store = _archiveOverride ?? NpcMemoryCampaignBehavior.Instance?.StoryArchive;
            if (list == null || list.Count == 0 || store == null || Campaign.Current == null) return;

            EnsureArchiveEpisode(store);
            store.Append(new StoryArchiveRecord {
               Kind = StoryArchiveKind.Thread, EpisodeId = ArchiveEpisodeId, SceneKind = ArchiveSceneKind(), Time = CampaignTime.Now.ToDays, Threads = list
            });
         }
         catch (Exception ex)
         {
            ModLog.Error($"[STORY ARCHIVE] threads not recorded: {ex.GetType().Name}: {ex.Message}");
         }
      }

      /// <summary>
      ///   A deed the game carried out (or refused), into the story archive as the sentence of what the game did
      ///   (StoryArchiveDeed). Every road that executes a deed in a conversation calls it: the model's actions, a
      ///   confirmed spend, the manual action menu.
      /// </summary>
      public void ArchiveDeed(GameAction action, ActionOutcome outcome, string actorName, string actorId)
      {
         if (action == null || outcome == null) return;

         StoryArchiveDeedEntry entry = StoryArchiveDeed.Entry(new StoryArchiveDeedFacts {
            ActionType = action.Type, ActorName = actorName, Message = outcome.Message, AppliedRegard = outcome.AppliedRelationDelta,
            AppliedCoin = outcome.AppliedGoldAmount, Refused = outcome.WasRefused, UnknownVerb = outcome.WasUnknownVerb
         });
         if (entry != null) ArchiveRecord(StoryArchiveKind.Action, false, actorName, actorId, entry.Text, action.Type, entry.Refused);
      }

      // ── Story Log helpers ─────────────────────────────────────────────────

      // Writes the conversation intro once — deferred until the first player
      // message so _witnesses is already populated by SetWitnesses.
      private void EnsureStoryIntro()
      {
         if (_storyIntroWritten) return;
         _storyIntroWritten = true;
         // The meeting itself is now the story archive's episode opening (EnsureArchiveEpisode), which the Story Log renders.
      }

      /// <summary>
      ///   Ends a captive scene that has run past its hard cap with a neutral time-skip summary,
      ///   so an eager model that keeps deferring its climax cannot drag the scene on forever.
      ///   Gender-neutral wording so it fits any prisoner.
      /// </summary>
      private void ForceConcludeLongScene(NpcProfile profile)
      {
         const string summary =
            "Time slips away. Whatever your captors mean to do, they tire of it eventually — " + "the threats, the handling, the long dragging hours — and at last they leave you " + "bound and spent, the ordeal blurring into exhaustion behind you, over for now.";
         // The record keeps the English (the next prompt reads it); the window shows the player's language.
         AppendNarrationShown(summary,
            CrText.T("{=CR_CHAT_LongSceneSummary}Time slips away. Whatever your captors mean to do, they tire of it eventually (the threats, the handling, the long dragging hours) and at last they leave you bound and spent, the ordeal blurring into exhaustion behind you, over for now."));

         _conversationEnded = true;
         _sceneContinuations = 0;
         IsScenePaused = false;
         IsPrivateRequestVisible = false;
         CloseButtonText = CrText.T("{=CR_COMMON_Leave}Leave");
         IsPleaseContinueVisible = true;
         NotifyConversationEndedChanged();
         AppendSystemMessage(CrText.T("{=CR_CHAT_HasEnded}{NAME} has ended the conversation.", ("NAME", profile?.Name)), false);
         ModLog.Info($"[SCENE] safety cap reached ({_captiveBeatCount} beats) — scene force-concluded with a summary.");
      }

      /// <summary>
      ///   Honors witness_leaves actions: one named witness leaves the conversation. Until 13/12/2026 only the player's own
      ///   companion could; Coffee (Discord, 13/12/2026) wanted to talk "without a certain person" without emptying the room,
      ///   and Gabriel ruled that the power between those present decides it: the prompt states, beside each witness, whose
      ///   word sends them out, and the speaker writes the departure. The one check kept here is Gabriel's "c'est le joueur
      ///   qui decidera": the player's own people leave only when the player's own line named them (WitnessAuthorityPolicy).
      ///   Name matching is tolerant (the model may echo a partial or full name), exact names first.
      /// </summary>
      internal void HandleWitnessLeaves(ParsedResponse response)
      {
         if (response?.Actions == null || response.Actions.Count == 0) return;

         foreach (GameAction action in response.Actions)
         {
            if (!string.Equals(action.Type, "witness_leaves",
                   StringComparison.OrdinalIgnoreCase)) continue;

            action.Parameters.TryGetValue("name", out string name);

            if (string.IsNullOrWhiteSpace(name)) continue;

            WitnessEntry match = DepartingWitness(name);

            if (match == null)
            {
               ModLog.Info($"[WITNESSES] witness_leaves '{name}' ignored: no single witness present by that name.");

               continue;
            }

            string playerLine = _transcript.Lines.LastOrDefault(l => l.IsPlayer)?.Text;
            WitnessAnswersTo answersTo = Mapping.WitnessAuthorityReader.AnswersTo(match, _npcHero);
            if (!WitnessAuthorityPolicy.MayLeave(new WitnessDepartureFacts {
                   AnswersTo = answersTo, IsCaptiveVictim = match.IsCaptiveVictim, IsBroughtCaptive = match.IsBroughtCaptive,
                   PlayerNamedThem = WitnessAuthorityPolicy.NamesThem(playerLine, match.Name)
                }))
            {
               if (answersTo == WitnessAnswersTo.ThePlayer && !match.IsCaptiveVictim && !match.IsBroughtCaptive)
                  AppendSystemMessage(CrText.T("{=CR_CHAT_WitnessStaysForPlayer}{NAME} stays: your people leave only at your word.", ("NAME", match.Name)), false);
               ModLog.Info($"[WITNESSES] witness_leaves '{match.Name}' kept in the room ({answersTo}{(match.IsCaptiveVictim || match.IsBroughtCaptive ? ", held captive" : "")}): the player did not send them.");

               continue;
            }

            _witnesses.Remove(match);
            _witnessColors.Remove(match.Name);
            ForgetDepartedFromCast(); // a lord drawn into the talk must not keep speaking once gone
            if (!string.IsNullOrEmpty(match.HeroStringId) && _currentSpeakerHeroId == match.HeroStringId)
               _currentSpeakerHeroId = null; // they left: turns route back to the main NPC
            RefreshWitnessUi();

            AppendSystemMessage(CrText.T("{=CR_CHAT_WitnessLeaves}{NAME} leaves the conversation.", ("NAME", match.Name)), true);
            // Keep the departure in the transcript so every later prompt rebuild
            // knows they are gone and the NPC doesn't keep addressing them.
            RecordTranscript(false, match.Name, match.HeroStringId, "*leaves the conversation*");
            ModLog.Info($"[WITNESSES] '{match.Name}' left the conversation (witness_leaves, answers to {answersTo}).");
         }
      }

      /// <summary>
      ///   Someone present, speaking this turn, took their leave (SpeakerPartingPolicy): they leave the room as a
      ///   witness_leaves for them would, under the same authority rule, and the conversation goes on.
      /// </summary>
      internal void LetTheSpeakerLeave(ChatSpeaker speaker)
      {
         if (speaker == null || string.IsNullOrWhiteSpace(speaker.Name)) return;
         if (!_witnesses.Any(w => string.Equals(w.Name, speaker.Name, StringComparison.OrdinalIgnoreCase)
                                  || (!string.IsNullOrEmpty(speaker.Hero?.StringId) && w.HeroStringId == speaker.Hero.StringId)))
            return; // already gone this turn (a witness_leaves for them was honoured)

         ModLog.Info($"[WITNESSES] {speaker.Name} took their leave while speaking; they leave the room and the conversation goes on.");
         HandleWitnessLeaves(new ParsedResponse {
            Dialogue = string.Empty,
            Actions = new List<GameAction> {new GameAction {Type = "witness_leaves", Parameters = new Dictionary<string, string> {["name"] = speaker.Name}}}
         });
      }

      /// <summary>How many people stand in the room besides the one the conversation is with. For cr.test.</summary>
      internal int WitnessCount => _witnesses.Count;

      /// <summary>The one witness present the model named: an exact name first, else the only one a partial name fits.</summary>
      private WitnessEntry DepartingWitness(string name)
      {
         WitnessEntry exact = _witnesses.FirstOrDefault(w => string.Equals(w.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
         if (exact != null) return exact;

         List<WitnessEntry> partial = _witnesses.Where(w => !string.IsNullOrEmpty(w.Name)
                                                            && (w.Name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0
                                                                || name.IndexOf(w.Name, StringComparison.OrdinalIgnoreCase) >= 0
                                                                || WitnessAuthorityPolicy.NamesThem(name, w.Name)))
                                                .ToList();

         return partial.Count == 1 ? partial[0] : null;
      }

      private ChatSpeaker MainSpeaker()
      {
         // The speaker's profile must ALWAYS follow the speaker's hero (_npcHero), so a captor never wears
         // another hero's memories and a scene's events are never written to the wrong person. Resolve it live
         // from the store by the current hero's id; the mode/last-conversation caches are only a fallback for a
         // heroless speaker (a synthetic bandit captor) or before the hero's profile is persisted. The old code
         // consulted the session-lifetime DialogFlow.Profile FIRST, which stayed pinned to the last companion
         // chatted with and so bled into captive scenes (the "Garios thinks he's Fercread" report).
         NpcProfile heroOwn = _npcHero != null
            ? NpcMemoryCampaignBehavior.Instance?.Store?.Get(_npcHero.StringId)
            : null;
         NpcProfile profile = SpeakerProfileSelector.Select(
            heroOwn,
            _audienceReason != CompanionAudienceReason.None, _audienceProfile,
            IsCaptiveEncounter, _captiveEncounterProfile,
            _captorScene, _captorSceneProfile,
            NpcMemoryCampaignBehavior.Instance?.DialogFlow?.Profile);

         return new ChatSpeaker {
            IsMain = true,
            Hero = _npcHero,
            Name = _npcName,
            Profile = profile,
            Color = null
         };
      }

      /// <summary>
      ///   Logs the current GPU-memory usage next to how many chat render-targets are live (message bubbles and,
      ///   of those, the ones still holding a character tableau), so a VRAM climb can be lined up against the
      ///   resources the chat is actually holding. Diagnostic only — read once per LLM turn.
      /// </summary>
      private void LogVramSample(string tag)
      {
         int livePortraits = 0;
         for (int i = 0; i < _messages.Count; i++)
            if (_messages[i]?.HasLivePortrait == true) livePortraits++;

         ModLog.Info($"[VRAM] {tag} | {VramProbe.Describe()} | bubbles={_messages.Count} livePortraits={livePortraits}");
      }

      private ChatMessageViewModel MakeSpeakerMessage(ChatSpeaker speaker, string text)
      {
         // A voiced secondary aggressor (collective captive scene) is heroless but carries his OWN troop face, so
         // his beat does not render under the lead captor's portrait (the DISPLAY rule). Checked first, before the
         // heroless-main fallback below, which would otherwise hand him the lead's face.
         if (speaker.PortraitCharacter != null && speaker.Hero?.CharacterObject == null)
            return new ChatMessageViewModel(speaker.PortraitCharacter, speaker.Name, text, false);

         // A heroless main speaker (synthesized bandit captor) renders from the fallback troop face.
         if (speaker.IsMain && speaker.Hero?.CharacterObject == null && _npcPortraitCharacter != null)
            return new ChatMessageViewModel(_npcPortraitCharacter, speaker.Name, text, false);

         ChatMessageViewModel msg = speaker.IsMain || string.IsNullOrEmpty(speaker.Color)
            ? new ChatMessageViewModel(speaker.Hero, speaker.Name, text, false)
            : new ChatMessageViewModel(speaker.Hero, speaker.Name, text, speaker.Color);

         // A freshly-minted nemesis Hero's tableau may not be renderable yet on the first encounter; fall back
         // to the band's troop face so his line still carries an avatar (a player-reported "no portrait" bug).
         if (speaker.IsMain && !msg.HasLivePortrait && _npcPortraitCharacter != null)
            return new ChatMessageViewModel(_npcPortraitCharacter, speaker.Name, text, false);

         return msg;
      }

      // ── Sprint 15B helpers ────────────────────────────────────────────────

      /// <summary>
      ///   cr.test all seam: records a line into this chat's transcript exactly as a real turn would, so the
      ///   sweep can drive a briefing to its close without an LLM, a window, or a player typing.
      /// </summary>
      public void RecordPlayerLineForDiagnostics(string text)
         => RecordTranscript(true, Hero.MainHero?.Name?.ToString() ?? "the player", null, text);

      private void RecordTranscript(bool isPlayer, string name, string heroId, string text, bool isNarration = false)
      {
         _transcript.Record(new TranscriptLine {IsPlayer = isPlayer, SpeakerName = name, SpeakerHeroId = heroId, Text = text, IsNarration = isNarration});
         RaiseSpeechLine(isPlayer, name, heroId, text, isNarration);
         NoteLoggedLine(isPlayer, name, text, isNarration);
         ArchiveRecord(StoryArchiveDeed.KindOfTranscriptLine(isPlayer, isNarration, text), isPlayer, name, heroId, text);
      }

      /// <summary>
      ///   Extension Surface (TTS/subtitle addons): mirror each displayed line out through
      ///   <see cref="CrConversation.LineSpoken" /> the moment it is committed, attributed and voice-selectable.
      ///   Every displayed spoken line and narration funnels through <see cref="RecordTranscript" />, so this is
      ///   the one place to raise it. The only extra emissions are the player's own line and rare out-of-character
      ///   notes, both flagged IsPlayer, which a voice-over addon skips with a single check. Fail-soft.
      /// </summary>
      private void RaiseSpeechLine(bool isPlayer, string name, string heroId, string text, bool isNarration)
      {
         try
         {
            Hero speaker = isPlayer
               ? Hero.MainHero
               : !string.IsNullOrEmpty(heroId) ? Hero.FindFirst(h => h != null && h.StringId == heroId) : null;

            bool isWitness = !isPlayer && !isNarration
                             && !string.IsNullOrEmpty(heroId) && heroId != _npcHero?.StringId;

            CrConversation.RaiseLineSpoken(new CrSpeechLine(
               _npcHero?.StringId, heroId, name, isPlayer, isNarration, isWitness,
               speaker?.IsFemale ?? false, speaker?.Culture?.StringId, text));
         }
         catch (Exception ex)
         {
            ModLog.Error($"[SPEECH EVENT] raise failed: {ex.GetType().Name}: {ex.Message}");
         }
      }

      /// <summary>
      ///   A brigand captor learns the player's name only if the prisoner gives it up (a brigand has no
      ///   register). When the player's line names them, record it on the captor's profile so the scene, and
      ///   a recurring nemesis across later captures, may use it (Gabriel 2026-07-19). Only for a brigand
      ///   captor: a lord already knows the name, and only once (idempotent). The Store.Set persists it for a
      ///   nemesis; an ephemeral synthesized bandit is never saved, which is fine (the name lives only for
      ///   this scene, where the conversation history carries it anyway).
      /// </summary>
      private void MaybeLearnPlayerNameFromCaptive(string playerMessage)
      {
         if (!IsCaptiveEncounter || !_captiveEncounterIsBandit) return;
         if (_captiveEncounterProfile is not {CaptorLearnedPlayerName: false}) return;
         if (!PlayerNameRevealPolicy.MentionsOwnName(playerMessage, Hero.MainHero?.Name?.ToString())) return;

         _captiveEncounterProfile.CaptorLearnedPlayerName = true;
         NpcMemoryCampaignBehavior.Instance?.Store?.Set(_captiveEncounterProfile);
         ModLog.Info($"[CAPTIVE] {_captiveEncounterProfile.Name} learned the player's name from the prisoner.");
      }

      private void RefreshWitnessUi()
      {
         // Whoever left the room leaves the cast too (the participants panel, 29/10/2026): a departed voice must
         // neither keep the scene an ensemble nor hold one of the three seats.
         ForgetDepartedFromCast();

         bool any = _witnesses.Count > 0;
         // The line opens the participants panel (RaveN017Mod, 29/10/2026), so it says so.
         string baseList = any
            ? "Present: " + string.Join(" · ", _witnesses.Select(w => w.Name)) + (IsParticipantsAvailable ? "   (click: who speaks)" : "")
            : "";

         // Sprint 15B: when addressing a witness, surface it so a misfire is visible.
         if (!string.IsNullOrEmpty(_currentSpeakerHeroId))
         {
            WitnessEntry cur = _witnesses.FirstOrDefault(w => w.HeroStringId == _currentSpeakerHeroId);
            WitnessesText = cur == null
               ? baseList
               : $"▸ Speaking to {cur.Name}      {baseList}";
         }
         else
         {
            WitnessesText = baseList;
         }

         HasWitnesses = any;
         // Shown whenever there is someone to send out and no request is waiting: asked again after a refusal, gone when
         // only the player and the main character remain (Gabriel, 03/10/2026).
         IsPrivateRequestVisible = PrivacyVerdict() != PrivateAudienceVerdict.Unavailable;

         // The round-table button is offered whenever there is a group to go round (witnesses present), outside
         // captive scenes and once the conversation has not been ended. Left AVAILABLE in the companion-briefing
         // chat, revised per Gabriel's ruling: this is now a real multi-participant scene like any other, so the
         // player may open the floor to every chosen companion at once, exactly as elsewhere.
         IsRoundTableVisible = _roundTable.ComputeVisible(_witnesses.Count, IsCaptiveEncounter, _conversationEnded);
         RefreshParticipants();
      }

      /// <summary>A ChatSpeaker for a present witness (resolved Hero + stored profile + colour), or null if gone.</summary>
      private ChatSpeaker SpeakerForWitness(WitnessEntry w)
      {
         if (string.IsNullOrEmpty(w?.HeroStringId)) return null;

         Hero h = Hero.FindFirst(x => x.StringId == w.HeroStringId);
         NpcProfile p = NpcMemoryCampaignBehavior.Instance?.Store?.Get(w.HeroStringId);

         if (h == null || p == null) return null;

         _witnessColors.TryGetValue(w.Name, out string color);

         return new ChatSpeaker {
            IsMain = false,
            Hero = h,
            Name = w.Name,
            Profile = p,
            Color = color ?? WitnessPalette[0]
         };
      }

      /// <summary>
      ///   A ChatSpeaker for an ACTIVE participant by hero id: the anchor resolves to <see cref="MainSpeaker" />,
      ///   a promoted witness to their witness speaker. Null when the id is not a present hero with a profile.
      /// </summary>
      private ChatSpeaker SpeakerForActive(string heroId)
      {
         if (string.IsNullOrEmpty(heroId)) return null;
         if (heroId == _npcHero?.StringId) return MainSpeaker();

         WitnessEntry w = _witnesses.FirstOrDefault(x => x?.HeroStringId == heroId);

         return w != null ? SpeakerForWitness(w) : null;
      }

      /// <summary>Every present witness that resolves to a live hero with a profile, as ChatSpeakers.</summary>
      private List<ChatSpeaker> PresentWitnessSpeakers()
      {
         var list = new List<ChatSpeaker>();
         foreach (WitnessEntry w in _witnesses)
         {
            ChatSpeaker s = SpeakerForWitness(w);
            if (s != null) list.Add(s);
         }

         return list;
      }

      /// <summary>The main NPC followed by every present witness, as ChatSpeakers (for the button round-table).</summary>
      private List<ChatSpeaker> AllPresentSpeakers()
      {
         var list = new List<ChatSpeaker> {MainSpeaker()};
         list.AddRange(PresentWitnessSpeakers());

         return list;
      }

      /// <summary>Removes a placeholder bubble entirely (used for a narration-only turn).</summary>
      private void RemovePlaceholder(ChatMessageViewModel placeholder)
      {
         int idx = _messages.IndexOf(placeholder);
         if (idx >= 0) _messages.RemoveAt(idx);
      }

      /// <summary>
      ///   Renders the NPC/captor turn into its placeholder and returns the spoken line used for
      ///   downstream logic. When the model produced only [NARRATION] and no spoken line (common
      ///   with weaker models that ignore the tags), the empty dialogue bubble is dropped — the
      ///   narration line (appended separately) carries the beat — and an empty string is returned.
      ///   Only when there is neither dialogue nor narration do we fall back to "(silence...)".
      /// </summary>
      /// <param name="allowSilentSpeaker">
      ///   Council narrator model: true for a real council, where <paramref name="speaker" /> is the anchor
      ///   seated like any other member, not privileged to reply every turn. When true, a response carrying
      ///   [WITNESS_REACTION] blocks (other seated members spoke, even if the anchor and the narrator both
      ///   stayed silent) also drops the placeholder cleanly instead of falling back to "(silence...)" under
      ///   the anchor's own name for a turn they simply chose not to speak on.
      /// </param>
      private string RenderNpcTurn(ChatMessageViewModel placeholder, ChatSpeaker speaker, ParsedResponse response, bool allowSilentSpeaker = false)
      {
         if (!string.IsNullOrWhiteSpace(response?.Dialogue))
         {
            ReplacePlaceholder(placeholder, NovelShown(response.Dialogue), speaker);

            return response.Dialogue;
         }

         if (!string.IsNullOrWhiteSpace(response?.Narration)
             || (allowSilentSpeaker && response?.WitnessReactions is {Count: > 0}))
         {
            RemovePlaceholder(placeholder); // narration-only (or council: other members carried it), no empty bubble

            return string.Empty;
         }

         ReplacePlaceholder(placeholder, "(silence...)", speaker);

         return "(silence...)";
      }

      private void ReplacePlaceholder(ChatMessageViewModel placeholder, string newText, ChatSpeaker speaker)
      {
         int idx = _messages.IndexOf(placeholder);

         if (idx < 0) return;
         _messages.RemoveAt(idx);
         _messages.Insert(idx, MakeSpeakerMessage(speaker, newText));
         ChatManager.ScrollToBottom();
      }

      /// <summary>
      ///   Resolves who the player is addressing this turn and updates the sticky
      ///   <see cref="_currentSpeakerHeroId" />. Detection prefers a participant named
      ///   inside a *stage direction*, then a vocative; otherwise the previous addressee
      ///   sticks. Falls back to the main NPC when the addressee can't be resolved.
      /// </summary>
      private ChatSpeaker ResolveAddressedSpeaker(string text)
      {
         string detectedId = DetectAddressedParticipant(text);

         if (detectedId == null) return SpeakerForCurrent();
         string resolvedId = detectedId == _npcHero?.StringId
            ? null
            : detectedId;

         if (resolvedId == _currentSpeakerHeroId) return SpeakerForCurrent();
         string previousName = string.IsNullOrEmpty(_currentSpeakerHeroId)
            ? _npcName
            : SpeakerForCurrent().Name;
         _currentSpeakerHeroId = resolvedId;
         string newName = string.IsNullOrEmpty(resolvedId)
            ? _npcName
            : SpeakerForCurrent().Name;
         ModLog.Info($"[ADDRESS] turn routed to {newName} (was {previousName})");

         // Spotlight pillar: addressing a witness by name draws them INTO the conversation for good, not just for
         // this turn. Promote them to a full participant; from here the ensemble turn lets them keep speaking.
         if (!string.IsNullOrEmpty(resolvedId) && _cast?.Promote(resolvedId) == true)
            ModLog.Info($"[SPOTLIGHT] {newName} promoted to an active participant (addressed by the player).");

         return SpeakerForCurrent();
      }

      /// <summary>
      ///   Draws THIS turn's verdict for whatever the captive player physically attempts. The model is told
      ///   the answer and narrates it; it never gets to decide, because a model judging the struggle it is
      ///   also writing always sides with the scene it meant to tell. Null outside a captive scene, and on a
      ///   synthetic scene cue (no player line, so nothing to adjudicate).
      /// </summary>
      private bool? RollCaptiveAttemptVerdict(bool suppressPlayerLine)
      {
         if (!IsCaptiveEncounter || suppressPlayerLine) return null;

         Hero player = Hero.MainHero;
         if (player == null) return null;

         int health = player.MaxHitPoints > 0
            ? player.HitPoints * 100 / player.MaxHitPoints
            : 100;
         int roll = MBRandom.RandomInt(100);
         bool succeeds = CaptiveActionOutcomePolicy.Succeeds(roll, health);
         ModLog.Info($"[AGENCY] captive attempt verdict: roll {roll} vs {CaptiveActionOutcomePolicy.SuccessChance(health)}% "
                   + $"(health {health}%) -> {(succeeds ? "SUCCEEDS" : "FAILS")}");

         return succeeds;
      }

      /// <summary>
      ///   Resolves a captive escape attempt. The captor's already-written line shows the START
      ///   of the scuffle; the OUTCOME is fate's: the bridge rolls and (on success) commits the
      ///   freeing, then a tightly-constrained beat narrates the captor losing the prisoner (or,
      ///   on failure, reasserting). The LLM can never reverse a committed escape.
      /// </summary>
      private void ResolveEscapeAttempt(
         ChatMessageViewModel placeholder,
         ChatSpeaker speaker,
         NpcProfile profile,
         string npcLine,
         ParsedResponse response)
      {
         // Show the captor's start-of-struggle reaction (it was told to stop before the outcome).
         // A narration-led turn keeps its emitted order: narration before the spoken line, in the
         // bubbles as in the transcript/story entries AppendNarration writes.
         bool narrationFirst = response?.NarrationBeforeDialogue == true && !string.IsNullOrWhiteSpace(response.Narration);
         if (narrationFirst)
            AppendNarration(response.Narration, placeholder);
         ReplacePlaceholder(placeholder, npcLine, speaker);
         RecordTranscript(false, speaker.Name, speaker.Hero?.StringId, npcLine);
         if (!narrationFirst && !string.IsNullOrWhiteSpace(response?.Narration))
            AppendNarration(response.Narration);

         // ONE escape attempt per captivity event (Gabriel 2026-07-20). Once this event's attempt is spent, a
         // further bid is absorbed by the fiction: the captor's line above already answers it, and we arm
         // NOTHING, so the scene carries on instead of looping back into the fight.
         if (CaptiveEscapeCoordinator.EscapeAlreadySpent)
         {
            IsSendEnabled = !_conversationEnded;
            ModLog.Info("[ESCAPE] a further break was refused: this captivity event's one attempt is already spent.");

            return;
         }

         // 2026-07-20: the escape is no longer a narrated roll. It becomes a REAL fight-or-flee encounter, staged
         // after this chat closes (see CaptiveEscapeCoordinator). Build the roster: the real captor FIRST so the
         // player faces HIM in the flesh, then a bandit filler per present witness, capped at three. The OUTCOME
         // of the fight, not the LLM, decides freedom; nothing is freed here.
         var roster = new List<CharacterObject> {speaker.Hero?.CharacterObject};
         foreach (WitnessEntry w in _witnesses)
         {
            if (roster.Count >= 3) break;             // captor + up to two others
            if (w.IsPlayerCompanion) continue;         // your own people never fight you
            Hero wh = string.IsNullOrEmpty(w.HeroStringId)
               ? null
               : Hero.FindFirst(h => h != null && h.StringId == w.HeroStringId);
            roster.Add(wh?.CharacterObject);           // a real hero as himself, a synthetic man as a bandit filler
         }

         // If the player LOSES the fight, the scene RESUMES: reopen the captive chat with the captor reacting to
         // the beaten-back prisoner. Capture the scene's data now, as values (the VM is torn down at chat close).
         Hero captorHero = speaker.Hero;
         NpcProfile captorProfile = _captiveEncounterProfile;
         var witnessesForResume = new List<WitnessEntry>(_witnesses);
         CaptiveSceneIntent resumeIntent = _captiveEncounterIntent;
         bool resumeCollective = _captiveEncounterIsCollective;

         void ResumeOnLoss() => ChatManager.OpenForCaptiveEncounter(
            captorHero, captorProfile, witnessesForResume, resumeCollective, resumeIntent,
            openingOverride: CaptiveEscapeCoordinator.ResumeAfterLostEscapeCue);

         CaptiveEscapeCoordinator.Arm(roster, speaker.Hero, _captiveEncounterIsBandit, ResumeOnLoss);

         // Deliberate transition: lock input and leave only the close button. Clicking it closes the chat, and the
         // coordinator stages the encounter on the next tick, on the live map (we never return to the chat).
         _conversationEnded = true;
         _sceneContinuations = 0;
         IsScenePaused = false;
         IsPrivateRequestVisible = false;
         IsPleaseContinueVisible = false;
         IsSendEnabled = false;
         CloseButtonText = CrText.T("{=CR_CHAT_BreakForIt}Break for it");
         NotifyConversationEndedChanged();
         AppendSystemMessage(CrText.T("{=CR_CHAT_SteelYourself}You steel yourself, and make your break for it..."), false);
         ModLog.Info($"[ESCAPE] armed from chat; captor={speaker.Name}, {roster.Count} aggressor(s). Awaiting the 'Break for it' click.");
      }

      /// <summary>
      ///   Resolves a captor's decision to free the player. Unlike escape there is no roll: the captor chose
      ///   this, so their parting line stands. The bridge re-validates the release gate and commits the
      ///   freeing (deferred to scene close so the window is not disrupted, like escape); the scene then ends.
      /// </summary>
      private void ResolveCaptorRelease(
         ChatMessageViewModel placeholder,
         ChatSpeaker speaker,
         NpcProfile profile,
         string npcLine,
         ParsedResponse response,
         Func<Hero, bool> term = null)
      {
         bool narrationFirst = response?.NarrationBeforeDialogue == true && !string.IsNullOrWhiteSpace(response.Narration);
         if (narrationFirst)
            AppendNarration(response.Narration, placeholder);
         ReplacePlaceholder(placeholder, npcLine, speaker);
         RecordTranscript(false, speaker.Name, speaker.Hero?.StringId, npcLine);
         if (!narrationFirst && !string.IsNullOrWhiteSpace(response?.Narration))
            AppendNarration(response.Narration);

         bool freed = term != null
            ? term(speaker.Hero)
            : NpcMemoryCampaignBehavior.Instance?.GameStateBridge?.CommitCaptorRelease(speaker.Hero) ?? false;
         ModLog.Info($"[RELEASE] captor {speaker.Name} release {(freed ? "committed — player freed at scene close" : "refused by the gate")}.");

         _conversationEnded = true;
         _sceneContinuations = 0;
         IsScenePaused = false;
         IsPrivateRequestVisible = false;
         CloseButtonText = CrText.T("{=CR_COMMON_Leave}Leave");
         IsPleaseContinueVisible = true;
         NotifyConversationEndedChanged();
         AppendSystemMessage(freed ? CrText.T("{=CR_CHAT_SetYouFree}{NAME} has set you free.", ("NAME", profile?.Name)) : CrText.T("{=CR_CHAT_HasEnded}{NAME} has ended the conversation.", ("NAME", profile?.Name)), false);
      }

      /// <summary>
      ///   Resolves a duel called for in conversation. The prompt forbids the NPC from answering its own
      ///   challenge (it stops at the words), so everything after them is settled here: eligibility is
      ///   re-validated against the LIVE facts, and when the PLAYER is the one calling the NPC out,
      ///   <see cref="DuelAcceptancePolicy" /> weighs whether they take the field, from their honour, valour,
      ///   fear and grudges. Nothing is staged from inside the chat window: a mission cannot open over it, so
      ///   the fight is ARMED and <see cref="DuelCoordinator" /> opens it once the chat has closed, exactly as
      ///   the captive escape does.
      /// </summary>
      private void ResolveDuelChallenge(
         ChatMessageViewModel placeholder,
         ChatSpeaker speaker,
         NpcProfile profile,
         string npcLine,
         ParsedResponse response)
      {
         // The challenge itself was spoken: show it whatever comes of it. Narration keeps its emitted order,
         // as in every other resolver here.
         bool narrationFirst = response?.NarrationBeforeDialogue == true && !string.IsNullOrWhiteSpace(response.Narration);
         if (narrationFirst)
            AppendNarration(response.Narration, placeholder);
         ReplacePlaceholder(placeholder, npcLine, speaker);
         RecordTranscript(false, speaker.Name, speaker.Hero?.StringId, npcLine);
         if (!narrationFirst && !string.IsNullOrWhiteSpace(response?.Narration))
            AppendNarration(response.Narration);

         Hero opponent = speaker.Hero;

         // A witness present in the room but not this turn's interlocutor is speaking on their OWN turn: a
         // quarrel with someone else in the room, not the player (challenge_duel carries no target parameter,
         // so whoever speaks becomes "opponent" no matter who the fiction actually names). Player report
         // 2026-08-14: with player+A+B+C present, the quarrel was written A-vs-C, but the mod armed C-vs-player.
         // Absorb it into the fiction instead: the line already stands, nothing is armed. TRUE NPC-vs-NPC
         // duels (A challenges C, player spectates) are a deliberately-separate FUTURE increment of the Duels
         // pillar; this guard only prevents the player being dragged into a fight that was never theirs.
         if (!DuelInterlocutorPolicy.IsDirectInterlocutor(speaker.IsMain, speaker.Hero?.StringId, _currentSpeakerHeroId))
         {
            IsSendEnabled = !_conversationEnded;
            ModLog.Info($"[DUEL] {speaker.Name} called for steel on their own turn (not the player's interlocutor), absorbed into fiction, nothing armed.");

            return;
         }

         ArmOrRefuseDuel(opponent, profile, speaker.Name, ChallengerIsPlayer(response), SpiritOfTheChallenge(response),
            wagerAsked: WagerOfTheChallenge(response));
      }

      /// <summary>
      ///   The player calls this character out, from the action menu rather than through the model. Their own
      ///   words go into the transcript first, so the NPC's next line is spoken by someone who was challenged,
      ///   and then the SAME road every LLM-emitted challenge takes: admissibility, the NPC's answer, and either
      ///   a refusal that costs them or a duel armed for the moment the chat closes.
      /// </summary>
      void IManualActionMenuHost.ChallengeToDuel()
      {
         Hero opponent = _npcHero;
         if (opponent == null) return;

         const string spoken = "I call you out. Draw your steel and answer me.";

         AppendPlayerMessage(spoken);
         RecordTranscript(true, "You", Hero.MainHero?.StringId, spoken);

         ArmOrRefuseDuel(opponent, ((IManualActionMenuHost) this).Profile, opponent.Name?.ToString(), playerIssued: true);
      }

      /// <summary>
      ///   cr.duel_take_field: the player's challenge to the character of the open chat, taken up, down the very road a
      ///   real challenge takes once accepted (the admissibility check, the arming, the "Take the field" close). Only the
      ///   NPC's own answer is skipped, so a crash on taking the field can be reproduced at will (Thoragoros1, 08/10/2026).
      /// </summary>
      internal string DebugChallengeTakenUp()
      {
         Hero opponent = _npcHero;
         if (opponent == null) return "This conversation has no character to call out.";

         const string spoken = "I call you out. Draw your steel and answer me.";
         AppendPlayerMessage(spoken);
         RecordTranscript(true, "You", Hero.MainHero?.StringId, spoken);
         ArmOrRefuseDuel(opponent, ((IManualActionMenuHost) this).Profile, opponent.Name?.ToString(), playerIssued: true, forceAccept: true);

         return DuelCoordinator.IsArmed
            ? $"{opponent.Name} takes up the challenge. Close the conversation with \"Take the field\" to stage the duel."
            : $"The duel with {opponent.Name} is not admissible here; the log's [DUEL] line says why.";
      }

      /// <summary>
      ///   Everything that happens once a duel has been CALLED FOR, whoever called for it and however it
      ///   reached us: the admissibility re-check, the NPC's own answer, and either the refusal or the arming.
      ///   <para>
      ///     Factored out of the LLM path on 2026-09-10 so the manual action menu can walk the SAME road. A
      ///     player told us (FloatingMammal, Nexus): "none of the lords I 'challenged' to a duel went anywhere
      ///     other than a dialogue driven event... I just want to beat up some lords in single combat." Until
      ///     then the only way to reach a duel was for the MODEL to emit challenge_duel, so a player saying it
      ///     plainly, over and over, could be heard as banter and nothing would happen. A player's stated
      ///     intent should not depend on a model noticing it.
      ///   </para>
      ///   <para>
      ///     Deliberately the same method for both routes rather than a second copy: the acceptance policy, the
      ///     station gap, the witnesses and the refusal's cost are the parts that make a duel mean something,
      ///     and a manual path that skipped them would be a different feature wearing the same name.
      ///   </para>
      /// </summary>
      private void ArmOrRefuseDuel(Hero opponent, NpcProfile profile, string speakerName, bool playerIssued,
         DuelReason reason = DuelReason.HonourAffront, bool forceAccept = false, int wagerAsked = 0)
      {
         // The prompt is advice, the bridge is law. The verb was taught from a context built at the START of
         // the turn, and a model can reach for it several turns later, by which time the two may have moved
         // apart, one may have been taken prisoner, or the cooldown may have closed. An inadmissible challenge
         // is ABSORBED by the fiction (the words stand, nothing is armed, the conversation carries on) rather
         // than contradicted with a system line the player would read as a bug.
         if (!DuelEligibilityResolver.CanDuelNow(opponent, profile, out DuelVenue venue))
         {
            IsSendEnabled = !_conversationEnded;
            ModLog.Info($"[DUEL] {speakerName} called for steel, but the duel is no longer admissible at commit time; nothing armed.");

            return;
         }

         DuelKind kind = DuelEligibilityResolver.KindOf(opponent) ?? DuelKind.Honour;
         bool brawl = kind == DuelKind.Brawl;

         // avalanche24 (Nexus, 28/10/2026): a new hire called him out for being told to follow orders. A commoner starts a
         // brawl only over a real grievance and with the nerve for it; otherwise the words stand and nothing is armed.
         if (!playerIssued && !DuelEligibilityResolver.MayCallOut(opponent, profile))
         {
            IsSendEnabled = !_conversationEnded;
            ModLog.Info($"[DUEL] {speakerName} called the player out to a {(brawl ? "brawl" : "duel")} with no grievance worth it; nothing armed.");

            return;
         }

                  // The player called them out, so the NPC's answer is the policy's, not the model's. An NPC who balks
         // does not simply go quiet: the refusal is a deed, it costs them (contempt, and renown to the player
         // who called a bluff), and the conversation carries on from there.
         // fearente (07/11/2026): the same verdict the prompt told the character before they spoke, so their words and
         // this agree.
         if (playerIssued && !forceAccept && DuelEligibilityResolver.WouldRefusePlayer(opponent, profile, _witnesses.Count))
         {
            // Recorded as scene narration rather than a bare system line, so it enters the transcript and the
            // NPC's very next reply is spoken by someone who knows they refused.
            AppendNarrationShown($"{profile?.Name ?? speakerName} lets the challenge hang, and will not take it up.",
               CrText.T("{=CR_CHAT_ChallengeHangs}{NAME} lets the challenge hang, and will not take it up.", ("NAME", profile?.Name ?? speakerName)));
            DuelOutcomeApplier.Apply(reason, DuelResolution.NpcForfeited, opponent, null, _witnesses.Count, kind);
            IsSendEnabled = !_conversationEnded;
            ModLog.Info($"[DUEL] {speakerName} refused the player's challenge (acceptance score below the threshold).");

            return;
         }

         // ChallengerStationBelowNpc: how far the PLAYER stands beneath this NPC, so a nobody who calls out a king
         // is dismissed rather than fought (ratified 2026-08-26). See DuelStationGap / DuelStation below.
         // Carry the conversation that led here so the post-duel scene resumes it (Transcript is this chat's
         // live source of truth; a duel never spans a save, so the reference travels as-is).
         // Aporo (Discord, 18/11/2026): a gold wager named at the challenge rides on the fight when both purses cover it.
         (int wager, DuelWagerRefusal wagerRefusal) = DuelWagerPolicy.Hold(new DuelWagerFacts {
            Asked = wagerAsked, NpcPurse = opponent.Gold, PlayerPurse = Hero.MainHero?.Gold ?? 0
         });
         DuelCoordinator.Arm(opponent, reason, venue, !playerIssued, _witnesses.Count, null, Transcript, kind, wager);

         // Same deliberate transition as the escape: lock the input and leave only the close button. Clicking
         // it closes the chat, and the coordinator stages the duel on the next tick, on the live map.
         _conversationEnded = true;
         _sceneContinuations = 0;
         IsScenePaused = false;
         IsPrivateRequestVisible = false;
         IsPleaseContinueVisible = false;
         IsSendEnabled = false;
         CloseButtonText = brawl
            ? playerIssued ? CrText.T("{=CR_CHAT_StepOutside}Step outside") : CrText.T("{=CR_CHAT_AnswerThem}Answer them")
            : playerIssued ? CrText.T("{=CR_CHAT_TakeTheField}Take the field") : CrText.T("{=CR_CHAT_AnswerHim}Answer him");
         NotifyConversationEndedChanged();
         AppendSystemMessage(brawl
            ? playerIssued
               ? CrText.T("{=CR_CHAT_DuelBrawlAccepted}{NAME} takes you up on it. Close this conversation to settle it with fists.", ("NAME", profile?.Name ?? speakerName))
               : CrText.T("{=CR_CHAT_DuelBrawlCalledOut}{NAME} calls you out to settle it with fists. Close this conversation to answer.", ("NAME", profile?.Name ?? speakerName))
            : playerIssued
               ? CrText.T("{=CR_CHAT_DuelAccepted}{NAME} takes up your challenge. Close this conversation to take the field.", ("NAME", profile?.Name ?? speakerName))
               : CrText.T("{=CR_CHAT_DuelDemanded}{NAME} demands satisfaction of you. Close this conversation to take the field.", ("NAME", profile?.Name ?? speakerName)), false);
         string wagerLine = WagerLine(wagerRefusal, wager, wagerAsked, profile?.Name ?? speakerName);
         if (wagerLine != null) AppendSystemMessage(wagerLine, false);
         ModLog.Info($"[DUEL] armed from chat against {speakerName}: venue={venue}, "
                   + $"challenger={(playerIssued ? "player" : "npc")}, {_witnesses.Count} witness(es).");
      }

      /// <summary>
      ///   WHY the challenge was made, as the model said it. Defaults to <see cref="DuelReason.HonourAffront" />,
      ///   which is what every duel used to be whatever the fiction had just described.
      ///   <para>
      ///     Zinced121212 (Nexus, 18/09/2026): "all duels remove personal regard even if it's a friendly battle
      ///     that both sides agree to and the companion seems to be in a good mood after". The value was
      ///     hard-coded at the arming site, so a wager settled with blunted steel was filed as an insult and
      ///     priced as one. A day earlier yozakura12's log had recorded the model agreeing to exactly such a
      ///     match ("a private sparring match, the loser grants the winner's wish"), which is how long the
      ///     fiction had been ahead of the ledger.
      ///   </para>
      ///   Unrecognised or absent reads as a grievance, so a model that says nothing keeps today's behaviour
      ///   and only an explicit "friendly" buys the gentler outcome.
      /// </summary>
      private static DuelReason SpiritOfTheChallenge(ParsedResponse response)
      {
         if (response?.Actions == null) return DuelReason.HonourAffront;

         foreach (GameAction action in response.Actions)
         {
            if (!string.Equals(action?.Type, "challenge_duel", StringComparison.OrdinalIgnoreCase)) continue;
            if (action.Parameters == null
                || !action.Parameters.TryGetValue("spirit", out string spirit)
                || string.IsNullOrWhiteSpace(spirit))
               return DuelReason.HonourAffront;

            return spirit.Trim().StartsWith("friendly", StringComparison.OrdinalIgnoreCase)
                   || spirit.Trim().StartsWith("bout", StringComparison.OrdinalIgnoreCase)
                   || spirit.Trim().StartsWith("spar", StringComparison.OrdinalIgnoreCase)
               ? DuelReason.Friendly
               : DuelReason.HonourAffront;
         }

         return DuelReason.HonourAffront;
      }

      /// <summary>
      ///   The gold the challenge staked, from its <c>wager</c> field (Aporo, Discord, 18/11/2026); 0 when none was named.
      /// </summary>
      private static int WagerOfTheChallenge(ParsedResponse response)
      {
         if (response?.Actions == null) return 0;

         foreach (GameAction action in response.Actions)
         {
            if (!string.Equals(action?.Type, "challenge_duel", StringComparison.OrdinalIgnoreCase)) continue;

            return action.Parameters != null && action.Parameters.TryGetValue("wager", out string raw) ? DuelWagerPolicy.Read(raw) : 0;
         }

         return 0;
      }

      /// <summary>What the player is told of the wager when the fight is armed; null when none was named.</summary>
      private static string WagerLine(DuelWagerRefusal refusal, int wager, int asked, string opponentName)
      {
         switch (refusal)
         {
            case DuelWagerRefusal.PlayerCannotCover: return $"Your purse cannot cover the {asked:N0}-denar wager: the fight is for honour alone.";
            case DuelWagerRefusal.NpcCannotCover: return $"{opponentName} cannot cover the {asked:N0}-denar wager: the fight is for honour alone.";
            case DuelWagerRefusal.HeldAtCeiling: return $"The wager rides at {wager:N0} denars, the most one purse may pass to another, to the winner.";
            default: return wager > 0 ? $"The wager rides on it: {wager:N0} denars to the winner." : null;
         }
      }

      /// <summary>
      ///   Who called for the duel, read from the action's "challenger" field. A missing or unrecognised value
      ///   must fail SAFE, and the safe side is the NPC: treating an unknown challenger as the NPC's own demand
      ///   only costs the player an answer they were going to give anyway, whereas guessing "player" would run
      ///   the acceptance policy against an NPC who has ALREADY demanded satisfaction, and could have them balk
      ///   at their own challenge.
      /// </summary>
      private static bool ChallengerIsPlayer(ParsedResponse response)
      {
         if (response?.Actions == null) return false;

         foreach (GameAction action in response.Actions)
         {
            if (!string.Equals(action?.Type, "challenge_duel", StringComparison.OrdinalIgnoreCase)) continue;
            if (action.Parameters == null
                || !action.Parameters.TryGetValue("challenger", out string who)
                || string.IsNullOrWhiteSpace(who))
               return false;

            return who.Trim().StartsWith("player", StringComparison.OrdinalIgnoreCase)
                || who.Trim().StartsWith("them", StringComparison.OrdinalIgnoreCase);
         }

         return false;
      }

      /// <summary>
      ///   Resolves the reacting party for a witness reaction: the main NPC when the name matches it,
      ///   otherwise the matching listed witness. Returns the portrait hero (null when heroless), the
      ///   display colour, and the hero StringId. Extracted from AppendWitnessReaction to keep it simple.
      /// </summary>
      private (Hero hero, string color, string heroId) ResolveWitnessRender(string witnessName)
      {
         if (string.Equals(witnessName, _npcName, StringComparison.OrdinalIgnoreCase))
            return (_npcHero, NpcCreamColor, _npcHero?.StringId);

         foreach (WitnessEntry w in _witnesses)
         {
            if (!string.Equals(w.Name, witnessName, StringComparison.OrdinalIgnoreCase)) continue;

            Hero hero = string.IsNullOrEmpty(w.HeroStringId)
               ? null
               : Hero.FindFirst(h => h.StringId == w.HeroStringId);
            string color = _witnessColors.TryGetValue(w.Name, out string c)
               ? c
               : WitnessPalette[0];

            return (hero, color, w.HeroStringId);
         }

         return (null, WitnessPalette[0], null);
      }

      /// <summary>
      ///   The seated members of the CURRENT council/round-table turn: the anchor (this window's main NPC)
      ///   first, then every present witness carrying a real hero (stable regardless of who is currently
      ///   carrying THIS turn's spoken reply). Shared by <see cref="TryResolveActionActor" /> (an [ACTION]'s
      ///   "actor" field) and the [RESOLUTION] actor attribution (<see cref="ProcessCouncilResolutions" />), so
      ///   both channels resolve a name against the exact same seat list.
      /// </summary>
      private (List<string> Names, List<string> HeroIds) SeatedMembers()
      {
         var names = new List<string> {_npcName};
         var heroIds = new List<string> {_npcHero?.StringId};

         foreach (WitnessEntry w in _witnesses)
            if (!string.IsNullOrEmpty(w.HeroStringId))
            {
               names.Add(w.Name);
               heroIds.Add(w.HeroStringId);
            }

         return (names, heroIds);
      }

      /// <summary>
      ///   Resolves which seated council member an [ACTION]'s optional "actor" parameter names, so a deed a
      ///   NON-anchor member commits to (a gift, a task, a vow) executes against THEM rather than always the
      ///   anchor/routed speaker who happens to carry the turn's spoken reply. No "actor" parameter keeps
      ///   today's behaviour exactly: <paramref name="fallbackHero" />/<paramref name="fallbackProfile" /> pass
      ///   through unchanged, so an ordinary (non-council) conversation is never affected: the prompt only
      ///   ever teaches "actor:" on a council/round-table turn. An actor that resolves to nobody seated, or
      ///   ambiguously to more than one seat, returns false: the caller must DROP the action rather than
      ///   misattribute it (silently taking the wrong hero's gold, or marrying the wrong person, is worse than
      ///   the deed never landing).
      /// </summary>
      private bool TryResolveActionActor(
         GameAction action,
         Hero fallbackHero,
         NpcProfile fallbackProfile,
         NpcMemoryCampaignBehavior behavior,
         out Hero actorHero,
         out NpcProfile actorProfile)
      {
         actorHero = fallbackHero;
         actorProfile = fallbackProfile;

         // m10: "actor:" attribution is a COUNCIL concept only. In an ordinary conversation (even one with
         // witnesses present) a hallucinated actor: must never redirect the action to a witness or drop it; it
         // stays with this turn's speaker. Only a real council resolves an actor against the seated members.
         if (_councilScope == null) return true;

         if (action?.Parameters == null
             || !action.Parameters.TryGetValue("actor", out string actorName)
             || string.IsNullOrWhiteSpace(actorName))
            return true; // no actor named: today's behaviour, unchanged

         (List<string> seatedNames, List<string> seatedHeroIds) = SeatedMembers();

         int idx = CouncilActorPolicy.ResolveActor(actorName, seatedNames);

         if (idx < 0)
         {
            ModLog.Error($"[ACTION] '{action.Type}' named actor '{actorName}' who could not be resolved among "
                       + $"the seated members ({string.Join(", ", seatedNames)}), dropped rather than misattributed.");
            actorHero = null;
            actorProfile = null;

            return false;
         }

         string heroId = seatedHeroIds[idx];

         if (heroId == fallbackHero?.StringId)
            return true; // the named actor IS whoever this turn's dispatch already targets

         Hero hero = Hero.FindFirst(h => h.StringId == heroId);
         NpcProfile prof = behavior?.Store?.Get(heroId);

         if (hero == null || prof == null)
         {
            ModLog.Error($"[ACTION] '{action.Type}' named actor '{actorName}' resolved to seated member "
                       + $"'{seatedNames[idx]}' whose hero/profile could not be loaded, dropped.");
            actorHero = null;
            actorProfile = null;

            return false;
         }

         actorHero = hero;
         actorProfile = prof;

         return true;
      }

      private ChatSpeaker SpeakerForCurrent()
      {
         if (string.IsNullOrEmpty(_currentSpeakerHeroId)) return MainSpeaker();

         WitnessEntry w = _witnesses.FirstOrDefault(x => x.HeroStringId == _currentSpeakerHeroId);
         Hero h = w?.HeroStringId != null
            ? Hero.FindFirst(x => x.StringId == w.HeroStringId)
            : null;
         NpcProfile p = w?.HeroStringId != null
            ? NpcMemoryCampaignBehavior.Instance?.Store?.Get(w.HeroStringId)
            : null;

         if (w == null || h == null || p == null)
         {
            _currentSpeakerHeroId = null; // addressee gone — revert to main NPC

            return MainSpeaker();
         }

         _witnessColors.TryGetValue(w.Name, out string color);

         return new ChatSpeaker {
            IsMain = false,
            Hero = h,
            Name = w.Name,
            Profile = p,
            Color = color ?? WitnessPalette[0]
         };
      }

      #endregion
   }
}