namespace Gprojet.Backend.Services.Planification.Importation;

public sealed record ResultatLecture(IReadOnlyList<ElementSource> Elements, IReadOnlyList<string> Avertissements);
