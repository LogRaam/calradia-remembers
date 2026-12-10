// Code written by Gabriel Mailhot, 18/10/2026.
// Extension Surface: a letter another mod wrote, delivered as CR's own. tashmetu (Regard and Standing, 18/10/2026): R&S
// has lords invite the player to their towns' tournaments, written as the lord's own letter, but "they still open in the
// plain popup", next to CR's courier window "with its parchment, its hand and the sender's portrait". He asked for "a
// small public way for another mod to deliver a letter from a hero, shown in your letter window": it arrives the way CR's
// letters do (the courier, the window, the letter book), with its body as given, and the sender remembers having written
// it. Gabriel (18/10/2026) took the letter to read first; answer buttons with a callback may come later.
// tashmetu (20/10/2026), with 2.7.17 out: R&S found its letter by sender, day and text, and read PlayerReply by reflection
// every hour, "a public way would keep it from breaking the day your internals change". Since 2.7.19 a letter carries an
// id, the player's reply and his setting it aside are raised as events, and a letter can be asked about by its id.
// tashmetu (08/12/2026): "One of our mods would like lords to write to each other, not only to the player, and those letters
// to be something that can be caught on the road [...] I'd love a door into yours." Gabriel: "go". Since 3.0.1 a letter
// between two characters rides CR's couriers (SendBetween), can be caught (Intercept, or its courier beaten on the map),
// and its arrival or its capture is raised as an event (BetweenLetterBehavior).

#region

using System;
using System.Linq;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Letters;
using CalradiaRemembers.Logic.Letters;
using CalradiaRemembers.Mapping;
using CalradiaRemembers.Storage;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;

#endregion

namespace CalradiaRemembers
{
   /// <summary>Another mod's letters, delivered through CR's courier and letter window.</summary>
   public static class CrLetters
   {
      /// <summary>A letter body longer than this is refused (a letter, not a book; the save keeps every one).</summary>
      public const int MaxBodyLength = Logic.Letters.BetweenLetterPolicy.MaxBodyLength; // one bound for Deliver and SendBetween

      /// <summary>
      ///   Sends <paramref name="body" />, written in full by your mod, from <paramref name="sender" /> to the player. It
      ///   rides with a courier and opens in CR's letter window like CR's own letters; the player may reply, and the
      ///   sender answers in the chat's voice; it stays in the letter book, and the sender remembers having written it.
      ///   False when it is refused: no campaign, no body or one longer than <see cref="MaxBodyLength" />, the player as
      ///   sender, or a sender who cannot write now (a child, a captive, dead or out of the world).
      ///   <paramref name="sourceMod" /> names your mod in CR's log.
      /// </summary>
      public static bool Deliver(Hero sender, string body, string sourceMod) => DeliverWithId(sender, body, sourceMod) != null;

      /// <summary>
      ///   As <see cref="Deliver" />, and returns the letter's id (null when it is refused), to ask about it later
      ///   (<see cref="GetStatus" />, <see cref="GetReply" />) and to know it again in <see cref="Replied" /> and
      ///   <see cref="SetAside" />. Since 2.7.19. Names no Calradia Remembers type.
      /// </summary>
      public static string DeliverWithId(Hero sender, string body, string sourceMod)
      {
         string from = string.IsNullOrWhiteSpace(sourceMod) ? "another mod" : sourceMod.Trim();
         BannerlordNpcMemoryStore store = NpcMemoryCampaignBehavior.Instance?.Store;
         if (store == null || sender == null || sender == Hero.MainHero || string.IsNullOrWhiteSpace(body) || body.Length > MaxBodyLength)
         {
            ModLog.Info($"[LETTER] {from}: a letter from {sender?.Name} refused (no campaign, the player as sender, or no body / one over {MaxBodyLength} chars).");

            return null;
         }

         if (!ActionGate.Allows(sender, Logic.ActionKind.Letter, log: true)) return null;

         NpcProfile profile = store.Get(sender.StringId) ?? HeroProfileMapper.FromHero(sender);
         var today = (int) CampaignTime.Now.ToDays;
         string id = Guid.NewGuid().ToString("N");
         profile.SentLetters.Add(new PendingLetter {
            Id = id,
            SenderId = sender.StringId,
            SenderName = sender.Name?.ToString(),
            Reason = LetterReason.FromAnotherMod,
            Content = body.Trim(),
            SentOnDay = today,
            DispatchDay = today,
            DeliveryDay = today + LetterGenerationService.ComputeDeliveryDays(sender),
            IsDelivered = false
         });
         store.Set(profile);
         ModLog.Info($"[LETTER] {from}: a letter from {sender.Name} queued ({id}); the courier rides out day {today}.");

         return id;
      }

