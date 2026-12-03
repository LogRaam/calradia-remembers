// Code written by Gabriel Mailhot, 29/11/2026.
// The two setup guides as a sequence of steps, decided from the answers so far. AdaletNamluda55 (Discord, 29/11/2026)
// typed the mod's own name into the PROSE model field and read "HTTP 401: User not found" as a bad key; he asked "What do
// I need to do from the very beginning to use Calradia Remembers properly?". Gabriel (29/11/2026): a guide opened by a
// button in MCM ("le bouton uniquement car un joueur qui a déjà joué connaît le menu"), going through every role ("le
// wizard complet avec le choix de toutes les options concernées"), in 2.9.0.
//
// The rules the guide keeps:
// - Nothing is written before the summary's "Write": the guide edits a copy (Draft) of what the menu holds (Current).
// - Each step starts from what is set now, so a player who runs it again keeps what he has unless he changes it.
// - A key is never prefilled nor shown: an empty field keeps the key already set.
// - "The same as PROSE" writes a BLANK model, so the role follows the prose model if it changes later.
// - A typed model id is refused only when it cannot be one (ModelIdShapePolicy).
// - Answers are values, never the shown text, so a translation cannot change what is written.

#region

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CalradiaRemembers.Logic.Providers;

#endregion

namespace CalradiaRemembers.Logic.Setup
{
   /// <summary>Which guide.</summary>
   public enum SetupGuide
   {
      /// <summary>Provider, keys, models of every role.</summary>
      Connection,

      /// <summary>Chat composition and reasoning effort.</summary>
      Chat
   }

   /// <summary>How a step asks.</summary>
   public enum SetupStepKind
   {
      /// <summary>Text to read: Next, and Back or Quit.</summary>
      Info,

      /// <summary>Pick one choice.</summary>
      Choice,

      /// <summary>Type a value.</summary>
      Text,

      /// <summary>Type a value that is hidden as it is typed (a key).</summary>
      Secret
   }

   /// <summary>A line with its variables filled.</summary>
   public sealed class SetupPhrase
   {
      /// <summary>The line.</summary>
      public SetupLine Line { get; init; }

      /// <summary>Its variables (name without braces, value).</summary>
      public IReadOnlyDictionary<string, string> Vars { get; init; } = new Dictionary<string, string>();

      /// <summary>
      ///   The English text with its variables filled (the glue translates through the line's id instead). A variable may itself
      ///   be a tagged line ("{=id}English", a role's name): the glue translates it, the English shows its English.
      /// </summary>
      public string English => Vars.Aggregate(Line.English, (s, kv) => s.Replace("{" + kv.Key + "}", Untag(kv.Value)));

      /// <summary>A tagged line's English, or the value as it is.</summary>
      public static string Untag(string value)
      {
         string v = value ?? "";
         int close = v.IndexOf('}');

         return v.StartsWith("{=") && close > 0 ? v.Substring(close + 1) : v;
      }
   }

   /// <summary>One choice of a Choice step: the value written, the label shown, a hint.</summary>
   public sealed class SetupChoice
   {
      /// <summary>What the answer means (never shown, never translated).</summary>
      public string Value { get; init; }

      /// <summary>The label.</summary>
      public SetupPhrase Label { get; init; }

      /// <summary>The hint shown beside it, or null.</summary>
      public SetupPhrase Hint { get; init; }

      /// <summary>What the menu holds now: the guide marks it, so keeping it is one click.</summary>
      public bool IsCurrent { get; init; }
   }

   /// <summary>One line of the summary: a field, what it holds, what it will hold.</summary>
   public sealed class SetupChange
   {
      /// <summary>The field, with its menu label (the connection and chat guides).</summary>
      public SetupFieldInfo Field { get; init; }

      /// <summary>The setting's menu name (a theme guide's; the two first guides read Field.Label).</summary>
      public SetupLine Label { get; init; }

      /// <summary>What it holds now, as shown.</summary>
      public SetupPhrase Old { get; init; }

      /// <summary>What it will hold, as shown.</summary>
      public SetupPhrase New { get; init; }
   }

   /// <summary>What the guide shows now.</summary>
   public sealed class SetupStep
   {
      /// <summary>The step's id (stable, for the log and the tests).</summary>
      public string Id { get; init; }

      /// <summary>How it asks.</summary>
      public SetupStepKind Kind { get; init; }

      /// <summary>The paragraphs of its text.</summary>
      public IReadOnlyList<SetupPhrase> Body { get; init; }

      /// <summary>The choices of a Choice step.</summary>
      public IReadOnlyList<SetupChoice> Choices { get; init; } = Array.Empty<SetupChoice>();

      /// <summary>The summary's changes (summary step only).</summary>
      public IReadOnlyList<SetupChange> Changes { get; init; } = Array.Empty<SetupChange>();

