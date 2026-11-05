namespace Gprojet.Backend.Services.Gitlab;

public sealed record ReleasePubliee(string Tag, string? Milestone, string Url, NotesVersion Notes);
