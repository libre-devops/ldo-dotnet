using System.Windows.Markup;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.Desktop.Markup;

/// <summary>Gives a view a sentence from the text catalogue by its id, so that no view holds words of its own.</summary>
/// <param name="id">The text's id, such as hunt.title.</param>
[MarkupExtensionReturnType(typeof(string))]
public sealed class TextExtension(string id) : MarkupExtension
{
    /// <summary>The text's id.</summary>
    [ConstructorArgument("id")]
    public string Id { get; } = id;

    /// <inheritdoc />
    public override object ProvideValue(IServiceProvider serviceProvider) => TextCatalogue.Find(Id).Format();
}
