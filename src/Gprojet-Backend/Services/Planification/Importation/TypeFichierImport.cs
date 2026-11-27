namespace Gprojet.Backend.Services.Planification.Importation;

/// <summary>Forme du fichier : table CSV (Jira, Redmine, générique ; un export Jira JSON est reconnu à son contenu), classeur Excel ou JSON Trello.</summary>
public enum TypeFichierImport
{
    Table,
    Excel,
    Trello,
}
