// Code written by Gabriel Mailhot, 21/06/2026.
// B2: replaced the fire-immediately / round-robin daily evaluation with a weighted, budgeted mailbox
// scheduler (CalradiaRemembers.Logic.LetterMailboxPolicy). Event handlers now ENQUEUE a LetterCandidateIntent
// instead of writing straight away; EvaluateDaily collects every eligible candidate across every correspondent
// into one pool and lets the scheduler pick at most one winner per tick, aged and budgeted against a
// rolling window derived from persisted SentLetters. Guaranteed obligations (ProcessScheduledLetters, and
// every LetterMailboxPolicy.BypassesBudget reason) never enter the pool and never consume budget.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Letters;
using CalradiaRemembers.Logic.Prisoners;
using CalradiaRemembers.Logic.Tournaments;
using NpcMemoryService.Core.Standing;
using CalradiaRemembers.Mapping;
using CalradiaRemembers.Marriage;
using CalradiaRemembers.Services;
using CalradiaRemembers.Storage;
using CalradiaRemembers.Verbs;
using CalradiaRemembers.WorldEvents;
using Newtonsoft.Json;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

#endregion

namespace CalradiaRemembers.Letters
{
   /// <summary>
   ///   Listens to campaign events and evaluates daily conditions to decide when
   ///   an NPC should initiate a letter to the player. Event handlers enqueue a
   ///   <see cref="LetterCandidateIntent" /> (or, for a few live-recomputed categories,
   ///   a fresh <see cref="LetterCandidate" /> built each tick); <see cref="EvaluateDaily" />
   ///   pools every eligible candidate and hands the pool to
   ///   <see cref="LetterMailboxPolicy.SelectNext" />, which picks at most one winner per
   ///   tick, subject to per-NPC cooldowns, in-transit limits, and the rolling-window budget.
   /// </summary>
   public sealed class LetterTriggerEvaluator
   {
      // Fixed gold amount requested for child support. Public so the quest opened on delivery (LetterPopupManager)
      // records it as the amount that must actually be paid to close the demand (courier audit M14).
      public const int ChildSupportAmount = 750;

      // Days after birth before the child-support request letter is sent.
      internal const int ChildSupportDelayDays = 7;

      // Minimum days between two letters from the same NPC (anti-spam).
      private const int DefaultCooldownDays = 15;

      // B1: persisted per-subject and global correspondence-interest dampers (see CorrespondenceInterestPolicy).
      // Keyed by (int)LetterReason; values are dampers <= 0, moved only through the clamped accessors below.
      // B2: now READ by the mailbox scheduler (LetterWeights.WeightWithInterest) to weight every candidate.
      private Dictionary<int, int> _subjectInterest = new Dictionary<int, int>();
      private int _globalInterest;

      // Additive, distinct save key: a save written before this feature simply has no such key, and an
      // absent/garbled blob degrades to the empty defaults above (0 = neutral everywhere) rather than throwing.
      private const string LetterPacingSaveKey = "CalradiaRemembers_LetterPacing_v1bytes";

      // ── Daily evaluation (called from OnDailyTick) ────────────────────────

      /// <summary>
      ///   B2: the mailbox scheduler's daily tick. Guaranteed obligations are processed first and
      ///   unconditionally (<see cref="ProcessScheduledLetters" />); everything else is pooled as
      ///   <see cref="LetterCandidate" />s (persisted event intents plus freshly recomputed romantic/spouse/
      ///   marriage/follow-up candidates) and handed to <see cref="LetterMailboxPolicy.SelectNext" />, which
      ///   picks at most one winner for today, weighed against a budget derived purely from persisted
      ///   <see cref="PendingLetter" /> history (<see cref="GatherRecentReleaseDays" />), robust to a reload,
      ///   unlike the old in-memory global cooldown it replaces.
      /// </summary>
      public void EvaluateDaily(BannerlordNpcMemoryStore store, LlmServices llmServices, int today)
      {
         // 2.5: committed obligations (child support) are written on their due day with bounded retry, BEFORE
         // the mailbox competes for anything: a pension the NPC already committed to must never be throttled
         // (or lost) by the spontaneous-correspondence budget.
         // A mother who holds the player dear tells him she carries his child, before any letter about money (Gabriel, 14/12/2026).
         SchedulePregnancyLetters(store, today);
         ProcessScheduledLetters(store, llmServices, today);

         var pool = new List<LetterCandidate>();
         var release = new Dictionary<LetterCandidate, Action>();

         CollectEventCandidates(store, llmServices, today, pool, release);
         CollectRomanticCorrespondence(store, llmServices, today, pool, release);
         CollectLoveConfessions(store, llmServices, today, pool, release);
         CollectAwaitingReplies(store, llmServices, today, pool, release);
         CollectSpouseCorrespondence(store, llmServices, today, pool, release);
         // A parent's proposal is unasked, though it shares its reason with the courtship trial's answer, which is not.
         if (ModSettings.UnaskedLetters) CollectMarriageSolicitations(store, llmServices, today, pool, release);
         CollectPrisonerOffers(store, llmServices, today, pool, release);
         CollectServiceOffers(store, llmServices, today, pool, release);
         CollectAimLetters(store, llmServices, today, pool, release);

         // The letter box (Gabriel, 30/10/2026): a subject the player threw away from this sender is not written at all.
         int pooled = pool.Count;
         pool = LetterBoxPolicy.Unsilenced(pool, id => store.Get(id)?.SilencedLetterSubjects);
         if (!ModSettings.UnaskedLetters) pool = pool.Where(c => !LetterBoxPolicy.IsUnasked(c.Reason)).ToList();
         if (pool.Count < pooled && ModSettings.VerboseLogging)
            ModLog.Info($"[LETTERBOX] {pooled - pool.Count} candidate(s) left out: their subject is silenced from their sender.");

         // The ribbon bookmark: a correspondent the player awaits writes first (priority only).
         foreach (LetterCandidate c in pool) c.Awaited = store.Get(c.SenderId)?.LettersAwaited == true;

         // The letter box, step 4 (Gabriel, 31/10/2026, "sans reglage pour le moment"): one per sender. Then the pace of
         // unasked letters (Dutch [CHIM], 10/12/2026; Gabriel: a letter enriches the world but takes the player out of it):
         // across every writer, an unasked letter only when its turn has come; the others wait for a later day.
         IReadOnlyList<LetterCandidate> released = UnaskedLetterPacePolicy.Released(
            LetterMailboxPolicy.ReleasedToday(pool, today),
            new UnaskedLetterPaceFacts {Pace = ModSettings.UnaskedLetterPace, Today = today, LastUnaskedSentDay = LastUnaskedSentDay(store.ListIds().Select(store.Get))});
         foreach (LetterCandidate c in released)
         {
            if (!release.TryGetValue(c, out Action act)) continue;

            act();
            ModLog.Info($"[LETTER] mailbox released {c.Reason} from {c.SenderId} (weight {c.Weight}).");
         }

         if (ModSettings.VerboseLogging)
            ModLog.Info($"[LETTER] mailbox tick: {released.Count} of {pool.Count} ready letter(s) sent.");
      }

      /// <summary>
      ///   A lord writes about an aim another mod registered for him (CrAims; tashmetu, 14/10/2026: "nobody takes the
      ///   first step with the player"; Gabriel, 28/10/2026). One candidate per lord whose aim is open to letters and may
      ///   be raised now (AimsBehavior.AimToRaise), and who may write today (CanSendLetter, then ActionGate.Letter when
      ///   it is queued). The mailbox's budget and weights pace it like any other letter; released, the aim is marked
      ///   raised by letter, so he does not raise it again too soon by any channel.
      /// </summary>
      private void CollectAimLetters(
         BannerlordNpcMemoryStore store, LlmServices llmServices, int today,
         List<LetterCandidate> pool, Dictionary<LetterCandidate, Action> release)
      {
         Aims.AimsBehavior aims = Aims.AimsBehavior.Instance;
         if (aims == null) return;

         foreach (Logic.Aims.StandingAim standing in aims.Book.All.ToList())
         {
            Hero hero = Hero.FindFirst(h => h != null && h.StringId == standing.NpcId);
            if (hero == null || !Mapping.HeroPresence.IsInTheWorld(hero)) continue;

            Logic.Aims.StandingAim aim = aims.AimToRaise(hero, Logic.Aims.AimChannels.Letter);
            if (aim == null) continue;

            NpcProfile profile = store.Get(hero.StringId);
            if (profile == null || !CanSendLetter(profile, today, DefaultCooldownDays)) continue;
            // Asked here as well as when the letter is queued, so a lord who may not write never takes the mailbox's slot.
            if (!Mapping.ActionGate.Allows(hero, Logic.ActionKind.Letter)) continue;

            string context = Logic.Aims.AimLetterText.Context(aim, Logic.Aims.AimApproachWording.Describe(new Logic.Aims.AimApproachFacts {
               Honor = hero.GetTraitLevel(TaleWorlds.CampaignSystem.CharacterDevelopment.DefaultTraits.Honor),
               Calculating = hero.GetTraitLevel(TaleWorlds.CampaignSystem.CharacterDevelopment.DefaultTraits.Calculating),
               HasVerifiedService = !string.IsNullOrWhiteSpace(aim.MissionId)
            }));
            if (context == null) continue;

            int weight = LetterWeights.WeightWithInterest(new LetterWeights.InterestDampers {
               BaseWeight = LetterWeights.BaseWeight(LetterReason.StandingAim), SenderInterest = profile.CorrespondenceInterest,
               SubjectInterest = GetSubjectInterest(LetterReason.StandingAim), GlobalInterest = GlobalInterest
            });
            var candidate = new LetterCandidate {Reason = LetterReason.StandingAim, SenderId = hero.StringId, Weight = weight, EligibleSinceDay = aim.RegisteredOnDay};
            pool.Add(candidate);

            release[candidate] = () =>
            {
               LetterGenerationService.QueueInitialLetter(profile, hero, LetterReason.StandingAim, context, llmServices, store, today);
               aims.MarkRaised(aim, Logic.Aims.AimChannels.Letter);
               ModLog.Info($"[AIMS] {hero.Name} writes of {aim.SourceMod}/{aim.Id}.");
            };
         }
      }

