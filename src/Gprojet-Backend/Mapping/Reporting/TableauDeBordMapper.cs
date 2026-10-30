using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Contracts.Reporting;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Services.Temps;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Reporting;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class TableauDeBordMapper
{
    public static TableauDeBordDirecteurDto VersDto(TableauDeBordDirecteur t) => new(
        t.Date,
        t.Synthese.Total,
        t.Synthese.ParStatut.ToDictionary(x => VersDto(x.Key), x => x.Value),
        t.Synthese.ParMeteo.ToDictionary(x => VersDto(x.Key), x => x.Value),
        [.. t.Divisions.Select(d => Division(d, t.HeuresParJour))],
        [.. t.NonAffectes.Select(VersDto)],
        [.. t.Retards.Select(p => Retard(p, t.Date))],
        [.. t.Validations.Select(VersDto)],
        [.. t.Jalons.Select(VersDto)],
        [.. t.Risques.Select(VersDto)],
        [.. (t.Fil ?? []).Select(f => new ElementFilArianeDto(f.EntiteId, f.Libelle))]);

    public static TableauDeBordServiceDto VersDto(TableauDeBordService t) => new(
        t.Date,
        [.. t.Projets.Where(p => p.EstActif).Select(p => Retard(p, t.Date))],
        [.. t.Equipes.Select(VersDto)],
        [.. t.Charges.Select(c => new ChargeAgentDto(c.AgentId, c.AgentNom, c.NbTaches,
            CalculCharge.Jours(c.ResteH, t.HeuresParJour), CalculCharge.Jours(c.CapaciteHebdoH, t.HeuresParJour)))],
        [.. t.Feuilles.Select(VersDto)],
        [.. t.Taches.Select(VersDto)],
        [.. t.Tickets.Select(VersDto)]);

    public static TableauDeBordAgentDto VersDto(TableauDeBordAgent t) => new(
        t.Date,
        new TempsSemaineDto(t.Temps.Debut, CalculCharge.Jours(t.Temps.SaisiH, t.HeuresParJour), CalculCharge.Jours(t.Temps.CapaciteHebdoH, t.HeuresParJour)),
        [.. t.Taches.Select(x => new MaTacheDto(x.TacheId, x.ProjetId, x.ProjetCode, x.CodeWbs, x.Titre, VersDto(x.Priorite), x.AvancementPct,
            CalculCharge.Jours(x.ResteH, t.HeuresParJour), x.DateFinPrevue))],
        [.. t.Tickets.Select(VersDto)],
        [.. t.Echeances.Select(VersDto)]);

    // Heures -> jours-homme et arrondi : mêmes règles que la synthèse de charge (H-120).
    private static ComparatifDivisionDto Division(ComparatifEntite d, decimal heuresParJour) => new(
        d.EntiteId, d.Libelle, d.NbProjets, d.NbEnRetard, d.AvancementMoyenPct,
        CalculCharge.Jours(d.EstimeH, heuresParJour), CalculCharge.Jours(d.ConsommeH, heuresParJour),
        CalculCharge.Jours(d.ResteH, heuresParJour), CalculCharge.Jours(d.EcartH, heuresParJour));

    private static ProjetEnRetardDto Retard(ProjetReporting p, DateOnly jour) => new(
        p.Id, p.Code, p.Intitule, VersDto(p.Meteo), p.AvancementPct, p.DateFinPrevue, p.JoursDeRetard(jour), p.TachesEnRetard, p.EstEnDepassement);

    private static partial StatutDeProjet VersDto(StatutProjet statut);

    private static partial MeteoProjet VersDto(Meteo meteo);

    private static partial ProjetNonAffecteDto VersDto(AffectationEnAttente a);

    private static partial ValidationAttendueDto VersDto(ValidationEnAttente v);

    private static partial JalonProcheDto VersDto(JalonAEcheance j);

    private static partial RisqueCritiqueDto VersDto(RisqueCritique r);

    private static partial EquipeAConstituerDto VersDto(EquipeAConstituer e);

    private static partial FeuilleAValiderDto VersDto(FeuilleEnAttente f);

    private static partial TacheASurveillerDto VersDto(TacheASurveiller t);

    private static partial TicketEnRetardDto VersDto(TicketEnRetard t);

    private static partial PrioriteProjet VersDto(Priorite priorite);

    private static partial MonTicketDto VersDto(MonTicket t);

    private static partial EcheanceAgentDto VersDto(EcheanceAgent e);
}
