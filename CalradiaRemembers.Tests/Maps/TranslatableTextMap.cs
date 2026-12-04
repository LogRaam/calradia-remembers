// Code written by Gabriel Mailhot, 02/12/2026.
// Every text Calradia Remembers shows the player, translatable (Gabriel, 02/12/2026: "j'ai besoin de tout mettre le texte qui
// est dans CR disponible comme ressources pouvant etre traduites. Un moddeur veut faire la traduction du mod en Turc").
// AdaletNamluda55 played a Turkish build someone made by decompiling the DLL and rewriting its strings (the log tag, a
// constant, read "NPC Hafiza Servisi"): the menu, greetings and setup guides were translatable, nothing else was.
//
// Two views, read from syntax:
//   - THE ENGLISH TEMPLATE translators copy (std_CalradiaRemembers_text.xml): every literal of the mod and of Logic that
//     opens on "{=CR_<SURFACE>_Name}", the game's own translation tag. The MCM page keeps its own template (CR_MCM_).
//   - THE TEXT STILL IN RAW ENGLISH (docs/maps/untranslated-text.md): literals handed to a display call without a tag, and
//     prefab Text attributes written in place. Gauntlet never translates a prefab literal (TextWidget.Text shows the
//     value as given, decompiled 1.5.7), so a prefab's words must come from its view model. A ratchet holds the count.
//
// Blind spots, named so the count is not read as complete: text kept in a field and handed over later (a const or
// static readonly string of the same type passed straight to a display call is followed; a writable field, a field of
// another type or a view model property assigned from a field is not, only a literal assigned to the property itself),
// a Logic formatter whose result is not handed STRAIGHT to a display call (stored, returned up a chain, or passed through
// a method of the mod first), quest JSON. Read since 04/12/2026 (AdaletNamluda55 met a task offer in English after
// translating every file, and the count had never shown it): the words of a Logic formatter called right inside a display
// call's arguments (or in a local handed to one), with the same type's helpers it calls; text handed to a parameter typed
// Action<string...> (the notify callbacks); the journal closings (CloseAsFailed, CloseAsCancelled). An ActionOutcome built from a variable or a Logic call (not a
// literal) is not seen either: only its literal words are counted, and only when no .Showing(...) follows. Diagnostics and the console stay English on purpose (support reads them), and so do prompts.

#region

using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

#endregion

namespace CalradiaRemembers.Tests.Maps
{
   internal static class TranslatableTextMap
   {
      public const string TemplatePath = "CalradiaRemembers/ModuleData/Languages/EN/std_CalradiaRemembers_text.xml";
      public const string UntranslatedPath = "docs/maps/untranslated-text.md";

      /// <summary>The MCM page has its own generated template (McmStringsTests); its ids stay out of this one.</summary>
      private const string McmPrefix = "CR_MCM_";

      /// <summary>Calls that put their text arguments on screen: the engine's, the chat window's, and the mod's own wrappers.</summary>
      internal static readonly HashSet<string> DisplayCalls = new(StringComparer.Ordinal) {
         "AddQuickInformation", "AppendSystemMessage", "AppendSystemNotice", "AppendNarration", "AppendOocMessage",
         "AddGameMenuOption", "AddGameMenu", "AddWaitGameMenu", "AddDialogLine", "AddPlayerLine",
         "Notify", "ShowResult", "ShowComingSoon", "ShowAcknowledgement",
         // The quest journal's closing line (QuestJournalBridge): the player reads it in the journal (04/12/2026).
         "CloseAsFailed", "CloseAsCancelled"
      };

      /// <summary>Types whose constructor puts its text arguments on screen.</summary>
      internal static readonly HashSet<string> DisplayTypes = new(StringComparer.Ordinal) {
         "InformationMessage", "InquiryData", "MultiSelectionInquiryData", "TextInquiryData", "InquiryElement", "TextObject"
      };

      private static readonly Regex TagPattern = new(@"^\{=(CR_[A-Z][A-Z0-9]*_[A-Za-z0-9_]+)\}(.*)$", RegexOptions.Singleline);

      internal sealed record TaggedText(string Id, string English, string Where);

      internal sealed record RawText(string Namespace, string Where, string Text);

      internal sealed record Violation(string Where, string Problem);

      #region the template

      /// <summary>Every tagged literal outside the MCM page, in source order.</summary>
      public static List<TaggedText> Tagged(IReadOnlyList<SourceFile> files)
      {
         var found = new List<TaggedText>();
         foreach (SourceFile file in files.Where(f => f.Layer != Layer.Sdk))
         foreach (LiteralExpressionSyntax literal in file.Root.DescendantNodes().OfType<LiteralExpressionSyntax>())
         {
            if (!literal.IsKind(SyntaxKind.StringLiteralExpression)) continue;
            if (!IsFirstPiece(literal, out string whole)) continue;
            Match m = TagPattern.Match(whole);
            if (!m.Success || m.Groups[1].Value.StartsWith(McmPrefix, StringComparison.Ordinal)) continue;
            found.Add(new TaggedText(m.Groups[1].Value, m.Groups[2].Value, Where(file, literal)));
         }

         return found;
      }

