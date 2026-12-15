// Code written by Gabriel Mailhot, 01/08/2026.
// Player report: a pregnant NPC woman has no idea she is pregnant in chat and denies it when asked,
// because her pregnancy state is never injected into the LLM prompt. This mirrors LifeStageDescriber's
// pattern (a raw fact turned into a short second-person phrase for the identity directive) but the
// stakes differ: the whole point here is the ACKNOWLEDGEMENT directive, not just flavour, since the
// entire bug is the NPC's denial. The father clause stays gated on namability so an affair or a
// faceless bandit conception never leaks the hidden father, preserving the bastard-secret pillar.
//
// But not from the first hour. whiskeypatt (Discord, 24/11/2026): she conceived during a scene and, riding off at the
// end of the same conversation, spoke of "a new child come spring". Gabriel (24/11/2026): "ça prend un délai avant que
// le NPC se rende compte qu'elle est enceinte." Before AwarenessThreshold of the term has run, no line is written: she
// does not know yet, so the prompt says nothing that would let her know.
//
// And the other way round. bdionysis80 (Discord, 07/12/2026): Dame Silvina, his secret lover with one son by him already
// born, began writing of "the boy who kicks", and when he objected, of a second child near her time. The game had no
// pregnancy. Nothing said she was NOT with child, and letters did not even carry this note. A woman bound to the
// player (wife, romance, mother of his child) who is not with child, or does not know it yet, is now told so, plainly,
// in talk and in letters: the world decides a pregnancy, never her pen.

namespace CalradiaRemembers.Logic
{
   /// <summary>
   ///   Turns a mother's pregnancy facts into the second-person line the NPC identity prompt renders,
   ///   so she is AWARE of her own pregnancy and never denies it (see file header for the bug this fixes).
   /// </summary>
   public static class PregnancyNotePolicy
   {
      /// <summary>
      ///   Below this elapsed fraction she does not know yet. A woman learns it some weeks in, from a missed course and
      ///   then another: a sixth of the term is six to seven weeks of a human forty, and six days of the game's default
      ///   36-day pregnancy.
      /// </summary>
      private const double AwarenessThreshold = 1d / 6d;

      /// <summary>
      ///   True once she knows she is with child: at least <see cref="AwarenessThreshold" /> of the term has run. False when the
      ///   term is unknown. The one gate both her prompt line and her letter to the player read.
      /// </summary>
      public static bool IsAware(int elapsedDays, int totalDurationDays)
         => totalDurationDays > 0 && (double) elapsedDays / totalDurationDays >= AwarenessThreshold;

      /// <summary>Below this elapsed fraction, the pregnancy reads as early / barely showing.</summary>
      private const double EarlyStageThreshold = 1d / 3d;

      /// <summary>At or above this elapsed fraction, the pregnancy reads as heavily along / near term.</summary>
      private const double LateStageThreshold = 2d / 3d;

      /// <summary>
      ///   What the mod knows about one mother's pregnancy, read off the campaign by the caller.
      ///   <para>
      ///     Named rather than positional (2026-09-10). Two of the three booleans decide whether the FATHER is
      ///     named at all, which is the bastard-secret pillar's whole hinge, and a swap between them or between
      ///     the two day counts compiled in silence: passing the days remaining where the total belongs turns a
      ///     woman near her term into one barely showing, and no test of the arithmetic would notice.
      ///   </para>
      /// </summary>
      public sealed class PregnancyFacts
      {
         /// <summary>She is carrying a child. False renders no line at all.</summary>
         public bool IsPregnant { get; set; }

         /// <summary>The player is the father, which is worth saying in his own presence.</summary>
         public bool FatherIsPlayer { get; set; }

         /// <summary>The father's name, used only when he may be named.</summary>
         public string FatherName { get; set; }

         /// <summary>
         ///   The father may be named. He is her legal spouse. An affair or a faceless bandit is NOT namable,
         ///   and she then stays evasive about who the father is while still owning the pregnancy itself.
         /// </summary>
         public bool FatherNamable { get; set; }

         /// <summary>Days still to run before the birth.</summary>
         public int DaysRemaining { get; set; }

         /// <summary>
         ///   The pregnancy model's full term in days. At or below zero the game could not resolve it, and the
         ///   line is omitted rather than guessed from a meaningless fraction.
         /// </summary>
         public int TotalDurationDays { get; set; }

