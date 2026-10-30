using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Repositories.Audit;

namespace Gprojet.Backend.Mapping.Commun;

public static class HistoriqueMapper
{
    public static HistoriqueDto VersDto(IHistoriqueRepository.Lu l) => new(
        l.Ligne.Id, l.Ligne.Action.ToString(), l.Ligne.Champ, l.Ligne.AncienneValeur, l.Ligne.NouvelleValeur, l.AgentLibelle, l.Ligne.DateAction);

    public static VerificationChaineDto VersDto(ResultatVerificationChaine r) => new(
        r.Rupture is null, r.LignesVerifiees,
        r.Rupture is { } x ? new RuptureChaineDto(x.LigneId, x.Position, x.EmpreinteAttendue, x.EmpreinteTrouvee) : null);
}
