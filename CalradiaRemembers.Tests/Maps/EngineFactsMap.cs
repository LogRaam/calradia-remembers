// Code written by Gabriel Mailhot, 28/09/2026.
// docs/maps/engine-facts.md: which fact of the game each pure rule reads, and which facts are read by more than one.
//
// Gabriel, 28/09/2026, after a rule of rank was added: "le quasi-doublon du rang, c'est les cartes qui t'ont fait voir ce
// detail?" Only partly. constants.md catalogues NAMES, and a duplicated CONCEPT hides under other names: rank was being
// compared as a "prestige score" (bastards), a "stature tier" (peace mediation), a "station" (duels), plain clan tiers
// (arranged matches, lord recruitment) and now a "rank" (correspondence), and a search found it only by guessing the
// word "tier". What these rules share is not a word but what they READ: Clan.Tier, every one of them.
//
// So this map follows the value, not the name. For every rule the mod feeds (an object initializer of a type declared in
// CalradiaRemembers.Logic, or a call into a static class declared there), it reads the expressions that fill it and
// lists the member chains they end on, keyed by owner and member ("Clan.Tier", "Hero.Spouse", "ModSettings.RelationWarmth").
// A value passed through a local, or through a helper method of the same type, is followed up to three steps. An object
// FOUND by navigation or lookup and then read by a member ("profile.X", profile from "store.Get(spouse.StringId)") is
// followed only to a reader: what found it is not what the rule reads (23/11/2026, Hero.Spouse credited to the letter
// weights). A COMPUTED object ("deal.Price", deal from the purse) is followed whole.
//
// It reads syntax, not types, so a key is a best guess and says how it was made: a parameter or local with a declared
// type is keyed by that type ("Hero lord" gives "Hero.Spouse"), a property by its own name ("h.Clan.Tier" gives
// "Clan.Tier"), the player's own objects by their type ("Clan.PlayerClan.Tier" gives "Clan.Tier"), a capitalised name
// as the static type it is ("Kingdom.All"). A lambda's "h" or a var of unknown type is dropped rather than guessed. Tools
// (randomness, time, text, the names of traits), the mod's own services and singletons, and the model's reply are not
// facts and are left out; ModSettings stays, since a rule reads a setting the way it reads the world. A fact read under
// two spellings shows as two keys: the map's known blind spot.
//
// 14/12/2026, two shapes it missed. A facts object built target-typed ("=> new() { ... }", "BirthLetterFacts f = new() {...}")
// was invisible: its type is read from what receives it (the member's return type, the declared local or property). And a
// reader that BUILDS a whole facts object of the rules (a "...Facts": BirthLetterFactsReader.For returns a BirthLetterFacts) is not one
// fact the way StatureReader.Of is one: keyed by its own name, it hid what it reads (the spouse, the romance, the regard) behind
// "BirthLetterFactsReader.For", credited to every rule handed its answer. Such a reader is now followed into its body, so the
// rule is credited with the facts the object is built from; a reader returning a plain value is still one key.
//
// 15/12/2026, a third shape: a property pattern. "h is not {IsPrisoner: true}" reads Hero.IsPrisoner as surely as
// "!h.IsPrisoner", but holds no member access, so rewriting one into the other dropped the count of Hero.IsPrisoner from 93 to
// 91 with no read removed (b9cd653). A subpattern is now keyed like the last link of a chain: its owner is the expression the
// pattern tests (an "is", a switch expression or statement), or, nested ("{Clan: {Tier: 3}}"), the property it sits under,
// keyed by its own name as "h.Clan.Tier" is; an extended one ("{Clan.Kingdom: null}") by its last two links.

#region

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

#endregion

namespace CalradiaRemembers.Tests.Maps
{
   internal static class EngineFactsMap
   {
      public const string Path = "docs/maps/engine-facts.md";

      private const int MaxHops = 3;

      /// <summary>The player's own objects, keyed by their type so they meet the same fact read off anyone else.</summary>
      private static readonly Dictionary<string, string> PlayerAliases = new(StringComparer.Ordinal) {
         ["PlayerClan"] = "Clan", ["MainHero"] = "Hero", ["MainParty"] = "MobileParty", ["PlayerCharacter"] = "CharacterObject"
      };