      // ── B2: candidate collectors (populate the pool; mutate nothing until release() fires) ──────────────

      /// <summary>
      ///   Drains every profile's persisted <see cref="NpcProfile.LetterCandidates" /> (enqueued by the event
      ///   handlers below) into the pool: one <see cref="LetterCandidate" /> per intent whose
      ///   <see cref="LetterCandidateIntent.EligibleSinceDay" /> has arrived and whose sender still passes the
      ///   shared <see cref="CanSendLetter" /> gate (in-transit, cooldown, proximity, prisoner). A sender who
      ///   has since died can never write the letter they intended to, so their whole backlog is dropped
      ///   rather than left to accumulate forever. Likewise, an intent that outlives its
      ///   <see cref="LetterCandidateFreshness" /> window without ever being chosen is quietly retired: we do
      ///   not need to deliver every letter, only the ones that still matter, so stale news is dropped rather
      ///   than force-delivered.
      /// </summary>
      private void CollectEventCandidates(
         BannerlordNpcMemoryStore store, LlmServices llmServices, int today,
         List<LetterCandidate> pool, Dictionary<LetterCandidate, Action> release)
      {
         foreach (string id in store.ListIds())
         {
            NpcProfile profile = store.Get(id);

            if (profile?.LetterCandidates == null || profile.LetterCandidates.Count == 0) continue;

            Hero hero = Hero.FindFirst(h => h.StringId == id);

            if (hero != null && !hero.IsAlive)
            {
               // Nobody left to write these; do not let a dead sender's backlog linger in the save forever.
               profile.LetterCandidates.Clear();
               store.Set(profile);

               continue;
            }

            if (hero == null) continue; // transient: not resolvable this tick, try again later.

            var stale = new List<LetterCandidateIntent>();

            foreach (LetterCandidateIntent intent in profile.LetterCandidates)
            {
               bool sharesRealm = hero.MapFaction != null && hero.MapFaction == Hero.MainHero?.MapFaction;

               if (LetterCandidateFreshness.IsStale(intent.Reason, intent.EligibleSinceDay, today)
                   || !LetterCandidateFreshness.PremiseStillHolds(intent.Reason, sharesRealm))
               {
                  stale.Add(intent);
                  continue;
               }

               if (intent.EligibleSinceDay > today) continue;
               if (!CanSendLetter(profile, today, DefaultCooldownDays)) continue;

               int baseWeight = intent.BaseWeightOverride > 0 ? intent.BaseWeightOverride : LetterWeights.BaseWeight(intent.Reason);
               int weight = LetterWeights.WeightWithInterest(new LetterWeights.InterestDampers {BaseWeight = baseWeight, SenderInterest = profile.CorrespondenceInterest, SubjectInterest = GetSubjectInterest(intent.Reason), GlobalInterest = GlobalInterest});

               var candidate = new LetterCandidate {
                  Reason = intent.Reason,
                  SenderId = id,
                  Weight = weight,
                  EligibleSinceDay = intent.EligibleSinceDay
               };
               pool.Add(candidate);

               NpcProfile capturedProfile = profile;
               Hero capturedHero = hero;
               LetterCandidateIntent capturedIntent = intent;
               release[candidate] = () =>
               {
                  LetterGenerationService.QueueInitialLetter(
                     capturedProfile, capturedHero, capturedIntent.Reason, capturedIntent.Context ?? "",
                     llmServices, store, today);
                  capturedProfile.LetterCandidates.Remove(capturedIntent);
                  store.Set(capturedProfile);
               };
            }

            if (stale.Count > 0)
            {
               foreach (LetterCandidateIntent intent in stale)
                  profile.LetterCandidates.Remove(intent);

               store.Set(profile);
               ModLog.Info($"[LETTER] retired {stale.Count} stale candidate(s) for {profile.Name}.");
            }
         }
      }

      /// <summary>
      ///   Every NPC in an active romance who has not seen the player in a while and passes cooldown becomes
      ///   one candidate, not just the first found (as the old round-robin evaluator returned). Weighed and
      ///   pooled here; the actual letter is written only if <see cref="LetterMailboxPolicy.SelectNext" />
      ///   picks it, inside the release closure, exactly as it was fired unconditionally before.
      /// </summary>
      private void CollectRomanticCorrespondence(
         BannerlordNpcMemoryStore store, LlmServices llmServices, int today,
         List<LetterCandidate> pool, Dictionary<LetterCandidate, Action> release)
      {
         foreach (string id in store.ListIds())
         {
            NpcProfile profile = store.Get(id);

            if (profile?.Romantic == null) continue;
            // M-R1: an ACTIVE romance (courting or deeper); Estranged/Broken must not draw romantic letters.
            if (!profile.Romantic.Status.IsCourtingOrDeeper()) continue;
            if (profile.ReputationWithPlayer < Regard.GenuineTier) continue;

            Hero hero = Hero.FindFirst(h => h.StringId == id);

            if (hero is not {IsAlive: true}) continue;
            if (IsWithPlayer(hero)) continue; // travelling companion, no letter needed
            // A spouse or committed consort writes of missing the player through the spouse road only, once a half-year
            // (Gabriel 10/12/2026), so this ten-day road must not send her longing letters around it.
            if (IsSpouseOrConsort(hero, profile)) continue;

            if (!CanSendLetter(profile, today, 10)) continue;
            if (DaysSinceLastEvent(profile, today) < 3) continue; // met recently

            int daysSince = DaysSinceLastEvent(profile, today);
            string context = $"Romantic status: {profile.Romantic.Status}. " + $"Last saw the player {daysSince} days ago." + $" Your feeling toward the player right now: {ThirdPartyDescriptor.DescribeRelation(profile.ReputationWithPlayer)}. Write in a tone true to that feeling, not a generic longing.";

            int baseWeight = LetterWeights.BaseWeight(LetterReason.RomanticCorrespondence);
            int weight = LetterWeights.WeightWithInterest(new LetterWeights.InterestDampers {BaseWeight = baseWeight, SenderInterest = profile.CorrespondenceInterest, SubjectInterest = GetSubjectInterest(LetterReason.RomanticCorrespondence), GlobalInterest = GlobalInterest});

            var candidate = new LetterCandidate {
               Reason = LetterReason.RomanticCorrespondence,
               SenderId = id,
               Weight = weight,
               EligibleSinceDay = today
            };
            pool.Add(candidate);

            NpcProfile capturedProfile = profile;
            Hero capturedHero = hero;
            release[candidate] = () =>
               LetterGenerationService.QueueInitialLetter(
                  capturedProfile, capturedHero, LetterReason.RomanticCorrespondence, context,
                  llmServices, store, today);
         }
      }

      /// <summary>
      ///   The love letter (Gabriel, 23/11/2026): a character who has come to love the player, and never said so, writes to
      ///   confess it. Weighed once a week per character (LoveConfessionLetterPolicy.IsTheirDayToWeigh), only when the
      ///   conversation itself would let them say it first, once per character, at the companion confession's weekly chance
      ///   weighed by affinity (culture, traits, the game's courtship attraction; far rarer when married). No follow-up
      ///   comes of the player's silence (Gabriel: "Pas de relance avec un silence"): CollectAwaitingReplies reads only
      ///   courtship letters. Exposed for cr.test through <see cref="DebugForceLoveConfessionRoll" />.
      /// </summary>
      private void CollectLoveConfessions(
         BannerlordNpcMemoryStore store, LlmServices llmServices, int today,
         List<LetterCandidate> pool, Dictionary<LetterCandidate, Action> release)
      {
         if (ModSettings.AdultContentLevel == AdultContentLevel.Off || Hero.MainHero == null) return;

         foreach (string id in store.ListIds())
         {
            NpcProfile profile = store.Get(id);
            if (profile?.Romantic == null) continue;

            bool forced = DebugForceLoveConfessionRoll == id;
            if (!forced && !LoveConfessionLetterPolicy.IsTheirDayToWeigh(today, Logic.Hashing.StableHash.Of(id))) continue;

            Hero hero = Hero.FindFirst(h => h.StringId == id);
            if (!HeroPresence.IsInTheWorld(hero)) continue;
            if (!LoveConfessionLetterPolicy.MayConfess(LoveConfessionReader.FactsFor(hero, profile))) continue;
            if (!CanSendLetter(profile, today, 10)) continue;

            LoveAffinityFacts affinity = LoveConfessionReader.AffinityFor(hero, profile);
            int permille = LoveConfessionLetterPolicy.WeeklyChancePermille(new Regard(profile.ReputationWithPlayer), ModSettings.RelationWarmth, affinity);
            if (!forced && MBRandom.RandomInt(1000) >= permille) continue;

            string context = LoveConfessionReader.ContextFor(hero, profile, affinity);
            int weight = LetterWeights.WeightWithInterest(new LetterWeights.InterestDampers {BaseWeight = LetterWeights.BaseWeight(LetterReason.LoveConfession), SenderInterest = profile.CorrespondenceInterest, SubjectInterest = GetSubjectInterest(LetterReason.LoveConfession), GlobalInterest = GlobalInterest});

            var candidate = new LetterCandidate {
               Reason = LetterReason.LoveConfession,
               SenderId = id,
               Weight = weight,
               EligibleSinceDay = today
            };
            pool.Add(candidate);

            NpcProfile capturedProfile = profile;
            Hero capturedHero = hero;
            release[candidate] = () =>
            {
               LetterGenerationService.QueueInitialLetter(capturedProfile, capturedHero, LetterReason.LoveConfession, context, llmServices, store, today);
               ModLog.Info($"[LETTER] {capturedProfile.Name} writes a love letter (weekly chance {permille / 10.0:0.#}%).");
            };
         }
      }

