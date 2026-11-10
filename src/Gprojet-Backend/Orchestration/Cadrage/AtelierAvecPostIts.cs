using Gprojet.Backend.Entities.Cadrage;

namespace Gprojet.Backend.Orchestration.Cadrage;

/// <summary>Session d'atelier et ses post-its (entrée de la note de cadrage).</summary>
public sealed record AtelierAvecPostIts(SessionAtelier Session, IReadOnlyList<PostIt> PostIts);
