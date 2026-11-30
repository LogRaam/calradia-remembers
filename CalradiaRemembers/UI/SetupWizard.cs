// Code written by Gabriel Mailhot, 29/11/2026.
// The setup guides opened from MCM (Wizards: "Connection setup", "Chat setup", since 29/11/2026 in their own group). AdaletNamluda55 (Discord,
// 29/11/2026) typed the mod's name into the PROSE model field and asked "What do I need to do from the very beginning to
// use Calradia Remembers properly?". Gabriel (29/11/2026): a guide that explains each step and fills the fields, opened by
// a button only, going through every role, in 2.9.0.
//
// The steps and their rules are SetupFlow's (Logic). Here: the game's own windows show each step, and at the end the
// answers are written into the live settings and saved. MCM 5.11.4 (decompiled 29/11/2026) edits the live instance and
// saves only what passed through its own undo stack, so the guide raises each change (the open screen redraws) and saves
// itself; Gabriel's in-game spike of 29/11/2026 confirmed the change shows at once and survives Done, Cancel and a restart.
// A key is never written to the log.

#region

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CalradiaRemembers.Foundation;
using CalradiaRemembers.Logic.Providers;
using CalradiaRemembers.Logic.Setup;
using MCM.Common;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

#endregion

namespace CalradiaRemembers.UI
{
   /// <summary>Shows a setup guide step by step and writes its answers into the settings at the end.</summary>
   internal static class SetupWizard
   {
      /// <summary>cr.test setup_wizard: replaces the save to disk, so a self-test never writes the player's settings file.</summary>
      internal static Action<CrSettings> SaveForDiagnostics;

      /// <summary>The MCM "Connection setup" button.</summary>
      internal static void OpenConnection() => Open(SetupGuide.Connection);

      /// <summary>The MCM "Chat setup" button.</summary>
      internal static void OpenChat() => Open(SetupGuide.Chat);

      /// <summary>What the settings hold now, as the guide reads them.</summary>
      internal static SetupSettings Read(CrSettings c)
      {
         var s = new SetupSettings();
         if (c == null) return s;

         s[SetupField.ProseProvider] = c.Provider?.SelectedValue ?? ProviderRolePolicy.OpenRouterValue;
         s[SetupField.ProseModel] = c.Model;
         s[SetupField.OpenRouterKey] = c.ApiKey;
         s[SetupField.NanoGptKey] = c.NanoGptApiKey;
         s[SetupField.LocalUrl] = c.CustomEndpointUrl;
         s[SetupField.LocalKey] = c.CustomApiKey;
         s[SetupField.LocalContext] = c.LocalContextTokens.ToString(CultureInfo.InvariantCulture);
         s[SetupField.Compact] = c.LeanPrompt ? "true" : "false";
         s[SetupField.InterpretProvider] = c.ActionInterpreterProvider?.SelectedValue;
         s[SetupField.InterpretModel] = c.ActionInterpreterModel;
         s[SetupField.InterpretUrl] = c.CustomEndpointUrlInterpret;
         s[SetupField.InterpretKey] = c.CustomApiKeyInterpret;
         s[SetupField.NsfwProvider] = c.CncProvider?.SelectedValue;
         s[SetupField.NsfwModel] = c.CncModel;
         s[SetupField.NsfwUrl] = c.CustomEndpointUrlNsfw;
         s[SetupField.NsfwKey] = c.CustomApiKeyNsfw;
         s[SetupField.BackgroundProvider] = c.HousekeepingProvider?.SelectedValue;
         s[SetupField.BackgroundModel] = c.HousekeepingModel;
         s[SetupField.BackgroundUrl] = c.CustomEndpointUrlHousekeeping;
         s[SetupField.BackgroundKey] = c.CustomApiKeyHousekeeping;
         s[SetupField.DramaturgeProvider] = c.DramaturgeProvider?.SelectedValue;
         s[SetupField.DramaturgeModel] = c.DramaturgeModel;
         s[SetupField.DramaturgeUrl] = c.CustomEndpointUrlDramaturge;
         s[SetupField.DramaturgeKey] = c.CustomApiKeyDramaturge;
         s[SetupField.Composition] = c.ChatCompositionModeSetting.Choice();
         s[SetupField.ReasoningEffort] = c.ReasoningEffort.Choice();
         s[SetupField.NsfwReasoningEffort] = c.NsfwReasoningEffort.Choice();
         s[SetupField.ComposedOpening] = c.ComposedOpening ? "true" : "false";
         s[SetupField.CharactersSetTheScene] = c.CharactersSetTheScene ? "true" : "false";
         s[SetupField.SceneNarration] = c.SceneNarration ? "true" : "false";
         s[SetupField.MeetingMemory] = c.MeetingMemory ? "true" : "false";
         s[SetupField.GeneratedDepth] = c.GeneratedDepth ? "true" : "false";
         s[SetupField.NarrativeStyle] = c.NarrativeStyle.Choice();

         return s;
      }