      /// <summary>Members that are plumbing rather than facts: identity, text, and the collection verbs.</summary>
      private static readonly HashSet<string> Plumbing = new(StringComparer.Ordinal) {
         "ToString", "StringId", "Id", "Count", "Any", "All", "Where", "Select", "SelectMany", "FirstOrDefault", "First",
         "LastOrDefault", "Sum", "Max", "Min", "Contains", "Value", "HasValue", "Length", "Trim", "ToLowerInvariant",
         "ToUpperInvariant", "ToList", "ToArray", "OrderBy", "OrderByDescending", "Distinct", "GetValueOrDefault", "Equals",
         "TryGetValue", "Get", "Instance", "Current", "Now", "IsNullOrWhiteSpace", "IsNullOrEmpty", "Format", "Join",
         "MainHero", "PlayerClan", "MainParty", "PlayerCharacter", "FindFirst", "GetCampaignBehavior", "ToDays", "ToHours"
      };

      /// <summary>Owners that are tools, not facts: randomness, text, time, maths, and the names of traits and skills.</summary>
      private static readonly HashSet<string> Tools = new(StringComparer.Ordinal) {
         "MBRandom", "StringComparison", "Math", "MathF", "MBMath", "CampaignTime", "Now", "TextObject", "Convert", "Enum",
         "DefaultTraits", "DefaultSkills", "HeroField", "BattleSideEnum", "InformationManager", "Environment", "Path", "File",
         "Instance", "Response", "StringSplitOptions"
      };

      public static string Generate(IReadOnlyList<SourceFile> files)
      {
         HashSet<string> logicTypes = TypesDeclaredIn(files, Layer.Logic, staticOnly: false);
         // The SDK's own types (its enums, its models) are the mod's vocabulary, not facts of the game.
         // The mod's own services are not facts of the game either; its settings are, since a rule reads them the same way.
         HashSet<string> notEngine = new HashSet<string>(logicTypes.Concat(TypesDeclaredIn(files, Layer.Sdk, staticOnly: false))
                                                                  .Concat(TypesDeclaredIn(files, Layer.Mod, staticOnly: false))
                                                                  .Concat(EnumsDeclaredIn(files))
                                                                  .Concat(Tools), StringComparer.Ordinal);
         notEngine.Remove("ModSettings");
         HashSet<string> logicStatics = TypesDeclaredIn(files, Layer.Logic, staticOnly: true);
         // The console commands and cr.test all feed rules too, but to exercise them, not to play: they are left out.
         List<Read> reads = ReadsOf(files.Where(f => f.Layer == Layer.Mod && !IsDiagnostics(f)).ToList(), logicTypes, logicStatics, notEngine);

         var byFact = reads.GroupBy(r => r.Fact)
                           .Select(g => (Fact: g.Key, Rules: g.Select(r => r.Rule).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList()))
                           .ToList();
         var sb = new StringBuilder();

         sb.AppendLine("# Engine facts: which fact of the game each rule reads");
         sb.AppendLine();
         sb.AppendLine("GENERATED by the Maps fixtures in `CalradiaRemembers.Tests/Maps`. Do not edit. A test fails when this file");
         sb.AppendLine("no longer matches the code; see `docs/maps/README.md`.");
         sb.AppendLine();
         sb.AppendLine("A duplicated concept hides under other names (rank was a prestige score, a stature, a station and a tier), but");
         sb.AppendLine("it reads the same fact. This map follows the value from the game into every pure rule the mod feeds, and");
         sb.AppendLine("groups the rules by what they read. **Look here before adding a rule: if the fact it reads is already read by");
         sb.AppendLine("others, read theirs first.** Keys are read from syntax, not types (see the header of `EngineFactsMap.cs`).");
         sb.AppendLine();
         sb.AppendLine($"{reads.Select(r => r.Rule).Distinct().Count()} rules read {byFact.Count} facts.");
         sb.AppendLine();

         sb.AppendLine("## Facts read by more than one rule");
         sb.AppendLine();
         sb.AppendLine("| Fact | Read by |");
         sb.AppendLine("|---|---|");
         foreach ((string fact, List<string> rules) in byFact.Where(f => f.Rules.Count > 1)
                                                             .OrderByDescending(f => f.Rules.Count)
                                                             .ThenBy(f => f.Fact, StringComparer.Ordinal))
            sb.AppendLine($"| `{fact}` ({rules.Count}) | {string.Join(", ", rules.Select(r => $"`{r}`"))} |");

         sb.AppendLine();
         sb.AppendLine("## Every rule, and what it reads");
         sb.AppendLine();
         foreach (IGrouping<string, Read> rule in reads.GroupBy(r => r.Rule).OrderBy(g => g.Key, StringComparer.Ordinal))
            sb.AppendLine($"- `{rule.Key}`: {string.Join(", ", rule.Select(r => r.Fact).Distinct().OrderBy(x => x, StringComparer.Ordinal).Select(f => $"`{f}`"))}");

         sb.AppendLine();

         return sb.ToString();
      }