      /// <summary>Tagged text the game could not translate as written: a malformed tag, a tag inside $"", or a tagged piece joined to another.</summary>
      public static List<Violation> Violations(IReadOnlyList<SourceFile> files)
      {
         var found = new List<Violation>();
         foreach (SourceFile file in files.Where(f => f.Layer != Layer.Sdk))
         {
            foreach (InterpolatedStringExpressionSyntax s in file.Root.DescendantNodes().OfType<InterpolatedStringExpressionSyntax>())
               if (Flatten(s).StartsWith("{=CR_", StringComparison.Ordinal) || Flatten(s).StartsWith("{{=CR_", StringComparison.Ordinal))
                  found.Add(new Violation(Where(file, s), "a tag inside an interpolated string: the id changes with the values. Use {NAME} variables (CrText.T)."));

            foreach (LiteralExpressionSyntax literal in file.Root.DescendantNodes().OfType<LiteralExpressionSyntax>())
            {
               if (!literal.IsKind(SyntaxKind.StringLiteralExpression)) continue;
               string value = literal.Token.ValueText;
               if (!value.StartsWith("{=CR_", StringComparison.Ordinal)) continue;
               if (!TagPattern.IsMatch(value))
                  found.Add(new Violation(Where(file, literal), $"a malformed tag ({Short(value)}): write {{=CR_SURFACE_Name}}English."));
               else if (literal.Parent is BinaryExpressionSyntax b && b.IsKind(SyntaxKind.AddExpression) && !IsFirstPiece(literal, out _))
                  found.Add(new Violation(Where(file, literal), $"a tagged text joined to another piece ({Short(value)}): a translator sees only the first. Make it one text with {{NAME}} variables."));
            }
         }

         foreach (PrefabText p in PrefabTexts())
            if (p.Text.StartsWith("{=", StringComparison.Ordinal))
               found.Add(new Violation(p.Where, "a tag written in a prefab: Gauntlet shows prefab text as written. Bind the text to a view model property."));

         return found;
      }

      /// <summary>
      ///   Every CrText.T / CrText.Of call whose text is a literal (or a constant of the same type) and whose variables are all
      ///   written in place as ("NAME", value): the {NAMES} the English holds against the names the call passes, compared
      ///   without case as the game does. A name written and never passed vanishes from the line in every language; a name
      ///   passed and never written is a piece the author meant to show. Calls passing their variables any other way are not read.
      /// </summary>
      public static List<Violation> VariableMismatches(IReadOnlyList<SourceFile> files)
      {
         var found = new List<Violation>();
         foreach (SourceFile file in files.Where(f => f.Layer != Layer.Sdk))
         foreach (InvocationExpressionSyntax call in file.Root.DescendantNodes().OfType<InvocationExpressionSyntax>())
         {
            if (!IsCrTextCall(call) || call.ArgumentList.Arguments.Count == 0) continue;
            string tagged = TextOf(call.ArgumentList.Arguments[0].Expression, call);
            if (tagged == null) continue;
            Match m = TagPattern.Match(tagged);
            if (!m.Success) continue;

            var passed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool readable = true;
            // A shared array of variables (one per edge method, handed to several sentences) may carry names a given
            // sentence does not use: only a name the sentence needs and the array lacks is a fault then.
            bool shared = false;
            List<ArgumentSyntax> rest = call.ArgumentList.Arguments.Skip(1).ToList();
            if (rest.Count == 1 && rest[0].Expression is IdentifierNameSyntax array && SharedVariables(array) is { } names)
            {
               passed.UnionWith(names);
               shared = true;
            }
            else
               foreach (ArgumentSyntax arg in rest)
               {
                  if (arg.Expression is TupleExpressionSyntax t && t.Arguments.Count == 2
                      && t.Arguments[0].Expression is LiteralExpressionSyntax name && name.IsKind(SyntaxKind.StringLiteralExpression))
                     passed.Add(name.Token.ValueText);
                  else readable = false;
               }
            if (!readable) continue;

            var written = new HashSet<string>(Regex.Matches(m.Groups[2].Value, @"\{([A-Za-z_][A-Za-z0-9_]*)\}").Cast<Match>().Select(x => x.Groups[1].Value),
                                              StringComparer.OrdinalIgnoreCase);
            List<string> missing = written.Where(w => !passed.Contains(w)).OrderBy(w => w, StringComparer.Ordinal).ToList();
            List<string> unused = shared ? new List<string>() : passed.Where(p => !written.Contains(p)).OrderBy(p => p, StringComparer.Ordinal).ToList();
            if (missing.Count == 0 && unused.Count == 0) continue;

            found.Add(new Violation(Where(file, call), $"{m.Groups[1].Value}: "
                                                      + (missing.Count > 0 ? $"written but never passed {string.Join(", ", missing)}" : "")
                                                      + (missing.Count > 0 && unused.Count > 0 ? "; " : "")
                                                      + (unused.Count > 0 ? $"passed but never written {string.Join(", ", unused)}" : "")));
         }

         return found;
      }

