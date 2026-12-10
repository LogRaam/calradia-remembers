// Code written by Gabriel Mailhot, 09/12/2026.
// Letters between two characters, neither of them the player, carried by CR's couriers (CrLetters.SendBetween). tashmetu
// (Discord, 08/12/2026): "One of our mods would like lords to write to each other, not only to the player, and those letters to
// be something that can be caught on the road. Your couriers and letter book already do the hard part, so rather than building
// a second postal system beside yours, I'd love a door into yours." Gabriel (08/12/2026): "go".
//
//   - A letter rides with a courier in the sender's colours, from where the sender is to wherever the recipient goes, with the
//     couriers' own speed, bandit rolls, rations and Invulnerable Couriers switch (CourierService's between-letter steps).
//     With no land route, no clan or no place for the sender, or when the mod asks for a delay of its own, it arrives on its
//     day with no rider.
//   - The sender remembers writing it from the moment it leaves; the recipient remembers receiving it on arrival.
//   - Taken on the road (CrLetters.Intercept, or its courier beaten on the map): it never arrives, is never sent again, and
//     whoever took it remembers reading it. CR's courier secrets do not react: the sending mod decides, through the event
//     (the defaults built before tashmetu answered, 08/12/2026).
//   - Kept in its own save key (additive); a finished letter is forgotten BetweenLetterPolicy.KeepDays later.
//   - Couriers are never in the save (TransientPartyRegistry takes them off before it): after a save the registry puts one back
//     where it stood; after a load it is sent again from the last place it was seen.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic;
using CalradiaRemembers.Logic.Letters;
using CalradiaRemembers.Mapping;
using CalradiaRemembers.Storage;
using CalradiaRemembers.Travel;
using Newtonsoft.Json;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;

#endregion

namespace CalradiaRemembers.Letters
{
   /// <summary>One letter between two characters, as the save keeps it.</summary>
   public sealed class BetweenLetter
   {
      /// <summary>The id CrLetters.SendBetween returned.</summary>
      public string Id { get; set; }

      /// <summary>The mod that sent it, for CR's log.</summary>
      public string SourceMod { get; set; }

      /// <summary>The sender's StringId and name.</summary>
      public string SenderId { get; set; }

      /// <summary>The sender's name when it was sent.</summary>
      public string SenderName { get; set; }

      /// <summary>The recipient's StringId.</summary>
      public string RecipientId { get; set; }

      /// <summary>The recipient's name when it was sent.</summary>
      public string RecipientName { get; set; }

      /// <summary>The body, as the mod wrote it.</summary>
      public string Body { get; set; }

      /// <summary>The day it left.</summary>
      public int SentOnDay { get; set; }

      /// <summary>The day it is due.</summary>
      public int DeliveryDay { get; set; }

      /// <summary>A courier carries it on the map (false: the mod chose a delay and rides its own rider, or no rider could ride).</summary>
      public bool RidesOnMap { get; set; }

      /// <summary>The courier party's StringId while one rides; stale after a load until it is sent again.</summary>
      public string CourierPartyId { get; set; }

      /// <summary>Where the courier was last seen, to send it again from there after a load.</summary>
      public float? LastX { get; set; }

      /// <summary>Where the courier was last seen (the other coordinate).</summary>
      public float? LastY { get; set; }

      /// <summary>The day it reached the recipient.</summary>
      public int? DeliveredOnDay { get; set; }

      /// <summary>The day it was taken on the road.</summary>
      public int? InterceptedOnDay { get; set; }

      /// <summary>Who took it (a StringId), null for bandits or no one in particular.</summary>
      public string InterceptedById { get; set; }

      /// <summary>The day it turned out undeliverable (the recipient died or left the world on the way).</summary>
      public int? UndeliverableOnDay { get; set; }

      /// <summary>The player took it, so it opens in the letter window once the map is quiet.</summary>
      public bool TakenByPlayer { get; set; }

      /// <summary>The player has had it shown in the letter window.</summary>
      public bool ShownToPlayer { get; set; }

      /// <summary>The day it ended, whichever way: null while it is on the road.</summary>
      [JsonIgnore]
      public int? EndedOnDay => DeliveredOnDay ?? InterceptedOnDay ?? UndeliverableOnDay;

      /// <summary>Still on the road.</summary>
      [JsonIgnore]
      public bool OnTheRoad => EndedOnDay == null;
   }