      /// <summary>cr.test only: the id of a character whose love letter skips the weekday and the roll on the next tick (null: none).</summary>
      internal static string DebugForceLoveConfessionRoll;

      /// <summary>cr.test only: the love letters the real collector would pool today, none of them written (nothing released).</summary>
      internal List<LetterCandidate> DebugCollectLoveConfessions(BannerlordNpcMemoryStore store, int today)
      {
         var pool = new List<LetterCandidate>();
         CollectLoveConfessions(store, null, today, pool, new Dictionary<LetterCandidate, Action>());

         return pool;
      }

      /// <summary>
      ///   Checks for romantic letters that were delivered but never answered. When the player has gone
      ///   silent for half a game year (AwaitingReplyPolicy) after reading an NPC's romantic letter, that NPC becomes a candidate for a
      ///   single impatient follow-up. The <see cref="PendingLetter.FollowUpSent" /> WRITE only happens inside
      ///   the release closure now (not here): an unanswered letter whose candidate is NOT chosen today must
      ///   stay eligible tomorrow, not be silently marked as already followed-up.
      /// </summary>
      private void CollectAwaitingReplies(
         BannerlordNpcMemoryStore store, LlmServices llmServices, int today,
         List<LetterCandidate> pool, Dictionary<LetterCandidate, Action> release)
      {
         foreach (string id in store.ListIds())
         {
            NpcProfile profile = store.Get(id);

            if (profile?.Romantic == null) continue;
            // M-R1: an ACTIVE romance (courting or deeper); Estranged/Broken must not draw romantic letters.
            if (!profile.Romantic.Status.IsCourtingOrDeeper()) continue;
            if (profile.ReputationWithPlayer < Regard.GenuineTier) continue;

            Hero hero = Hero.FindFirst(h => h.StringId == id);

            if (hero is not {IsAlive: true}) continue;
            if (hero.IsPrisoner) continue; // M15: this follow-up bypasses the shared cadence gate, so guard the prisoner case here too.
            if (IsWithPlayer(hero)) continue;

            // Find a delivered romantic letter with no player reply after half a year (AwaitingReplyPolicy).
            PendingLetter unanswered = null;
            ContactDays contact = ContactDaysOf(profile);
            foreach (PendingLetter l in profile.SentLetters)
            {
               if (l.Reason != LetterReason.RomanticCorrespondence) continue;
               if (!l.IsDelivered) continue;
               if (!string.IsNullOrWhiteSpace(l.PlayerReply)) continue;
               // 2.3: measure the silence from the REAL delivery day (a slow courier used to make "your silence
               // weighs on me" fire the day after a late arrival). EffectiveDeliveredDay falls back to DeliveryDay
               // on old saves.
               if (!AwaitingReplyPolicy.SilenceIsLongEnough(today, l.EffectiveDeliveredDay)) continue;
               // bdionysis80 (Discord, 07/12/2026): a reply in another thread, a letter of the player's own or a talk ends it too.
               if (AwaitingReplyPolicy.PlayerSpokeSince(contact.Since(l.EffectiveDeliveredDay))) continue;

               unanswered = l;

               break;
            }

            if (unanswered == null) continue;

            // One follow-up per silence, not one per unanswered letter (Gabriel 03/12/2026).
            if (AwaitingReplyPolicy.FollowUpAlreadySentThisSilence(profile.SentLetters
                   .Where(l => l.Reason == LetterReason.RomanticCorrespondence && l.IsDelivered)
                   .Select(l => new LoveLetterState(l.SentOnDay, !string.IsNullOrWhiteSpace(l.PlayerReply), l.FollowUpSent))))
               continue;

            // Primary guard: flag on the original letter survives even when the follow-up
            // placeholder is removed by LLM failure or session-reload orphan cleanup.
            if (unanswered.FollowUpSent) continue;

            // Legacy fallback for saves pre-dating FollowUpSent: if the follow-up letter still exists in
            // SentLetters, backfill the flag and skip. This reflects TRUE past state (a follow-up was already
            // truly sent), not a decision about today's candidate, so it is safe to apply immediately rather
            // than deferring to a release closure.
            var followUpPresent = false;
            foreach (PendingLetter l in profile.SentLetters)
               if (l.Reason == LetterReason.AwaitingReply && l.SentOnDay > unanswered.SentOnDay)
               {
                  followUpPresent = true;

                  break;
               }

            if (followUpPresent)
            {
               unanswered.FollowUpSent = true;
               store.Set(profile);

               continue;
            }

            int daysSince = today - unanswered.EffectiveDeliveredDay;
            string context = $"You wrote a letter {daysSince} days ago expressing your feelings. " +
                             $"The player has not replied. Their silence weighs on you.";

            int baseWeight = LetterWeights.BaseWeight(LetterReason.AwaitingReply);
            int weight = LetterWeights.WeightWithInterest(new LetterWeights.InterestDampers {BaseWeight = baseWeight, SenderInterest = profile.CorrespondenceInterest, SubjectInterest = GetSubjectInterest(LetterReason.AwaitingReply), GlobalInterest = GlobalInterest});

            var candidate = new LetterCandidate {
               Reason = LetterReason.AwaitingReply,
               SenderId = id,
               Weight = weight,
               EligibleSinceDay = today
            };
            pool.Add(candidate);

            NpcProfile capturedProfile = profile;
            Hero capturedHero = hero;
            PendingLetter capturedUnanswered = unanswered;
            release[candidate] = () =>
            {
               // The flag write is the whole reason this candidate must not fire twice; deferred here so an
               // un-selected candidate stays eligible next tick instead of being silently marked "handled".
               capturedUnanswered.FollowUpSent = true;
               store.Set(capturedProfile);
               LetterGenerationService.QueueInitialLetter(
                  capturedProfile, capturedHero, LetterReason.AwaitingReply, context,
                  llmServices, store, today);

               ModLog.Info($"[LETTER] {capturedProfile.Name} sends awaiting-reply follow-up ({daysSince}d of silence).");
            };
         }
      }

      /// <summary>Every day the player reached this character since: answers to her letters, letters of their own, talks.</summary>
      internal static ContactDays ContactDaysOf(NpcProfile profile)
         => new ContactDays {
            Answered = profile.SentLetters.Where(l => l != null && l.IsDelivered && !string.IsNullOrWhiteSpace(l.PlayerReply)).Select(l => l.EffectiveDeliveredDay).ToList(),
            OwnLetters = profile.ReceivedPlayerLetters.Where(l => l != null && !l.IsLost).Select(l => l.SentOnDay).ToList(),
            Talks = profile.Events.Where(e => e != null && !string.IsNullOrEmpty(e.SessionId)).Select(e => e.gameDay).ToList()
         };

      /// <summary>The days read once per character, then judged against each unanswered love letter.</summary>
      internal sealed class ContactDays
      {
         internal List<int> Answered;
         internal List<int> OwnLetters;
         internal List<int> Talks;

         internal PlayerContactFacts Since(int deliveredDay)
            => new PlayerContactFacts {DeliveredDay = deliveredDay, AnsweredLetterDeliveryDays = Answered, OwnLetterSentDays = OwnLetters, ConversationDays = Talks};
      }

      /// <summary>
      ///   A clan head who regards the player well may become a candidate to proactively propose an alliance
      ///   match by letter: NPC is a lord with eligible kin, player is single, player has some standing (clan
      ///   tier ≥ 1), personal regard ≥ 20, and no proposal was already sent. The one-proposal-ever dedupe is a
      ///   pure read of already-persisted <see cref="NpcProfile.SentLetters" />, which the release closure's
      ///   own <see cref="LetterGenerationService.QueueInitialLetter" /> call keeps accurate for future ticks,
      ///   so it needs no deferral of its own.
      /// </summary>
      private void CollectMarriageSolicitations(
         BannerlordNpcMemoryStore store, LlmServices llmServices, int today,
         List<LetterCandidate> pool, Dictionary<LetterCandidate, Action> release)
      {
         if (Hero.MainHero?.Spouse != null) return; // player already wed
         if (!Mapping.StatureReader.Player.IsEstablished) return; // no standing

         foreach (string id in store.ListIds())
         {
            NpcProfile profile = store.Get(id);

            if (profile == null) continue;
            if (profile.ReputationWithPlayer < Regard.WarmTier) continue;

            Hero hero = Hero.FindFirst(h => h.StringId == id);

            if (hero is not {IsAlive: true} || !hero.IsLord) continue;
            if (IsWithPlayer(hero)) continue;

            // Build prospects — non-empty means this NPC has authority and eligible kin.
            string prospects = MarriageProspectResolver.Build(hero);

            if (string.IsNullOrWhiteSpace(prospects)) continue;

            if (!CanSendLetter(profile, today, 30)) continue;

            // Only one marriage proposal letter ever (avoid pestering the player).
            var alreadySent = false;
            foreach (PendingLetter l in profile.SentLetters)
               if (l.Reason == LetterReason.MarriageProposal)
               {
                  alreadySent = true;

                  break;
               }

            if (alreadySent) continue;

            string context = $"You are a lord of standing and you regard the player highly. " +
                             $"You are writing to propose a marriage alliance between your house and theirs. " +
                             $"Eligible members of your house: {prospects}";

            int baseWeight = LetterWeights.BaseWeight(LetterReason.MarriageProposal);
            int weight = LetterWeights.WeightWithInterest(new LetterWeights.InterestDampers {BaseWeight = baseWeight, SenderInterest = profile.CorrespondenceInterest, SubjectInterest = GetSubjectInterest(LetterReason.MarriageProposal), GlobalInterest = GlobalInterest});

            var candidate = new LetterCandidate {
               Reason = LetterReason.MarriageProposal,
               SenderId = id,
               Weight = weight,
               EligibleSinceDay = today
            };
            pool.Add(candidate);

            NpcProfile capturedProfile = profile;
            Hero capturedHero = hero;
            release[candidate] = () =>
            {
               LetterGenerationService.QueueInitialLetter(
                  capturedProfile, capturedHero, LetterReason.MarriageProposal, context,
                  llmServices, store, today);

               ModLog.Info($"[LETTER] {capturedProfile.Name} sends marriage solicitation to player.");
            };
         }
      }