      /// <summary>What a Text step's field opens holding.</summary>
      public string Prefill { get; init; } = "";

      /// <summary>False on the first step: its second button quits.</summary>
      public bool CanGoBack { get; init; }

      /// <summary>A picture shown above the text (a file in the module's GUI/Images), or null.</summary>
      public string Image { get; init; }
   }

   /// <summary>A guide in progress: what the menu holds, the draft, and the way here.</summary>
   public sealed class SetupSession
   {
      internal SetupSession(SetupGuide guide, SetupSettings current)
      {
         Guide = guide;
         Current = current.Copy();
         Draft = current.Copy();
      }

      /// <summary>Which guide.</summary>
      public SetupGuide Guide { get; }

      /// <summary>What the menu held when the guide opened.</summary>
      public SetupSettings Current { get; }

      /// <summary>The answers so far, over what the menu held.</summary>
      public SetupSettings Draft { get; }

      /// <summary>The step shown now.</summary>
      public string StepId { get; internal set; }

      /// <summary>The steps before this one, newest last.</summary>
      internal List<string> History { get; } = new();

      /// <summary>Intents that shape the way on (typing a model, going through the roles, a role's own server).</summary>
      internal HashSet<string> Flags { get; } = new();

      /// <summary>The player chose Write on the summary.</summary>
      public bool WriteChosen { get; internal set; }

      /// <summary>The guide is over (written or quit).</summary>
      public bool IsOver { get; internal set; }
   }

   /// <summary>The steps of the two guides, the answers they take, and the changes they lead to.</summary>
   public static class SetupFlow
   {
      /// <summary>A choice value: keep what is set.</summary>
      public const string KeepValue = "keep";

      /// <summary>A choice value: type a model id.</summary>
      public const string TypeValue = "type";

      /// <summary>A choice value: the same as PROSE (writes a blank model).</summary>
      public const string SameValue = "same";

      /// <summary>A summary choice: write.</summary>
      public const string WriteValue = "write";

      /// <summary>A summary choice: go back.</summary>
      public const string BackValue = "back";

      /// <summary>A summary choice: quit.</summary>
      public const string QuitValue = "quit";

      /// <summary>The context at or below which the compact prompt is advised (4k to 8k models, the LeanPrompt hint).</summary>
      public const int CompactAdvisedUpTo = 8192;

      /// <summary>The largest context the menu takes (CrSettings LocalContextTokens).</summary>
      public const int MaxContext = 262144;

      private const string Intro = "intro";
      private const string ProseProviderStep = "prose.provider";
      private const string OpenRouterKeyStep = "key.openrouter";
      private const string NanoGptKeyStep = "key.nanogpt";
      private const string LocalUrlStep = "local.url";
      private const string LocalKeyStep = "local.key";
      private const string LocalContextStep = "local.context";
      private const string CompactStep = "local.compact";
      private const string ProseModelStep = "prose.model";
      private const string ProseTypedStep = "prose.typed";
      private const string RolesStep = "roles";
      private const string ChatIntro = "chat.intro";
      private const string CompositionStep = "chat.composition";
      private const string ModeStep = "chat.mode";
      private const string OpeningStep = "chat.opening";
      private const string MeetingsStep = "chat.meetings";
      private const string DepthStep = "chat.depth";
      private const string StyleStep = "chat.style";

      /// <summary>Narrative style: the menu's two values.</summary>
      public const string RoleplayStyle = "Roleplay (asterisks, first person)", NovelStyle = "Novel (third person, quoted speech)";
      private const string ReasoningStep = "chat.reasoning";
      private const string NsfwReasoningStep = "chat.nsfwreasoning";
      private const string SummaryStep = "summary";

      private static readonly string[] Efforts = {"Default", "Off", "Minimal", "Low", "Medium", "High"};

      /// <summary>Opens a guide over what the menu holds now.</summary>
      public static SetupSession Start(SetupGuide guide, SetupSettings current)
      {
         var session = new SetupSession(guide, current ?? new SetupSettings());
         session.StepId = Sequence(session).First();

         return session;
      }

