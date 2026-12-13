//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Migration;

/// <summary>
/// One migration observation for a source file.
/// </summary>
/// <param name="Kind">The machine-readable kind.</param>
/// <param name="Line">The 1-based line number.</param>
/// <param name="Detail">A human-readable description.</param>
internal sealed record MigrationFinding(string Kind, int Line, string Detail) {
    /// <summary>RuleFor gained a member-name argument.</summary>
    public const string RuleForMemberName = "rulefor-member-name";

    /// <summary>A WithErrorCode call was renamed to WithCode.</summary>
    public const string WithCodeRenamed = "withcode-renamed";

    /// <summary>A Required attribute was converted to NotNull with a review note.</summary>
    public const string RequiredConverted = "required-converted";

    /// <summary>A validator class was converted to a fluent validator.</summary>
    public const string ValidatorConverted = "validator-converted";

    /// <summary>Rules moved from a parameterized constructor into Configure.</summary>
    public const string ConstructorRulesExtracted = "constructor-rules-extracted";

    /// <summary>A FluentValidation RuleSet block became a Jeninnet builder RuleSet.</summary>
    public const string RuleSetConverted = "ruleset-converted";

    /// <summary>A DataAnnotations attribute was mapped to a Jeninnet attribute.</summary>
    public const string AttributeConverted = "attribute-converted";

    /// <summary>A pattern needs human review and was left untouched.</summary>
    public const string NeedsReview = "needs-review";
}

/// <summary>
/// The migration outcome for one source file.
/// </summary>
internal sealed class FileMigration {
    /// <summary>Gets the display path of the file.</summary>
    public required string Path { get; init; }

    /// <summary>Gets the rewritten source text.</summary>
    public required string NewText { get; set; }

    /// <summary>Gets a value indicating whether the text changed.</summary>
    public required bool Changed { get; set; }

    /// <summary>Gets the applied conversions in file order.</summary>
    public List<MigrationFinding> Converted { get; } = [];

    /// <summary>Gets the items left for humans in file order.</summary>
    public List<MigrationFinding> NeedsReview { get; } = [];

    internal void AddConverted(MigrationFinding finding) => Converted.Add(finding);

    internal void AddNeedsReview(MigrationFinding finding) => NeedsReview.Add(finding);
}

/// <summary>
/// Migrates one C# source text from supported validation idioms to Jeninnet
/// idioms using syntax analysis only (no project references required). Only known-safe patterns
/// are rewritten; everything else is reported for human review.
/// </summary>
internal static class MigrationEngine {
    private const string RULE_FOR_NAME = "RuleFor";
    private const string RULE_SET_NAME = "RuleSet";
    /// <summary>
    /// Analyzes and rewrites one source text.
    /// </summary>
    /// <param name="path">The display path used in findings.</param>
    /// <param name="text">The source text.</param>
    /// <returns>The migration outcome for the file.</returns>
    public static FileMigration MigrateSource(string path, string text) {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(text);

        var tree = CSharpSyntaxTree.ParseText(text);
        var root = tree.GetCompilationUnitRoot();

        var migration = new FileMigration {
            Path = path,
            NewText = text,
            Changed = false
        };

        var rewriter = new MigrationRewriter(migration);
        var rewritten = (CompilationUnitSyntax)rewriter.Visit(root);
        var newText = rewritten.ToFullString();

        migration.NewText = newText;
        migration.Changed = !string.Equals(newText, text, StringComparison.Ordinal);
        return migration;
    }

    private sealed class MigrationRewriter(FileMigration migration) : CSharpSyntaxRewriter {
        private const string REQUIRED_TODO =
            "// TODO(Jeninnet): DataAnnotations [Required] became Jeninnet [NotNull]; use [NotEmpty] when empty strings must fail.";
        private const string ATTRIBUTE_TODO =
            "// TODO(Jeninnet): DataAnnotations attributes became Jeninnet equivalents; review each semantic mapping before removing the old dependency.";
        private const string CUSTOM_TODO =
            "// TODO(Jeninnet): 'Custom' has no direct Jeninnet equivalent; rewrite it with the (value, context, errors) collector and remove this marker.";
        private const string TRANSFORM_TODO =
            "// TODO(Jeninnet): 'Transform' has no Jeninnet equivalent; rewrite the projection explicitly and remove this marker.";
        private const string CONSTRUCTOR_TODO =
            "// TODO(Jeninnet): This constructor shape cannot become Jeninnet Configure; convert the validator manually and remove this marker.";
        private const string UNSUPPORTED_RULE_TODO =
            "// TODO(Jeninnet): This rule pattern cannot be converted safely; rewrite it manually and remove this marker.";

