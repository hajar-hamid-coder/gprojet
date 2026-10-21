using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Repositories.Organisation;

namespace Gprojet.Backend.Services.Organisation;

public sealed class OrganigrammeService(IEntiteOrganisationnelleRepository entites, ICurrentUser utilisateur) : IOrganigrammeService
{
    public async Task<EntiteOrganisationnelle> CreerAsync(
        string code, string libelle, string? sigle, NiveauEntite niveau, EntiteOrganisationnelle? parent, CancellationToken ct = default)
    {
        VerifierParent(niveau, parent);
        if (await entites.CodeExisteAsync(code, ct))
        {
            throw new ConflitException($"Le code « {code} » est déjà utilisé.");
        }

        var entite = new EntiteOrganisationnelle { Code = code, Libelle = libelle, Sigle = sigle, Niveau = niveau, ParentId = parent?.Id, Actif = true };
        entite.Chemin = CheminSousParent(parent, entite.Id);
        entites.Ajouter(entite);
        return entite;
    }

    public void Modifier(EntiteOrganisationnelle entite, string libelle, string? sigle)
    {
        entite.Libelle = libelle;
        entite.Sigle = sigle;
    }

    public async Task DeplacerAsync(EntiteOrganisationnelle entite, EntiteOrganisationnelle nouveauParent, CancellationToken ct = default)
    {
        VerifierParent(entite.Niveau, nouveauParent);
        if (nouveauParent.Chemin == entite.Chemin || nouveauParent.Chemin.StartsWith(entite.Chemin + '.', StringComparison.Ordinal))
        {
            throw new RequeteInvalideException("Une entité ne peut pas être déplacée sous elle-même ou sous l'une de ses descendantes.");
        }

        var ancien = entite.Chemin;
        entite.ParentId = nouveauParent.Id;
        entite.Chemin = CheminSousParent(nouveauParent, entite.Id);
        await entites.DeplacerSousArbreAsync(entite.Id, ancien, entite.Chemin, utilisateur.Id, ct);
    }

    public async Task NommerResponsableAsync(EntiteOrganisationnelle entite, Guid? agentId, CancellationToken ct = default)
    {
        if (agentId is null)
        {
            entite.ResponsableId = null;
            return;
        }

        if (!entite.Actif)
        {
            throw new RequeteInvalideException("Une entité inactive n'a pas de responsable.");
        }

        // Contrôle métier avant le filet de l'index unique ux_entite_responsable.
        var dirigee = await entites.ObtenirDirigeeAsync(agentId.Value, ct);
        if (dirigee is not null && dirigee.Id != entite.Id)
        {
            throw new ConflitException($"L'agent dirige déjà l'entité « {dirigee.Code} » : un agent ne dirige qu'une entité.");
        }

        var agent = await entites.ObtenirAgentActifAsync(agentId.Value, ct)
                    ?? throw new RequeteInvalideException("Agent inconnu ou inactif.");
        if (agent.Entite.Chemin != entite.Chemin && !agent.Entite.Chemin.StartsWith(entite.Chemin + '.', StringComparison.Ordinal))
        {
            throw new RequeteInvalideException("Le responsable doit être rattaché à l'entité ou à l'une de ses sous-entités.");
        }

        entite.ResponsableId = agent.Id;
    }

    public async Task DesactiverAsync(EntiteOrganisationnelle entite, CancellationToken ct = default)
    {
        if (!entite.Actif)
        {
            return;
        }

        if (await entites.ASousEntiteActiveAsync(entite.Id, ct))
        {
            throw new ConflitException("L'entité a encore des sous-entités actives.");
        }

        if (await entites.AAgentActifAsync(entite.Id, ct))
        {
            throw new ConflitException("Des agents actifs sont encore rattachés à l'entité.");
        }

        entite.Actif = false;
        entite.ResponsableId = null; // sinon l'agent resterait « déjà responsable » (ux_entite_responsable) d'une entité éteinte
    }

    // Direction sans parent ; division sous une direction ; service sous une division ; parent actif.
    private static void VerifierParent(NiveauEntite niveau, EntiteOrganisationnelle? parent)
    {
        NiveauEntite? attendu = niveau switch
        {
            NiveauEntite.Direction => null,
            NiveauEntite.Division => NiveauEntite.Direction,
            NiveauEntite.Service => NiveauEntite.Division,
            _ => throw new ArgumentOutOfRangeException(nameof(niveau), niveau, null),
        };
        if (attendu is null)
        {
            if (parent is not null)
            {
                throw new RequeteInvalideException("Une direction n'a pas de parent.");
            }

            return;
        }

        if (parent is null || parent.Niveau != attendu)
        {
            throw new RequeteInvalideException($"Une entité de niveau {niveau} doit être rattachée à une entité de niveau {attendu}.");
        }

        if (!parent.Actif)
        {
            throw new RequeteInvalideException("Le parent est inactif.");
        }
    }

    // Chemin ltree : identifiants sans tirets séparés par des points (comme database/01-schema.sql).
    private static string CheminSousParent(EntiteOrganisationnelle? parent, Guid id) =>
        parent is null ? id.ToString("N") : $"{parent.Chemin}.{id:N}";
}
