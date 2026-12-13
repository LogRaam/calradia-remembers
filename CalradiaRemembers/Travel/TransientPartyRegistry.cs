// Code written by Gabriel Mailhot, 26/09/2026.
// The one service for the mod's TRANSIENT parties (couriers, sergeants, bounty hunters): parties spawned for a
// job and never saved. The event-listeners map showed the same shape copied in each owner (a despawn listener on
// OnBeforeSaveEvent, a MobilePartyDestroyed listener, a flag so the mod's own despawn is not read as a loss), which is
// the map proposing an architecture change (Gabriel, 26/09/2026). One listener of each now, here.
//
//   - An owner spawns its party as before (TravelingParty.Spawn) and hands it to Track, with a role, an optional tag,
//     and what to do if the party is truly destroyed (beaten, starved). Couriers, sergeants and bounty hunters all
//     ride through here since 26/09/2026.
//   - Before every save, every tracked party is taken off the map; owners send them again after a load, as they
//     always did, since a transient party is never in the save.
//   - Release takes one off the map on the owner's word; that despawn is never reported as a loss.
//   - A party tracked with a RESTORE is put back where it stood once the save is over, the couriers' own recipe
//     generalised (26/09/2026). Without it, a save sent sergeants and bounty hunters back to their town on the next
//     hour, so with frequent autosaves a band riding from far off might never reach the player. After a LOAD nothing
//     is restored (the party was never saved): owners send theirs again, as before.
//
// Thoragoros1 (Nexus, 12/12/2026): clicking to fight the bounty hunters crashed, and a save made just before would not
// load. The game lets the player save from the encounter menu, and the save took the band the encounter was with off
// the map. Since 13/12/2026 a party the world still uses (a battle, the player's encounter, the player held:
// TransientSavePolicy) stays through the save, written into it as an ordinary party of the game; its entry is saved
// beside it (CR_TransientKept_v1bytes), so after a load it is tracked again under its role and tag (the hunters'
// capture still collects the bounty) and retired once nothing uses it. Its owner's handlers are not saved (they are
// code): a band that survives its fight after a load simply leaves, and its owner sends again when it would anyway.
//
// The bookkeeping is TransientPartyLedger's (pure, tested).

#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic;
using Newtonsoft.Json;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;

#endregion

namespace CalradiaRemembers.Travel
{
   /// <summary>Tracks the mod's transient parties, despawns them before a save, and reports a true loss to their owner.</summary>
   public sealed class TransientPartyRegistry : CampaignBehaviorBase
   {
      public static TransientPartyRegistry Instance { get; private set; }

      private readonly TransientPartyLedger _ledger = new();
      private readonly Dictionary<string, Action<MobileParty, PartyBase>> _onDestroyed = new(StringComparer.Ordinal);
      private readonly Dictionary<string, Func<Vec2, MobileParty>> _onRestore = new(StringComparer.Ordinal);

      // What a save took off the map and will put back once it is over.
      private readonly List<Pending> _toRestore = new();

      // Set while the registry itself despawns a party, so that despawn is never reported as a loss.
      private bool _releasing;

      private const string KeptSaveKey = "CR_TransientKept_v1bytes";

      // The parties a save kept on the map because the world still used them (TransientSavePolicy): written by SyncData
      // during that save, read back on a load and tracked again once the load is over.
      private readonly List<TransientPartyEntry> _keptInSave = new();

      // Parties tracked again after a load, with no owner's handlers: retired once nothing uses them.
      private readonly HashSet<string> _retireWhenFree = new(StringComparer.Ordinal);

      // Test seam (cr.test transient_kept_through_save): stands in for the engine's reading of a party's use.
      private Func<MobileParty, bool> _engagedForTest;

      public TransientPartyRegistry()
      {
         Instance = this;
      }

      public override void RegisterEvents()
      {
         CampaignEvents.OnBeforeSaveEvent.AddNonSerializedListener(this, ReleaseAll);
         CampaignEvents.OnSaveOverEvent.AddNonSerializedListener(this, OnSaveOver);
         CampaignEvents.MobilePartyDestroyed.AddNonSerializedListener(this, OnPartyDestroyed);
         CampaignEvents.OnGameLoadFinishedEvent.AddNonSerializedListener(this, AdoptKeptParties);
         CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, RetireFreed);
      }

