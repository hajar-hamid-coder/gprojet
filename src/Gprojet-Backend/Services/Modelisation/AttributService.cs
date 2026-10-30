using System.Text.RegularExpressions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Modelisation;

public sealed class AttributService(IModeleRepository modeles, ISuiviProjetService suivi) : IAttributService
{
    public async Task CreerAsync(ContexteEcriture c, Entite? entite, Association? association, Attribut saisie, CancellationToken ct = default)
    {
        saisie.EntiteId = entite?.Id;
        saisie.AssociationId = association?.Id;
        await ControlerAsync(c, saisie, null, ct);
        modeles.Ajouter(saisie);
    }

    public Task ModifierAsync(ContexteEcriture c, Attribut attribut, CancellationToken ct = default) => ControlerAsync(c, attribut, attribut.Id, ct);

    public async Task SupprimerAsync(ContexteEcriture c, Entite? entite, Attribut attribut, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        foreach (var ligne in attribut.IndexAttributs.ToList())
        {
            modeles.Supprimer(ligne);
        }

        if (entite is not null && entite.AttributLibelleId == attribut.Id)
        {
            entite.AttributLibelleId = null;
        }

        modeles.Supprimer(attribut);
    }

    private async Task ControlerAsync(ContexteEcriture c, Attribut a, Guid? exclureId, CancellationToken ct)
    {
        await suivi.ExigerEcritureAsync(c, ct);
        if ((a.EntiteId is null) == (a.AssociationId is null))
        {
            throw new RegleMetierException("Un attribut appartient à une entité ou à une association, jamais aux deux ni à aucune.");
        }

        RegleNommage.ExigerNomTechnique(a.NomTechnique, "Le nom technique");
        ControlerTypes(a);
        if (a.EnumerationId is { } enumerationId && await modeles.ObtenirEnumerationAsync(c.ModeleRequis.Id, enumerationId, ct) is null)
        {
            throw new RegleMetierException("L'énumération n'appartient pas à ce modèle.");
        }

        if (a.RegexValidation is not null)
        {
            ControlerRegex(a.RegexValidation);
        }

        if (await modeles.AttributNomExisteAsync(a.EntiteId, a.AssociationId, a.NomTechnique, exclureId, ct))
        {
            throw new ConflitException("Un attribut de ce propriétaire porte déjà ce nom technique.");
        }
    }

    private static void ControlerTypes(Attribut a)
    {
        if (a.Longueur is not null && (a.TypeLogique != TypeLogique.Texte || a.Longueur <= 0))
        {
            throw new RegleMetierException("La longueur est un entier positif réservé au type TEXTE.");
        }

        if (a.TypeLogique == TypeLogique.Decimal)
        {
            if (a.PrecisionNum is not (>= 1 and <= 38))
            {
                throw new RegleMetierException("Un attribut DECIMAL exige une précision entre 1 et 38.");
            }

            if (a.Echelle is < 0 || a.Echelle > a.PrecisionNum)
            {
                throw new RegleMetierException("L'échelle doit être comprise entre 0 et la précision.");
            }
        }
        else if (a.PrecisionNum is not null || a.Echelle is not null)
        {
            throw new RegleMetierException("La précision et l'échelle sont réservées au type DECIMAL.");
        }

        if ((a.TypeLogique == TypeLogique.Enum) != (a.EnumerationId is not null))
        {
            throw new RegleMetierException("Une énumération est exigée si et seulement si le type est ENUM.");
        }
    }

    private static void ControlerRegex(string motif)
    {
        try
        {
            _ = new Regex(motif, RegexOptions.None, TimeSpan.FromSeconds(1));
        }
        catch (ArgumentException)
        {
            throw new RegleMetierException("L'expression régulière de validation est invalide.");
        }
    }
}