        private static int GetLine(SyntaxNode node) =>
            node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

        private static string GetInvocationName(ExpressionSyntax expression) => expression switch {
            MemberAccessExpressionSyntax member => member.Name.Identifier.Text,
            IdentifierNameSyntax identifier => identifier.Identifier.Text,
            _ => string.Empty
        };

        private static bool HasMarker(SyntaxNode node, string marker) =>
            node.GetLeadingTrivia().Any(trivia =>
                trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) &&
                trivia.ToFullString().Contains(marker, StringComparison.Ordinal));

        private static string GetIndentText(SyntaxNode node) {
            var trivia = node.GetLeadingTrivia();

            for(var index = trivia.Count - 1; index >= 0; index--) {
                if(trivia[index].IsKind(SyntaxKind.EndOfLineTrivia)) {
                    return index + 1 < trivia.Count && trivia[index + 1].IsKind(SyntaxKind.WhitespaceTrivia)
                        ? trivia[index + 1].ToFullString()
                        : string.Empty;
                }
            }

            return trivia.Any() && trivia[0].IsKind(SyntaxKind.WhitespaceTrivia)
                ? trivia[0].ToFullString()
                : string.Empty;
        }

        private static T AddMarker<T>(T node, string marker) where T : SyntaxNode {
            var leading = node.GetLeadingTrivia()
                .Add(SyntaxFactory.Comment(marker))
                .Add(SyntaxFactory.EndOfLine(GetNewLine(node)))
                .Add(SyntaxFactory.Whitespace(GetIndentText(node)));
            return node.WithLeadingTrivia(leading);
        }

        private static bool IsAbstractValidatorBase(BaseTypeSyntax baseType, out string modelType) {
            modelType = string.Empty;
            var type = baseType.Type;

            while(type is QualifiedNameSyntax qualified) {
                type = qualified.Right;
            }

            if(type is not GenericNameSyntax generic ||
               !string.Equals(generic.Identifier.Text, "AbstractValidator", StringComparison.Ordinal) ||
               generic.TypeArgumentList.Arguments.Count != 1) {
                return false;
            }

            modelType = generic.TypeArgumentList.Arguments[0].ToString();
            return true;
        }

        private static bool TryGetMemberPath(ExpressionSyntax expression, string parameterName, out string path) {
            path = string.Empty;
            var segments = new Stack<string>();
            var current = expression;

            while(current is MemberAccessExpressionSyntax access) {
                segments.Push(access.Name.Identifier.Text);
                current = access.Expression;
            }

            if(current is not IdentifierNameSyntax identifier ||
               !string.Equals(identifier.Identifier.Text, parameterName, StringComparison.Ordinal)) {
                return false;
            }

            path = string.Join(".", segments);
            return segments.Count > 0;
        }

        private static bool IsAbstractValidatorName(TypeSyntax type) {
            while(type is QualifiedNameSyntax qualified) {
                type = qualified.Right;
            }

            return type is GenericNameSyntax generic &&
                string.Equals(generic.Identifier.Text, "AbstractValidator", StringComparison.Ordinal);
        }

        private static string GetAttributeName(AttributeSyntax node) => node.Name switch {
            IdentifierNameSyntax identifier => identifier.Identifier.Text,
            QualifiedNameSyntax qualified => qualified.Right.Identifier.Text,
            GenericNameSyntax generic => generic.Identifier.Text,
            _ => string.Empty
        };

        private static bool IsRequiredAttribute(AttributeSyntax node) {
            var name = GetAttributeName(node);

            return string.Equals(name, "Required", StringComparison.Ordinal) ||
                string.Equals(name, "RequiredAttribute", StringComparison.Ordinal);
        }