      /// <summary>The step to show now.</summary>
      public static SetupStep Describe(SetupSession s)
      {
         string id = s.StepId;
         bool back = s.History.Count > 0;
         SetupSettings d = s.Draft;

         switch (id)
         {
            case Intro:
               return Info(id, false, P(SetupText.ConnectionIntro));
            case ChatIntro:
               return Info(id, false, P(SetupText.ChatIntro));
            case ProseProviderStep:
               return Choice(id, back, new[] {P(SetupText.ProviderAsk)}, ProviderChoices(null, d[SetupField.ProseProvider]));
            case OpenRouterKeyStep:
               return KeyStep(id, back, SetupText.OpenRouterKeyAsk, SetupText.KeyKeep, d[SetupField.OpenRouterKey]);
            case NanoGptKeyStep:
               return KeyStep(id, back, SetupText.NanoGptKeyAsk, SetupText.KeyKeep, d[SetupField.NanoGptKey]);
            case LocalUrlStep:
               return Text(id, back, Fallback(d[SetupField.LocalUrl], "http://localhost:1234/v1"), P(SetupText.LocalUrlAsk));
            case LocalKeyStep:
               return KeyStep(id, back, SetupText.LocalKeyAsk, SetupText.LocalKeyKeep, d[SetupField.LocalKey]);
            case LocalContextStep:
               return Text(id, back, Fallback(d[SetupField.LocalContext] == "0" ? "" : d[SetupField.LocalContext], "8192"), P(SetupText.LocalContextAsk));
            case CompactStep:
               return CompactChoice(id, back, d);
            case ProseModelStep:
               return Choice(id, back, new[] {P(ProseKind(d) == ProviderKind.NanoGpt ? SetupText.ProseModelAskNanoGpt : SetupText.ProseModelAsk)}, ModelChoices(null, d));
            case ProseTypedStep:
               return Text(id, back, TypedPrefill(ProseKind(d), d[SetupField.ProseModel]), P(TypedAsk(ProseKind(d))));
            case RolesStep:
               return Choice(id, back, new[] {P(SetupText.RolesAsk)}, new List<SetupChoice> {
                  C(KeepValue, P(SetupText.RolesKeep), P(SetupText.RolesKeepHint)),
                  C("set", P(SetupText.RolesSet), P(SetupText.RolesSetHint))
               });
            case CompositionStep:
               return Choice(id, back, new[] {P(SetupText.CompositionAsk)}, Mark(new List<SetupChoice> {
                  C("Standard", P(SetupText.CompositionStandard), P(SetupText.CompositionStandardHint)),
                  C("Enhanced", P(SetupText.CompositionEnhanced), P(SetupText.CompositionEnhancedHint)),
                  C("Dramaturge", P(SetupText.CompositionDramaturge), P(SetupText.CompositionDramaturgeHint))
               }, d[SetupField.Composition]));
            case ModeStep:
               // A drawing of who does what in the mode picked (Gabriel, 29/11/2026: "des images pour aider le joueur a comprendre?
               // Comme par exemple si on explique comment le mode Enhanced fonctionne").
               return new SetupStep {Id = id, Kind = SetupStepKind.Info, Body = new[] {P(ModeExplained(d[SetupField.Composition]))}, CanGoBack = back,
                                     Image = ModeImage(d[SetupField.Composition])};
            case OpeningStep:
               return Switch(id, back, SetupText.OpeningAsk, d[SetupField.ComposedOpening]);
            case MeetingsStep:
               return Switch(id, back, SetupText.MeetingsAsk, d[SetupField.MeetingMemory]);
            case DepthStep:
               return Switch(id, back, SetupText.DepthAsk, d[SetupField.GeneratedDepth]);
            case StyleStep:
               return Choice(id, back, new[] {P(SetupText.StyleAsk)}, Mark(new List<SetupChoice> {
                  C(RoleplayStyle, P(SetupText.StyleRoleplay), null), C(NovelStyle, P(SetupText.StyleNovel), null)
               }, d[SetupField.NarrativeStyle]));
            case ReasoningStep:
               return Choice(id, back, new[] {P(SetupText.ReasoningAsk)}, Mark(EffortChoices(false), d[SetupField.ReasoningEffort]));
            case NsfwReasoningStep:
               return Choice(id, back, new[] {P(SetupText.NsfwReasoningAsk)}, Mark(EffortChoices(true), d[SetupField.NsfwReasoningEffort]));
            case SummaryStep:
               return Summary(s);
         }

         if (TryRoleStep(id, out SetupRole role, out string part))
         {
            SetupLine name = SetupFields.Name(role);
            switch (part)
            {
               case "provider":
                  return Choice(id, back, new[] {P(SetupFields.Explanation(role)), P(SetupText.RoleProviderAsk, ("ROLE", name.Tagged))},
                                ProviderChoices(d[SetupField.ProseProvider], d[SetupFields.Provider(role)]));
               case "server":
                  return Choice(id, back, new[] {P(SetupText.RoleServerAsk, ("ROLE", name.Tagged), ("URL", d[SetupField.LocalUrl]))}, new[] {
                     C(SameValue, P(SetupText.RoleServerSame), null),
                     C("other", P(SetupText.RoleServerOther), null)
                  });
               case "url":
                  return Text(id, back, Fallback(d[SetupFields.Url(role)], d[SetupField.LocalUrl]), P(SetupText.RoleUrlAsk, ("ROLE", name.Tagged)));
               case "key":
                  return KeyStep(id, back, SetupText.RoleKeyAsk, SetupText.LocalKeyKeep, d[SetupFields.Key(role)]);
               case "model":
                  return Choice(id, back, new[] {P(SetupFields.Explanation(role)), P(SetupText.RoleModelAsk, ("ROLE", name.Tagged))}, ModelChoices(role, d));
               case "typed":
                  return Text(id, back, TypedPrefill(RoleKind(d, role), d[SetupFields.Model(role)]), P(TypedAsk(RoleKind(d, role))));
            }
         }

         throw new InvalidOperationException("Unknown setup step: " + id);
      }

