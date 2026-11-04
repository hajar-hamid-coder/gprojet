namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Plan de régénération d'un dossier cible, calculé sans aucune entrée-sortie : un élément par chemin (tri ordinal) parmi les fichiers générés,
/// ceux du manifeste précédent et ceux du disque. Règles, par fichier généré :
/// <list type="bullet">
/// <item>absent du disque : <see cref="StatutRegeneration.Nouveau"/> ;</item>
/// <item>généré une seule fois et présent : <see cref="StatutRegeneration.IgnoreUneSeuleFois"/> ;</item>
/// <item>disque = contenu généré : <see cref="StatutRegeneration.Inchange"/> ;</item>
/// <item>disque = empreinte du manifeste (non retouché) : <see cref="StatutRegeneration.ModifieParGenerateur"/> ;</item>
/// <item>sinon (retouché à la main, ou présent sans avoir été écrit par le générateur) : <see cref="StatutRegeneration.Conflit"/>.</item>
/// </list>
/// Un chemin du manifeste encore sur le disque mais plus généré est <see cref="StatutRegeneration.SupprimeDuModele"/> ; tout autre fichier du disque est
/// <see cref="StatutRegeneration.Manuel"/>. Un chemin généré invalide ou réservé (<c>.git</c>, <c>.generation</c>) ou en double rejette tout le plan.
/// </summary>
public sealed record PlanRegeneration(IReadOnlyList<ElementPlan> Elements)
{
    public static PlanRegeneration Calculer(
        IEnumerable<FichierGenere> fichiers,
        IReadOnlyDictionary<string, string> manifeste,
        IReadOnlyDictionary<string, string> disque)
    {
        ArgumentNullException.ThrowIfNull(fichiers);
        ArgumentNullException.ThrowIfNull(manifeste);
        ArgumentNullException.ThrowIfNull(disque);
        var elements = new SortedDictionary<string, ElementPlan>(StringComparer.Ordinal);
        foreach (var f in fichiers)
        {
            if ((ControleCheminSortie.Refus(f.Chemin) ?? MotifReserve(f.Chemin)) is { } motif)
            {
                throw new ArgumentException($"Chemin généré refusé « {f.Chemin} » : {motif}.", nameof(fichiers));
            }

            if (elements.ContainsKey(f.Chemin))
            {
                throw new ArgumentException($"Chemin généré en double « {f.Chemin} ».", nameof(fichiers));
            }

            var surDisque = disque.GetValueOrDefault(f.Chemin);
            var ecrit = manifeste.GetValueOrDefault(f.Chemin);
            var statut = surDisque is null ? StatutRegeneration.Nouveau
                : f.GenereUneSeuleFois ? StatutRegeneration.IgnoreUneSeuleFois
                : surDisque == f.Empreinte() ? StatutRegeneration.Inchange
                : surDisque == ecrit ? StatutRegeneration.ModifieParGenerateur
                : StatutRegeneration.Conflit;
            elements[f.Chemin] = new ElementPlan(f.Chemin, statut, f, surDisque, ecrit);
        }

        foreach (var (chemin, ecrit) in manifeste)
        {
            if (!elements.ContainsKey(chemin) && disque.TryGetValue(chemin, out var surDisque))
            {
                elements[chemin] = new ElementPlan(chemin, StatutRegeneration.SupprimeDuModele, null, surDisque, ecrit);
            }
        }

        foreach (var (chemin, surDisque) in disque)
        {
            elements.TryAdd(chemin, new ElementPlan(chemin, StatutRegeneration.Manuel, null, surDisque, null));
        }

        return new PlanRegeneration([.. elements.Values]);
    }

    public int Compter(StatutRegeneration statut) => Elements.Count(e => e.Statut == statut);

    /// <summary><c>.git</c> (à tout niveau) et <c>.generation</c> (manifeste) ne reçoivent jamais de fichier généré.</summary>
    internal static string? MotifReserve(string chemin)
    {
        var segments = chemin.Split('/');
        return segments[0].Equals(".generation", StringComparison.OrdinalIgnoreCase) || segments.Any(s => s.Equals(".git", StringComparison.OrdinalIgnoreCase))
            ? "dossier réservé (.git, .generation)"
            : null;
    }
}