      public override void SyncData(IDataStore dataStore)
      {
         // A transient party is never saved, unless the world still used it when the save was made (TransientSavePolicy):
         // then the party is in the save as any party of the game, and its entry here. Its owner sends again after a load.
         if (dataStore.IsSaving)
         {
            byte[] bytes = WriteKept(_keptInSave);
            try { dataStore.SyncData(KeptSaveKey, ref bytes); }
            catch (Exception ex) { ModLog.Error($"[TRANSIENT] saving the kept parties failed: {ex.GetType().Name}: {ex.Message}"); }

            return;
         }

         byte[] loaded = null;
         try { dataStore.SyncData(KeptSaveKey, ref loaded); }
         catch
         {
            /* key absent in older saves */
         }

         _keptInSave.Clear();
         _keptInSave.AddRange(ReadKept(loaded));
      }

      /// <summary>
      ///   Tracks a party its owner just spawned. <paramref name="onDestroyed" /> is told if the party is TRULY
      ///   destroyed (beaten, starved), never when the registry itself takes it off the map.
      /// </summary>
      public void Track(MobileParty party, string role, string tag = null, Action<MobileParty, PartyBase> onDestroyed = null,
                        Func<Vec2, MobileParty> onRestore = null)
      {
         if (party == null) return;

         _ledger.Track(new TransientPartyEntry {PartyId = party.StringId, Role = role, Tag = tag});
         if (onDestroyed != null) _onDestroyed[party.StringId] = onDestroyed;
         else _onDestroyed.Remove(party.StringId);
         if (onRestore != null) _onRestore[party.StringId] = onRestore;
         else _onRestore.Remove(party.StringId);
      }

      /// <summary>
      ///   Test seam (cr.test all): a save's despawn and the restore that follows it, without saving.
      ///   <paramref name="engaged" /> stands in for the engine's reading of whether the world still uses a party; the
      ///   bytes the save would have written for the parties kept are returned.
      /// </summary>
      internal byte[] DebugSaveCycle(Func<MobileParty, bool> engaged = null)
      {
         _engagedForTest = engaged;
         try
         {
            ReleaseAll();
            byte[] written = WriteKept(_keptInSave);
            OnSaveOver(true, "cr_selftest");

            return written;
         }
         finally { _engagedForTest = null; }
      }

      /// <summary>
      ///   Test seam (cr.test all): a load of <paramref name="saved" /> (what DebugSaveCycle returned): the registry
      ///   forgets the parties it holds (only those, never the player's real ones), then reads them back as a load would,
      ///   with <paramref name="engaged" /> standing in for the engine.
      /// </summary>
      internal void DebugLoadCycle(byte[] saved, Func<MobileParty, bool> engaged)
      {
         List<TransientPartyEntry> entries = ReadKept(saved);
         foreach (TransientPartyEntry e in entries) Forget(e.PartyId);
         _keptInSave.Clear();
         _keptInSave.AddRange(entries);
         _engagedForTest = engaged;
         try { AdoptKeptParties(); }
         finally { _engagedForTest = null; }
      }

      /// <summary>Test seam (cr.test all): one hourly retirement, with <paramref name="engaged" /> standing in for the engine.</summary>
      internal void DebugRetire(Func<MobileParty, bool> engaged)
      {
         _engagedForTest = engaged;
         try { RetireFreed(); }
         finally { _engagedForTest = null; }
      }

      /// <summary>Test seam: whether a party is waiting to be retired once nothing uses it.</summary>
      internal bool DebugWaitsToRetire(MobileParty party) => party != null && _retireWhenFree.Contains(party.StringId);

      /// <summary>The live tracked parties of a role (entries whose party is gone are dropped first).</summary>
      public IReadOnlyList<MobileParty> OfRole(string role)
      {
         SweepMissing();

         return _ledger.OfRole(role).Select(e => Find(e.PartyId)).Where(p => p != null).ToList();
      }

      /// <summary>The live tracked party of a role carrying a tag, or null.</summary>
      public MobileParty WithTag(string role, string tag)
      {
         SweepMissing();
         TransientPartyEntry entry = _ledger.WithTag(role, tag);

         return entry == null ? null : Find(entry.PartyId);
      }