      /// <summary>Why a typed answer cannot be taken, or null when it can.</summary>
      public static SetupPhrase Check(SetupSession s, string text)
      {
         string t = (text ?? "").Trim();
         string id = s.StepId;
         SetupSettings d = s.Draft;

         switch (id)
         {
            case OpenRouterKeyStep:
               return t.Length == 0 && d[SetupField.OpenRouterKey].Trim().Length == 0 ? P(SetupText.KeyNeeded) : null;
            case NanoGptKeyStep:
               return t.Length == 0 && d[SetupField.NanoGptKey].Trim().Length == 0 ? P(SetupText.KeyNeeded) : null;
            case LocalUrlStep:
               return UrlProblem(t);
            case LocalContextStep:
               return int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n >= 0 && n <= MaxContext ? null : P(SetupText.NumberProblem);
            case ProseTypedStep:
               return IdProblem(ProseKind(d), t);
         }

         if (TryRoleStep(id, out SetupRole role, out string part))
         {
            if (part == "url") return UrlProblem(t);
            if (part == "typed") return IdProblem(RoleKind(d, role), t);
         }

         return null;
      }

      /// <summary>Takes the answer to the step shown (a choice's value, or typed text) and moves on. Refused text leaves the step as it is.</summary>
      public static void Answer(SetupSession s, string answer)
      {
         if (s.IsOver) return;

         string a = answer ?? "";
         SetupStep step = Describe(s);
         if (step.Kind == SetupStepKind.Choice && step.Choices.All(c => c.Value != a)) return;
         if ((step.Kind == SetupStepKind.Text || step.Kind == SetupStepKind.Secret) && Check(s, a) != null) return;

         if (s.StepId == SummaryStep)
         {
            if (a == BackValue)
            {
               Back(s);

               return;
            }

            s.WriteChosen = a == WriteValue;
            s.IsOver = true;

            return;
         }

         Apply(s, a.Trim());
         List<string> sequence = Sequence(s);
         int at = sequence.IndexOf(s.StepId);
         s.History.Add(s.StepId);
         s.StepId = at >= 0 && at + 1 < sequence.Count ? sequence[at + 1] : SummaryStep;
      }

      /// <summary>Back one step; on the first step, quits.</summary>
      public static void Back(SetupSession s)
      {
         if (s.History.Count == 0)
         {
            Quit(s);

            return;
         }

         s.StepId = s.History[s.History.Count - 1];
         s.History.RemoveAt(s.History.Count - 1);
      }

      /// <summary>Leaves the guide with nothing written.</summary>
      public static void Quit(SetupSession s)
      {
         s.WriteChosen = false;
         s.IsOver = true;
      }

      /// <summary>The fields the draft changes, in the summary's order.</summary>
      public static IReadOnlyList<SetupFieldInfo> Changed(SetupSession s)
         => SetupFields.All.Where(f => !string.Equals(s.Current[f.Field], s.Draft[f.Field], StringComparison.Ordinal)).ToList();

      /// <summary>A value as the summary shows it: a key masked, a switch as On/Off, a blank said.</summary>
      public static SetupPhrase Shown(SetupFieldInfo field, string value)
      {
         string v = (value ?? "").Trim();
         if (v.Length == 0) return P(SetupText.Blank);
         if (field.IsSecret) return P(SetupText.KeyMasked, ("END", Ending(v)));
         if (field.IsSwitch) return P(v == "true" ? SetupText.On : SetupText.Off);

         return new SetupPhrase {Line = new SetupLine("CR_WIZ_Value", "{V}"), Vars = new Dictionary<string, string> {["V"] = v}};
      }

      /// <summary>The last four characters of a key, the only part ever shown.</summary>
      public static string Ending(string key)
      {
         string k = (key ?? "").Trim();

         return k.Length <= 4 ? "****" : k.Substring(k.Length - 4);
      }

      #region the way through