      /// <summary>
      ///   A lord who holds a prisoner the player currently keeps (their own kin, else their realm's own) writes
      ///   to buy that captive, naming a fair price (PrisonerOfferPolicy, clamped to the honest ransom band). The
      ///   read window's Accept then settles the exact trade. One outstanding offer per captive from a given buyer;
      ///   a buyer who cannot raise the honest floor makes no offer (the Accept would only refuse it). A buyer the
      ///   player has never met gets a profile created here so any kin/liege can make the offer.
      /// </summary>
      private void CollectPrisonerOffers(
         BannerlordNpcMemoryStore store, LlmServices llmServices, int today,
         List<LetterCandidate> pool, Dictionary<LetterCandidate, Action> release)
      {
         List<Hero> captives = BuyPrisonerVerb.PlayerHeldHeroPrisoners();
         if (captives.Count == 0) return;

         foreach (Hero captive in captives)
         {
            if (string.IsNullOrEmpty(captive?.StringId)) continue;
            // Word of the capture must reach his people, and their envoy ride out, before anyone treats (aphareish).
            if (!PrisonerExchangePolicy.NewsHasReachedHisPeople((int) (CampaignTime.Now - captive.CaptivityStartTime).ToDays)) continue;

            // The first who may treat (PrisonerBuyerPolicy's order: the captive's house, a parent of another house, the
            // realm, a bitter enemy in the player's own realm), whose own envoy is not on cooldown for this captive and
            // who can pay a fair price. Since 25/09/2026 the offer comes as an ENVOY, never a letter (fkasad; Gabriel).
            int anchor = BuyPrisonerVerb.RansomAnchor(captive);
            Hero buyer = null;
            var buyerRole = PrisonerBuyerRole.House;
            foreach ((Hero prospect, PrisonerBuyerRole role) in ResolvePrisonerBuyers(captive))
            {
               if (PrisonerEnvoyBehavior.Instance?.EnvoyMayCome(captive, prospect.StringId) != true) continue;
               if (prospect.Gold < PrisonerTradePolicy.MinAcceptablePayment(anchor)) continue; // cannot pay a fair price

               buyer = prospect;
               buyerRole = role;

               break;
            }

            if (buyer == null) continue;

            // A buyer needs a profile to carry cadence + memory; create one if the player has never met them
            // (mirrors CourierService's leak antagonist), so any kin/liege can make the offer.
            NpcProfile buyerProfile = store.Get(buyer.StringId);
            if (buyerProfile == null)
            {
               buyerProfile = HeroProfileMapper.FromHero(buyer);
               store.Set(buyerProfile);
            }

            if (!CanSendLetter(buyerProfile, today, 20)) continue;

            // One outstanding offer per captive from this buyer: do not pester about the same prisoner.
            var alreadyOffered = false;
            foreach (PendingLetter l in buyerProfile.SentLetters)
               if (l.Reason == LetterReason.PrisonerOffer && l.OfferTargetId == captive.StringId)
               {
                  alreadyOffered = true;

                  break;
               }

            // A letter an older save still has pending about this captive is honoured: no envoy on top of it.
            if (alreadyOffered) continue;

            // fkasad (12/10/2026): a lord whose envoy was sent away raises his offer with the next.
            int turnedAway = PrisonerEnvoyBehavior.Instance?.EnvoysTurnedAway(captive) ?? 0;
            int amount = PrisonerOfferPolicy.OfferAmount(anchor, personalStake: true, envoysTurnedAway: turnedAway);

            int baseWeight = LetterWeights.BaseWeight(LetterReason.PrisonerOffer);
            int weight = LetterWeights.WeightWithInterest(new LetterWeights.InterestDampers {BaseWeight = baseWeight, SenderInterest = buyerProfile.CorrespondenceInterest, SubjectInterest = GetSubjectInterest(LetterReason.PrisonerOffer), GlobalInterest = GlobalInterest});

            var candidate = new LetterCandidate {
               Reason = LetterReason.PrisonerOffer,
               SenderId = buyer.StringId,
               Weight = weight,
               EligibleSinceDay = today
            };
            pool.Add(candidate);

            NpcProfile capturedProfile = buyerProfile;
            Hero capturedBuyer = buyer;
            string capturedCaptiveId = captive.StringId;
            int capturedAmount = amount;
            Hero capturedCaptive = captive;
            PrisonerBuyerRole capturedRole = buyerRole;
            bool capturedAgain = turnedAway > 0;
            release[candidate] = () =>
            {
               // An envoy, carrying the same fair ceiling the letter named, who can also offer an exchange. Family and
               // realm want the captive back; a bitter enemy wants him in his own hands.
               PrisonerEnvoyBehavior.Instance?.Send(capturedBuyer, capturedCaptive, capturedAmount,
                  PrisonerBuyerPolicy.Stake(capturedRole, capturedBuyer.Name?.ToString(), capturedCaptive.IsFemale),
                  PrisonerBuyerPolicy.WantsCaptiveBack(capturedRole), capturedAgain);

               ModLog.Info($"[LETTER] {capturedProfile.Name} sends an envoy about the player's prisoner {capturedCaptiveId} (up to {capturedAmount} denars).");
            };
         }
      }

      /// <summary>
      ///   A faction ruler who is NOT the player's own liege, and who regards the player highly, writes to poach
      ///   them into their service, dangling a concrete enticement (a castle if they have a fief to spare, a
      ///   company of soldiers if they lead men, else gold). Deliberately RARE: low base weight, a long per-lord
      ///   cooldown, and one offer per lord ever. A light hook: accepting only warms the bond and signals interest
      ///   (see the read window's ExecuteAcceptOffer); it never changes the player's allegiance.
      /// </summary>
      private void CollectServiceOffers(
         BannerlordNpcMemoryStore store, LlmServices llmServices, int today,
         List<LetterCandidate> pool, Dictionary<LetterCandidate, Action> release)
      {
         Hero player = Hero.MainHero;
         if (player == null) return;

         IFaction playerFaction = player.MapFaction;
         if (playerFaction is Kingdom pk && pk.Leader == player) return; // do not poach a sovereign into vassalage

         foreach (string id in store.ListIds())
         {
            NpcProfile profile = store.Get(id);

            if (profile == null) continue;
            if (profile.ReputationWithPlayer < Regard.ConfidingTier) continue; // they must genuinely rate the player to poach them

            Hero hero = Hero.FindFirst(h => h.StringId == id);

            if (hero is not {IsAlive: true} || !hero.IsLord || hero.IsPrisoner) continue;
            if (IsWithPlayer(hero)) continue;

            // Only a faction RULER (someone who could truly take the player into their service), and never the
            // ruler of the kingdom the player already serves.
            Kingdom kingdom = hero.Clan?.Kingdom;
            if (kingdom == null || kingdom.Leader != hero) continue;
            if (playerFaction != null && hero.MapFaction == playerFaction) continue;

            // Not the realm the player has only just left (see ServiceOfferPolicy.FormerLiegeSilenceDays).
            if (!ServiceOfferPolicy.RulerMayWrite(WorldEventFeeders.DaysSincePlayerLeft(kingdom, today))) continue;

            if (!CanSendLetter(profile, today, 90)) continue; // rare on purpose

            // One service offer per lord ever: never pester.
            var alreadyOffered = false;
            foreach (PendingLetter l in profile.SentLetters)
               if (l.Reason == LetterReason.ServiceOffer)
               {
                  alreadyOffered = true;

                  break;
               }

            if (alreadyOffered) continue;

            bool canOfferCastle = hero.Clan?.Settlements != null &&
                                  hero.Clan.Settlements.Count(s => s != null && (s.IsTown || s.IsCastle)) > 1;
            bool canOfferTroops = hero.PartyBelongedTo != null;
            ServiceEnticement enticement = ServiceOfferPolicy.ChooseEnticement(canOfferCastle, canOfferTroops);

            string context = ServiceOfferPolicy.Premise(kingdom.Name?.ToString(), Clan.PlayerClan?.Kingdom?.Name?.ToString()) +
                             $" The enticement you dangle: {DescribeEnticement(enticement)}.";

            int baseWeight = LetterWeights.BaseWeight(LetterReason.ServiceOffer);
            int weight = LetterWeights.WeightWithInterest(new LetterWeights.InterestDampers {BaseWeight = baseWeight, SenderInterest = profile.CorrespondenceInterest, SubjectInterest = GetSubjectInterest(LetterReason.ServiceOffer), GlobalInterest = GlobalInterest});

            var candidate = new LetterCandidate {
               Reason = LetterReason.ServiceOffer,
               SenderId = id,
               Weight = weight,
               EligibleSinceDay = today
            };
            pool.Add(candidate);

            NpcProfile capturedProfile = profile;
            Hero capturedHero = hero;
            string capturedContext = context;
            release[candidate] = () =>
            {
               LetterGenerationService.QueueInitialLetter(
                  capturedProfile, capturedHero, LetterReason.ServiceOffer, capturedContext,
                  llmServices, store, today);

               ModLog.Info($"[LETTER] {capturedProfile.Name} offers the player a place in their service.");
            };
         }
      }