         /// <summary>
         ///   Children she bore before this pregnancy. bdionysis80 (Nexus, 17/11/2026): pregnant a second time, his wife
         ///   "kept going back to the first pregnancy"; above zero the line says this one is new and the earlier is over.
         /// </summary>
         public int EarlierChildren { get; set; }

         /// <summary>
         ///   She is bound to the player: his spouse, in a romance with him (courting or deeper), or the mother of his child.
         ///   Not with child (or not knowing it yet), she is then told so, since that is where a pregnancy gets invented.
         /// </summary>
         public bool BoundToPlayer { get; set; }

         /// <summary>
         ///   The player, not her husband, is the father and she has told him so (she holds him dear: the same mothers who write
         ///   him the pregnancy letter, Gabriel 14/12/2026). She then knows the child is his and keeps it between the two of
         ///   them, instead of being as evasive about the father as with anyone else.
         /// </summary>
         public bool SharesTheSecretWithPlayer { get; set; }
      }

      /// <summary>
      ///   Describes a pregnant mother's state for the NPC identity directive. Returns "" when
      ///   <paramref name="isPregnant" /> is false or <paramref name="totalDurationDays" /> is unknown
      ///   (&lt;= 0), so the caller omits the line entirely rather than render a nonsensical stage, and "" while
      ///   too little of the term has run for her to know (see AwarenessThreshold).
      ///   The father clause is appended ONLY when <paramref name="fatherNamable" /> is true: a father
      ///   who is not the mother's legal spouse (an affair, or a faceless bandit) stays unnamed, so the
      ///   NPC remains evasive about the father while still acknowledging the pregnancy itself.
      /// </summary>
      public static string Describe(PregnancyFacts facts)
      {
         if (facts == null) return "";

         bool isPregnant = facts.IsPregnant;
         bool fatherIsPlayer = facts.FatherIsPlayer;
         string fatherName = facts.FatherName;
         bool fatherNamable = facts.FatherNamable;
         int daysRemaining = facts.DaysRemaining;
         int totalDurationDays = facts.TotalDurationDays;

         if (!isPregnant) return NotWithChild(facts);
         if (totalDurationDays <= 0) return "";

         int elapsed = totalDurationDays - daysRemaining;
         double fraction = Clamp((double) elapsed / totalDurationDays, 0d, 1d);
         if (fraction < AwarenessThreshold) return NotWithChild(facts);

         string stage = fraction < EarlyStageThreshold
            ? "in the early weeks of a pregnancy"
            : fraction < LateStageThreshold
               ? "visibly pregnant"
               : "heavily pregnant and near your term";

         string fatherClause = "";
         if (fatherNamable)
         {
            if (fatherIsPlayer)
               fatherClause = ", carrying the player's child";
            else if (!string.IsNullOrWhiteSpace(fatherName))
               fatherClause = $", carrying {fatherName}'s child";
         }
         // Her letter told the player the child is his: in talk she knows it too, and keeps it from everyone else.
         else if (fatherIsPlayer && facts.SharesTheSecretWithPlayer)
            fatherClause = ", carrying the player's child, a secret you share with him alone: never name him the father before anyone else";

         string newOne = facts.EarlierChildren <= 0
            ? ""
            : facts.EarlierChildren == 1
               ? " This is a new pregnancy: the child you bore before is already born, and that pregnancy is long over."
               : " This is a new pregnancy: the children you bore before are already born, and those pregnancies are long over.";

         return $"You are {stage}{fatherClause}.{newOne} You are aware of this and never deny being with child, " +
                "though you may be private about the details.";
      }

      /// <summary>
      ///   The line for a woman bound to the player who is not with child, or does not know it yet ("as far as you know" is
      ///   true either way, so it never lets her learn a pregnancy before her time). "" when she is not bound to him.
      /// </summary>
      private static string NotWithChild(PregnancyFacts facts)
      {
         if (!facts.BoundToPlayer) return "";

         string born = facts.EarlierChildren <= 0
            ? ""
            : facts.EarlierChildren == 1
               ? " The child you bore is already born, and no other is coming."
               : " The children you bore are already born, and no other is coming.";

         return "As far as you know, you are not with child." + born + " Never claim, announce or describe a pregnancy of " +
                "your own, in talk or in a letter: whether you carry a child is for the world to decide, not for you.";
      }

      #region private

      private static double Clamp(double value, double min, double max)
         => value < min
            ? min
            : value > max
               ? max
               : value;

      #endregion
   }
}
