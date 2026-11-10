using Gprojet.Backend.Entities.Cadrage;

namespace Gprojet.Backend.Services.Cadrage;

/// <summary>Idée et son rang / score ; nuls si les critères de la méthode ne sont pas tous saisis.</summary>
public sealed record IdeeClassee(Idee Idee, int? Rang, decimal? Score);
