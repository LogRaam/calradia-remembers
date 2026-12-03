// Code written by Gabriel Mailhot, 02/12/2026.
// The fixed words the chat prefabs show (the Classic and Manuscript skins and the council window are three skins of one
// ChatViewModel, so they bind the same properties). Gauntlet shows a prefab Text as written, so each label is bound here and
// built through CrText when read, never kept: it follows a change of language. A blank label in play means the binding
// sits in a list item's scope, where it must come from the item's own view model (see MemoryEntryViewModel).

#region

using CalradiaRemembers.Foundation;
using TaleWorlds.Library;

#endregion

namespace CalradiaRemembers.Chat
{
   public sealed partial class ChatViewModel
   {
      [DataSourceProperty]
      public string ReportLabel => CrText.T("{=CR_CHAT_Report}Report");

      [DataSourceProperty]
      public string ReportProblemLabel => CrText.T("{=CR_CHAT_ReportProblem}Report a problem");

      [DataSourceProperty]
      public string RequestPrivateLabel => CrText.T("{=CR_CHAT_RequestPrivate}Request Private");

      [DataSourceProperty]
      public string InviteLabel => CrText.T("{=CR_CHAT_InviteAccept}Invite");

      [DataSourceProperty]
      public string RoundTableLabel => CrText.T("{=CR_CHAT_RoundTable}Round Table");

      [DataSourceProperty]
      public string ScrollMoreHintLabel => CrText.T("{=CR_CHAT_ScrollMoreHint}scroll down to read more...");

      [DataSourceProperty]
      public string GiveGoldLabel => CrText.T("{=CR_CHAT_GiveGold}Give Gold");

      [DataSourceProperty]
      public string ActionLabelText => CrText.T("{=CR_CHAT_Action}Action");

      [DataSourceProperty]
      public string OptionsLabel => CrText.T("{=CR_CHAT_Options}Options");

      [DataSourceProperty]
      public string MemoriesLabel => CrText.T("{=CR_CHAT_Memories}Memories");

      [DataSourceProperty]
      public string EncyclopediaLabel => CrText.T("{=CR_CHAT_Encyclopedia}Encyclopedia");

      [DataSourceProperty]
      public string ContinueLabel => CrText.T("{=CR_CHAT_Continue}Continue");

      [DataSourceProperty]
      public string TrySomethingLabel => CrText.T("{=CR_CHAT_TrySomethingElse}Try something else");

      [DataSourceProperty]
      public string PleaseContinueLabel => CrText.T("{=CR_CHAT_PleaseContinue}Please continue");

      [DataSourceProperty]
      public string ClosePreviewLabel => CrText.T("{=CR_CHAT_ClosePreview}Close Preview");

      [DataSourceProperty]
      public string NoPictureYetLabel => CrText.T("{=CR_CHAT_NoPictureYet}No picture yet.");

      [DataSourceProperty]
      public string CloseLabel => CrText.T("{=CR_COMMON_Close}Close");

      [DataSourceProperty]
      public string DossierHowTheySeemLabel => CrText.T("{=CR_CHAT_DossierHowTheySeem}How they seem");

      [DataSourceProperty]
      public string DossierBackgroundLabel => CrText.T("{=CR_CHAT_DossierBackground}Background");

      [DataSourceProperty]
      public string DossierCharacterLabel => CrText.T("{=CR_CHAT_DossierCharacter}Character");

      [DataSourceProperty]
      public string DossierAppearanceLabel => CrText.T("{=CR_CHAT_DossierAppearance}Appearance");

      [DataSourceProperty]
      public string DossierLearnedLabel => CrText.T("{=CR_CHAT_DossierLearned}What you have learned");

      [DataSourceProperty]
      public string DossierHeartLabel => CrText.T("{=CR_CHAT_DossierHeart}Heart");

      [DataSourceProperty]
      public string DossierKindnessesLabel => CrText.T("{=CR_CHAT_DossierKindnesses}Kindnesses");

      [DataSourceProperty]
      public string DossierGrievancesLabel => CrText.T("{=CR_CHAT_DossierGrievances}Grievances");

      [DataSourceProperty]
      public string DossierAccordsLabel => CrText.T("{=CR_CHAT_DossierAccords}Standing accords");

      [DataSourceProperty]
      public string DossierTraumaLabel => CrText.T("{=CR_CHAT_DossierTrauma}Trauma");

      [DataSourceProperty]
      public string KillRollSuccessLabel => CrText.T("{=CR_CHAT_KillRollSuccess}SUCCESS");

      [DataSourceProperty]
      public string KillRollFailureLabel => CrText.T("{=CR_CHAT_KillRollFailure}FAILURE");

      [DataSourceProperty]
      public string KillRollStrikeLabel => CrText.T("{=CR_CHAT_KillRollStrike}Strike");

      [DataSourceProperty]
      public string KillRollStayLabel => CrText.T("{=CR_CHAT_KillRollStay}Stay your hand");
   }
}