      /// <summary>
      ///   The player sealed a reply to one of your letters: its id, its sender, and the reply's text. Raised for every mod's
      ///   letters: keep the ids <see cref="DeliverWithId" /> gave you and ignore the others. Since 2.7.19. Names no
      ///   Calradia Remembers type.
      /// </summary>
      public static event Action<string, Hero, string> Replied;

      /// <summary>
      ///   The player read one of your letters and set it aside without replying (the window's acknowledge): its id and its
      ///   sender. Raised once per letter. Since 2.7.19. Names no Calradia Remembers type.
      /// </summary>
      public static event Action<string, Hero> SetAside;

      /// <summary>
      ///   What has become of the letter with this id: "on_the_road", "lost" (its courier was lost; CR sends it again),
      ///   "delivered", "set_aside", "answered", or "unknown" when no letter has this id. Since 2.7.19. Names no Calradia
      ///   Remembers type.
      /// </summary>
      public static string GetStatus(string letterId)
      {
         BetweenLetter between = BetweenLetterBehavior.Instance?.Find(letterId);
         if (between != null)
            return ModLetterStatusPolicy.Of(new ModLetterFacts {
               IsDelivered = between.DeliveredOnDay != null, IsIntercepted = between.InterceptedOnDay != null, IsUndeliverable = between.UndeliverableOnDay != null
            });

         PendingLetter l = Find(letterId);

         return ModLetterStatusPolicy.Of(l == null ? null : new ModLetterFacts
         {
            IsDelivered = l.IsDelivered, IsLost = l.IsLost, HasReply = !string.IsNullOrWhiteSpace(l.PlayerReply), SetAside = l.SetAside, InBox = l.InBox
         });
      }

      /// <summary>The text of the player's reply to the letter with this id, or null when there is none. Since 2.7.19. Names no Calradia Remembers type.</summary>
      public static string GetReply(string letterId)
      {
         string reply = Find(letterId)?.PlayerReply;

         return string.IsNullOrWhiteSpace(reply) ? null : reply;
      }

      private static PendingLetter Find(string letterId)
      {
         BannerlordNpcMemoryStore store = NpcMemoryCampaignBehavior.Instance?.Store;
         if (store == null || string.IsNullOrWhiteSpace(letterId)) return null;

         return store.ListIds().Select(store.Get).Where(p => p?.SentLetters != null)
                     .SelectMany(p => p.SentLetters).FirstOrDefault(l => l.Id == letterId);
      }

      /// <summary>
      ///   Sends <paramref name="body" />, written in full by your mod, from <paramref name="sender" /> to <paramref name="recipient" />,
      ///   neither of them the player. A courier in the sender's colours carries it on the map, at CR's couriers' speed, and
      ///   bandits may catch it as they catch CR's (unless the player turned Invulnerable Couriers on); with no land route, or
      ///   a sender with no clan or no place, it arrives on the courier's day with no rider. On arrival the recipient remembers
      ///   receiving it; the sender remembers writing it from the moment it leaves. Returns its id for <see cref="GetStatus" />,
      ///   <see cref="GetCourierParty" />, <see cref="Intercept" />, <see cref="Delivered" /> and <see cref="Intercepted" />; null
      ///   when refused (logged): no campaign, the player as one of the two, the same character twice, no body or one longer
      ///   than <see cref="MaxBodyLength" />, a sender who cannot write now or a recipient who cannot receive. Since 3.0.1. Names
      ///   no Calradia Remembers type.
      /// </summary>
      public static string SendBetween(Hero sender, Hero recipient, string body, string sourceMod)
         => BetweenLetterBehavior.Instance?.Send(sender, recipient, body, sourceMod, null);