      #region private

      private sealed record Read(string Rule, string Fact);

      private static HashSet<string> TypesDeclaredIn(IReadOnlyList<SourceFile> files, Layer layer, bool staticOnly)
         => files.Where(f => f.Layer == layer)
                 .SelectMany(f => f.Root.DescendantNodes().OfType<TypeDeclarationSyntax>())
                 .Where(t => !staticOnly || t.Modifiers.Any(m => m.Text == "static"))
                 .Select(t => t.Identifier.Text)
                 .ToHashSet(StringComparer.Ordinal);

      private static bool IsDiagnostics(SourceFile f)
         => ("/" + f.RelativePath).Contains("/Diagnostics/") || System.IO.Path.GetFileName(f.RelativePath).StartsWith("ModCheats", StringComparison.Ordinal);

      /// <summary>A helper this short is read whole (its conditions decide its answer); a longer one only for what it returns.</summary>
      private const int WholeHelperStatements = 12;

      private static HashSet<string> EnumsDeclaredIn(IReadOnlyList<SourceFile> files)
         => files.SelectMany(f => f.Root.DescendantNodes().OfType<EnumDeclarationSyntax>()).Select(e => e.Identifier.Text).ToHashSet(StringComparer.Ordinal);

      // Every part of every mod type, by name, so a helper in another file of a partial class is still found.
      private static Dictionary<string, List<TypeDeclarationSyntax>> _typeParts = new();

      // The rules' own types: a reader returning one of them builds a facts object rather than reading one fact.
      private static HashSet<string> _logicTypes = new();

      private static List<Read> ReadsOf(List<SourceFile> modFiles, HashSet<string> logicTypes, HashSet<string> logicStatics, HashSet<string> notEngine)
      {
         var reads = new List<Read>();
         _logicTypes = logicTypes;
         _typeParts = modFiles.SelectMany(f => f.Root.DescendantNodes().OfType<TypeDeclarationSyntax>())
                              .GroupBy(t => t.Identifier.Text)
                              .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

         foreach (SourceFile file in modFiles)
         {
            // A rule fed through an object initializer: new SomeFacts { A = ..., B = ... }.
            foreach (BaseObjectCreationExpressionSyntax creation in file.Root.DescendantNodes().OfType<BaseObjectCreationExpressionSyntax>())
            {
               string type = creation switch {
                  ObjectCreationExpressionSyntax o => LastName(o.Type),
                  ImplicitObjectCreationExpressionSyntax i => TargetTypeOf(i),
                  _ => null
               };
               if (type == null || !logicTypes.Contains(type) || creation.Initializer == null) continue;

               foreach (AssignmentExpressionSyntax assign in creation.Initializer.Expressions.OfType<AssignmentExpressionSyntax>())
                  foreach (string fact in FactsIn(assign.Right, notEngine, 0))
                     reads.Add(new Read(type, fact));
            }

            // A rule fed through a call: SomePolicy.Decide(a, b).
            foreach (InvocationExpressionSyntax call in file.Root.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
               if (call.Expression is not MemberAccessExpressionSyntax {Expression: IdentifierNameSyntax owner} member) continue;
               if (!logicStatics.Contains(owner.Identifier.Text)) continue;

               string rule = $"{owner.Identifier.Text}.{member.Name.Identifier.Text}";
               foreach (ArgumentSyntax arg in call.ArgumentList.Arguments)
               {
                  if (arg.Expression is BaseObjectCreationExpressionSyntax) continue; // counted as an initializer above
                  foreach (string fact in FactsIn(arg.Expression, notEngine, 0))
                     reads.Add(new Read(rule, fact));
               }
            }
         }

         return reads.Distinct().ToList();
      }

