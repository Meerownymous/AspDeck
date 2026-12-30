using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace AspDeck.LoginKey;

/// <summary>
/// XML repository made of functions that read and write each element as text.
/// </summary>
public abstract class XmlRepositoryEnvelope(Func<string[]> all, Action<string, string> add) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements() =>
        all()
            .Select(text => XElement.Parse(text))
            .ToArray();

    public void StoreElement(XElement element, string friendlyName) => add(friendlyName, $"{element}");
}