      /// <summary>
      ///   Writes what the guide changed into the live settings, tells the open MCM screen, and saves once. Returns the fields
      ///   written (never a value), or throws when the save fails.
      /// </summary>
      internal static IReadOnlyList<SetupField> Write(CrSettings c, SetupSession session)
      {
         var written = new List<SetupField>();
         var properties = new List<string>();
         foreach (SetupFieldInfo f in SetupFlow.Changed(session))
         {
            string property = Set(c, f.Field, session.Draft[f.Field]);
            if (property == null) continue;

            written.Add(f.Field);
            properties.Add(property);
         }

         Save(c, properties);

         return written;
      }

      #region the theme guides

      /// <summary>An MCM Wizards button of a theme guide (OptionGuides), by its id.</summary>
      internal static void OpenTheme(string id)
      {
         try
         {
            OptionGuide guide = OptionGuides.Find(id);
            CrSettings settings = CrSettings.Instance;
            if (guide == null || settings == null) return;

            ModLog.Info($"[SETUP] {guide.Id} guide opened.");
            Show(new OptionRun(OptionGuideFlow.Start(guide, ReadOptions(settings, guide), MenuValues(settings, guide))));
         }
         catch (Exception ex)
         {
            ModLog.Error($"[SETUP] the {id} guide could not open: {ex.GetType().Name}: {ex.Message}");
         }
      }

      /// <summary>What the settings hold now for a theme guide's settings, read by property name.</summary>
      internal static Dictionary<string, string> ReadOptions(CrSettings c, OptionGuide guide)
      {
         var d = new Dictionary<string, string>(StringComparer.Ordinal);
         foreach (string property in guide.Options.Select(o => o.Property).Concat(guide.Reads ?? Array.Empty<string>()))
         {
            object v = typeof(CrSettings).GetProperty(property)?.GetValue(c);
            d[property] = v switch {
               bool b => b ? "true" : "false",
               int i => i.ToString(CultureInfo.InvariantCulture),
               float f => f.ToString("F2", CultureInfo.InvariantCulture),
               string s => s,
               Dropdown<McmChoice> dropdown => dropdown.Choice() ?? "",
               // A provider list (read by the Providers guide's conditions, never written by a guide).
               Dropdown<string> list => list.SelectedValue ?? "",
               _ => ""
            };
         }

         return d;
      }

      /// <summary>The values the menu holds now for a guide's settings whose list is filled at run time (Prompt Profile).</summary>
      internal static Dictionary<string, IReadOnlyList<string>> MenuValues(CrSettings c, OptionGuide guide)
      {
         var d = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
         foreach (OptionSpec o in guide.Options.Where(o => o.ValuesFromTheMenu))
            d[o.Property] = typeof(CrSettings).GetProperty(o.Property)?.GetValue(c) is Dropdown<string> list ? list.ToList() : new List<string>();

         return d;
      }

