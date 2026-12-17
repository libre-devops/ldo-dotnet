namespace LibreDevOps.Ldo.Core.Words;

/// <summary>The core's sentences. This part: checking what a person gives.</summary>
public static partial class CoreTexts
{
    /// <summary>Something that should be a GUID is not one.</summary>
    public static readonly TextEntry FieldsNotGuid = new("fields.not.guid", "'{value}' isn't {what}. Expected a GUID, such as 00000000-0000-0000-0000-000000000000.");
}
