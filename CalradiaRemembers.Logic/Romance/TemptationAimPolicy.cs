// Code written by Gabriel Mailhot, 04/12/2026.
// Increment 3b of the Temptation pillar (ROADMAP, ratified by Gabriel 03/12/2026; "tu peux faire 3b et 3c", 04/12/2026):
// the woman who wants the married player does not only wait for him to open a conversation. She writes to him and seeks
// him out, through the same standing-aim road every lord's aim takes (CrAims: the paced mailbox, the audience at a fief or
// on the road, raised at most twice and never too soon). The ROADMAP ruled the shape: letters and audiences only (in a
// conversation the temptation section already carries her desire, so a second voice of it there would repeat it), under
// its own source tag, never displacing an aim the character already holds, and withdrawn whenever she stops pursuing.
//
// This decides whether she holds such an aim now and what it says. The want is told to HER, in her own terms, and claims
// nothing about the player's spouse: the pillar's guard, "she never invents a fact about your spouse".

#region

using CalradiaRemembers.Logic.Aims;
using NpcMemoryService.Core.Models;

#endregion

namespace CalradiaRemembers.Logic.Romance
{
   /// <summary>Whether the pursuer may write and seek the player out now, read by the host each day.</summary>
   public sealed class TemptationAimFacts
   {
      /// <summary>The MCM "Enable Temptation" switch. Off: nobody pursues, so nobody writes either.</summary>
      public bool FeatureEnabled { get; init; }

      /// <summary>Adult content is on. Off: the pursuit is silent everywhere, letters included.</summary>
      public bool AdultContentOn { get; init; }

      /// <summary>She is the one NPC pursuing the player now (the arc's pursuer).</summary>
      public bool IsThePursuer { get; init; }

      /// <summary>She is in the world (alive, not disabled): a letter from the dead, or an audience with them, is the bug.</summary>
      public bool InTheWorld { get; init; }

      /// <summary>The one gate for a character acting toward the player allows her (of age, free, not the player).</summary>
      public bool MayActTowardPlayer { get; init; }

      /// <summary>Her pursuit has lasted its year and ends on its own.</summary>
      public bool PursuitHasRunItsCourse { get; init; }

      /// <summary>What she wants of him today (TemptationIntentPolicy); None when she no longer pursues.</summary>
      public TemptationGoal Goal { get; init; }
   }

   /// <summary>The pursuer's standing aim toward the married player: whether she holds one now, and its words.</summary>
   public static class TemptationAimPolicy
   {
      /// <summary>
      ///   Letters and audiences only (ROADMAP 3b): in a conversation the temptation section already states her desire and
      ///   her tactic, so the aim is never voiced there a second time.
      /// </summary>
      public const AimChannels Channels = AimChannels.Letter | AimChannels.Audience;

      /// <summary>The aim's id for this pursuer: one aim per character, so a new pursuit replaces nothing of another's.</summary>
      public static string AimId(string npcId) => "temptation:" + npcId;

      /// <summary>True when she may hold the aim now: every switch on, she pursues, she may act, and her pursuit still stands.</summary>
      public static bool HoldsAnAim(TemptationAimFacts f)
         => f != null && f.FeatureEnabled && f.AdultContentOn && f.IsThePursuer && f.InTheWorld && f.MayActTowardPlayer
            && !f.PursuitHasRunItsCourse && f.Goal != TemptationGoal.None;

      /// <summary>What she wants, told to her in her own terms; null when she wants nothing of him.</summary>
      public static string Want(TemptationGoal goal)
         => goal switch {
            TemptationGoal.Consort =>
               "You want the player at your side as well as their spouse is: a bond beside their marriage, which your people's custom allows. You want to see them again, and to be seen with them. You claim nothing about their spouse that you do not know.",
            TemptationGoal.HiddenLover =>
               "You want the player for yourself, away from their spouse's eyes: to be alone with them, and a bond nobody else knows of. You write and seek them out discreetly, never where it would be seen. You claim nothing about their spouse that you do not know.",
            _ => null
         };

      /// <summary>What the player could do in it, one line; null when she wants nothing of him.</summary>
      public static string PlayerPart(TemptationGoal goal)
         => goal switch {
            TemptationGoal.Consort => "The player could take you as a consort beside their spouse.",
            TemptationGoal.HiddenLover => "The player could meet you alone, where no one is watching.",
            _ => null
         };
   }
}
