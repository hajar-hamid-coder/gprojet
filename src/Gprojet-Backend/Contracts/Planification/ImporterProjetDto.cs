namespace Gprojet.Backend.Contracts.Planification;

/// <summary>
/// Import dans <see cref="PhaseId"/> (tâches ; les tickets vont sous leur tâche parente). <see cref="ContenuBase64"/> : fichier encodé.
/// <see cref="Colonnes"/> : champ cible (titre, description, statut, type, priorite, parent, cle, estimation, echeance) → nom de colonne du fichier
/// (CSV, Excel, Jira CSV, Redmine) ; sans entrée, des noms usuels sont reconnus. <see cref="Statuts"/> : statut source → code de statut du workflow
/// (ou catégorie A_FAIRE, EN_COURS, TERMINE) ; sans entrée, déduit du nom. <see cref="TypesTickets"/> : types sources importés comme tickets
/// (défaut : bug, incident, sous-tâche, question…) ; les autres deviennent des tâches.
/// </summary>
public sealed record ImporterProjetDto(
    FormatImport Format,
    string NomFichier,
    string ContenuBase64,
    Guid PhaseId,
    IReadOnlyDictionary<string, string>? Colonnes = null,
    IReadOnlyDictionary<string, string>? Statuts = null,
    IReadOnlyList<string>? TypesTickets = null);
