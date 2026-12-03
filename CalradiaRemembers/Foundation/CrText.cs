// Code written by Gabriel Mailhot, 02/12/2026.

#region

using TaleWorlds.Localization;

#endregion

namespace CalradiaRemembers.Foundation
{
   /// <summary>
   ///   The one way the mod writes text for the player (Gabriel, 02/12/2026: every text CR shows must be translatable). The
   ///   text is written as the game's own tag, <c>"{=CR_SURFACE_Name}English with {NAME}"</c>: the active language's
   ///   std_*.xml supplies the words for that id, the English after the tag is the fallback, and the variables are filled
   ///   in after the lookup, so a translator can move them. Built when it is shown, never kept: a text held in a static
   ///   would not follow a change of language. TranslatableTextTests generates the English template from these literals.
   /// </summary>
   internal static class CrText
   {
      /// <summary>The text in the player's language.</summary>
      internal static string T(string tagged) => new TextObject(tagged).ToString();

      /// <summary>The text in the player's language, with its {NAME} variables filled in.</summary>
      internal static string T(string tagged, params (string Name, object Value)[] variables) => Of(tagged, variables).ToString();

      /// <summary>The same, as a TextObject, for the engine calls that take one.</summary>
      internal static TextObject Of(string tagged, params (string Name, object Value)[] variables)
      {
         var text = new TextObject(tagged);
         foreach ((string name, object value) in variables)
         {
            if (value is TextObject inner) text.SetTextVariable(name, inner);
            else text.SetTextVariable(name, value?.ToString() ?? "");
         }

         return text;
      }
   }
}
