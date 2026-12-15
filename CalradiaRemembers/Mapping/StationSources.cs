// Code written by Gabriel Mailhot, 15/12/2026.
// The station definitions other mods name for a hero, behind CrStations. tashmetu (Nexus, 15/12/2026): "a way for another
// mod to choose a character's station, like the portrait sources: CrStations.RegisterSource("MyMod", heroId => "royal" or
// null). Then a player or a mod could add a station file and point characters at it, without patching 'noble' for
// everyone." Same shape as ChatPortraitSources: asked in the order of their names, a throw passed over and logged once.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Social;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>The registered station sources. Game thread.</summary>
   internal static class StationSources
   {
      private static readonly object Gate = new();
      private static readonly SortedDictionary<string, Func<string, string>> Sources = new(StringComparer.OrdinalIgnoreCase);
      private static readonly HashSet<string> Complained = new(StringComparer.OrdinalIgnoreCase);

      /// <summary>Registers (or replaces) the source called <paramref name="name" />. A blank name or a null source is ignored.</summary>
      internal static void Register(string name, Func<string, string> source)
      {
         if (string.IsNullOrWhiteSpace(name) || source == null) return;

         lock (Gate)
         {
            Sources[name.Trim()] = source;
            Complained.Remove(name.Trim());
         }

         ModLog.Info($"[EXT STATION] source '{name.Trim()}' registered");
      }

      /// <summary>Removes the source called <paramref name="name" />. Whether one was there.</summary>
      internal static bool Unregister(string name)
      {
         if (string.IsNullOrWhiteSpace(name)) return false;

         lock (Gate) return Sources.Remove(name.Trim());
      }

      /// <summary>
      ///   The first definition key a source gives for <paramref name="heroId" /> that names a definition CR can read (shipped
      ///   or in ModuleData/Custom/stations). A null answer, an invalid key or a key with no file is passed over; a source
      ///   that throws is passed over and logged once. Null when none gives one.
      /// </summary>
      internal static string Resolve(string heroId)
      {
         if (string.IsNullOrEmpty(heroId)) return null;

         KeyValuePair<string, Func<string, string>>[] sources;
         lock (Gate)
         {
            if (Sources.Count == 0) return null;
            sources = Sources.ToArray();
         }

         foreach (KeyValuePair<string, Func<string, string>> source in sources)
         {
            string key;
            try { key = source.Value(heroId)?.Trim().ToLowerInvariant(); }
            catch (Exception ex)
            {
               bool first;
               lock (Gate) first = Complained.Add(source.Key);
               if (first) ModLog.Error($"[EXT STATION] source '{source.Key}' threw for {heroId} ({ex.GetType().Name}: {ex.Message}); passed over (said once)");
               continue;
            }

            if (SocialStationPolicy.IsValidKey(key) && NarrativeLoader.StationDefinition(key) is {Count: > 0}) return key;
         }

         return null;
      }
   }
}
