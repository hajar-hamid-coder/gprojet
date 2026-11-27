using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Format du fichier à importer : Jira (export CSV ou JSON), Redmine (CSV), Trello (JSON), CSV générique, Excel (.xlsx).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FormatImport
{
    Jira,
    Redmine,
    Trello,
    Csv,
    Excel,
}
