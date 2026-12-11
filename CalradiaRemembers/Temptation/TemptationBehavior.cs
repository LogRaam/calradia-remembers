// Code written by Gabriel Mailhot, 03/12/2026.
// Temptation, engine side (increment 3 of the pillar in ROADMAP, ratified by Gabriel 03/12/2026: an NPC who wants the
// MARRIED player and acts on it, the mirror of Stolen Love). The rules are pure (Logic/Romance: TemptationIntentPolicy
// decides whether she pursues, toward what and how; TemptationArcPolicy keeps one pursuer at a time, the cooldown after a
// refusal and the end of a stale pursuit). This reads her facts from the game, decides ONCE when a conversation opens
// (CrConversation.Started, raised before the first prompt), keeps the arc under one additive save key, and hands the
// encounter context her goal and tactic for that conversation only.
//
// Decided once, not on every send: her attraction moves inside a conversation, and a section that appears or flips
// mid-talk would change the cached prefix and her footing between two replies. The switches are re-read on every send
// (ForConversation), so turning the feature or adult content off silences her at once.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CalradiaRemembers.Aims;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Jealousy;
using CalradiaRemembers.Letters;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Aims;
using CalradiaRemembers.Logic.Romance;
using CalradiaRemembers.Mapping;
using Newtonsoft.Json;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;

#endregion

namespace CalradiaRemembers.Temptation
{
   /// <summary>The arc as saved: who pursues the player now, since when, and when each NPC was last refused or let go.</summary>
   internal sealed class TemptationArcState
   {
      public string PursuerId { get; set; }

      public int SinceDay { get; set; }

      public Dictionary<string, int> EndedOn { get; set; } = new(StringComparer.Ordinal);
   }

   /// <summary>Keeps the Temptation arc and decides, once per conversation, what an NPC wants of the married player.</summary>
   public sealed class TemptationBehavior : CampaignBehaviorBase
   {
      // Additive: a save written before this has no such key and reads no arc (save-migration rule).
      private const string SaveKey = "cr_temptation_arc";

      // The decision for the conversation now open: whose, which session, and what she wants. Process-only.
      private string _conversationNpcId;
      private string _conversationSessionId;
      private TemptationIntent _conversationIntent;

      // The conversation events (CrConversation.Started / Ended) are subscribed by the submodule and routed here with plain
      // ids, so this namespace never names the root one (the cycle ratchet refused that edge, 03/12/2026).
      public TemptationBehavior()
      {
         Instance = this;
      }

      public static TemptationBehavior Instance { get; private set; }

      internal TemptationArcState Arc { get; private set; } = new();

      private static int Today => (int) CampaignTime.Now.ToDays;

      public override void RegisterEvents()
      {
         CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, SyncAim);
      }