      /// <summary>The plain-words enticement a ServiceOffer dangles, fed into the letter's Context.</summary>
      private static string DescribeEnticement(ServiceEnticement enticement)
      {
         switch (enticement)
         {
            case ServiceEnticement.Castle: return "a castle of their own to hold";
            case ServiceEnticement.Troops: return "a company of your own soldiers to command";
            default: return "a handsome purse of gold";
         }
      }

      /// <summary>
      ///   Everyone who might want this captive, in PrisonerBuyerPolicy's order. Until 25/09/2026 only the clan leader,
      ///   else the realm's leader; fkasad asked for the two who were missing: a father whose daughter married into
      ///   another house (her clan leader is now her husband's kin), and an ally who bitterly hates the prisoner. An
      ///   "ally" is a lord of the player's own realm, the only side certain to be at peace with him.
      /// </summary>
      private List<(Hero Hero, PrisonerBuyerRole Role)> ResolvePrisonerBuyers(Hero captive)
      {
         var byId = new Dictionary<string, Hero>();
         var facts = new List<PrisonerBuyerCandidate>();

         void Consider(Hero h, PrisonerBuyerRole role)
         {
            if (h?.StringId == null) return;
            byId[h.StringId] = h;
            facts.Add(new PrisonerBuyerCandidate {
               HeroId = h.StringId, Role = role, CanTreat = IsEligibleBuyer(h, captive), RelationToCaptive = Mapping.PairBondReader.Points(h, captive),
               IsOfPlayersClan = h.Clan != null && h.Clan == Clan.PlayerClan
            });
         }

         if (captive == null) return new List<(Hero, PrisonerBuyerRole)>();

         Consider(captive.Clan?.Leader, PrisonerBuyerRole.House);

         // A parent of ANOTHER house: within the captive's own house the house head already speaks for the family.
         foreach (Hero parent in new[] {captive.Father, captive.Mother})
            if (parent != null && parent.Clan != captive.Clan)
               Consider(parent, PrisonerBuyerRole.Parent);

         Consider(captive.MapFaction?.Leader, PrisonerBuyerRole.Realm);

         IFaction playerRealm = Hero.MainHero?.MapFaction;
         if (playerRealm != null && playerRealm != captive.MapFaction)
            foreach (Hero lord in Hero.AllAliveHeroes)
               if (lord.IsLord && lord.MapFaction == playerRealm && lord != captive && Mapping.PairBondReader.Points(lord, captive) <= VanillaRelation.BitterTier)
                  Consider(lord, PrisonerBuyerRole.Enemy);

         return PrisonerBuyerPolicy.Order(facts).Select(c => (byId[c.HeroId], c.Role)).ToList();
      }

      /// <summary>A buyer must be a living free lord, not the captive or the player, and not currently with the player.</summary>
      private bool IsEligibleBuyer(Hero buyer, Hero captive)
         => buyer is {IsAlive: true} && buyer.IsLord && !buyer.IsPrisoner
            && buyer != captive && buyer != Hero.MainHero && !IsWithPlayer(buyer);

      /// <summary>
      ///   The player's own vanilla spouse AND every committed consort each become their own candidate when
      ///   eligible (not just the first found, as the old evaluator returned): a spouse and a consort may now
      ///   compete in the SAME tick, with the mailbox scheduler (not evaluator order) deciding which one
      ///   actually reaches the player.
      /// </summary>
      private void CollectSpouseCorrespondence(
         BannerlordNpcMemoryStore store, LlmServices llmServices, int today,
         List<LetterCandidate> pool, Dictionary<LetterCandidate, Action> release)
      {
         // Native (legal) spouse.
         Hero spouse = Hero.MainHero?.Spouse;
         if (spouse is {IsAlive: true} && !IsWithPlayer(spouse))
         {
            NpcProfile profile = store.Get(spouse.StringId);
            if (profile != null && CanSendLetter(profile, today, 7) && SpouseLongingPolicy.MayWrite(LongingFactsOf(profile, today))
                && PassesAbsenceDistanceRoll(spouse))
            {
               int daysSince = DaysApart(profile, today);
               var ctx = $"Player's spouse. Has not seen the player in {daysSince} days." + $" Your feeling toward the player right now: {ThirdPartyDescriptor.DescribeRelation(profile.ReputationWithPlayer)}. Write in a tone true to that feeling: a warm marriage writes with warmth, never generic reproach.";

               int baseWeight = LetterWeights.BaseWeight(LetterReason.SpouseCorrespondence);
               int weight = LetterWeights.WeightWithInterest(new LetterWeights.InterestDampers {BaseWeight = baseWeight, SenderInterest = profile.CorrespondenceInterest, SubjectInterest = GetSubjectInterest(LetterReason.SpouseCorrespondence), GlobalInterest = GlobalInterest});

               var candidate = new LetterCandidate {
                  Reason = LetterReason.SpouseCorrespondence,
                  SenderId = spouse.StringId,
                  Weight = weight,
                  EligibleSinceDay = today
               };
               pool.Add(candidate);

               NpcProfile capturedProfile = profile;
               Hero capturedSpouse = spouse;
               release[candidate] = () =>
                  LetterGenerationService.QueueInitialLetter(
                     capturedProfile, capturedSpouse, LetterReason.SpouseCorrespondence, ctx,
                     llmServices, store, today);
            }
         }

         // Consorts: committed partners recognised by the mod but not by the game engine.
         foreach (string id in store.ListIds())
         {
            NpcProfile profile = store.Get(id);

            if (profile?.Romantic?.IsConsort != true) continue;
            if (profile.Romantic.Status != RomanticStatus.Committed) continue;

            Hero hero = Hero.FindFirst(h => h.StringId == id);

            if (hero is not {IsAlive: true}) continue;
            if (IsWithPlayer(hero)) continue;
            if (!CanSendLetter(profile, today, 10)) continue;
            if (!SpouseLongingPolicy.MayWrite(LongingFactsOf(profile, today))) continue;
            if (!PassesAbsenceDistanceRoll(hero)) continue;

            var context = $"Player's consort. Has not seen the player in {DaysApart(profile, today)} days.";

            int baseWeight = LetterWeights.BaseWeight(LetterReason.SpouseCorrespondence);
            int weight = LetterWeights.WeightWithInterest(new LetterWeights.InterestDampers {BaseWeight = baseWeight, SenderInterest = profile.CorrespondenceInterest, SubjectInterest = GetSubjectInterest(LetterReason.SpouseCorrespondence), GlobalInterest = GlobalInterest});

            var candidate = new LetterCandidate {
               Reason = LetterReason.SpouseCorrespondence,
               SenderId = id,
               Weight = weight,
               EligibleSinceDay = today
            };
            pool.Add(candidate);

            NpcProfile capturedProfile = profile;
            Hero capturedHero = hero;
            release[candidate] = () =>
               LetterGenerationService.QueueInitialLetter(
                  capturedProfile, capturedHero, LetterReason.SpouseCorrespondence, context,
                  llmServices, store, today);
         }
      }

      /// <summary>The day the last letter written to the player of a character's own accord was sealed, by anyone; null if none.</summary>
      internal static int? LastUnaskedSentDay(IEnumerable<NpcProfile> profiles) // internal: cr.test unasked_letter_pace
         => profiles?.Where(p => p?.SentLetters != null)
                    .SelectMany(p => p.SentLetters)
                    .Where(l => l != null && LetterBoxPolicy.IsUnasked(l.Reason))
                    .Select(l => (int?) l.SentOnDay)
                    .Max();

      /// <summary>True for the player's own spouse or a committed consort: the ones the spouse road speaks for.</summary>
      private static bool IsSpouseOrConsort(Hero hero, NpcProfile profile)
         => (hero != null && Hero.MainHero?.Spouse == hero)
            || (profile?.Romantic?.IsConsort == true && profile.Romantic.Status == RomanticStatus.Committed);

      /// <summary>
      ///   Kamen (Discord, 10/12/2026): a wife wrote three near-identical letters. The absence is measured from the last
      ///   time the player truly reached her (a talk, a letter of theirs, an answer to one of hers), never from her own
      ///   sealed letter; her last longing letter is the latest spouse correspondence she sent.
      /// </summary>
      internal static SpouseLongingFacts LongingFactsOf(NpcProfile profile, int today) // internal: cr.test spouse_longing
      {
         ContactDays contact = ContactDaysOf(profile);
         int? lastContact = contact.Answered.Concat(contact.OwnLetters).Concat(contact.Talks).Select(d => (int?) d).Max();
         int? lastLonging = profile.SentLetters.Where(l => l != null && l.Reason == LetterReason.SpouseCorrespondence).Select(l => (int?) l.SentOnDay).Max();

         return new SpouseLongingFacts {Today = today, LastContactDay = lastContact, LastLongingLetterDay = lastLonging};
      }

      // The days the letter says they have been apart: since the last real contact, or the old proxy when none is recorded.
      private static int DaysApart(NpcProfile profile, int today)
      {
         int? last = LongingFactsOf(profile, today).LastContactDay;

         return last.HasValue ? today - last.Value : DaysSinceLastEvent(profile, today);
      }

      // ── B1: correspondence interest (persisted; B2 wires this into the mailbox's weighting) ────

