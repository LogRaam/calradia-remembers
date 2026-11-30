// Code written by Gabriel Mailhot, 29/11/2026.
// Gabriel (29/11/2026): "il faut rajouter les autres setups qui manquent. Un setup permet d'expliquer en detail ce que
// l'option fait.. et pourquoi le joueur voudrait le modifier. Il faut guider le joueur afin qu'il comprenne bien ce qu'il
// decidera." A guide per theme ("par theme"), in 2.9.0, a number chosen from a few explained values or typed ("valeurs
// proposees + la mienne").
//
// A theme guide is a list of settings, each with its explanation. For every setting the player reads what it does and why one
// would change it above the choices, in the same window (Gabriel, 29/11/2026: "il faudrait mettre le texte explicatif au-dessus
// des choix. Car lorsque je reviens aux choix, et que je veux relire l'explication, je ne peux pas"; it first had a window of
// its own, after his screenshot showed a long text squeezing the list; the list scrolls, the explanation must stay). A
// setting can be shown only when another makes it matter (a budget only with its switch on), and a switch can turn on what
// it needs. Nothing is written before a summary window lists every change and the player confirms.
//
// If this is wrong: a player changes what they did not understand, a setting that does nothing alone is turned on alone, or
// the guide writes what the player never confirmed.

#region

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   /// <summary>How a setting is set.</summary>
   public enum OptionKind
   {
      /// <summary>On or off ("true"/"false").</summary>
      Switch,

      /// <summary>One of the menu's own choices (their English values).</summary>
      Choice,

      /// <summary>A whole number: a few explained values, or typed within the menu's bounds.</summary>
      Number,

      /// <summary>Free text.</summary>
      Text
   }

   /// <summary>A value offered for a setting.</summary>
   public sealed class OptionValue
   {
      /// <summary>What is written (a choice's English value, a number, "true"/"false").</summary>
      public string Value { get; init; }

      /// <summary>The label; null shows the value itself (a number).</summary>
      public SetupLine Label { get; init; }

      /// <summary>What picking it means; may be null.</summary>
      public SetupLine Hint { get; init; }
   }

   /// <summary>One setting of a theme guide.</summary>
   public sealed class OptionSpec
   {
      /// <summary>The CrSettings property it writes.</summary>
      public string Property { get; init; }

      /// <summary>Its name as the menu shows it (the MCM id and English).</summary>
      public SetupLine Label { get; init; }

      /// <summary>What it does, why a player would change it, and what it costs.</summary>
      public SetupLine Explain { get; init; }

      /// <summary>How it is set.</summary>
      public OptionKind Kind { get; init; }

      /// <summary>The values offered: a Choice's every menu value, a Number's suggested values. Unused for Switch and Text.</summary>
      public IReadOnlyList<OptionValue> Values { get; init; } = Array.Empty<OptionValue>();

      /// <summary>A Number's lowest value (the menu's).</summary>
      public double Min { get; init; }

      /// <summary>A Number's highest value (the menu's).</summary>
      public double Max { get; init; }

      /// <summary>A Number's decimals: 0 for a whole number, 2 for a value such as 0.70 (Chat Temperature and Presence Penalty, two settings with decimals that the coverage test could not see).</summary>
      public int Decimals { get; init; }

      /// <summary>Asked only when this holds over the answers so far (a budget only with its switch on); null: always.</summary>
      public Func<IReadOnlyDictionary<string, string>, bool> ShownWhen { get; init; }

      /// <summary>Switches turned on with this one, because it does nothing without them.</summary>
      public IReadOnlyList<string> TurnsOn { get; init; } = Array.Empty<string>();

      /// <summary>
      ///   A Choice whose values the menu fills at run time (Prompt Profile: the profiles found on disk), handed in by the glue when
      ///   the guide starts; asked only when there are two or more to choose from.
      /// </summary>
      public bool ValuesFromTheMenu { get; init; }
   }

   /// <summary>A theme guide: a title, an opening window, and its settings in order.</summary>
   public sealed class OptionGuide
   {
      /// <summary>Stable id (the log, the tests).</summary>
      public string Id { get; init; }

      /// <summary>The windows' title, also the button's name.</summary>
      public SetupLine Title { get; init; }

      /// <summary>The opening window: what this theme is about.</summary>
      public SetupLine Intro { get; init; }

      /// <summary>The settings, in the order asked.</summary>
      public IReadOnlyList<OptionSpec> Options { get; init; }

      /// <summary>
      ///   Settings of the menu read for the guide's conditions only, never asked nor written (the Providers guide reads which
      ///   provider each role uses, so it asks OpenRouter's settings only of a player on OpenRouter).
      /// </summary>
      public IReadOnlyList<string> Reads { get; init; } = Array.Empty<string>();
   }

   /// <summary>A theme guide in progress.</summary>
   public sealed class OptionSession
   {
      internal OptionSession(OptionGuide guide, IReadOnlyDictionary<string, string> current, IReadOnlyDictionary<string, IReadOnlyList<string>> menuValues = null)
      {
         Guide = guide;
         foreach (OptionSpec o in guide.Options.Where(o => o.ValuesFromTheMenu))
            MenuValues[o.Property] = menuValues != null && menuValues.TryGetValue(o.Property, out IReadOnlyList<string> found) && found != null
               ? found.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => new OptionValue {Value = v}).ToList()
               : new List<OptionValue>();
         foreach (OptionSpec o in guide.Options)
         {
            string v = current != null && current.TryGetValue(o.Property, out string c) ? c ?? "" : "";
            Current[o.Property] = v;
            Draft[o.Property] = v;
         }

         // Read for the conditions only: never asked, so never changed, so never written (Changed walks Options).
         foreach (string r in guide.Reads ?? Array.Empty<string>())
         {
            string v = current != null && current.TryGetValue(r, out string c) ? c ?? "" : "";
            Current[r] = v;
            Draft[r] = v;
         }
      }

      /// <summary>Which guide.</summary>
      public OptionGuide Guide { get; }

      /// <summary>The values the menu holds now, for each setting whose values it fills at run time.</summary>
      public Dictionary<string, IReadOnlyList<OptionValue>> MenuValues { get; } = new(StringComparer.Ordinal);

      /// <summary>What the menu held when the guide opened, by property.</summary>
      public Dictionary<string, string> Current { get; } = new(StringComparer.Ordinal);

      /// <summary>The answers so far, over what the menu held.</summary>
      public Dictionary<string, string> Draft { get; } = new(StringComparer.Ordinal);

      /// <summary>The step shown now.</summary>
      public string StepId { get; internal set; }

      /// <summary>The steps before this one, newest last.</summary>
      internal List<string> History { get; } = new();

      /// <summary>Settings whose player chose to type a number.</summary>
      internal HashSet<string> Typing { get; } = new(StringComparer.Ordinal);

      /// <summary>The player chose Write.</summary>
      public bool WriteChosen { get; internal set; }

      /// <summary>The guide is over (written or quit).</summary>
      public bool IsOver { get; internal set; }
   }

   /// <summary>The steps of a theme guide, the answers they take, and the changes they lead to. Pure.</summary>
   public static class OptionGuideFlow
   {
      /// <summary>A Number choice: type a value.</summary>
      public const string TypeValue = "type";

      private const string Intro = "intro";
      private const string Summary = "summary";
      private const string Confirm = "confirm";
      private const string TypedSuffix = ".typed";

      /// <summary>Opens a guide over what the menu holds now (by property, as the glue reads it).</summary>
      public static OptionSession Start(OptionGuide guide, IReadOnlyDictionary<string, string> current, IReadOnlyDictionary<string, IReadOnlyList<string>> menuValues = null)
      {
         var s = new OptionSession(guide, current, menuValues);
         s.StepId = Sequence(s).First();

         return s;
      }

      /// <summary>The step to show now.</summary>
      public static SetupStep Describe(OptionSession s)
      {
         string id = s.StepId;
         bool back = s.History.Count > 0;
         switch (id)
         {
            case Intro:
               return Info(id, false, P(s.Guide.Intro));
            case Summary:
               IReadOnlyList<OptionSpec> changed = Changed(s);

               return new SetupStep {
                  Id = id, Kind = SetupStepKind.Info, CanGoBack = true,
                  Body = new[] {P(changed.Count == 0 ? SetupText.SummaryNone : SetupText.SummaryAsk)},
                  Changes = changed.Select(o => new SetupChange {Label = o.Label, Old = Shown(o, s.Current[o.Property]), New = Shown(o, s.Draft[o.Property])}).ToList()
               };
            case Confirm:
               var choices = new List<SetupChoice>();
               if (Changed(s).Count > 0) choices.Add(C(SetupFlow.WriteValue, P(SetupText.SummaryWrite), null));
               choices.Add(C(SetupFlow.BackValue, P(SetupText.SummaryBack), null));
               choices.Add(C(SetupFlow.QuitValue, P(SetupText.SummaryQuit), null));

               return new SetupStep {Id = id, Kind = SetupStepKind.Choice, Body = new[] {P(SetupText.OptionConfirm)}, Choices = choices, CanGoBack = true};
         }

         OptionSpec o = Spec(s, id, out string part);
         string now = s.Draft[o.Property];
         switch (part)
         {
            case TypedSuffix:
               return new SetupStep {
                  Id = id, Kind = SetupStepKind.Text, CanGoBack = true, Prefill = now,
                  Body = new[] {new SetupPhrase {Line = NumberLine(o), Vars = Bounds(o)}}
               };
         }

         SetupPhrase ask = P(o.Explain);
         switch (o.Kind)
         {
            case OptionKind.Switch:
               return Choice(id, ask, Mark(new List<SetupChoice> {C("true", P(SetupText.On), null), C("false", P(SetupText.Off), null)}, now));
            case OptionKind.Choice:
               return Choice(id, ask, Mark(ValuesOf(s, o).Select(v => C(v.Value, Label(v), v.Hint == null ? null : P(v.Hint))).ToList(), now));
            case OptionKind.Number:
               List<SetupChoice> list = o.Values.Select(v => C(v.Value, Label(v), v.Hint == null ? null : P(v.Hint))).ToList();
               if (now.Length > 0 && list.All(c => c.Value != now)) list.Add(C(SetupFlow.KeepValue, new SetupPhrase {Line = SetupText.OptionKeep, Vars = new Dictionary<string, string> {["VALUE"] = now}}, null));
               list.Add(C(TypeValue, P(SetupText.OptionType), null));

               return Choice(id, ask, Mark(list, list.Any(c => c.Value == now) ? now : SetupFlow.KeepValue));
            default:
               return new SetupStep {Id = id, Kind = SetupStepKind.Text, CanGoBack = true, Prefill = now, Body = new[] {P(o.Explain)}};
         }
      }

      /// <summary>Why a typed answer cannot be taken, or null when it can.</summary>
      public static SetupPhrase Check(OptionSession s, string text)
      {
         if (!s.StepId.EndsWith(TypedSuffix, StringComparison.Ordinal)) return null;

         OptionSpec o = Spec(s, s.StepId, out _);

         return TypedNumber(o, text) != null ? null : new SetupPhrase {Line = NumberLine(o), Vars = Bounds(o)};
      }

      /// <summary>Takes the answer to the step shown and moves on; an answer the step did not offer is ignored.</summary>
      public static void Answer(OptionSession s, string answer)
      {
         if (s.IsOver) return;

         string a = answer ?? "";
         SetupStep step = Describe(s);
         if (step.Kind == SetupStepKind.Choice && step.Choices.All(c => c.Value != a)) return;
         if (step.Kind == SetupStepKind.Text && Check(s, a) != null) return;

         if (s.StepId == Confirm)
         {
            if (a == SetupFlow.BackValue)
            {
               Back(s);

               return;
            }

            s.WriteChosen = a == SetupFlow.WriteValue;
            s.IsOver = true;

            return;
         }

         if (s.StepId != Intro && s.StepId != Summary) Apply(s, a);

         List<string> seq = Sequence(s);
         int at = seq.IndexOf(s.StepId);
         s.History.Add(s.StepId);
         s.StepId = seq[Math.Min(at + 1, seq.Count - 1)];
      }

      /// <summary>Back one step; on the first, the guide is left.</summary>
      public static void Back(OptionSession s)
      {
         if (s.History.Count == 0)
         {
            s.WriteChosen = false;
            s.IsOver = true;

            return;
         }

         s.StepId = s.History[s.History.Count - 1];
         s.History.RemoveAt(s.History.Count - 1);
      }

      /// <summary>The settings the draft changes, in the guide's order.</summary>
      public static IReadOnlyList<OptionSpec> Changed(OptionSession s)
         => s.Guide.Options.Where(o => !string.Equals(s.Current[o.Property], s.Draft[o.Property], StringComparison.Ordinal)).ToList();

      /// <summary>A value as the windows show it: a switch as On/Off, a choice by its label, a blank said.</summary>
      public static SetupPhrase Shown(OptionSpec o, string value)
      {
         string v = (value ?? "").Trim();
         if (v.Length == 0) return P(SetupText.Blank);
         if (o.Kind == OptionKind.Switch) return P(v == "true" ? SetupText.On : SetupText.Off);
         OptionValue known = o.Kind == OptionKind.Choice ? o.Values.FirstOrDefault(x => string.Equals(x.Value, v, StringComparison.OrdinalIgnoreCase)) : null;

         return known?.Label != null ? P(known.Label) : Plain(v);
      }

      #region the way through

      private static List<string> Sequence(OptionSession s)
      {
         var seq = new List<string> {Intro};
         foreach (OptionSpec o in s.Guide.Options.Where(o => (o.ShownWhen == null || o.ShownWhen(s.Draft)) && (!o.ValuesFromTheMenu || ValuesOf(s, o).Count >= 2)))
         {
            seq.Add(o.Property);
            if (o.Kind == OptionKind.Number && s.Typing.Contains(o.Property)) seq.Add(o.Property + TypedSuffix);
         }

         seq.Add(Summary);
         seq.Add(Confirm);

         return seq;
      }

      private static void Apply(OptionSession s, string a)
      {
         OptionSpec o = Spec(s, s.StepId, out string part);
         if (part == TypedSuffix)
         {
            s.Draft[o.Property] = TypedNumber(o, a);

            return;
         }

         if (o.Kind == OptionKind.Number)
         {
            if (a == TypeValue)
            {
               s.Typing.Add(o.Property);

               return;
            }

            s.Typing.Remove(o.Property);
            if (a == SetupFlow.KeepValue) return;
         }

         s.Draft[o.Property] = o.Kind == OptionKind.Text ? a.Trim() : a;
         // A switch that does nothing alone turns on what it needs; turned off, those go back to what the menu held.
         foreach (string needed in o.TurnsOn.Where(s.Draft.ContainsKey))
            s.Draft[needed] = a == "true" ? "true" : s.Current[needed];
      }

      private static OptionSpec Spec(OptionSession s, string id, out string part)
      {
         part = id.EndsWith(TypedSuffix, StringComparison.Ordinal) ? TypedSuffix : "";
         string property = id.Substring(0, id.Length - part.Length);

         return s.Guide.Options.FirstOrDefault(o => o.Property == property) ?? throw new InvalidOperationException("Unknown option step: " + id);
      }

      #endregion

      #region helpers

      private static Dictionary<string, string> Bounds(OptionSpec o)
         => new() {["MIN"] = o.Min.ToString("F" + o.Decimals, CultureInfo.InvariantCulture), ["MAX"] = o.Max.ToString("F" + o.Decimals, CultureInfo.InvariantCulture)};

      private static SetupLine NumberLine(OptionSpec o) => o.Decimals > 0 ? SetupText.OptionDecimal : SetupText.OptionNumber;

      // A typed number written as the menu holds it (a whole number, or with its decimals), or null when it is not one or out of bounds.
      private static string TypedNumber(OptionSpec o, string text)
      {
         string t = (text ?? "").Trim();
         if (o.Decimals == 0)
            return int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n >= o.Min && n <= o.Max ? n.ToString(CultureInfo.InvariantCulture) : null;

         if (!double.TryParse(t.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double x)) return null;
         double rounded = Math.Round(x, o.Decimals);

         return rounded >= Math.Round(o.Min, o.Decimals) && rounded <= Math.Round(o.Max, o.Decimals) ? rounded.ToString("F" + o.Decimals, CultureInfo.InvariantCulture) : null;
      }

      private static SetupPhrase Label(OptionValue v) => v.Label != null ? P(v.Label) : Plain(v.Value);

      // A Choice's values: its own, or the ones the menu filled at run time.
      private static IReadOnlyList<OptionValue> ValuesOf(OptionSession s, OptionSpec o)
         => o.ValuesFromTheMenu ? s.MenuValues.TryGetValue(o.Property, out IReadOnlyList<OptionValue> v) ? v : Array.Empty<OptionValue>() : o.Values;


      private static SetupPhrase P(SetupLine line) => new() {Line = line};

      private static SetupPhrase Plain(string v) => new() {Line = new SetupLine("CR_WIZ_Value", "{V}"), Vars = new Dictionary<string, string> {["V"] = v}};

      private static SetupChoice C(string value, SetupPhrase label, SetupPhrase hint) => new() {Value = value, Label = label, Hint = hint};

      private static SetupStep Info(string id, bool back, params SetupPhrase[] body) => new() {Id = id, Kind = SetupStepKind.Info, Body = body, CanGoBack = back};

      private static SetupStep Choice(string id, SetupPhrase ask, IReadOnlyList<SetupChoice> choices)
         => new() {Id = id, Kind = SetupStepKind.Choice, Body = new[] {ask}, Choices = choices, CanGoBack = true};

      private static IReadOnlyList<SetupChoice> Mark(List<SetupChoice> list, string current)
         => list.Select(c => string.Equals(c.Value, current, StringComparison.OrdinalIgnoreCase)
                           ? new SetupChoice {Value = c.Value, Label = c.Label, Hint = c.Hint, IsCurrent = true}
                           : c).ToList();

      #endregion
   }
}
