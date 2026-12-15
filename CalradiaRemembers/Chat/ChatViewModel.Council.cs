// Code written by Gabriel Mailhot, 30/07/2026.
// Bespoke COUNCIL UI, Inc 0: a dedicated 3-column window (left seat strip / centre chatroom / right
// engagements) bound to this SAME ChatViewModel, exactly like the Manuscript skin is a second prefab over the
// same data. This file owns the extra state the new prefab needs that the existing Classic/Manuscript prefabs
// never bound: the seat tiles (CouncilParticipants), the agenda line, the dossier overlay, and the empty
// Engagements placeholder (Inc 1 fills it from CouncilSessionBehavior's ledger).

#region

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CalradiaRemembers.Assemblies;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Commitments;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.GameState;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Mapping;
using CalradiaRemembers.Logic.Assemblies;
using CalradiaRemembers.Logic.Conversation;
using CalradiaRemembers.Logic.Witnesses;
using CalradiaRemembers.Witnesses;
using NpcMemoryService.Core.Knowledge;
using NpcMemoryService.Core.Compression;
using NpcMemoryService.Core.Models;
using NpcMemoryService.Core.Parsing;
using NpcMemoryService.Core.Prompts;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

#endregion

namespace CalradiaRemembers.Chat
{
   public sealed partial class ChatViewModel
   {
      private const int CouncilEngagementExtractTimeoutSeconds = 45;
      private readonly MBBindingList<CouncilEngagementViewModel> _engagements = new MBBindingList<CouncilEngagementViewModel>();
      private readonly MBBindingList<CouncilParticipantViewModel> _councilParticipants = new MBBindingList<CouncilParticipantViewModel>();
      private string _councilAgendaText = "";
      private string _councilTitleText = "";
      private string _councilSeatCountText = "";
      private ChatMessageViewModel _councilDossierPortrait; // transient carrier resolving the clicked seat's portrait, released on close/reopen
      private bool _isCouncilDossierOpen;

      /// <summary>
      ///   The short "Ordre du jour" line shown under the title in the bespoke council window. Seeded from the
      ///   scope in <see cref="ActivateCouncil" />; Inc 1 may replace this placeholder with the actual matter the
      ///   player raises.
      /// </summary>
      [DataSourceProperty]
      public string CouncilAgendaText
      {
         get => _councilAgendaText;
         set
         {
            if (_councilAgendaText == value) return;
            _councilAgendaText = value;
            OnPropertyChangedWithValue(value);
         }
      }

      /// <summary>
      ///   The full-book leather background art for the bespoke council window (cr_counsel.jpg), painted behind
      ///   every overlay just as the chat skins paint their own page art. JPG, so the widget reads it with
      ///   CorrectRedBlue.
      /// </summary>
      [DataSourceProperty]
      public string CouncilBackgroundPath => System.IO.Path.Combine(
         CalradiaRemembers.Paths.ModulePaths.Root, "GUI", "Images", "cr_counsel.jpg");

      /// <summary>
      ///   The council header shown on the centre banner: the mod name and WHERE the sitting is held
      ///   ("Calradia Remembers, Valek Castle"). Set from the player's current settlement when the council opens.
      /// </summary>
      [DataSourceProperty]
      public string CouncilTitleText
      {
         get => _councilTitleText;
         set
         {
            if (_councilTitleText == value) return;
            _councilTitleText = value;
            OnPropertyChangedWithValue(value);
         }
      }

      /// <summary>
      ///   How many seats are at the table, shown in the small pennant on the centre banner. Set from the seated
      ///   roster when the council opens (a plain count, e.g. "3").
      /// </summary>
      [DataSourceProperty]
      public string CouncilSeatCountText
      {
         get => _councilSeatCountText;
         set
         {
            if (_councilSeatCountText == value) return;
            _councilSeatCountText = value;
            OnPropertyChangedWithValue(value);
         }
      }

      /// <summary>The left strip's seat tiles: the anchor plus every present witness. Populated by <see cref="PopulateCouncilParticipants" />.</summary>
      [DataSourceProperty]
      public MBBindingList<CouncilParticipantViewModel> CouncilParticipants => _councilParticipants;

      /// <summary>The right panel's pledge rows. Always empty in Inc 0 (Inc 1 fills it from the council's ledger).</summary>
      [DataSourceProperty]
      public MBBindingList<CouncilEngagementViewModel> Engagements => _engagements;

      /// <summary>The placeholder shown in the Engagements panel while <see cref="Engagements" /> is empty.</summary>
      [DataSourceProperty]
      public string EngagementsPlaceholderText => CrText.T("{=CR_COUNCIL_NoDecisions}No decisions yet.");

      /// <summary>True while at least one engagement has been recorded (Inc 1); hides the empty-state placeholder.</summary>
      [DataSourceProperty]
      public bool HasEngagements => _engagements.Count > 0;

      /// <summary>
      ///   The inverse of <see cref="HasEngagements" />, exposed separately because the prefab's IsVisible
      ///   binding has no negation operator: the empty-state placeholder needs its OWN positive boolean.
      /// </summary>
      [DataSourceProperty]
      public bool ShowEngagementsPlaceholder => !HasEngagements;

      /// <summary>True while the council dossier overlay is open, showing the seat clicked in the left strip.</summary>
      [DataSourceProperty]
      public bool IsCouncilDossierOpen
      {
         get => _isCouncilDossierOpen;
         set
         {
            if (_isCouncilDossierOpen == value) return;
            _isCouncilDossierOpen = value;
            OnPropertyChangedWithValue(value);
         }
      }

      /// <summary>Closes the council dossier overlay. Bound via Command.Click on its close button.</summary>
      public void ExecuteCloseCouncilDossier() => CloseCouncilDossier();

      /// <summary>Closes the council dossier overlay.</summary>
      public void CloseCouncilDossier()
      {
         IsCouncilDossierOpen = false;
      }

      /// <summary>
      ///   Opens the council dossier overlay for <paramref name="heroStringId" />, reusing the exact same
      ///   Panel* dossier data <see cref="OpenPortraitPanel" /> populates (facts, background, character,
      ///   appearance, discoveries, grievances, portrait). <see cref="PopulatePanelData" /> reads its portrait
      ///   fields off a <see cref="ChatMessageViewModel" />, the chat-line carrier, not a bare Hero (there is no
      ///   hero-typed overload), so a TRANSIENT one is built here purely to resolve this seat's portrait; it is
      ///   never added to <see cref="Messages" /> (it is not a chat line) and its vanilla tableau is released
      ///   before the next one is built and at council close (<see cref="ReleaseCouncilPortraits" />), so it can
      ///   never linger as an orphaned GPU render-target.
      /// </summary>
      public void OpenCouncilDossier(string heroStringId)
      {
         try
         {
            if (string.IsNullOrEmpty(heroStringId)) return;

            Hero hero = Hero.FindFirst(h => h.StringId == heroStringId);
            if (hero == null) return;

            _councilDossierPortrait?.ReleasePortrait();
            _councilDossierPortrait = new ChatMessageViewModel(hero, hero.Name?.ToString() ?? "", "", hero == Hero.MainHero);

            if (!PopulatePanelData(_councilDossierPortrait))
            {
               _councilDossierPortrait = null;

               return;
            }

            IsCouncilDossierOpen = true;
         }
         catch (Exception ex)
         {
            ModLog.Error($"ChatViewModel.OpenCouncilDossier failed: {ex.GetType().Name}: {ex.Message}");
         }
      }

      /// <summary>
      ///   Seats the left strip: the anchor (<see cref="MainSpeaker" />) followed by every present witness,
      ///   resolved to a live hero and deduplicated by StringId. Called by <see cref="ActivateCouncil" /> once
      ///   the caller (ChatManager.OpenForCouncil/OpenForAssembly) has already added every witness, so the whole
      ///   seated roster is present. Guards every resolution gap rather than throwing: a hero who cannot be
      ///   found (already left play) is simply absent from the strip.
      /// </summary>
      public void PopulateCouncilParticipants()
      {
         ClearCouncilParticipants();

         var seatedHeroIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

         ChatSpeaker anchor = MainSpeaker();
         if (anchor?.Hero != null)
         {
            // The anchor is the conversation's staging body only (the profile behind the LLM call, hidden behind
            // the opaque backdrop), never a leader: when the player convenes a council, the ONLY leader is the
            // player. So the anchor gets the SAME scope label every other seat gets (a companion reads as a
            // companion, kin as kin), rather than a bare "Seated at this council" that singled it out (player
            // report 2026-08-23: one seat lacked the companion description the rest had).
            string anchorSeatLabel = _councilScope.HasValue
               ? ChatManager.DescribeCouncilSeat(_councilScope.Value)
               : "seated at this council";
            _councilParticipants.Add(new CouncilParticipantViewModel(anchor.Hero, anchorSeatLabel));
            seatedHeroIds.Add(anchor.Hero.StringId);
         }

         foreach (WitnessEntry w in _witnesses)
         {
            if (w == null || string.IsNullOrEmpty(w.HeroStringId) || seatedHeroIds.Contains(w.HeroStringId)) continue;

            Hero hero = Hero.FindFirst(h => h.StringId == w.HeroStringId);
            if (hero == null) continue;

            seatedHeroIds.Add(w.HeroStringId);
            _councilParticipants.Add(new CouncilParticipantViewModel(hero, w.RelationToNpc));
         }

         OnPropertyChanged(nameof(CouncilParticipants));
      }

