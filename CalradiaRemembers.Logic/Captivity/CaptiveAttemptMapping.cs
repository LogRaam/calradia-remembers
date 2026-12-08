// Code written by Gabriel Mailhot, 07/12/2026.
// Increment 3 groundwork for the captive-agency pillar: the pure maps the wiring feeds into CaptiveEscapeAttemptPolicy. Two
// game facts become plain numbers/flags so the adjudication stays pure and the ChatViewModel glue stays thin. (1) A captor's
// APPETITE is how hard they are to move out of taking the prisoner: a sadist savours it and barely bends, a voyeur or a
// follower is far more persuadable. (2) A STAGING physically denies a break: bound to a table, suspended, blindfolded or in
// a pitch-dark cell, the prisoner cannot slip free, so a PhysicalEscape lever cannot land there. Kept pure and unit-tested
// so the numbers are Gabriel's to tune on the bench without touching the engine.

#region

using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Captivity
{
   /// <summary>Maps the captor's appetite and the scene's staging into the plain facts <see cref="CaptiveEscapeAttemptPolicy" /> weighs.</summary>
   public static class CaptiveAttemptMapping
   {
      /// <summary>
      ///   How hard this captor is to move out of taking the prisoner, 0 (persuadable) to 100 (savours it, barely bends),
      ///   by their appetite. A tuning table: the sadist/brute end resists; the voyeur/follower end can be reached.
      /// </summary>
      public static int ResistanceForAppetite(CaptorAppetite appetite)
         => appetite switch {
            CaptorAppetite.Sadist => 90,
            CaptorAppetite.Brute => 80,
            CaptorAppetite.Degrader => 75,
            CaptorAppetite.Possessive => 70,
            CaptorAppetite.HandsOn => 55,
            CaptorAppetite.Follower => 40,
            CaptorAppetite.Voyeur => 35,
            _ => 55 // Unset or unknown: a middling captor
         };

      /// <summary>
      ///   True when the staging makes a PHYSICAL escape impossible: bound to a table, suspended by the wrists, blindfolded,
      ///   or in a pitch-dark cell. A persuasion, leverage or discord attempt is unaffected; only a break by the body is
      ///   denied. Other stagings leave a physical attempt its ordinary slim chance.
      /// </summary>
      public static bool SetupBlocksPhysicalEscape(CaptiveSceneSetup setup)
         => setup is CaptiveSceneSetup.BoundToTable
                  or CaptiveSceneSetup.Suspended
                  or CaptiveSceneSetup.Blindfolded
                  or CaptiveSceneSetup.DarkCell;
   }
}
