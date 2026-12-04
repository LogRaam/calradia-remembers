// Code written by Gabriel Mailhot, 03/12/2026.
// cr.temptation: see and drive the Temptation arc (ROADMAP, increment 3) without waiting for it in play. "why <name>"
// prints every fact the intent policy read and the first gate that stopped her, so a player report ("she never tries",
// "she tries every time") can be answered from the facts. "refuse" stands in for the refusal signal, which the game does
// not detect yet.

#region

using System.Collections.Generic;
using System.Linq;
using CalradiaRemembers.Behaviors;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Romance;
using CalradiaRemembers.Temptation;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

#endregion

namespace CalradiaRemembers
{
   public static partial class ModCheats
   {
      [CommandLineFunctionality.CommandLineArgumentFunction("temptation", "cr")]
      public static string TemptationCommand(List<string> args)
      {
         if (!TryContext(out NpcMemoryCampaignBehavior _, out string error)) return error;

         TemptationBehavior behavior = TemptationBehavior.Instance;
         if (behavior == null) return "Temptation is not active.";

         var all = args ?? new List<string>();
         string sub = all.Count > 0 ? all[0].ToLowerInvariant() : "status";
         List<string> nameTokens = all.Skip(1).ToList();

         switch (sub)
         {
            case "status":
               return Status(behavior);
            case "clear":
               behavior.Clear();
               return "Temptation arc cleared: nobody pursues the player, no refusal remembered.";
            case "why":
            case "refuse":
               Hero npc = ResolveHero(nameTokens);
               if (npc == null) return $"Usage: cr.temptation {sub} <name>";
               if (sub == "refuse")
               {
                  behavior.RecordRefusal(npc.StringId);
                  return $"{npc.Name} has been refused: she lets go and does not press again for a season.";
               }

               return Why(behavior, npc);
            default:
               return "Usage: cr.temptation [status|why <name>|refuse <name>|clear]";
         }
      }

      private static string Status(TemptationBehavior behavior)
      {
         TemptationArcState arc = behavior.Arc;
         Hero pursuer = string.IsNullOrEmpty(arc.PursuerId) ? null : Hero.FindFirst(h => h.StringId == arc.PursuerId);
         string who = pursuer == null ? "nobody" : $"{pursuer.Name} (since day {arc.SinceDay})";
         string ended = arc.EndedOn.Count == 0
            ? "none"
            : string.Join(", ", arc.EndedOn.Select(kv => $"{Hero.FindFirst(h => h.StringId == kv.Key)?.Name?.ToString() ?? kv.Key} on day {kv.Value}"));

         return $"Temptation (switch {(ModSettings.EnableTemptation ? "ON" : "off")}): pursuing the player: {who}. Refused or let go: {ended}.";
      }

      private static string Why(TemptationBehavior behavior, Hero npc)
      {
         (TemptationFacts f, TemptationIntent intent) = behavior.Judge(npc);
         if (f == null) return $"{npc.Name} has no profile yet (never met): nothing to judge.";

         string verdict = intent.Pursues ? $"PURSUES: {intent.Goal}, by {intent.Tactic}" : $"does not pursue: {intent.Block}";

         return $"{npc.Name} {verdict}.\n" +
                $"switch={f.FeatureEnabled} adult={f.NpcIsAdult} playerMarried={f.PlayerIsMarried} npcMarried={f.NpcIsMarried}\n" +
                $"register={f.Register} attraction={f.AttractionToPlayer} (floor {TemptationIntentPolicy.DesireAttractionFloor})\n" +
                $"anotherPursuing={f.AnotherTemptationActive} refusalFresh={f.RefusalCooldownActive}\n" +
                $"honor={f.NpcHonor} calculating={f.NpcCalculating} valor={f.NpcValor} mercy={f.NpcMercy} sharing={f.CultureToleratesSharing} possessive={f.PossessiveNature}";
      }
   }
}
