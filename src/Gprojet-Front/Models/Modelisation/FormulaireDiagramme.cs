using FluentValidation.Results;
using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Front.Models.Modelisation;

/// <summary>Saisie d'un nouveau diagramme (générateur ou documentaire) ; les noms de propriétés sont ceux de <see cref="SaisieDiagrammeDto"/>.</summary>
public sealed class FormulaireDiagramme
{
    private static readonly SaisieDiagrammeDtoValidator Validateur = new();

    public TypeDiagrammeDto Type { get; set; } = TypeDiagrammeDto.Mcd;

    public string Nom { get; set; } = "";

    public static bool EstDocumentaire(TypeDiagrammeDto type) => type is not (TypeDiagrammeDto.Mcd or TypeDiagrammeDto.Classes or TypeDiagrammeDto.Mld);

    /// <summary>Amorce Mermaid du type (le BPMN s'édite en texte : un flux Mermaid).</summary>
    public static string Amorce(TypeDiagrammeDto type) => type switch
    {
        TypeDiagrammeDto.Sequence => "sequenceDiagram\n    Acteur->>Systeme: Demande\n    Systeme-->>Acteur: Reponse",
        TypeDiagrammeDto.Etats => "stateDiagram-v2\n    [*] --> Brouillon\n    Brouillon --> Valide\n    Valide --> [*]",
        TypeDiagrammeDto.C4 => "C4Context\n    Person(agent, \"Agent\")\n    System(plateforme, \"Plateforme\")\n    Rel(agent, plateforme, \"Utilise\")",
        TypeDiagrammeDto.Bpmn => "flowchart LR\n    debut((Debut)) --> tache[Tache] --> fin((Fin))",
        _ => "flowchart TD\n    A[Debut] --> B[Fin]",
    };

    public SaisieDiagrammeDto VersDto() => EstDocumentaire(Type)
        ? new(Type, Nom.Trim(), SourceTexte: Amorce(Type), Langage: LangageDiagrammeDto.Mermaid)
        : new(Type, Nom.Trim());

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
