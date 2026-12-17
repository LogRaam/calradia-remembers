// Code written by Gabriel Mailhot, 17/12/2026.
// Extension Surface: whether a character knows a person or place the player names. tashmetu (Nexus, 17/12/2026): "I'd like to
// ask whether you'd consider a small door for it [...] CrKnowledge.RegisterReach("MyMod", (npcId, subjectId, kind) => true or
// false), asked when CR is about to tell a character about a person or a place they aren't close to. [...] With no mod
// registered, nothing changes." Gabriel (17/12/2026): CR decides a reach of its own (by station, age, travel, realm and
// distance), and a mod may answer in its place. Three answers rather than a bool: known, known only by name and hearsay, never
// heard of; null leaves it to CR. A request object, so it can grow without breaking a mod already built. Since 3.0.5.

#region

using System;

#endregion

namespace CalradiaRemembers
{
   /// <summary>How much a person or place the player named means to a character. Since 3.0.5.</summary>
   public enum KnowledgeReach
   {
      /// <summary>Never heard of them: the character is told so, and may say so and ask.</summary>
      Unknown,

      /// <summary>Known by name and hearsay only: what they are and roughly where, nothing of their own life.</summary>
      ByName,

      /// <summary>Known: told as CR tells a known name.</summary>
      Known
   }

   /// <summary>One question CR asks a reach source. Since 3.0.5.</summary>
   public sealed class KnowledgeReachRequest
   {
      /// <summary>The StringId of the character speaking.</summary>
      public string SpeakerId { get; set; }

      /// <summary>The StringId of the hero or settlement the player named.</summary>
      public string SubjectId { get; set; }

      /// <summary>"ruler", "noble", "commoner" (a notable, a wanderer...), "town", "castle" or "village".</summary>
      public string Kind { get; set; }

      /// <summary>What CR would decide on its own (the MCM's Local Knowledge rule).</summary>
      public KnowledgeReach CrDecision { get; set; }
   }

   /// <summary>The door through which another mod decides what a character knows of a named person or place. Since 3.0.5.</summary>
   public static class CrKnowledge
   {
      /// <summary>
      ///   Registers (or replaces) a reach source named <paramref name="sourceMod" />. CR asks it each time the player names a
      ///   person or a place to a character who is not tied to them: kin, the same house, a bond, the same place and the
      ///   character's own home are always known and never asked. Return a <see cref="KnowledgeReach" /> to decide, or null to
      ///   leave it to CR. Sources are asked in the order of their names; the first answer wins. Not asked when the player has
      ///   turned Local Knowledge off in the MCM. Answer fast and without side effects; a source that throws is passed over and
      ///   logged once. Only what the prompt says of the name changes: actions can still target anyone named. Game thread.
      /// </summary>
      public static void RegisterReach(string sourceMod, Func<KnowledgeReachRequest, KnowledgeReach?> reach) => Mapping.KnowledgeReachSources.Register(sourceMod, reach);

      /// <summary>Removes the source named <paramref name="sourceMod" />. Whether one was there.</summary>
      public static bool UnregisterReach(string sourceMod) => Mapping.KnowledgeReachSources.Unregister(sourceMod);
   }
}