      /// <summary>Writes what a theme guide changed into the live settings, tells the open MCM screen, saves once. Returns the properties written.</summary>
      internal static IReadOnlyList<string> WriteOptions(CrSettings c, OptionSession session)
      {
         var written = new List<string>();
         foreach (OptionSpec o in OptionGuideFlow.Changed(session))
         {
            System.Reflection.PropertyInfo p = typeof(CrSettings).GetProperty(o.Property);
            string v = session.Draft[o.Property] ?? "";
            if (p == null) continue;

            if (p.PropertyType == typeof(bool)) p.SetValue(c, v == "true");
            else if (p.PropertyType == typeof(int) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
               p.SetValue(c, (int) Math.Max(o.Min, Math.Min(o.Max, n)));
            else if (p.PropertyType == typeof(float) && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out double x))
               p.SetValue(c, (float) Math.Max(o.Min, Math.Min(o.Max, x)));
            else if (p.PropertyType == typeof(string)) p.SetValue(c, v);
            else if (p.GetValue(c) is Dropdown<string> list) { if (!Pick(list, v)) continue; }
            else if (!(p.GetValue(c) is Dropdown<McmChoice> dropdown) || !dropdown.Pick(v)) continue;

            written.Add(o.Property);
         }

         Save(c, written);

         return written;
      }

      private static void Save(CrSettings c, IReadOnlyCollection<string> properties)
      {
         if (properties.Count == 0) return;

         foreach (string p in properties.Distinct()) c.OnPropertyChanged(p);
         if (SaveForDiagnostics != null) SaveForDiagnostics(c);
         else MCM.Abstractions.BaseSettingsProvider.Instance?.SaveSettings(c);
      }

      #endregion

      #region showing the steps

      // A guide being walked: the connection and chat guides (SetupFlow) and the theme guides (OptionGuideFlow) show alike.
      private interface IGuideRun
      {
         string Name { get; }
         SetupLine Title { get; }
         string StepId { get; }
         bool IsOver { get; }
         bool WriteChosen { get; }
         bool OffersTest { get; }
         SetupStep Describe();
         SetupPhrase Check(string text);
         void Answer(string answer);
         void Back();
         IReadOnlyList<string> Write(CrSettings c);
      }

      private sealed class SetupRun : IGuideRun
      {
         private readonly SetupSession _s;
         public SetupRun(SetupSession s) => _s = s;
         public string Name => _s.Guide.ToString();
         public SetupLine Title => _s.Guide == SetupGuide.Connection ? SetupText.ConnectionTitle : SetupText.ChatTitle;
         public string StepId => _s.StepId;
         public bool IsOver => _s.IsOver;
         public bool WriteChosen => _s.WriteChosen;
         public bool OffersTest => _s.Guide == SetupGuide.Connection;
         public SetupStep Describe() => SetupFlow.Describe(_s);
         public SetupPhrase Check(string text) => SetupFlow.Check(_s, text);
         public void Answer(string answer) => SetupFlow.Answer(_s, answer);
         public void Back() => SetupFlow.Back(_s);
         public IReadOnlyList<string> Write(CrSettings c) => SetupWizard.Write(c, _s).Select(f => f.ToString()).ToList();
      }

      private sealed class OptionRun : IGuideRun
      {
         private readonly OptionSession _s;
         public OptionRun(OptionSession s) => _s = s;
         public string Name => _s.Guide.Id;
         public SetupLine Title => _s.Guide.Title;
         public string StepId => _s.StepId;
         public bool IsOver => _s.IsOver;
         public bool WriteChosen => _s.WriteChosen;
         public bool OffersTest => false;
         public SetupStep Describe() => OptionGuideFlow.Describe(_s);
         public SetupPhrase Check(string text) => OptionGuideFlow.Check(_s, text);
         public void Answer(string answer) => OptionGuideFlow.Answer(_s, answer);
         public void Back() => OptionGuideFlow.Back(_s);
         public IReadOnlyList<string> Write(CrSettings c) => WriteOptions(c, _s);
      }

