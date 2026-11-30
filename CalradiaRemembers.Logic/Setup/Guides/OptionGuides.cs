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
      public static IReadOnlyList<OptionGuide> All => new[] {Conversations, Letters, ChatWindow, World, Adult, Relationships, Companions, Memory, Initiative, Providers, Diagnostics};

      /// <summary>The guide whose id is <paramref name="id" />, or null.</summary>
      public static OptionGuide Find(string id)
      {
         foreach (OptionGuide g in All)
            if (g.Id == id)
               return g;

         return null;
      }

      private static SetupLine Menu(string property, string english) => new("CR_MCM_" + property, english);

      private static OptionSpec Switch(string property, string english, SetupLine explain, Func<IReadOnlyDictionary<string, string>, bool> shownWhen = null,
                                       params string[] turnsOn)
         => new() {Property = property, Label = Menu(property, english), Explain = explain, Kind = OptionKind.Switch, ShownWhen = shownWhen, TurnsOn = turnsOn};

      private static OptionSpec Number(string property, string english, SetupLine explain, int min, int max, params OptionValue[] values)
         => new() {Property = property, Label = Menu(property, english), Explain = explain, Kind = OptionKind.Number, Min = min, Max = max, Values = values};

      // A number with two decimals (Chat Temperature, Presence Penalty).
      private static OptionSpec Decimal(string property, string english, SetupLine explain, double min, double max, params OptionValue[] values)
         => new() {Property = property, Label = Menu(property, english), Explain = explain, Kind = OptionKind.Number, Min = min, Max = max, Decimals = 2, Values = values};

      // A suggested number with two decimals and what it means.
      private static OptionValue D(double value, SetupLine hint) => new() {Value = value.ToString("F2", System.Globalization.CultureInfo.InvariantCulture), Hint = hint};

      // A number asked only when another setting makes it matter.
      private static OptionSpec NumberWhen(Func<IReadOnlyDictionary<string, string>, bool> shownWhen, string property, string english, SetupLine explain, int min, int max,
                                           params OptionValue[] values)
         => new() {Property = property, Label = Menu(property, english), Explain = explain, Kind = OptionKind.Number, Min = min, Max = max, Values = values, ShownWhen = shownWhen};

      private static OptionSpec Choice(string property, string english, SetupLine explain, params OptionValue[] values)
         => new() {Property = property, Label = Menu(property, english), Explain = explain, Kind = OptionKind.Choice, Values = values};

      // A choice whose values the menu fills at run time (the glue hands them in when the guide starts).
      private static OptionSpec ChoiceFromTheMenu(string property, string english, SetupLine explain)
         => new() {Property = property, Label = Menu(property, english), Explain = explain, Kind = OptionKind.Choice, ValuesFromTheMenu = true};

      // A choice asked only when another setting makes it matter.
      private static OptionSpec ChoiceWhen(Func<IReadOnlyDictionary<string, string>, bool> shownWhen, string property, string english, SetupLine explain,
                                           params OptionValue[] values)
         => new() {Property = property, Label = Menu(property, english), Explain = explain, Kind = OptionKind.Choice, Values = values, ShownWhen = shownWhen};

      private static OptionSpec Text(string property, string english, SetupLine explain, Func<IReadOnlyDictionary<string, string>, bool> shownWhen = null)
         => new() {Property = property, Label = Menu(property, english), Explain = explain, Kind = OptionKind.Text, ShownWhen = shownWhen};

      // The settings after the first asked only while a condition holds (the world's initiative: nothing after the pace matters
      // with the pace Off, WorldInitiativeBehavior), each keeping its own condition too.
      private static List<OptionSpec> AfterFirstOnlyWhen(Func<IReadOnlyDictionary<string, string>, bool> holds, List<OptionSpec> specs)
      {
         var gated = new List<OptionSpec>();
         for (var i = 0; i < specs.Count; i++)
         {
            OptionSpec o = specs[i];
            Func<IReadOnlyDictionary<string, string>, bool> own = o.ShownWhen;
            gated.Add(i == 0 ? o : new OptionSpec {
               Property = o.Property, Label = o.Label, Explain = o.Explain, Kind = o.Kind, Values = o.Values, Min = o.Min, Max = o.Max, Decimals = o.Decimals, TurnsOn = o.TurnsOn,
               ValuesFromTheMenu = o.ValuesFromTheMenu,
               ShownWhen = d => holds(d) && (own == null || own(d))
            });
         }

         return gated;
      }

      // True when a choice setting holds this English value.
      private static bool Is(IReadOnlyDictionary<string, string> d, string property, string value)
         => d.TryGetValue(property, out string v) && string.Equals(v, value, StringComparison.OrdinalIgnoreCase);

      // A menu choice: its English value, labelled by the menu's own translation id.
      private static OptionValue Pick(string property, string valueId, string english, SetupLine hint = null)
         => new() {Value = english, Label = new SetupLine("CR_MCM_" + property + "_" + valueId, english), Hint = hint};

      // A suggested number and what it means.
      private static OptionValue N(int value, SetupLine hint) => new() {Value = value.ToString(System.Globalization.CultureInfo.InvariantCulture), Hint = hint};

      private static bool On(IReadOnlyDictionary<string, string> d, string property) => d.TryGetValue(property, out string v) && v == "true";
   }
}
