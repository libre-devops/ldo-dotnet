namespace LibreDevOps.Ldo.Atlassian.Tests.Jira;

/// <summary>Made-up create screens, as Jira's create metadata gives an issue type's fields.</summary>
internal static class CreateScreens
{
    /// <summary>A priority with three choices, Medium the default.</summary>
    public const string Priority = /*lang=json,strict*/ """{"fieldId":"priority","key":"priority","name":"Priority","required":false,"hasDefaultValue":true,"schema":{"type":"priority","system":"priority"},"allowedValues":[{"self":"https://contoso.atlassian.net/rest/api/3/priority/2","id":"2","name":"High"},{"id":"3","name":"Medium"},{"id":"4","name":"Low"}],"defaultValue":{"id":"3","name":"Medium"}}""";

    /// <summary>A Task's create screen on a team-managed project: everything a runbook sets, a priority, and a reporter Jira fills in.</summary>
    public static readonly string Task = With(
        Field("summary", "Summary", required: true),
        Field("issuetype", "Issue Type", required: true, type: "issuetype"),
        Field("project", "Project", required: true, type: "project"),
        Field("description", "Description"),
        Field("assignee", "Assignee", type: "user"),
        Field("labels", "Labels", type: "array"),
        Priority,
        Field("reporter", "Reporter", required: true, hasDefault: true, type: "user"));

    /// <summary>A screen of these fields, on one page.</summary>
    /// <param name="fields">The fields, as JSON.</param>
    /// <returns>The screen.</returns>
    public static string With(params string[] fields) =>
        $$"""{"startAt":0,"maxResults":50,"total":{{fields.Length}},"fields":[{{string.Join(',', fields)}}]}""";

    /// <summary>A field, as JSON.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="name">Its name.</param>
    /// <param name="required">Whether it must be given.</param>
    /// <param name="hasDefault">Whether Jira fills it in.</param>
    /// <param name="type">Its schema's type.</param>
    /// <returns>The field.</returns>
    public static string Field(string id, string name, bool required = false, bool hasDefault = false, string type = "string") =>
        $$$"""{"fieldId":"{{{id}}}","name":"{{{name}}}","required":{{{(required ? "true" : "false")}}},"hasDefaultValue":{{{(hasDefault ? "true" : "false")}}},"schema":{"type":"{{{type}}}"}}""";

    /// <summary>The Task screen without one of its fields.</summary>
    /// <param name="id">The field left out.</param>
    /// <returns>The screen.</returns>
    public static string Without(string id) => With(
        [.. new[]
        {
            Field("summary", "Summary", required: true),
            Field("issuetype", "Issue Type", required: true, type: "issuetype"),
            Field("project", "Project", required: true, type: "project"),
            Field("description", "Description"),
            Field("assignee", "Assignee", type: "user"),
            Field("labels", "Labels", type: "array"),
            Priority,
        }.Where(field => !field.Contains($"\"fieldId\":\"{id}\"", StringComparison.Ordinal))]);
}
