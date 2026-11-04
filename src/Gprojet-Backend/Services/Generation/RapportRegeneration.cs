namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Rapport d'une prévisualisation ou d'une application (persisté en JSON dans <c>execution_generation.rapport</c>) : nombre de fichiers par statut,
/// chemins écrits et supprimés, conflits non écrasés et suppressions encore proposées (à confirmer), refus d'écriture (fichier changé depuis
/// la planification, chemin refusé, erreur disque) et erreurs de génération. Chemins relatifs au dossier cible seulement ; aucune date.
/// </summary>
public sealed record RapportRegeneration(
    IReadOnlyDictionary<StatutRegeneration, int> Compteurs,
    IReadOnlyList<string> Ecrits,
    IReadOnlyList<string> Supprimes,
    IReadOnlyList<string> Conflits,
    IReadOnlyList<string> SuppressionsProposees,
    IReadOnlyList<string> Refus,
    IReadOnlyList<ErreurGeneration> Erreurs,
    long DureeMs)
{
    public bool EstReussi => Erreurs.Count == 0 && Refus.Count == 0;

    /// <summary>Génération en erreur : rien n'est planifié ni écrit.</summary>
    public static RapportRegeneration Echec(IReadOnlyList<ErreurGeneration> erreurs, long dureeMs) =>
        new(Enum.GetValues<StatutRegeneration>().ToDictionary(s => s, _ => 0), [], [], [], [], [], erreurs, dureeMs);
}
