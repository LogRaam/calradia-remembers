// Code written by Gabriel Mailhot, 17/12/2026.
// The reach sources other mods register behind CrKnowledge (tashmetu, Nexus 17/12/2026). Same shape as StationSources: asked in
// the order of their names, the first answer wins, a throw passed over and logged once.

#region

using System;
using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Foundation;

#endregion

namespace CalradiaRemembers.Mapping
{
   /// <summary>The registered reach sources. Game thread.</summary>
   internal static class KnowledgeReachSources
   {
      private static readonly object Gate = new();
      private static readonly SortedDictionary<string, Func<KnowledgeReachRequest, KnowledgeReach?>> Sources = new(StringComparer.OrdinalIgnoreCase);
      private static readonly HashSet<string> Complained = new(StringComparer.OrdinalIgnoreCase);

      /// <summary>Registers (or replaces) the source called <paramref name="name" />. A blank name or a null source is ignored.</summary>
      internal static void Register(string name, Func<KnowledgeReachRequest, KnowledgeReach?> source)
      {
         if (string.IsNullOrWhiteSpace(name) || source == null) return;

         lock (Gate)
         {
            Sources[name.Trim()] = source;
            Complained.Remove(name.Trim());
         }

         ModLog.Info($"[EXT REACH] source '{name.Trim()}' registered");
      }

      /// <summary>Removes the source called <paramref name="name" />. Whether one was there.</summary>
      internal static bool Unregister(string name)
      {
         if (string.IsNullOrWhiteSpace(name)) return false;

         lock (Gate) return Sources.Remove(name.Trim());
      }

      /// <summary>The first answer a source gives, or null when none answers (or none is registered).</summary>
      internal static KnowledgeReach? Ask(KnowledgeReachRequest request)
      {
         if (request == null) return null;

         KeyValuePair<string, Func<KnowledgeReachRequest, KnowledgeReach?>>[] sources;
         lock (Gate)
         {
            if (Sources.Count == 0) return null;
            sources = Sources.ToArray();
         }

         foreach (KeyValuePair<string, Func<KnowledgeReachRequest, KnowledgeReach?>> source in sources)
         {
            KnowledgeReach? answer;
            try { answer = source.Value(request); }
            catch (Exception ex)
            {
               bool first;
               lock (Gate) first = Complained.Add(source.Key);
               if (first) ModLog.Error($"[EXT REACH] source '{source.Key}' threw for {request.SpeakerId} -> {request.SubjectId} ({ex.GetType().Name}: {ex.Message}); passed over (said once)");
               continue;
            }

            if (answer != null) return answer;
         }

         return null;
      }
   }
}