      /// <summary>
      ///   As <see cref="SendBetween" />, with no rider on the map: it arrives <paramref name="days" /> days on (0 to 60), for a mod
      ///   that puts its own rider on the map and calls <see cref="Intercept" /> if it is caught. Since 3.0.1.
      /// </summary>
      public static string SendBetweenInDays(Hero sender, Hero recipient, string body, string sourceMod, int days)
         => BetweenLetterBehavior.Instance?.Send(sender, recipient, body, sourceMod, days);

      /// <summary>
      ///   The courier party carrying the letter <see cref="SendBetween" /> gave this id, to be chased; null when no rider
      ///   carries it (none could ride, it was sent in days, or it has arrived or been caught). The party is replaced by a new
      ///   one around every save (couriers are never saved): ask again rather than keeping it. Since 3.0.1.
      /// </summary>
      public static MobileParty GetCourierParty(string letterId) => BetweenLetterBehavior.Instance?.CourierOf(letterId);

      /// <summary>
      ///   Takes the letter <see cref="SendBetween" /> gave this id on the road: it never arrives and is never sent again, its
      ///   status becomes "intercepted", neither the sender nor the recipient remembers it delivered, and
      ///   <paramref name="byHero" /> remembers having read it (the player has no memory; null: taken by no one in particular).
      ///   Raises <see cref="Intercepted" />. CR's courier secrets do not react: what follows is your mod's. Not stopped by
      ///   Invulnerable Couriers, which only keeps bandits off. False when no letter with this id is on the road. Since 3.0.1.
      /// </summary>
      public static bool Intercept(string letterId, Hero byHero)
         => BetweenLetterBehavior.Instance?.Intercept(letterId, byHero, "CrLetters.Intercept") == true;

      /// <summary>
      ///   A letter sent with <see cref="SendBetween" /> reached its recipient: its id, the sender and the recipient. Raised
      ///   for every mod's letters: keep your ids. Since 3.0.1. Names no Calradia Remembers type.
      /// </summary>
      public static event Action<string, Hero, Hero> Delivered;

      /// <summary>
      ///   A letter sent with <see cref="SendBetween" /> was taken on the road: its id, and who took it (the player's hero when
      ///   they beat the courier; null when a band caught it, or <see cref="Intercept" /> named no one). Since 3.0.1.
      /// </summary>
      public static event Action<string, Hero> Intercepted;

      // The letter window's notices (Letters.ModLetterNotices), connected by the submodule at load.
      internal static void OnReplied(PendingLetter letter) => Raise(Replied, d => d(letter.Id, SenderOf(letter), letter.PlayerReply), letter?.Id, "Replied");

      internal static void OnSetAside(PendingLetter letter) => Raise(SetAside, d => d(letter.Id, SenderOf(letter)), letter?.Id, "SetAside");

      // BetweenLetterBehavior's notices.
      internal static void OnBetweenDelivered(string id, Hero sender, Hero recipient) => Raise(Delivered, d => d(id, sender, recipient), id, "Delivered");

      internal static void OnBetweenIntercepted(string id, Hero byHero) => Raise(Intercepted, d => d(id, byHero), id, "Intercepted");

      private static Hero SenderOf(PendingLetter letter) => Hero.FindFirst(h => h.StringId == letter.SenderId);

      // Each subscriber under its own guard: one that throws must not keep the others from hearing it, nor break the window.
      private static void Raise<T>(T handlers, Action<T> call, string letterId, string name) where T : Delegate
      {
         if (handlers == null || letterId == null) return;
         foreach (Delegate d in handlers.GetInvocationList())
            try { call((T) d); }
            catch (Exception ex) { ModLog.Error($"[LETTER] a {name} subscriber ({d.Method.DeclaringType?.FullName}) threw: {ex.GetType().Name}: {ex.Message}"); }
      }
   }
}