        private static string? GetRoutedAttributeName(AttributeSyntax node) => GetAttributeName(node) switch {
            "StringLength" or "StringLengthAttribute" => "MaximumLength",
            "EmailAddress" or "EmailAddressAttribute" => "Email",
            "Range" or "RangeAttribute" => "InclusiveBetween",
            _ => null
        };

        private static bool IsSafeRoutedAttribute(AttributeSyntax node) {
            var arguments = node.ArgumentList?.Arguments;

            return GetRoutedAttributeName(node) switch {
                "MaximumLength" => arguments is { Count: 1 } && arguments.Value[0].NameColon is null,
                "Email" => arguments?.Any() is not true,
                "InclusiveBetween" => arguments is { Count: 2 } &&
                    arguments.Value.All(static argument => argument.NameColon is null),
                _ => false
            };
        }

        private static bool IsRuleStatement(StatementSyntax statement) =>
            statement.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(invocation =>
                GetInvocationName(invocation.Expression) is RULE_FOR_NAME or RULE_SET_NAME);

        private static bool ReferencesParameter(SyntaxNode node, IReadOnlyCollection<string> parameters) =>
            node.DescendantNodes().OfType<IdentifierNameSyntax>()
                .Any(identifier => parameters.Contains(identifier.Identifier.Text, StringComparer.Ordinal));

        private static List<string> GetConstructorScopeNames(ConstructorDeclarationSyntax constructor) {
            var names = constructor.ParameterList.Parameters
                .Select(static parameter => parameter.Identifier.Text)
                .ToList();

            if(constructor.Body is null) {
                return names;
            }

            names.AddRange(constructor.Body.DescendantNodes()
                .OfType<VariableDeclaratorSyntax>()
                .Select(static declarator => declarator.Identifier.Text));
            names.AddRange(constructor.Body.DescendantNodes()
                .OfType<ForEachStatementSyntax>()
                .Select(static statement => statement.Identifier.Text));
            names.AddRange(constructor.Body.DescendantNodes()
                .OfType<SingleVariableDesignationSyntax>()
                .Select(static designation => designation.Identifier.Text));

            return names;
        }

        private static bool IsUnsupportedRuleInvocation(InvocationExpressionSyntax invocation) {
            var name = GetInvocationName(invocation.Expression);

            if(name is "Custom" or "Transform") {
                return true;
            }

            if(string.Equals(name, RULE_SET_NAME, StringComparison.Ordinal)) {
                var arguments = invocation.ArgumentList.Arguments;

                return arguments.Count != 2 ||
                       arguments[1].Expression is not LambdaExpressionSyntax { Body: BlockSyntax };
            }

            if(string.Equals(name, RULE_FOR_NAME, StringComparison.Ordinal) &&
               invocation.ArgumentList.Arguments.Count == 1) {
                var argument = invocation.ArgumentList.Arguments[0].Expression;

                return argument is not SimpleLambdaExpressionSyntax { Body: ExpressionSyntax selector } lambda ||
                       !TryGetMemberPath(selector, lambda.Parameter.Identifier.Text, out _);
            }

            return false;
        }

        private static bool HasUnsupportedRulePattern(SyntaxNode node) =>
            node.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(IsUnsupportedRuleInvocation);

        private static (string Marker, string Detail) GetUnsupportedRuleInfo(string name) => name switch {
            "Custom" => (CUSTOM_TODO,
                "'Custom' is a source escape hatch with no safe automatic conversion: rewrite it against Jeninnet's error collector (value, context, errors) and remove this marker."),
            "Transform" => (TRANSFORM_TODO,
                "'Transform' has no Jeninnet equivalent: rewrite the projection explicitly as a Jeninnet rule and remove this marker."),
            RULE_SET_NAME => (UNSUPPORTED_RULE_TODO,
                "The source RuleSet needs a name and a lambda with a statement block; Jeninnet RuleSet passes a rule builder to that lambda, so convert it manually."),
            _ => (UNSUPPORTED_RULE_TODO,
                "The source RuleFor uses a selector Jeninnet cannot name automatically; add an explicit member name and convert the rule manually.")
        };

