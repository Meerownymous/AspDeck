using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using AspDeck.Null;
using Microsoft.Extensions.Validation;

namespace AspDeck.Validation;

/// <summary>
/// Resolver that finds the validation rules of a class, record or parameter on its own.
/// </summary>
// It doesn't know a record that has no rule, neither on itself nor in its lists and properties.
[Experimental("ASP0029")]
public sealed class RuleFindingInfoResolver(Func<Type, bool> isService) : IValidatableInfoResolver
{
    private readonly ConcurrentDictionary<Type, IValidatableInfo[]> knownInfos = new();
    private readonly ConditionalWeakTable<ValidateContext, HashSet<object>> validatedObjects = new();

    public bool TryGetValidatableTypeInfo(
        Type type,
        [NotNullWhen(true)] out IValidatableInfo? validatableInfo
    )
    {
        var infos = KnownInfos(type);
        validatableInfo = infos.FirstOrDefault(new NoRuleInfo());
        return infos.Length > 0;
    }

    public bool TryGetValidatableParameterInfo(
        ParameterInfo parameterInfo,
        [NotNullWhen(true)] out IValidatableInfo? validatableInfo
    )
    {
        var infos =
            new[] { parameterInfo }
                .Where(parameter => !IsExempt(parameter))
                .Select(parameter =>
                    new RuledParameterInfo(
                        parameter.ParameterType,
                        $"{parameter.Name}",
                        ShownName(parameter.GetCustomAttributes(), $"{parameter.Name}"),
                        parameter
                            .GetCustomAttributes<ValidationAttribute>()
                            .ToArray()
                    )
                ).ToArray<IValidatableInfo>();
        validatableInfo = infos.FirstOrDefault(new NoRuleInfo());
        return infos.Length > 0;
    }

    private bool IsExempt(ParameterInfo parameter) =>
        new ExemptingAttributes(parameter.GetCustomAttributes())
            .Any()
        || BindsItself(parameter.ParameterType)
        || !parameter.IsDefined(typeof(ValidationAttribute))
        && KnownInfos(parameter.ParameterType).Length == 0;

    private static bool BindsItself(Type value) =>
        value
            .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Any(method => method.Name == "BindAsync");

    private IValidatableInfo[] KnownInfos(Type record) => knownInfos.GetOrAdd(record, Infos);

    private IValidatableInfo[] Infos(Type record) =>
        HasRules(record)
            ? new UnwrappedRecords(record)
                .Contains(record)
                    ? [
                        new RuledRecordInfo(
                            record,
                            PropertyInfos(record),
                            record
                                .GetCustomAttributes<ValidationAttribute>(true)
                                .ToArray(),
                            validatedObjects
                        )
                    ]
                    : [new NestedListInfo(record)]
            : [];

    private RuledPropertyInfo[] PropertyInfos(Type record) =>
        new ValidatedProperties(record, isService)
            .Select(property =>
                (
                    Property: property,
                    Rules:
                        new PropertyRules(record, property)
                            .ToArray()
                )
            ).Where(known => known.Rules.Length > 0 || HasRules(known.Property.PropertyType))
            .Select(known =>
                new RuledPropertyInfo(
                    record,
                    known.Property,
                    ShownName(
                        new NamesakeParameters(record, known.Property)
                            .SelectMany(parameter => parameter.GetCustomAttributes())
                            .Concat(known.Property.GetCustomAttributes()),
                        known.Property.Name
                    ),
                    known.Rules
                )
            ).ToArray();

    private bool HasRules(Type value) =>
        new ReachableRecords(value, isService)
            .Any(record => IsOpen(record) || DeclaresRules(record));

    private bool DeclaresRules(Type record) =>
        record.IsAssignableTo(typeof(IValidatableObject))
        || record.IsDefined(typeof(ValidationAttribute), true)
        || new Ancestry(record)
            .SelectMany(level =>
                new ValidatedProperties(level, isService)
                    .SelectMany(property => new PropertyRules(level, property))
            ).Any();

    private static bool IsOpen(Type record) =>
        record.IsAbstract
        && !record.IsDefined(typeof(JsonDerivedTypeAttribute), false);

    private static string ShownName(IEnumerable<Attribute> attributes, string name) =>
        attributes
            .OfType<DisplayAttribute>()
            .Select(display => display.Name)
            .OfType<string>()
            .Where(shownName => shownName.Length > 0)
            .FirstOrDefault(name);

    private static void Refuse(ValidateContext context, string path, string reason) =>
        context.ValidationErrors =
            new Dictionary<string, string[]>(
                new NullFallback<Dictionary<string, string[]>>(context.ValidationErrors, () => [])
                    .Value()
            )
            {
                [path] = [reason]
            };