      /// <summary>
      ///   Frees every seat's vanilla character tableau and clears the strip. Called by
      ///   <see cref="ChatManager.KillChatWindow" /> before the movie is released, mirroring
      ///   <see cref="ReleaseAllPortraits" /> for the ordinary message list.
      /// </summary>
      public void ReleaseCouncilPortraits()
      {
         ClearCouncilParticipants();
         _councilDossierPortrait?.ReleasePortrait();
         _councilDossierPortrait = null;
      }

      /// <summary>Removes any council seat highlight (a no-op when none is set). See <see cref="SetActiveCouncilSpeaker(string)" />.</summary>
      public void ClearActiveCouncilSpeaker()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
            p.IsActiveSpeaker = false;
      }

      /// <summary>Highlights the seat matching <paramref name="heroStringId" /> and clears every other seat's highlight.</summary>
      public void SetActiveCouncilSpeaker(string heroStringId)
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
            p.IsActiveSpeaker = !string.IsNullOrEmpty(heroStringId)
                              && string.Equals(p.HeroStringId, heroStringId, StringComparison.OrdinalIgnoreCase);
      }

      /// <summary>Releases every seat tile's tableau and empties the strip. Shared by re-population and close-time cleanup.</summary>
      private void ClearCouncilParticipants()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
            p.ReleasePortrait();

         _councilParticipants.Clear();
      }

      /// <summary>
      ///   True once any seated member's hero currently rides in the player's own party: the TargetInPlayerParty
      ///   fact assign_party_role needs (ResolutionOfferingResolver.OfferedKindKeys) before the offering can teach
      ///   it. A filled seat alone does not prove this (a companion may be seated at a council while governing a
      ///   town elsewhere, see anySeatedMemberAvailable's own doc), so each seat's live Hero is resolved and its
      ///   PartyBelongedTo checked for real, rather than assuming every seat qualifies.
      /// </summary>
      private bool AnySeatedMemberInPlayerParty()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero != null && hero.PartyBelongedTo == MobileParty.MainParty) return true;
         }

         return false;
      }

      /// <summary>
      ///   True once any seated member's hero is a live clan companion currently OUTSIDE the player's own party:
      ///   the TargetOutOfPlayerParty fact rejoin_party needs (ResolutionOfferingResolver.OfferedKindKeys),
      ///   mirroring <see cref="AnySeatedMemberInPlayerParty" />'s own wiring exactly, but the symmetric inverse
      ///   condition. Closes bug d: a clan companion may be seated at a council while away (the roster's own
      ///   availability rule already allows this, see anySeatedMemberAvailable's doc), and today the only "join"
      ///   path (the 1:1 join_party action) hires a free Wanderer only, so an existing companion pledging to
      ///   rejoin had nothing to execute it. A clan LORD who leads their own party is out of scope for this
      ///   rejoin (see CouncilLift.SettleRejoinParty's own refusal for that case), so this reads IsPlayerCompanion
      ///   specifically, not merely same-clan.
      /// </summary>
      private bool AnySeatedCompanionOutOfPlayerParty()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero is {IsAlive: true, IsPlayerCompanion: true, IsPrisoner: false}
                && hero.PartyBelongedTo != MobileParty.MainParty)
               return true;
         }

         return false;
      }

      /// <summary>
      ///   True once the player's own gold can cover at least StipendPolicy.MinTrancheCost (the cheapest possible
      ///   30-day tranche, 50 denars/day floor): the PlayerCanAffordStipend fact grant_stipend needs
      ///   (ResolutionOfferingResolver.OfferedKindKeys). The LLM has not proposed a real amount at offer time (that
      ///   only exists once a [RESOLUTION] names target_amount), so this proves only the FLOOR is affordable; the
      ///   actual proposed amount is re-clamped and re-checked against the player's gold at the lift
      ///   (CouncilLift.SettleGrantStipend -> CouncilStipendBehavior.TryStart), bridge-is-law like every other
      ///   executor's own re-check.
      /// </summary>
      private static bool PlayerCanAffordStipend() => Hero.MainHero != null && Hero.MainHero.Gold >= StipendPolicy.MinTrancheCost;

      /// <summary>
      ///   True once any seated member currently holds gold greater than zero: Partie 1's own fact, give_gold
      ///   (ResolutionOfferingResolver.OfferedKindKeys). Unlike PlayerCanAffordStipend (the PLAYER'S own gold),
      ///   this reads each SEAT's own purse, since give_gold moves the opposite direction: a seated lord pledges
      ///   FROM their own coffers TO the player. Scoped to ClanLords and WarCouncil only by the catalogue itself
      ///   (ResolutionCatalog's two GiveGold entries), so a Companions or Family council never sees give_gold
      ///   offered regardless of what this returns. The real proposed amount is unknown at offer time; the
      ///   actual figure is re-clamped against the giver's ACTUAL gold at the lift (CouncilLift.SettleGiveGold,
      ///   GoldPledgePolicy.ClampPayable), bridge-is-law like every other executor's own re-check.
      /// </summary>
      private bool AnySeatedMemberHasGold()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero is {IsAlive: true} && hero.Gold > 0) return true;
         }

         return false;
      }

      /// <summary>
      ///   True once any seated ally's OWN clan currently holds influence it could spare to the player's clan:
      ///   Partie 1's other own fact, give_influence (ResolutionOfferingResolver.OfferedKindKeys). Reuses the
      ///   SAME gates the 1:1 give_influence verb already checks (CalradiaRemembers.Verbs.GiveInfluenceVerb /
      ///   CourtActionResolver.TryGiveInfluence): a living lord, a clan of their own distinct from the player's
      ///   (COUNCIL_ACTIONS.md's Kimi review: the 1:1 verb already excludes giver == Clan.PlayerClan, so this
      ///   would be mechanically vacant within the player's own clan), BOTH clans seated in a kingdom (influence
      ///   carries no weight for a clan holding no seat at any court), the relation floor
      ///   (CourtActionPolicy.InfluenceMinRelation), and the giver's clan holding comfortably more than the
      ///   computed grant in reserve (CourtActionPolicy.CanAffordInfluenceGrant). Skips the 1:1 verb's own
      ///   cooldown check (no NpcProfile is read here, mirroring AnySeatedMemberHasGold's own loose gate): a
      ///   member whose cooldown has not elapsed is instead caught, and reported honestly, at the lift
      ///   (CouncilLift.SettleGiveInfluence), the same "prove SOME grant is possible, never the exact figure"
      ///   discipline AnySeatedMemberHasGold already uses for give_gold.
      /// </summary>
      private bool AnySeatedMemberCanGrantInfluence()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero is not {IsAlive: true, IsLord: true} || hero.IsPrisoner) continue;

            Clan giver = hero.Clan;
            if (giver == null || giver == Clan.PlayerClan) continue;
            if (giver.Kingdom == null || Clan.PlayerClan?.Kingdom == null) continue;

            int relation = hero.GetRelation(Hero.MainHero);
            if (relation < CourtActionPolicy.InfluenceMinRelation) continue;

            int amount = CourtActionPolicy.InfluenceGrant(new NpcMemoryService.Core.Standing.VanillaRelation(relation));
            if (amount <= 0) continue;
            if (!CourtActionPolicy.CanAffordInfluenceGrant(giver.Influence, amount)) continue;

            return true;
         }

         return false;
      }

      /// <summary>
      ///   Partie 8 (COUNCIL_ACTIONS.md's Kimi review, "support_claimant"), the LAST catalogue kind: true once
      ///   any seated WarCouncil vassal's OWN clan currently holds influence it could spare to back the
      ///   PLAYER's own political standing. REUSES the SAME gates <see cref="AnySeatedMemberCanGrantInfluence" />
      ///   already checks (give_influence's own eligibility shape, COUNCIL_ACTIONS.md's own design call): a
      ///   living lord, a clan of their own distinct from the player's, and BOTH clans seated in the SAME
      ///   kingdom (the vassal must belong to the player's OWN kingdom, mirroring
      ///   <see cref="ChatViewModel.AnySeatedMemberCanGrantInfluence" />'s doc, but this kind's own design
      ///   deliberately requires kingdom EQUALITY rather than merely "both hold some kingdom", since a support
      ///   pledge only makes sense within the player's own kingdom's politics), and the giver's clan holding
      ///   comfortably more than the computed backing in reserve (<see cref="CourtActionPolicy.CanAffordInfluenceGrant" />).
      ///   Design call (Gabriel's SAFE v1 instruction, adopted as-is): unlike GrantInfluence's own explicit
      ///   relation floor (<see cref="CourtActionPolicy.InfluenceMinRelation" />), this fact does NOT gate on a
      ///   separate relation minimum - the task's own design lists only kingdom membership and affordability as
      ///   the offering shape to reuse, and <see cref="CourtActionPolicy.InfluenceGrant" /> already yields zero
      ///   (refused below by the amount&lt;=0 check) for any relation at or below zero, so a hostile vassal can
      ///   never appear to back the player regardless. Skips the 1:1 verb's own cooldown check, mirroring
      ///   AnySeatedMemberCanGrantInfluence's own loose gate: a member whose cooldown has not elapsed is instead
      ///   caught, and reported honestly, at the lift (CouncilLift.SettleSupportClaimant).
      /// </summary>
      private bool AnySeatedMemberCanSupportClaimant()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero is not {IsAlive: true, IsLord: true} || hero.IsPrisoner || hero == Hero.MainHero) continue;

            Clan backer = hero.Clan;
            if (backer == null || backer == Clan.PlayerClan) continue;
            if (backer.Kingdom == null || Clan.PlayerClan?.Kingdom == null || backer.Kingdom != Clan.PlayerClan.Kingdom) continue;

            int relation = hero.GetRelation(Hero.MainHero);
            int amount = CourtActionPolicy.InfluenceGrant(new NpcMemoryService.Core.Standing.VanillaRelation(relation));
            if (amount <= 0) continue;
            if (!CourtActionPolicy.CanAffordInfluenceGrant(backer.Influence, amount)) continue;

            return true;
         }

         return false;
      }

      /// <summary>
      ///   Partie 1 (COUNCIL_ACTIONS.md's lend_troops, Gabriel's own CONDITIONS): lend_troops' own fact. True
      ///   once any seated lord (ClanLords or WarCouncil, mirroring AnySeatedMemberHasGold's own two-scope entry)
      ///   currently leads their own party, is NOT at war with the player (Gabriel's condition D), and fields
      ///   enough healthy troops that <see cref="CouncilTroopLoanPolicy.ComputeLoan" /> would loan more than zero once
      ///   bucketed by <see cref="TroopTierBucketer.BucketHealthyTroops" />. Mirrors AnySeatedMemberHasGold's own
      ///   loose gate (proves only that SOME loan is possible, never the exact tier split): the real split is
      ///   computed fresh at the lift from the donor's LIVE roster regardless (CouncilLift.SettleLendTroops,
      ///   bridge is law).
      /// </summary>
      private bool AnySeatedMemberCanLendTroops()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero is not {IsAlive: true} || hero.IsPrisoner) continue;

            MobileParty party = hero.PartyBelongedTo;
            if (party == null || party.LeaderHero != hero) continue;

            if (hero.MapFaction != null && Hero.MainHero?.MapFaction != null &&
                FactionManager.IsAtWarAgainstFaction(hero.MapFaction, Hero.MainHero.MapFaction)) continue;

            TierTroopCounts counts = TroopTierBucketer.BucketHealthyTroops(party.MemberRoster);
            if (CouncilTroopLoanPolicy.ComputeLoan(counts).Total > 0) return true;
         }

         return false;
      }

      /// <summary>
      ///   Partie 1 (COUNCIL_ACTIONS.md's give_troops, the reciprocal of lend_troops): give_troops' own fact.
      ///   True once the PLAYER's own party fields enough healthy troops that
      ///   <see cref="CouncilTroopLoanPolicy.ComputeLoan" /> would yield more than zero from the PLAYER's own
      ///   roster (never the seated lord's, the direction reversed from <see cref="AnySeatedMemberCanLendTroops" />)
      ///   AND at least one seated lord (ClanLords or WarCouncil, mirroring AnySeatedMemberCanLendTroops' own
      ///   two-scope entry) currently leads their own party with room to receive more, is not the player, and
      ///   is not at war with the player. An APPROXIMATION, mirroring AnySeatedMemberCanLendTroops' own loose
      ///   gate: proves only that SOME gift is possible, never the exact tier split or which seated lord ends
      ///   up chosen, both computed fresh at the lift from the PLAYER's LIVE roster regardless
      ///   (CouncilLift.SettleGiveTroops, bridge is law).
      /// </summary>
      private bool AnySeatedLordCanReceiveTroops()
      {
         MobileParty playerParty = MobileParty.MainParty;
         if (playerParty?.MemberRoster == null) return false;

         TierTroopCounts playerCounts = TroopTierBucketer.BucketHealthyTroops(playerParty.MemberRoster);
         if (CouncilTroopLoanPolicy.ComputeLoan(playerCounts).Total <= 0) return false;

         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero is not {IsAlive: true} || hero.IsPrisoner || hero == Hero.MainHero) continue;

            MobileParty party = hero.PartyBelongedTo;
            if (party == null || party.LeaderHero != hero || party == playerParty) continue;

            if (hero.MapFaction != null && Hero.MainHero?.MapFaction != null &&
                FactionManager.IsAtWarAgainstFaction(hero.MapFaction, Hero.MainHero.MapFaction)) continue;

            if (party.MemberRoster.TotalManCount >= party.Party.PartySizeLimit) continue;

            return true;
         }

         return false;
      }

      /// <summary>
      ///   Partie 1 (COUNCIL_ACTIONS.md's give_item, "cadeau d'objet... comme un pot de vin"): give_item's own
      ///   fact, the REVERSE direction of the 1:1 give_item action (player's party -> NPC). True once any seated
      ///   lord (ClanLords or WarCouncil, mirroring AnySeatedMemberHasGold's/AnySeatedMemberCanLendTroops' own
      ///   two-scope entry) currently LEADS their own party (a hero with no party has no MobileParty.ItemRoster
      ///   to draw a gift from at all, the "hero has no item roster" murkiness this kind exists to resolve)
      ///   whose ItemRoster carries AT LEAST ONE real (non-quest) item, per <see cref="GiveItemPolicy.IsGiveableItem" />
      ///   (mirroring <see cref="CalradiaRemembers.Items.ItemPickerService" />'s own Value&gt;0 filter). An APPROXIMATION,
      ///   mirroring AnySeatedMemberHasGold's own loose gate: proves only that SOME giveable item exists, never
      ///   which one the LLM will actually name; the exact item is resolved and re-checked fresh against the
      ///   giver's LIVE roster at the lift regardless (CouncilLift.SettleGiveItem, bridge is law).
      /// </summary>
      private bool AnySeatedLordHasGiveableItem()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero is not {IsAlive: true} || hero.IsPrisoner) continue;

            MobileParty party = hero.PartyBelongedTo;
            if (party == null || party.LeaderHero != hero || party.ItemRoster == null) continue;

            foreach (ItemRosterElement el in party.ItemRoster)
            {
               if (el.Amount <= 0) continue;
               ItemObject item = el.EquipmentElement.Item;
               if (item != null && GiveItemPolicy.IsGiveableItem(item.Value)) return true;
            }
         }

         return false;
      }

      /// <summary>
      ///   Partie 2's own fact, revoke_fief (COUNCIL_ACTIONS.md; ResolutionOfferingResolver.OfferedKindKeys). True
      ///   once any seated WarCouncil vassal's own clan currently owns a town or castle: without this, the model
      ///   could threaten a confiscation the lift then finds nobody present actually holds anything to strip.
      ///   Mirrors AnySeatedMemberHasGold's own loose gate (proves only SOME fief exists, never which one is
      ///   named): the actual fief named is re-resolved and re-checked against the SAME seated vassal's own clan
      ///   at the lift (CouncilLift.SettleRevokeFief, bridge is law).
      /// </summary>
      private bool AnySeatedVassalOwnsFief()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            Clan clan = hero?.Clan;
            if (clan == null || clan == Clan.PlayerClan) continue;

            if (Settlement.All != null && Settlement.All.Any(s => (s.IsTown || s.IsCastle) && s.OwnerClan == clan))
               return true;
         }

         return false;
      }

      /// <summary>
      ///   Partie 8's own fact, expel_from_clan (COUNCIL_ACTIONS.md's Kimi review; ResolutionOfferingResolver.OfferedKindKeys).
      ///   True once any seated companion is currently expellable per <see cref="ExpulsionPolicy.CanExpel" />:
      ///   the player leads their own clan (a companion's hire/fire is a genuine CLAN-internal decision, unlike
      ///   grant_fief/revoke_fief's cross-clan sovereignty bar), the seat is a LIVE companion of that same clan,
      ///   and not the player's own spouse (that bond has its own dissolution channel, never this one). Scope
      ///   note: this is Companions' own fact only (a deliberate deviation from this build's original brief,
      ///   Family/ClanLords - see ExpulsionPolicy's own header for why neither of those rosters ever seats a
      ///   companion in the first place). Mirrors AnySeatedMemberHasGold's own loose gate (proves only SOME
      ///   companion is expellable, never which one the LLM will actually name): the away-on-mission check is
      ///   deliberately skipped here too and re-verified at the lift instead (CouncilLift.SettleExpelFromClan,
      ///   bridge is law), the same discipline SettleDispatchMission's own IsAway re-check already follows.
      /// </summary>
      private bool AnySeatedCompanionExpellable()
      {
         bool playerIsClanLeader = Clan.PlayerClan?.Leader == Hero.MainHero;
         if (!playerIsClanLeader) return false;

         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero == null) continue;

            bool isSpouse = hero == Hero.MainHero?.Spouse;
            if (ExpulsionPolicy.CanExpel(new ExpulsionPolicy.ExpulsionFacts {PlayerIsClanLeader = playerIsClanLeader, TargetIsCompanion = hero.IsPlayerCompanion, TargetIsSpouse = isSpouse, TargetAlive = hero.IsAlive}))
               return true;
         }

         return false;
      }

      /// <summary>
      ///   Partie 1 (COUNCIL_ACTIONS.md's schemes block): pledge_against's own fact, REUSING the existing 1:1
      ///   pledge_against system end to end. True once any seated LORD, alive, free, and not the player, holds
      ///   no pledge already outstanding (CommitmentBehavior.HasActive). An APPROXIMATION, mirroring
      ///   AnySeatedMemberHasGold's own loose gate: proving a genuine RIVAL also exists (standing enmity,
      ///   non-kin, non-faction-leader) would need each seat's own NpcProfile plus a full Hero.AllAliveHeroes
      ///   scan, real cost for a fact that only gates TEACHING, and the exact rival is not known at offer time
      ///   regardless (the LLM has not named one yet); the full validation, plus the council's own
      ///   not-a-fellow-seat caveat, still happens at the lift (CourtActionResolver.ResolvePledgeTarget,
      ///   CouncilLift.SettlePledgeAgainst, bridge is law).
      /// </summary>
      private bool AnySeatedMemberCanPledgeAgainst()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero is not {IsAlive: true, IsLord: true} || hero.IsPrisoner || hero == Hero.MainHero) continue;

            if (CommitmentBehavior.Instance?.HasActive(hero.StringId) != true) return true;
         }

         return false;
      }

      /// <summary>
      ///   R7-light (COUNCIL_ACTIONS.md's Partie 8, "swear_oath"): true once any seated member, alive, free, not
      ///   the player, and not already carrying a commitment (<see cref="CommitmentBehavior.HasActive" />, the
      ///   SAME one-vow-at-a-time gate pledge_against already shares), plausibly qualifies for AT LEAST ONE of
      ///   the three whitelisted oath kinds: holds gold (pay_gold), leads a party of their own (protect, mirrors
      ///   <see cref="AnySeatedMemberCanLendTroops" />'s own party-leadership check), or leads their own
      ///   kingdom/independent clan (keep_peace). An APPROXIMATION, mirroring <see cref="AnySeatedMemberCanPledgeAgainst" />'s
      ///   own loose gate: proves only that SOME oath is plausible for SOME seat, never which kind the model
      ///   will actually name or whether it fits THIS particular swearer, the full validation (and the honest
      ///   refusal of a mismatched kind) happens at the lift regardless (CouncilLift.SettleSwearOath, bridge is
      ///   law).
      /// </summary>
      private bool AnySeatedMemberCanSwearOath()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero is not {IsAlive: true} || hero.IsPrisoner || hero == Hero.MainHero) continue;
            if (CommitmentBehavior.Instance?.HasActive(hero.StringId) == true) continue;

            if (hero.Gold > 0) return true;
            if (hero.PartyBelongedTo != null && hero.PartyBelongedTo.LeaderHero == hero) return true;
            if (hero.Clan?.Kingdom != null && hero.Clan.Kingdom.Leader == hero) return true;
            if (hero.Clan != null && hero.Clan.Kingdom == null && hero.Clan.Leader == hero) return true;
         }

         return false;
      }

      /// <summary>
      ///   Partie 1 (COUNCIL_ACTIONS.md, "juste arrange_mariage qui est valide"): arrange_marriage's own fact,
      ///   WarCouncil only, REUSING the existing 1:1 arrange_marriage system end to end. True once the player's
      ///   own clan holds an unwed kin (<see cref="PlayerClanHasUnwedKin" />) AND at least one seated ally's own
      ///   house (a genuine OTHER clan, mirroring <see cref="AnySeatedMemberCanGrantInfluence" />'s own
      ///   giver-is-not-the-player's-clan gate) offers an unwed kin of its own, or is themselves unwed (mirroring
      ///   the 1:1 action's own "b == npcHero" case). An APPROXIMATION, mirroring <see cref="AnySeatedMemberHasGold" />'s
      ///   own loose gate deliberately: only alive-and-unwed is checked here, never the opposite-sex/age pairing
      ///   <see cref="CalradiaRemembers.Marriage.MarriageProspectResolver.IsMarriageable" /> enforces, nor
      ///   <see cref="CalradiaRemembers.Logic.ArrangedMatchPolicy" />'s own standing consent, the exact pairing
      ///   and every hard gate are re-validated at the lift regardless
      ///   (CalradiaRemembers.GameState.CourtActionResolver.TryArrangeMarriage, bridge is law), the same "prove
      ///   SOME pledge is possible, never the exact match" discipline every other loose gate above already uses.
      /// </summary>
      private bool AnySeatedAllyHasMarriageableKin()
      {
         if (!PlayerClanHasUnwedKin()) return false;

         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero ally = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (ally is not {IsAlive: true} || ally.IsPrisoner) continue;

            Clan allyClan = ally.Clan;
            if (allyClan == null || allyClan == Clan.PlayerClan) continue;

            if (ally.Spouse == null) return true; // the ally themselves may be the match

            if (allyClan.Heroes != null)
               foreach (Hero member in allyClan.Heroes)
                  if (member != ally && member is {IsAlive: true, Spouse: null})
                     return true;
         }

         return false;
      }

      /// <summary>
      ///   Partie 8 (COUNCIL_ACTIONS.md's Kimi review, "tribute"): tribute's own fact, Parley-only. True once any
      ///   seated member is alive and leads a clan distinct from the player's own - in practice the ONE seated
      ///   Parley counterpart (CouncilRosterResolver's own single-seat pool for that scope), so this reads exactly
      ///   like AnySeatedMemberHasGold's own loose gate over whatever is seated, rather than special-casing "the
      ///   one seat". The real proposed amount is unknown at offer time, and whether the payer's live gold covers
      ///   even one day of it is checked fresh at the lift and at every daily tick (CouncilLift.SettleTribute,
      ///   CouncilTributeBehavior.Advance), bridge-is-law like every other executor's own re-check.
      /// </summary>
      private bool AnySeatedTributePayerAvailable()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero is {IsAlive: true} && hero.Clan != null && hero.Clan != Clan.PlayerClan) return true;
         }

         return false;
      }

      /// <summary>
      ///   Rounds out the Parley toolkit (make_peace + tribute + release_prisoner, 2026-08-04): release_prisoner's
      ///   own fact. True once the player currently holds, in their own party (the SAME pool the 1:1 prisoner-trade
      ///   verbs already read, <see cref="CalradiaRemembers.Verbs.BuyPrisonerVerb.PlayerHeldHeroPrisoners" />), at
      ///   least one hero prisoner belonging to the SAME faction this parley was convened against
      ///   (<see cref="CalradiaRemembers.Assemblies.ParleyFactionLookup" />, the ONE source of truth
      ///   PlayerCanMakePeace already reads for the identical reason): a captive of an unrelated third house
      ///   would be no genuine concession to the seated counterpart across the table. An APPROXIMATION,
      ///   mirroring AnySeatedTributePayerAvailable's own loose gate: proves only that SOME real concession
      ///   exists, never the exact captive the LLM will actually name; the named captive is re-resolved and
      ///   re-checked against the SAME faction at the lift regardless (CouncilLift.SettleReleasePrisoner, bridge
      ///   is law).
      /// </summary>
      private bool AnySeatedPrisonerAvailableToRelease()
      {
         IFaction enemyFaction = CalradiaRemembers.Assemblies.ParleyFactionLookup.ByStringId(_councilParleyTargetFactionId);
         if (enemyFaction == null) return false;

         foreach (Hero prisoner in CalradiaRemembers.Verbs.BuyPrisonerVerb.PlayerHeldHeroPrisoners())
            if (prisoner?.MapFaction != null && prisoner.MapFaction == enemyFaction) return true;

         return false;
      }

      /// <summary>
      ///   Kimi's "v1 invite d'honneur" (COUNCIL_ACTIONS.md's Partie 8, "give_hostage"): give_hostage's own fact,
      ///   Parley-only. True once any seated member (in practice the ONE seated Parley counterpart, mirroring
      ///   <see cref="AnySeatedTributePayerAvailable" />'s own "reads exactly like the loose gate over whatever
      ///   is seated" shape) currently has at least one eligible relative to give
      ///   (<see cref="CalradiaRemembers.Assemblies.HostageCandidateResolver.AnyEligibleRelative" />, the EXACT
      ///   same predicate the lift re-runs, unlike most of the loose gates elsewhere in this file). The named
      ///   relative itself is re-resolved and re-checked against that same pool at the lift regardless
      ///   (CouncilLift.SettleGiveHostage, bridge is law).
      /// </summary>
      private bool AnySeatedHostageEligibleRelativeAvailable()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero is {IsAlive: true} && CalradiaRemembers.Assemblies.HostageCandidateResolver.AnyEligibleRelative(hero)) return true;
         }

         return false;
      }

      /// <summary>
      ///   Rounds out the Parley toolkit with a FIFTH concession (COUNCIL_ACTIONS.md's Partie 8,
      ///   "non_aggression_pact"): non_aggression_pact's own fact, Parley-only. True once any seated member is
      ///   alive and leads a clan distinct from the player's own (mirroring <see cref="AnySeatedTributePayerAvailable" />'s
      ///   own loose gate exactly), AND the two are not already bound by a live pact
      ///   (<see cref="CalradiaRemembers.Assemblies.CouncilPactBehavior.IsUnderPact" />) - teaching a second,
      ///   redundant pact while one already binds the same two factions would offer nothing new. The real
      ///   faction pair is re-resolved and re-checked at the lift regardless (CouncilLift.SettleNonAggressionPact,
      ///   bridge is law).
      /// </summary>
      private bool AnySeatedPactPartnerAvailable()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero is not {IsAlive: true} || hero.Clan == null || hero.Clan == Clan.PlayerClan) continue;

            IFaction playerFaction = Hero.MainHero?.MapFaction;
            IFaction theirFaction = hero.MapFaction;
            if (playerFaction == null || theirFaction == null) continue;

            if (CalradiaRemembers.Assemblies.CouncilPactBehavior.Instance?.IsUnderPact(playerFaction, theirFaction) == true) continue;

            return true;
         }

         return false;
      }

      /// <summary>
      ///   Kimi's design, MINIMAL v1 (COUNCIL_ACTIONS.md's Partie 8, "sponsor_ward"): sponsor_ward's own fact.
      ///   True once any seated member, alive, free, and not the player, could plausibly be a mentor (mirroring
      ///   <see cref="AnySeatedMemberCanPledgeAgainst" />'s own IsLord gate exactly, since Family/ClanLords always
      ///   seat a Hero.IsLord member of the player's own clan - ExpulsionPolicy's own header documents companions
      ///   as disjoint from both rosters), AND the player's own clan currently has at least one eligible young
      ///   companion (<see cref="CalradiaRemembers.Assemblies.WardCandidateResolver.AnyEligibleWard" />, the EXACT
      ///   same predicate the lift re-runs, unlike most of the loose gates elsewhere in this file). The named
      ///   companion itself is re-resolved and re-checked against that same pool at the lift regardless
      ///   (CouncilLift.SettleSponsorWard, bridge is law).
      /// </summary>
      private bool AnySeatedMemberCanSponsorWard()
      {
         foreach (CouncilParticipantViewModel p in _councilParticipants)
         {
            Hero hero = Hero.FindFirst(h => h.StringId == p.HeroStringId);
            if (hero is not {IsAlive: true, IsLord: true} || hero.IsPrisoner || hero == Hero.MainHero) continue;

            if (CalradiaRemembers.Assemblies.WardCandidateResolver.AnyEligibleWard(hero)) return true;
         }

         return false;
      }

      /// <summary>Whether the player's own clan currently holds any alive, unwed kin other than the player: the half of <see cref="AnySeatedAllyHasMarriageableKin" /> that never depends on who is seated.</summary>
      private static bool PlayerClanHasUnwedKin()
      {
         Clan clan = Clan.PlayerClan;
         if (clan?.Heroes == null) return false;

         foreach (Hero member in clan.Heroes)
            if (member != Hero.MainHero && member is {IsAlive: true, Spouse: null})
               return true;

         return false;
      }

      /// <summary>
      ///   The WarCouncil's own gate: declare_war's PlayerCanDeclareWar fact (ResolutionOfferingResolver.OfferedKindKeys).
      ///   True once the player leads their own MapFaction (kingdom ruler, or an independent clan that IS its own
      ///   faction, see Hero.IsFactionLeader) AND at least one other faction exists that is neither the player's
      ///   own nor already at war. (Discovery note: vanilla Bannerlord v1.3.15 has no formal "allied faction"
      ///   stance to also exclude here, see CouncilLift.SettleDeclareWar's own doc for the ilspycmd-confirmed
      ///   FactionManager API surface.) Mirrors PlayerCanAffordStipend's own shape: proves only that SOME valid
      ///   target exists, never which one the LLM will actually name; the real target named in target_faction is
      ///   re-resolved and re-checked at the lift (CouncilLift.SettleDeclareWar, bridge is law).
      /// </summary>
      private static bool PlayerCanDeclareWar()
      {
         if (Hero.MainHero is not {IsFactionLeader: true}) return false;

         IFaction playerFaction = Hero.MainHero.MapFaction;
         if (playerFaction == null) return false;

         bool anyKingdomTarget = Kingdom.All != null && Kingdom.All.Any(k =>
            k != playerFaction && !FactionManager.IsAtWarAgainstFaction(playerFaction, k));

         if (anyKingdomTarget) return true;

         return Clan.All != null && Clan.All.Any(c =>
            c.Kingdom == null && c != playerFaction && !c.IsEliminated
            && !FactionManager.IsAtWarAgainstFaction(playerFaction, c));
      }

      /// <summary>
      ///   The Parley's own gate, declare_war's symmetric counterpart: make_peace's PlayerCanMakePeace fact
      ///   (ResolutionOfferingResolver.OfferedKindKeys). Unlike PlayerCanDeclareWar (a static, scope-wide check
      ///   over EVERY possible target), this reads <see cref="_councilParleyTargetFactionId" />, the ONE faction
      ///   the parley was actually convened against: true once the player leads their own faction AND that
      ///   faction is currently at war with the stored parley target. Instance (not static) because it needs the
      ///   session's own stored target; the real faction is re-resolved and re-checked again at the lift
      ///   regardless (CouncilLift.SettleMakePeace, bridge is law).
      /// </summary>
      private bool PlayerCanMakePeace()
      {
         if (Hero.MainHero is not {IsFactionLeader: true}) return false;

         IFaction playerFaction = Hero.MainHero.MapFaction;
         if (playerFaction == null) return false;

         IFaction target = CalradiaRemembers.Assemblies.ParleyFactionLookup.ByStringId(_councilParleyTargetFactionId);
         if (target == null) return false;

         return FactionManager.IsAtWarAgainstFaction(playerFaction, target);
      }

      #region Scene image on the thinking placeholder

      /// <summary>
      ///   Paints a council "thinking" placeholder (<see cref="CouncilPlaceholderText" />) with a situational
      ///   SCENE image instead of the anchor's own portrait: no single seated member presides over a council, so
      ///   their face on the waiting bubble reads wrong (the narrator model already dropped that framing). Called
      ///   from both council placeholder sites (<see cref="ActivateCouncil" />'s opener and
      ///   <see cref="ExecuteSendCouncilMessage" />'s per-turn placeholder) right after the placeholder is built.
      ///   Every resolution step is guarded: any failure (terrain lookup, missing file on disk, ...) simply leaves
      ///   the placeholder with the ordinary anchor portrait <see cref="MakeSpeakerMessage" /> already gave it.
      /// </summary>
      private void ApplyCouncilSceneImage(ChatMessageViewModel placeholder)
      {
         try
         {
            if (placeholder == null) return;

            // No single member presides over a council, so the waiting tile carries the scene image, not a face,
            // and NO speaker name (Gabriel 2026-08-23): show only "The council weighs your words...", never an
            // anchor's name above it. MakeSpeakerMessage seeded the name; overwrite it with the bare line here.
            placeholder.DisplayText = CouncilPlaceholderText;

            bool outside = Settlement.CurrentSettlement == null;
            CouncilSceneKind kind = ResolveCouncilSceneKind(_councilScope);
            CouncilSceneTerrain terrain = ResolveCouncilSceneTerrain();
            bool playerIsFemale = Hero.MainHero?.IsFemale == true;

            string basename = CouncilSceneImagePolicy.Resolve(outside, kind, terrain, playerIsFemale);
            string path = Path.Combine(CalradiaRemembers.Paths.ModulePaths.Root, "GUI", "Images", basename + ".jpg");

            placeholder.ApplyScenePortrait(path);
         }
         catch (Exception ex)
         {
            ModLog.Error($"ChatViewModel.ApplyCouncilSceneImage failed: {ex.GetType().Name}: {ex.Message}");
         }
      }

      /// <summary>
      ///   Maps the live council scope to the image family <see cref="CouncilSceneImagePolicy" /> keys on. Family
      ///   and War have their own sex-keyed art; a Parley is a war negotiation so it borrows the war scene; an
      ///   Assembly borrows the tavern scene; every other scope (companions, clan lords, or no scope yet) is
      ///   Generic and lets the location decide (Gabriel 2026-08-23).
      /// </summary>
      private static CouncilSceneKind ResolveCouncilSceneKind(CouncilScope? scope) => scope switch {
         CouncilScope.Family => CouncilSceneKind.Family,
         CouncilScope.WarCouncil => CouncilSceneKind.War,
         CouncilScope.Parley => CouncilSceneKind.War,
         CouncilScope.Trial => CouncilSceneKind.War,
         CouncilScope.Assembly => CouncilSceneKind.Assembly,
         _ => CouncilSceneKind.Generic
      };

      /// <summary>
      ///   Maps the engine terrain at the player party's map position to the coarse bucket
      ///   <see cref="CouncilSceneImagePolicy" /> cares about (Gabriel commissioned art only for Desert and
      ///   Steppe; every other TerrainType falls back to Other). Guards a missing map scene or party (Other).
      /// </summary>
      private static CouncilSceneTerrain ResolveCouncilSceneTerrain()
      {
         try
         {
            if (Campaign.Current?.MapSceneWrapper == null || MobileParty.MainParty == null) return CouncilSceneTerrain.Other;

            TerrainType terrain = Campaign.Current.MapSceneWrapper.GetTerrainTypeAtPosition(MobileParty.MainParty.Position);

            return terrain switch {
               TerrainType.Desert => CouncilSceneTerrain.Desert,
               TerrainType.Steppe => CouncilSceneTerrain.Steppe,
               _ => CouncilSceneTerrain.Other
            };
         }
         catch (Exception ex)
         {
            ModLog.Error($"ChatViewModel.ResolveCouncilSceneTerrain failed: {ex.GetType().Name}: {ex.Message}");

            return CouncilSceneTerrain.Other;
         }
      }

      #endregion

      #region Engagements panel (driven by the real resolution ledger)

      /// <summary>
      ///   Rebuilds the Engagements panel from the council's REAL resolution ledger (Tier 1, 2026-08-24). The panel
      ///   now shows exactly the [RESOLUTION] decisions that will actually take effect at the lift, in the order
      ///   raised, rather than a separate LLM re-reading of the transcript that could disagree with them. Called
      ///   synchronously after every <see cref="ProcessCouncilResolutions(System.Collections.Generic.IReadOnlyList{NpcMemoryService.Core.Models.ResolutionProposal})" />
      ///   (already on the main thread), so a decision, or a withdrawal, reaches the panel the same turn it is made
      ///   with no extra model call. A withdrawn motion is dropped by <see cref="CouncilPanelPolicy.ShouldShow" />.
      /// </summary>
      private void RefreshEngagementsFromLedger()
      {
         _engagements.Clear();

         foreach (AssemblyResolutionEntry e in _councilLedger.Entries)
         {
            if (!CouncilPanelPolicy.ShouldShow(e.Status)) continue;

            string subject = SeatNameFor(e.TargetHeroId);
            // Detail is the specific decision ("grant Pravend to Boyd"); Label is a generic "Council pledge" the
            // recorder stamps on every entry, so it is only a last-resort fallback for a blank detail.
            string text = string.IsNullOrWhiteSpace(e.Detail) ? e.Label : e.Detail;

            _engagements.Add(new CouncilEngagementViewModel(subject, text, CouncilPanelPolicy.StatusLabel(e.Status)));
         }

         OnPropertyChanged(nameof(HasEngagements));
         OnPropertyChanged(nameof(ShowEngagementsPlaceholder));
      }

      /// <summary>The seated member's display name for a resolution's target hero id, or an empty string when that seat is not found.</summary>
      private string SeatNameFor(string heroId)
      {
         if (string.IsNullOrEmpty(heroId)) return "";

         foreach (CouncilParticipantViewModel seat in _councilParticipants)
            if (string.Equals(seat.HeroStringId, heroId, StringComparison.Ordinal))
               return seat.Name ?? "";

         return "";
      }

      #endregion

      #region Engagements seal (apply-at-End)

      /// <summary>
      ///   Council apply-at-End (Tier 1, 2026-08-24): seals a first-person memory-of-decision onto the acting
      ///   member for each resolution that actually COMMITTED at the lift, so the member remembers what the council
      ///   settled with them. Sourced from the REAL resolution ledger (the same one <see cref="CouncilLift.Finalize" />
      ///   just committed), never from a separate reading, so what is sealed always matches what took effect. A
      ///   kind whose lift executor already records its own member memory (SwearOath via CommitmentBehavior,
      ///   PledgeAgainst via LaunchPledge) is skipped here to avoid doubling it, and so is a failed motion (the lift
      ///   wrote its own broken-pledge memory), both via <see cref="CouncilPanelPolicy.ShouldSeal" />. Called once
      ///   from <see cref="FinalizeCouncilResolutions" />, AFTER <see cref="CouncilLift.Finalize" /> has moved each
      ///   entry to Applied or Failed, under the same idempotency guard, so it fires once per close.
      /// </summary>
      public void SealCouncilEngagements(NpcMemoryCampaignBehavior behavior, int gameDay)
      {
         try
         {
            if (behavior?.Store == null) return;

            foreach (AssemblyResolutionEntry e in _councilLedger.Entries)
            {
               if (!CouncilPanelPolicy.ShouldSeal(e.Kind, e.Status)) continue;

               // Detail is the specific decision; Label is a generic "Council pledge" fallback for a blank detail.
               string text = string.IsNullOrWhiteSpace(e.Detail) ? e.Label : e.Detail;
               if (string.IsNullOrWhiteSpace(text)) continue;

               // The acting member IS the subject of their own resolution, so the memory is always sealed in the
               // first person on them (onBound: true).
               string summary = EngagementSealText.Summarize(text, true);
               if (string.IsNullOrEmpty(summary)) continue;

               NpcProfile profile = behavior.Store.Get(e.TargetHeroId);
               if (profile == null) continue;

               profile.Events.Add(new NotableEvent(gameDay, NotableEventType.Agreement, summary));
               behavior.Store.Set(profile);
               ModLog.Info($"[ENGAGEMENTS] sealed onto {e.TargetHeroId}: {summary}");
            }
         }
         catch (Exception ex)
         {
            ModLog.Error($"SealCouncilEngagements failed: {ex.GetType().Name}: {ex.Message}");
         }
      }

      #endregion

      #region IRoundTableHost (council seat highlight)

      void IRoundTableHost.SetActiveCouncilSpeaker(ChatSpeaker speaker) => SetActiveCouncilSpeaker(speaker?.Hero?.StringId);

      void IRoundTableHost.ClearActiveCouncilSpeaker() => ClearActiveCouncilSpeaker();

      #endregion

      // ── New council pipeline (2026-08-22): a dedicated ONE-CALL group scene, decoupled from the chat's ──
      // ── anchor + [WITNESS_REACTION] model. Every seated member speaks a real turn (CouncilPromptBuilder ──
      // ── enforces it); the reply is parsed into per-speaker bubbles, live regard shifts, and resolutions. ──

      /// <summary>
      ///   The player's line of a council turn the table answered: into the sitting's record, and counted as a completed
      ///   turn so the seats keep the sitting at close (IAmThePanic, Discord, 14/12/2026: a council left no memory at all).
      /// </summary>
      internal void RecordCouncilPlayerLine(string playerMessage)
      {
         RecordTranscript(true, "You", Hero.MainHero?.StringId, playerMessage);
         CountCompletedPlayerTurn(playerMessage);
      }

      /// <summary>
      ///   Runs ONE council turn as a group scene: builds the dedicated council prompt from the seated roster,
      ///   makes a single LLM call on the prose client, parses the multi-speaker reply, and renders each member's
      ///   contribution as its own bubble (no privileged anchor). Live regard shifts apply on the spot; commitments
      ///   are recorded as resolutions and settled only at the lift. Replaces the old chat-borne council turn.
      /// </summary>
      private async Task RunCouncilTurnAsync(string playerMessage, ChatMessageViewModel placeholder, bool isOpener = false)
      {
         var behavior = NpcMemoryCampaignBehavior.Instance;
         try
         {
            if (behavior?.LlmServices?.LlmClient == null || _councilScope == null)
            {
               ReplacePlaceholder(placeholder, "(The council cannot convene just now.)", MainSpeaker());
               RestoreInputAfterFailedTurn(playerMessage, suppressPlayerLine: isOpener);

               return;
            }

            // A long sitting folds its older lines into a recap first, the player's words with them (Gabriel, 10/11/2026:
            // "la memoire du conseil"); the 1:1 chat's fold, with the council's own pacing.
            // A sitting closed during the fold builds nothing more (lllyx, 28/11/2026).
            if (!isOpener && !await EnsureTranscriptCompressedAsync(CouncilSittingPolicy.Plan)) return;

            CouncilPromptInput input = BuildCouncilPromptInput(playerMessage, isOpener);
            if (input.Roster.Count == 0)
            {
               ReplacePlaceholder(placeholder, "(No one is seated at this council.)", MainSpeaker());
               RestoreInputAfterFailedTurn(playerMessage, suppressPlayerLine: isOpener);

               return;
            }

            // The opener is a synthetic scene-setting cue, carried in the prompt as OpeningCue (a stage
            // direction), never as words the player spoke; the table opens on its own this turn, so the user
            // message is a neutral nudge rather than the cue itself.
            var request = new LlmRequest {
               SystemPrompt = CouncilPromptBuilder.Build(input),
               Messages = new[] {new LlmMessage(MessageRole.User, isOpener ? "(The council convenes; open the sitting.)" : playerMessage)},
               // A multi-speaker scene needs headroom for every member's full turn plus the resolution blocks;
               // council prose runs warm like an ordinary scene, not the interpreter's cold extraction.
               // 3000, the chat's own ceiling (was 1500): a reasoning model spends much of a small budget thinking
               // and the table then says nothing, the envoy's own failure (fkasad, 26/09/2026). A ceiling, not a target.
               Parameters = new LlmParameters {MaxTokens = 3000, Creativity = 0.8f}
            };

            string raw = null;
            string error = null;
            int budgetSeconds = Math.Max(15, ModSettings.LlmResponseTimeoutSeconds) + 10;
            using (var cts = new CancellationTokenSource())
            {
               cts.CancelAfter(TimeSpan.FromSeconds(budgetSeconds));
               try
               {
                  LlmResponse resp = await Task.Run(() => behavior.LlmServices.LlmClient.CompleteAsync(request, cts.Token))
                                               .ConfigureAwait(false);
                  if (resp is {IsSuccess: true}) raw = resp.Content;
                  else error = resp?.ErrorMessage ?? "no result";
               }
               catch (Exception ex) { error = $"{ex.GetType().Name}: {ex.Message}"; }
            }

            // Back on the game's own thread before touching the window or the world. Every other chat path does this
            // after its model call; the council did not, so its bubbles were added and its regard shifts applied from a
            // thread-pool thread while the simulation ran (found building the envoy on the same shape, 25/09/2026).
            await MainThreadDispatcher.SwitchToMainThread();

            if (string.IsNullOrWhiteSpace(raw))
            {
               ModLog.Error($"[COUNCIL] turn failed: {error}");
               ReplacePlaceholder(placeholder, "(The council falls silent; no counsel comes.)", MainSpeaker());
               RestoreInputAfterFailedTurn(playerMessage, suppressPlayerLine: isOpener);

               return;
            }

            (List<string> names, _) = SeatedMembers();
            CouncilParsedResponse parsed = new CouncilResponseParser().Parse(raw, names);

            _messages.Remove(placeholder); // drop the "weighs your words" tile; the parsed scene replaces it

            // The player's line enters the sitting's record before the table's answer to it. It was shown and never recorded,
            // so the next turn's prompt never held what the player had said (Gabriel, 10/11/2026: "la memoire du conseil").
            if (!isOpener) RecordCouncilPlayerLine(playerMessage);

            // Walk the contributions in the model's own order: a scene beat is a narrator hand-off/reaction
            // (no speaker), everything else is a member's turn under their own bubble. This is what gives the
            // flowing "camera": Ajin speaks, a beat turns the floor to Hophtalamos, he speaks, a beat shows
            // Sophia startle, she speaks.
            var rendered = 0;
            foreach (CouncilContribution c in parsed.Contributions)
            {
               if (c == null || string.IsNullOrWhiteSpace(c.Text)) continue;

               if (c.IsScene) AppendNarration(c.Text);
               else RenderCouncilContribution(c.SpeakerName, c.Text);
               rendered++;
            }

            // A reply with nothing at all must not leave the turn blank and silent.
            if (rendered == 0)
               AppendNarrationShown("(The council exchanges glances, but no one speaks.)", CrText.T("{=CR_COUNCIL_NoOneSpeaks}(The council exchanges glances, but no one speaks.)"));

            ApplyCouncilRelationShifts(parsed.RelationShifts, behavior); // live regard, actor-attributed
            ProcessCouncilResolutions(parsed.Resolutions);              // commitments, settled at the lift (also refreshes the Engagements panel from the real ledger)

            ChatManager.ScrollToBottom();
         }
         catch (Exception ex)
         {
            ModLog.Error($"[COUNCIL] RunCouncilTurnAsync failed: {ex.GetType().Name}: {ex.Message}");
            try { ReplacePlaceholder(placeholder, "(The council falls silent.)", MainSpeaker()); }
            catch (Exception inner) { ModLog.Error($"[COUNCIL] placeholder cleanup failed: {inner.Message}"); }
         }
         finally
         {
            IsSendEnabled = true;
         }
      }

      /// <summary>
      ///   What one seat knows, composed the way a private word composes it and budgeted the way Compact is.
      ///
      ///   COMPACT whatever the player's own prompt setting, because the cost here multiplies by the size of
      ///   the table: six seats of Full composition would dwarf the council prompt itself. Which facts survive
      ///   that budget is the packs' own decision (their DropPriority), not a truncation taken here.
      ///
      ///   Never throws. A seat that cannot be composed sits with what it already had — a name, a rank, a
      ///   recall — rather than taking the whole sitting down with it.
      /// </summary>
      private static string ComposeSeatKnowledge(Hero hero, NpcProfile profile)
      {
         if (hero == null) return null;

         try
         {
            EncounterContext context =
               EncounterContextBuilder.KnowledgeContextFor(hero, profile, LeanPromptLevel.Lean);

            (string stable, string volatileText) = NpcKnowledgeFactory.Compose(context);

            return string.Concat(stable, volatileText);
         }
         catch (Exception ex)
         {
            ModLog.Error($"[COUNCIL] knowledge composition failed for {hero.Name}: {ex.GetType().Name}: {ex.Message}");

            return null;
         }
      }

      /// <summary>
      ///   Builds the council prompt input from the seated roster, world state, transcript, and offered kinds.
      ///   On the sitting's OPENING turn (<paramref name="isOpener" />) the message is a scene-setting stage
      ///   direction, so it rides in as <see cref="CouncilPromptInput.OpeningCue" /> and the player line is left
      ///   empty (the table opens on its own); on every later turn it is the player's own spoken line.
      /// </summary>
      private static string SeatKin(Hero seat, List<Hero> seated, List<string> names)
      {
         if (seat == null) return null;
         try
         {
            var ties = new List<TableTie>();
            for (var j = 0; j < seated.Count; j++)
               if (seated[j] != null && seated[j] != seat)
                  ties.Add(new TableTie {Kin = WitnessResolver.KinOf(seated[j], seat), Other = names[j]});
            if (Hero.MainHero != null && Hero.MainHero != seat)
               ties.Add(new TableTie {Kin = WitnessResolver.KinOf(Hero.MainHero, seat), OtherIsPlayer = true});

            return WitnessStandingText.AtTable(ties, seat.IsFemale);
         }
         catch (Exception ex)
         {
            ModLog.Error($"[COUNCIL] kin at the table failed for {seat.Name}: {ex.GetType().Name}: {ex.Message}");

            return null;
         }
      }

      private CouncilPromptInput BuildCouncilPromptInput(string playerMessage, bool isOpener = false)
      {
         var behavior = NpcMemoryCampaignBehavior.Instance;
         (List<string> names, List<string> heroIds) = SeatedMembers();

         var roster = new List<CouncilMemberInput>();
         List<Hero> seatedHeroes = heroIds.Select(id => string.IsNullOrEmpty(id) ? null : Hero.FindFirst(h => h.StringId == id)).ToList();
         for (var i = 0; i < names.Count; i++)
         {
            string heroId = heroIds[i];
            Hero hero = seatedHeroes[i];
            NpcProfile p = string.IsNullOrEmpty(heroId) ? null : behavior?.Store?.Get(heroId);

            roster.Add(new CouncilMemberInput {
               Name = names[i],
               IsFemale = hero?.IsFemale ?? false,
               // races.json (CatWithFourEyes, Discord 26/11/2026; 2.9.0 left it saying man/woman).
               KindNoun = Appearance.RaceLookLoader.KindNounOf(hero),
               // The individual archetype (Trait) carries the character's VOICE and manners (the polite/knightly
               // vs blunt register), exactly as the 1:1 prompt's CHARACTER block does. It must LEAD here: Personality
               // is only culture + rank, and Culture is already rendered as its own clause, so preferring Personality
               // (the old `Personality ?? Trait`) silently dropped every seat's individual voice and let raw culture
               // set the tone -- a courteous lord of a martial culture then turned blunt at the table (player report).
               PersonaLine = p?.Trait ?? p?.Personality,
               RegardTowardPlayer = p?.ReputationWithPlayer ?? 0,
               // Read through EncounterContextBuilder.StationContextFor, the SAME reader a private word uses,
               // and rendered by StationPack itself. The table had no station at all before this.
               StationLine = StationPack.DescribeBriefly(EncounterContextBuilder.StationContextFor(hero)),
               // Who this seat is to the others seated and to the player (fearente, 29/10/2026).
               KinAtTable = SeatKin(hero, seatedHeroes, names),
               // Through the SAME builder the witness path uses, so the private-memory leak guard is inherited
               // rather than re-reasoned. A council is one prompt for the whole table: every seat's recall is
               // read by the voice writing every other seat.
               Memory = BuildWitnessMemory(p, CouncilSeatMemoryEventCap),
               // Composed through the SAME factory a private word uses, at the Compact budget: a table
               // multiplies this by the number of seats. Audience is left unset by KnowledgeContextFor, so
               // Discretion fails closed and nothing held as Secret reaches the room.
               Knowledge = ComposeSeatKnowledge(hero, p),
               Culture = hero?.Culture?.StringId,
               Age = hero != null ? (int?) hero.Age : null, // so a seated child/youth is voiced true to their years
               // Another mod's view of THIS seat (council_seat.txt through cr_patch), resolved here on the game
               // thread with this seat's own variables (tashmetu, 26/09/2026). Null unless a mod contributes one.
               ModderNote = Mapping.CouncilSeatNoteResolver.Resolve(hero, p, names[i])
            });
         }

         IGameStateBridge bridge = behavior?.GameStateBridge;

         return new CouncilPromptInput {
            Roster = roster,
            PlayerLine = isOpener ? string.Empty : playerMessage,
            OpeningCue = isOpener ? playerMessage : null,
            // RaveN017Mod (17/10/2026): the council never carried the Reply Language and opened in English.
            ReplyLanguage = ModSettings.ReplyLanguage,
            PlayerName = Hero.MainHero?.Name?.ToString(),
            Day = bridge?.GetCurrentGameDay(),
            Season = bridge?.GetCalendarDate(),
            Place = Hero.MainHero?.CurrentSettlement?.Name?.ToString(),
            TranscriptSoFar = CouncilTranscriptLines(),
            SittingRecap = CouncilSittingPolicy.Recap(_transcript),
            OfferedResolutionKinds = CurrentOfferedResolutionKinds(),
            TrialCharges = _councilScope == CouncilScope.Trial ? Logic.ArrestPolicy.Describe(Arrests.ArrestBehavior.Instance?.Case?.Charges) : null,
            TrialPresiding = _councilScope == CouncilScope.Trial ? TrialPresidingName() : null,
            // bdionysis80 (Nexus, 10/11/2026): the table insisted the army was starving with full stores, and set a
            // scouting already done. The game's own count of the company, and the tasks held, for every seat.
            CompanyMen = MobileParty.MainParty?.MemberRoster?.TotalManCount,
            // EvilPoptart1987 (14/12/2026): a company that eats nothing was "food for 0 days" (CompanyFood).
            CompanyFoodDays = MobileParty.MainParty == null ? null : Logic.Conditions.CompanyFood.DaysLeft(CompanyFoodNow()),
            CompanyFoodNotRunningDown = MobileParty.MainParty != null && !Logic.Conditions.CompanyFood.RunsDown(CompanyFoodNow()),
            TasksAtHand = Logic.Quests.QuestRepeatPolicy.CouncilLines(Quests.QuestService.HeldQuests(behavior?.Store), bridge?.GetCurrentGameDay() ?? 0)
         };
      }

      private static Logic.Conditions.CompanyFoodFacts CompanyFoodNow()
         => new() {EngineDays = MobileParty.MainParty.GetNumDaysForFoodToLast(), FoodChange = MobileParty.MainParty.FoodChange};

      /// <summary>The liege who presides over the player's trial, by name, or a neutral stand-in.</summary>
      private static string TrialPresidingName()
      {
         string liegeId = Arrests.ArrestBehavior.Instance?.Case?.LiegeId;
         Hero liege = string.IsNullOrEmpty(liegeId) ? null : Hero.FindFirst(h => h != null && h.StringId == liegeId);

         return liege?.Name?.ToString() ?? "the presiding lord";
      }

      /// <summary>
      ///   The sitting's lines still shown whole, as "Name: line" strings (the player is "You"), after any recap
      ///   (CouncilSittingPolicy; Gabriel, 10/11/2026: "la memoire du conseil").
      /// </summary>
      private IReadOnlyList<string> CouncilTranscriptLines() => CouncilSittingPolicy.ShownLines(_transcript);

      /// <summary>The [RESOLUTION] kinds offerable at this council right now (same gate the old chat-flag path used).</summary>
      private IReadOnlyList<string> CurrentOfferedResolutionKinds()
      {
         if (_councilScope == null) return new List<string>();

         return ResolutionOfferingResolver.OfferedKindKeys(_councilScope.Value, _councilParticipants.Count > 0, AnySeatedMemberInPlayerParty(), AnySeatedCompanionOutOfPlayerParty(), PlayerCanAffordStipend(), PlayerCanDeclareWar(), PlayerCanMakePeace(), AnySeatedMemberHasGold(), AnySeatedMemberCanGrantInfluence(), AnySeatedVassalOwnsFief(), AnySeatedCompanionExpellable(), AnySeatedMemberCanPledgeAgainst(), AnySeatedAllyHasMarriageableKin(), AnySeatedTributePayerAvailable(), AnySeatedPrisonerAvailableToRelease(), AnySeatedMemberCanLendTroops(), AnySeatedMemberCanSwearOath(), AnySeatedHostageEligibleRelativeAvailable(), AnySeatedLordCanReceiveTroops(), AnySeatedPactPartnerAvailable(), AnySeatedMemberCanSponsorWard(), AnySeatedLordHasGiveableItem(), AnySeatedMemberCanSupportClaimant());
      }

      /// <summary>Renders one seated member's contribution as its own bubble (all seats equal; no anchor privilege).</summary>
      private void RenderCouncilContribution(string speakerName, string text)
      {
         ChatSpeaker anchor = MainSpeaker();
         if (anchor?.Hero != null && CouncilNameMatches(anchor.Name, speakerName))
         {
            _messages.Add(MakeSpeakerMessage(anchor, text));
            RecordTranscript(false, anchor.Name, anchor.Hero.StringId, text);

            return;
         }

         // Every other seat renders through the existing per-speaker path (resolves its portrait/colour, records
         // the transcript, and mirrors out CrConversation.LineSpoken for TTS).
         AppendWitnessReaction(speakerName, text, recordTranscript: true);
      }

      /// <summary>Tolerant seat-name match (trim, case-insensitive, first-word / substring), mirroring the parser's own resolution.</summary>
      private static bool CouncilNameMatches(string seatName, string spoken)
      {
         if (string.IsNullOrWhiteSpace(seatName) || string.IsNullOrWhiteSpace(spoken)) return false;

         string a = seatName.Trim();
         string b = spoken.Trim();
         if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return true;

         string aFirst = a.Split(' ')[0];
         string bFirst = b.Split(' ')[0];

         return string.Equals(aFirst, bFirst, StringComparison.OrdinalIgnoreCase)
                || a.IndexOf(b, StringComparison.OrdinalIgnoreCase) >= 0
                || b.IndexOf(a, StringComparison.OrdinalIgnoreCase) >= 0;
      }

      /// <summary>Applies the actor-attributed regard shifts a council turn produced: the only immediate effect at the table (deeds wait for the lift).</summary>
      private void ApplyCouncilRelationShifts(IReadOnlyList<CouncilRelationShift> shifts, NpcMemoryCampaignBehavior behavior)
      {
         if (shifts == null || shifts.Count == 0 || behavior?.GameStateBridge == null) return;

         (List<string> names, List<string> heroIds) = SeatedMembers();
         foreach (CouncilRelationShift s in shifts)
         {
            if (s == null || s.Delta == 0) continue;

            int idx = CouncilActorPolicy.ResolveActor(s.Actor, names);
            if (idx < 0 || string.IsNullOrEmpty(heroIds[idx])) continue;

            string heroId = heroIds[idx];
            Hero hero = Hero.FindFirst(h => h.StringId == heroId);
            NpcProfile profile = behavior.Store?.Get(heroId);
            if (hero == null || profile == null) continue;

            var action = new GameAction {
               Type = "change_relation",
               Parameters = new Dictionary<string, string> {["delta"] = s.Delta.ToString()}
            };

            try
            {
               behavior.GameStateBridge.ExecuteAction(action, hero, new ActionContext(profile, null));
               behavior.Store?.Set(profile);
            }
            catch (Exception ex)
            {
               ModLog.Error($"[COUNCIL] regard shift for {names[idx]} failed: {ex.GetType().Name}: {ex.Message}");
            }
         }
      }

   }
}