      /// <summary>The names of a local array of ("NAME", value) tuples declared in the same method, or null when it is anything else.</summary>
      private static HashSet<string> SharedVariables(IdentifierNameSyntax id)
      {
         SyntaxNode body = id.Ancestors().FirstOrDefault(a => a is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or LocalFunctionStatementSyntax);
         VariableDeclaratorSyntax local = body?.DescendantNodes().OfType<VariableDeclaratorSyntax>().FirstOrDefault(v => v.Identifier.Text == id.Identifier.Text);
         ExpressionSyntax value = local?.Initializer?.Value;
         InitializerExpressionSyntax items = value switch {
            ArrayCreationExpressionSyntax a => a.Initializer,
            ImplicitArrayCreationExpressionSyntax i => i.Initializer,
            InitializerExpressionSyntax direct => direct,
            _ => null
         };
         if (items == null) return null;

         var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
         foreach (ExpressionSyntax item in items.Expressions)
         {
            if (item is TupleExpressionSyntax t && t.Arguments.Count == 2
                && t.Arguments[0].Expression is LiteralExpressionSyntax name && name.IsKind(SyntaxKind.StringLiteralExpression))
               names.Add(name.Token.ValueText);
            else return null;
         }

         return names;
      }

      /// <summary>The text of a literal, an all-literal + chain, or a constant field of the same type; null otherwise.</summary>
      private static string TextOf(ExpressionSyntax e, SyntaxNode site)
      {
         if (e is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.StringLiteralExpression))
            return IsFirstPiece(l, out string whole) ? whole : null;
         if (e is BinaryExpressionSyntax b && b.IsKind(SyntaxKind.AddExpression))
         {
            LiteralExpressionSyntax first = b.DescendantNodes().OfType<LiteralExpressionSyntax>().FirstOrDefault();
            return first != null && IsFirstPiece(first, out string whole) ? whole : null;
         }
         if (e is IdentifierNameSyntax id)
         {
            VariableDeclaratorSyntax field = site.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault()?
                                                 .Members.OfType<FieldDeclarationSyntax>()
                                                 .Where(f => f.Modifiers.Any(SyntaxKind.ConstKeyword) || f.Modifiers.Any(SyntaxKind.ReadOnlyKeyword))
                                                 .SelectMany(f => f.Declaration.Variables).FirstOrDefault(v => v.Identifier.Text == id.Identifier.Text);
            return field?.Initializer == null ? null : TextOf(field.Initializer.Value, site);
         }

         return null;
      }

      /// <summary>The English template: one string per id, grouped by surface, sorted by id.</summary>
      public static string GenerateTemplate(IReadOnlyList<SourceFile> files)
      {
         var sb = new StringBuilder();
         sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n");
         sb.Append("<base xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" type=\"string\">\n");
         sb.Append("  <!-- GENERATED from the mod's source by TranslatableTextTests: do not edit by hand. -->\n");
         sb.Append("  <!-- Everything the mod shows outside its options page. To translate: see ../README.txt. Keep every id and every {NAME}. -->\n");
         sb.Append("  <tags>\n    <tag language=\"English\" />\n  </tags>\n  <strings>\n");

         IEnumerable<TaggedText> unique = Tagged(files).GroupBy(t => t.Id).Select(g => g.First());
         foreach (IGrouping<string, TaggedText> surface in unique.GroupBy(t => Surface(t.Id)).OrderBy(g => g.Key, StringComparer.Ordinal))
         {
            sb.Append($"    <!-- {surface.Key} -->\n");
            foreach (TaggedText t in surface.OrderBy(t => t.Id, StringComparer.Ordinal))
               sb.Append($"    <string id=\"{t.Id}\" text=\"{Escape(t.English)}\" />\n");
         }

         sb.Append("  </strings>\n</base>\n");

         return sb.ToString();
      }

      /// <summary>The surface an id belongs to: CR_LETTER_Seal -> LETTER.</summary>
      public static string Surface(string id) => id.Split('_')[1];

      #endregion

      #region the raw english