      private static void Open(SetupGuide guide)
      {
         try
         {
            CrSettings settings = CrSettings.Instance;
            if (settings == null) return;

            SetupSession session = SetupFlow.Start(guide, Read(settings));
            ModLog.Info($"[SETUP] {guide} guide opened.");
            Show(new SetupRun(session));
         }
         catch (Exception ex)
         {
            ModLog.Error($"[SETUP] the guide could not open: {ex.GetType().Name}: {ex.Message}");
         }
      }

      private static void Show(IGuideRun run)
      {
         try
         {
            if (run.IsOver)
            {
               Finish(run);

               return;
            }

            SetupStep step = run.Describe();
            string title = Tr(run.Title);
            string body = string.Join("\n\n", step.Body.Select(Tr).Concat(step.Changes.Select(Row)));
            string second = Tr(step.CanGoBack ? SetupText.Back : SetupText.Quit);
            Action secondAction = () => Step(run, run.Back);

            switch (step.Kind)
            {
               case SetupStepKind.Info:
                  // The wider window of the mod's own, with the step's picture above the text when it has one (WizardInfoPopupPatch).
                  CrWizardImageWidget.Current = step.Image == null ? null : System.IO.Path.Combine(Paths.ModulePaths.Root, "GUI", "Images", step.Image);
                  InformationManager.ShowInquiry(WizardInfoPopupPatch.Mark(new InquiryData(title, body, true, true, Tr(SetupText.Next), second,
                                                                                           () => Step(run, () => run.Answer("")), secondAction)));
                  break;
               case SetupStepKind.Choice:
                  List<InquiryElement> elements = step.Choices.Select(ch => new InquiryElement(
                     ch.Value, Tr(ch.Label) + (ch.IsCurrent ? " " + Tr(SetupText.CurrentMark) : ""), null, true, ch.Hint == null ? null : Tr(ch.Hint))).ToList();
                  // The wider window of the mod's own (WizardPopupPatch): the explanation stands above the choices.
                  MBInformationManager.ShowMultiSelectionInquiry(WizardPopupPatch.Mark(new MultiSelectionInquiryData(
                     title, body, elements, true, 1, 1, Tr(SetupText.Next), second,
                     picked =>
                     {
                        if (picked?.FirstOrDefault()?.Identifier is string value) Step(run, () => run.Answer(value));
                        else Show(run);
                     },
                     _ => secondAction())));
                  break;
               default:
                  InformationManager.ShowTextInquiry(new TextInquiryData(
                     title, body, true, true, Tr(SetupText.Next), second,
                     text => Step(run, () => run.Answer(text)), secondAction,
                     step.Kind == SetupStepKind.Secret,
                     text =>
                     {
                        SetupPhrase problem = run.Check(text);

                        return new Tuple<bool, string>(problem == null, problem == null ? "" : Tr(problem));
                     },
                     "", step.Prefill));
                  break;
            }
         }
         catch (Exception ex)
         {
            ModLog.Error($"[SETUP] step {run.StepId} could not show: {ex.GetType().Name}: {ex.Message}");
         }
      }

      // One answer, then the next window. The step id is logged, never what was typed.
      private static void Step(IGuideRun run, Action act)
      {
         string from = run.StepId;
         act();
         ModLog.Info($"[SETUP] {from} -> {(run.IsOver ? run.WriteChosen ? "write" : "quit" : run.StepId)}");
         Show(run);
      }

