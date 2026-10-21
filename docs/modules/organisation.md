# Module Organisation (P4)

## Objet

Le module Organisation tient le référentiel de l'organigramme de l'État : entités organisationnelles (Direction → Division → Service), agents et leurs rattachements, compétences, délégations de responsabilité, absences et jours fériés. Il calcule le **périmètre** de chaque utilisateur, qui conditionne ce qu'il voit et ce qu'il peut modifier dans toute la plateforme. Les règles retenues sont tracées dans `backlog/HYPOTHESES.md` (H-038 à H-067) ; elles sont à valider par l'utilisateur.

## Rôles et droits

**Rôles déduits, jamais saisis.** Le rôle hiérarchique vient de l'entité dont l'agent est responsable (`responsable_id`) :

| Entité dirigée | Rôle (claim) | Politique |
|---|---|---|
| Direction | `DIRECTEUR` | `EstDirecteur`, `PortefeuilleDirection` |
| Division | `CHEF_DIVISION` | `EstChefDivision` |
| Service | `CHEF_SERVICE` | `EstChef` |
| Aucune | (agent simple) | aucune politique de chef |

Un agent ne dirige qu'une entité au plus (H-047). La politique **`Administration`** regroupe `DIRECTEUR` et `RESPONSABLE_ENTITE` ; c'est elle qui protège les écritures de référentiel.

**Périmètre (`ltree`).** Le périmètre d'un utilisateur est le sous-arbre de l'entité qu'il dirige, auquel s'ajoutent les sous-arbres des entités reçues par délégation active à la date du jour (`PerimetreService`, colonne `chemin` des entités). Toute lecture ou écriture sur les agents, entités, absences passe par ce périmètre :