      /// <summary>The entry for a party, or null when it is not one of the mod's transient parties.</summary>
      public TransientPartyEntry EntryOf(MobileParty party) => party == null ? null : _ledger.Find(party.StringId);

      /// <summary>Takes one tracked party off the map on its owner's word; never reported as a loss.</summary>
      public void Release(MobileParty party)
      {
         if (party == null) return;

         Forget(party.StringId);
         Despawn(party);
      }

      /// <summary>Takes every tracked party of a role off the map.</summary>
      public void ReleaseRole(string role)
      {
         foreach (TransientPartyEntry entry in _ledger.OfRole(role))
         {
            MobileParty party = Find(entry.PartyId);
            Forget(entry.PartyId);
            Despawn(party);
         }
      }

      #region private

      /// <summary>
      ///   Before a save: every tracked party off the map, whatever its role; one tracked with a restore is remembered,
      ///   where it stood, to be put back once the save is over.
      /// </summary>
      private void ReleaseAll()
      {
         _toRestore.Clear();
         _keptInSave.Clear();

         foreach (string id in _ledger.AllIds())
         {
            MobileParty party = Find(id);
            TransientPartyEntry entry = _ledger.Find(id);

            // Thoragoros1 (12/12/2026): a party the world still uses stays on the map, tracked, and goes into the save.
            if (party != null && entry != null && IsEngaged(party))
            {
               _keptInSave.Add(new TransientPartyEntry {PartyId = entry.PartyId, Role = entry.Role, Tag = entry.Tag});
               ModLog.Info($"[TRANSIENT] a {entry.Role} party ({id}) is in a battle, an encounter or holds the player: kept through the save.");

               continue;
            }

            _onDestroyed.TryGetValue(id, out Action<MobileParty, PartyBase> destroyed);
            _onRestore.TryGetValue(id, out Func<Vec2, MobileParty> restore);

            if (party != null && restore != null && entry != null)
               _toRestore.Add(new Pending(entry.Role, entry.Tag, party.GetPosition2D, destroyed, restore));

            Forget(id);
            Despawn(party);
         }
      }

      /// <summary>The save is over: each party that asked for it is put back where it stood, and tracked again.</summary>
      private void OnSaveOver(bool isSuccessful, string saveName)
      {
         // The kept parties were written with this save; in the running game they are still tracked by their owners.
         _keptInSave.Clear();
         List<Pending> pending = _toRestore.ToList();
         _toRestore.Clear();

         foreach (Pending p in pending)
            try
            {
               // An owner whose spawn tracks its own parties (the couriers) has already tracked this one, with
               // handlers bound to the NEW party; those win over the old ones carried here.
               MobileParty again = p.Restore(p.Position);
               if (again != null && _ledger.Find(again.StringId) == null) Track(again, p.Role, p.Tag, p.OnDestroyed, p.Restore);
            }
            catch (Exception ex)
            {
               ModLog.Error($"[TRANSIENT] restoring a {p.Role} party after the save failed: {ex.GetType().Name}: {ex.Message}");
            }

         if (pending.Count > 0) ModLog.Info($"[TRANSIENT] {pending.Count} transient part(y/ies) put back after the save.");
      }

      private sealed class Pending
      {
         public Pending(string role, string tag, Vec2 position, Action<MobileParty, PartyBase> onDestroyed, Func<Vec2, MobileParty> restore)
         {
            Role = role;
            Tag = tag;
            Position = position;
            OnDestroyed = onDestroyed;
            Restore = restore;
         }

         public string Role { get; }
         public string Tag { get; }
         public Vec2 Position { get; }
         public Action<MobileParty, PartyBase> OnDestroyed { get; }
         public Func<Vec2, MobileParty> Restore { get; }
      }

      /// <summary>A tracked party destroyed by anything but the registry: its owner is told, then it is forgotten.</summary>
      private void OnPartyDestroyed(MobileParty destroyed, PartyBase destroyer)
      {
         if (_releasing || destroyed == null) return;

         string id = destroyed.StringId;
         if (_ledger.Find(id) == null) return;

         _onDestroyed.TryGetValue(id, out Action<MobileParty, PartyBase> owner);
         Forget(id);

         try { owner?.Invoke(destroyed, destroyer); }
         catch (Exception ex) { ModLog.Error($"[TRANSIENT] an owner's loss handler failed: {ex.GetType().Name}: {ex.Message}"); }
      }