      public override void SyncData(IDataStore dataStore)
      {
         if (dataStore.IsSaving)
         {
            byte[] bytes;
            try { bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(Arc, Formatting.None)); }
            catch (Exception ex)
            {
               ModLog.Error($"[TEMPTATION] serialize failed, saving no arc: {ex.GetType().Name}: {ex.Message}");
               bytes = Array.Empty<byte>();
            }

            try { dataStore.SyncData(SaveKey, ref bytes); }
            catch (Exception ex)
            {
               ModLog.Error($"[TEMPTATION] save failed: {ex.GetType().Name}: {ex.Message}");
            }
         }
         else
         {
            byte[] bytes = null;
            try { dataStore.SyncData(SaveKey, ref bytes); }
            catch
            {
               /* key absent in a save written before this feature */
            }

            TemptationArcState saved = null;
            try
            {
               if (bytes is {Length: > 0}) saved = JsonConvert.DeserializeObject<TemptationArcState>(Encoding.UTF8.GetString(bytes));
            }
            catch (Exception ex)
            {
               ModLog.Error($"[TEMPTATION] load failed, reading no arc: {ex.GetType().Name}: {ex.Message}");
            }

            Arc = saved ?? new TemptationArcState();
            Arc.EndedOn ??= new Dictionary<string, int>(StringComparer.Ordinal);
            ForgetConversation();
         }
      }

      /// <summary>
      ///   What she wants of the player in THIS conversation, or null. Read on every send by the encounter context; the
      ///   decision itself was taken when the conversation opened, but the switches are asked live, so turning the feature
      ///   or adult content off silences her at once.
      /// </summary>
      internal TemptationIntent ForConversation(Hero hero, string sessionId)
      {
         if (!ModSettings.EnableTemptation || ModSettings.AdultContentLevel == AdultContentLevel.Off) return null;
         if (hero == null || _conversationIntent == null || !_conversationIntent.Pursues) return null;
         if (!string.Equals(hero.StringId, _conversationNpcId, StringComparison.Ordinal)) return null;

         return string.Equals(sessionId, _conversationSessionId, StringComparison.Ordinal) ? _conversationIntent : null;
      }

      /// <summary>
      ///   The player refused her plainly: she lets go and does not press again for a season. Also the end of a pursuit
      ///   gone stale. The entry point the refusal signal will call (not detected in play yet: cr.temptation refuse).
      /// </summary>
      internal void RecordRefusal(string npcId)
      {
         if (string.IsNullOrEmpty(npcId)) return;
         Arc.EndedOn[npcId] = Today;
         if (string.Equals(Arc.PursuerId, npcId, StringComparison.Ordinal)) Arc.PursuerId = null;
         if (string.Equals(_conversationNpcId, npcId, StringComparison.Ordinal)) _conversationIntent = null;
         ModLog.Info($"[TEMPTATION] {npcId} lets go of the player (refused or run its course); cooldown {CampaignTime.DaysInSeason} days.");
         SyncAim();
      }

      /// <summary>
      ///   Keeps the pursuer's letters-and-audiences aim in the CrAims book in step with the arc (ROADMAP 3b): registered
      ///   while she pursues and may act, withdrawn the moment she stops (a refusal, the year run out, a switch off, her
      ///   death). An aim she already holds from another source is never displaced. Daily, and at each change of the arc.
      /// </summary>
      internal void SyncAim()
      {
         try
         {
            AimsBehavior aims = AimsBehavior.Instance;
            if (aims == null) return;

            string pursuerId = Arc.PursuerId;
            foreach (StandingAim stale in aims.Book.All.Where(a => a.SourceMod == AimsBehavior.TemptationSource && a.NpcId != pursuerId).ToList())
            {
               aims.Retract(AimsBehavior.TemptationSource, stale.Id);
               ModLog.Info($"[TEMPTATION] {stale.NpcId} no longer pursues the player: her letters and audiences stop.");
            }

            if (string.IsNullOrEmpty(pursuerId)) return;

            Hero hero = Hero.FindFirst(h => h != null && h.StringId == pursuerId);
            TemptationIntent intent = hero == null ? null : Judge(hero).Intent;
            var facts = new TemptationAimFacts {
               FeatureEnabled = ModSettings.EnableTemptation,
               AdultContentOn = ModSettings.AdultContentLevel != AdultContentLevel.Off,
               IsThePursuer = true,
               InTheWorld = hero != null && HeroPresence.IsInTheWorld(hero),
               MayActTowardPlayer = hero != null && ActionGate.Allows(hero, ActionKind.Temptation),
               PursuitHasRunItsCourse = TemptationArcPolicy.PursuitHasRunItsCourse(ArcFor(pursuerId)),
               Goal = intent?.Goal ?? TemptationGoal.None
            };

            string id = TemptationAimPolicy.AimId(pursuerId);
            StandingAim held = aims.Book.ForNpc(pursuerId);
            bool ours = held != null && held.SourceMod == AimsBehavior.TemptationSource;
            if (!TemptationAimPolicy.HoldsAnAim(facts))
            {
               if (ours && aims.Retract(AimsBehavior.TemptationSource, held.Id))
                  ModLog.Info($"[TEMPTATION] {hero?.Name} stops writing and seeking the player out (goal {facts.Goal}).");
               return;
            }

            string want = TemptationAimPolicy.Want(facts.Goal);
            if (ours && held.Want == want) return;

            AimAdmission admitted = aims.Register(new StandingAim {
               Id = id,
               NpcId = pursuerId,
               SourceMod = AimsBehavior.TemptationSource,
               Want = want,
               PlayerPart = TemptationAimPolicy.PlayerPart(facts.Goal),
               Channels = TemptationAimPolicy.Channels,
               ExpiresOnDay = Arc.SinceDay + CampaignTime.DaysInSeason * CampaignTime.SeasonsInYear
            });
            ModLog.Info($"[TEMPTATION] {hero?.Name} may write to and seek out the player ({facts.Goal}): {admitted}.");
         }
         catch (Exception ex)
         {
            ModLog.Error($"[TEMPTATION] aim sync failed: {ex.GetType().Name}: {ex.Message}");
         }
      }

      /// <summary>Puts back an arc saved as JSON (the self-test restores the player's real arc after exercising it).</summary>
      internal void RestoreArc(string json)
      {
         Arc = (string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<TemptationArcState>(json)) ?? new TemptationArcState();
         Arc.EndedOn ??= new Dictionary<string, int>(StringComparer.Ordinal);
         ForgetConversation();
         SyncAim();
      }

      /// <summary>Forgets the whole arc (the debug command's clear).</summary>
      internal void Clear()
      {
         Arc = new TemptationArcState();
         ForgetConversation();
         SyncAim();
      }

      /// <summary>
      ///   Her facts and her intent as they stand today, without touching the arc: the diagnostic's "why" and the
      ///   self-test read this. Null facts when the hero has no profile yet (never met).
      /// </summary>
      internal (TemptationFacts Facts, TemptationIntent Intent) Judge(Hero hero)
      {
         NpcProfile profile = hero == null ? null : NpcMemoryCampaignBehavior.Instance?.Store?.Get(hero.StringId);
         if (profile?.Romantic == null) return (null, TemptationIntentPolicy.Evaluate(null));

         TemptationFacts facts = FactsFor(hero, profile, ArcFor(hero.StringId));

         return (facts, TemptationIntentPolicy.Evaluate(facts));
      }

      #region private

      /// <summary>A conversation opened with this NPC (CrConversation.Started, before the first prompt): decide once.</summary>
      internal void OnConversationStarted(string npcId, string sessionId)
      {
         try
         {
            ForgetConversation();
            if (string.IsNullOrEmpty(npcId) || !ModSettings.EnableTemptation) return;

            Hero hero = Hero.FindFirst(h => h != null && h.StringId == npcId);
            if (hero == null) return;

            CloseAStalePursuit();

            (TemptationFacts facts, TemptationIntent intent) = Judge(hero);
            if (facts == null) return;

            if (intent.Pursues)
            {
               if (string.IsNullOrEmpty(Arc.PursuerId))
               {
                  Arc.PursuerId = hero.StringId;
                  Arc.SinceDay = Today;
                  ModLog.Info($"[TEMPTATION] {hero.Name} begins to pursue the player: {intent.Goal}, by {intent.Tactic}.");
                  SyncAim();
               }

               _conversationNpcId = hero.StringId;
               _conversationSessionId = sessionId;
               _conversationIntent = intent;
               return;
            }

            // The pursuer no longer wants him, or can no longer pursue (bound to him now, his marriage ended, romance off):
            // the pursuit is over without a refusal, so no cooldown.
            if (string.Equals(Arc.PursuerId, hero.StringId, StringComparison.Ordinal) && EndsThePursuit(intent.Block))
            {
               Arc.PursuerId = null;
               ModLog.Info($"[TEMPTATION] {hero.Name}'s pursuit ends: {intent.Block}.");
               SyncAim();
            }
         }
         catch (Exception ex)
         {
            ModLog.Error($"[TEMPTATION] conversation start failed, no temptation this time: {ex.GetType().Name}: {ex.Message}");
            ForgetConversation();
         }
      }

      /// <summary>The conversation closed (CrConversation.Ended): its decision is forgotten.</summary>
      internal void OnConversationEnded(string sessionId)
      {
         if (string.Equals(sessionId, _conversationSessionId, StringComparison.Ordinal)) ForgetConversation();
      }

      private void ForgetConversation()
      {
         _conversationNpcId = null;
         _conversationSessionId = null;
         _conversationIntent = null;
      }

      private void CloseAStalePursuit()
      {
         if (string.IsNullOrEmpty(Arc.PursuerId)) return;
         if (TemptationArcPolicy.PursuitHasRunItsCourse(ArcFor(Arc.PursuerId))) RecordRefusal(Arc.PursuerId);
      }

      // Blocks that mean the pursuit itself is over; the others (another pursuing, a fresh refusal, the switch) only mean
      // "not now" and leave the arc as it is.
      private static bool EndsThePursuit(TemptationBlock block)
         => block is TemptationBlock.NoRomanticFooting or TemptationBlock.AlreadyBound or TemptationBlock.NotWantedEnough
            or TemptationBlock.PlayerNotMarried or TemptationBlock.NpcMarried or TemptationBlock.TooHonourable
            or TemptationBlock.NotAdult;

      /// <summary>
      ///   True when Temptation's own restraints keep this hero from a fresh advance on the married player (another
      ///   pursuer, a fresh refusal, too much honour): the tournament admirer of a married player answers to them.
      /// </summary>
      internal bool RestrainsAnAdvance(Hero hero, NpcProfile profile)
         => hero != null && profile != null && TemptationIntentPolicy.RestrainsAnAdvance(FactsFor(hero, profile, ArcFor(hero.StringId)));

      private TemptationArcFacts ArcFor(string npcId)
         => new() {
            NpcId = npcId,
            ActivePursuerId = Arc.PursuerId,
            ActiveSinceDay = Arc.SinceDay,
            EndedOnDay = npcId != null && Arc.EndedOn.TryGetValue(npcId, out int ended) ? ended : null,
            Today = Today,
            // The game's own calendar: a refusal keeps her back a season, a pursuit runs at most a year.
            CooldownDays = CampaignTime.DaysInSeason,
            PursuitLastsDays = CampaignTime.DaysInSeason * CampaignTime.SeasonsInYear
         };

      // Her facts from the game. The register is the SAME decision the conversation prompt and the love letters use
      // (LoveConfessionReader.RegisterOf: one rule, one bar), never a parallel orientation or regard check.
      private static TemptationFacts FactsFor(Hero hero, NpcProfile profile, TemptationArcFacts arc)
      {
         Hero player = Hero.MainHero;

         return new TemptationFacts {
            FeatureEnabled = ModSettings.EnableTemptation,
            NpcIsAdult = ActionGate.Allows(hero, ActionKind.Temptation),
            PlayerIsMarried = player?.Spouse != null && !player.Spouse.IsDead,
            NpcIsMarried = hero.Spouse != null && !hero.Spouse.IsDead && hero.Spouse != player,
            Register = LoveConfessionReader.RegisterOf(hero, profile),
            AttractionToPlayer = profile.Romantic.AttractionToPlayer,
            AnotherTemptationActive = TemptationArcPolicy.AnotherIsPursuing(arc),
            RefusalCooldownActive = TemptationArcPolicy.RefusalIsFresh(arc),
            NpcHonor = hero.GetTraitLevel(DefaultTraits.Honor),
            NpcCalculating = hero.GetTraitLevel(DefaultTraits.Calculating),
            NpcValor = hero.GetTraitLevel(DefaultTraits.Valor),
            NpcMercy = hero.GetTraitLevel(DefaultTraits.Mercy),
            // At the PLAYER's station, as the jealousy path and the encounter context read it, so the three agree on who
            // is grand enough to keep consorts.
            CultureToleratesSharing = JealousyCultureLoader.GetCulture(hero.Culture?.Name?.ToString())
                                                           .ToleratesSharedPartners(StatureReader.Player.ClanTier),
            PossessiveNature = profile.Romantic.Kinks?.Contains(Kink.Possessiveness) == true
         };
      }

      #endregion
   }
}