- lecture hors périmètre : **404** (l'existence de l'objet n'est pas révélée) ;
- écriture hors périmètre : **403** ;
- un agent sans entité dirigée voit une liste vide dans l'organigramme ; il voit sa propre fiche (H-044, endpoints agents).

**Délégations et droits d'intérim (H-038, H-055, H-056).**

- Le délégataire n'hérite **pas** du rôle hiérarchique du délégant : la délégation élargit seulement le périmètre visible. Les politiques `EstChef*`, `EstDirecteur` et `Administration` ne sont pas accordées par délégation.
- Une délégation porte trois droits d'action : `peut_creer_projet`, `peut_affecter`, `peut_valider`. Ils sont vérifiés par chaque cas d'usage via `IDroitsService.PeutAsync` : vrai si l'agent dirige l'entité ou un ancêtre, ou si une délégation active portant le droit couvre l'entité ou un ancêtre.
- Seul le responsable actuel de l'entité peut déléguer sa propre entité (403 sinon) ; il doit être actif et différent du délégataire. La date de fin ne peut pas être échue.
- Seul le délégant révoque (suppression logique) ; une délégation dont le délégant ne dirige plus l'entité ne donne plus aucun droit (H-039).

**Compétences.** La lecture du référentiel est ouverte à tout utilisateur authentifié ; l'affectation d'une compétence à un agent (niveau 1 à 5) relève de la politique `Administration`.

## Règles métier

**Organigramme (H-043 à H-048, H-060).**

- Niveaux : une direction n'a pas de parent ; une division est rattachée à une direction ; un service à une division. Le parent doit être actif. La règle est partagée avec le front (`RegleOrganigramme`, Contracts).
- Création : une direction ne peut pas être créée par l'API (403) ; la création d'une division ou d'un service exige un parent dans le périmètre (et la politique `Administration`).
- Déplacement : une entité ne peut pas être déplacée sous elle-même ou sous une descendante (400) ; le déplacement met à jour le chemin de tout le sous-arbre et des projets portés, la seule entité déplacée est tracée dans l'historique.
- Responsable : un agent actif rattaché à l'entité ou à une sous-entité, ne dirigeant aucune autre entité (sinon 400 ou 409). Une entité inactive n'a pas de responsable.
- Désactivation : refusée (409) s'il reste des sous-entités actives ou des agents actifs rattachés ; elle libère le responsable. Pas de réactivation. Les projets portés ne bloquent pas.

**Agents et mutation (H-049 à H-054).**

- Un agent est rattaché à une entité active. Le matricule et l'e-mail sont uniques (409).
- Un rattachement est ouvert par la création et par chaque mutation ; le rattachement précédent est clos la veille de la mutation, le nouveau ouvre le jour même (pas de date d'effet choisie).
- Mutation refusée (409) : agent inactif, agent déjà rattaché à cette entité (400), agent qui dirige une entité (il faut d'abord nommer un successeur), rattachement ouvert aujourd'hui (la mutation est possible dès le lendemain).
- Recherche : filtre par sous-arbre de l'entité (ltree), nom et prénom en « contient » (sans gestion des accents), matricule, compétence et niveau minimal, pagination.

**Compétences.** Un agent a au plus un niveau par compétence ; définir une compétence déjà présente met à jour son niveau. Retirer une compétence absente donne 404.

**Délégations (H-055).** Date de fin au moins égale à aujourd'hui, au moins un droit coché, cumuls de délégations permis (pas de contrainte d'exclusion) ; révocation par le délégant uniquement.

**Absences (H-057, H-058).**

- Types : `Conge`, `Maladie`, `Formation`, `Mission`, `Autre` (contrainte de la base, pas de table de référence), exposés en lecture seule.
- Un agent déclare et supprime les siennes ; un responsable le fait pour les agents de son périmètre (délégations incluses). Pas de modification, pas de workflow de validation : toutes les absences comptent dans le calcul des jours ouvrés.
- Chevauchement d'absences refusé (409). La demi-journée (`demi_journee`) n'est valable que sur une seule journée.
- Lecture : par défaut les absences de l'utilisateur sur l'année courante ; un agent hors périmètre donne 404.

**Jours fériés et jours ouvrés (H-059).**

- Dates concrètes (fêtes mobiles incluses), une seule entrée par date (409 sinon), sans demi-journée férié. Lecture pour tout utilisateur authentifié ; écriture réservée à la politique `Administration`.
- La semaine ouvrée est lue dans le paramètre `temps.jours_ouvres` (jours ISO 1 à 7) ; à défaut, lundi à vendredi.
- Calcul des jours ouvrés (`CalendrierService.JoursOuvresAsync`) : un jour ouvré et non férié compte 1 ; un jour portant une demi-journée d'absence compte 0,5 ; un jour portant une autre absence compte 0 ; fin antérieure au début refusée (400). Ce calcul n'a pas d'endpoint HTTP.

## Endpoints

Toutes les routes exigent un utilisateur authentifié (`MapControllers().RequireAuthorization()`) ; la colonne « Autorisation » précise les exigences supplémentaires. Définition exacte : `/openapi/v1.json` (voir plus bas).

| Verbe | Route | Autorisation | Description |
|---|---|---|---|
| GET | `/api/organisation/entites` | Authentifié (périmètre) | Entités du périmètre de l'utilisateur, avec responsable et effectif |
| GET | `/api/organisation/entites/{id}` | Authentifié (périmètre) | Détail d'une entité ; hors périmètre : 404 |
| POST | `/api/organisation/entites` | Administration | Crée une division ou un service sous un parent du périmètre ; une direction n'est pas créable (403) |
| PUT | `/api/organisation/entites/{id}` | Administration | Modifie le libellé et le sigle (version attendue) ; entité hors périmètre : 403 |
| POST | `/api/organisation/entites/{id}/deplacer` | Administration | Déplace une entité et son sous-arbre sous un nouveau parent du périmètre |
| PUT | `/api/organisation/entites/{id}/responsable` | Administration | Nomme ou retire le responsable de l'entité |
| POST | `/api/organisation/entites/{id}/desactiver` | Administration | Désactive une entité sans sous-entité ni agent actif |
| GET | `/api/organisation/agents` | Authentifié (périmètre) | Recherche paginée d'agents du périmètre |
| GET | `/api/organisation/agents/{id}` | Authentifié (périmètre + sa propre fiche) | Fiche d'un agent ; hors périmètre : 404 |
| GET | `/api/organisation/agents/{id}/rattachements` | Authentifié (périmètre + sa propre fiche) | Historique des rattachements de l'agent |
| POST | `/api/organisation/agents` | Administration | Crée un agent dans une entité du périmètre (ouvre son premier rattachement) |
| PUT | `/api/organisation/agents/{id}` | Administration | Modifie identité, contact, fonction et capacité (version attendue) |
| POST | `/api/organisation/agents/{id}/muter` | Administration | Mute l'agent vers une autre entité du périmètre (clôture et ouverture de rattachement) |
| PUT | `/api/organisation/agents/{id}/competences/{competenceId}` | Administration | Affecte une compétence (niveau 1 à 5) ou met à jour son niveau |
| DELETE | `/api/organisation/agents/{id}/competences/{competenceId}` | Administration | Retire une compétence de l'agent |
| GET | `/api/organisation/competences` | Authentifié | Référentiel des compétences |
| GET | `/api/organisation/delegations` | Authentifié | Délégations données ou reçues par l'utilisateur |
| POST | `/api/organisation/delegations` | Authentifié (responsable de l'entité, sinon 403) | Délègue la responsabilité d'une entité active à un agent |
| DELETE | `/api/organisation/delegations/{id}` | Authentifié (délégant uniquement, sinon 403) | Révoque une délégation (suppression logique) |
| GET | `/api/organisation/absences/types` | Authentifié | Types d'absence (lecture seule) |
| GET | `/api/organisation/absences` | Authentifié (périmètre pour un autre agent) | Absences d'un agent (défaut : soi-même) pour une année |
| POST | `/api/organisation/absences` | Authentifié (soi-même ou périmètre, sinon 403) | Déclare une absence ; chevauchement : 409 |
| DELETE | `/api/organisation/absences/{id}` | Authentifié (soi-même ou périmètre, sinon 403) | Supprime une absence |
| GET | `/api/organisation/jours-feries` | Authentifié | Jours fériés, filtrables par année |
| POST | `/api/organisation/jours-feries` | Administration | Définit un jour férié (date unique : 409 si déjà défini) |
| DELETE | `/api/organisation/jours-feries/{id}` | Administration | Supprime un jour férié |

**Documentation interactive.** En environnement `Development` uniquement (`Program.cs`) : Scalar sur `/scalar`. Le document OpenAPI brut est servi sur `/openapi/v1.json` dans tous les environnements, sans authentification.

## Écrans

Tous les écrans sont sous le layout principal ; la section « Travail » du menu donne accès à l'organigramme, aux agents, aux absences et aux jours fériés. Le menu « Délégations » n'apparaît que pour les rôles `RESPONSABLE_ENTITE` et `DELEGATAIRE`. Toute donnée affichée est limitée au périmètre de l'utilisateur côté serveur.

| Route | Page | Contenu | Qui voit quoi |
|---|---|---|---|
| `/organisation` | Organigramme | Arbre des entités du périmètre, fiche de l'entité sélectionnée, actions (créer une sous-entité, déplacer, nommer le responsable, désactiver). Les projets portés affichent un état vide « Disponible avec le module Projets » (H-061). | Tout utilisateur authentifié voit son périmètre ; les actions d'écriture suivent la politique `Administration` et le niveau de l'entité : pas de désactivation ni de déplacement pour une direction, pas de sous-entité ajoutée à un service (H-062). Candidats au poste de responsable : agents actifs de l'entité et de ses sous-entités, 200 au plus (H-063). |
| `/organisation/agents` | Liste des agents | Recherche par nom, matricule, entité (sous-arbre), compétence et niveau minimal ; tableau paginé. Filtres lus dans l'URL à l'ouverture (H-065). | Périmètre de l'utilisateur. |
| `/organisation/agents/{id}` | Fiche agent | Identité, rattachements, absences de l'année, projets (état vide), mutation. | Périmètre de l'utilisateur et sa propre fiche ; la mutation n'apparaît que pour un agent actif et une politique `Administration`. |
| `/organisation/absences` | Absences | Absences de l'année sélectionnée, déclaration, suppression avec confirmation. | Sélecteur d'agent pour les responsables directs (agents des entités dont ils sont responsables) ; un délégataire n'a pas de sélecteur. Années proposées : N-1 à N+1 (H-067). |
| `/organisation/jours-feries` | Jours fériés | Liste de l'année, ajout, suppression avec confirmation. | Ajout et suppression pour la politique `Administration` ; lecture pour tous. Années proposées : N-1 à N+2 (H-067). |
| `/organisation/delegations` | Délégations | Délégations données (création si l'utilisateur dirige au moins une entité, révocation avec confirmation) et délégations reçues. | Accès au lien de menu pour `RESPONSABLE_ENTITE` et `DELEGATAIRE`. Le bouton de création n'apparaît que pour la politique `Administration` et s'il existe une entité dirigée. |
| Bandeau « Délégation en cours » | Composant `BandeauDelegation` (layout principal) | Liste des délégations actives reçues, avec le délégant, l'entité et la date de fin. | Affiché seulement si le claim `DELEGATAIRE` est présent (posé au login) ; les dates sont filtrées côté front, le serveur reste l'autorité (H-066). |

## Hypothèses en vigueur

Toutes sont **ouvertes et non bloquantes** dans `backlog/HYPOTHESES.md` ; elles attendent la validation de l'utilisateur.

- H-038 : le délégataire n'hérite pas du rôle hiérarchique du délégant.
- H-039 : une délégation dont le délégant ne dirige plus l'entité ne donne plus de droit.
- H-040 : un agent voit un projet uniquement s'il en est membre à la date du jour (module Projets).
- H-041 : qui voit une saisie de temps (module Temps).
- H-042 : le chargeur d'identité de développement dépend du périmètre (remplacé par Keycloak en P18).
- H-043 : écriture de l'organigramme : politique `Administration` et entités dans le périmètre.
- H-044 : lecture de l'organigramme : tout authentifié, limitée au périmètre.
- H-045 : pas de création de direction par l'API.
- H-046 : règles de désactivation d'une entité (pas de réactivation).
- H-047 : responsable : agent actif rattaché au sous-arbre, ne dirigeant qu'une entité.
- H-048 : seule l'entité déplacée est tracée dans l'historique.
- H-049 : pas de date d'effet choisie pour une mutation.
- H-050 : mutation refusée le jour même d'une ouverture de rattachement.
- H-051 : un responsable ne peut pas être muté tant qu'il dirige.
- H-052 : mutation d'un agent sans rattachement ouvert (donnée incohérente) : le nouveau rattachement est simplement ouvert.
- H-053 : recherche d'agents par sous-arbre, sans gestion des accents.
- H-054 : codes d'erreur sur les références du corps de requête (400, 403, 404, 409).
- H-055 : qui peut déléguer, quoi, et qui révoque.
- H-056 : vérification des droits d'intérim via `IDroitsService.PeutAsync`.
- H-057 : types d'absence (CHECK de la base) et demi-journée.
- H-058 : règles de gestion des absences (pas de validation).
- H-059 : jours fériés et semaine ouvrée.
- H-060 : partage de la règle niveau/parent entre front et service.
- H-061 : projets portés par une entité affichés comme état vide avant P5.
- H-062 : actions proposées selon le niveau dans l'organigramme.
- H-063 : candidats au poste de responsable, 200 au plus, sans recherche.
- H-064 : message affiché sur 400/409 (detail ProblemDetails, non traduit).
- H-065 : filtres de la liste des agents rejoués depuis l'URL.
- H-066 : affichage du bandeau de délégation.
- H-067 : choix de l'agent dans les absences et délégations ; années proposées.

## Vérification

Le test `tests/Gprojet-Backend.Tests/Documentation/DocumentationOrganisationTests.cs` relit `/openapi/v1.json`, extrait les opérations `/api/organisation/*` et vérifie que le tableau des endpoints ci-dessus contient exactement ces paires (verbe, chemin) : ni endpoint manquant, ni ligne sans endpoint.
