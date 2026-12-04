// Code written by Gabriel Mailhot, 04/12/2026.
// accept_refusal: the woman who pursues the married player takes his plain refusal and lets him go (Temptation increment
// 3c, ROADMAP; Gabriel 04/12/2026: "refus net. tu peux faire 3b et 3c"). Inside a conversation a plain refusal already
// held (the temptation section says so), but nothing carried it past the conversation: the next one began as if it had
// never been said, and only the debug command could start the season she keeps back. Only a FIRM refusal counts (Gabriel,
// 04/12/2026): a teasing "not tonight", a hesitation or a change of subject is no refusal, and counting it would end the
// pursuit by mistake. The verb is taught only while she pursues the player in this very conversation, and refused at
// execution otherwise, so the reader of the turn cannot end a pursuit that is not there. Its catalogue line, like every
// verb's, reaches the interpreter on every turn (the catalogue is global by design), so a stray reading with the feature
// off is refused SILENTLY: a line in the chat would tell the player of a feature they never turned on.
// The memory is filed as Other, not Flirt: a Flirt counts as romantic progress (attraction, jealousy), and being turned
// away must not push her toward the player.

#region

using System;
using System.Text;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.GameState;
using CalradiaRemembers.Logic.Romance;
using NpcMemoryService.Core.Models;
using TaleWorlds.CampaignSystem;

#endregion

namespace CalradiaRemembers.Verbs
{
   /// <summary>accept_refusal: the Temptation pursuer accepts the player's plain refusal and lets go for a season.</summary>
   public sealed class AcceptRefusalVerb : IConversationVerb
   {
      /// <summary>
      ///   Whether this character pursues the player in the conversation now open. Connected by the submodule to
      ///   TemptationBehavior, which Verbs cannot name (the cycle ratchet).
      /// </summary>
      internal static Func<Hero, bool> PursuesThePlayer;

      /// <summary>She took the refusal: the arc records it (the season she keeps back, her letters withdrawn). Connected by the submodule.</summary>
      internal static Action<string> RefusalAccepted;

      public string Name => "accept_refusal";

      public bool IsEligible(VerbContext ctx) => ctx?.Npc != null && PursuesThePlayer?.Invoke(ctx.Npc) == true;

      public string TeachingText(VerbContext ctx)
      {
         if (!IsEligible(ctx)) return null;

         var sb = new StringBuilder();
         sb.AppendLine("ACCEPT_REFUSAL, WHEN THE PLAYER TURNS YOU AWAY FOR GOOD:");
         sb.AppendLine("Only if, in this scene, the player refuses your advances PLAINLY and for good (no, they will not betray their");
         sb.AppendLine("spouse, you must stop) and you take that answer, emit the block below. A teasing 'not tonight', a hesitation, a");
         sb.AppendLine("change of subject or a protest that invites you on is NOT a refusal: keep your course and emit nothing.");
         sb.AppendLine("[ACTION]");
         sb.AppendLine("type: accept_refusal");
         sb.AppendLine("[/ACTION]");
         sb.AppendLine();

         return sb.ToString();
      }

      public ActionOutcome Execute(GameAction action, VerbContext ctx)
      {
         try
         {
            Hero npc = ctx?.Npc;
            if (npc == null) return null;

            if (!IsEligible(ctx))
            {
               ModLog.Info($"[TEMPTATION] accept_refusal ignored: {npc.Name} does not pursue the player in this conversation.");

               return null;
            }

            RefusalAccepted?.Invoke(npc.StringId);

            var today = (int) CampaignTime.Now.ToDays;
            ctx.Profile?.Events.Add(new NotableEvent(today, NotableEventType.Other, TemptationArcPolicy.RefusalMemoryLine(Hero.MainHero?.Name?.ToString())));
            ModLog.Info($"[TEMPTATION] {npc.Name} accepts the player's plain refusal and lets go.");

            return new ActionOutcome($"{npc.Name} takes your refusal and lets you be.", true)
               .Showing(CrText.Of("{=CR_OUTCOME_TakesYourRefusal}{NAME} takes your refusal and lets you be.", ("NAME", npc.Name)));
         }
         catch (Exception ex)
         {
            ModLog.Error($"[TEMPTATION] accept_refusal failed: {ex.GetType().Name}: {ex.Message}");

            return null;
         }
      }
   }
}
