// Code written by Gabriel Mailhot, 07/12/2026.
// Increment 2 of the captive-agency pillar (the player can TRY to get out). When the captive player writes an attempt
// ("you'll hang for this if my brother's riders find me", "I can pay triple what they're worth", or just "please, no"),
// something must decide WHAT KIND of attempt it is before the dice are rolled (CaptiveEscapeAttemptPolicy). Gabriel's rule
// is a judge over a CLOSED catalogue, not the model free-forming an outcome: a cheap model reads the attempt and names one
// lever from a fixed set, and this policy VALIDATES that free-text answer into the enum (garbage, or words with no real
// lever behind them, fall to None, which the adjudication treats as an empty plea that cannot win on its own). Mirrors
// SceneCloseJudgePolicy: the LLM call lives in the caller (the director wiring, increment 3); only the catalogue prompt
// and the parse are here, pure and unit-tested. Whether a RealLeverage claim is actually BACKED (a secret the player holds,
// a bond, allies near, a ransom) is the GAME's to verify, never the judge's word -- NPCs never lie, the player cannot
// bluff a lever into existence; that check is RealLeverPresent on the adjudication facts, set by the caller, not here.

namespace CalradiaRemembers.Logic.Captivity
{
   /// <summary>Turns a captive player's free-text attempt into one lever of the closed catalogue, and builds the prompt the judge reads. Pure.</summary>
   public static class CaptiveAttemptJudgePolicy
   {
      /// <summary>The single label the judge must answer with for each lever. Kept short and upper-case so the parse is forgiving.</summary>
      public const string PersuasionLabel = "PERSUASION";

      /// <summary>Label for a leverage play (a secret, a bond, allies near, a ransom): the judge names it; the GAME verifies it is real.</summary>
      public const string LeverageLabel = "LEVERAGE";

      /// <summary>Label for setting the band against itself.</summary>
      public const string DiscordLabel = "DISCORD";

      /// <summary>Label for a bid to break free by the body.</summary>
      public const string EscapeLabel = "ESCAPE";

      /// <summary>Label for words with no lever behind them (begging, bluster): not an attempt that can win on its own.</summary>
      public const string NoneLabel = "NONE";

      /// <summary>
      ///   Builds the instruction a cheap judge model reads: the player's attempt and the closed catalogue, with the order
      ///   to answer with EXACTLY one label. It never asks the judge to decide the outcome, only to name the kind of lever.
      /// </summary>
      public static string JudgePrompt(string playerAttempt)
      {
         string attempt = string.IsNullOrWhiteSpace(playerAttempt) ? "(the prisoner said nothing of weight)" : playerAttempt.Trim();

         return
            "A prisoner, held and about to be used, has just tried something to get out of it. Read ONLY what they did or "
            + "said and name the KIND of attempt it is. Do NOT decide whether it works.\n\n"
            + "THE PRISONER'S ATTEMPT:\n" + attempt + "\n\n"
            + "Answer with EXACTLY ONE of these labels, nothing else:\n"
            + PersuasionLabel + " -- they plead, reason, flatter, or appeal to the captor's own interest, with nothing real behind it but words.\n"
            + LeverageLabel + " -- they threaten or offer something concrete: a secret, a bond or kin who will answer, allies near, a ransom, a trade.\n"
            + DiscordLabel + " -- they try to turn the captors against each other: jealousy over the spoils, a grudge, the chief's authority.\n"
            + EscapeLabel + " -- they try to break free by the body: slip a binding, grab a blade, run, fight.\n"
            + NoneLabel + " -- they do none of these: only fear, defiance, or words that carry no lever.";
      }

      /// <summary>
      ///   Reads the judge's reply into a lever. Forgiving: it matches a label anywhere in the reply, case-insensitively,
      ///   so a chatty answer still lands. Anything unrecognised, empty, or null falls to <see cref="CaptiveEscapeLever.None" />
      ///   -- a non-attempt the adjudication cannot turn into a win.
      /// </summary>
      public static CaptiveEscapeLever Classify(string judgeReply)
      {
         if (string.IsNullOrWhiteSpace(judgeReply)) return CaptiveEscapeLever.None;

         string r = judgeReply.ToUpperInvariant();

         // Order matters only in that each label is distinct; a reply naming two is read as the first found here.
         if (r.Contains(LeverageLabel)) return CaptiveEscapeLever.RealLeverage;
         if (r.Contains(DiscordLabel)) return CaptiveEscapeLever.SowDiscord;
         if (r.Contains(EscapeLabel)) return CaptiveEscapeLever.PhysicalEscape;
         if (r.Contains(PersuasionLabel)) return CaptiveEscapeLever.Persuasion;

         return CaptiveEscapeLever.None;
      }
   }
}
