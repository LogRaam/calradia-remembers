// Code written by Gabriel Mailhot, 06/12/2026.
// WHY: three captive stagings are a COERCION, where the act that matters is not the captors' own (Gabriel 06/12/2026,
// reading the bench: "les captors qui agissent sur elle devrait etre une option, mais un scenario en soi... L'autre
// scene ou seul le joueur agit est aussi valide. Et il pourrait y avoir une autre scene ou c'est le compagnon qui doit
// agir sur le joueur."). The director used to queue the band's turns and the chief's repeat act in all of them, so the
// captors drifted back to taking the prisoner themselves whatever the prompt said. This says, per staging, who is made
// to act and whether the band acts at all, so the director shapes the scene around the coerced act.

#region

using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Captivity
{
   /// <summary>Who the captors force to act in a coercion staging.</summary>
   public enum CaptiveCoercedActor
   {
      /// <summary>Not a coercion staging: the captors act themselves.</summary>
      None,

      /// <summary>The prisoner (the player) is made to act on the bound companion.</summary>
      Player,

      /// <summary>The bound companion is made to act on the prisoner.</summary>
      Companion
   }

   /// <summary>Reads a captive staging as a coercion: who is forced to act, and whether the band acts on anyone.</summary>
   public static class CaptiveCoercionPolicy
   {
      /// <summary>Who the captors force to act in <paramref name="setup" />; <see cref="CaptiveCoercedActor.None" /> for any other staging.</summary>
      public static CaptiveCoercedActor CoercedActor(CaptiveSceneSetup setup)
      {
         switch (setup)
         {
            case CaptiveSceneSetup.ForcedOnCompanion:
            case CaptiveSceneSetup.ForcedWithTheBand:
               return CaptiveCoercedActor.Player;
            case CaptiveSceneSetup.CompanionForcedOnPlayer:
               return CaptiveCoercedActor.Companion;
            default:
               return CaptiveCoercedActor.None;
         }
      }

      /// <summary>
      ///   True when the band (the chief's men, and the chief herself) take turns on someone in this staging. False only
      ///   where the coerced act is the WHOLE scene: the prisoner alone on the companion, or the companion on the prisoner.
      ///   <see cref="CaptiveSceneSetup.ForcedWithTheBand" /> keeps the band: there the prisoner joins them. The list lives
      ///   in the SDK (<see cref="CaptiveSceneSetupRules.CaptorsActThemselves" />) because the prompt builder writes the
      ///   captor's beat from the same fact (06/12/2026).
      /// </summary>
      public static bool BandActs(CaptiveSceneSetup setup)
         => CaptiveSceneSetupRules.CaptorsActThemselves(setup);
   }
}