        private static MemberAccessExpressionSyntax CreateCall(string receiver, string method, SyntaxTriviaList leadingTrivia) =>
            SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                SyntaxFactory.IdentifierName(receiver),
                SyntaxFactory.IdentifierName(method))
                .WithLeadingTrivia(leadingTrivia);

        private static string GetNewLine(SyntaxNode node) {
            var endOfLine = node.GetFirstToken().GetPreviousToken().TrailingTrivia
                .LastOrDefault(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                .ToFullString();
            return endOfLine.Length == 0 ? "\n" : endOfLine;
        }

        public override SyntaxNode? VisitClassDeclaration(ClassDeclarationSyntax node) {
            var validatorBase = node.BaseList?.Types.FirstOrDefault(static baseType =>
                baseType.Type is TypeSyntax type && IsAbstractValidatorName(type));

            if(validatorBase is null || !IsAbstractValidatorBase(validatorBase, out var modelType)) {
                return base.VisitClassDeclaration(node);
            }

            var originalConstructor = node.Members.OfType<ConstructorDeclarationSyntax>().ToList() is [var singleConstructor]
                ? singleConstructor
                : null;
            var originalStatements = originalConstructor?.Body?.Statements ?? [];
            var blockReason = GetConstructorBlockReason(node, originalConstructor, originalStatements);

            if(blockReason is not null) {
                return RecordBlockedConstructor(node, blockReason);
            }

            if(originalConstructor is null || HasUnsupportedRulePattern(originalConstructor)) {
                return base.VisitClassDeclaration(node);
            }

            return RewriteValidatorClass(node, originalConstructor, originalStatements, modelType);
        }

        private SyntaxNode? RecordBlockedConstructor(ClassDeclarationSyntax node, string reason) {
            if(HasMarker(node, CONSTRUCTOR_TODO)) {
                return base.VisitClassDeclaration(node);
            }

            migration.AddNeedsReview(new MigrationFinding(
                MigrationFinding.NeedsReview,
                GetLine(node),
                reason));
            return base.VisitClassDeclaration(AddMarker(node, CONSTRUCTOR_TODO));
        }

        private static string? GetConstructorBlockReason(
            ClassDeclarationSyntax node,
            ConstructorDeclarationSyntax? originalConstructor,
            SyntaxList<StatementSyntax> originalStatements) {
            if(originalConstructor is null) {
                return $"Class '{node.Identifier.Text}' derives from the source validator base class but does not have exactly one constructor; Jeninnet Configure has a fixed builder signature, so convert it to Configure manually.";
            }

            if(originalConstructor.Initializer is not null) {
                return $"Constructor of '{node.Identifier.Text}' has a base/this initializer; Jeninnet Configure takes only the rule builder, so migrate its arguments manually.";
            }

            var scopeNames = GetConstructorScopeNames(originalConstructor);
            var ruleStatements = originalStatements.Where(IsRuleStatement).ToList();
            var constructorHasParameters = originalConstructor.ParameterList.Parameters.Any();

            if(constructorHasParameters && ruleStatements is []) {
                return $"Constructor of '{node.Identifier.Text}' takes parameters but contains no rules to move to Configure; convert it manually.";
            }

            if(ruleStatements.Any(statement => ReferencesParameter(statement, scopeNames))) {
                return $"Constructor of '{node.Identifier.Text}' declares parameters or locals that rule statements use directly; Jeninnet Configure cannot capture constructor-local state, so convert these rules to context.ServiceProvider access manually.";
            }

            if(!constructorHasParameters && originalStatements.Any(statement => !IsRuleStatement(statement))) {
                return $"Constructor of '{node.Identifier.Text}' contains statements Jeninnet Configure cannot preserve; move only the rules to Configure manually.";
            }

            return null;
        }

        private ClassDeclarationSyntax RewriteValidatorClass(
            ClassDeclarationSyntax node,
            ConstructorDeclarationSyntax originalConstructor,
            SyntaxList<StatementSyntax> originalStatements,
            string modelType) {
            var originalConstructorLine = GetLine(originalConstructor);
            var hasInjectedParameters = originalConstructor.ParameterList.Parameters.Any();

            // Record findings from the ORIGINAL syntax. Nodes reached through ancestors rebuilt
            // below resolve their lines against a synthetic tree, so recording must happen before
            // any With* call on this path. The structural result is discarded here; the real
            // rewrite runs on the base-visited statements with recording disabled.
            RecordRuleForFindings(originalStatements, modelType, "builder");

            var rewritten = RewriteBaseList((ClassDeclarationSyntax)base.VisitClassDeclaration(node)!, modelType);
            var constructor = rewritten.Members.OfType<ConstructorDeclarationSyntax>().Single();
            var configureStatements = hasInjectedParameters
                ? SyntaxFactory.List((constructor.Body?.Statements ?? []).Where(IsRuleStatement))
                : constructor.Body?.Statements ?? [];
            var configure = CreateConfigureMethod(constructor, configureStatements, modelType, hasInjectedParameters);

            if(hasInjectedParameters) {
                rewritten = MoveRulesOutOfConstructor(rewritten, constructor, configure);
                migration.AddConverted(new MigrationFinding(
                    MigrationFinding.ConstructorRulesExtracted,
                    originalConstructorLine,
                    $"Rules from the parameterized constructor of '{node.Identifier.Text}' moved to Configure; constructor assignments stay in their original order."));
            } else {
                rewritten = rewritten.WithMembers(rewritten.Members.Replace(constructor, configure));
            }

            migration.AddConverted(new MigrationFinding(
                MigrationFinding.ValidatorConverted,
                GetLine(node),
                $"Class '{node.Identifier.Text}' converts from the source validator base class to Jeninnet Validator<{modelType}> with Configure: Jeninnet builds rules in the overridden Configure method instead of the constructor."));

            return rewritten;
        }

        private static ClassDeclarationSyntax RewriteBaseList(ClassDeclarationSyntax rewritten, string modelType) {
            var baseList = rewritten.BaseList;
            var rewrittenBase = baseList?.Types.FirstOrDefault(static baseType =>
                baseType.Type is TypeSyntax type && IsAbstractValidatorName(type));

            if(baseList is null || rewrittenBase is null) {
                return rewritten;
            }

            var newBase = SyntaxFactory.SimpleBaseType(SyntaxFactory.ParseTypeName($"Validator<{modelType}>"));
            var bases = newBase.WithLeadingTrivia(rewrittenBase.GetLeadingTrivia())
                               .WithTrailingTrivia(rewrittenBase.GetTrailingTrivia());
            return rewritten.WithBaseList(baseList.WithTypes(
                baseList.Types.Replace(rewrittenBase, bases)));
        }

        private MethodDeclarationSyntax CreateConfigureMethod(
            ConstructorDeclarationSyntax constructor,
            SyntaxList<StatementSyntax> statements,
            string modelType,
            bool hasInjectedParameters) {
            var ctorLeading = constructor.GetLeadingTrivia().ToFullString();
            var braceEol = GetNewLine(constructor);
            var memberIndent = GetMemberIndent(ctorLeading);
            var braceLeading = SyntaxFactory.TriviaList(
                SyntaxFactory.EndOfLine(braceEol),
                SyntaxFactory.Whitespace(memberIndent));
            var closeBrace = SyntaxFactory.Token(SyntaxKind.CloseBraceToken)
                .WithLeadingTrivia(SyntaxFactory.Whitespace(memberIndent));

            if(hasInjectedParameters) {
                closeBrace = closeBrace.WithTrailingTrivia(SyntaxFactory.EndOfLine(braceEol));
            }

            var body = SyntaxFactory.Block(
                SyntaxFactory.Token(SyntaxKind.OpenBraceToken)
                    .WithLeadingTrivia(braceLeading)
                    .WithTrailingTrivia(SyntaxFactory.EndOfLine(braceEol)),
                RewriteStatements(statements, modelType, "builder", recordFindings: false),
                closeBrace);
            var header = (MethodDeclarationSyntax)SyntaxFactory.ParseMemberDeclaration(
                $"protected override void Configure(ValidatorRuleBuilder<{modelType}> builder)")!;

            return header
                .WithBody(body)
                .WithLeadingTrivia(hasInjectedParameters
                    ? braceLeading
                    : constructor.GetLeadingTrivia())
                .WithTrailingTrivia(hasInjectedParameters
                    ? SyntaxFactory.TriviaList()
                    : constructor.GetTrailingTrivia());
        }

        private static string GetMemberIndent(string leading) {
            var lastBreak = leading.LastIndexOf('\n');

            if(lastBreak < 0 || lastBreak + 1 >= leading.Length) {
                return "    ";
            }

            var indent = leading[(lastBreak + 1)..];
            return indent.Length == 0 ? "    " : indent;
        }

        private static ClassDeclarationSyntax MoveRulesOutOfConstructor(
            ClassDeclarationSyntax rewritten,
            ConstructorDeclarationSyntax constructor,
            MethodDeclarationSyntax configure) {
            var remaining = SyntaxFactory.List(
                (constructor.Body?.Statements ?? []).Where(statement => !IsRuleStatement(statement)));
            var constructorBody = (constructor.Body ?? SyntaxFactory.Block()).WithStatements(remaining);

            return rewritten.WithMembers(rewritten.Members.Replace(
                    constructor, constructor.WithBody(constructorBody)))
                .AddMembers(configure);
        }

        private void RecordRuleForFindings(
            IEnumerable<StatementSyntax> statements, string modelType, string receiver) {
            foreach(var statement in statements.Where(IsRuleStatement)) {
                RewriteStatement(statement, modelType, receiver, recordFindings: true);
            }
        }

        private SyntaxList<StatementSyntax> RewriteStatements(
            SyntaxList<StatementSyntax> statements, string modelType, string receiver, bool recordFindings) {
            var rewritten = new List<StatementSyntax>(statements.Count);

            foreach(var statement in statements) {
                rewritten.Add(RewriteStatement(statement, modelType, receiver, recordFindings));
            }

            return SyntaxFactory.List(rewritten);
        }

        private StatementSyntax RewriteStatement(
            StatementSyntax statement, string modelType, string receiver, bool recordFindings) {
            if(statement is ExpressionStatementSyntax ruleSetStatement &&
               ruleSetStatement.Expression is InvocationExpressionSyntax ruleSetInvocation &&
               GetInvocationName(ruleSetInvocation.Expression) == RULE_SET_NAME) {
                return ruleSetStatement.WithExpression(
                    RewriteRuleSet(ruleSetInvocation, modelType, receiver, recordFindings));
            }

            if(statement is not ExpressionStatementSyntax expressionStatement) {
                return statement;
            }

            return expressionStatement.WithExpression(
                RewriteExpression(expressionStatement.Expression, modelType, receiver, recordFindings));
        }

        private InvocationExpressionSyntax RewriteRuleSet(
            InvocationExpressionSyntax invocation, string modelType, string receiver, bool recordFindings) {
            var arguments = invocation.ArgumentList.Arguments;

            if(arguments.Count != 2 ||
               arguments[1].Expression is not LambdaExpressionSyntax lambda ||
               lambda.Body is not BlockSyntax body) {
                if(recordFindings) {
                    migration.AddNeedsReview(new MigrationFinding(
                        MigrationFinding.NeedsReview,
                        GetLine(invocation),
                        "The source RuleSet needs a name and a lambda with a statement block; Jeninnet RuleSet passes a rule builder to that lambda, so convert it manually."));
                }

                return invocation;
            }

            var lambdaName = lambda switch {
                SimpleLambdaExpressionSyntax simple => simple.Parameter.Identifier.Text,
                ParenthesizedLambdaExpressionSyntax parenthesized
                    when parenthesized.ParameterList.Parameters.Count == 1 =>
                    parenthesized.ParameterList.Parameters[0].Identifier.Text,
                _ => "rules"
            };
            var rewrittenBody = body.WithStatements(
                RewriteStatements(body.Statements, modelType, lambdaName, recordFindings));
            var arrow = SyntaxFactory.Token(SyntaxKind.EqualsGreaterThanToken)
                .WithLeadingTrivia(SyntaxFactory.Space)
                .WithTrailingTrivia(SyntaxFactory.Space);
            var newLambda = SyntaxFactory.SimpleLambdaExpression(
                    SyntaxFactory.Parameter(SyntaxFactory.Identifier(lambdaName))
                        .WithLeadingTrivia(lambda.GetLeadingTrivia()),
                    rewrittenBody)
                .WithArrowToken(arrow)
                .WithTrailingTrivia(lambda.GetTrailingTrivia());
            var call = CreateCall(receiver, RULE_SET_NAME, invocation.Expression.GetLeadingTrivia());
            var secondArgument = arguments[1].WithExpression(newLambda);
            var argumentList = invocation.ArgumentList.WithArguments(arguments.Replace(arguments[1], secondArgument));

            if(recordFindings) {
                migration.AddConverted(new MigrationFinding(
                    MigrationFinding.RuleSetConverted,
                    GetLine(invocation),
                    $"RuleSet '{arguments[0]}' became a Jeninnet builder RuleSet; its rules now use the lambda rule builder '{lambdaName}'."));
            }

            return invocation.WithExpression(call).WithArgumentList(argumentList);
        }

        private ExpressionSyntax RewriteExpression(
            ExpressionSyntax expression, string modelType, string receiver, bool recordFindings) {
            if(expression is not InvocationExpressionSyntax invocation) {
                return expression;
            }

            // Descend through fluent chains (RuleFor(...).NotEmpty()...) to the RuleFor call.
            if(invocation.Expression is MemberAccessExpressionSyntax chained &&
               chained.Expression is InvocationExpressionSyntax chainedReceiver) {
                var rewrittenReceiver = RewriteExpression(chainedReceiver, modelType, receiver, recordFindings);

                return ReferenceEquals(rewrittenReceiver, chainedReceiver)
                    ? invocation
                    : invocation.WithExpression(chained.WithExpression(rewrittenReceiver));
            }

            if(!string.Equals(GetInvocationName(invocation.Expression), RULE_FOR_NAME, StringComparison.Ordinal)) {
                return expression;
            }

            var builderCall = CreateCall(receiver, RULE_FOR_NAME, invocation.Expression.GetLeadingTrivia());

            if(invocation.ArgumentList.Arguments.Count != 1) {
                return invocation.WithExpression(builderCall);
            }

            if(invocation.ArgumentList.Arguments[0].Expression is not SimpleLambdaExpressionSyntax lambda ||
               lambda.Body is not ExpressionSyntax selector ||
               !TryGetMemberPath(selector, lambda.Parameter.Identifier.Text, out var path)) {
                if(recordFindings) {
                    migration.AddNeedsReview(new MigrationFinding(
                        MigrationFinding.NeedsReview,
                        GetLine(invocation),
                        "The source RuleFor uses a complex selector; Jeninnet needs an explicit member name for paths and localized messages — add the member-name argument manually."));
                }

                return invocation.WithExpression(builderCall);
            }

            var memberName = path.Contains('.', StringComparison.Ordinal)
                ? $"\"{path}\""
                : $"nameof({modelType}.{path})";

            if(recordFindings) {
                migration.AddConverted(new MigrationFinding(
                    MigrationFinding.RuleForMemberName,
                    GetLine(invocation),
                    $"Source RuleFor member '{path}' gained the explicit member name Jeninnet requires for member paths and localized messages."));
            }

            return invocation
                .WithExpression(builderCall)
                .WithArgumentList(invocation.ArgumentList.AddArguments(
                    SyntaxFactory.Argument(SyntaxFactory.ParseExpression(memberName))
                        .WithLeadingTrivia(SyntaxFactory.Space)));
        }

        public override SyntaxNode? VisitExpressionStatement(ExpressionStatementSyntax node) {
            var visited = (ExpressionStatementSyntax)base.VisitExpressionStatement(node)!;
            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach(var invocation in node.DescendantNodes().OfType<InvocationExpressionSyntax>()) {
                if(!IsUnsupportedRuleInvocation(invocation)) {
                    continue;
                }

                var (marker, detail) = GetUnsupportedRuleInfo(GetInvocationName(invocation.Expression));

                if(!seen.Add(marker) || HasMarker(node, marker)) {
                    continue;
                }

                migration.AddNeedsReview(new MigrationFinding(
                    MigrationFinding.NeedsReview,
                    GetLine(invocation),
                    detail));
                visited = AddMarker(visited, marker);
            }

            return visited;
        }

        public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node) {
            if(node.Expression is MemberAccessExpressionSyntax member &&
               string.Equals(member.Name.Identifier.Text, "WithErrorCode", StringComparison.Ordinal)) {
                migration.AddConverted(new MigrationFinding(
                    MigrationFinding.WithCodeRenamed,
                    GetLine(node),
                    "The source WithErrorCode was renamed to Jeninnet WithCode: error codes travel on WithCode in Jeninnet."));
                return node.WithExpression(member.WithName(SyntaxFactory.IdentifierName("WithCode")));
            }

            if(node.Expression is IdentifierNameSyntax identifier &&
               string.Equals(identifier.Identifier.Text, "WithErrorCode", StringComparison.Ordinal)) {
                migration.AddConverted(new MigrationFinding(
                    MigrationFinding.WithCodeRenamed,
                    GetLine(node),
                    "The source WithErrorCode was renamed to Jeninnet WithCode: error codes travel on WithCode in Jeninnet."));
                return node.WithExpression(SyntaxFactory.IdentifierName("WithCode"));
            }

            return base.VisitInvocationExpression(node);
        }

        public override SyntaxNode? VisitAttributeList(AttributeListSyntax node) {
            var convertedCount = node.Attributes.Count(attribute =>
                IsRequiredAttribute(attribute) ||
                (GetRoutedAttributeName(attribute) is not null && IsSafeRoutedAttribute(attribute)));
            var visited = (AttributeListSyntax)base.VisitAttributeList(node)!;

            if(convertedCount == 0) {
                return visited;
            }

            var marker = node.Attributes.Any(IsRequiredAttribute) ? REQUIRED_TODO : ATTRIBUTE_TODO;
            if(HasMarker(node, marker)) {
                return visited;
            }

            var comment = SyntaxFactory.Comment(marker);
            var leading = visited.GetLeadingTrivia()
                .Add(comment)
                .Add(SyntaxFactory.EndOfLine(GetNewLine(node)))
                .AddRange(visited.GetLeadingTrivia());
            return visited.WithLeadingTrivia(leading);
        }

        public override SyntaxNode? VisitAttribute(AttributeSyntax node) {
            if(IsRequiredAttribute(node)) {
                migration.AddConverted(new MigrationFinding(
                    MigrationFinding.RequiredConverted,
                    GetLine(node),
                    "DataAnnotations [Required] became Jeninnet [NotNull] with a review note: [Required] also rejects empty strings, so switch to [NotEmpty] when empty strings must fail."));
                migration.AddNeedsReview(new MigrationFinding(
                    MigrationFinding.NeedsReview,
                    GetLine(node),
                    "Review the DataAnnotations [Required] to Jeninnet [NotNull] mapping: use [NotEmpty] when empty strings must fail (for example when AllowEmptyStrings is false)."));

                return node.WithName(SyntaxFactory.ParseName("NotNull"));
            }

            var target = GetRoutedAttributeName(node);
            if(target is null) {
                return base.VisitAttribute(node);
            }

            var sourceName = GetAttributeName(node);
            if(!IsSafeRoutedAttribute(node)) {
                migration.AddNeedsReview(new MigrationFinding(
                    MigrationFinding.NeedsReview,
                    GetLine(node),
                    $"DataAnnotations [{sourceName}] uses named or additional arguments; Jeninnet [{target}] does not accept them directly, so convert the attribute manually."));
                return base.VisitAttribute(node);
            }

            migration.AddConverted(new MigrationFinding(
                MigrationFinding.AttributeConverted,
                GetLine(node),
                $"DataAnnotations [{sourceName}] became Jeninnet [{target}]; review the mapping before removing the old dependency."));
            migration.AddNeedsReview(new MigrationFinding(
                MigrationFinding.NeedsReview,
                GetLine(node),
                $"Review the DataAnnotations [{sourceName}] to Jeninnet [{target}] mapping; the codemod only rewrites the simple positional-argument form."));

            return node.WithName(SyntaxFactory.ParseName(target));
        }
    }
}
