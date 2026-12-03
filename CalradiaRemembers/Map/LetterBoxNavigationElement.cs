// Code written by Gabriel Mailhot, 30/10/2026.
// The letter box's button in the map's bottom bar (Gabriel, 30/10/2026: "un icone de lettre dans le UI MAP. Et qu'un
// chiffre apparait pour montrer le nombre de lettres accumulees pretes a lire"). Built like the council's: a genuine
// INavigationElement, so the bar lengthens for it and its click opens the box. HasAlert drives the bar's own badge,
// which shows the count (LetterBoxNavigationItemVM writes it); its tooltip says when an urgent letter waits.

#region

using CalradiaRemembers.Foundation;
using CalradiaRemembers.Letters;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Localization;

#endregion

namespace CalradiaRemembers.Map
{
   /// <summary>A bar navigation element whose "open" opens the letter box; its alert is "a letter waits".</summary>
   internal sealed class LetterBoxNavigationElement : INavigationElement
   {
      public string StringId => LetterBoxNavigationItemVM.ItemIdValue;

      public NavigationPermissionItem Permission => new NavigationPermissionItem(true, new TextObject(string.Empty));

      public bool IsLockingNavigation => false;
      public bool IsActive => LetterBoxWindow.IsOpen;
      public TextObject Tooltip => CrText.Of("{=CR_MAP_LetterBox}Letter box");
      public bool HasAlert => LetterBox.WaitingCountCached() > 0;

      public TextObject AlertTooltip
      {
         get
         {
            int n = LetterBox.WaitingCountCached();
            bool urgent = LetterBox.UrgentWaitsCached();

            if (n == 1)
               return urgent
                  ? CrText.Of("{=CR_MAP_OneLetterWaitsUrgent}A letter waits. One looks urgent.")
                  : CrText.Of("{=CR_MAP_OneLetterWaits}A letter waits.");

            return urgent
               ? CrText.Of("{=CR_MAP_LettersWaitUrgent}{COUNT} letters wait. One looks urgent.", ("COUNT", n))
               : CrText.Of("{=CR_MAP_LettersWait}{COUNT} letters wait.", ("COUNT", n));
         }
      }

      public void OpenView() => LetterBoxWindow.Open();

      public void OpenView(params object[] parameters) => LetterBoxWindow.Open();

      public void GoToLink() { }
   }
}
