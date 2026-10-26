using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Projets;

namespace Gprojet.Backend.Services.Projets;

public sealed class TypeProjetService(ITypeProjetRepository types) : ITypeProjetService
{
    public async Task<TypeProjet> CreerAsync(string code, string libelle, string? description, CancellationToken ct = default)
    {
        if (await types.CodeExisteAsync(code, ct))
        {
            throw new ConflitException("Ce code de type de projet est déjà utilisé.");
        }

        var type = new TypeProjet { Code = code, Libelle = libelle, Description = description };
        types.Ajouter(type);
        return type;
    }

    public async Task SupprimerAsync(TypeProjet type, CancellationToken ct = default)
    {
        if (await types.EstUtiliseAsync(type.Id, ct))
        {
            throw new ConflitException("Ce type est utilisé par au moins un projet : désactivez-le plutôt que de le supprimer.");
        }

        foreach (var modele in await types.ListerModelesAsync(type.Id, ct))
        {
            types.SupprimerModele(modele);
        }

        types.Supprimer(type);
    }

    public async Task<ModelePhase> AjouterModeleAsync(TypeProjet type, ModelePhase modele, CancellationToken ct = default)
    {
        var existants = await types.ListerModelesAsync(type.Id, ct);
        modele.TypeProjetId = type.Id;
        modele.Ordre = (short)(existants.Count == 0 ? 1 : existants[^1].Ordre + 1);
        types.AjouterModele(modele);
        return modele;
    }

    public async Task<IReadOnlyList<ModelePhase>> SupprimerModeleAsync(ModelePhase modele, CancellationToken ct = default)
    {
        types.SupprimerModele(modele);
        return [.. (await types.ListerModelesAsync(modele.TypeProjetId, ct)).Where(m => m.Id != modele.Id)];
    }

    public async Task<IReadOnlyList<ModelePhase>> OrdonnerAsync(Guid typeId, IReadOnlyList<Guid> ids, CancellationToken ct = default)
    {
        var existants = (await types.ListerModelesAsync(typeId, ct)).ToDictionary(m => m.Id);
        if (ids.Count != existants.Count || ids.Distinct().Count() != ids.Count || ids.Any(i => !existants.ContainsKey(i)))
        {
            throw new RequeteInvalideException("La liste doit contenir exactement les modèles du type, une seule fois chacun.");
        }

        return [.. ids.Select(i => existants[i])];
    }
}
