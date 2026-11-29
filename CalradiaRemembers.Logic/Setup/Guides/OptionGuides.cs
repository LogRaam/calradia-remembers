// Code written by Gabriel Mailhot, 29/11/2026.
// The theme guides opened from MCM's Wizards group (Gabriel, 29/11/2026: "il faut rajouter les autres setups qui manquent",
// "par theme"). Each theme lives in a file of its own beside this one, with its lines (a partial SetupText, so the
// translators' template lists them). OptionGuidesTests checks every setting against CrSettings.cs: its menu id and name, its
// kind, a Choice's values, a Number's bounds; and that every setting of the menu is guided, but for a list that may only
// shrink.

#region

using System;
using System.Collections.Generic;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   /// <summary>The theme guides, and the helpers their files describe settings with.</summary>
   public static partial class OptionGuides
   {
      /// <summary>Every theme guide, in the order of the Wizards group.</summary>
      public static IReadOnlyList<OptionGuide> All => new[] {Diagnostics};

      /// <summary>The guide whose id is <paramref name="id" />, or null.</summary>
      public static OptionGuide Find(string id)
      {
         foreach (OptionGuide g in All)
            if (g.Id == id)
               return g;

         return null;
      }

      private static SetupLine Menu(string property, string english) => new("CR_MCM_" + property, english);

      private static OptionSpec Switch(string property, string english, SetupLine explain, Func<IReadOnlyDictionary<string, string>, bool> shownWhen = null)
         => new() {Property = property, Label = Menu(property, english), Explain = explain, Kind = OptionKind.Switch, ShownWhen = shownWhen};

      private static OptionSpec Number(string property, string english, SetupLine explain, int min, int max, params OptionValue[] values)
         => new() {Property = property, Label = Menu(property, english), Explain = explain, Kind = OptionKind.Number, Min = min, Max = max, Values = values};

      private static OptionSpec Choice(string property, string english, SetupLine explain, params OptionValue[] values)
         => new() {Property = property, Label = Menu(property, english), Explain = explain, Kind = OptionKind.Choice, Values = values};

      private static OptionSpec Text(string property, string english, SetupLine explain)
         => new() {Property = property, Label = Menu(property, english), Explain = explain, Kind = OptionKind.Text};

      // A menu choice: its English value, labelled by the menu's own translation id.
      private static OptionValue Pick(string property, string valueId, string english, SetupLine hint = null)
         => new() {Value = english, Label = new SetupLine("CR_MCM_" + property + "_" + valueId, english), Hint = hint};

      // A suggested number and what it means.
      private static OptionValue N(int value, SetupLine hint) => new() {Value = value.ToString(System.Globalization.CultureInfo.InvariantCulture), Hint = hint};

      private static bool On(IReadOnlyDictionary<string, string> d, string property) => d.TryGetValue(property, out string v) && v == "true";
   }
}