      /// <summary>The current damper for one subject (a <see cref="LetterReason" />), or 0 (neutral) if never nudged.</summary>
      public int GetSubjectInterest(LetterReason reason)
         => _subjectInterest.TryGetValue((int) reason, out int v) ? v : 0;

      /// <summary>Moves one subject's damper by <paramref name="delta" />, clamped via <see cref="CorrespondenceInterestPolicy.ClampSubject" />.</summary>
      public void NudgeSubject(LetterReason reason, int delta)
      {
         int key = (int) reason;
         int current = _subjectInterest.TryGetValue(key, out int v) ? v : 0;
         _subjectInterest[key] = CorrespondenceInterestPolicy.ClampSubject(current + delta);
      }

      /// <summary>The player's overall correspondence damper (0 = neutral, never a bonus).</summary>
      public int GlobalInterest => _globalInterest;

      /// <summary>Moves the global damper by <paramref name="delta" />, clamped via <see cref="CorrespondenceInterestPolicy.ClampGlobal" />.</summary>
      public void NudgeGlobal(int delta)
         => _globalInterest = CorrespondenceInterestPolicy.ClampGlobal(_globalInterest + delta);

      /// <summary>
      ///   Persists the subject/global damper state as a UTF-8 JSON byte[] blob, mirroring
      ///   <see cref="Storage.BannerlordNpcMemoryStore.SyncData" />'s byte[] pattern: additive and save-safe, so
      ///   a save written before this feature has no such key, and a garbled or absent blob degrades to the
      ///   empty defaults rather than throwing out of a save or load. Never resets on session launch (SyncData
      ///   runs before OnSessionLaunched), so loaded state is never clobbered.
      /// </summary>
      public void SyncData(IDataStore dataStore)
      {
         try
         {
            if (dataStore.IsSaving)
            {
               string json;
               try
               {
                  json = JsonConvert.SerializeObject(new LetterPacingState {
                     SubjectInterest = _subjectInterest,
                     GlobalInterest = _globalInterest
                  });
               }
               catch (Exception ex)
               {
                  ModLog.Error($"[LETTER PACING] serialize failed, persisting empty state this save. {ex.GetType().Name}: {ex.Message}");
                  json = "{}";
               }

               byte[] bytes = Encoding.UTF8.GetBytes(json);
               try { dataStore.SyncData(LetterPacingSaveKey, ref bytes); }
               catch (Exception ex)
               {
                  ModLog.Error($"[LETTER PACING] byte[] save failed: {ex.GetType().Name}: {ex.Message}");
               }
            }
            else
            {
               byte[] bytes = null;
               try { dataStore.SyncData(LetterPacingSaveKey, ref bytes); }
               catch
               {
                  // key absent on a save written before this feature: fall through to the empty defaults
               }

               if (bytes is {Length: > 0})
                  try
                  {
                     string json = Encoding.UTF8.GetString(bytes);
                     LetterPacingState state = JsonConvert.DeserializeObject<LetterPacingState>(json);
                     if (state != null)
                     {
                        _subjectInterest = state.SubjectInterest ?? new Dictionary<int, int>();
                        _globalInterest = state.GlobalInterest;
                     }
                  }
                  catch (Exception ex)
                  {
                     ModLog.Error($"[LETTER PACING] load failed; keeping empty defaults. {ex.GetType().Name}: {ex.Message}");
                  }

               ModLog.Info($"[LETTER PACING] loaded ({_subjectInterest.Count} subject entr{(_subjectInterest.Count == 1 ? "y" : "ies")}, global {_globalInterest}).");
            }
         }
         catch (Exception ex)
         {
            ModLog.Error($"[LETTER PACING] SyncData failed: {ex.GetType().Name}: {ex.Message}");
         }
      }

      /// <summary>The wire shape for <see cref="SyncData" />: kept trivial so the JSON round-trips without fuss.</summary>
      private sealed class LetterPacingState
      {
         public Dictionary<int, int> SubjectInterest { get; set; }
         public int GlobalInterest { get; set; }
      }

      /// <summary>
      ///   2.5 (courier audit): writes each committed-but-unwritten <see cref="ScheduledLetter" /> on its due day
      ///   with a bounded retry (<see cref="ScheduledLetterPolicy" />), so a transient LLM failure never loses the
      ///   pension and its quest. The intent lives on the sender's persisted profile, so it survives reloads; it is
      ///   dropped once the letter is confirmed written, once the sender dies, or after too many failed attempts.
      /// </summary>
      private void ProcessScheduledLetters(BannerlordNpcMemoryStore store, LlmServices llmServices, int today)
      {
         if (store == null || llmServices?.ChatService == null) return;

         foreach (string id in store.ListIds())
         {
            NpcProfile profile = store.Get(id);

            if (profile?.ScheduledLetters == null || profile.ScheduledLetters.Count == 0) continue;

            Hero hero = Hero.FindFirst(h => h.StringId == id);
            if (hero == null) continue; // transient: the profile is here but the hero is not resolvable this tick.

            var toRemove = new List<ScheduledLetter>();
            var changed = false;

            foreach (ScheduledLetter scheduled in profile.ScheduledLetters)
            {
               // A committed letter dies with its author, exactly as an in-flight one does.
               if (!hero.IsAlive)
               {
                  toRemove.Add(scheduled);
                  changed = true;

                  continue;
               }

               // fulfilled: a real letter of this reason, generated on or after the due day, now exists (an earlier
               // attempt succeeded). in-flight: a blank placeholder of that reason is mid-generation right now.
               var fulfilled = false;
               var inFlight = false;
               foreach (PendingLetter l in profile.SentLetters)
               {
                  if (l.Reason != scheduled.Reason) continue;
                  // An envelope is a letter sent, though unwritten until opened (31/10/2026).
                  if (LetterEnvelopePolicy.CountsAsSent(l)) { if (l.SentOnDay >= scheduled.SendDay) fulfilled = true; }
                  else if (!l.IsLost) inFlight = true;
               }

               // A bill to a mother who has come to hold the player dear since the birth is not sent (whiskeypatt, 12/12/2026):
               // judged on the due day, which also heals a bill queued in an older save.
               if (scheduled.Reason == LetterReason.ChildSupportRequest
                   && BirthLetterPolicy.HoldsThePlayerDear(BirthLetterFactsReader.For(hero, profile, false)))
               {
                  toRemove.Add(scheduled);
                  changed = true;
                  ModLog.Info($"[LETTER] scheduled child-support demand from {profile.Name} dropped: she holds the player dear.");

                  continue;
               }

               bool waitsForAnnouncement = BirthLetterPolicy.WaitsForTheAnnouncement(scheduled.Reason,
                  profile.ScheduledLetters.Where(s => !toRemove.Contains(s)).Select(s => s.Reason));
               switch (ScheduledLetterPolicy.Decide(new ScheduledLetterPolicy.ScheduledLetterFacts {
                          SendDay = scheduled.SendDay, Today = today, Attempts = scheduled.Attempts, Fulfilled = fulfilled, GenerationInFlight = inFlight,
                          WaitsForAnEarlierLetter = waitsForAnnouncement
                       }))
               {
                  case ScheduledLetterAction.Fulfilled:
                     toRemove.Add(scheduled);
                     changed = true;

                     break;

                  case ScheduledLetterAction.GiveUp:
                     toRemove.Add(scheduled);
                     changed = true;
                     ModLog.Info($"[LETTER] scheduled {scheduled.Reason} for {profile.Name} abandoned after {scheduled.Attempts} attempt(s).");

                     break;

                  case ScheduledLetterAction.Generate:
                     // A letter waits unopened in the box and interrupts no one: it asks the world's initiative for no turn
                     // since the letter box (31/10/2026).
                     scheduled.Attempts++;
                     changed = true;
                     LetterGenerationService.QueueInitialLetter(
                        profile, hero, scheduled.Reason, scheduled.Context ?? "", llmServices, store, today);
                     ModLog.Info($"[LETTER] writing scheduled {scheduled.Reason} for {profile.Name} (attempt {scheduled.Attempts}, due day {scheduled.SendDay}).");

                     break;

                  case ScheduledLetterAction.Wait:
                  default:
                     break;
               }
            }

            foreach (ScheduledLetter r in toRemove) profile.ScheduledLetters.Remove(r);
            if (changed) store.Set(profile);
         }
      }

      public void Subscribe()
      {
         CampaignEvents.TournamentFinished.AddNonSerializedListener(this, OnTournamentFinished);
         // Signature: (CharacterObject winner, MBReadOnlyList<CharacterObject> participants, Town town, ItemObject prize)
         CampaignEvents.MapEventEnded.AddNonSerializedListener(this, OnMapEventEnded);
         CampaignEvents.OnGivenBirthEvent.AddNonSerializedListener(this, OnGivenBirth);
         // Signature: (Hero mother, List<Hero> aliveChildren, int stillbornCount)
         ModLog.Info("LetterTriggerEvaluator subscribed.");
      }

      #region private

      // Anti-spam cadence + last-meeting proxy now live in the pure, unit-tested
      // CalradiaRemembers.Logic.Letters.LetterCadence; these thin wrappers keep the call sites unchanged.

