using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AspDeck.Rules;

/// <summary>
/// Analyzer that reports an error if a route leaves a refusal without an answer.
/// </summary>
// It only checks a project that creates a WebApp. It stays silent if an answer may come from code it can't see, such as an
// ingredient of another project.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnansweredRefusalRule : DiagnosticAnalyzer
{
    private const int HELD_DEPTH = 3;

    private readonly DiagnosticDescriptor descriptor =
        new DiagnosticDescriptor(
            id: "DECK1003_UnansweredRefusal",
            title: "A refusal has no answer",
            messageFormat:
            "'{0}' has no answer. Name one at the route, or for the whole app: "
            + "new RefusalAnswers(new AnswerTo<{0}>(new Conflict409())).",
            category: "AspDeck",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "An app with such a route does not start.",
            helpLinkUri: "https://github.com/Meerownymous/AspDeck/blob/main/docs/use-cases.md#the-usual-answer-to-a-refusal",
            customTags: WellKnownDiagnosticTags.CompilationEnd
        );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(compilation =>
        {
            var creations = new ConcurrentQueue<INamedTypeSymbol>();
            var unseenSources = new ConcurrentQueue<bool>();
            var openRefusals = new ConcurrentQueue<(INamedTypeSymbol Refusal, Location Place)>();
            compilation.RegisterOperationAction(
                operation =>
                {
                    foreach (
                        var created in
                        new[] { operation.Operation.Type }
                            .OfType<INamedTypeSymbol>()
                            .Where(created => created.Name is "WebApp" or "AnswerTo")
                    )
                        creations.Enqueue(created);
                },
                OperationKind.ObjectCreation
            );
            compilation.RegisterOperationAction(
                operation =>
                {
                    foreach (var refusal in OpenRefusals(operation.Operation))
                        openRefusals.Enqueue(refusal);
                },
                OperationKind.Invocation
            );
            compilation.RegisterOperationAction(
                operation =>
                {
                    if (IsUnseen(operation.Operation, operation.Compilation.Assembly))
                        unseenSources.Enqueue(true);
                },
                OperationKind.Invocation,
                OperationKind.ObjectCreation,
                OperationKind.TypeParameterObjectCreation,
                OperationKind.PropertyReference,
                OperationKind.FieldReference,
                OperationKind.MethodReference,
                OperationKind.TypeOf,
                OperationKind.Conversion,
                OperationKind.DeclarationPattern,
                OperationKind.RecursivePattern
            );
            compilation.RegisterSymbolAction(
                symbol =>
                {
                    if (IsHandedIn(symbol.Symbol, symbol.Compilation.Assembly))
                        unseenSources.Enqueue(true);
                },
                SymbolKind.NamedType,
                SymbolKind.Method,
                SymbolKind.Property,
                SymbolKind.Field
            );
            compilation.RegisterCompilationEndAction(end =>
            {
                if (unseenSources.IsEmpty)
                    foreach (var diagnostic in Diagnostics(creations.ToArray(), openRefusals))
                        end.ReportDiagnostic(diagnostic);
            });
        });
    }

    private IEnumerable<Diagnostic> Diagnostics(
        INamedTypeSymbol[] creations,
        IEnumerable<(INamedTypeSymbol Refusal, Location Place)> openRefusals
    )
    {
        var answeredNames =
            new HashSet<string>(
                creations
                    .Where(created => $"{created.OriginalDefinition}" == "AspDeck.Eluvion.AnswerTo<TRefusal>")
                    .Select(created => $"{created.TypeArguments[0]}")
            );
        return
            from open in openRefusals
            where creations.Any(created => $"{created}" == "AspDeck.WebApp")
            where answeredNames.Contains($"{open.Refusal}") is false
            where answeredNames.Contains(NameWithoutArguments(open.Refusal)) is false
            select Diagnostic.Create(
                descriptor,
                open.Place,
                open.Refusal.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
            );
    }

    private static IEnumerable<(INamedTypeSymbol Refusal, Location Place)> OpenRefusals(IOperation operation) =>
        from call in new[] { operation }
            .OfType<IInvocationOperation>()
        where $"{call.TargetMethod.ContainingType}" == "AspDeck.Eluvion.RespondingSmarts"
        from outcome in call.TargetMethod.TypeParameters
            .Zip(call.TargetMethod.TypeArguments, (parameter, argument) => (parameter, argument))
        from contract in outcome.parameter.ConstraintTypes
        where $"{contract}" == "Eluvion.IRefusal"
        from refusal in new[] { outcome.argument }
            .OfType<INamedTypeSymbol>()
        where IsUsual(refusal) is false
        select (refusal, call.Syntax.GetLocation());

    private static bool IsUsual(INamedTypeSymbol refusal) =>
        new[]
        {
            "Eluvion.Refusal.NoSuch",
            "Eluvion.Refusal.Unacceptable",
            "Eluvion.Refusal.Forbidden",
            "Eluvion.Refusal.Conflict"
        }.Contains(NameWithoutArguments(refusal));

    private static string NameWithoutArguments(INamedTypeSymbol symbol) =>
        symbol.ToDisplayString(
            SymbolDisplayFormat.CSharpErrorMessageFormat
                .WithGenericsOptions(SymbolDisplayGenericsOptions.None)
        );

    private static bool IsUnseen(IOperation operation, IAssemblySymbol project) =>
        operation switch
        {
            IInvocationOperation call => IsUnseenCall(call, project),
            IObjectCreationOperation { Constructor: { } constructor } =>
                IsUnseenMember(constructor, project) || IsOpenAnswer(constructor.ContainingType),
            ITypeParameterObjectCreationOperation { Type: { } created } => HoldsIngredient(created),
            IMemberReferenceOperation reference => IsUnseenMember(reference.Member, project) || IsOpenMember(reference.Member, project),
            ITypeOfOperation named =>
                HoldsIngredient(named.TypeOperand) || IsCaseAnswer(named.TypeOperand),
            IConversionOperation { Type: { } target, Operand.Type: { } source } cast =>
                (cast.IsImplicit is false || source.TypeKind == TypeKind.Dynamic)
                && HoldsIngredient(target)
                && HoldsIngredient(source) is false,
            IDeclarationPatternOperation { MatchedType: { } matched } pattern =>
                HoldsIngredient(matched) && HoldsIngredient(pattern.InputType) is false,
            IRecursivePatternOperation { MatchedType: { } matched } pattern =>
                HoldsIngredient(matched) && HoldsIngredient(pattern.InputType) is false,
            _ => false
        };

    private static bool IsHandedIn(ISymbol declared, IAssemblySymbol project) =>
        declared switch
        {
            INamedTypeSymbol symbol =>
                HoldsIngredient(symbol) && Bases(symbol).Any(parent => IsForeign(parent, project)),
            IMethodSymbol
            {
                MethodKind: MethodKind.Ordinary or MethodKind.Constructor,
                DeclaredAccessibility: not Accessibility.Private
            } method =>
                method.Parameters.Any(parameter => HoldsSource(parameter.Type)),
            IPropertySymbol { SetMethod.DeclaredAccessibility: not Accessibility.Private } property =>
                HoldsSource(property.Type),
            IFieldSymbol { IsReadOnly: false, DeclaredAccessibility: not Accessibility.Private } field =>
                HoldsSource(field.Type),
            _ => false
        };

    private static bool IsUnseenCall(IInvocationOperation call, IAssemblySymbol project) =>
        IsUnseenMember(call.TargetMethod, project)
        || IsOpenMember(call.TargetMethod, project)
        || (
            IsOfAspDeck(call.TargetMethod.ContainingAssembly) is false
            && (
                call.TargetMethod.TypeArguments.Any(IsCaseAnswer)
                || (
                    call.TargetMethod.IsGenericMethod
                    && IsOwn(call.TargetMethod, project) is false
                    && HoldsIngredient(call.TargetMethod.ReturnType)
                    && call.TargetMethod.Parameters.Any(parameter => HoldsIngredient(parameter.Type)) is false
                    && (call.Instance is { Type: { } receiver } && HoldsIngredient(receiver)) is false
                )
            )
        );

    private static bool IsUnseenMember(ISymbol member, IAssemblySymbol project) =>
        IsOfAspDeck(member.ContainingAssembly) is false
        && HandledSymbols(member).Any(symbol => HoldsIngredient(symbol) || HoldsBuilder(symbol))
        && Arguments(member)
            .Append(member.ContainingType)
            .Any(used => IsForeign(used, project));

    private static bool IsOpenMember(ISymbol member, IAssemblySymbol project) =>
        IsOwn(member, project)
        && (member.IsAbstract || member.IsVirtual)
        && HandledSymbols(member).Any(HoldsIngredient);

    private static bool IsOwn(ISymbol member, IAssemblySymbol project) => SymbolEqualityComparer.Default.Equals(member.ContainingAssembly, project);

    private static bool IsForeign(ITypeSymbol symbol, IAssemblySymbol project) =>
        symbol.ContainingAssembly is { } assembly
        && SymbolEqualityComparer.Default.Equals(assembly, project) is false
        && IsOfAspDeck(assembly) is false
        && KnowsAspDeck(assembly);

    private static bool HoldsSource(ITypeSymbol symbol) =>
        HoldsIngredient(symbol) || (symbol.TypeKind == TypeKind.Delegate && HoldsBuilder(symbol));

    private static bool IsOpenAnswer(INamedTypeSymbol created) =>
        $"{created.OriginalDefinition}" == "AspDeck.Eluvion.AnswerTo<TRefusal>"
        && HasOpenArgument(created);

    private static bool HasOpenArgument(INamedTypeSymbol symbol) =>
        symbol.TypeArguments.Any(argument =>
            argument is ITypeParameterSymbol
            || (argument is INamedTypeSymbol named && HasOpenArgument(named))
        );

    private static bool IsCaseAnswer(ITypeSymbol symbol) => $"{symbol}" == "AspDeck.ICaseAnswer";

    private static bool IsOfAspDeck(IAssemblySymbol assembly) =>
        assembly.Name
            is "AspDeck"
            or "AspDeck.Azure"
            or "AspDeck.Eluvion"
            or "AspDeck.OpenApi"
            or "AspDeck.OpenId"
            or "AspDeck.Testing";

    private static bool KnowsAspDeck(IAssemblySymbol assembly)
    {
        var known = new HashSet<IAssemblySymbol>(SymbolEqualityComparer.Default);
        var open = new Queue<IAssemblySymbol>([assembly]);
        while (open.Count > 0)
            foreach (
                var reference in
                open
                    .Dequeue()
                    .Modules
                    .SelectMany(module => module.ReferencedAssemblySymbols)
            )
                if (known.Add(reference))
                    open.Enqueue(reference);
        return known.Any(IsOfAspDeck);
    }

    private static IEnumerable<ITypeSymbol> HandledSymbols(ISymbol member) =>
        member switch
        {
            IMethodSymbol method =>
                method.Parameters
                    .Select(parameter => parameter.Type)
                    .Append(method.MethodKind == MethodKind.Constructor ? method.ContainingType : method.ReturnType),
            IPropertySymbol property => [property.Type],
            IFieldSymbol field => [field.Type],
            _ => []
        };

    private static IEnumerable<ITypeSymbol> Arguments(ISymbol member) =>
        member.ContainingType.TypeArguments
            .Concat(
                new[] { member }
                    .OfType<IMethodSymbol>()
                    .SelectMany(method => method.TypeArguments)
            );

    private static IEnumerable<INamedTypeSymbol> Bases(INamedTypeSymbol symbol)
    {
        for (var current = symbol.BaseType; current is { }; current = current.BaseType)
            yield return current;
        foreach (var contract in symbol.AllInterfaces)
            yield return contract;
    }

    private static bool HoldsIngredient(ITypeSymbol symbol) =>
        Holds(
            symbol,
            name => name is "AspDeck.IIngredient" or "AspDeck.IFeature<TOptions>",
            HELD_DEPTH
        );

    private static bool HoldsBuilder(ITypeSymbol symbol) =>
        Holds(
            symbol,
            name =>
                name
                    is "Microsoft.Extensions.DependencyInjection.IServiceCollection"
                    or "Microsoft.Extensions.Hosting.IHostApplicationBuilder"
                    or "Microsoft.Extensions.Hosting.IHostBuilder"
                    or "Microsoft.AspNetCore.Hosting.IWebHostBuilder",
            HELD_DEPTH
        );

    private static bool Holds(ITypeSymbol symbol, Func<string, bool> isSought, int depth) =>
        depth > 0
        && symbol switch
        {
            IArrayTypeSymbol array => Holds(array.ElementType, isSought, depth),
            ITypeParameterSymbol open => open.ConstraintTypes.Any(contract => Holds(contract, isSought, depth - 1)),
            INamedTypeSymbol named =>
                named.AllInterfaces
                    .Append(named)
                    .Any(contract => isSought($"{contract.OriginalDefinition}"))
                || named.TypeArguments.Any(argument => Holds(argument, isSought, depth - 1))
                || named.AllInterfaces
                    .SelectMany(contract => contract.TypeArguments)
                    .OfType<INamedTypeSymbol>()
                    .Any(argument => isSought($"{argument.OriginalDefinition}")),
            _ => false
        };
}
