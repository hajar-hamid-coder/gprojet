# Module Planification (P6)

## Objet

Le module Planification porte le cycle de vie d'un projet une fois qu'il existe : phases (avec validation), tâches décomposées en WBS avec estimation PERT, dépendances entre tâches, ordonnancement par le chemin critique (CPM), tickets rattachés aux tâches, remontée de l'avancement et de la charge, baselines de comparaison, et les workflows qui régissent les statuts des tâches et des tickets.

Le code de référence se trouve dans `src/Gprojet-Backend` (services `Services/Planification`, contrôleurs `Web/Controllers/Planification`) et `src/Gprojet-Front` (pages et composants de planification). Les règles de décision sont tracées dans `backlog/HYPOTHESES.md` (H-088 à H-111) ; elles restent **à valider** par l'utilisateur.

## Ordonnancement

**Dépendances entre tâches.** Une dépendance relie un prédécesseur à un successeur, dans un même projet, avec un type et un délai en jours ouvrés (négatif accepté, c'est une avance). Les quatre types :

| Type | Sens | Effet dans le CPM |
|---|---|---|
| FD (fin → début) | le successeur commence après la fin du prédécesseur | début(S) ≥ fin(P) + délai |
| DD (début → début) | le successeur commence après le début du prédécesseur | début(S) ≥ début(P) + délai |
| FF (fin → fin) | le successeur finit après la fin du prédécesseur | fin(S) ≥ fin(P) + délai |
| DF (début → fin) | le successeur finit après le début du prédécesseur | fin(S) ≥ début(P) + délai |

Contrôles à la saisie (`OrdonnancementService`) :

- une tâche ne peut pas dépendre d'elle-même (400) ;
- deux tâches ne peuvent être liées qu'une fois dans un sens (409) ;
- **cycle interdit** : le graphe du projet est parcouru à chaque ajout ou modification, et le cycle est signalé avec les codes WBS (400, « cycle »).

**Mode d'ordonnancement (`projet.mode_ordonnancement`).** Il vaut `Bloquant` (défaut) ou `Souple`. Il ne concerne que le **contrôle de démarrage** d'une tâche :

- une tâche démarre si tous ses prédécesseurs FD et DD sont satisfaits : FD = prédécesseur **terminé**, DD = prédécesseur **démarré** (statut différent de A_FAIRE). Les liens FF et DF ne bloquent pas au démarrage ;
- en mode **Bloquant**, un prédécesseur non prêt refuse le démarrage (400, liste des prédécesseurs) ;
- en mode **Souple**, le démarrage est accepté à condition d'une **justification** (400 sinon). Chaque prédécesseur non prêt donne lieu à une dérogation enregistrée (auteur, date, justification), consultable par `GET taches/{id}/derogations`.

**Modes d'enchaînement.** L'enchaînement se fait par les quatre types de liens ci-dessus, avec délai. Le chemin critique est recalculé à partir de ces liens ; il n'existe pas d'autre mécanisme d'enchaînement.

**Démarrage et clôture.** « Démarrer » fait passer la tâche du statut initial (catégorie A_FAIRE) à un statut EN_COURS selon le workflow de la tâche (`POST taches/{id}/demarrage`). « Clôturer » exige que la tâche ne porte aucun ticket bloquant ouvert (409 avec la liste), passe au statut TERMINE du workflow et renseigne la date de fin réelle (`POST taches/{id}/cloture`).

**Limites connues (contrôle de démarrage et clôture).**

- Les liens FF et DF ne sont pas contrôlés à la clôture : `TerminerAsync` vérifie seulement les tickets bloquants. H-098 prévoyait ce contrôle à la clôture, à compléter.
- Le mode du projet est lu mais n'est pas modifiable par un endpoint de la fiche projet (H-098).

## CPM

Le moteur `MoteurCpm` est un composant pur, sans base et sans date : il travaille sur des **index de jours ouvrés**. Les dates réelles sont reconvertis par `CalendrierOuvre`.

**Durée d'une activité.** `durée = charge estimée (h) / heures par jour` (paramètre `temps`), en jours ouvrés, fractions possibles (demi-journées). La charge estimée est le PERT de la tâche (voir plus bas). Une charge nulle donne un jalon de durée 0. Les absences du responsable réduisent la capacité du jour concerné : absence complète = capacité 0, demi-journée = moitié.

**Ordre de calcul.** Tri topologique de Kahn (détection des cycles), puis :

- **passe avant** : pour chaque activité, début au plus tôt (ES) et fin au plus tôt (EF), à partir des liens entrants. Un début est au moins égal à l'origine (début du projet) ;
- **passe arrière** : fin au plus tard (LF) et début au plus tard (LS), à partir des liens sortants. La fin de projet (FinProjet = max des EF) borne toute fin ;
- **marge totale** : `MT = LS − ES` ;
- **marge libre** : plus petit jeu des liens sortants vers un successeur, c'est-à-dire de combien l'activité peut glisser sans retarder le début au plus tôt de ce successeur ; à défaut de successeur, `FinProjet − EF`. Elle est bornée à `[0, MT]` ;
- **criticité** : une activité est critique si `MT ≤ 0`.

**Calendrier.** Les index sont des jours ouvrés : semaine ouvrée (ISO, paramétrable), jours fériés de l'organisation exclus. Index 0 = premier jour ouvré à partir de l'origine ; les index négatifs remontent avant l'origine.

**Estimation PERT (WBS).** Pour chaque tâche, on saisit optimiste O, probable M et pessimiste P, avec O ≤ M ≤ P (400 sinon). La charge estimée vaut :

> **E = (O + 4·M + P) / 6**, arrondie à 0,01 h

Seuls O et P sont stockés ; M ne l'est pas (H-096). Le WBS est calculé à partir de l'ordre de la phase et de la tâche (« 2.3 » = phase 2, tâche 3).

**Avancement, charge, reste.** Une tâche terminée vaut 100 % avec un reste nul. Sans ticket, la charge est la charge propre et l'avancement 0. Avec des tickets : charge = somme des estimations, reste = somme des restes des tickets non terminés, avancement = (charge − reste) / charge. Au niveau phase ou projet, la charge et le reste s'additionnent et l'avancement est pondéré par la charge (`CalculAvancement`, arrondi à 0,01, borné à 0-100).

**Recalcul et écriture.** `POST planning/recalcul` (et les recalculs déclenchés par les modifications) écrit les dates prévues, marges et criticité de chaque tâche. Le recalcul **écrase les dates prévues saisies à la main** (H-100). Sans date de début de projet, le recalcul explicite est refusé (422). Si la fin de projet glisse, un événement `FinProjetGlissee` est publié avec la fin avant et après.

**Cycle.** Un cycle de dépendances rend le calcul impossible : l'exception métier est levée et aucune date n'est écrite.

## Workflows

Un workflow est rattaché à un type d'élément (`TACHE` ou `TICKET`). Il est **valide** si et seulement si : un statut initial unique, et au moins un statut de catégorie `TERMINE`. Un workflow invalide ne peut être ni défaut, ni utilisé pour une transition.

**Statuts.** Chaque statut a une catégorie : `A_FAIRE`, `EN_COURS` ou `TERMINE`. La catégorie pilote la logique (démarrage, clôture, blocage des tickets).

**Transitions par défaut** (`database/02-donnees-reference.sql`) :

*Workflow tâche standard (`WF_TACHE`, défaut pour TACHE)* : statuts A_FAIRE (initial), EN_COURS, EN_REVUE, TERMINEE.

| Transition | Rôles autorisés |
|---|---|
| A_FAIRE → EN_COURS « Démarrer » | tous |
| EN_COURS → EN_REVUE « Soumettre » | tous |
| EN_REVUE → EN_COURS « Reprendre » | tous |
| EN_REVUE → TERMINEE « Terminer » | CHEF_SERVICE, CHEF_PROJET |
| TERMINEE → EN_COURS « Rouvrir » | CHEF_SERVICE, CHEF_PROJET |

*Workflow ticket standard (`WF_TICKET`, défaut pour TICKET)* : statuts OUVERT (initial), EN_COURS, EN_REVUE, A_TESTER, TERMINE, REJETE.

| Transition | Rôles autorisés |
|---|---|
| OUVERT → EN_COURS « Prendre en charge » | tous |
| OUVERT → REJETE « Rejeter » | CHEF_SERVICE, CHEF_PROJET |
| EN_COURS → EN_REVUE « Demander revue » | tous |
| EN_REVUE → EN_COURS « Corriger » | tous |
| EN_REVUE → A_TESTER « Valider la revue » | tous |
| A_TESTER → EN_COURS « Test en échec » | tous |
| A_TESTER → TERMINE « Test réussi » | tous |
| TERMINE → OUVERT « Rouvrir » | CHEF_SERVICE, CHEF_PROJET |

*Workflow vulnérabilité (`WF_VULNERABILITE`, non défaut)* : IDENTIFIEE (initial), QUALIFIEE, EN_CORRECTION, A_VERIFIER, CORRIGEE, RISQUE_ACCEPTE. « Accepter le risque » est réservé à CHEF_DIVISION et DIRECTEUR.

**Rôles et droits de transition.** `PeutTransiterAsync` vérifie : statut actuel connu, workflow valide, transition déclarée, puis rôle. Le rôle est le rôle **de projet** (`role_projet`) du membre actif à la date du jour. Une liste de rôles vide signifie « tous ». Un non-membre est refusé dès que la transition a des rôles restreints (H-089).

**Limite connue (H-090).** Les rôles hiérarchiques (CHEF_SERVICE, CHEF_DIVISION, DIRECTEUR) ne correspondent à aucun `role_projet` : seuls CHEF_PROJET, MEMBRE et OBSERVATEUR sont comparés. Les transitions « Terminer », « Rouvrir » et « Accepter le risque » ne sont donc franchissables que par un chef de projet membre du projet. À trancher : réaligner le seed ou accepter aussi les chefs hiérarchiques du périmètre.

## Phases, baselines et avancement

**Phases.** Une phase est ordonnée (ordres contigus recalculés en transaction), porte des critères, des livrables et un pourcentage de chevauchement facultatif. Le démarrage de la phase N+1 et le circuit de validation sont portés par `ValidationPhaseService` (règles décrites dans H-093 et H-094, à valider).

**Baselines.** `POST baselines` fige les dates prévues, la charge et le reste de chaque tâche. `GET baselines/{id}/comparaison` (`ComparateurBaseline`) compare la baseline, le planifié actuel et le réel : écart en jours ouvrés sur les débuts et fins, écart de charge, dates réelles. Une tâche est rattachée à sa phase **actuelle** (la baseline ne fige pas la phase). Une tâche supprimée depuis la baseline apparaît comme « supprimée », une tâche nouvelle comme « ajoutée ».

**Avancement.** La remontée ticket → tâche → phase → projet est décrite ci-dessus (CalculAvancement). Un ticket terminé compte selon son estimation ; un reste saisi remplace l'estimation.

## Écrans

Routes API sous `api/projets/{projetId}/…` (contrôleurs `Web/Controllers/Planification`) : `taches`, `tickets`, `phases`, `dependances`, `planning`, `baselines`, `validations` ; `api/planification/workflows` pour l'administration des workflows ; `api/moi/prochaine-tache` et `api/moi/tickets` pour l'espace personnel.

Pages (front) :

- **Planification d'un projet** (`/projets/{ProjetId}/planification`, `PlanificationProjet.razor`) : une seule page à quatre onglets accessibles (`role="tablist"`, navigation clavier) :
  - **Liste** : `ListeHierarchique`, arbre phases → tâches → tickets, ouverture des fiches tâche et ticket ;
  - **Kanban** : `KanbanTickets`, colonnes par statut. Un dépôt n'est accepté que si le serveur a déclaré la transition permise ; sinon il est refusé et rien n'est envoyé ;
  - **Gantt** : `DiagrammeGantt`, barres par tâche, critiques mises en évidence, légende ;
  - **PERT** : `ReseauPert`, réseau des tâches avec dates au plus tôt et au plus tard, marges et chemin critique.
- **Tableau accessible** : `TableauPlanning` est une table (`table-gp`) avec des champs date par tâche (`aria-label` nominatif, `aria-invalid` sur date incohérente). Il sert d'équivalent textuel du Gantt.
- **Fiches** : `FicheTacheDialogue` et `FicheTicketDialogue`, dialogues de fiche avec actions (démarrer, clôturer, transitions).
- **Ma prochaine tâche** (`/taches`, `MesTaches.razor`) : la tâche prête la plus prioritaire de l'utilisateur, choisie par `ProchaineTacheService` (priorité décroissante, date de début prévue la plus proche, puis code projet et WBS). Une tâche dont un prédécesseur FD ou DD n'est pas prêt est écartée. Sans candidat, 204.

Le Gantt et le PERT consomment les données d'ordonnancement du planning (`GET planning`) ; la liste et le Kanban consomment les tâches et les tickets du projet.

## Exemple chiffré

Réseau de 6 activités, reproduit dans `tests/Gprojet-Backend.Tests/Unitaires/Planification/MoteurCpmTests.cs` (`Reseau_2_liens_FD_DD_FF_DF_et_delais`), calcul fait à la main dans le test. Durées en jours ouvrés :

- A = 4 j ; B = 3 j ; C = 5 j ; D = 2 j ; E = 3 j ; F = 2 j
- B en DD depuis A, délai +2 ; C en FD depuis A, délai −1 (avance) ; D en FF depuis B, délai +1 ; E en DF depuis C, délai +4 ; F en FD depuis C, D et E, délai 0.

**Passe avant** (intervalles `[ES, EF)`) :

- A : `[0, 4)`
- B : ES ≥ ES(A) + 2 = 2 → `[2, 5)`
- C : ES ≥ EF(A) − 1 = 3 → `[3, 8)`
- D : EF ≥ EF(B) + 1 = 6 → `[4, 6)`
- E : EF ≥ ES(C) + 4 = 7 → `[4, 7)`
- F : ES ≥ max(EF(C) 8, EF(D) 6, EF(E) 7) = 8 → `[8, 10)`
- fin de projet = 10

**Passe arrière** (intervalles `[LS, LF)`) : F `[8, 10)` ; E `[5, 8)` ; D `[6, 8)` ; C `[3, 8)` ; B `[4, 7)` ; A `[0, 4)`.

**Marges** :

| Activité | ES–EF | LS–LF | Marge totale | Marge libre | Critique |
|---|---|---|---|---|---|
| A | 0–4 | 0–4 | 0 | 0 | oui |
| B | 2–5 | 4–7 | 2 | 0 | non |
| C | 3–8 | 3–8 | 0 | 0 | oui |
| D | 4–6 | 6–8 | 2 | 2 | non |
| E | 4–7 | 5–8 | 1 | 1 | non |
| F | 8–10 | 8–10 | 0 | 0 | oui |

Chemin critique : **A → C → F**. La durée du projet est de 10 jours ouvrés. Le test vérifie ces valeurs sur chaque activité et la fin de projet.

## Baselines, avancement et limites

**Limites connues** :

- Le CPM **écrase les dates prévues saisies à la main** à chaque recalcul (H-100) ; seule exception dans le calcul : une tâche dont la date de début réelle est renseignée garde ce début (`DebutImpose`), voir `PlanningService`.
- Les transitions seedées réservées aux rôles hiérarchiques ne sont pas franchissables par les chefs qui ne sont pas chef de projet membre du projet (H-090).
- Le contrôle FF/DF n'est pas fait à la clôture (voir Ordonnancement).
- Le mode d'ordonnancement d'un projet n'est pas modifiable par l'interface (H-098).
- Sans origine (date de début de projet), le recalcul explicite est refusé.

**Hypothèses ouvertes** : H-088 à H-111, toutes non bloquantes, à valider par l'utilisateur.