      /// <summary>True when the NPC has no letter in transit and respects the cooldown.</summary>
      private static bool CanSendLetter(NpcProfile profile, int today, int cooldownDays)
      {
         // A correspondent who is PRESENT with the player, not apart, does not send a courier letter: it is
         // nonsensical to courier someone at your side, and it reads as "you are never here" while they stand
         // beside you. Player-reported: a governor spouse in the same castle lamented an absent father the
         // instant the player stepped out for grain. Proximity decides this, not a stale "days since we talked".
         Hero hero = Hero.FindFirst(h => h != null && h.StringId == profile.Id);
         if (hero != null && IsSenderPresentWithPlayer(hero)) return false;

         // M15 (courier audit): a prisoner cannot hire a courier. A lover held in an enemy dungeon must not keep
         // mailing the player. This is the shared cadence gate for every unprompted letter type, so the guard sits
         // here once rather than in each trigger.
         if (hero is {IsPrisoner: true}) return false;

         // The one initiative gate (30/09/2026): of age, alive, free, not the player. Several triggers trust IsLord,
         // which is a rank and not an age. A profile with no hero resolved keeps the cadence rule alone, as before.
         if (hero != null && !Mapping.ActionGate.Allows(hero, Logic.ActionKind.Letter)) return false;

         return LetterCadence.CanSendLetter(profile, today, cooldownDays);
      }

      /// <summary>
      ///   True when the sender is effectively at the player's side: in the player's own party, in the same
      ///   settlement, or near enough on the map that they are together (the player has merely stepped outside
      ///   the walls). A companion away on an errand has their own distant party, so they still write.
      /// </summary>
      private static bool IsSenderPresentWithPlayer(Hero sender)
      {
         if (sender == null) return false;
         MobileParty main = MobileParty.MainParty;
         if (main == null) return false;
         if (sender.PartyBelongedTo == main) return true;
         // whiskeypatt (Discord, 15/12/2026): a lord marching in the player's own army wrote to him. The army counts too.
         if (HeroProximity.IsNearPlayer(sender)) return true;

         Settlement senderAt = sender.CurrentSettlement ?? sender.StayingInSettlement;
         Settlement playerAt = Hero.MainHero?.CurrentSettlement ?? Hero.MainHero?.StayingInSettlement;

         return senderAt != null && senderAt == playerAt;
      }

      /// <summary>
      ///   A graduated distance roll for a spouse or consort absence letter: none while the player is near, a
      ///   rising chance the farther the courier's journey would be, capped so it is never systematic (pure
      ///   <see cref="LetterDistancePolicy" />, reusing the same travel-days a letter's delivery uses). An
      ///   unreadable position does not lament an absence it cannot measure.
      /// </summary>
      private static bool PassesAbsenceDistanceRoll(Hero sender)
      {
         float days = LetterGenerationService.TravelDaysTo(sender);
         if (days < 0f) return false;

         int chance = LetterDistancePolicy.AbsenceLetterChancePercent(days);

         return chance > 0 && MBRandom.RandomInt(100) < chance;
      }

      /// <summary>Days since the last notable event in this NPC's profile (proxy for last meeting).</summary>
      private static int DaysSinceLastEvent(NpcProfile profile, int today)
         => LetterCadence.DaysSinceLastEvent(profile, today);

      // ── Helpers ───────────────────────────────────────────────────────────

      /// <summary>
      ///   True when the NPC is effectively beside the player right now: same party, a party the player
      ///   leads, the same ARMY, or the same town/castle (player report: a lady in the player's own army
      ///   kept "writing from afar"). Such an NPC talks, they do not post letters. Delegates to the letter
      ///   system's single authoritative <see cref="HeroProximity.IsNearPlayer" />.
      /// </summary>
      private static bool IsWithPlayer(Hero hero) => HeroProximity.IsNearPlayer(hero);

      /// <summary>
      ///   B2: tournament congratulations no longer fire immediately: the one chosen NPC ENQUEUES a
      ///   <see cref="LetterCandidateIntent" /> for the mailbox scheduler's next daily tick. whiskeypatt (Discord,
      ///   10/12/2026): "I won a tourney and got 3 letters congratulating me literally a second later". Called by
      ///   TournamentMemoryFeeder only when no hero of the tournament writes as the rival; every friend who could write is
      ///   weighed and only the warmest writes (<see cref="TournamentLetterPolicy.PickCongratulatingFriend" />).
      /// </summary>
      internal static void NpcCongratulatePlayerForTournamentVictory(NpcMemoryCampaignBehavior behavior, int today, string context) // internal: cr.test tournament_memory
      {
         var friends = new List<TournamentFriendWriter>();
         foreach (string id in behavior.Store.ListIds())
         {
            NpcProfile profile = behavior.Store.Get(id);

            if (profile == null) continue;
            if (!CanSendLetter(profile, today, DefaultCooldownDays)) continue;

            Hero hero = Hero.FindFirst(h => h.StringId == id);

            if (hero is not {IsAlive: true}) continue;
            if (IsWithPlayer(hero)) continue; // travelling companion, no letter needed

            // Friendly NPCs congratulate; rivals or hostiles might challenge.
            if (profile.ReputationWithPlayer < Regard.FriendlyTier) continue;

            friends.Add(new TournamentFriendWriter {HeroId = id, Regard = profile.ReputationWithPlayer});
         }

         string writer = TournamentLetterPolicy.PickCongratulatingFriend(friends);
         NpcProfile chosen = writer == null ? null : behavior.Store.Get(writer);
         if (chosen == null) return;

         chosen.LetterCandidates.Add(new LetterCandidateIntent {
            Reason = LetterReason.TournamentVictory,
            Context = context,
            EligibleSinceDay = today,
            BaseWeightOverride = 0 // derive from LetterWeights.BaseWeight(TournamentVictory)
         });
         behavior.Store.Set(chosen);
         ModLog.Info($"[LETTER] tournament won: {chosen.Name} will congratulate ({friends.Count} could have).");
      }

      /// <summary>
      ///   B2: battle congratulations no longer fire immediately: the single eligible NPC (same guards, same
      ///   cap of 1 per battle) ENQUEUES a <see cref="LetterCandidateIntent" /> carrying the underdog-scaled
      ///   <paramref name="weightOverride" /> computed once at the moment the battle ended
      ///   (<see cref="LetterWeights.BattleVictoryWeight" />), so the mailbox scheduler weighs it correctly
      ///   whenever it is eventually released, however many days later that turns out to be.
      /// </summary>
      private static void NpcCongratulatePlayerOnBattleVictory(NpcMemoryCampaignBehavior behavior, int today, string context, int weightOverride)
      {
         var queued = 0;
         foreach (string id in behavior.Store.ListIds())
         {
            if (queued >= 1) break; // cap at 1 enqueued candidate per battle

            NpcProfile profile = behavior.Store.Get(id);

            if (profile == null) continue;
            if (!CanSendLetter(profile, today, DefaultCooldownDays)) continue;

            Hero hero = Hero.FindFirst(h => h.StringId == id);

            if (hero is not {IsAlive: true}) continue;
            if (IsWithPlayer(hero)) continue; // travelling companion, no letter needed

            // Ally of the player (same faction or high personal regard) celebrates.
            bool sameOrAllied = hero.MapFaction != null && hero.MapFaction == Hero.MainHero?.MapFaction;

            if (!sameOrAllied || profile.ReputationWithPlayer < Regard.WarmTier) continue;

            profile.LetterCandidates.Add(new LetterCandidateIntent {
               Reason = LetterReason.BattleVictory,
               Context = context,
               EligibleSinceDay = today,
               BaseWeightOverride = weightOverride
            });
            behavior.Store.Set(profile);
            queued++;
         }
      }

      private static IEnumerable<string> SelectLeaderName(MBReadOnlyList<MapEventParty> loserParties)
      {
         return loserParties.Where(p => p.Party?.LeaderHero?.IsLord == true).Select(p => p.Party.LeaderHero.Name.ToString()).Take(2);
      }

      private void OnGivenBirth(Hero mother, List<Hero> aliveChildren, int stillbornCount)
      {
         if (mother == null || aliveChildren == null || aliveChildren.Count == 0) return;

         // Only fire if the player is the father of at least one surviving child.
         var playerChildren = new List<Hero>();
         foreach (Hero c in aliveChildren)
            if (c.Father == Hero.MainHero)
               playerChildren.Add(c);

         if (playerChildren.Count == 0) return;

         var behavior = NpcMemoryCampaignBehavior.Instance;

         NpcProfile profile = behavior?.Store.Get(mother.StringId);

         if (profile == null) return;

         var today = (int) CampaignTime.Now.ToDays;
         BirthLetterFacts facts = BirthLetterFactsReader.For(mother, profile, IsWithPlayer(mother));

         string childDesc = playerChildren.Count == 1
            ? $"a {(playerChildren[0].IsFemale ? "daughter" : "son")} named {playerChildren[0].Name}"
            : $"{playerChildren.Count} children";
         var context = $"{(facts.IsLegitimate ? "Legitimate" : "Illegitimate")} birth. She has given birth to {childDesc} on day {today}.";

         ScheduleBirthLetters(profile, facts, context, today);
         behavior.Store.Set(profile);

         ModLog.Info($"[LETTER] birth letters evaluated: {mother.Name} → player ({childDesc}, {(facts.IsLegitimate ? "legitimate" : "illegitimate")}, "
                   + $"withPlayer={facts.MotherIsWithPlayer}, holdsHimDear={BirthLetterPolicy.HoldsThePlayerDear(facts)}).");
      }

