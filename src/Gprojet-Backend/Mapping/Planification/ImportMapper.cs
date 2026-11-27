using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Services.Planification.Importation;

namespace Gprojet.Backend.Mapping.Planification;

public static class ImportMapper
{
    public static RapportImportDto VersDto(PlanImport plan, bool simulation, int lues) => new(
        simulation, lues, plan.Taches, plan.Tickets, plan.Rejetees,
        [.. plan.Statuts.Select(s => new CorrespondanceStatutDto(s.Source, s.Nature.ToString().ToUpperInvariant(), s.Cible, s.Origine))],
        [.. plan.Elements.Select(e => new ElementImporteDto(e.Ligne, e.CleSource, e.Titre, e.Nature.ToString().ToUpperInvariant(), e.Statut, e.Erreur))],
        plan.Avertissements);
}
