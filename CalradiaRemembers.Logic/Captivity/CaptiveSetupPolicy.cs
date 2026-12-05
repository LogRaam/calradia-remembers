// Code written by Gabriel Mailhot, 05/12/2026.
// Draws how a captive scene is STAGED when it opens (Gabriel 05/12/2026: "il pourrait y avoir plusieurs mises en scene
// [...] La scene devrait etre un RND, avec un marqueur pour ne pas qu'elle joue deux fois de suite"). Pure: the host
// passes the setups it offers and the one drawn LAST (the marker it persists), plus a roll; this returns a new setup,
// never the same as last, so a player does not meet the same staging two scenes running.
#region
using System;
using System.Collections.Generic;
using System.Linq;
using NpcMemoryService.Core.Models;
#endregion
namespace CalradiaRemembers.Logic.Captivity
{
   /// <summary>What the host offers to stage a captive scene with, and the one it used last (the no-repeat marker).</summary>
   public sealed class CaptiveSetupFacts
   {
      /// <summary>The setups the host offers to draw from (None is ignored; it is the "no staging" sentinel).</summary>
      public IReadOnlyList<CaptiveSceneSetup> Choices { get; init; }

      /// <summary>The setup the LAST captive scene used, so this one does not repeat it. None when there was none.</summary>
      public CaptiveSceneSetup LastSetup { get; init; }
   }

   /// <summary>Draws a captive scene's staging: a random one of the offered setups, never the same as the last.</summary>
   public static class CaptiveSetupPolicy
   {
      /// <summary>
      ///   The drawn setup for a new scene. Picks uniformly among the offered setups other than <see cref="None" /> and
      ///   the last one played; <paramref name="roll" /> is called once with the candidate count. None when nothing is
      ///   offered (the scene opens unstaged). With only the last setup left to offer, it is allowed rather than nothing.
      /// </summary>
      public static CaptiveSceneSetup Draw(CaptiveSetupFacts facts, Func<int, int> roll)
      {
         if (facts?.Choices == null || roll == null) return CaptiveSceneSetup.None;

         List<CaptiveSceneSetup> offered = facts.Choices.Where(c => c != CaptiveSceneSetup.None).Distinct().ToList();
         if (offered.Count == 0) return CaptiveSceneSetup.None;

         List<CaptiveSceneSetup> fresh = offered.Where(c => c != facts.LastSetup).ToList();
         List<CaptiveSceneSetup> pool = fresh.Count > 0 ? fresh : offered; // only the last one left: allow it rather than nothing

         int i = roll(pool.Count);
         if (i < 0 || i >= pool.Count) i = 0; // an out-of-contract roll takes the first, never throws

         return pool[i];
      }
   }
}
