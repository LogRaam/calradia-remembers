// Code written by Gabriel Mailhot, 08/12/2026.
// Increment 1 of the director / OOC channel (Wendy, Discord 08/12/2026). She found that an in-character look (+...+) is
// bound to the player's present senses and wavers on an off-sense question ("what is the NPC doing while I sleep?"), while
// a bracketed [OOC: ...] works every time because CR does not special-case it: it just reaches the model as a plain line.
// The pillar makes [OOC: ...] a first-class DIRECTOR query instead: the player steps out of the scene and asks the story's
// own omniscient voice about the world off-screen (what someone plots, where they went, what passed while away). This is
// the pure recognition half: whether a typed line is a director query, and the question inside it. The call and the OOC
// rendering come later. The split stays clean: +...+ is my senses in character, [OOC: ...] is stepping out to ask.

#region

using System;

#endregion

namespace CalradiaRemembers.Logic.Perception
{
   /// <summary>Recognises a captive-or-free player's out-of-character director query, <c>[OOC: ...]</c>, and pulls out the question. Pure.</summary>
   public static class DirectorQueryPolicy
   {
      private const string Tag = "OOC";

      /// <summary>True when the whole typed line is a director query: bracketed and tagged OOC (any case, forgiving of spaces).</summary>
      public static bool IsDirectorQuery(string text)
      {
         if (string.IsNullOrWhiteSpace(text)) return false;

         string s = text.Trim();
         if (s.Length < 2 || s[0] != '[' || s[s.Length - 1] != ']') return false;

         string inner = s.Substring(1, s.Length - 2).TrimStart();
         if (inner.Length < Tag.Length || !inner.Substring(0, Tag.Length).Equals(Tag, StringComparison.OrdinalIgnoreCase))
            return false;

         // After "OOC" must come a ':', whitespace, or the end, so "[OOColor]" is not read as a query.
         char after = inner.Length > Tag.Length ? inner[Tag.Length] : ':';

         return after == ':' || char.IsWhiteSpace(after);
      }

      /// <summary>The question inside <c>[OOC: ...]</c>, trimmed, or null when the line is not a director query or carries no question.</summary>
      public static string Extract(string text)
      {
         if (!IsDirectorQuery(text)) return null;

         string s = text.Trim();
         string inner = s.Substring(1, s.Length - 2).Trim();          // drop the [ ]
         string rest = inner.Substring(Tag.Length).TrimStart();        // drop the OOC tag
         if (rest.StartsWith(":", StringComparison.Ordinal)) rest = rest.Substring(1).TrimStart();

         return rest.Length > 0 ? rest : null;
      }
   }
}
