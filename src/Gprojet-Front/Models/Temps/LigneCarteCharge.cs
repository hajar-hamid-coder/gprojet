using Gprojet.Backend.Contracts.Temps;

namespace Gprojet.Front.Models.Temps;

/// <summary>Une ligne de la carte de chaleur : un agent et sa charge par semaine (clé = lundi).</summary>
public sealed record LigneCarteCharge(Guid Id, string Libelle, IReadOnlyDictionary<DateOnly, LignePlanChargeDto> Cellules);