      public static List<RawText> Untranslated(IReadOnlyList<SourceFile> files)
      {
         var seen = new HashSet<(string, string)>();
         var found = new List<RawText>();
         Dictionary<string, List<(SourceFile File, TypeDeclarationSyntax Type)>> logicTypes = LogicTypes(files);
         var formatterCounted = new HashSet<(string, TextSpan)>();

         foreach (SourceFile file in files.Where(InScope))
         {
            var counted = new HashSet<TextSpan>();
            foreach (SyntaxNode sink in file.Root.DescendantNodes().Where(n => IsDisplaySink(n) || IsUnshownOutcome(n)))
            {
               ArgumentListSyntax args = sink switch {
                  InvocationExpressionSyntax i => i.ArgumentList,
                  ObjectCreationExpressionSyntax o => o.ArgumentList,
                  _ => null
               };
               if (args == null) continue;

               foreach (ExpressionSyntax text in TextsIn(args))
                  if (counted.Add(text.Span)) Add(file.Namespace, Where(file, text), ValueOf(text));

               foreach ((SourceFile logic, ExpressionSyntax text) in FormatterWords(args, logicTypes))
                  if (formatterCounted.Add((logic.RelativePath, text.Span))) Add(logic.Namespace, Where(logic, text), ValueOf(text));
            }
         }

         foreach (SourceFile file in files.Where(InScope))
         {
            var counted = new HashSet<TextSpan>();
            foreach (PropertyDeclarationSyntax property in file.Root.DescendantNodes().OfType<PropertyDeclarationSyntax>().Where(IsBoundString))
            {
               foreach (SyntaxNode part in property.AccessorList?.Accessors.Where(a => a.IsKind(SyntaxKind.GetAccessorDeclaration)).Cast<SyntaxNode>()
                                           ?? new SyntaxNode[] { }) Take(part);
               if (property.ExpressionBody != null) Take(property.ExpressionBody);
               if (property.Initializer != null) Take(property.Initializer);

               string name = property.Identifier.Text;
               SyntaxNode type = property.Parent;
               foreach (AssignmentExpressionSyntax a in type.DescendantNodes().OfType<AssignmentExpressionSyntax>())
                  if (a.IsKind(SyntaxKind.SimpleAssignmentExpression) && AssignedName(a.Left) == name) Take(a.Right);
            }

            void Take(SyntaxNode root)
            {
               foreach (ExpressionSyntax text in WordsIn(root))
                  if (counted.Add(text.Span)) Add(file.Namespace, Where(file, text), ValueOf(text));
            }
         }

         foreach (PrefabText p in PrefabTexts())
            if (!p.Text.StartsWith("{=", StringComparison.Ordinal) && LooksLikeWords(p.Text))
               Add("(prefabs)", p.Where, p.Text);

         return found;

         void Add(string ns, string where, string text)
         {
            text = Regex.Replace(text, @"\s+", " ").Trim();
            if (seen.Add((where, text))) found.Add(new RawText(ns, where, text));
         }
      }

      public static int UntranslatedCount(IReadOnlyList<SourceFile> files) => Untranslated(files).Count;

      public static string GenerateUntranslated(IReadOnlyList<SourceFile> files)
      {
         List<RawText> entries = Untranslated(files);
         int tagged = Tagged(files).Select(t => t.Id).Distinct().Count();
         var sb = new StringBuilder();

         sb.AppendLine("# Text the player sees that is still raw English");
         sb.AppendLine();
         sb.AppendLine("GENERATED by the Maps fixtures in `CalradiaRemembers.Tests/Maps`. Do not edit. A test fails when this file");
         sb.AppendLine("no longer matches the code; see `docs/maps/README.md`.");
         sb.AppendLine();
         sb.AppendLine("Gabriel, 02/12/2026: every text the mod shows must be translatable. A text is translatable when it opens on the");
         sb.AppendLine("game's tag, `\"{=CR_SURFACE_Name}English {NAME}\"` (built with `CrText.T`), and the generated English template");
         sb.AppendLine("`std_CalradiaRemembers_text.xml` then carries it to translators. Each line below is a literal handed to a display");
         sb.AppendLine("call (a notification, a chat notice, a choice window and its buttons, a menu, a dialog line) without a tag, or a");
         sb.AppendLine("prefab `Text` written in place (Gauntlet never translates those: bind them to a view model property).");
         sb.AppendLine("`TranslatableTextTests` holds the count: it may only go down.");
         sb.AppendLine();
         sb.AppendLine("**Also read:** a `[DataSourceProperty]` string property's getter and initializer, and every `Prop = \"...\"` assigned to it in");
         sb.AppendLine("its type (what a prefab binding shows as written).");
         sb.AppendLine();
         sb.AppendLine("**Blind spots.** Text kept in a field and handed over later (a local of the same method is followed, and so is a");
         sb.AppendLine("`const` or `static readonly` string of the same type passed straight to a display call; a writable or backing field is not); a Logic formatter");
         sb.AppendLine("whose result is stored, returned up a chain or passed through another call before it is shown; quest JSON. Read since 04/12/2026: a Logic");
         sb.AppendLine("formatter handed straight to a display call (or through a local), with its own type's helpers; text handed to a parameter typed");
         sb.AppendLine("`Action<string...>` (the notify callbacks). Diagnostics and the console are left out on purpose: support reads them in English. Display calls read:");
         sb.AppendLine($"{string.Join(", ", DisplayCalls.OrderBy(x => x, StringComparer.Ordinal).Select(x => $"`{x}`"))}, `AudienceInquiry.Show`; constructors of");
         sb.AppendLine($"{string.Join(", ", DisplayTypes.OrderBy(x => x, StringComparer.Ordinal).Select(x => $"`{x}`"))}; and the words of an `ActionOutcome`");
         sb.AppendLine("(`Refused`, `RefusedUnknownVerb`, `new ActionOutcome`) with no `.Showing(...)` after it: the outcome's Message stays English for the model's");
         sb.AppendLine("transcript note and the story archive, and the chat shows the copy `Showing` sets.");
         sb.AppendLine();
         sb.AppendLine($"**{entries.Count} raw texts** in {entries.Select(e => e.Namespace).Distinct().Count()} places; **{tagged} texts tagged** so far.");
         sb.AppendLine();

         foreach (IGrouping<string, RawText> ns in entries.GroupBy(e => e.Namespace).OrderBy(g => g.Key, StringComparer.Ordinal))
         {
            sb.AppendLine($"## {ns.Key} ({ns.Count()})");
            sb.AppendLine();
            foreach (RawText e in ns.OrderBy(e => e.Where, StringComparer.Ordinal).ThenBy(e => e.Text, StringComparer.Ordinal))
               sb.AppendLine($"- `{e.Where}`: {DocText.Cell(Short(e.Text, 140))}");
            sb.AppendLine();
         }

         return sb.ToString();
      }