      private static void Finish(IGuideRun run)
      {
         if (!run.WriteChosen)
         {
            ModLog.Info($"[SETUP] {run.Name} guide left, nothing written.");

            return;
         }

         string title = Tr(run.Title);
         try
         {
            IReadOnlyList<string> written = run.Write(CrSettings.Instance);
            ModLog.Info($"[SETUP] {run.Name} guide wrote {written.Count} setting(s): {string.Join(", ", written)}.");
         }
         catch (Exception ex)
         {
            ModLog.Error($"[SETUP] writing failed: {ex.GetType().Name}: {ex.Message}");
            InformationManager.ShowInquiry(new InquiryData(title, Tr(new SetupPhrase {
               Line = SetupText.WriteFailed, Vars = new Dictionary<string, string> {["REASON"] = ex.Message}
            }), true, false, Tr(SetupText.Close), null, null, null));

            return;
         }

         if (!run.OffersTest)
         {
            InformationManager.ShowInquiry(new InquiryData(title, Tr(SetupText.Written), true, false, Tr(SetupText.Close), null, null, null));

            return;
         }

         InformationManager.ShowInquiry(new InquiryData(title, Tr(SetupText.Written) + "\n\n" + Tr(SetupText.WrittenTest), true, true,
                                                        Tr(SetupText.TestNow), Tr(SetupText.Close), RunTest, null));
      }

      // The existing Test button of the prose provider: the same checks, the same popup.
      private static void RunTest()
      {
         ProviderKind kind = ProviderRolePolicy.ParseKind(CrSettings.Instance?.Provider?.SelectedValue, ProviderKind.OpenRouter);
         Action test = kind switch {
            ProviderKind.NanoGpt => CrSettings.NanoGptConnectionTest,
            ProviderKind.OpenAiCompatible => CrSettings.CustomConnectionTest,
            _ => CrSettings.ConnectionTest
         };
         test?.Invoke();
      }

      #endregion

      #region writing

