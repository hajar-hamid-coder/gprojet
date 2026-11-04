using System.Diagnostics;
using Gprojet.Backend.Common;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Régénération incrémentale d'un dossier cible à partir des fichiers d'une génération réussie. Le plan est recalculé à chaque appel (jamais celui
/// d'une prévisualisation antérieure). L'application n'écrit que les fichiers <see cref="StatutRegeneration.Nouveau"/>,
/// <see cref="StatutRegeneration.ModifieParGenerateur"/> et les <see cref="StatutRegeneration.Conflit"/> dont le chemin est confirmé, ne supprime que
/// les <see cref="StatutRegeneration.SupprimeDuModele"/> confirmés, revérifie l'empreinte du disque juste avant chaque écriture (sinon refus), puis
/// réécrit le manifeste : un conflit non confirmé garde l'empreinte précédente et reste donc un conflit à la génération suivante.
/// </summary>
public static class Regenerateur
{
    /// <summary>Taille maximale d'un fichier relu pour un diff.</summary>
    public const int TailleMaxLecture = 2 * 1024 * 1024;

    /// <summary>Volume total des diffs d'une prévisualisation ; au-delà, les diffs suivants sont omis.</summary>
    public const int TailleMaxDiffs = 4 * 1024 * 1024;

    public const string DiffOmis = "(diff omis : prévisualisation trop volumineuse)\n";
    public const string FichierIllisible = "(fichier trop volumineux ou illisible : diff non calculé)\n";

    public static PlanRegeneration Planifier(IReadOnlyList<FichierGenere> fichiers, IDossierCible dossier)
    {
        ArgumentNullException.ThrowIfNull(dossier);
        return PlanRegeneration.Calculer(fichiers, ManifesteGeneration.Lire(dossier.LireManifeste()), dossier.Inventorier());
    }

    public static PrevisualisationRegeneration Previsualiser(IReadOnlyList<FichierGenere> fichiers, IDossierCible dossier)
    {
        var chrono = Stopwatch.StartNew();
        var plan = Planifier(fichiers, dossier);
        var volume = 0;
        var elements = new List<ElementPlan>(plan.Elements.Count);
        foreach (var e in plan.Elements)
        {
            var diff = e.Statut switch
            {
                StatutRegeneration.Nouveau => DiffUnifie.Calculer(e.Chemin, null, e.Fichier!.Contenu),
                StatutRegeneration.ModifieParGenerateur or StatutRegeneration.Conflit => Comparer(dossier, e.Chemin, e.Fichier!.Contenu),
                StatutRegeneration.SupprimeDuModele => Comparer(dossier, e.Chemin, null),
                _ => null,
            };
            if (diff is not null && (volume += diff.Length) > TailleMaxDiffs)
            {
                diff = DiffOmis;
            }

            elements.Add(e with { Diff = diff });
        }

        return new PrevisualisationRegeneration(elements, Rapport(plan, [], [], [], chrono));
    }

    public static RapportRegeneration Appliquer(IReadOnlyList<FichierGenere> fichiers, IDossierCible dossier, IReadOnlySet<string> confirmes)
    {
        ArgumentNullException.ThrowIfNull(confirmes);
        var chrono = Stopwatch.StartNew();
        var plan = Planifier(fichiers, dossier);
        var manifeste = new Dictionary<string, string>(StringComparer.Ordinal);
        var (ecrits, supprimes, refus) = (new List<string>(), new List<string>(), new List<string>());

        void Conserver(ElementPlan e)
        {
            if (e.EmpreinteManifeste is { } precedente)
            {
                manifeste[e.Chemin] = precedente;
            }
        }

        // Le disque doit être celui qu'a vu le plan : sinon, rien n'est touché et le fichier est signalé.
        bool Executer(ElementPlan e, Action action)
        {
            try
            {
                if (dossier.Empreinte(e.Chemin) != e.EmpreinteDisque)
                {
                    refus.Add($"{e.Chemin} : modifié sur le disque depuis la planification");
                    return false;
                }

                action();
                return true;
            }
            catch (InvalidOperationException ex)
            {
                refus.Add($"{e.Chemin} : {ex.Message}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                refus.Add($"{e.Chemin} : écriture impossible ({ex.GetType().Name})"); // le message système contiendrait le chemin absolu
            }

            return false;
        }

        foreach (var e in plan.Elements)
        {
            switch (e.Statut)
            {
                case StatutRegeneration.Inchange:
                    manifeste[e.Chemin] = e.EmpreinteDisque!;
                    break;
                case StatutRegeneration.Nouveau or StatutRegeneration.ModifieParGenerateur:
                case StatutRegeneration.Conflit when confirmes.Contains(e.Chemin):
                    var f = e.Fichier!;
                    if (Executer(e, () => dossier.Ecrire(f.Chemin, f.EnOctets())))
                    {
                        ecrits.Add(e.Chemin);
                        if (!f.GenereUneSeuleFois)
                        {
                            manifeste[e.Chemin] = f.Empreinte();
                        }
                    }
                    else
                    {
                        Conserver(e);
                    }

                    break;
                case StatutRegeneration.SupprimeDuModele when confirmes.Contains(e.Chemin):
                    if (Executer(e, () => dossier.Supprimer(e.Chemin)))
                    {
                        supprimes.Add(e.Chemin);
                    }
                    else
                    {
                        Conserver(e);
                    }

                    break;
                case StatutRegeneration.Conflit or StatutRegeneration.SupprimeDuModele:
                    Conserver(e);
                    break;
            }
        }

        dossier.EcrireManifeste(ManifesteGeneration.Ecrire(manifeste));
        return Rapport(plan, ecrits, supprimes, refus, chrono, confirmes);
    }

    private static string Comparer(IDossierCible dossier, string chemin, string? apres) =>
        dossier.LireTexte(chemin, TailleMaxLecture) is { } avant ? DiffUnifie.Calculer(chemin, avant, apres) : FichierIllisible;

    private static RapportRegeneration Rapport(
        PlanRegeneration plan, List<string> ecrits, List<string> supprimes, List<string> refus, Stopwatch chrono, IReadOnlySet<string>? confirmes = null)
    {
        IReadOnlyList<string> EnAttente(StatutRegeneration statut) =>
            [.. plan.Elements.Where(e => e.Statut == statut && confirmes?.Contains(e.Chemin) != true).Select(e => e.Chemin)];

        return new RapportRegeneration(
            Enum.GetValues<StatutRegeneration>().ToDictionary(s => s, plan.Compter),
            ecrits, supprimes, EnAttente(StatutRegeneration.Conflit), EnAttente(StatutRegeneration.SupprimeDuModele), refus, [], chrono.ElapsedMilliseconds);
    }
}