      // The whole way from here, recomputed from the answers so far: a change of provider changes the steps after it.
      private static List<string> Sequence(SetupSession s)
      {
         SetupSettings d = s.Draft;
         var seq = new List<string>();
         if (s.Guide == SetupGuide.Chat)
         {
            seq.Add(ChatIntro);
            seq.Add(CompositionStep);
            // The mode picked is explained before its options (Gabriel, 29/11/2026: "expliquer la philosophie du mode et comment il
            // fonctionne... ensuite le joueur choisira ses options").
            seq.Add(ModeStep);
            if (string.Equals(d[SetupField.Composition], "Dramaturge", StringComparison.OrdinalIgnoreCase))
            {
               seq.Add(RoleStep(SetupRole.Dramaturge, "model"));
               if (s.Flags.Contains(RoleStep(SetupRole.Dramaturge, TypeValue))) seq.Add(RoleStep(SetupRole.Dramaturge, "typed"));
               // The scene options that serve this mode (Gabriel, 29/11/2026: "selon le mode").
               seq.Add(OpeningStep);
               seq.Add(MeetingsStep);
               seq.Add(DepthStep);
               seq.Add(StyleStep);
            }

            // A local server is not sent a reasoning effort (the hints say OpenRouter and NanoGPT).
            if (ProseKind(d) != ProviderKind.OpenAiCompatible)
            {
               seq.Add(ReasoningStep);
               seq.Add(NsfwReasoningStep);
            }

            seq.Add(SummaryStep);

            return seq;
         }

         seq.Add(Intro);
         seq.Add(ProseProviderStep);
         AddAccess(seq, ProseKind(d), d, true);
         if (OffersModels(ProseKind(d))) seq.Add(ProseModelStep);
         if (!OffersModels(ProseKind(d)) || s.Flags.Contains(ProseModelStep + "." + TypeValue)) seq.Add(ProseTypedStep);
         seq.Add(RolesStep);
         if (s.Flags.Contains(RolesStep + ".set"))
            foreach (SetupRole role in SetupFields.Roles)
            {
               seq.Add(RoleStep(role, "provider"));
               ProviderKind kind = RoleKind(d, role);
               if (kind == ProviderKind.OpenAiCompatible && seq.Contains(LocalUrlStep))
               {
                  seq.Add(RoleStep(role, "server"));
                  if (s.Flags.Contains(RoleStep(role, "other")))
                  {
                     seq.Add(RoleStep(role, "url"));
                     seq.Add(RoleStep(role, "key"));
                  }
               }
               else
               {
                  AddAccess(seq, kind, d, false);
               }

               seq.Add(RoleStep(role, "model"));
               if (s.Flags.Contains(RoleStep(role, TypeValue))) seq.Add(RoleStep(role, "typed"));
            }

         seq.Add(SummaryStep);

         return seq;
      }

      // The key or the server a provider needs: asked for the prose provider always (an empty field keeps what is set),
      // and for another role's provider only when nothing is set for it yet.
      private static void AddAccess(List<string> seq, ProviderKind kind, SetupSettings d, bool isProse)
      {
         switch (kind)
         {
            case ProviderKind.OpenRouter:
               if (!seq.Contains(OpenRouterKeyStep) && (isProse || d[SetupField.OpenRouterKey].Trim().Length == 0)) seq.Add(OpenRouterKeyStep);
               break;
            case ProviderKind.NanoGpt:
               if (!seq.Contains(NanoGptKeyStep) && (isProse || d[SetupField.NanoGptKey].Trim().Length == 0)) seq.Add(NanoGptKeyStep);
               break;
            default:
               if (!seq.Contains(LocalUrlStep) && (isProse || d[SetupField.LocalUrl].Trim().Length == 0))
               {
                  seq.Add(LocalUrlStep);
                  seq.Add(LocalKeyStep);
                  seq.Add(LocalContextStep);
                  seq.Add(CompactStep);
               }

               break;
         }
      }