      #endregion

      #region private

      private sealed record PrefabText(string Where, string Text);

      /// <summary>
      ///   Literals joined with + only are one string to the compiler (the MCM hints are written that way); the template reads
      ///   the whole from its first piece. Joined with anything else, the tagged piece is only part of what the player reads.
      /// </summary>
      private static bool IsFirstPiece(LiteralExpressionSyntax literal, out string whole)
      {
         whole = literal.Token.ValueText;
         SyntaxNode top = literal;
         while (top.Parent is BinaryExpressionSyntax p && p.IsKind(SyntaxKind.AddExpression)) top = p;
         if (top == literal) return true;

         var leaves = new List<ExpressionSyntax>();
         Collect((ExpressionSyntax) top);
         if (leaves.Any(l => l is not LiteralExpressionSyntax lit || !lit.IsKind(SyntaxKind.StringLiteralExpression))) return false;
         if (leaves[0] != literal) return false;

         whole = string.Concat(leaves.Cast<LiteralExpressionSyntax>().Select(l => l.Token.ValueText));

         return true;

         void Collect(ExpressionSyntax e)
         {
            if (e is BinaryExpressionSyntax b && b.IsKind(SyntaxKind.AddExpression)) { Collect(b.Left); Collect(b.Right); }
            else if (e is ParenthesizedExpressionSyntax par) Collect(par.Expression);
            else leaves.Add(e);
         }
      }

      private static bool InScope(SourceFile file)
         => file.Layer == Layer.Mod
            && !file.RelativePath.StartsWith("Diagnostics/", StringComparison.Ordinal)
            && !System.IO.Path.GetFileName(file.RelativePath).StartsWith("ModCheats", StringComparison.Ordinal);

      private static bool IsDisplaySink(SyntaxNode node) => node switch {
         InvocationExpressionSyntax i => DisplayCalls.Contains(CalledName(i.Expression) ?? "") || IsAudienceInquiryShow(i) || IsTextDelegateCall(i),
         ObjectCreationExpressionSyntax o => DisplayTypes.Contains(TypeName(o.Type)),
         _ => false
      };

      /// <summary>
      ///   An ActionOutcome built from words (<c>ActionOutcome.Refused("..."), new ActionOutcome("...", true)</c>) that no <c>.Showing(...)</c>
      ///   follows: its Message stays English on purpose (the model's transcript note and the story archive read it), so the chat
      ///   shows the translated copy Showing sets, and an outcome without one shows raw English (02/12/2026).
      /// </summary>
      private static bool IsUnshownOutcome(SyntaxNode node)
      {
         bool outcome = node switch {
            InvocationExpressionSyntax i => i.Expression is MemberAccessExpressionSyntax m && m.Expression.ToString() == "ActionOutcome"
                                            && m.Name.Identifier.Text is "Refused" or "RefusedUnknownVerb",
            ObjectCreationExpressionSyntax o => TypeName(o.Type) == "ActionOutcome",
            _ => false
         };
         if (!outcome) return false;
         if (node.Parent is MemberAccessExpressionSyntax { Name.Identifier.Text: "Showing" }) return false;

         // An outcome kept in a local and shown later (var o = ActionOutcome.Refused(...); return o.Showing(...)).
         if (node.Parent is EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax v })
         {
            SyntaxNode scope = node.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault();
            if (scope != null && scope.DescendantNodes().OfType<MemberAccessExpressionSyntax>()
                                      .Any(a => a.Name.Identifier.Text == "Showing" && a.Expression.ToString() == v.Identifier.Text)) return false;
         }