      // Sets one field; returns the property name the open screen is told about, or null when the value cannot be set.
      private static string Set(CrSettings c, SetupField field, string v)
      {
         v ??= "";
         switch (field)
         {
            case SetupField.ProseProvider: return Pick(c.Provider, v) ? nameof(CrSettings.Provider) : null;
            case SetupField.ProseModel: c.Model = v; return nameof(CrSettings.Model);
            case SetupField.OpenRouterKey: c.ApiKey = v; return nameof(CrSettings.ApiKey);
            case SetupField.NanoGptKey: c.NanoGptApiKey = v; return nameof(CrSettings.NanoGptApiKey);
            case SetupField.LocalUrl: c.CustomEndpointUrl = v; return nameof(CrSettings.CustomEndpointUrl);
            case SetupField.LocalKey: c.CustomApiKey = v; return nameof(CrSettings.CustomApiKey);
            case SetupField.LocalContext:
               if (!int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) return null;
               c.LocalContextTokens = n;
               return nameof(CrSettings.LocalContextTokens);
            case SetupField.Compact: c.LeanPrompt = v == "true"; return nameof(CrSettings.LeanPrompt);
            case SetupField.InterpretProvider: return Pick(c.ActionInterpreterProvider, v) ? nameof(CrSettings.ActionInterpreterProvider) : null;
            case SetupField.InterpretModel: c.ActionInterpreterModel = v; return nameof(CrSettings.ActionInterpreterModel);
            case SetupField.InterpretUrl: c.CustomEndpointUrlInterpret = v; return nameof(CrSettings.CustomEndpointUrlInterpret);
            case SetupField.InterpretKey: c.CustomApiKeyInterpret = v; return nameof(CrSettings.CustomApiKeyInterpret);
            case SetupField.NsfwProvider: return Pick(c.CncProvider, v) ? nameof(CrSettings.CncProvider) : null;
            case SetupField.NsfwModel: c.CncModel = v; return nameof(CrSettings.CncModel);
            case SetupField.NsfwUrl: c.CustomEndpointUrlNsfw = v; return nameof(CrSettings.CustomEndpointUrlNsfw);
            case SetupField.NsfwKey: c.CustomApiKeyNsfw = v; return nameof(CrSettings.CustomApiKeyNsfw);
            case SetupField.BackgroundProvider: return Pick(c.HousekeepingProvider, v) ? nameof(CrSettings.HousekeepingProvider) : null;
            case SetupField.BackgroundModel: c.HousekeepingModel = v; return nameof(CrSettings.HousekeepingModel);
            case SetupField.BackgroundUrl: c.CustomEndpointUrlHousekeeping = v; return nameof(CrSettings.CustomEndpointUrlHousekeeping);
            case SetupField.BackgroundKey: c.CustomApiKeyHousekeeping = v; return nameof(CrSettings.CustomApiKeyHousekeeping);
            case SetupField.DramaturgeProvider: return Pick(c.DramaturgeProvider, v) ? nameof(CrSettings.DramaturgeProvider) : null;
            case SetupField.DramaturgeModel: c.DramaturgeModel = v; return nameof(CrSettings.DramaturgeModel);
            case SetupField.DramaturgeUrl: c.CustomEndpointUrlDramaturge = v; return nameof(CrSettings.CustomEndpointUrlDramaturge);
            case SetupField.DramaturgeKey: c.CustomApiKeyDramaturge = v; return nameof(CrSettings.CustomApiKeyDramaturge);
            case SetupField.Composition: return c.ChatCompositionModeSetting.Pick(v) ? nameof(CrSettings.ChatCompositionModeSetting) : null;
            case SetupField.ReasoningEffort: return c.ReasoningEffort.Pick(v) ? nameof(CrSettings.ReasoningEffort) : null;
            case SetupField.NsfwReasoningEffort: return c.NsfwReasoningEffort.Pick(v) ? nameof(CrSettings.NsfwReasoningEffort) : null;
            case SetupField.ComposedOpening: c.ComposedOpening = v == "true"; return nameof(CrSettings.ComposedOpening);
            case SetupField.CharactersSetTheScene: c.CharactersSetTheScene = v == "true"; return nameof(CrSettings.CharactersSetTheScene);
            case SetupField.SceneNarration: c.SceneNarration = v == "true"; return nameof(CrSettings.SceneNarration);
            case SetupField.MeetingMemory: c.MeetingMemory = v == "true"; return nameof(CrSettings.MeetingMemory);
            case SetupField.GeneratedDepth: c.GeneratedDepth = v == "true"; return nameof(CrSettings.GeneratedDepth);
            case SetupField.NarrativeStyle: return c.NarrativeStyle.Pick(v) ? nameof(CrSettings.NarrativeStyle) : null;
            default: return null;
         }
      }

      // A provider drop-down is moved, never replaced: the open MCM row listens to this very instance.
      private static bool Pick(Dropdown<string> dropdown, string value)
      {
         if (dropdown == null) return false;

         int i = 0;
         foreach (string option in dropdown)
         {
            if (string.Equals(option, value, StringComparison.OrdinalIgnoreCase))
            {
               dropdown.SelectedIndex = i;

               return true;
            }

            i++;
         }

         return false;
      }

      #endregion

      #region text

      private static string Tr(SetupLine line) => new TextObject(line.Tagged).ToString();

      private static string Tr(SetupPhrase phrase)
      {
         if (phrase == null) return "";

         var text = new TextObject(phrase.Line.Tagged);
         foreach (KeyValuePair<string, string> v in phrase.Vars)
         {
            string value = v.Value ?? "";
            // A role's name travels as a tagged line, translated here.
            text.SetTextVariable(v.Key, value.StartsWith("{=") ? new TextObject(value).ToString() : value);
         }

         return text.ToString();
      }

      private static string Row(SetupChange change)
         => Tr(new SetupPhrase {
            Line = SetupText.SummaryRow,
            Vars = new Dictionary<string, string> {["FIELD"] = Tr(change.Field.Label), ["OLD"] = Tr(change.Old), ["NEW"] = Tr(change.New)}
         });

      #endregion
   }
}