   /// <summary>Sends, carries, delivers and lets be caught the letters between two characters (CrLetters.SendBetween).</summary>
   public sealed class BetweenLetterBehavior : CampaignBehaviorBase
   {
      private const string SaveKey = "CR_BetweenLetters_v1bytes";

      /// <summary>The couriers' role in <see cref="TransientPartyRegistry" />.</summary>
      internal const string CourierRole = "letters.between";

      public static BetweenLetterBehavior Instance { get; private set; }

      private List<BetweenLetter> _letters = new();

      public BetweenLetterBehavior()
      {
         Instance = this;
      }

      private static int Today => (int) CampaignTime.Now.ToDays;

      /// <summary>Every letter kept, for diagnostics and cr.test all.</summary>
      internal IReadOnlyList<BetweenLetter> Letters => _letters;

      public override void RegisterEvents()
      {
         CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, OnDailyTick);
         CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, ShowWhatThePlayerTook);
         CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, _ => SendRidersAgain());
      }

      public override void SyncData(IDataStore dataStore)
      {
         if (dataStore.IsSaving)
         {
            byte[] bytes;
            try { bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(_letters, Formatting.None)); }
            catch (Exception ex)
            {
               ModLog.Error($"[LETTER-BETWEEN] serialize failed, persisting nothing this save. {ex.GetType().Name}: {ex.Message}");
               bytes = Encoding.UTF8.GetBytes("[]");
            }

            try { dataStore.SyncData(SaveKey, ref bytes); }
            catch (Exception ex) { ModLog.Error($"[LETTER-BETWEEN] save failed: {ex.GetType().Name}: {ex.Message}"); }

            return;
         }

         byte[] loaded = null;
         try { dataStore.SyncData(SaveKey, ref loaded); }
         catch
         {
            /* key absent in older saves */
         }

         if (loaded is not {Length: > 0}) return;

         try
         {
            _letters = JsonConvert.DeserializeObject<List<BetweenLetter>>(Encoding.UTF8.GetString(loaded)) ?? new List<BetweenLetter>();
         }
         catch (Exception ex)
         {
            _letters = new List<BetweenLetter>();
            ModLog.Error($"[LETTER-BETWEEN] load failed, letters dropped for this load. {ex.GetType().Name}: {ex.Message}");
         }
      }

      /// <summary>
      ///   Sends a letter from <paramref name="sender" /> to <paramref name="recipient" />. With <paramref name="days" /> null a
      ///   courier rides on the map (or, when none can, it arrives on the courier's day); with days set no rider rides and it
      ///   arrives that many days on. Returns the id, or null when refused (logged).
      /// </summary>
      internal string Send(Hero sender, Hero recipient, string body, string sourceMod, int? days)
      {
         string from = string.IsNullOrWhiteSpace(sourceMod) ? "another mod" : sourceMod.Trim();
         BannerlordNpcMemoryStore store = NpcMemoryCampaignBehavior.Instance?.Store;
         string text = body?.Trim() ?? "";
         bool both = sender != null && recipient != null;
         string refusal = BetweenLetterPolicy.RefusalOf(new BetweenLetterRequest {
            HasCampaign = store != null && Campaign.Current != null,
            HasBoth = both,
            PlayerIsOne = sender == Hero.MainHero || recipient == Hero.MainHero,
            SameCharacter = both && sender == recipient,
            BodyLength = text.Length,
            SenderMayWrite = sender != null && ActionGate.Allows(sender, ActionKind.Letter, log: true),
            RecipientMayReceive = recipient != null && CourierService.CanReceiveLetter(recipient)
         });
         if (refusal != null)
         {
            ModLog.Info($"[LETTER-BETWEEN] {from}: a letter from {sender?.Name} to {recipient?.Name} refused: {refusal}.");

            return null;
         }

         int today = Today;
         var letter = new BetweenLetter {
            Id = Guid.NewGuid().ToString("N"),
            SourceMod = from,
            SenderId = sender.StringId,
            SenderName = sender.Name?.ToString(),
            RecipientId = recipient.StringId,
            RecipientName = recipient.Name?.ToString(),
            Body = text,
            SentOnDay = today,
            DeliveryDay = today + (days is int d ? BetweenLetterPolicy.ClampDays(d) : LetterGenerationService.ComputeDeliveryDays(sender)),
            RidesOnMap = days == null
         };
         _letters.Add(letter);

         // raphareish (24/09/2026): the sender remembers writing from the moment it leaves, whatever becomes of it.
         Remember(store, sender, BetweenLetterPolicy.SenderMemory(Label(recipient), text));
         if (letter.RidesOnMap && SpawnCourier(letter, sender, recipient, null) == null) letter.RidesOnMap = false;
         ModLog.Info($"[LETTER-BETWEEN] {from}: {sender.Name} -> {recipient.Name} ({letter.Id}), due day {letter.DeliveryDay}, "
                     + (letter.RidesOnMap ? $"courier '{letter.CourierPartyId}'." : "no rider."));

         return letter.Id;
      }

      /// <summary>The letter with this id, or null (never sent through SendBetween, or forgotten).</summary>
      internal BetweenLetter Find(string id) => string.IsNullOrWhiteSpace(id) ? null : _letters.FirstOrDefault(l => l.Id == id);

      /// <summary>The courier carrying the letter with this id, or null (no rider, or it ended).</summary>
      internal MobileParty CourierOf(string id)
      {
         BetweenLetter letter = Find(id);

         return letter is {OnTheRoad: true} ? CourierService.FindBetweenCourier(letter.CourierPartyId) : null;
      }

      /// <summary>
      ///   Takes the letter on the road: it never arrives, and <paramref name="byHero" /> (null for bandits or no one in
      ///   particular) remembers reading it. False when no letter with this id is on the road. <paramref name="how" /> is for the log.
      /// </summary>
      internal bool Intercept(string id, Hero byHero, string how)
      {
         BetweenLetter letter = Find(id);
         if (letter is not {OnTheRoad: true}) return false;

         MobileParty courier = CourierService.FindBetweenCourier(letter.CourierPartyId);
         letter.InterceptedOnDay = Today;
         letter.InterceptedById = byHero?.StringId;
         letter.TakenByPlayer = byHero == Hero.MainHero;
         letter.CourierPartyId = null;
         if (courier != null) CourierService.RetireBetweenCourier(courier);

         BannerlordNpcMemoryStore store = NpcMemoryCampaignBehavior.Instance?.Store;
         if (byHero != null && byHero != Hero.MainHero)
            Remember(store, byHero, BetweenLetterPolicy.ReaderMemory(new BetweenLetterNames {Sender = letter.SenderName, Recipient = letter.RecipientName}, letter.Body));
         ModLog.Info($"[LETTER-BETWEEN] {letter.SourceMod}: {letter.SenderName} -> {letter.RecipientName} ({letter.Id}) taken on the road "
                     + $"by {byHero?.Name?.ToString() ?? "bandits / no one"} ({how}).");
         ModLetterNotices.BetweenIntercepted?.Invoke(letter.Id, byHero);

         return true;
      }

      /// <summary>
      ///   CourierService's hourly step for each courier: true when <paramref name="courier" /> carries one of these letters
      ///   (then handled here: delivered on arrival, or its letter ended when the recipient can no longer receive it).
      /// </summary>
      internal bool OnCourierHour(MobileParty courier)
      {
         string partyId = courier?.StringId;
         BetweenLetter letter = partyId == null ? null : _letters.FirstOrDefault(l => l.OnTheRoad && l.CourierPartyId == partyId);
         if (letter == null) return false;

         Vec2 at = courier.GetPosition2D;
         letter.LastX = at.x;
         letter.LastY = at.y;
         Hero recipient = HeroById(letter.RecipientId);
         if (!CourierService.CanReceiveLetter(recipient))
         {
            Undeliverable(letter);

            return true;
         }

         if (CourierService.BetweenCourierArrived(courier, recipient)) Deliver(letter);

         return true;
      }

      /// <summary>The live couriers join CourierService's set again (it clears it at session launch).</summary>
      internal void ReadoptCouriers()
      {
         foreach (BetweenLetter letter in _letters.Where(l => l.OnTheRoad && CourierService.FindBetweenCourier(l.CourierPartyId) != null))
            CourierService.AdoptBetweenCourier(letter.CourierPartyId);
      }

      /// <summary>cr.test letters_between: hands the letter over now, as an arriving courier does.</summary>
      internal void DeliverNowForDiagnostics(string id)
      {
         BetweenLetter letter = Find(id);
         if (letter is {OnTheRoad: true}) Deliver(letter);
      }

      /// <summary>cr.test letters_between: the letter goes, as if it had never been sent (its courier too).</summary>
      internal void ForgetForDiagnostics(string id)
      {
         BetweenLetter letter = Find(id);
         if (letter == null) return;

         MobileParty courier = CourierService.FindBetweenCourier(letter.CourierPartyId);
         if (courier != null) CourierService.RetireBetweenCourier(courier);
         _letters.Remove(letter);
      }

      /// <summary>
      ///   The letter as the letter window shows it to the player who took it: a copy, kept nowhere, so it joins no
      ///   correspondence and no letter box (cr.test letters_between reads it too).
      /// </summary>
      internal static PendingLetter AsShown(BetweenLetter letter)
         => letter == null
            ? null
            : new PendingLetter {
               Id = letter.Id, SenderId = letter.SenderId, SenderName = letter.SenderName, Content = letter.Body, SentOnDay = letter.SentOnDay,
               DispatchDay = letter.SentOnDay, DeliveryDay = letter.DeliveryDay, Reason = LetterReason.FromAnotherMod, IsDelivered = true
            };

      #region private

      /// <summary>
      ///   tashmetu (08/12/2026): a letter the player took "in your letter window as a letter read, not addressed to them".
      ///   Opened on the first quiet hour on the map after the fight, one at a time, never over a menu, a mission or another
      ///   letter.
      /// </summary>
      private void ShowWhatThePlayerTook()
      {
         try
         {
            BetweenLetter taken = _letters.FirstOrDefault(l => l.TakenByPlayer && !l.ShownToPlayer);
            if (taken == null || !LetterBox.OnTheMap() || LetterWindowManager.IsOpen
                || TaleWorlds.CampaignSystem.Encounters.PlayerEncounter.Current != null) return;

            taken.ShownToPlayer = true;
            ModLog.Info($"[LETTER-BETWEEN] the player reads the letter they took: {taken.SenderName} -> {taken.RecipientName} ({taken.Id}).");
            LetterWindowManager.OpenCaught(AsShown(taken), HeroById(taken.SenderId), taken.RecipientName);
         }
         catch (Exception ex)
         {
            ModLog.Error($"[LETTER-BETWEEN] showing a taken letter failed: {ex.GetType().Name}: {ex.Message}");
         }
      }

      private void OnDailyTick()
      {
         try
         {
            int today = Today;
            foreach (BetweenLetter letter in _letters.Where(l => l.OnTheRoad).ToList())
            {
               Hero recipient = HeroById(letter.RecipientId);
               if (!CourierService.CanReceiveLetter(recipient))
               {
                  Undeliverable(letter);

                  continue;
               }

               MobileParty courier = CourierService.FindBetweenCourier(letter.CourierPartyId);
               if (letter.RidesOnMap && courier == null && !string.IsNullOrEmpty(letter.CourierPartyId))
               {
                  // The courier vanished with no loss reported (starved off the map, a mod removed it): the letter is not
                  // lost for that, it arrives on its day.
                  ModLog.Info($"[LETTER-BETWEEN] the courier of {letter.Id} is gone with no loss reported: the letter arrives on its day.");
                  letter.CourierPartyId = null;
                  letter.RidesOnMap = false;
               }

               if (BetweenLetterPolicy.DueByDate(new BetweenLetterTiming {Today = today, DeliveryDay = letter.DeliveryDay, RidesOnMap = courier != null}))
               {
                  Deliver(letter);

                  continue;
               }

               if (courier != null) CourierService.SteerBetweenCourier(courier, recipient);
            }

            int forgotten = _letters.RemoveAll(l => BetweenLetterPolicy.MayForget(today, l.EndedOnDay));
            if (forgotten > 0) ModLog.Info($"[LETTER-BETWEEN] {forgotten} finished letter(s) forgotten after {BetweenLetterPolicy.KeepDays} days.");
         }
         catch (Exception ex)
         {
            ModLog.Error($"[LETTER-BETWEEN] daily tick failed: {ex.GetType().Name}: {ex.Message}");
         }
      }

      /// <summary>After a load, every courier still owed rides again from where it was last seen (couriers are never saved).</summary>
      private void SendRidersAgain()
      {
         foreach (BetweenLetter letter in _letters.Where(l => l.OnTheRoad && l.RidesOnMap))
         {
            if (CourierService.FindBetweenCourier(letter.CourierPartyId) != null) continue;

            Hero sender = HeroById(letter.SenderId);
            Hero recipient = HeroById(letter.RecipientId);
            Vec2? at = letter.LastX is float x && letter.LastY is float y ? new Vec2(x, y) : (Vec2?) null;
            letter.CourierPartyId = null;
            if (SpawnCourier(letter, sender, recipient, at) == null) letter.RidesOnMap = false;
         }
      }

      private MobileParty SpawnCourier(BetweenLetter letter, Hero sender, Hero recipient, Vec2? at)
      {
         MobileParty courier = CourierService.SpawnBetweenCourier(sender, recipient, at);
         if (courier == null) return null;

         letter.CourierPartyId = courier.StringId;
         string letterId = letter.Id;
         TransientPartyRegistry.Instance?.Track(courier, CourierRole, letterId,
            onDestroyed: (party, destroyer) => OnCourierDestroyed(letterId, party, destroyer),
            onRestore: pos => Restore(letterId, pos));

         return courier;
      }

      /// <summary>After a save: the courier the registry took off the map is put back where it stood.</summary>
      private MobileParty Restore(string letterId, Vec2 at)
      {
         BetweenLetter letter = Find(letterId);
         if (letter == null) return null;

         CourierService.ForgetBetweenCourier(letter.CourierPartyId);
         letter.CourierPartyId = null;
         if (!letter.OnTheRoad) return null;

         MobileParty again = CourierService.SpawnBetweenCourier(HeroById(letter.SenderId), HeroById(letter.RecipientId), at);
         if (again == null)
         {
            letter.RidesOnMap = false;

            return null;
         }

         letter.CourierPartyId = again.StringId;

         return again;
      }

      /// <summary>
      ///   The courier was truly destroyed: beaten by the player or a lord's party, or caught by a band (CourierService's
      ///   waylay destroys it itself, so then there is no destroyer and the letter reads as taken by bandits).
      /// </summary>
      private void OnCourierDestroyed(string letterId, MobileParty party, PartyBase destroyer)
      {
         CourierService.ForgetBetweenCourier(party?.StringId);
         BetweenLetter letter = Find(letterId);
         if (letter is not {OnTheRoad: true}) return;

         // The engine raises MobilePartyDestroyed BEFORE RemoveParty (DestroyPartyAction, 1.5.7): the party is still active
         // here, so Intercept must not find it and disband it a second time inside its own destruction.
         letter.CourierPartyId = null;
         Hero by = destroyer?.MobileParty == MobileParty.MainParty ? Hero.MainHero : destroyer?.LeaderHero ?? destroyer?.Owner;
         if (by?.Clan?.IsBanditFaction == true) by = null;
         Intercept(letterId, by, destroyer == null ? "caught by a band" : $"courier beaten by {destroyer.Name}");
      }

      private void Deliver(BetweenLetter letter)
      {
         MobileParty courier = CourierService.FindBetweenCourier(letter.CourierPartyId);
         letter.DeliveredOnDay = Today;
         letter.CourierPartyId = null;
         if (courier != null) CourierService.RetireBetweenCourier(courier);

         Hero sender = HeroById(letter.SenderId);
         Hero recipient = HeroById(letter.RecipientId);
         Remember(NpcMemoryCampaignBehavior.Instance?.Store, recipient, BetweenLetterPolicy.RecipientMemory(sender != null ? Label(sender) : letter.SenderName, letter.Body));
         ModLog.Info($"[LETTER-BETWEEN] {letter.SourceMod}: {letter.SenderName} -> {letter.RecipientName} ({letter.Id}) delivered.");
         ModLetterNotices.BetweenDelivered?.Invoke(letter.Id, sender, recipient);
      }

      private void Undeliverable(BetweenLetter letter)
      {
         MobileParty courier = CourierService.FindBetweenCourier(letter.CourierPartyId);
         letter.UndeliverableOnDay = Today;
         letter.CourierPartyId = null;
         if (courier != null) CourierService.RetireBetweenCourier(courier);
         ModLog.Info($"[LETTER-BETWEEN] {letter.SourceMod}: {letter.SenderName} -> {letter.RecipientName} ({letter.Id}) undeliverable: the recipient can no longer receive it.");
      }

      private static void Remember(BannerlordNpcMemoryStore store, Hero hero, string text)
      {
         if (store == null || hero == null || hero == Hero.MainHero) return;

         NpcProfile profile = store.Get(hero.StringId) ?? HeroProfileMapper.FromHero(hero);
         profile.Events.Add(new NotableEvent(Today, NotableEventType.Other, text));
         store.Set(profile);
      }

      private static string Label(Hero hero)
         => HeroLabel.Describe(new HeroLabel.HeroNaming {Name = hero?.Name?.ToString(), ClanName = hero?.Clan?.Name?.ToString()});

      private static Hero HeroById(string id) => string.IsNullOrEmpty(id) ? null : Hero.FindFirst(h => h.StringId == id);

      #endregion
   }
}
