namespace Gprojet.Front.Models;

/// <summary>Commande de la palette : navigation (<paramref name="Href"/>) ou action (Href nul : affichage des raccourcis). Seules les pages ouvertes à tout agent y figurent.</summary>
public sealed record CommandePalette(string CleLibelle, string Icone, string? Href)
{
    public static readonly IReadOnlyList<CommandePalette> Catalogue =
    [
        new("NavAccueil", "fa-house", ""),
        new("NavTaches", "fa-list-check", "taches"),
        new("NavMaJournee", "fa-sun", "ma-journee"),
        new("NavProjets", "fa-diagram-project", "projets"),
        new("NavTemps", "fa-clock", "temps"),
        new("NavOrganigramme", "fa-sitemap", "organisation"),
        new("NavAgents", "fa-users", "organisation/agents"),
        new("NavAbsences", "fa-calendar-xmark", "organisation/absences"),
        new("NavReporting", "fa-chart-line", "reporting"),
        new("PalCmdRaccourcis", "fa-keyboard", null),
    ];
}
