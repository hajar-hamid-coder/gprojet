namespace Gprojet.Backend.Services.Gitlab;

public sealed record NotesVersion(string Tag, string TagPrecedent, string Markdown, IReadOnlyList<string> Tickets);
