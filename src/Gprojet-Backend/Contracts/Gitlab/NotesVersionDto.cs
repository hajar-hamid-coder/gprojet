namespace Gprojet.Backend.Contracts.Gitlab;

/// <summary>Notes de version en Markdown et numéros des tickets fusionnés entre <paramref name="TagPrecedent"/> et <paramref name="Tag"/>.</summary>
public sealed record NotesVersionDto(string Tag, string TagPrecedent, string Markdown, IReadOnlyList<string> Tickets);