      /// <summary>
      ///   Schedules, once per pregnancy, the letter in which a woman carrying the player's child tells him so (Gabriel, 14/12/2026:
      ///   a letter about money breaks the secret, so she tells him first; whiskeypatt, 12/12/2026: "she didnt mention anything
      ///   about being pregnant"). Only CR's profiles are read; the decision is BirthLetterPolicy.ShouldAnnouncePregnancy. Written on
      ///   its day like every scheduled letter, so the letter box's silencing still applies.
      /// </summary>
      internal static void SchedulePregnancyLetters(BannerlordNpcMemoryStore store, int today)
      {
         if (store == null || Hero.MainHero == null) return;

         var total = (int) (Campaign.Current?.Models?.PregnancyModel?.PregnancyDurationInDays ?? 0f);
         // The few pregnant women, not every stored profile: one hero lookup per profile a day is too much on a large save.
         foreach (Hero mother in Hero.AllAliveHeroes.Where(h => h is {IsFemale: true, IsPregnant: true}).ToList())
         {
            string id = mother.StringId;
            try
            {
               if (!GameState.PregnancyService.TryGetPregnancyInfo(mother, out Hero father, out int daysRemaining) || father != Hero.MainHero) continue;

               NpcProfile profile = store.Get(id);
               if (profile == null) continue;
               // Asked before scheduling, not only when written: a letter the box silences or the gate refuses would give up after
               // its retries and be scheduled again the next day, round and round until the birth.
               if (LetterBox.IsSilenced(profile, LetterReason.PregnancyAnnouncement)) continue;
               if (!Mapping.ActionGate.Allows(mother, Logic.ActionKind.Letter)) continue;

               if (!TryPregnancyLetter(mother, profile, total, daysRemaining, today, out string context)) continue;

               profile.ScheduledLetters.Add(new ScheduledLetter {Reason = LetterReason.PregnancyAnnouncement, SendDay = today, Context = context, Attempts = 0});
               store.Set(profile);
               ModLog.Info($"[LETTER] pregnancy letter scheduled: {profile.Name} → player (day {total - daysRemaining} of {total}).");
            }
            catch (Exception ex) { ModLog.Error($"[LETTER] pregnancy letter check failed for {id}: {ex.Message}"); }
         }
      }

      /// <summary>
      ///   Whether this mother, carrying the player's child, writes him of it today, and the letter's context. "This pregnancy" runs
      ///   from its conception day (today minus the days already run): a letter of that reason sent on or after it, or one still
      ///   waiting to be written, means she has told him. No save key of its own.
      /// </summary>
      internal static bool TryPregnancyLetter(Hero mother, NpcProfile profile, int totalDays, int daysRemaining, int today, out string context)
      {
         context = null;
         int elapsed = totalDays - daysRemaining;
         bool told = BirthLetterFactsReader.ToldOfThisPregnancy(profile, today - elapsed);
         var facts = new PregnancyLetterFacts {
            Mother = BirthLetterFactsReader.For(mother, profile, IsWithPlayer(mother)),
            FatherIsPlayer = true, ElapsedDays = elapsed, TotalDurationDays = totalDays, AlreadyToldOfThisPregnancy = told
         };
         if (!BirthLetterPolicy.ShouldAnnouncePregnancy(facts)) return false;

         bool marriedElsewhere = mother.Spouse != null && mother.Spouse != Hero.MainHero;
         string husband = marriedElsewhere
            ? HeroLabel.Describe(new HeroLabel.HeroNaming {
               Name = mother.Spouse.Name?.ToString(), ClanName = mother.Spouse.Clan?.Name?.ToString(), CultureName = mother.Spouse.Culture?.Name?.ToString()
            })
            : null;
         context = $"She carries the player's child, {elapsed} days along of {totalDays}."
                   + (marriedElsewhere ? $" She is married to {husband}, who must never learn whose child it is." : "");

         return true;
      }

      /// <summary>
      ///   Schedules a birth's letters on the mother's profile (the caller saves it). The announcement, a fond note from afar
      ///   never sent to a mother riding beside the player, is GUARANTEED and goes on the birth day: it was a mailbox candidate
      ///   that could go stale while the bill always came (whiskeypatt, Discord 12/12/2026: "Out of the blue she sends a letter
      ///   'our son thrives, pay 750 for upkeep'"). The child-support request follows a week later, waits for the announcement
      ///   (ProcessScheduledLetters), and is not sent at all by the player's wife, a mother beside him, or one who holds him dear.
      ///   Both are written on their day with bounded retry (2.5 courier audit), so an LLM outage never loses them.
      /// </summary>
      internal static void ScheduleBirthLetters(NpcProfile profile, BirthLetterFacts facts, string context, int today)
      {
         if (profile == null || facts == null) return;

         if (BirthLetterPolicy.ShouldSendAnnouncement(facts.MotherIsWithPlayer))
            profile.ScheduledLetters.Add(new ScheduledLetter {Reason = LetterReason.BirthAnnouncement, SendDay = today, Context = context, Attempts = 0});

         // A mother who holds him dear asks for help with no sum and no quest instead of the demand (Gabriel, 14/12/2026, "(a) sans quete").
         if (BirthLetterPolicy.ShouldAskForHelp(facts))
            profile.ScheduledLetters.Add(new ScheduledLetter {
               Reason  = LetterReason.ChildHelpRequest,
               SendDay = today + ChildSupportDelayDays,
               Context = context + " She is raising the child and asks the player, naming no sum, for whatever help he can give toward the child's keep and safety.",
               Attempts = 0
            });

         if (BirthLetterPolicy.ShouldRequestChildSupport(facts))
            profile.ScheduledLetters.Add(new ScheduledLetter {
               Reason  = LetterReason.ChildSupportRequest,
               SendDay = today + ChildSupportDelayDays,
               Context = context + $" She is now asking the player for {ChildSupportAmount} denars to help raise the child.",
               Attempts = 0
            });
      }

      private void OnMapEventEnded(MapEvent mapEvent)
      {
         if (mapEvent is not {IsPlayerMapEvent: true}) return;

         bool playerAttacker = mapEvent.AttackerSide?.IsMainPartyAmongParties() == true;
         bool playerDefender = mapEvent.DefenderSide?.IsMainPartyAmongParties() == true;

         if (!playerAttacker && !playerDefender) return;

         BattleSideEnum playerSide = playerAttacker
            ? BattleSideEnum.Attacker
            : BattleSideEnum.Defender;

         if (mapEvent.WinningSide != playerSide) return;

         BattleSideEnum losingSide = playerAttacker
            ? BattleSideEnum.Defender
            : BattleSideEnum.Attacker;
         MBReadOnlyList<MapEventParty> loserParties = mapEvent.GetMapEventSide(losingSide)?.Parties;

         if (loserParties == null) return;

         // Only notable victories: at least one enemy lord was defeated.
         bool hasDefeatedLord = loserParties.Any(p =>
            p.Party?.LeaderHero is {IsLord: true});

         if (!hasDefeatedLord) return;

         // Skip bandit-only battles — nobody of note would write about clearing thieves.
         bool allBandits = loserParties.All(p => p.Party?.MapFaction?.IsBanditFaction == true);

         if (allBandits) return;

         var behavior = NpcMemoryCampaignBehavior.Instance;

         if (behavior == null) return;

         var today = (int) CampaignTime.Now.ToDays;
         string defeatedNames = string.Join(", ", SelectLeaderName(loserParties));
         var context = $"Player won a battle, defeating {defeatedNames}.";

         // B2: scale the letter's weight by how outmatched the player was. Player WON, so the enemy is the
         // LOSING side and the player's own side (attacker or defender, whichever it was) is the winning one.
         float SideStrength(BattleSideEnum side)
            => (mapEvent.GetMapEventSide(side)?.Parties)?.Sum(mp => mp.Party?.EstimatedStrength ?? 0f) ?? 0f;

         float playerStrength = SideStrength(playerSide);
         float enemyStrength = SideStrength(losingSide);
         float ratio = playerStrength <= 0f ? 1f : enemyStrength / playerStrength; // guard divide-by-zero

         int weight = LetterWeights.BattleVictoryWeight(ratio);

         if (ratio >= 1.5f)
            context += $" The player won against heavy odds (roughly {ratio:0.#} to 1).";

         NpcCongratulatePlayerOnBattleVictory(behavior, today, context, weight);
      }

      // ── Event handlers ────────────────────────────────────────────────────

      private void OnTournamentFinished(CharacterObject winner, MBReadOnlyList<CharacterObject> participants, Town town, ItemObject prize)
      {
         if (winner?.HeroObject != Hero.MainHero) return;

         var behavior = NpcMemoryCampaignBehavior.Instance;

         if (behavior == null) return;

         // The tournament's letters are decided once, by TournamentMemoryFeeder from the bracket (Gabriel 10/12/2026: one
         // rival, maybe an admirer; a friend only when no hero writes). Only the chronicle is written here.
         var today = (int) CampaignTime.Now.ToDays;
         RecordTournamentVictoryChronicle(today, town);
      }

      /// <summary>Tournament victories are naturally rare per town, so no further anti-spam guard is needed.</summary>
      internal static void RecordTournamentVictoryChronicle(int today, Town town) // internal: cr.test tournament_audience
      {
         try
         {
            string townName = town?.Name?.ToString() ?? "the arena";
            // chmidt (23/10/2026): with no place and no realm the victory weighed 40 against an awareness threshold of 50,
            // so no one could hear of it. The town and its realm now carry it (realm +25, the country around by nearness).
            Settlement place = town?.Settlement;
            WorldEventStore.Instance?.Record(new WorldEvent {
               Id = place == null ? null : $"cr_tourney_won_{place.StringId}_{today}",
               Type = WorldEventType.PlayerFeat,
               Day = today,
               Magnitude = 40,
               InvolvesPlayer = true,
               PlaceId = place?.StringId,
               FactionIds = place?.MapFaction == null ? new List<string>() : new List<string> {place.MapFaction.StringId},
               Summary = $"{Hero.MainHero.Name} won the tournament at {townName}.",
               ActorIds = new List<string> {Hero.MainHero.StringId},
               ChronicleLine = $"{Hero.MainHero.Name} took the prize of the tourney at {townName}, and the crowd hailed the victor"
            });
         }
         catch (Exception ex) { ModLog.Error($"[WORLD] tournament chronicle feeder failed: {ex.GetType().Name}: {ex.Message}"); }
      }

      #endregion
   }
}
