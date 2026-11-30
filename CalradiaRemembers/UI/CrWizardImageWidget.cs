// Code written by Gabriel Mailhot, 29/11/2026.
// The picture above a setup guide's text (Gabriel, 29/11/2026: "des images pour aider le joueur a comprendre? Comme par
// exemple si on explique comment le mode Enhanced fonctionne"). The guide windows are bound to the game's own view models,
// which carry no picture, so the guide names the picture of the window it is about to open (Current) and this widget, made
// when that window's movie loads, shows it; with none, it hides and takes no room.

#region

using CalradiaRemembers.Portraits;
using TaleWorlds.GauntletUI;

#endregion

namespace CalradiaRemembers.UI
{
   /// <summary>Shows the picture the setup guide named for the window being opened, or hides.</summary>
   public class CrWizardImageWidget : CrRuntimeImageWidget
   {
      /// <summary>The full path of the picture of the guide window about to open; null for none.</summary>
      internal static string Current;

      public CrWizardImageWidget(UIContext context) : base(context)
      {
         CorrectRedBlue = false;
         string path = Current;
         IsVisible = !string.IsNullOrEmpty(path) && System.IO.File.Exists(path);
         if (IsVisible) ImagePath = path;
      }
   }
}