         return true;
      }

      /// <summary>
      ///   A call to a parameter typed <c>Action&lt;string...&gt;</c> (<c>notify?.Invoke("...")</c>, <c>notify("...")</c>): the mod's
      ///   services hand the chat its notices that way, and QuestService wrote 17 raw lines through one, unseen (04/12/2026). Read
      ///   from the parameter's declared type, not its name.
      /// </summary>
      private static bool IsTextDelegateCall(InvocationExpressionSyntax i)
      {
         string receiver = i.Expression switch {
            MemberBindingExpressionSyntax { Name.Identifier.Text: "Invoke" } when i.Parent is ConditionalAccessExpressionSyntax c
               => (c.Expression as IdentifierNameSyntax)?.Identifier.Text,
            MemberAccessExpressionSyntax { Name.Identifier.Text: "Invoke", Expression: IdentifierNameSyntax id } => id.Identifier.Text,
            IdentifierNameSyntax id => id.Identifier.Text,
            _ => null
         };
         if (receiver == null) return false;

         foreach (SyntaxNode scope in i.Ancestors())
         {
            ParameterListSyntax list = scope switch {
               BaseMethodDeclarationSyntax m => m.ParameterList,
               LocalFunctionStatementSyntax l => l.ParameterList,
               ParenthesizedLambdaExpressionSyntax p => p.ParameterList,
               _ => null
            };
            ParameterSyntax parameter = list?.Parameters.FirstOrDefault(p => p.Identifier.Text == receiver);
            if (parameter != null) return parameter.Type != null && Regex.IsMatch(parameter.Type.ToString(), @"^Action<\s*string\b");
         }

         return false;
      }

      /// <summary>Every type declared in Logic, by name: a display call may hand the screen what one of their static methods writes.</summary>
      private static Dictionary<string, List<(SourceFile File, TypeDeclarationSyntax Type)>> LogicTypes(IReadOnlyList<SourceFile> files)
      {
         var index = new Dictionary<string, List<(SourceFile, TypeDeclarationSyntax)>>(StringComparer.Ordinal);
         foreach (SourceFile file in files.Where(f => f.Layer == Layer.Logic))
         foreach (TypeDeclarationSyntax type in file.Root.DescendantNodes().OfType<TypeDeclarationSyntax>())
         {
            if (!index.TryGetValue(type.Identifier.Text, out List<(SourceFile, TypeDeclarationSyntax)> list))
               index[type.Identifier.Text] = list = new List<(SourceFile, TypeDeclarationSyntax)>();
            list.Add((file, type));
         }

         return index;
      }

      /// <summary>
      ///   The raw words of a Logic formatter (<c>QuestOfferText.Title(offer)</c>) called right inside a display call's arguments,
      ///   or in a local of the same method handed to one, with the helpers of its own type it calls, attributed to the Logic file.
      /// </summary>
      private static IEnumerable<(SourceFile, ExpressionSyntax)> FormatterWords(ArgumentListSyntax args, Dictionary<string, List<(SourceFile File, TypeDeclarationSyntax Type)>> logicTypes)
      {
         var calls = new List<InvocationExpressionSyntax>();
         foreach (SyntaxNode node in args.DescendantNodes(n => n is not AnonymousFunctionExpressionSyntax && !IsLogCall(n) && !IsCrTextCall(n)))
         {
            if (node is InvocationExpressionSyntax call && IsHandedStraight(call, args)) calls.Add(call);
            else if (node is IdentifierNameSyntax id && node.Parent is ArgumentSyntax) calls.AddRange(LocalCalls(id));
         }

         foreach (InvocationExpressionSyntax call in calls)
         {
            if (call.Expression is not MemberAccessExpressionSyntax m) continue;
            string typeName = CalledName(m.Expression);
            if (typeName == null || !logicTypes.TryGetValue(typeName, out List<(SourceFile File, TypeDeclarationSyntax Type)> declared)) continue;

            foreach ((SourceFile file, TypeDeclarationSyntax type) in declared)
            foreach (ExpressionSyntax text in MethodWords(type, m.Name.Identifier.Text, new HashSet<string>()))
               yield return (file, text);
         }
      }

      // Straight to the display call, not an argument of another call on the way: TaleWords.Of(run, TaleTextIds.Accept(...), fallback)
      // hands the screen what TaleWords.Of returns, and TaleTextIds builds a translation id, not words (a false positive, 04/12/2026).
      private static bool IsHandedStraight(SyntaxNode call, ArgumentListSyntax args)
      {
         for (SyntaxNode n = call.Parent; n != null && n != args; n = n.Parent)
            if (n is ArgumentListSyntax other && other != args) return false;

         return true;
      }

      private static IEnumerable<InvocationExpressionSyntax> LocalCalls(IdentifierNameSyntax id)
      {
         SyntaxNode body = id.Ancestors().FirstOrDefault(a => a is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or LocalFunctionStatementSyntax);
         if (body == null) return Enumerable.Empty<InvocationExpressionSyntax>();
         string name = id.Identifier.Text;

         return body.DescendantNodes().OfType<VariableDeclaratorSyntax>()
                    .Where(v => v.Identifier.Text == name && v.Initializer?.Value is InvocationExpressionSyntax)
                    .Select(v => (InvocationExpressionSyntax) v.Initializer!.Value);
      }

      private static IEnumerable<ExpressionSyntax> MethodWords(TypeDeclarationSyntax type, string method, HashSet<string> visited)
      {
         if (!visited.Add(method)) yield break;

         foreach (MethodDeclarationSyntax declared in type.Members.OfType<MethodDeclarationSyntax>().Where(d => d.Identifier.Text == method))
         {
            SyntaxNode body = (SyntaxNode) declared.Body ?? declared.ExpressionBody;
            if (body == null) continue;

            foreach (ExpressionSyntax text in WordsIn(body))
               yield return text;

            // The same type's own helpers it calls (Body -> PeaceWarning, GrantWords).
            foreach (InvocationExpressionSyntax inner in body.DescendantNodes().OfType<InvocationExpressionSyntax>())
               if (inner.Expression is IdentifierNameSyntax helper)
                  foreach (ExpressionSyntax text in MethodWords(type, helper.Identifier.Text, visited))
                     yield return text;
         }
      }

      /// <summary>AudienceInquiry.Show puts a title, a body and two buttons on screen; "Show" alone is too common a name to be a sink.</summary>
      private static bool IsAudienceInquiryShow(InvocationExpressionSyntax i)
         => i.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Show" } m && CalledName(m.Expression) == "AudienceInquiry";

      private static string CalledName(ExpressionSyntax e) => e switch {
         MemberAccessExpressionSyntax m => m.Name.Identifier.Text,
         IdentifierNameSyntax id => id.Identifier.Text,
         GenericNameSyntax g => g.Identifier.Text,
         _ => null
      };

      private static string TypeName(TypeSyntax t) => t switch {
         QualifiedNameSyntax q => q.Right.Identifier.Text,
         IdentifierNameSyntax id => id.Identifier.Text,
         GenericNameSyntax g => g.Identifier.Text,
         _ => t.ToString()
      };

      /// <summary>
      ///   The words in an argument list: string literals and interpolated strings, and the literals a local of the same method
      ///   was given. Not inside a lambda (a choice window's callback logs, it does not display), not inside a ModLog call.
      /// </summary>
      private static IEnumerable<ExpressionSyntax> TextsIn(ArgumentListSyntax args)
      {
         foreach (SyntaxNode node in args.DescendantNodes(n => n is not AnonymousFunctionExpressionSyntax && !IsLogCall(n) && !IsCrTextCall(n)))
         {
            if (node is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.StringLiteralExpression) && IsRawWords(l.Token.ValueText))
               yield return l;
            else if (node is InterpolatedStringExpressionSyntax s && node.Parent is not InterpolationSyntax && IsRawWords(Flatten(s)))
               yield return s;
            else if (node is IdentifierNameSyntax id && node.Parent is ArgumentSyntax)
            {
               foreach (ExpressionSyntax given in LocalValues(id))
                  yield return given;
               foreach (ExpressionSyntax given in FieldValues(id))
                  yield return given;
            }
         }
      }

      /// <summary>
      ///   The words of a <c>const string</c> or <c>static readonly string</c> field of the same type (same file) handed straight to
      ///   a display call: <c>AppendSystemNotice(SceneCloseNotice)</c> showed raw English and no rule saw it (02/12/2026). A
      ///   writable field or a field of another file stays a blind spot.
      /// </summary>
      private static IEnumerable<ExpressionSyntax> FieldValues(IdentifierNameSyntax id)
      {
         TypeDeclarationSyntax type = id.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault();
         if (type == null) yield break;
         string name = id.Identifier.Text;

         foreach (FieldDeclarationSyntax field in type.Members.OfType<FieldDeclarationSyntax>())
         {
            bool fixedText = field.Modifiers.Any(m => m.IsKind(SyntaxKind.ConstKeyword))
                             || field.Modifiers.Any(m => m.IsKind(SyntaxKind.StaticKeyword)) && field.Modifiers.Any(m => m.IsKind(SyntaxKind.ReadOnlyKeyword));
            if (!fixedText || field.Declaration.Type.ToString() != "string") continue;

            foreach (VariableDeclaratorSyntax v in field.Declaration.Variables.Where(v => v.Identifier.Text == name && v.Initializer != null))
            foreach (SyntaxNode node in v.Initializer!.Value.DescendantNodesAndSelf(n => n is not AnonymousFunctionExpressionSyntax && !IsLogCall(n) && !IsCrTextCall(n)))
            {
               if (node is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.StringLiteralExpression) && IsRawWords(l.Token.ValueText))
                  yield return l;
               else if (node is InterpolatedStringExpressionSyntax s && node.Parent is not InterpolationSyntax && IsRawWords(Flatten(s)))
                  yield return s;
            }
         }
      }

      /// <summary>A string property a prefab binds to: what its getter returns, or what is assigned to it, is shown as written.</summary>
      private static bool IsBoundString(PropertyDeclarationSyntax p)
         => p.Type.ToString() == "string"
            && p.AttributeLists.SelectMany(l => l.Attributes).Any(a => a.Name.ToString() is "DataSourceProperty" or "DataSourcePropertyAttribute");

      private static string AssignedName(ExpressionSyntax left) => left switch {
         IdentifierNameSyntax id => id.Identifier.Text,
         MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } m => m.Name.Identifier.Text,
         _ => null
      };

      /// <summary>The raw words anywhere under a node: same rules as a display call's arguments (no lambda, no log, no CrText).</summary>
      private static IEnumerable<ExpressionSyntax> WordsIn(SyntaxNode root)
      {
         foreach (SyntaxNode node in root.DescendantNodesAndSelf(n => n is not AnonymousFunctionExpressionSyntax && !IsLogCall(n) && !IsCrTextCall(n)))
         {
            if (node is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.StringLiteralExpression) && IsRawWords(l.Token.ValueText) && !IsPathOrFormatPiece(l))
               yield return l;
            else if (node is InterpolatedStringExpressionSyntax s && node.Parent is not InterpolationSyntax && IsRawWords(Flatten(s)))
               yield return s;
         }
      }

      /// <summary>Path.Combine("GUI", "Images", ...) and x.ToString("N0") hand a folder or a number format, not words.</summary>
      private static bool IsPathOrFormatPiece(LiteralExpressionSyntax l)
         => l.Parent is ArgumentSyntax { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax i } }
            && CalledName(i.Expression) is "Combine" or "ToString" or "GetManifestResourceStream" or "Contains" or "StartsWith" or "EndsWith" or "Equals";

      private static IEnumerable<ExpressionSyntax> LocalValues(IdentifierNameSyntax id)
      {
         SyntaxNode body = id.Ancestors().FirstOrDefault(a => a is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or LocalFunctionStatementSyntax);
         if (body == null) yield break;
         string name = id.Identifier.Text;

         var sources = new List<ExpressionSyntax>();
         sources.AddRange(body.DescendantNodes().OfType<VariableDeclaratorSyntax>()
                              .Where(v => v.Identifier.Text == name && v.Initializer != null).Select(v => v.Initializer!.Value));
         sources.AddRange(body.DescendantNodes().OfType<AssignmentExpressionSyntax>()
                              .Where(a => a.Left is IdentifierNameSyntax l && l.Identifier.Text == name).Select(a => a.Right));

         foreach (ExpressionSyntax source in sources)
         foreach (SyntaxNode node in source.DescendantNodesAndSelf(n => n is not AnonymousFunctionExpressionSyntax && !IsLogCall(n) && !IsCrTextCall(n)))
         {
            if (node is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.StringLiteralExpression) && IsRawWords(l.Token.ValueText))
               yield return l;
            else if (node is InterpolatedStringExpressionSyntax s && node.Parent is not InterpolationSyntax && IsRawWords(Flatten(s)))
               yield return s;
         }
      }

      /// <summary>The variable names handed to CrText ("NAME", ...) are not words: what a CrText call carries is already tagged.</summary>
      private static bool IsCrTextCall(SyntaxNode n)
         => n is InvocationExpressionSyntax i && i.Expression is MemberAccessExpressionSyntax m && m.Expression.ToString() == "CrText";

      private static bool IsLogCall(SyntaxNode n)
         => n is InvocationExpressionSyntax i && i.Expression is MemberAccessExpressionSyntax m && m.Expression.ToString() is "ModLog" or "StoryLog";

      /// <summary>Words a player reads: a letter, not opening on the tag, and not an identifier (cr_council, town, MapBar.Left).</summary>
      internal static bool IsRawWords(string value)
      {
         if (value.StartsWith("{=", StringComparison.Ordinal)) return false;

         return LooksLikeWords(value);
      }

      internal static bool LooksLikeWords(string value)
      {
         string bare = Regex.Replace(value, @"\{[^{}]*\}", "");
         if (!bare.Any(char.IsLetter)) return false;
         if (bare.Any(char.IsWhiteSpace)) return true;
         // A label's own colon ("Heart:") is punctuation, not a path or a key.
         string word = value.Trim().TrimEnd(':');
         if (word.Length == 0 || Regex.IsMatch(word, @"[_./\:]") || char.IsLower(word[0])) return false;

         return true;
      }

      private static string ValueOf(ExpressionSyntax e) => e switch {
         LiteralExpressionSyntax l => l.Token.ValueText,
         InterpolatedStringExpressionSyntax s => Flatten(s),
         _ => e.ToString()
      };

      private static string Flatten(InterpolatedStringExpressionSyntax s)
         => string.Concat(s.Contents.Select(c => c is InterpolatedStringTextSyntax t ? t.TextToken.ValueText : "{" + ((InterpolationSyntax) c).Expression + "}"));

      private static IEnumerable<PrefabText> PrefabTexts()
      {
         if (SourceTree.ModRepo == null) yield break;
         string folder = System.IO.Path.Combine(SourceTree.ModRepo, "CalradiaRemembers", "GUI", "Prefabs");
         if (!Directory.Exists(folder)) yield break;

         foreach (string path in Directory.EnumerateFiles(folder, "*.xml", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
         {
            XDocument doc;
            try { doc = XDocument.Load(path); }
            catch (System.Xml.XmlException) { continue; }

            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            foreach (XElement element in doc.Descendants())
            {
               string text = element.Attribute("Text")?.Value;
               if (string.IsNullOrEmpty(text) || text.StartsWith("@", StringComparison.Ordinal)) continue;
               string id = element.Attribute("Id")?.Value;
               yield return new PrefabText($"{name}.{(id ?? element.Name.LocalName)}", text);
            }
         }
      }

      private static string Where(SourceFile file, SyntaxNode node)
      {
         string owner = node.Ancestors().OfType<BaseTypeDeclarationSyntax>().FirstOrDefault()?.Identifier.Text ?? "?";
         string member = node.Ancestors().OfType<MemberDeclarationSyntax>().Select(MemberName).FirstOrDefault(n => n != null) ?? "?";

         return owner + "." + member;
      }

      private static string MemberName(MemberDeclarationSyntax member) => member switch {
         MethodDeclarationSyntax m => m.Identifier.Text,
         PropertyDeclarationSyntax p => p.Identifier.Text,
         ConstructorDeclarationSyntax c => c.Identifier.Text,
         FieldDeclarationSyntax f => f.Declaration.Variables.FirstOrDefault()?.Identifier.Text,
         IndexerDeclarationSyntax => "this[]",
         _ => null
      };

      private static string Short(string text, int max = 60) => text.Length <= max ? text : text.Substring(0, max) + "...";

      private static string Escape(string text)
         => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("\n", "&#10;");

      #endregion
   }
}