      private void Despawn(MobileParty party)
      {
         if (party == null) return;

         _releasing = true;
         try { TravelingParty.Destroy(party); }
         catch (Exception ex) { ModLog.Error($"[TRANSIENT] despawning {party.StringId} failed: {ex.GetType().Name}: {ex.Message}"); }
         finally { _releasing = false; }
      }

      /// <summary>
      ///   After a load: each party a save kept because the world still used it is tracked again under its role and tag,
      ///   and retired once nothing uses it. One the load did not bring back is dropped.
      /// </summary>
      private void AdoptKeptParties()
      {
         List<TransientPartyEntry> kept = _keptInSave.ToList();
         _keptInSave.Clear();

         foreach (TransientPartyEntry entry in kept)
         {
            MobileParty party = Find(entry.PartyId);
            if (party == null) continue;

            _ledger.Track(entry);
            _retireWhenFree.Add(entry.PartyId);
            ModLog.Info($"[TRANSIENT] a {entry.Role} party ({entry.PartyId}) came back with the save; it leaves once nothing uses it.");
         }

         RetireFreed();
      }

      /// <summary>Every hour: a party tracked again after a load leaves once no battle, encounter or captivity uses it.</summary>
      private void RetireFreed()
      {
         foreach (string id in _retireWhenFree.ToList())
         {
            MobileParty party = Find(id);
            if (party != null && IsEngaged(party)) continue;

            Forget(id);
            Despawn(party);
            if (party != null) ModLog.Info($"[TRANSIENT] the party kept by a save ({id}) is no longer used: it leaves.");
         }
      }

      private bool IsEngaged(MobileParty party)
      {
         if (_engagedForTest != null) return _engagedForTest(party);

         try
         {
            return TransientSavePolicy.IsEngaged(new TransientSaveFacts {
               InABattle = party.MapEvent != null,
               InThePlayersEncounter = PlayerEncounter.Current != null && PlayerEncounter.EncounteredParty == party.Party,
               HoldsThePlayer = Hero.MainHero?.IsPrisoner == true && PlayerCaptivity.CaptorParty == party.Party
            });
         }
         catch (Exception ex)
         {
            // Unreadable: kept. A party wrongly kept is one more party in a save; one wrongly taken off is a crash.
            ModLog.Error($"[TRANSIENT] reading whether {party.StringId} is in use failed: {ex.GetType().Name}: {ex.Message}");

            return true;
         }
      }

      private static byte[] WriteKept(List<TransientPartyEntry> kept)
      {
         if (kept == null || kept.Count == 0) return Array.Empty<byte>();

         try { return Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(kept, Formatting.None)); }
         catch (Exception ex)
         {
            ModLog.Error($"[TRANSIENT] serializing the kept parties failed: {ex.GetType().Name}: {ex.Message}");

            return Array.Empty<byte>();
         }
      }

      private static List<TransientPartyEntry> ReadKept(byte[] saved)
      {
         if (saved is not {Length: > 0}) return new List<TransientPartyEntry>();

         try
         {
            return JsonConvert.DeserializeObject<List<TransientPartyEntry>>(Encoding.UTF8.GetString(saved))?.Where(e => e != null).ToList()
                   ?? new List<TransientPartyEntry>();
         }
         catch (Exception ex)
         {
            ModLog.Error($"[TRANSIENT] reading the kept parties failed: {ex.GetType().Name}: {ex.Message}");

            return new List<TransientPartyEntry>();
         }
      }

      private void Forget(string id)
      {
         _retireWhenFree.Remove(id);
         _ledger.Forget(id);
         _onDestroyed.Remove(id);
         _onRestore.Remove(id);
      }

      private void SweepMissing()
      {
         foreach (string id in _ledger.AllIds().Where(id => Find(id) == null).ToList()) Forget(id);
      }

      private static MobileParty Find(string id)
         => string.IsNullOrEmpty(id) ? null : MobileParty.All.FirstOrDefault(p => p.StringId == id && p.IsActive);

      #endregion
   }
}