      private static void Apply(SetupSession s, string a)
      {
         SetupSettings d = s.Draft;
         string id = s.StepId;
         switch (id)
         {
            case ProseProviderStep:
               d[SetupField.ProseProvider] = a;
               return;
            case OpenRouterKeyStep:
               if (a.Length > 0) d[SetupField.OpenRouterKey] = a;
               return;
            case NanoGptKeyStep:
               if (a.Length > 0) d[SetupField.NanoGptKey] = a;
               return;
            case LocalUrlStep:
               d[SetupField.LocalUrl] = OpenAiEndpointPolicy.WithApiPath(a);
               return;
            case LocalKeyStep:
               if (a.Length > 0) d[SetupField.LocalKey] = a;
               return;
            case LocalContextStep:
               d[SetupField.LocalContext] = int.Parse(a, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
               return;
            case CompactStep:
               d[SetupField.Compact] = a == "on" ? "true" : "false";
               return;
            case ProseModelStep:
               SetModel(s, ProseModelStep, SetupField.ProseModel, a);
               return;
            case ProseTypedStep:
               d[SetupField.ProseModel] = a;
               return;
            case RolesStep:
               if (a == "set") s.Flags.Add(RolesStep + ".set");
               else s.Flags.Remove(RolesStep + ".set");
               return;
            case CompositionStep:
               d[SetupField.Composition] = a;
               return;
            case OpeningStep:
               d[SetupField.ComposedOpening] = a == "on" ? "true" : "false";
               // The composed opening IS the opener, written as narration: it does nothing without these two.
               if (a == "on")
               {
                  d[SetupField.CharactersSetTheScene] = "true";
                  d[SetupField.SceneNarration] = "true";
               }
               else
               {
                  d[SetupField.CharactersSetTheScene] = s.Current[SetupField.CharactersSetTheScene];
                  d[SetupField.SceneNarration] = s.Current[SetupField.SceneNarration];
               }

               return;
            case MeetingsStep:
               d[SetupField.MeetingMemory] = a == "on" ? "true" : "false";
               return;
            case DepthStep:
               d[SetupField.GeneratedDepth] = a == "on" ? "true" : "false";
               return;
            case StyleStep:
               d[SetupField.NarrativeStyle] = a;
               return;
            case ReasoningStep:
               d[SetupField.ReasoningEffort] = a;
               return;
            case NsfwReasoningStep:
               d[SetupField.NsfwReasoningEffort] = a;
               return;
         }

         if (!TryRoleStep(id, out SetupRole role, out string part)) return;

         switch (part)
         {
            case "provider":
               d[SetupFields.Provider(role)] = a;
               return;
            case "server":
               if (a == "other")
               {
                  s.Flags.Add(RoleStep(role, "other"));
               }
               else
               {
                  s.Flags.Remove(RoleStep(role, "other"));
                  d[SetupFields.Url(role)] = "";
                  d[SetupFields.Key(role)] = "";
               }

               return;
            case "url":
               d[SetupFields.Url(role)] = OpenAiEndpointPolicy.WithApiPath(a);
               return;
            case "key":
               if (a.Length > 0) d[SetupFields.Key(role)] = a;
               return;
            case "model":
               SetModel(s, RoleStep(role, ""), SetupFields.Model(role), a);
               return;
            case "typed":
               d[SetupFields.Model(role)] = a;
               return;
         }
      }

      // A model choice: an id from the list, "same" (blank), "keep" (unchanged) or "type" (the next step asks for it).
      private static void SetModel(SetupSession s, string flagRoot, SetupField field, string a)
      {
         string typeFlag = flagRoot.EndsWith(".") ? flagRoot + TypeValue : flagRoot + "." + TypeValue;
         s.Flags.Remove(typeFlag);
         if (a == TypeValue) s.Flags.Add(typeFlag);
         else if (a == SameValue) s.Draft[field] = "";
         else if (a != KeepValue) s.Draft[field] = a;
      }

      #endregion

      #region steps

      private static SetupStep Summary(SetupSession s)
      {
         IReadOnlyList<SetupFieldInfo> changed = Changed(s);
         var body = new List<SetupPhrase>();
         if (changed.Count == 0)
         {
            body.Add(P(SetupText.SummaryNone));
         }
         else
         {
            body.Add(P(SetupText.SummaryAsk));
         }

         var choices = new List<SetupChoice>();
         if (changed.Count > 0) choices.Add(C(WriteValue, P(SetupText.SummaryWrite), null));
         choices.Add(C(BackValue, P(SetupText.SummaryBack), null));
         choices.Add(C(QuitValue, P(SetupText.SummaryQuit), null));

         return new SetupStep {
            Id = SummaryStep, Kind = SetupStepKind.Choice, Body = body, Choices = choices, CanGoBack = true,
            Changes = changed.Select(f => new SetupChange {Field = f, Label = f.Label, Old = Shown(f, s.Current[f.Field]), New = Shown(f, s.Draft[f.Field])}).ToList()
         };
      }

      private static SetupStep CompactChoice(string id, bool back, SetupSettings d)
      {
         var body = new List<SetupPhrase> {P(SetupText.CompactAsk)};
         bool advised = int.TryParse(d[SetupField.LocalContext], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ctx) && ctx > 0 && ctx <= CompactAdvisedUpTo;
         if (ctx > 0) body.Add(P(advised ? SetupText.CompactAdvised : SetupText.FullAdvised, ("CONTEXT", ctx.ToString(CultureInfo.InvariantCulture))));
         var on = C("on", P(SetupText.CompactOn), P(SetupText.CompactOnHint));
         var off = C("off", P(SetupText.CompactOff), P(SetupText.CompactOffHint));

         return Choice(id, back, body, Mark(advised ? new List<SetupChoice> {on, off} : new List<SetupChoice> {off, on}, d[SetupField.Compact] == "true" ? "on" : "off"));
      }

      private static IReadOnlyList<SetupChoice> ProviderChoices(string proseProvider, string current)
      {
         var list = new List<SetupChoice>();
         if (proseProvider != null) list.Add(C(ProviderRolePolicy.DefaultSelection, P(SetupText.RoleSameProvider, ("PROVIDER", proseProvider)), null));
         list.Add(C(ProviderRolePolicy.OpenRouterValue, P(SetupText.ProviderOpenRouter), P(SetupText.ProviderOpenRouterHint)));
         list.Add(C(ProviderRolePolicy.NanoGptValue, P(SetupText.ProviderNanoGpt), P(SetupText.ProviderNanoGptHint)));
         list.Add(C(ProviderRolePolicy.OpenAiCompatibleValue, P(SetupText.ProviderLocal), P(SetupText.ProviderLocalHint)));

         return Mark(list, current);
      }

      // The providers the measured models are offered on: OpenRouter, and NanoGPT, which serves them under the same ids
      // (Gabriel, 29/11/2026: "oui svp" to a NanoGPT list; SetupModelCatalog says when the ids were checked). A local server
      // has only what the player installed.
      private static bool OffersModels(ProviderKind kind) => kind == ProviderKind.OpenRouter || kind == ProviderKind.NanoGpt;

      // The model choices of the prose role (role null, OpenRouter and NanoGPT only) or of another role.
      private static IReadOnlyList<SetupChoice> ModelChoices(SetupRole? role, SetupSettings d)
      {
         ProviderKind kind = role == null ? ProseKind(d) : RoleKind(d, role.Value);
         string current = role == null ? d[SetupField.ProseModel] : d[SetupFields.Model(role.Value)];
         var list = new List<SetupChoice>();
         if (role != null) list.Add(C(SameValue, P(SetupText.RoleSameModel), P(SetupText.RoleSameModelHint)));
         if (OffersModels(kind))
         {
            // The cost and the wait were measured on OpenRouter: on NanoGPT they are not shown, NanoGPT sets its own.
            bool nano = kind == ProviderKind.NanoGpt;
            if (role == SetupRole.Interpret)
               list.Add(C(SetupModelCatalog.RecommendedInterpretId, Plain(SetupModelCatalog.RecommendedInterpretName),
                          P(nano ? SetupText.InterpretRecommendedNanoGpt : SetupText.InterpretRecommended)));
            else
               foreach (SetupModel m in SetupModelCatalog.Prose.Where(m => !(role == SetupRole.Nsfw && m.RefusesAdult)))
                  list.Add(C(m.Id, Plain(m.Name), P(m.RefusesAdult ? SetupText.ModelRefusesAdult : nano ? SetupText.ModelOnNanoGpt : SetupText.ModelMeasured,
                                                    ("ID", m.Id), ("COST", m.Cost), ("SECONDS", m.Seconds))));
         }

         bool listed = list.Any(c => c.Value == current.Trim());
         bool currentMeansSomething = current.Trim().Length > 0
                                      && ModelIdShapePolicy.Problem(kind, current) == ModelIdProblem.None
                                      && (!ProviderModelPolicy.ShippedIdMeansUntouched(kind) || !ProviderModelPolicy.EverShipped(current));
         if (!listed && currentMeansSomething) list.Add(C(KeepValue, P(SetupText.KeepCurrent, ("ID", current.Trim())), null));
         list.Add(C(TypeValue, P(SetupText.TypeOwn), kind == ProviderKind.OpenRouter ? P(SetupText.TypeOwnHint) : kind == ProviderKind.NanoGpt ? P(SetupText.TypeOwnHintNanoGpt) : null));

         // What is set now comes first: a player who reruns the guide keeps it with one click.
         string selected = current.Trim().Length == 0 && role != null ? SameValue : listed ? current.Trim() : currentMeansSomething ? KeepValue : null;

         return Mark(list, selected);
      }

      private static List<SetupChoice> EffortChoices(bool nsfw)
      {
         var list = new List<SetupChoice>();
         if (nsfw) list.Add(C("Same as prose", P(SetupText.EffortSameAsProse), null));
         SetupLine[] labels = {SetupText.EffortDefault, SetupText.EffortOff, SetupText.EffortMinimal, SetupText.EffortLow, SetupText.EffortMedium, SetupText.EffortHigh};
         for (var i = 0; i < Efforts.Length; i++) list.Add(C(Efforts[i], P(labels[i]), null));

         return list;
      }

      // Marks the choice the menu holds now; the order stays the guide's own.
      private static IReadOnlyList<SetupChoice> Mark(List<SetupChoice> list, string current)
         => list.Select(c => string.Equals(c.Value, current, StringComparison.OrdinalIgnoreCase)
                           ? new SetupChoice {Value = c.Value, Label = c.Label, Hint = c.Hint, IsCurrent = true}
                           : c).ToList();

      private static SetupStep KeyStep(string id, bool back, SetupLine ask, SetupLine keep, string existing)
      {
         var body = new List<SetupPhrase> {P(ask)};
         if (existing.Trim().Length > 0) body.Add(P(keep, ("END", Ending(existing))));

         return new SetupStep {Id = id, Kind = SetupStepKind.Secret, Body = body, CanGoBack = back};
      }

      private static SetupStep Info(string id, bool back, params SetupPhrase[] body) => new() {Id = id, Kind = SetupStepKind.Info, Body = body, CanGoBack = back};

      // A yes/no setting: On and Off, the one the menu holds marked.
      private static SetupStep Switch(string id, bool back, SetupLine ask, string current)
         => Choice(id, back, new[] {P(ask)}, Mark(new List<SetupChoice> {C("on", P(SetupText.On), null), C("off", P(SetupText.Off), null)}, current == "true" ? "on" : "off"));

      /// <summary>The drawing of a composition, by its menu value.</summary>
      public static string ModeImage(string composition)
         => string.Equals(composition, "Standard", StringComparison.OrdinalIgnoreCase) ? "cr_wizard_mode_standard.png"
            : string.Equals(composition, "Dramaturge", StringComparison.OrdinalIgnoreCase) ? "cr_wizard_mode_dramaturge.png"
            : "cr_wizard_mode_enhanced.png";

      private static SetupLine ModeExplained(string composition)
         => string.Equals(composition, "Standard", StringComparison.OrdinalIgnoreCase) ? SetupText.ModeStandard
            : string.Equals(composition, "Dramaturge", StringComparison.OrdinalIgnoreCase) ? SetupText.ModeDramaturge
            : SetupText.ModeEnhanced;

      private static SetupStep Text(string id, bool back, string prefill, params SetupPhrase[] body)
         => new() {Id = id, Kind = SetupStepKind.Text, Body = body, Prefill = prefill ?? "", CanGoBack = back};

      private static SetupStep Choice(string id, bool back, IReadOnlyList<SetupPhrase> body, IReadOnlyList<SetupChoice> choices)
         => new() {Id = id, Kind = SetupStepKind.Choice, Body = body, Choices = choices, CanGoBack = back};

      #endregion

      #region helpers

      private static ProviderKind ProseKind(SetupSettings d) => ProviderRolePolicy.ParseKind(d[SetupField.ProseProvider], ProviderKind.OpenRouter);

      private static ProviderKind RoleKind(SetupSettings d, SetupRole role)
         => ProviderRolePolicy.ResolveRoleKind(d[SetupFields.Provider(role)], ProseKind(d));

      private static SetupLine TypedAsk(ProviderKind kind) => kind switch {
         ProviderKind.OpenRouter => SetupText.TypedOpenRouter,
         ProviderKind.NanoGpt => SetupText.TypedNanoGpt,
         _ => SetupText.TypedLocal
      };

      // The field opens on what is set, unless that is an OpenRouter id shipped by default on a local server, which never heard of it.
      private static string TypedPrefill(ProviderKind kind, string current)
         => ProviderModelPolicy.ShippedIdMeansUntouched(kind) && ProviderModelPolicy.EverShipped(current) ? "" : current.Trim();

      private static SetupPhrase IdProblem(ProviderKind kind, string text) => ModelIdShapePolicy.Problem(kind, text) switch {
         ModelIdProblem.Empty => P(SetupText.IdEmpty),
         ModelIdProblem.HasSpace => P(SetupText.IdHasSpace),
         ModelIdProblem.NoCompany => P(SetupText.IdNoCompany),
         ModelIdProblem.LooksLikeKey => P(SetupText.IdLooksLikeKey),
         _ => null
      };

      private static SetupPhrase UrlProblem(string url)
         => url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? null
            : P(SetupText.UrlProblem);

      private static string Fallback(string value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

      private static string RoleStep(SetupRole role, string part) => "role." + role + "." + part;

      private static bool TryRoleStep(string id, out SetupRole role, out string part)
      {
         role = default;
         part = null;
         string[] bits = (id ?? "").Split('.');
         if (bits.Length != 3 || bits[0] != "role" || !Enum.TryParse(bits[1], out role)) return false;

         part = bits[2];

         return true;
      }

      private static SetupPhrase P(SetupLine line, params (string name, string value)[] vars)
         => new() {Line = line, Vars = vars.ToDictionary(v => v.name, v => v.value)};

      // A model's name: the same in every language, so it is never sent to a translator.
      private static SetupPhrase Plain(string text) => new() {Line = new SetupLine("CR_WIZ_Value", "{V}"), Vars = new Dictionary<string, string> {["V"] = text}};

      private static SetupChoice C(string value, SetupPhrase label, SetupPhrase hint) => new() {Value = value, Label = label, Hint = hint};

      #endregion
   }
}
