// Code written by Gabriel Mailhot, 02/06/2026.
// Sprint 12b: NPC-initiated letter correspondence — daily delivery check.

#region

using System.Linq;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Letters;
using CalradiaRemembers.Storage;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;

#endregion

namespace CalradiaRemembers.Letters
{
    /// <summary>
    ///   Runs on every daily tick, scans all NPC profiles for letters whose
    ///   <see cref="PendingLetter.DeliveryDay" /> has passed, and shows one popup
    ///   per tick via <see cref="LetterPopupManager" />. One letter per day prevents
    ///   the player from being overwhelmed after a long absence.
    /// </summary>
    public static class LetterDeliveryService
    {
        /// <summary>
        ///   Drops every letter due by date that only talks, when its sender is near enough to the player to talk instead
        ///   (Gabriel, 15/12/2026: a letter covers distance). Returns how many were dropped; the caller saves.
        /// </summary>
        internal static int DropNearTalkers(NpcProfile profile, Hero sender, int today)
        {
            if (profile?.SentLetters == null || sender == null) return 0;

            var dropped = 0;
            foreach (PendingLetter l in profile.SentLetters)
            {
                if (l.IsDelivered || l.IsLost || !string.IsNullOrEmpty(l.CourierPartyId) || l.DeliveryDay > today) continue;
                if (!HeroProximity.DropsAsNear(l, sender, "at delivery")) continue;

                l.IsLost = true;
                dropped++;
            }

            return dropped;
        }

        public static void CheckDeliveries(BannerlordNpcMemoryStore store, int today)
        {
            if (store == null) return;

            // 2.1 (courier audit): release any orphaned NPC->player reply courier (vanished party, or a player
            // unreachable past the deadline) so its letter falls through to the date-based delivery below, instead
            // of hanging on a stuck CourierPartyId forever. Symmetric to TickCouriers for the player->NPC direction.
            CourierService.TickReplyCouriers(store, today);

            // Courier audit (island report): NEVER deliver while the player is at sea — no courier can meet
            // a ship, so the date fallback must not pretend one did. Nothing is marked: every due letter
            // stays a candidate and lands on the first daily tick the player is ashore past its delivery day.
            if (LetterDeliveryPolicy.ShouldHoldDeliveryAtSea(MobileParty.MainParty?.IsCurrentlyAtSea == true)) return;

            foreach (string id in store.ListIds())
            {
                NpcProfile profile = store.Get(id);
                if (profile?.SentLetters == null || profile.SentLetters.Count == 0) continue;

                // A longing/loneliness letter must not reach the player while its sender is standing beside them
                // (the "she wrote she misses me while riding in my own party" report): this date-based fallback
                // otherwise delivered it regardless of proximity, defeating the courier deferral. A divorce letter
                // is always delivered, near or not, so the player is never blindsided by an unfolding divorce.
                Hero sender = Hero.FindFirst(h => h != null && h.StringId == id);

                // 1.3 (courier audit): the date-based fallback must honour the same "a letter dies with its
                // author" rule the courier dispatch does. A letter whose sender has since died is marked lost, not
                // delivered as though written from beyond the grave.
                if (sender is not {IsAlive: true})
                {
                    var lostAny = false;
                    foreach (PendingLetter l in profile.SentLetters)
                        if (!l.IsDelivered && !l.IsLost) { l.IsLost = true; lostAny = true; }
                    if (lostAny) store.Set(profile);

                    continue;
                }

                if (DropNearTalkers(profile, sender, today) > 0) store.Set(profile);

                bool near = HeroProximity.IsNearPlayer(sender);

                // Skip letters that have an active reply courier — the courier handles delivery.
                // Never deliver a blank letter: an in-flight placeholder whose LLM call failed or was
                // interrupted mid-session keeps Content null, and delivering it showed the player
                // "(The letter is blank.)". A letter with no body is not ready, so it is not due.
                var candidates = profile.SentLetters
                    .Where(l => !l.IsDelivered && !l.IsLost
                             && LetterEnvelopePolicy.IsReadyToDeliver(l) // an envelope is ready unwritten
                             && string.IsNullOrEmpty(l.CourierPartyId)
                             && l.DeliveryDay <= today
                             && !LetterDeliveryPolicy.ShouldDeferDelivery(l.Reason, near))
                    .ToList();

                if (candidates.Count == 0) continue;

                PendingLetter due = null;
                foreach (PendingLetter candidate in candidates)
                {
                    // A letter must never outlive the intent that wrote it: re-validate against the sender's
                    // CURRENT intention here and drop it silently if that intention has lapsed (a reconciled
                    // spouse no longer wants a divorce; a lord who made peace no longer threatens war).
                    if (LetterIntentionResolver.ShouldDrop(candidate, sender))
                    {
                        profile.SentLetters.Remove(candidate);
                        store.Set(profile);
                        ModLog.Info($"[LETTER] dropped (sender's intention lapsed): {profile.Name} -> player (reason={candidate.Reason}).");

                        continue;
                    }

                    due = candidate;

                    break;
                }

                if (due == null) continue;

                ModLog.Info($"[LETTER] delivering: {profile.Name} → player (reason={due.Reason}).");
                LetterPopupManager.Show(due, profile); // into the letter box: every due letter arrives, not one a day
            }
        }
    }
}
