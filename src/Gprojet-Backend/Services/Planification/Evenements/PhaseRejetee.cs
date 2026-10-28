using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Planification.Evenements;

/// <summary>Un niveau a rejeté la phase, avec un motif : elle revient EN_COURS et une nouvelle soumission ouvrira le tour suivant.</summary>
public sealed record PhaseRejetee(Guid ProjetId, Guid PhaseId, short Tour, short OrdreNiveau, Guid ActeurId, string Motif) : IEvenementDomaine;