    private sealed class RuledParameterInfo(
        Type parameter,
        string name,
        string shownName,
        ValidationAttribute[] rules
    ) : ValidatableParameterInfo(parameter, name, shownName)
    {
        protected override ValidationAttribute[] GetValidationAttributes() => rules;
    }

    private sealed class RuledPropertyInfo(
        Type record,
        PropertyInfo property,
        string shownName,
        ValidationAttribute[] rules
    ) : ValidatablePropertyInfo(
        record,
        IsStructList(property.PropertyType) ? typeof(object) : property.PropertyType,
        property.Name,
        shownName
    )
    {
        private readonly ConcurrentDictionary<Type, bool> replacedProperties = new();

        protected override ValidationAttribute[] GetValidationAttributes() => rules;

        public override async Task ValidateAsync(object? value, ValidateContext context, CancellationToken cancel)
        {
            var pathSnapshot = context.CurrentValidationPath;
            if (!replacedProperties.GetOrAdd(context.ValidationContext.ObjectType, IsReplaced))
                try
                {
                    await base.ValidateAsync(value, context, cancel);
                }
                catch (TargetInvocationException)
                {
                    if (rules.Length > 0)
                        Refuse(
                            context,
                            $"{pathSnapshot}.{property.Name}".TrimStart('.'),
                            "The value cannot be read."
                        );
                }
        }

        private bool IsReplaced(Type derived) =>
            derived != property.ReflectedType
            && derived.IsAssignableTo(property.ReflectedType)
            && derived
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(known => known.Name == property.Name && known.DeclaringType != property.DeclaringType)
                .Any(known => IsHiding(known) || IsExempt(derived, known));

        private bool IsHiding(PropertyInfo known) =>
            property.ReflectedType is { IsClass: true }
            && known.GetMethod is { } getter
            && property.GetMethod is { } hidden
            && getter.GetBaseDefinition() != hidden.GetBaseDefinition();

        private static bool IsExempt(Type derived, PropertyInfo known) =>
            new ExemptingAttributes(
                new NamesakeParameters(derived, known)
                    .SelectMany(parameter => parameter.GetCustomAttributes())
                    .Concat(
                        known.GetCustomAttributes(false)
                            .OfType<Attribute>()
                    )
            ).Any();

        private static bool IsStructList(Type value) =>
            value.IsValueType
            && !new UnwrappedRecords(value)
                .Contains(value);
    }

    private sealed class RuledRecordInfo(
        Type record,
        RuledPropertyInfo[] properties,
        ValidationAttribute[] rules,
        ConditionalWeakTable<ValidateContext, HashSet<object>> validatedObjects
    ) : ValidatableTypeInfo(record, properties)
    {
        protected override ValidationAttribute[] GetValidationAttributes() => rules;

        public override async Task ValidateAsync(object? value, ValidateContext context, CancellationToken cancel)
        {
            var contextSnapshot = context.ValidationContext;
            foreach (
                var found in
                new[] { value }
                    .OfType<object>()
                    .Where(ValidatedObjects(context).Add)
            )
                if (context.CurrentDepth >= context.ValidationOptions.MaxDepth)
                    Refuse(context, context.CurrentValidationPath, "The value is nested too deeply.");
                else
                    try
                    {
                        context.ValidationContext =
                            new ValidationContext(
                                found,
                                contextSnapshot.DisplayName,
                                contextSnapshot,
                                contextSnapshot.Items
                            )
                            {
                                MemberName = contextSnapshot.MemberName
                            };
                        await base.ValidateAsync(found, context, cancel);
                    }
                    finally
                    {
                        context.ValidationContext = contextSnapshot;
                    }
        }

        private HashSet<object> ValidatedObjects(ValidateContext context) =>
            validatedObjects.GetValue(
                context,
                _ => new HashSet<object>(ReferenceEqualityComparer.Instance)
            );
    }

    private sealed class NoRuleInfo : IValidatableInfo
    {
        public Task ValidateAsync(object? value, ValidateContext context, CancellationToken cancel) => Task.CompletedTask;
    }

    private sealed class NestedListInfo(Type list) : IValidatableInfo
    {
        public async Task ValidateAsync(object? value, ValidateContext context, CancellationToken cancel)
        {
            var pathSnapshot = context.CurrentValidationPath;
            context.CurrentValidationPath = "";
            if (
                new[] { value }
                    .OfType<object>()
                    .Any(IsDefault) is false
            )
                await new RuledParameterInfo(list, pathSnapshot, pathSnapshot, [])
                    .ValidateAsync(value, context, cancel);
            context.CurrentValidationPath = pathSnapshot;
        }

        private bool IsDefault(object value) =>
            list.IsValueType
            && RuntimeHelpers
                .GetUninitializedObject(list)
                .Equals(value);
    }
}