      /// <summary>The facts an expression ends on, following locals and same-type helpers up to <see cref="MaxHops" /> steps.</summary>
      private static IEnumerable<string> FactsIn(ExpressionSyntax expression, HashSet<string> logicTypes, int hop)
      {
         if (expression == null) yield break;

         // A mod READER is where a fact is read from the game (StatureReader.Of, StatureReader.Player): the chain is keyed
         // by the reader and what it was asked, whatever is taken from the answer, so every rule reading rank meets under
         // one key.
         foreach (MemberAccessExpressionSyntax access in expression.DescendantNodesAndSelf().OfType<MemberAccessExpressionSyntax>())
         {
            string reader = LastIdentifier(access.Expression);
            if (reader != null && IsReader(reader) && FactsBuilder(reader, access.Name.Identifier.Text) == null)
               yield return $"{reader}.{access.Name.Identifier.Text}";
         }

         // The LAST link of each chain only: a.B.C and a?.B?.C both give B.C, never also a.B.
         foreach (MemberAccessExpressionSyntax access in expression.DescendantNodesAndSelf().OfType<MemberAccessExpressionSyntax>())
         {
            if (IsInnerLink(access) || ChainHasReader(access)) continue;

            string fact = Key(access.Expression, access.Name.Identifier.Text, access, logicTypes);
            if (fact != null) yield return fact;
         }

         foreach (MemberBindingExpressionSyntax binding in expression.DescendantNodesAndSelf().OfType<MemberBindingExpressionSyntax>())
         {
            if (IsInnerLink(binding)) continue;

            // "x?.Y": the receiver is the conditional access's own expression; "x?.Y()" wraps the binding in a call.
            SyntaxNode link = binding.Parent is InvocationExpressionSyntax call && call.Expression == binding ? call : binding;
            ExpressionSyntax receiver = link.Parent is ConditionalAccessExpressionSyntax ca && ca.WhenNotNull == link ? ca.Expression : null;
            string fact = Key(receiver, binding.Name.Identifier.Text, binding, logicTypes);
            if (fact != null) yield return fact;
         }

         // "h is {IsPrisoner: true}": a subpattern reads its property like the last link of a chain (see the header, 15/12/2026).
         foreach (SubpatternSyntax sub in expression.DescendantNodesAndSelf().OfType<SubpatternSyntax>())
         {
            string fact = PatternKey(sub, logicTypes);
            if (fact != null) yield return fact;
         }

         if (hop >= MaxHops) yield break;

         // Follow a local to its initializer, and a helper method of the same type to what it returns.
         foreach (IdentifierNameSyntax id in expression.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
         {
            if (id.Parent is MemberAccessExpressionSyntax m && m.Name == id) continue;

            // An object FOUND rather than computed, whose member is read ("profile.CorrespondenceInterest" with profile from
            // "store.Get(spouse.StringId)"), is not itself the fact: following it credited the rule with what found the
            // object (Hero.Spouse given to the letter weights, 23/11/2026). Found by navigation or lookup, it is followed
            // only to a reader (StatureReader.OfClan keys a stature): the same rule as "the last link of each chain only"
            // above. Computed ("deal.Price" from the purse), it is followed whole, since the value depends on its inputs.
            bool receiver = id.Parent is MemberAccessExpressionSyntax {Expression: var r} && r == id
                            || id.Parent is ConditionalAccessExpressionSyntax {Expression: var c} && c == id;

            VariableDeclaratorSyntax local = id.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault()?
                                               .DescendantNodes().OfType<VariableDeclaratorSyntax>()
                                               .FirstOrDefault(v => v.Identifier.Text == id.Identifier.Text && v.Initializer != null);
            if (local == null || local.Span.Contains(id.Span)) continue;

            bool found = receiver && IsLookup(local.Initializer!.Value);
            foreach (string f in FactsIn(local.Initializer!.Value, logicTypes, hop + 1))
               if (!found || IsReader(f.Substring(0, Math.Max(0, f.IndexOf('.'))))) yield return f;
         }

         foreach (InvocationExpressionSyntax call in expression.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
         {
            if (call.Expression is not IdentifierNameSyntax name) continue;

            string typeName = call.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault()?.Identifier.Text;
            MethodDeclarationSyntax helper = typeName != null && _typeParts.TryGetValue(typeName, out List<TypeDeclarationSyntax> parts)
               ? parts.SelectMany(t => t.Members.OfType<MethodDeclarationSyntax>()).FirstOrDefault(md => md.Identifier.Text == name.Identifier.Text)
               : null;
            if (helper == null) continue;

            // The whole body, not only what it returns: "if (tier >= 4) return 2;" reads the tier in its condition.
            // A long helper does many things, and reading it whole would credit the rule with all of them.
            int statements = helper.Body?.DescendantNodes().OfType<StatementSyntax>().Count() ?? 0;
            IEnumerable<ExpressionSyntax> body = helper.ExpressionBody != null
               ? new[] {helper.ExpressionBody.Expression}
               : statements <= WholeHelperStatements
                  ? helper.Body?.DescendantNodes().OfType<ExpressionSyntax>().Where(e => e.Parent is not ExpressionSyntax) ?? Enumerable.Empty<ExpressionSyntax>()
                  : helper.DescendantNodes().OfType<ReturnStatementSyntax>().Select(r => r.Expression).Where(e => e != null)!;
            foreach (ExpressionSyntax part in body)
               foreach (string f in FactsIn(part, logicTypes, hop + 1)) yield return f;
         }

         // A reader that builds a facts object of the rules is followed into what it builds (see the file header, 14/12/2026).
         foreach (InvocationExpressionSyntax call in expression.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
         {
            if (call.Expression is not MemberAccessExpressionSyntax member) continue;
            string reader = LastIdentifier(member.Expression);
            if (reader == null || !IsReader(reader)) continue;

            MethodDeclarationSyntax builder = FactsBuilder(reader, member.Name.Identifier.Text);
            if (builder == null) continue;

            IEnumerable<ExpressionSyntax> built = builder.ExpressionBody != null
               ? new[] {builder.ExpressionBody.Expression}
               : builder.DescendantNodes().OfType<ReturnStatementSyntax>().Select(r => r.Expression).Where(e => e != null)!;
            foreach (ExpressionSyntax part in built)
               foreach (string f in FactsIn(part, logicTypes, hop + 1)) yield return f;
         }
      }

      /// <summary>
      ///   A facts object of the rules ("BirthLetterFacts"), by the house's name for one. A reader returning any other type of the
      ///   rules (StatureReader.Of gives a Stature) gives one concept, which stays one key so every rule reading rank meets under it.
      /// </summary>
      private static bool IsFactsObject(string type) => type != null && type.EndsWith("Facts", StringComparison.Ordinal) && _logicTypes.Contains(type);

      /// <summary>The method <paramref name="reader" />.<paramref name="method" /> when it builds a facts object of the rules, else null.</summary>
      private static MethodDeclarationSyntax FactsBuilder(string reader, string method)
         => _typeParts.TryGetValue(reader, out List<TypeDeclarationSyntax> parts)
            ? parts.SelectMany(t => t.Members.OfType<MethodDeclarationSyntax>())
                   .FirstOrDefault(m => m.Identifier.Text == method && IsFactsObject(LastName(m.ReturnType)))
            : null;

      /// <summary>
      ///   The type a target-typed "new() { ... }" builds, read from what receives it: the member it is the body or the return of,
      ///   or the declared local, field or property it initializes. Null when the syntax does not say (an argument, a var).
      /// </summary>
      private static string TargetTypeOf(ImplicitObjectCreationExpressionSyntax creation)
      {
         SyntaxNode parent = creation.Parent;
         while (parent is ParenthesizedExpressionSyntax) parent = parent.Parent;

         switch (parent)
         {
            case ArrowExpressionClauseSyntax or ReturnStatementSyntax:
               return parent.Ancestors().FirstOrDefault(a => a is MethodDeclarationSyntax or PropertyDeclarationSyntax or LocalFunctionStatementSyntax) switch {
                  MethodDeclarationSyntax m => LastName(m.ReturnType),
                  PropertyDeclarationSyntax p => LastName(p.Type),
                  LocalFunctionStatementSyntax l => LastName(l.ReturnType),
                  _ => null
               };
            case EqualsValueClauseSyntax {Parent: VariableDeclaratorSyntax {Parent: VariableDeclarationSyntax d}} when !d.Type.IsVar:
               return LastName(d.Type);
            case EqualsValueClauseSyntax {Parent: PropertyDeclarationSyntax p}:
               return LastName(p.Type);
            default:
               return null;
         }
      }

      /// <summary>Whether an initializer FINDS an object (navigation, or a lookup verb) rather than computing a value.</summary>
      private static bool IsLookup(ExpressionSyntax e)
      {
         while (true)
         {
            switch (e)
            {
               case ParenthesizedExpressionSyntax p: e = p.Expression; continue;
               case PostfixUnaryExpressionSyntax u: e = u.Operand; continue;
               case BinaryExpressionSyntax {RawKind: (int) Microsoft.CodeAnalysis.CSharp.SyntaxKind.CoalesceExpression} b: e = b.Left; continue;
               case CastExpressionSyntax c: e = c.Expression; continue;
               case IdentifierNameSyntax:
               case MemberAccessExpressionSyntax:
               case ElementAccessExpressionSyntax:
                  return true;
               case ConditionalAccessExpressionSyntax ca:
                  return ca.WhenNotNull is not InvocationExpressionSyntax inv || Plumbing.Contains(LastIdentifier(inv.Expression) ?? (inv.Expression as MemberBindingExpressionSyntax)?.Name.Identifier.Text ?? "");
               case InvocationExpressionSyntax call:
                  string verb = call.Expression switch {
                     MemberAccessExpressionSyntax m => m.Name.Identifier.Text,
                     IdentifierNameSyntax i => i.Identifier.Text,
                     _ => null
                  };

                  return verb != null && Plumbing.Contains(verb);
               default:
                  return false;
            }
         }
      }

      private static bool IsReader(string name) => name.Length > "Reader".Length && name.EndsWith("Reader", StringComparison.Ordinal) && char.IsUpper(name[0]);

      private static string LastIdentifier(ExpressionSyntax e)
         => e switch {
            IdentifierNameSyntax id => id.Identifier.Text,
            MemberAccessExpressionSyntax m => m.Name.Identifier.Text,
            _ => null
         };

      /// <summary>Whether the chain this link ends passes through a reader (it is then keyed by the reader instead).</summary>
      private static bool ChainHasReader(ExpressionSyntax link)
         => link.DescendantNodes().OfType<SimpleNameSyntax>().Any(n => IsReader(n.Identifier.Text));

      /// <summary>A link that another link of the same chain continues from (the "B" of "a.B.C" or of "a?.B?.C").</summary>
      private static bool IsInnerLink(ExpressionSyntax link)
      {
         SyntaxNode node = link.Parent is InvocationExpressionSyntax call && call.Expression == link ? call : link;

         return node.Parent switch
         {
            MemberAccessExpressionSyntax outer => outer.Expression == node,
            ConditionalAccessExpressionSyntax ca => ca.Expression == node,
            _ => false
         };
      }

      /// <summary>"Owner.Member" for one link of a chain, or null when it is plumbing or one of the rules' own types.</summary>
      private static string Key(ExpressionSyntax receiver, string member, SyntaxNode at, HashSet<string> logicTypes)
         => Plumbing.Contains(member) ? null : KeyOf(OwnerOf(receiver, at), member, logicTypes);

      /// <summary>
      ///   "Owner.Member" for one subpattern ("{IsPrisoner: true}"), or null. A subpattern holding a nested property pattern is an
      ///   inner link ("Clan" in "{Clan: {Tier: 3}}"), skipped as "a.B" is skipped in "a.B.C".
      /// </summary>
      private static string PatternKey(SubpatternSyntax sub, HashSet<string> logicTypes)
      {
         if (sub.Pattern is RecursivePatternSyntax {PropertyPatternClause: not null}) return null;

         switch (sub.ExpressionColon?.Expression)
         {
            case IdentifierNameSyntax name:
               return Plumbing.Contains(name.Identifier.Text) ? null : KeyOf(PatternOwner(sub), name.Identifier.Text, logicTypes);
            case MemberAccessExpressionSyntax extended:
               return Key(extended.Expression, extended.Name.Identifier.Text, sub, logicTypes);
            default:
               return null;
         }
      }

      /// <summary>
      ///   What a subpattern's property is read off: the property of an enclosing subpattern when nested, else the expression the
      ///   pattern tests, through "not", "and", "or" and parentheses.
      /// </summary>
      private static string PatternOwner(SubpatternSyntax sub)
      {
         SyntaxNode node = sub.Parent?.Parent; // PropertyPatternClause, then its RecursivePattern
         while (node is PatternSyntax && node.Parent is PatternSyntax) node = node.Parent;

         switch (node?.Parent)
         {
            case SubpatternSyntax outer:
               return (outer.ExpressionColon?.Expression as IdentifierNameSyntax)?.Identifier.Text
                      ?? (outer.ExpressionColon?.Expression as MemberAccessExpressionSyntax)?.Name.Identifier.Text;
            case IsPatternExpressionSyntax test:
               return OwnerOf(test.Expression, sub);
            case SwitchExpressionArmSyntax {Parent: SwitchExpressionSyntax s}:
               return OwnerOf(s.GoverningExpression, sub);
            case CasePatternSwitchLabelSyntax {Parent: SwitchSectionSyntax {Parent: SwitchStatementSyntax st}}:
               return OwnerOf(st.Expression, sub);
            default:
               return null;
         }
      }

      private static string KeyOf(string owner, string member, HashSet<string> logicTypes)
      {
         if (owner == null || logicTypes.Contains(owner) || owner is "Math" or "MathF" or "string" or "String" or "Enumerable") return null;
         if (PlayerAliases.TryGetValue(owner, out string alias)) owner = alias;

         return $"{owner}.{member}";
      }

      private static string OwnerOf(ExpressionSyntax receiver, SyntaxNode at)
      {
         switch (receiver)
         {
            case null:
               return null;
            case MemberAccessExpressionSyntax m:
               return m.Name.Identifier.Text;
            case MemberBindingExpressionSyntax b:
               return b.Name.Identifier.Text;
            case ConditionalAccessExpressionSyntax c:
               return OwnerOf(c.WhenNotNull, at);
            case InvocationExpressionSyntax:
            case ThisExpressionSyntax:
               return null;
            case IdentifierNameSyntax id:
               string name = id.Identifier.Text;
               string declared = DeclaredTypeOf(name, at);
               if (declared != null) return declared;

               // A capitalised name is a type read statically (Hero, Kingdom, ModSettings). A lowercase one whose type
               // the syntax does not give (a lambda's "h", a var) is dropped rather than guessed.
               return name.Length > 0 && char.IsUpper(name[0]) ? name : null;
            default:
               return null;
         }
      }

      /// <summary>The declared type of a parameter or explicitly typed local named <paramref name="name" /> in the enclosing member.</summary>
      private static string DeclaredTypeOf(string name, SyntaxNode at)
      {
         MemberDeclarationSyntax member = at.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault(m => m is BaseMethodDeclarationSyntax or PropertyDeclarationSyntax);
         if (member == null) return null;

         ParameterSyntax parameter = member.DescendantNodes().OfType<ParameterSyntax>().FirstOrDefault(p => p.Identifier.Text == name && p.Type != null);
         if (parameter != null) return LastName(parameter.Type);

         VariableDeclarationSyntax local = member.DescendantNodes().OfType<VariableDeclarationSyntax>()
                                                 .FirstOrDefault(d => !d.Type.IsVar && d.Variables.Any(v => v.Identifier.Text == name));

         return local == null ? null : LastName(local.Type);
      }

      private static string LastName(TypeSyntax type)
      {
         switch (type)
         {
            case NullableTypeSyntax n:
               return LastName(n.ElementType);
            case QualifiedNameSyntax q:
               return q.Right.Identifier.Text;
            case SimpleNameSyntax s:
               return s.Identifier.Text;
            case PredefinedTypeSyntax p:
               return p.Keyword.Text;
            default:
               return type?.ToString();
         }
      }

      #endregion
   }
}
