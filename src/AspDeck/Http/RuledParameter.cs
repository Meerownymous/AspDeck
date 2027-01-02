using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace AspDeck.Http;

/// <summary>
/// Parameter like the given one, with another default and further rules.
/// </summary>
// It has no default if the list of defaults is empty. It only names the further rules if it is asked for every rule.
public sealed class RuledParameter(
    ParameterInfo inner,
    IReadOnlyList<object> defaults,
    params ValidationAttribute[] rules
) : ParameterInfo
{
    public override MemberInfo Member => inner.Member;

    public override string Name => $"{inner.Name}";

    public override Type ParameterType => inner.ParameterType;

    public override bool HasDefaultValue => defaults.Count > 0;

    public override object DefaultValue => defaults.FirstOrDefault(DBNull.Value);

    public override object RawDefaultValue => DefaultValue;

    public override object[] GetCustomAttributes(bool inherit) => inner.GetCustomAttributes(inherit);

    public override object[] GetCustomAttributes(Type attributeType, bool inherit) =>
        attributeType == typeof(ValidationAttribute)
            ? inner
                .GetCustomAttributes(attributeType, inherit)
                .OfType<ValidationAttribute>()
                .Concat(rules)
                .ToArray()
            : inner.GetCustomAttributes(attributeType, inherit);

    public override IList<CustomAttributeData> GetCustomAttributesData() => inner.GetCustomAttributesData();

    public override bool IsDefined(Type attributeType, bool inherit) =>
        GetCustomAttributes(attributeType, inherit).Length > 0;
}
