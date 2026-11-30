# Feuille des hypothèses

> Une hypothèse est créée quand une tâche manque de précision. **Bloquante** : la tâche passe `BLOQUE` jusqu'à la réponse. **Non bloquante** : Claude avance avec l'hypothèse par défaut et la signale au bilan de phase.
> Création : `python scripts/backlog.py hypothese-ajouter …` (Claude). Réponse : `/repondre-hypothese H-00x <réponse>` (utilisateur).
> Statuts : `OUVERTE` → `REPONDUE`.


### H-001 · P3-T01
> **Statut** : REPONDUE · **Bloquante** : oui · **Date** : 2026-10-16 10:54
**Question** : Docker n'est pas installé sur le poste. Faut-il installer Docker Desktop (ou Rancher Desktop / Podman) avant la phase P3 ?
**Hypothèse retenue par défaut** : Docker Desktop sera installé par l'utilisateur avant P3 ; P3-T03, P3-T04 et P3-T05 peuvent avancer sans Docker.
**Impact si l'hypothèse est fausse** : Sans moteur de conteneurs, les images, docker compose et les tests Testcontainers ne peuvent pas être validés.
**Réponse utilisateur** (2026-10-16 11:23) : Docker 29 est installé

### H-002 · P3-T04
> **Statut** : REPONDUE · **Bloquante** : non · **Date** : 2026-10-16 10:54
**Question** : Quelle instance GitLab (URL, version, runners Docker disponibles) exécutera le pipeline ?
**Hypothèse retenue par défaut** : GitLab self-managed ≥ 17 avec runners Docker et Container Registry activé ; validation du YAML par script local, CI Lint GitLab dès que l'URL est connue.
**Impact si l'hypothèse est fausse** : Mots-clés ou templates de sécurité indisponibles selon l'édition (SAST/DAST complets = Ultimate).
**Réponse utilisateur** (2026-10-16 12:48) : Choix utilisateur (2026-10-16) : le dépôt du projet est sur GitHub (hajar-hamid-coder/gprojet, public) ; l'intégration continue se fait avec GitHub Actions et l'image est publiée sur ghcr.io. GitLab reste une intégration fonctionnelle de la plateforme (P12-P13).

### H-003 · P0-T06
> **Statut** : REPONDUE · **Bloquante** : non · **Date** : 2026-10-16 10:54
**Question** : Node.js n'est pas installé : faut-il l'installer pour Ponytail (hooks d'activation) et l'installation du skill motion-design ?
**Hypothèse retenue par défaut** : Installer Node.js LTS via scripts/installer-outils.ps1 ; sans Node, les skills Ponytail restent utilisables manuellement et motion-design est copié par git clone.
**Impact si l'hypothèse est fausse** : Ponytail ne s'active pas automatiquement à chaque session.
**Réponse utilisateur** (2026-10-16 11:23) : Node.js v26 est installé

### H-004 · P1-T09
> **Statut** : REPONDUE · **Bloquante** : non · **Date** : 2026-10-16 10:54
**Question** : Pour exécuter l'API en développement (hors tests), quelle base PostgreSQL utiliser et avec quel compte ?
**Hypothèse retenue par défaut** : Tests sur l'instance jetable pg-test ; exécution locale sur le service PostgreSQL 18 du poste avec une chaîne de connexion définie par l'utilisateur dans dotnet user-secrets (Claude ne connaît aucun mot de passe).
**Impact si l'hypothèse est fausse** : Si une autre base est imposée, seule la configuration change.
**Réponse utilisateur** (2026-10-16 11:31) : Base de développement fournie : gprojet (vide) sur localhost:5432, compte postgres. Chaîne de connexion dans .claude/settings.local.json (variable ConnectionStrings__Gp, non versionnée). Les tests restent sur l'instance jetable pg-test, jamais sur gprojet.

### H-005 · P6-T11
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 10:54
**Question** : Quelle bibliothèque de Gantt utiliser (licence compatible marché public) ?
**Hypothèse retenue par défaut** : Frappe Gantt (MIT) via JS Interop ; vue PERT avec Cytoscape.js (MIT).
**Impact si l'hypothèse est fausse** : Fonctions avancées (ressources, baseline visuelle) à développer soi-même ; alternative commerciale DHTMLX / Syncfusion.
**Réponse utilisateur** : _en attente_

### H-006 · P8-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 10:54
**Question** : Bibliothèques d'export Excel et PDF autorisées ?
**Hypothèse retenue par défaut** : ClosedXML (MIT) pour Excel, PDFsharp / MigraDoc (MIT) pour PDF ; QuestPDF écarté (licence communautaire conditionnelle).
**Impact si l'hypothèse est fausse** : Mise en page PDF plus verbeuse à coder.
**Réponse utilisateur** : _en attente_

### H-007 · P8-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 10:54
**Question** : Charte officielle (logo, en-tête, mentions) à appliquer sur les exports et les livrables ?
**Hypothèse retenue par défaut** : Logo et en-tête génériques paramétrables par entité, remplacés par les fichiers officiels fournis plus tard.
**Impact si l'hypothèse est fausse** : Exports à régénérer une fois la charte fournie.
**Réponse utilisateur** : _en attente_

### H-008 · P9-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 10:54
**Question** : Les pièces jointes doivent-elles passer par un antivirus ?
**Hypothèse retenue par défaut** : Point d'extension IAnalyseurFichier ; implémentation ClamAV (conteneur) optionnelle, désactivée en développement.
**Impact si l'hypothèse est fausse** : Sans antivirus, risque de dépôt de fichiers malveillants en production.
**Réponse utilisateur** : _en attente_

### H-009 · P10-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 10:54
**Question** : Quelle bibliothèque pour l'éditeur visuel MCD / classes ?
**Hypothèse retenue par défaut** : JointJS core (MPL-2.0) via JS Interop.
**Impact si l'hypothèse est fausse** : Si refusée, alternative Drawflow (MIT) avec plus de développement.
**Réponse utilisateur** : _en attente_

### H-010 · P10-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 10:54
**Question** : bpmn-js impose de conserver le filigrane bpmn.io : est-ce acceptable ?
**Hypothèse retenue par défaut** : Oui, filigrane conservé conformément à la licence.
**Impact si l'hypothèse est fausse** : Sinon, BPMN limité à un rendu texte / Mermaid.
**Réponse utilisateur** : _en attente_

### H-011 · P12-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 10:54
**Question** : URL GitLab et jeton technique (portée api) pour l'intégration réelle ?
**Hypothèse retenue par défaut** : Développement et tests sur serveur GitLab simulé ; l'URL et le jeton seront fournis via la configuration sécurisée avant la recette.
**Impact si l'hypothèse est fausse** : Intégration non testée de bout en bout tant que l'instance n'est pas fournie.
**Réponse utilisateur** : _en attente_

### H-012 · P15-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 10:54
**Question** : Une instance SonarQube est-elle disponible ?
**Hypothèse retenue par défaut** : Intégration optionnelle, désactivée si aucune URL n'est configurée.
**Impact si l'hypothèse est fausse** : Indicateurs de dette technique absents.
**Réponse utilisateur** : _en attente_

### H-013 · P18-T01
> **Statut** : OUVERTE · **Bloquante** : oui · **Date** : 2026-10-16 10:54
**Question** : Paramètres de l'annuaire AD / LDAP : URL, base DN, compte de service, groupes à mapper vers les rôles, attribut portant le matricule ?
**Hypothèse retenue par défaut** : Aucune : ces valeurs ne peuvent pas être devinées.
**Impact si l'hypothèse est fausse** : Fédération Keycloak impossible sans elles.
**Réponse utilisateur** : _en attente_

### H-014 · P2-T02
> **Statut** : REPONDUE · **Bloquante** : non · **Date** : 2026-10-16 11:31
**Question** : La charte HCP utilise des couleurs de texte sous le seuil RGAA/WCAG (text-tertiary 2,5:1, success 2,5:1, warning 2,2:1, danger 3,8:1, blue 3,7:1, purple 4,2:1). Accepte-t-on des variantes foncées réservées au texte, ajoutées dans app.gp.css sans toucher à app.css ?
**Hypothèse retenue par défaut** : Oui : --success-text #047857, --warning-text #B45309, --danger-text #B91C1C, --info-text #1D4ED8, --purple-text #6D28D9 (toutes ≥ 4,5:1 sur le fond du badge) ; couleurs d'origine conservées pour pastilles, barres, bordures et icônes ; text-tertiary réservé au décoratif.
**Impact si l'hypothèse est fausse** : Si refusé : badges et petits textes de statut non conformes RGAA, la phase P17 (0 violation axe) ne pourra pas être validée.
**Réponse utilisateur** (2026-10-16 11:34) : Oui, variantes de texte accessibles validées

### H-015 · P0-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 11:51
**Question** : Que faire si PG_BIN pointe vers un dossier sans binaires PostgreSQL ?
**Hypothèse retenue par défaut** : PG_BIN est exclusif dans verifier-env.py (pas de repli), sinon le cas test PG_BIN vide ne peut jamais sortir en 1 ici
**Impact si l'hypothèse est fausse** : pg-test.py retombe sur les chemins par défaut : comportement différent entre les deux scripts
**Réponse utilisateur** : _en attente_

### H-016 · P0-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 11:52
**Question** : database/03-tests-integrite.sql compte-t-il 13 blocs ERREUR + 5 OK comme l'indique la tâche ?
**Hypothèse retenue par défaut** : Il contient 12 ERREUR + 6 OK (total 18 conforme) ; la répartition 13+5 est une erreur de décompte, seul le total compte
**Impact si l'hypothèse est fausse** : Si faux, un bloc attendu ERREUR manquerait dans le fichier 03
**Réponse utilisateur** : _en attente_

### H-017 · P0-T04
> **Statut** : REPONDUE · **Bloquante** : non · **Date** : 2026-10-16 11:55
**Question** : FluentAssertions 8.x (licence commerciale Xceed) est-il acceptable pour un projet d'État ?
**Hypothèse retenue par défaut** : Version 8.11.0 retenue pour l'instant ; si la licence pose problème, épingler 7.x (Apache 2.0) dans Directory.Packages.props
**Impact si l'hypothèse est fausse** : Aucun avant l'écriture des premiers tests (P0-T05+ ou P1)
**Réponse utilisateur** (2026-10-16 12:51) : Non : épingler FluentAssertions 7.x (Apache 2.0), pas de licence commerciale

### H-018 · P0-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 11:58
**Question** : graphify (CLI, paquet PyPI graphifyy) est absent du poste et uv (requis pour l'installer) est absent aussi : faut-il les installer maintenant pour le graphe de connaissances du code ?
**Hypothèse retenue par défaut** : Ne pas installer maintenant : graphify n'est utile qu'à partir de la première phase qui produit du code (P1). Installation prévue via scripts/installer-outils.ps1 (étapes uv puis uv tool install graphifyy, puis graphify install --project) avant P1 ; en attendant, la recherche se fait par Grep/Explore.
**Impact si l'hypothèse est fausse** : Sans graphify, les requêtes 'graphify query' de CLAUDE.md ne fonctionnent pas : le repérage du code se fait par recherche classique (plus lent, plus de tokens). Aucun blocage de P0.
**Réponse utilisateur** : _en attente_

### H-019 · P1-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 13:01
**Question** : Comment reconnaître un contrôleur, et la liste blanche System.* de Contracts suffit-elle ?
**Hypothèse retenue par défaut** : Contrôleur = hérite de ControllerBase ou nom en *Controller ; Contracts autorise tout System.* (les API absentes du navigateur ne sont pas détectées, la compilation du front en P2 servira de seconde garde)
**Impact si l'hypothèse est fausse** : Des endpoints minimal API échapperaient à la règle ; une API System non disponible en WASM serait détectée seulement à la compilation du front
**Réponse utilisateur** : _en attente_

### H-020 · P1-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 13:05
**Question** : Dans quel fuseau calcule-t-on la date du jour (saisie des temps, échéances) ?
**Hypothèse retenue par défaut** : Fuseau Africa/Casablanca (HCP) ; IHorloge.Aujourdhui est calculé dans ce fuseau, Maintenant reste en UTC
**Impact si l'hypothèse est fausse** : Si un autre fuseau est attendu, changer la valeur passée à HorlogeSysteme ; en UTC pur, les saisies entre minuit et 1 h seraient datées de la veille
**Réponse utilisateur** : _en attente_

### H-021 · P1-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 13:15
**Question** : patte.card_min (CHECK IN numérique 0,1) et correspondance_type.type_logique (sans CHECK) doivent-ils devenir des énumérations ?
**Hypothèse retenue par défaut** : Non : card_min reste short, correspondance_type.type_logique reste string ; seuls les CHECK IN à valeurs texte deviennent des enums (49 enums, 54 contraintes contrôlées)
**Impact si l'hypothèse est fausse** : Si faux : créer CardinaliteMin et/ou ajouter le CHECK au SQL puis typer en TypeLogique
**Réponse utilisateur** : _en attente_

### H-022 · P1-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 13:27
**Question** : Comment reproduire l'index sur expression ux_agent_email (lower(email)) et le trigger de lecture seule de commun.historique, non modélisables par EF ?
**Hypothèse retenue par défaut** : Le modèle EF déclare ux_agent_email sur email (shortcut commenté) ; la migration initiale P1-T06 recrée l'index sur lower(email) et le trigger tg_historique_lecture_seule en SQL brut
**Impact si l'hypothèse est fausse** : Si oublié en P1-T06 : unicité de l'email sensible à la casse et journal d'historique modifiable
**Réponse utilisateur** : _en attente_

### H-023 · P1-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 14:45
**Question** : La comparaison de schéma doit-elle couvrir l'ordre des colonnes et le contenu des données de référence ?
**Hypothèse retenue par défaut** : Non : type, nullabilité, défaut, contraintes, index, triggers, fonctions et nombre de lignes par table suffisent ; les données sont une copie figée de 02 embarquée dans la migration
**Impact si l'hypothèse est fausse** : Une différence d'ordre de colonnes ou de valeurs (même nombre de lignes) ne serait pas détectée
**Réponse utilisateur** : _en attente_

### H-024 · P1-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 14:49
**Question** : Quel agent pour les écritures hors requête (jobs, données initiales), et type_cible sans schéma est-il acceptable ?
**Hypothèse retenue par défaut** : Un utilisateur système (ICurrentUser dédié) sera fourni pour les traitements hors requête ; type_cible = nom de table sans schéma (unique entre schémas, ≤ 30 caractères)
**Impact si l'hypothèse est fausse** : Sans utilisateur système, cree_par/agent_id seraient vides pour ces écritures ; un futur doublon de nom de table entre schémas rendrait type_cible ambigu
**Réponse utilisateur** : _en attente_

### H-025 · P1-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 14:54
**Question** : Quels repositories d'agrégat livrer dans le socle, et où enregistrer UnitOfWork/repositories dans la DI ?
**Hypothèse retenue par défaut** : Un seul repository réel (Compétence) pour démontrer le motif ; les autres arrivent avec leurs modules (P4, P5…). Enregistrement DI dans la tâche de composition (P1-T09/T10)
**Impact si l'hypothèse est fausse** : Effort minime pour changer d'agrégat ; aucun enregistrement DI tant que Program.cs n'est pas composé
**Réponse utilisateur** : _en attente_

### H-026 · P1-T09
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 15:00
**Question** : Quel utilisateur courant avant Keycloak (P18), et quel code HTTP pour RegleMetierException ?
**Hypothèse retenue par défaut** : ICurrentUser provisoire = agent SYSTEME (Id Guid.Empty, sans rôle), shortcut à remplacer en P18 ; RegleMetierException → 422, validation FluentValidation → 400
**Impact si l'hypothèse est fausse** : cree_par/agent_id valent Guid.Empty jusqu'en P18 (colonnes sans FK) ; changer le code 422 est une ligne dans GestionnaireExceptions
**Réponse utilisateur** : _en attente_

### H-027 · P1-T10
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 15:11
**Question** : Quels rôles déduire dans le socle, et comment traiter une délégation révoquée ?
**Hypothèse retenue par défaut** : Deux rôles déduits : RESPONSABLE_ENTITE (responsable d'une entité active) et DELEGATAIRE (délégation non supprimée couvrant aujourd'hui) ; révocation = suppression logique ; les rôles Directeur/Chef de division/Chef de service seront déduits du niveau de l'entité dans le module Organisation (P4). Hors requête et en Production avant P18 : utilisateur SYSTEME et 401 sur les contrôleurs
**Impact si l'hypothèse est fausse** : Enrichir DevAuthHandler si d'autres rôles sont requis ; prévoir un agent système en base si cree_par doit référencer un agent réel
**Réponse utilisateur** : _en attente_

### H-028 · P1-T11
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 15:18
**Question** : Quels jours fériés 2026 retenir pour la démo, notamment les fêtes religieuses mobiles ?
**Hypothèse retenue par défaut** : Calendrier civil marocain pour les jours fixes ; fêtes mobiles 2026 à des dates indicatives (marquées « indicatif »), à confirmer par l'annonce officielle
**Impact si l'hypothèse est fausse** : Seules les données de démonstration seraient à corriger ; aucun calcul métier n'est encore branché dessus
**Réponse utilisateur** : _en attente_

### H-029 · P2-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 15:42
**Question** : Quel premier DTO partagé, et où exposer la santé pour le front ?
**Hypothèse retenue par défaut** : SanteDto (record Statut) renvoyé par GET /api/health (minimal API anonyme), consommé par SanteApiClient ; /health et /health/ready restent pour l'exploitation
**Impact si l'hypothèse est fausse** : Renommage ou déplacement minime si un autre DTO de référence est préféré
**Réponse utilisateur** : _en attente_

### H-030 · P2-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 15:47
**Question** : Quelles classes de badge de statut prévoir, et comment mapper les statuts configurables de tâche/ticket ?
**Hypothèse retenue par défaut** : Classes kebab-case déduites des enums de statut du backend ; les workflows configurables (CategorieStatut) se mappent sur a-faire / en-cours / termine ; d'autres classes s'ajouteront au besoin
**Impact si l'hypothèse est fausse** : Ajout de classes dans app.gp.css si un statut n'est pas couvert
**Réponse utilisateur** : _en attente_

### H-031 · P2-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 15:52
**Question** : Qui voit le menu Administration, et quand le rôle DIRECTEUR sera-t-il attribué ?
**Hypothèse retenue par défaut** : Administration = DIRECTEUR ou RESPONSABLE_ENTITE ; DIRECTEUR est déclaré (Contracts/Commun/RolesApplication) mais déduit côté serveur seulement en P4 ; libellés en dur en français tant que l'i18n (resx) n'existe pas
**Impact si l'hypothèse est fausse** : Politiques.cs à ajuster si besoin ; « Portefeuille direction » invisible pour tous jusqu'en P4 ; libellés à basculer en resx plus tard
**Réponse utilisateur** : _en attente_

### H-032 · P2-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 16:05
**Question** : Les rôles sont-ils figés dans le cookie, et les pages doivent-elles rediriger les anonymes vers /connexion ?
**Hypothèse retenue par défaut** : Rôles lus au login et valables 8 h glissantes (shortcut jusqu'à Keycloak P18) ; pas de redirection automatique vers /connexion dans le socle, les gardes de pages viendront avec les pages métier ; anti-CSRF par en-tête X-CSRF: 1 obligatoire dès qu'un cookie de session est présent
**Impact si l'hypothèse est fausse** : Un changement de rôle ne s'applique qu'à la reconnexion ; ajouter des gardes de pages au besoin
**Réponse utilisateur** : _en attente_

### H-033 · P2-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 16:10
**Question** : D'où viendront le niveau et le chemin du périmètre côté front, et quel délai de disparition des notifications ?
**Hypothèse retenue par défaut** : PerimetreState expose Definir(...) ; il sera alimenté par le module Organisation (P4), sans endpoint fantôme maintenant. Notifications : 6 s pour tous les types, réglable
**Impact si l'hypothèse est fausse** : Un endpoint ou un claim supplémentaire en P4 ; réglage simple du délai
**Réponse utilisateur** : _en attente_

### H-034 · P2-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 16:22
**Question** : Culture par défaut, police arabe et relecture des traductions ?
**Hypothèse retenue par défaut** : fr-MA par défaut (repli), en et ar-MA ; arabe affiché avec la pile système (Geist sans glyphes arabes, aucune police téléchargée) ; traductions en/ar rédigées sans relecture native
**Impact si l'hypothèse est fausse** : Changer Langues.Defaut ; ajouter une police arabe auto-hébergée si le rendu système déplaît ; faire relire en et ar avant la mise en production
**Réponse utilisateur** : _en attente_

### H-035 · P2-T09
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-16 16:26
**Question** : Faut-il brancher dès maintenant la page Erreur sur un ErrorBoundary et Accès refusé sur une garde de routes ?
**Hypothèse retenue par défaut** : Non : pages prêtes mais non câblées (pas d'AuthorizeRouteView ni d'ErrorBoundary) jusqu'aux pages métier ; textes de chargement initial et d'erreur fatale de index.html en français (hors localizer)
**Impact si l'hypothèse est fausse** : Câblage à ajouter avec les premières pages protégées ; en/ar voient deux textes français pendant le chargement
**Réponse utilisateur** : _en attente_

### H-036 · P3-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 11:03
**Question** : Le port 8080 du poste est occupé par un conteneur youtrack étranger au projet : faut-il changer le port par défaut de l'app dans le compose ?
**Hypothèse retenue par défaut** : Port par défaut 8080 conservé, surchargeable par APP_HOST_PORT dans deploy/.env ; tests faits sur 18080 sans arrêter youtrack.
**Impact si l'hypothèse est fausse** : Avec youtrack actif, http://localhost:8080 répond YouTrack et non GestionProjet tant que APP_HOST_PORT n'est pas défini.
**Réponse utilisateur** : _en attente_

### H-037 · P3-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 11:16
**Question** : Les versions d'actions épinglées et le comportement réel du workflow (Trivy bloquant sur CRITICAL/HIGH, environnement production) ne peuvent être constatés qu'après le push : faut-il assouplir Trivy ?
**Hypothèse retenue par défaut** : Trivy bloquant (exit-code 1, CRITICAL/HIGH, unfixed ignorés) ; environnement 'production' à créer dans les réglages GitHub avec relecteurs ; déploiement manuel lancé depuis main ; actions épinglées par SHA (checkout v4.2.2, etc.).
**Impact si l'hypothèse est fausse** : Premier run possiblement rouge (vulnérabilité de l'image de base, version d'action) : à corriger après le premier push.
**Réponse utilisateur** : _en attente_

### H-038 · P4-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:28
**Question** : Un délégataire hérite-t-il du rôle hiérarchique du délégant ?
**Hypothèse retenue par défaut** : Non : la délégation élargit seulement le périmètre visible ; rôle et claims CHEF_* = entité dirigée par l'agent ; droits d'intérim (peut_creer_projet, peut_affecter, peut_valider) vérifiés par chaque cas d'usage.
**Impact si l'hypothèse est fausse** : Un intérimaire ne passe pas EstChef/EstDirecteur ; il faudrait déduire ces politiques aussi de la délégation.
**Réponse utilisateur** : _en attente_

### H-039 · P4-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:28
**Question** : Une délégation dont le délégant ne dirige plus l'entité donne-t-elle encore des droits ?
**Hypothèse retenue par défaut** : Non (aucun droit), comme une délégation révoquée (suppression logique, H-027).
**Impact si l'hypothèse est fausse** : Un intérim continuerait après un changement de chef.
**Réponse utilisateur** : _en attente_

### H-040 · P4-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:28
**Question** : Quand un agent voit-il un projet ?
**Hypothèse retenue par défaut** : Uniquement s'il en est membre à la date du jour (date_debut/date_fin de membre_projet) ; ni comme simple agent du service, ni comme créateur/chef de projet non inscrit comme membre.
**Impact si l'hypothèse est fausse** : Un ancien membre perd l'accès à l'historique ; le chef de projet doit être inscrit dans membre_projet.
**Réponse utilisateur** : _en attente_

### H-041 · P4-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:28
**Question** : Qui voit une saisie de temps ?
**Hypothèse retenue par défaut** : Son auteur, ou tout responsable dont le périmètre contient l'entité actuelle de l'agent ou le projet de la saisie ; un membre ne voit pas les saisies des autres membres.
**Impact si l'hypothèse est fausse** : Après mutation, l'ancien chef ne voit plus les saisies hors projet de l'agent muté.
**Réponse utilisateur** : _en attente_

### H-042 · P4-T01
> **Statut** : REPONDUE · **Bloquante** : non · **Date** : 2026-10-21 15:32
**Question** : ChargeurIdentiteDev (Infrastructure) dépend de IPerimetreService (Services), sens inverse du schéma de 02-architecture.md (Services → Infrastructure) : acceptable ?
**Hypothèse retenue par défaut** : Accepté : chargeur de développement remplacé par Keycloak en P18, aucune règle NetArchTest ne l'interdit ; le chargeur Keycloak de P18 réutilisera IPerimetreService pour les rôles hiérarchiques.
**Impact si l'hypothèse est fausse** : Si le sens doit être strict, déplacer le calcul des claims dans Web/Auth ou ajouter une règle NetArchTest Infrastructure ↛ Services.
**Réponse utilisateur** (2026-10-22 09:25) : Non : déplacer le calcul des rôles dans Web/Auth via un orchestrateur, et ajouter la règle NetArchTest Infrastructure ↛ Services et Orchestration

### H-043 · P4-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:42
**Question** : Qui peut écrire sur l'organigramme ?
**Hypothèse retenue par défaut** : Politique Administration (DIRECTEUR ou RESPONSABLE_ENTITE) ET entité cible et nouveau parent dans le périmètre.
**Impact si l'hypothèse est fausse** : Un chef de service peut modifier son propre service (y compris en nommer le responsable) ; restreindre éventuellement à EstChefDivision.
**Réponse utilisateur** : _en attente_

### H-044 · P4-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:42
**Question** : Qui lit l'organigramme ?
**Hypothèse retenue par défaut** : Tout utilisateur authentifié, limité à son périmètre ; hors périmètre = 404 ; agent sans entité dirigée = liste vide.
**Impact si l'hypothèse est fausse** : Les écrans de sélection d'entité (création de projet, affectation) auront besoin d'une lecture plus large en lecture seule.
**Réponse utilisateur** : _en attente_

### H-045 · P4-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:42
**Question** : Peut-on créer une direction par l'API ?
**Hypothèse retenue par défaut** : Non (403) : aucune racine neuve n'est dans un périmètre ; directions issues du seed ou d'un futur super-administrateur.
**Impact si l'hypothèse est fausse** : Ajouter un rôle/politique dédiée.
**Réponse utilisateur** : _en attente_

### H-046 · P4-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:42
**Question** : Quand peut-on désactiver une entité ?
**Hypothèse retenue par défaut** : Refus (409) s'il reste des sous-entités actives ou des agents actifs rattachés ; la désactivation libère responsable_id ; les projets portés ne bloquent pas ; pas de réactivation.
**Impact si l'hypothèse est fausse** : Bloquer aussi si des projets non clos sont portés ; ajouter la réactivation.
**Réponse utilisateur** : _en attente_

### H-047 · P4-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:42
**Question** : Qui peut être nommé responsable d'une entité ?
**Hypothèse retenue par défaut** : Agent actif rattaché à l'entité ou à une sous-entité (sinon 400) et ne dirigeant aucune autre entité (409).
**Impact si l'hypothèse est fausse** : Assouplir la règle de rattachement préalable.
**Réponse utilisateur** : _en attente_

### H-048 · P4-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:42
**Question** : Faut-il tracer dans l'historique chaque descendant et projet modifié par un déplacement ?
**Hypothèse retenue par défaut** : Non : seule l'entité déplacée est tracée (AuditInterceptor) ; descendants : modifie_le/modifie_par mis à jour ; projets : chemin seul, en SQL de masse.
**Impact si l'hypothèse est fausse** : Ajouter des lignes d'historique par descendant en SQL.
**Réponse utilisateur** : _en attente_

### H-049 · P4-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:56
**Question** : La mutation d'un agent peut-elle avoir une date d'effet choisie ?
**Hypothèse retenue par défaut** : Non : effet aujourd'hui (IHorloge.Aujourdhui) ; ancien rattachement clos la veille, nouveau ouvert ce jour.
**Impact si l'hypothèse est fausse** : Ajouter une date d'effet au DTO et décider quand agent.entite_id change.
**Réponse utilisateur** : _en attente_

### H-050 · P4-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:56
**Question** : Que faire si le rattachement actuel a été ouvert aujourd'hui ?
**Hypothèse retenue par défaut** : Mutation refusée (409, possible dès demain) car ck_rattachement_dates impose date_fin >= date_debut.
**Impact si l'hypothèse est fausse** : Corriger une erreur de rattachement le jour même est impossible ; alternative : clore le jour même avec un jour de chevauchement.
**Réponse utilisateur** : _en attente_

### H-051 · P4-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:56
**Question** : Un agent responsable d'une entité peut-il être muté ?
**Hypothèse retenue par défaut** : Non : 409 tant qu'il dirige une entité (nommer d'abord un successeur).
**Impact si l'hypothèse est fausse** : Assouplir en retirant automatiquement le responsable.
**Réponse utilisateur** : _en attente_

### H-052 · P4-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:56
**Question** : Mutation d'un agent sans rattachement ouvert (donnée incohérente) ?
**Hypothèse retenue par défaut** : La mutation ouvre simplement le nouveau rattachement.
**Impact si l'hypothèse est fausse** : L'incohérence est masquée au lieu d'être refusée.
**Réponse utilisateur** : _en attente_

### H-053 · P4-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:56
**Question** : Recherche d'agents : filtre entité exact ou sous-arbre ? accents ?
**Hypothèse retenue par défaut** : Sous-arbre (ltree) ; nom en ILIKE « contient » (nom+prénom), sans unaccent (absent du schéma).
**Impact si l'hypothèse est fausse** : Changer le prédicat ; ajouter l'extension unaccent pour une recherche tolérante aux accents.
**Réponse utilisateur** : _en attente_

### H-054 · P4-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 15:57
**Question** : Statuts d'erreur sur les références du corps de requête (agents) ?
**Hypothèse retenue par défaut** : Agent introuvable 404 en lecture ; agent/entité cible hors périmètre 403 en écriture ; entité cible ou fonction inconnue 400 ; compétence inconnue 404 ; doublon matricule/e-mail 409.
**Impact si l'hypothèse est fausse** : Ajuster selon la convention d'API retenue.
**Réponse utilisateur** : _en attente_

### H-055 · P4-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 16:10
**Question** : Qui peut déléguer, quoi, et qui révoque ?
**Hypothèse retenue par défaut** : Seul le responsable actuel délègue sa propre entité (pas une sous-entité seule) ; date de fin >= aujourd'hui ; au moins un droit ; cumuls de délégations permis (pas de contrainte EXCLUDE) ; seul le délégant révoque (suppression logique).
**Impact si l'hypothèse est fausse** : Assouplir DelegationService pour un sous-arbre plus fin ; ajouter une révocation administrative ; interdire les chevauchements.
**Réponse utilisateur** : _en attente_

### H-056 · P4-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 16:10
**Question** : Comment vérifier les droits d'intérim (créer un projet, affecter, valider) ?
**Hypothèse retenue par défaut** : IDroitsService.PeutAsync(agent, droit, cheminEntite, jour) : vrai si l'agent dirige l'entité ou un ancêtre, ou délégation active portant le droit sur l'entité ou un ancêtre ; indépendant du rôle (H-038). Utilisé par P5.
**Impact si l'hypothèse est fausse** : Revoir si les droits doivent dépendre aussi du rôle hiérarchique.
**Réponse utilisateur** : _en attente_

### H-057 · P4-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 16:10
**Question** : Types d'absence et demi-journée ?
**Hypothèse retenue par défaut** : Pas de table org.type_absence : types = CHECK de org.absence.type (Conge, Maladie, Formation, Mission, Autre), exposés en lecture seule ; demi_journee (booléen) valable sur une seule journée et compte 0,5.
**Impact si l'hypothèse est fausse** : Migration + table de types ; colonnes demi-journée début/fin pour des absences multi-jours.
**Réponse utilisateur** : _en attente_

### H-058 · P4-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 16:10
**Question** : Règles de gestion des absences ?
**Hypothèse retenue par défaut** : Un agent déclare/supprime les siennes ; un chef le fait pour son périmètre (délégations incluses) ; pas de modification ; chevauchement refusé (409) ; pas de statut de validation : toutes les absences comptent dans JoursOuvres.
**Impact si l'hypothèse est fausse** : Ajouter un workflow de validation et le filtrer dans CalendrierService.
**Réponse utilisateur** : _en attente_

### H-059 · P4-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 16:10
**Question** : Jours fériés et semaine ouvrée ?
**Hypothèse retenue par défaut** : Lecture pour tout authentifié, écriture politique Administration ; pas de demi-jour férié ; date unique (409) ; semaine ouvrée lue dans le paramètre temps.jours_ouvres (ISO 1-7), repli lundi-vendredi ; JoursOuvres sans endpoint HTTP (service seulement), fin < début → 400.
**Impact si l'hypothèse est fausse** : Ajouter un demi-jour férié ou un endpoint de calcul.
**Réponse utilisateur** : _en attente_

### H-060 · P4-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 16:29
**Question** : Comment partager la règle niveau/parent entre front et service, alors que Services ne peut pas dépendre de Contracts ?
**Hypothèse retenue par défaut** : Règle unique RegleOrganigramme dans Contracts (formulaires front + orchestrateur, même message) ; OrganigrammeService.VerifierParent conservé ; un test vérifie l'alignement des deux.
**Impact si l'hypothèse est fausse** : Deux implémentations à garder synchronisées (protégées par le test).
**Réponse utilisateur** : _en attente_

### H-061 · P4-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 16:29
**Question** : Où afficher les projets portés par une entité avant P5 ?
**Hypothèse retenue par défaut** : État vide explicite « Disponible avec le module Projets » dans la fiche entité.
**Impact si l'hypothèse est fausse** : À brancher en P5.
**Réponse utilisateur** : _en attente_

### H-062 · P4-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 16:29
**Question** : Quelles actions proposer selon le niveau dans l'UI organigramme ?
**Hypothèse retenue par défaut** : Désactiver et Déplacer masqués pour une Direction ; Ajouter une sous-entité masqué pour un Service ; pas de création de Direction (API 403) ; actions sous politique Administration.
**Impact si l'hypothèse est fausse** : Purement UI : le serveur reste la référence.
**Réponse utilisateur** : _en attente_

### H-063 · P4-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 16:29
**Question** : Quels candidats proposer pour nommer un responsable ?
**Hypothèse retenue par défaut** : Agents actifs de l'entité et de ses sous-entités, 200 maximum, sans recherche.
**Impact si l'hypothèse est fausse** : Recherche nécessaire pour les grandes entités.
**Réponse utilisateur** : _en attente_

### H-064 · P4-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 16:29
**Question** : Quel message afficher sur 400/409 du serveur ?
**Hypothèse retenue par défaut** : Le detail du ProblemDetails (français, non traduit) ; à défaut un message traduit.
**Impact si l'hypothèse est fausse** : Messages serveur non traduits en en/ar.
**Réponse utilisateur** : _en attente_

### H-065 · P4-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 16:44
**Question** : Les filtres de la liste des agents doivent-ils être rejoués à chaque navigation dans l'historique du navigateur ?
**Hypothèse retenue par défaut** : Filtres lus dans l'URL à l'ouverture de la page puis réécrits en replace ; Précédent entre deux recherches ne rejoue pas la recherche.
**Impact si l'hypothèse est fausse** : Mineur : écouter LocationChanged si le besoin apparaît.
**Réponse utilisateur** : _en attente_

### H-066 · P4-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 16:57
**Question** : Quand afficher le bandeau « vous agissez par délégation » ?
**Hypothèse retenue par défaut** : Seulement si le claim DELEGATAIRE (posé au login) est présent ; délégations actives filtrées côté front sur les dates, le serveur restant l'autorité (il vérifie aussi que le délégant dirige encore l'entité).
**Impact si l'hypothèse est fausse** : Bandeau absent pour une délégation commencée après la connexion, ou affiché à tort si le délégant n'est plus responsable ; exposer un indicateur Active calculé par le serveur si besoin.
**Réponse utilisateur** : _en attente_

### H-067 · P4-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-21 16:57
**Question** : Qui choisit l'agent dans les pages absences et délégations ?
**Hypothèse retenue par défaut** : Agents des entités dont l'utilisateur est responsable direct ; un délégataire n'a pas de sélecteur ; années proposées : absences N-1..N+1, fériés N-1..N+2.
**Impact si l'hypothèse est fausse** : Un délégataire devrait pouvoir gérer les absences ou créer des délégations ; élargir les années.
**Réponse utilisateur** : _en attente_

### H-068 · P5-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 08:55
**Question** : Qui administre les types de projet et modèles de phases, et que signifie « type utilisé » ?
**Hypothèse retenue par défaut** : Écriture réservée à la politique Administration, lecture à tout utilisateur authentifié ; un type est utilisé s'il est référencé par au moins un projet non supprimé (409 sinon suppression logique, modèles de phases supprimés logiquement avec lui) ; un type utilisé peut être désactivé (actif=false) mais pas supprimé.
**Impact si l'hypothèse est fausse** : Droits et règle de suppression des référentiels projet.
**Réponse utilisateur** : _en attente_

### H-069 · P5-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 08:55
**Question** : Comment réordonner les modèles de phases et que deviennent les projets existants quand le modèle change ?
**Hypothèse retenue par défaut** : Réordonnancement par liste complète des identifiants (PUT), ordres réattribués 1..n en une transaction ; suppression d'un modèle → renumérotation 1..n ; pct_min_chevauchement obligatoire seulement en CHEVAUCHEMENT ; les phases des projets déjà créés ne sont pas modifiées (copie à la création, P5 ultérieure).
**Impact si l'hypothèse est fausse** : Contrat de l'API de réordonnancement et isolement des projets existants.
**Réponse utilisateur** : _en attente_

### H-070 · P5-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 09:09
**Question** : Comment garantir un code PRJ-AAAA-NNNN annuel sans collision ni trou, alors que le schéma de référence ne prévoit aucune table de compteur ?
**Hypothèse retenue par défaut** : Implémenter IGenerateurCode (Infrastructure ou Repositories) par verrou transactionnel pg_advisory_xact_lock(hash du préfixe+année) puis max(NNNN)+1 sur projet.projet (codes supprimés logiquement inclus) dans la transaction de création : pas de nouvelle table, numérotation sans trou ; préfixe lu dans le paramètre projet.prefixe_code ; année = date du jour (IHorloge, fuseau Africa/Casablanca).
**Impact si l'hypothèse est fausse** : Unicité des codes projet en concurrence ; pas d'écart avec database/01-schema.sql.
**Réponse utilisateur** : _en attente_

### H-071 · P5-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 09:09
**Question** : Statut et entités d'un projet à sa création ; qui est le créateur quand c'est un délégataire ?
**Hypothèse retenue par défaut** : Le passage BROUILLON → statut final est immédiat à la création : créateur chef de service → EN_COURS, entité porteuse = son service ; directeur ou chef de division → EN_AFFECTATION, entité porteuse vide jusqu'à acceptation (P5-T03). chemin_entite = chemin de l'entité créatrice. Un délégataire crée au nom de l'entité déléguée (createur_id = délégataire, entité créatrice = entité déléguée, niveau = celui de cette entité) ; si l'utilisateur peut créer pour plusieurs entités, entiteId est obligatoire dans la requête, sinon déduit. Le chef de projet n'est pas désigné à la création.
**Impact si l'hypothèse est fausse** : Statut initial, périmètre et cascade d'affectation.
**Réponse utilisateur** : _en attente_

### H-072 · P5-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 09:20
**Question** : Un chef peut-il créer un projet directement au nom d'une entité subordonnée (ex. directeur pour un service) ?
**Hypothèse retenue par défaut** : Non : entités autorisées = entité dirigée + entités reçues par délégation active portant le droit peut_creer_projet ; autre EntiteId → 403 ; l'entité inférieure est atteinte par l'affectation en cascade (P5-T03).
**Impact si l'hypothèse est fausse** : Élargir ProjetService.Choisir via IDroitsService.PeutAsync si faux.
**Réponse utilisateur** : _en attente_

### H-073 · P5-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 09:24
**Question** : Qui agit à chaque transition, et quelle affectation est « active » ?
**Hypothèse retenue par défaut** : Entité détentrice = entité porteuse, sinon entité créatrice. Affecter : chef de l'entité détentrice ou délégataire au droit Affecter (IDroitsService), cible = enfant direct actif de type DIVISION ou SERVICE, aucune affectation EN_ATTENTE en cours ; la nouvelle affectation est active (precedente_id = affectation active précédente, désactivée). Accepter / renvoyer : chef de l'entité cible ou délégataire au droit Affecter sur elle. Accepter → entité porteuse = cible, chemin_entite = chemin de la cible, statut projet EN_COURS si la cible est un service, sinon reste EN_AFFECTATION. Renvoyer (motif obligatoire) → RENVOYEE, inactive ; le projet revient à l'entité source (porteuse/chemin de la source, ou porteuse vide et chemin créateur si la source est l'entité créatrice non encore porteuse), statut EN_AFFECTATION, et l'affectation acceptée précédente redevient active. Annuler : par l'émetteur, seulement EN_ATTENTE → ANNULEE, même retour qu'un renvoi. Réaffecter : par l'émetteur (motif obligatoire), d'une affectation EN_ATTENTE ou ACCEPTEE sans affectation descendante ultérieure : ancienne → ANNULEE, nouvelle EN_ATTENTE (precedente_id = ancienne) vers un autre enfant direct. Hors périmètre ou sans droit → 403 (404 si le projet est hors périmètre de lecture).
**Impact si l'hypothèse est fausse** : Machine à états de l'affectation, chemin de périmètre du projet.
**Réponse utilisateur** : _en attente_

### H-074 · P5-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 09:24
**Question** : Quel mécanisme pour les événements de domaine consommés en P9 ?
**Hypothèse retenue par défaut** : Mécanisme minimal en mémoire : records d'événements (ProjetAffecte, AffectationAcceptee, AffectationRenvoyee, AffectationAnnulee, ProjetReaffecte) dans Common ou Services, collectés pendant le cas d'usage et publiés après le commit à des gestionnaires enregistrés en DI (aucun en P5) ; pas de table outbox (pas dans le schéma de référence) ; l'historique passe par l'audit existant (intercepteur) et la chaîne precedente_id.
**Impact si l'hypothèse est fausse** : Contrat consommé par les notifications en P9 ; perte d'événement possible si le processus s'arrête entre commit et publication.
**Réponse utilisateur** : _en attente_

### H-075 · P5-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 09:46
**Question** : Comment le chef de l'entité cible voit-il un projet qu'on lui propose, tant que le chemin reste celui de la source ?
**Hypothèse retenue par défaut** : La règle de visibilité des projets (PerimetreRequetes) inclut aussi un projet ayant une affectation active EN_ATTENTE dont l'entité cible est dans le périmètre ; phases, tâches et tickets suivent. Après renvoi ou annulation, il n'est plus visible.
**Impact si l'hypothèse est fausse** : Élargissement contrôlé du périmètre de lecture ; à couvrir par la suite anti-fuite de P5-T06.
**Réponse utilisateur** : _en attente_

### H-076 · P5-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 09:46
**Question** : Un ancêtre (ex. directeur) peut-il agir sur une affectation à la place de l'entité détentrice ou cible ?
**Hypothèse retenue par défaut** : Non : seul le chef de l'entité exacte ou un délégataire portant le droit Affecter sur elle agit (403 sinon). Codes : cible invalide / même cible / statut projet incompatible → 422 ; état déjà changé ou double affectation → 409 ; cible inconnue ou motif manquant → 400. Réaffectation : precedente_id de la nouvelle = celui de l'ancienne (affectation acceptée ayant amené le projet à la source). Annulation sans motif. Événements dans Services/Projets/Evenements, publiés après commit ; un gestionnaire en échec est journalisé sans faire échouer la requête.
**Impact si l'hypothèse est fausse** : Droits d'action et codes HTTP de l'affectation ; emplacement des gestionnaires P9 (Services).
**Réponse utilisateur** : _en attente_

### H-077 · P5-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 09:51
**Question** : Qui gère l'équipe, quels agents sont admissibles (le schéma n'a aucune notion de prestataire), et quelle période compte pour le cumul des quotas ?
**Hypothèse retenue par défaut** : Gestion par le chef du service porteur ou son délégataire au droit Affecter, projet EN_COURS porté par un service (sinon 422 ; hors périmètre 404 ; autre acteur du périmètre 403). Admissibles : MEMBRE et CHEF_PROJET = agents actifs du service porteur ; OBSERVATEUR = tout agent actif (cas des prestataires et observateurs autorisés, faute de champ dédié). Désigner un chef de projet : doit être membre non observateur du projet ; il passe CHEF_PROJET, l'ancien redevient MEMBRE, projet.chef_projet_id mis à jour ; retirer le chef de projet le met à null. Avertissement de surcharge : somme des quota_pct des appartenances non supprimées de l'agent sur des projets non clôturés/archivés, dont la période chevauche celle du membre (dates nulles = ouvertes), > 100 → champ avertissement dans la réponse 200/201 ; les observateurs ne comptent pas. Retrait = suppression logique.
**Impact si l'hypothèse est fausse** : Règles d'équipe et calcul de charge ; les prestataires pourront être distingués plus tard.
**Réponse utilisateur** : _en attente_

### H-078 · P5-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 10:59
**Question** : Qui gère jalons et RAID, et comment est calculé le statut EN_RETARD ?
**Hypothèse retenue par défaut** : Lecture : tout utilisateur qui voit le projet (périmètre, sinon 404). Écriture : chef du service porteur ou de l'entité détentrice (EntitesAutoriseesAsync, droit Affecter), chef de projet et membres non observateurs du projet ; projets CLOTURE/ARCHIVE en lecture seule (422). Statut de jalon calculé à la lecture : ANNULE et ATTEINT (date_reelle renseignée) sont saisis ; sinon EN_RETARD si date_prevue < aujourd'hui (IHorloge), A_VENIR sinon — la colonne stockée est mise à jour à chaque écriture, la valeur renvoyée est toujours la valeur calculée. Phase optionnelle : doit appartenir au même projet (422 sinon). RAID : probabilité et impact obligatoires pour un RISQUE (400), 1..5 ; criticité = colonne générée en lecture seule ; responsable = agent actif membre du projet ou chef de l'entité détentrice (422 sinon) ; suppression logique.
**Impact si l'hypothèse est fausse** : Droits d'écriture du suivi projet et calcul du retard des jalons.
**Réponse utilisateur** : _en attente_

### H-079 · P5-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 11:18
**Question** : Comment articuler les politiques nommées avec la règle « hors périmètre = 404 », et quelle liste de projets tester alors qu'aucun endpoint de liste n'existe ?
**Hypothèse retenue par défaut** : Sur toute route portant {id} de projet, la visibilité (PeutVoirProjet, périmètre) est évaluée en premier et renvoie 404, quel que soit le profil ; les politiques de capacité (PeutCreerProjet, PeutAffecterDivision, PeutAffecterService, PeutGererEquipe) ne renvoient 403 qu'ensuite, pour un projet visible. Les politiques sont des gardes grossières par rôle hiérarchique ou délégation active portant le droit (directeur → division, chef de division → service, chef de service → équipe) ; les contrôles fins restent dans les cas d'usage. Ajout d'un GET api/projets paginé (PageDto, filtres statut/type/priorité/météo/entité) filtré par le périmètre, nécessaire au portefeuille de P5-T07 ; la suite anti-fuite parcourt tous les endpoints Projets découverts par réflexion/OpenAPI (un nouvel endpoint non couvert fait échouer le test). Appartenance à l'équipe = à la date du jour (dates de membre) pour les droits d'écriture du suivi.
**Impact si l'hypothèse est fausse** : Codes HTTP des refus et forme de l'API de liste du portefeuille.
**Réponse utilisateur** : _en attente_

### H-080 · P5-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 12:11
**Question** : Comment porter les capacités des politiques Projets, et dans quel ordre évaluer 403 de capacité et 404/422 des sous-ressources ?
**Hypothèse retenue par défaut** : Capacités posées comme rôles DROIT_CREER_PROJET, DROIT_AFFECTER_DIVISION, DROIT_AFFECTER_SERVICE, DROIT_GERER_EQUIPE calculés par IdentiteOrchestrator (entité dirigée + délégations actives portant le droit), visibles du front via /bff/user ; comme les autres rôles, ils sont figés à la connexion pour la session cookie (une délégation accordée ou expirée après la connexion n'est prise en compte qu'à la reconnexion ; les services refont le contrôle fin à jour). Sur un projet visible, le 403 de capacité passe avant les 404/422 des sous-ressources. Jalons/RAID sans garde de capacité (membres actifs autorisés, contrôle dans le service). GET api/projets trié par code, sans tri paramétrable.
**Impact si l'hypothèse est fausse** : Délai de prise en compte d'une nouvelle délégation côté gardes ; codes HTTP de certains refus.
**Réponse utilisateur** : _en attente_

### H-081 · P5-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 12:23
**Question** : Que contient la fiche projet en P5-T07, alors que les onglets équipe, jalons et RAID sont détaillés en P5-T09 et l'affectation en P5-T08 ?
**Hypothèse retenue par défaut** : P5-T07 livre le portefeuille (grille paginée filtrable sur GET api/projets, filtres dans l'URL), l'assistant de création en étapes (1 identification : intitulé, type actif, priorité, classification ; 2 cadrage : description, objectifs, périmètre, dates ; 3 entité, seulement si plusieurs entités possibles ; 4 récapitulatif avec les phases du modèle du type) et la fiche projet à onglets : Synthèse et Phases complètes ; Équipe, Jalons, RAID en lecture seule (listes simples, enrichies en P5-T09) ; Historique = journal d'audit du projet via un GET api/projets/{projetId}/historique filtré par le périmètre si l'audit le permet (ajouté à la table de cas de la suite anti-fuite), sinon la chaîne d'affectation en liste (la frise reste en P5-T08). Bouton « Nouveau projet » visible seulement avec le rôle DROIT_CREER_PROJET.
**Impact si l'hypothèse est fausse** : Découpage des pages entre P5-T07, T08 et T09.
**Réponse utilisateur** : _en attente_

### H-082 · P5-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 13:41
**Question** : Que couvre l'onglet Historique de la fiche projet, et quels libellés d'agents sont affichés ?
**Hypothèse retenue par défaut** : Historique = lignes de commun.historique dont la cible est le projet lui-même (pas ses phases, membres, jalons, RAID), 200 dernières au plus, sans pagination. Libellé d'agent ajouté seulement aux membres (AgentLibelle) ; chef de projet visible dans l'onglet Équipe, responsables RAID par id jusqu'à P5-T09. Étape Entité de l'assistant pilotée par GET api/projets/entites-creation (affichée à partir de 2 entités).
**Impact si l'hypothèse est fausse** : Portée de l'historique et lisibilité de la fiche ; à élargir si besoin.
**Réponse utilisateur** : _en attente_

### H-083 · P5-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 13:53
**Question** : Que contient la file « Projets à affecter » d'un chef, et où se placent les dialogues ?
**Hypothèse retenue par défaut** : Nouvel endpoint GET api/projets/a-affecter (filtré par le périmètre, ajouté à la table anti-fuite) renvoyant deux groupes pour l'utilisateur courant : « À accepter » = projets dont une affectation active EN_ATTENTE cible une entité au nom de laquelle il a le droit Affecter (dirigée ou déléguée) ; « À affecter » = projets EN_AFFECTATION détenus par une telle entité sans affectation en attente. Page /projets/a-affecter (lien de menu pour les rôles DROIT_AFFECTER_*/DROIT_GERER_EQUIPE). Dialogues affecter (cible parmi les sous-entités directes actives de l'entité détentrice, instructions, échéance, charge), accepter, renvoyer (motif obligatoire), et réaffecter/annuler depuis l'onglet Affectation de la fiche projet, qui affiche la frise de la chaîne d'affectation en ordre chronologique.
**Impact si l'hypothèse est fausse** : API et parcours de la file d'affectation.
**Réponse utilisateur** : _en attente_

### H-084 · P5-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 15:14
**Question** : Quelles actions d'affectation l'interface expose-t-elle, et avec quels libellés ?
**Hypothèse retenue par défaut** : AffectationDto expose AffecteParLibelle et ReponduParLibelle pour la frise. L'interface ne propose Réaffecter et Annuler que sur l'affectation EN_ATTENTE (le serveur accepte aussi la réaffectation d'une affectation acceptée, non exposée). Les motifs obligatoires sont signalés par un message de validation, sans bouton désactivé.
**Impact si l'hypothèse est fausse** : Parcours de réaffectation après acceptation à ajouter si besoin.
**Réponse utilisateur** : _en attente_

### H-085 · P5-T09
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-26 15:15
**Question** : Comment l'interface d'ajout d'équipe concilie « seuls les membres du service sont proposés » et les observateurs d'autres services autorisés par l'API (H-077) ?
**Hypothèse retenue par défaut** : Le dialogue d'ajout propose uniquement les agents actifs du service porteur (API agents P4 filtrée par l'entité porteuse), non déjà membres, avec rôle MEMBRE ou OBSERVATEUR, quota et dates ; l'ajout d'un observateur externe n'est pas exposé dans l'interface en P5 (l'API le permet). Désignation du chef de projet parmi les membres non observateurs. Avertissement de surcharge affiché tel que renvoyé par l'API. Jalons : liste + dialogue (phase optionnelle parmi les phases du projet, date prévue, date réelle, annulé) avec statut calculé en badge. RAID : registre filtrable par type/statut + matrice 5×5 probabilité (lignes, 5 en haut) × impact (colonnes) comptant les risques ouverts/en cours par cellule, couleur selon la criticité via les variables de la charte. Responsables RAID affichés par libellé (ajout côté API si nécessaire).
**Impact si l'hypothèse est fausse** : Parcours de constitution d'équipe et lisibilité de la matrice des risques.
**Réponse utilisateur** : _en attente_

### H-086 · P5-T09
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-27 07:56
**Question** : Comment le front décide-t-il d'afficher les boutons d'écriture de l'équipe, des jalons et du RAID ?
**Hypothèse retenue par défaut** : GET api/projets/{id} expose PeutEcrireSuivi et PeutGererEquipe calculés côté serveur par les mêmes prédicats que les services (pas de déduction par rôles). Filtre RAID côté client ; responsable RAID choisi parmi les membres et le chef de l'entité détentrice ; ajout d'observateur externe non exposé.
**Impact si l'hypothèse est fausse** : Une lecture supplémentaire par ouverture de fiche.
**Réponse utilisateur** : _en attente_

### H-087 · P5-T10
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-27 07:57
**Question** : Où vivent les tables Quartz, qu'est-ce qu'un projet « en attente d'affectation », qui est alerté et à quelle fréquence ?
**Hypothèse retenue par défaut** : Quartz.NET (AdoJobStore PostgreSQL, clustering désactivé) avec ses tables officielles qrtz_* dans un schéma dédié « quartz » créé par une migration EF (script SQL officiel Quartz pour PostgreSQL), hors du schéma métier de référence ; Quartz désactivable par configuration (désactivé dans la fabrique de tests d'intégration sauf test dédié). Job quotidien (heure paramétrable, défaut 07:00 Africa/Casablanca). En attente d'affectation = affectation active EN_ATTENTE dont date_affectation est antérieure de plus de alerte.delai_affectation_jours jours à aujourd'hui (IHorloge) ; chef concerné = responsable de l'entité cible (à défaut délégataire au droit Affecter) ; un événement de domaine AlerteNonAffectation par affectation concernée et par exécution (déduplication laissée aux notifications P9). Seuil strictement supérieur (6 jours > 5 → alerte ; 5 → aucune).
**Impact si l'hypothèse est fausse** : Schéma technique supplémentaire ; fréquence des alertes.
**Réponse utilisateur** : _en attente_

### H-088 · P6-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-27 15:38
**Question** : Quels éléments portent un workflow, comment est-il rattaché et qui l'administre ?
**Hypothèse retenue par défaut** : Workflows par type d'élément (TACHE, TICKET) dans le schéma planification d'après database/01-schema.sql et le MLD ; administration réservée aux chefs ; workflow valide = un statut initial unique et au moins un statut de catégorie TERMINE ; PeutTransiter(element, vers, utilisateur) vérifie transition déclarée puis rôle autorisé (rôle projet de l'utilisateur sur le projet de l'élément).
**Impact si l'hypothèse est fausse** : Modèle de données et règles de validation des workflows à ajuster.
**Réponse utilisateur** : _en attente_

### H-089 · P6-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-27 15:53
**Question** : Comment déterminer le rôle de l'utilisateur pour une transition réservée, et que signifie roles_autorises vide ?
**Hypothèse retenue par défaut** : Rôle = rôle dans membre_projet actif à la date du jour ; un non-membre (même chef hiérarchique) est refusé si la transition a des rôles restreints ; roles_autorises vide = autorisé à tous (périmètre contrôlé en amont) ; valeurs CHEF_PROJET, MEMBRE, OBSERVATEUR ; un seul statut initial (le second renvoie 409).
**Impact si l'hypothèse est fausse** : Un chef hiérarchique non membre ne pourrait pas faire une transition réservée au chef de projet.
**Réponse utilisateur** : _en attente_

### H-090 · P6-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-27 16:03
**Question** : Les transitions seedées réservées à CHEF_SERVICE, CHEF_DIVISION, DIRECTEUR (02-donnees-reference.sql l.85-97) ne correspondent à aucun role_projet : comment les honorer ?
**Hypothèse retenue par défaut** : Aucune modification du seed en P6-T01 ; PeutTransiter ne compare que role_projet (CHEF_PROJET, MEMBRE, OBSERVATEUR). À trancher quand les tâches et tickets branchent PeutTransiter (P6 suite) : réaligner le seed sur CHEF_PROJET ou accepter aussi les chefs hiérarchiques du périmètre.
**Impact si l'hypothèse est fausse** : Transitions seedées réservées aux chefs hiérarchiques infranchissables (ex. WF_VULNERABILITE QUALIFIEE vers RISQUE_ACCEPTE) tant que non tranché.
**Réponse utilisateur** : _en attente_

### H-091 · P6-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-27 16:03
**Question** : Qui gère les phases, que contiennent critères et livrables, et que devient une phase non vide à la suppression ?
**Hypothèse retenue par défaut** : Chef du service porteur ou délégataire (droit d'écriture au périmètre du projet) ; critères d'acceptation et livrables sont des textes/listes portés par la phase selon database/01-schema.sql ; ordres 1..n contigus recalculés dans une transaction à chaque création, déplacement ou suppression ; CHEVAUCHEMENT exige un pourcentage de chevauchement (400 sinon) ; suppression logique refusée (409) si la phase contient des tâches.
**Impact si l'hypothèse est fausse** : Règles d'accès et de suppression des phases à ajuster.
**Réponse utilisateur** : _en attente_

### H-092 · P6-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-28 08:56
**Question** : Statut de phase, paramètre Ordre, pourcentage de chevauchement et livrables : comportement exact ?
**Hypothèse retenue par défaut** : Statut A_VENIR à la création et non modifiable ici (transitions avec la validation de phase) ; Ordre de SaisiePhaseDto = position souhaitée à la création, ignoré à la modification (PUT .../ordre) ; pourcentage remis à null hors CHEVAUCHEMENT ; livrables en sous-ressource de la phase avec les mêmes droits ; contiguïté des ordres garantie par le service (pas de contrainte unique en base).
**Impact si l'hypothèse est fausse** : Écritures concurrentes sur les ordres non sérialisées par un verrou explicite ; statut de phase à ouvrir plus tard.
**Réponse utilisateur** : _en attente_

### H-093 · P6-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-28 09:40
**Question** : Quels niveaux de validation, quel paramétrage, comment mesurer l'avancement pour le chevauchement, et que devient le statut de phase ?
**Hypothèse retenue par défaut** : Circuit selon database/01-schema.sql et ../Documentation/04-mld.md (tables de validation de phase, tours) ; niveaux paramétrables (chef de service porteur, puis chef de division si activé) par la table parametre ; un tour par soumission, historisé et jamais écrasé (rejet motivé obligatoire, nouvelle soumission = tour n+1) ; statuts de phase A_VENIR, EN_COURS, SOUMISE, VALIDEE selon le schéma ; N+1 démarrable si mode SEQUENTIEL : N VALIDEE ; si CHEVAUCHEMENT p % : avancement de N (tâches terminées / total, ou 0 sans tâche) >= p ; avancement N+1 pris en compte dès qu'il atteint le seuil (60 % >= 50 %).
**Impact si l'hypothèse est fausse** : Règles de démarrage et de circuit à ajuster.
**Réponse utilisateur** : _en attente_

### H-094 · P6-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-28 10:07
**Question** : Statuts de phase, avancement du chevauchement, paramètre du niveau division, qui décide ?
**Hypothèse retenue par défaut** : Statuts du schéma A_VENIR, EN_COURS, EN_VALIDATION, VALIDEE, GELEE (pas de SOUMISE) ; avancement = colonne cache planif.phase.avancement_pct (mise à jour par la remontée ticket→tâche→phase, plus tard) comparée au pourcentage de la phase N+1 ; niveau 2 (chef de division) actif si le paramètre phase.validation_chef_division vaut vrai et si la phase est détenue par un SERVICE (paramètre non seedé, à créer par migration) ; décide qui a le droit Valider sur l'entité du niveau, jamais le soumetteur de son propre tour ; entité sans chef = 422.
**Impact si l'hypothèse est fausse** : Avancement toujours à 0 tant que la remontée n'existe pas ; niveau division inactif par défaut.
**Réponse utilisateur** : _en attente_

### H-095 · P6-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-28 11:41
**Question** : Format du WBS, unité d'estimation, hiérarchie des tâches, récurrence et droits ?
**Hypothèse retenue par défaut** : Selon database/01-schema.sql et ../Documentation/04-mld.md (table tache : parent, ordre, code_wbs, estimation_optimiste/probable/pessimiste, responsable, recurrence) ; WBS = ordre de la phase.position parmi les frères (« 2.3 » = phase 2, tâche 3 ; sous-tâches 2.3.1…), recalculé en transaction pour le sous-arbre à chaque création, déplacement ou suppression ; estimation PERT en heures arrondie à 0,1 h, avec O <= M <= P (400 sinon) ; responsable obligatoirement membre actif du projet (400 sinon) ; récurrence = règle simple (fréquence, intervalle, fin) stockée sans génération automatique ; mêmes droits d'écriture et verrou projet que les phases ; suppression refusée (409) si la tâche a des dépendances, tickets ou temps saisi.
**Impact si l'hypothèse est fausse** : Format du WBS et règles d'estimation à ajuster.
**Réponse utilisateur** : _en attente_

### H-096 · P6-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-28 12:10
**Question** : Sous-tâches, stockage de l'estimation PERT, statut initial et récurrence : conformité au schéma ?
**Hypothèse retenue par défaut** : planif.tache n'a pas de parent_id : pas de sous-tâches, WBS = ordre_phase.ordre_tache ; O et P stockés en charge_optimiste_h/charge_pessimiste_h, PERT arrondi à 0,01 h dans charge_estimee_h, M non stocké ; statut initial = statut initial du workflow TACHE par défaut (422 si absent) ; reste_a_faire_h initialisé à l'estimation ; récurrence RRULE stockée sans génération ; responsable membre actif non observateur.
**Impact si l'hypothèse est fausse** : Sous-tâches impossibles sans migration ; M non restituable.
**Réponse utilisateur** : _en attente_

### H-097 · P6-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-28 12:34
**Question** : Portée des dépendances, sémantique des 4 types avec délai, définition de « démarrer » et « terminé », stockage des dérogations ?
**Hypothèse retenue par défaut** : Selon database/01-schema.sql et ../Documentation/04-mld.md (tables dependance_tache et dérogation éventuelle) : dépendances entre tâches d'un même projet (même phase ou non) ; types FD (fin→début), DD, FF, DF avec délai en jours (peut être négatif = avance) ; cycle détecté par DFS sur le graphe du projet entier à chaque ajout/modification (422 « cycle »), auto-dépendance et doublon refusés ; démarrer une tâche = passage du statut de catégorie A_FAIRE à EN_COURS via le workflow de T01 ; terminé = catégorie TERMINE ; contrôle de démarrage évalué sur les types FD et DD (prédécesseur terminé / démarré) ; mode BLOQUANT ou SOUPLE porté par la dépendance (colonne du schéma) ; dérogation SOUPLE = justification obligatoire (400 sans), enregistrée (auteur, date, motif) et consultable.
**Impact si l'hypothèse est fausse** : Contrôle de démarrage pour FF/DF et stockage des dérogations à ajuster.
**Réponse utilisateur** : _en attente_

### H-098 · P6-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-28 12:57
**Question** : Sémantique de FF/DF et du délai, route de démarrage, modification du mode BLOQUANT/SOUPLE ?
**Hypothèse retenue par défaut** : FF et DF contraignent la fin du successeur : aucun effet au démarrage (contrôle à la clôture, plus tard) ; délai enregistré (négatif accepté), non contrôlé au démarrage, utilisé par le chemin critique (P6-T06) ; route dédiée POST taches/{id}/demarrage faute de changement de statut général ; mode projet.mode_ordonnancement lu mais non modifiable par un endpoint (à ajouter à la fiche projet) ; refus de transition par rôle renvoyé en 422.
**Impact si l'hypothèse est fausse** : Cycle de vie des statuts et choix du mode par l'utilisateur à compléter.
**Réponse utilisateur** : _en attente_

### H-099 · P6-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-28 13:13
**Question** : Unité de durée, calendrier, périmètre du calcul, persistance et déclenchement du recalcul ?
**Hypothèse retenue par défaut** : Selon database/01-schema.sql et ../Documentation/04-mld.md (colonnes de la tâche : dates prévues, marges, est_critique ; calendrier de P4 : jours ouvrés, fériés, absences) : durée d'une tâche en jours ouvrés = ceil(charge estimée / heures par jour du responsable ou paramètre par défaut) avec minimum 1 jour, jalon de durée 0 ; calendrier = jours ouvrés et fériés de l'organisation (CalendrierService de P4) ; les absences du responsable décalent les jours travaillables de cette tâche ; capacité = heures par jour paramétrées ; passes avant/arrière sur le DAG du projet (types FD/DD/FF/DF avec délai en jours ouvrés, négatif accepté) ; début au plus tôt = date de début du projet (ou de la phase) ; marge totale = tard - tôt, libre = min(ES successeurs) - EF ; est_critique = marge totale 0 ; recalcul déclenché par un service appelé sur modification de tâche/dépendance/glissement (avancement réel) avec persistance transactionnelle des dates prévues ; alerte au chef de projet par événement de domaine (glissement de la date de fin projet), notifications en P9. Algorithme CPM pur isolé (sans base) et testé sur 3 réseaux de référence calculés à la main.
**Impact si l'hypothèse est fausse** : Unités et règles calendaires du calcul à ajuster.
**Réponse utilisateur** : _en attente_

### H-100 · P6-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 08:58
**Question** : Autorité du CPM sur les dates, durée, absences, événement de glissement et fin de projet : règles exactes ?
**Hypothèse retenue par défaut** : Durée = charge estimée / temps.heures_par_jour au rythme du responsable, arrondie au jour ouvré supérieur, charge nulle = jalon de 0 jour ; absence complète = capacité 0 ce jour, demi-journée = moitié ; délai arrondi au jour ouvré entier ; origine = date de début du projet (422 au recalcul explicite sans origine, sans effet en cascade) ; le CPM écrase les dates prévues manuelles de T04 à chaque recalcul ; projet.date_fin_prevue non modifiée (cible), fin calculée = plus grande fin prévue des tâches ; événement FinProjetGlissee publié quand la fin recule (pas au premier calcul) vers le chef de projet, consommé en P9 ; FF/DF contraignent la fin du successeur (passe avant et arrière) ; déclenchement en cascade sur toute écriture de tâche/dépendance et au démarrage.
**Impact si l'hypothèse est fausse** : Dates saisies à la main écrasées ; versions xmin des tâches changent à chaque recalcul ; coût d'un second enregistrement par écriture.
**Réponse utilisateur** : _en attente_

### H-101 · P6-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 09:16
**Question** : Où et comment clôturer une tâche (opération absente), types de tickets et liens, rang, droits ?
**Hypothèse retenue par défaut** : Selon database/01-schema.sql et ../Documentation/04-mld.md (tables ticket, lien_ticket, fonction prochain_numero_ticket, type de ticket, workflow TICKET de T01) : numéro unique par projet via la fonction SQL atomique (verrou) ; statut initial = statut initial du workflow TICKET par défaut ; rang = ordre dans la tâche/backlog (entier, réordonnable) ; liens entre tickets (BLOQUE, DEPEND_DE, DUPLIQUE, LIE_A selon schéma) avec détection d'auto-lien et de doublon ; un ticket bloquant = ticket ouvert (catégorie non TERMINE) relié par un lien BLOQUE à la tâche ou marqué bloquant selon le schéma ; l'opération « terminer une tâche » (POST taches/{id}/cloture) est créée au minimum ici : passage à un statut de catégorie TERMINE via PeutTransiterAsync, 409 si un ticket bloquant est ouvert, date_fin_reelle posée ; droits d'écriture comme les tâches (PeutEcrireAsync) ; suppression logique.
**Impact si l'hypothèse est fausse** : Définition d'un ticket bloquant et de la clôture à ajuster ; cycle de vie des statuts de tâche à compléter plus tard.
**Réponse utilisateur** : _en attente_

### H-102 · P6-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 09:54
**Question** : Ticket bloquant, workflow du statut initial, clôture de tâche, lien BLOQUE, types de ticket : règles exactes ?
**Hypothèse retenue par défaut** : Ticket bloquant = est_bloquant vrai, non supprimé, catégorie de statut différente de TERMINE (REJETE ne bloque plus) ; les liens BLOQUE sont informatifs et n'interviennent pas dans la clôture ; statut initial = statut initial du workflow du type de ticket (type_ticket.workflow_id) ; numéro = {code projet}-T{n} via UPDATE ... RETURNING atomique sur projet.prochain_numero_ticket ; clôture POST taches/{id}/cloture (droits, 422 si déjà terminée, 409 avec liste des tickets bloquants, transition via PeutTransiterAsync, date_fin_reelle, recalcul CPM) ; la clôture ne touche pas avancement_pct ni reste_a_faire_h ; contrôle FF/DF à la clôture non implémenté ; le workflow TACHE seedé réserve EN_REVUE→TERMINEE aux rôles CHEF_SERVICE/CHEF_PROJET (voir H-090) donc un chef hiérarchique non membre reçoit 422 ; pas d'endpoint de liste des types de ticket.
**Impact si l'hypothèse est fausse** : Clôture possible avant un prédécesseur FF/DF ; avancement 0 % sur tâche terminée ; chef hiérarchique non membre bloqué par le seed (H-090).
**Réponse utilisateur** : _en attente_

### H-103 · P6-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 10:13
**Question** : Formules d'avancement, de charge et de reste à faire, pondération, et déclencheurs de la remontée ?
**Hypothèse retenue par défaut** : Selon database/01-schema.sql et ../Documentation/04-mld.md (colonnes cache de tâche, phase, projet : charge_estimee_h, reste_a_faire_h, avancement_pct) : tâche avec tickets : charge estimée = somme des charges des tickets non supprimés et non REJETE, reste à faire = somme des restes des tickets non terminés, avancement = (charge - reste) / charge pondéré par la charge (0 si charge nulle), ticket TERMINE = reste 0 ; tâche sans ticket : avancement 0 ou 100 selon la catégorie TERMINE du statut, charge estimée propre (T04) conservée ; phase = moyenne des avancements des tâches pondérée par leur charge estimée (moyenne simple si charges nulles), reste = somme ; projet = idem sur les phases ; recalcul de la chaîne ticket → tâche → phase → projet dans la même transaction et sous verrou projet à chaque création/modification/suppression/transition de ticket et clôture/modification de tâche ; pourcentage entre 0 et 100 arrondi à 0,01 ; aucune écriture hors périmètre ; mise à jour de avancement_pct de phase lue par le chevauchement (T03).
**Impact si l'hypothèse est fausse** : Les pourcentages affichés et le déclenchement du chevauchement dépendent de ces formules.
**Réponse utilisateur** : _en attente_

### H-104 · P6-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 10:40
**Question** : Où écrire la charge effective, que faire des tickets rejetés, et comment mettre à jour le cache du projet ?
**Hypothèse retenue par défaut** : Le schéma ne définit aucune formule. tache.charge_estimee_h (entrée du PERT/CPM) n'est jamais réécrit : seuls reste_a_faire_h et avancement_pct de la tâche sont écrits, la charge effective (tickets si présents) vit dans phase.charge_estimee_h et projet.charge_estimee_jh (heures / temps.heures_par_jour) ; tâche terminée = 100 % ; tâche sans ticket 0 % ; avec tickets (charge - reste) / charge, ou part de tickets terminés si aucune estimation ; phase et projet pondérés par la charge ; arrondi 0,01 ; les tickets rejetés (catégorie TERMINE) comptent comme terminés et gardent leur estimation ; cache du projet écrit par ExecuteUpdate (modifie_le/modifie_par et xmin du projet non maintenus par ce recalcul).
**Impact si l'hypothèse est fausse** : xmin du projet périmé après toute écriture de ticket/tâche (409 possible sur modification du projet par un client qui a lu avant) ; rejetés comptés comme terminés.
**Réponse utilisateur** : _en attente_

### H-105 · P6-T09
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 11:00
**Question** : Contenu d'une baseline, droits, limites, et définition de planifié / baseline / réel et des écarts ?
**Hypothèse retenue par défaut** : Selon database/01-schema.sql et ../Documentation/04-mld.md (tables baseline, baseline_tache ou équivalent) : une baseline = photo immuable d'un projet (libellé, date, auteur) avec, par tâche, dates prévues début/fin, charge estimée, marges, est_critique ; plusieurs baselines coexistent (pas d'unicité, éventuel plafond du schéma) ; immuable après création (seuls libellé/commentaire éditables, suppression logique réservée) ; création réservée aux droits d'écriture du suivi (comme phases/tâches) ; comparaison : par tâche écart de début, de fin (en jours ouvrés du calendrier) et de charge entre baseline et planifié (colonnes actuelles), réel = dates réelles et reste à faire ; agrégation par phase (écart de fin = max des fins, charge = somme) ; tâche créée ou supprimée depuis la baseline signalée (AJOUTEE / SUPPRIMEE) ; lecture ouverte à tout ce qui voit le projet.
**Impact si l'hypothèse est fausse** : Contenu figé et mode de calcul des écarts à ajuster.
**Réponse utilisateur** : _en attente_

### H-106 · P6-T09
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 12:07
**Question** : Que fige une baseline et peut-on la modifier ?
**Hypothèse retenue par défaut** : Dates prévues et charge par tâche seulement (schéma baseline_tache : marges/criticité non figées) ; baseline immuable, libellé compris (pas de PUT) ; création 422 si une tâche n'a pas de dates ou s'il n'y a aucune tâche
**Impact si l'hypothèse est fausse** : Marges/criticité dans la photo = 2 colonnes (schéma, MLD, EF, migration) ; PUT libellé à ajouter si voulu
**Réponse utilisateur** : _en attente_

### H-107 · P6-T09
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 12:08
**Question** : Comparer deux baselines entre elles ? Phase d'une tâche figée ?
**Hypothèse retenue par défaut** : Comparaison baseline vs planning actuel et réel uniquement ; écarts en jours ouvrés (CalendrierOuvre) ; la tâche est rattachée à sa phase actuelle
**Impact si l'hypothèse est fausse** : Paramètre avec= et colonne phase_id dans baseline_tache à ajouter plus tard
**Réponse utilisateur** : _en attente_

### H-108 · P6-T10
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 12:31
**Question** : Aucun endpoint « ma prochaine tâche » / « mes tickets » / liste des transitions autorisées d'un ticket n'existe : faut-il les ajouter ?
**Hypothèse retenue par défaut** : Ajouter les lectures minimales côté backend (GET api/moi/prochaine-tache, GET api/moi/tickets, transitions autorisées dans le DTO ticket ou endpoint dédié) dans le périmètre de T10 ; prochaine tâche = prête (dépendances satisfaites), affectée à l'utilisateur, la plus prioritaire puis date de début prévue
**Impact si l'hypothèse est fausse** : Petits ajouts backend avec tests anti-fuite ; règle de priorité modifiable
**Réponse utilisateur** : _en attente_

### H-109 · P6-T10
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 13:33
**Question** : Périmètre des lectures « moi », du Kanban et des fiches ?
**Hypothèse retenue par défaut** : transitions-autorisees ne filtre pas le droit d'écriture (403 au POST pour un observateur) ; prochaine tâche exige un projet EN_COURS, FD/DD seuls bloquants ; colonnes Kanban = statuts des workflows des tickets ; fiches en lecture seule (GUID sans libellé responsable/type), pas de création/édition de tâche ou ticket en T10
**Impact si l'hypothèse est fausse** : Contrôle d'écriture, filtre projet, libellés et formulaires à ajouter plus tard
**Réponse utilisateur** : _en attente_

### H-110 · P6-T11
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 14:54
**Question** : Que signifie déplacer une barre du Gantt quand les dates prévues sont calculées par le CPM ?
**Hypothèse retenue par défaut** : Le déplacement enregistre les dates (PUT tâche) puis le recalcul en cascade les recale sur le réseau : le déplacement ne tient que pour un projet sans date de début ; message « enregistrée ; le chemin critique la recale du … au … »
**Impact si l'hypothèse est fausse** : Pour qu'un déplacement soit conservé : contrainte « début au plus tôt » sur la tâche (colonne, évolution MoteurCpm), hors T11
**Réponse utilisateur** : _en attente_

### H-111 · P6-T11
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 14:55
**Question** : Jalons, RTL, interactions du Gantt/PERT ?
**Hypothèse retenue par défaut** : Jalon Gantt/PERT = tâche sans charge (les jalons de projet ne sont pas affichés) ; diagrammes toujours gauche→droite en arabe ; pas de bouton Recalculer, d'infobulle, de zoom PERT ni de clic barre → fiche ; Frappe Gantt 1.2.2 et Cytoscape 3.34.4 auto-hébergés dans wwwroot/lib
**Impact si l'hypothèse est fausse** : Évolutions UI ultérieures ; glisser réel navigateur non testé de bout en bout
**Réponse utilisateur** : _en attente_

### H-112 · P7-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 15:35
**Question** : Quels paramètres du temps et qui peut les administrer ?
**Hypothèse retenue par défaut** : Catégories d'activité (code, libellé, projet/hors projet, actif) et paramètres temps.heures_par_jour, seuils de saisie, administrés par le rôle admin existant ; désactivation = masquage à la saisie, historique intact (jamais de suppression physique)
**Impact si l'hypothèse est fausse** : Liste des paramètres et droits d'administration modifiables ensuite
**Réponse utilisateur** : _en attente_

### H-113 · P7-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 15:41
**Question** : Seuils de saisie et immutabilité des catégories ?
**Hypothèse retenue par défaut** : Seul temps.heures_par_jour est exposé (aucune clé de seuil au seed) ; code et est_projet immuables après création ; paramètres sans jeton de concurrence (dernier écrivain gagne)
**Impact si l'hypothèse est fausse** : Seuils (capacité hebdo, jours ouvrés) à exposer en P7-T02 si attendus
**Réponse utilisateur** : _en attente_

### H-114 · P7-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 15:43
**Question** : Règles de saisie de temps : qui saisit, quelles dates, concurrence et 24 h ?
**Hypothèse retenue par défaut** : Un agent saisit uniquement sur sa propre feuille (jamais pour autrui) ; feuille créée à la demande pour la semaine (lundi) de la date saisie ; date dans la semaine de la feuille ; agent = membre actif du projet (membre_projet) ; total/jour ≤ 24 h sous verrou de la feuille (concurrence) ; ticket doit appartenir à la tâche ; feuille SOUMISE/VALIDEE/VERROUILLEE en lecture seule, BROUILLON et REJETEE modifiables ; saisie sur projet clos refusée (422) ; périmètre : lecture de sa propre feuille seulement dans cette tâche
**Impact si l'hypothèse est fausse** : Règles ajustables ; soumission/validation traitées en T03, saisie pour autrui hors périmètre
**Réponse utilisateur** : _en attente_

### H-115 · P7-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 15:52
**Question** : Membre du projet évalué à quelle date ? Une saisie peut-elle changer de semaine ?
**Hypothèse retenue par défaut** : Appartenance au projet évaluée à la date de saisie (bornes membre_projet) ; GET feuille ne crée rien (brouillon virtuel), création à la première saisie ; verrou advisory (agent, semaine) ; PUT ne change pas de semaine (suppression+création) ; seules les saisies MANUEL sont écrites ; T03 doit réutiliser IFeuilleTempsRepository.VerrouillerAsync
**Impact si l'hypothèse est fausse** : Évaluer à la date du jour si la saisie rétroactive doit être permise
**Réponse utilisateur** : _en attente_

### H-116 · P7-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 15:57
**Question** : Où stocker le chronomètre en cours (aucune table dans le schéma) et comment arrondir ?
**Hypothèse retenue par défaut** : Nouvelle table temps.chronometre (agent_id unique actif, ticket_id/tache_id/projet_id/categorie_id, debut) ajoutée à 01-schema.sql, 04-mld.md, config EF et migration ; arrêt = création d'une saisie source CHRONO (chrono_debut/fin) arrondie au quart d'heure SUPÉRIEUR le plus proche (1 h 08 → 1,25 h), minimum 0,25 h, plafonnée 24 h/jour ; démarrer un second chronomètre arrête automatiquement le premier (saisie créée) ; chronomètre à cheval sur deux jours rattaché au jour de début ; arrêt refusé si la feuille n'est pas modifiable
**Impact si l'hypothèse est fausse** : Table et règle d'arrondi (supérieur vs plus proche) modifiables ; jour de rattachement à confirmer
**Réponse utilisateur** : _en attente_

### H-117 · P7-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 16:05
**Question** : Catégorie par défaut du chronomètre et chronomètre sur plusieurs jours ?
**Hypothèse retenue par défaut** : Catégorie par défaut = code DEVELOPPEMENT (422 si absente/inactive et aucune fournie) ; saisie rattachée au jour de début, un chronomètre > 24 h donne 422 à l'arrêt et reste actif (plafonnement/annulation à décider) ; refus d'arrêt = 422 et chronomètre conservé ; second démarrage réutilise la ligne chronomètre (index unique partiel) ; 61 tables (CLAUDE.md dit encore 60)
**Impact si l'hypothèse est fausse** : Ajouter plafonnement ou annulation ; mise à jour de CLAUDE.md par l'utilisateur
**Réponse utilisateur** : _en attente_

### H-118 · P7-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 16:08
**Question** : Qui valide, comment verrouille-t-on une période et que consolide le chef de division ?
**Hypothèse retenue par défaut** : Valideur = chef de l'entité de rattachement de l'agent à la date du lundi de la semaine (org.rattachement historisé, chef d'entité de type service) ou son délégataire actif à la date de l'action (org.delegation, droit de validation des temps), figé dans valideur_id à la soumission ; SOUMISE→VALIDEE|REJETEE (motif obligatoire, 400) ; REJETEE modifiable puis resoumise ; verrouillage de période = passage en VERROUILLEE de toutes les feuilles VALIDEE dont la semaine est dans [début, fin] par le chef de division/directeur du périmètre, irréversible côté API ; consolidation = lecture agrégée (heures par agent/service/projet/catégorie) des feuilles VALIDEE/VERROUILLEE du périmètre du chef de division ; un agent ne valide jamais sa propre feuille ; feuille vide non soumissible
**Impact si l'hypothèse est fausse** : Règles d'habilitation, déverrouillage et contenu de la consolidation à confirmer
**Réponse utilisateur** : _en attente_

### H-119 · P7-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 16:28
**Question** : Détails du circuit de validation : ancêtres, semaines charnières, périodes, traçabilité ?
**Hypothèse retenue par défaut** : Un chef au-dessus (division/direction) ou un délégataire peut aussi valider (sémantique DroitsService.PeutAsync Valider) ; semaine d'une mutation = rattachement couvrant le lundi ; verrouillage = semaines entièrement comprises dans la période, irréversible, sans verrou advisory par feuille (xmin protège) ; valideur_id = attendu à la soumission, acteur réel dans modifie_par/historique ; consolidation affiche les projets des saisies d'agents du périmètre ; motif de rejet effacé à la validation ; décision = 204 sans corps ; pas de pagination
**Impact si l'hypothèse est fausse** : Restreindre aux seuls chef de service+délégataire, inclure les semaines partielles, ajouter un déverrouillage ou une pagination si besoin
**Réponse utilisateur** : _en attente_

### H-120 · P7-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 16:34
**Question** : Formules : consommé, jour-homme, seuil d'alerte, reprévision de fin ?
**Hypothèse retenue par défaut** : Consommé = somme des saisies des feuilles VALIDEE+VERROUILLEE (projet/tâche/ticket) converties en jours-homme via temps.heures_par_jour ; estimé = charge estimée (heures) /heures_par_jour ; écart jours = consommé − estimé, % = consommé/estimé ; alerte quand consommé/estimé ≥ seuil (paramètre temps.seuil_alerte_consommation_pct, défaut 80, ajouté au seed) une seule fois par franchissement (pas de doublon), notification via le mécanisme d'alertes existant (P5-T10, Quartz) ; reprévision = date de fin projet recalculée par vélocité = consommé/avancement : reste_prévu = reste_à_faire / vélocité_réelle où vélocité = jours-homme d'avancement obtenus par jour ouvré écoulé depuis le début ; formule documentée dans le code et le test
**Impact si l'hypothèse est fausse** : Formule de reprévision et seuil par défaut modifiables ; tâches sans estimation exclues du %
**Réponse utilisateur** : _en attente_

### H-121 · P7-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 16:56
**Question** : Déduplication des alertes de charge, périmètre du calcul et planification du job ?
**Hypothèse retenue par défaut** : Nouvelle table temps.alerte_charge (type_element, element_id, active tant que le seuil est dépassé, supprimée logiquement au retour sous le seuil) pour une alerte par franchissement (62 tables) ; seuil = alerte.seuil_charge_consommee_pct (défaut 80) lu via le repository ; estimé/reste = tâches (phase/projet = somme), consommé projet inclut saisies sans tâche ; job quotidien 07:30 Africa/Casablanca (Jobs:HeureAlerteCharge) sur projets EN_COURS (N requêtes) ; reprévision: vélocité = réalisé/jours ouvrés écoulés, fin = aujourd'hui + reste/vélocité jours ouvrés, null si données insuffisantes ; destinataires : chef de projet + chef de l'entité détentrice, notification branchée en P9
**Impact si l'hypothèse est fausse** : Optimisation du job en gros volume, branchement notification (P9), formule de reprévision modifiable ; CLAUDE.md dit encore 60 tables (62 maintenant)
**Réponse utilisateur** : _en attente_

### H-122 · P7-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 17:10
**Question** : Définition de la charge affectée, de la capacité et des seuils de sur/sous-charge ?
**Hypothèse retenue par défaut** : Capacité d'un agent sur une période = jours ouvrés (CalendrierOuvre, fériés) − absences, × heures_par_jour (ou capacité hebdo de l'agent si définie, défaut temps.capacite_hebdo_defaut_h) ; charge affectée = reste à faire des tâches affectées (quota d'affectation si défini) répartie sur leurs dates prévues ; taux d'occupation = (charge affectée projet + temps hors projet saisi/validé) / capacité ; surcharge > 100 %, sous-charge < seuil paramétrable (défaut 50 %, alerte.* ou temps.*) ; agrégation service/division/direction par somme des charges et capacités (taux pondéré, pas moyenne des taux), limitée au périmètre hiérarchique
**Impact si l'hypothèse est fausse** : Seuils et pondération modifiables ; paramètres à ajouter au seed
**Réponse utilisateur** : _en attente_

### H-123 · P7-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 17:20
**Question** : Détails de la capacité, du hors-projet et du rattachement dans le plan de charge ?
**Hypothèse retenue par défaut** : Capacité = (jours ouvrés − fériés − absences, demi-journée 0,5) × capacité hebdo ÷ jours ouvrés/semaine ; capacité hebdo 0 = défaut paramétré ; quota_pct non appliqué (plafond par projet, charge en heures absolues) ; hors-projet = saisies est_projet=false des feuilles SOUMISE/VALIDEE/VERROUILLEE ; agent compté dans son rattachement actuel (pas celui de la période) ; tâches sans dates exclues et signalées par ligne ; capacité nulle → taux null ; fériés = calendrier global ; statuts sérialisés Ok/Surcharge/SousCharge ; seuils temps.seuil_sous_charge_pct (50) et temps.seuil_surcharge_pct (100) ajoutés par migration SeuilsOccupation ; pas de pagination
**Impact si l'hypothèse est fausse** : Plan de charge faussé pour agents mutés en cours de période ; quota à reprendre si voulu
**Réponse utilisateur** : _en attente_

### H-124 · P7-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 17:23
**Question** : Périmètre des pages temps de T07 et emplacement du widget chronomètre ?
**Hypothèse retenue par défaut** : Pages : /temps (grille hebdomadaire lignes = tâches/tickets saisis + lignes hors projet, colonnes lun→dim, totaux jour/semaine, soumission), widget chronomètre dans la barre d'application (démarrer depuis un ticket/fiche, arrêter), /temps/validation (file des feuilles SOUMISE du périmètre du valideur, détail, valider/rejeter avec motif obligatoire, verrouillage de période et consolidation pour chef de division/direction si l'API l'autorise) ; contrôle > 24 h/jour côté client avant envoi (le serveur reste l'autorité) ; pas de page plan de charge/synthèse dans T07 (hors énoncé)
**Impact si l'hypothèse est fausse** : Pages plan de charge, synthèse et consolidation avancée à prévoir ailleurs (P8)
**Réponse utilisateur** : _en attente_

### H-125 · P7-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 17:32
**Question** : Lignes de grille, cibles de saisie, droits de verrouillage et catégorie du chrono côté front ?
**Hypothèse retenue par défaut** : Grille = lignes issues des saisies existantes + ajout par dialogue ; cibles = mes tickets et tâches des projets concernés (pas d'endpoint « mes tâches », chargement lourd possible sur gros projet) ; carte verrouillage/consolidation affichée seulement si GET consolidation ≠ 403, sans confirmation avant verrouillage ; chrono démarré sans catégorie (défaut serveur) ; contrôles client 24 h/jour, 0,01–24 h, cible obligatoire en catégorie projet (validateurs partagés non réutilisés) ; bouton chrono dans Mes tickets (pas dans fiche ticket/Kanban) ; widget silencieux si serveur injoignable
**Impact si l'hypothèse est fausse** : Endpoint « mes tâches », confirmation de verrouillage, lignes préremplies et bouton chrono dans le Kanban à ajouter si voulus
**Réponse utilisateur** : _en attente_

### H-126 · P7-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 17:33
**Question** : Comment obtenir agents × semaines et le filtre par compétence avec l'API de T06 ?
**Hypothèse retenue par défaut** : Carte de chaleur = un appel plan-de-charge niveau=agent par semaine affichée (≤ 12 semaines, appels parallèles limités) ; couleur par statut renvoyé (Ok/Surcharge/SousCharge) + intensité du taux, classe « surcharge » dès taux > seuil (120 % = surcharge) ; filtre entité via entiteId, filtre compétence côté client à partir des compétences d'agents (API Organisation existante) ; alternative tabulaire accessible (taux en texte, pas couleur seule) ; aucune modification backend sauf nécessité démontrée
**Impact si l'hypothèse est fausse** : Un paramètre competenceId et un mode multi-semaines côté API seraient plus efficaces en gros volume
**Réponse utilisateur** : _en attente_

### H-127 · P7-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-29 18:33
**Question** : Seuil de surcharge côté front, filtre compétence, total par entité ?
**Hypothèse retenue par défaut** : Classe surcharge/sous-charge/normale dérivée du Statut renvoyé par l'API (seuil serveur), pas relu côté front ; filtre compétence = recherche d'agents (pages de 200) avec competenceId puis filtrage client ; sélecteur d'entités limité au périmètre ; 4 appels parallèles max, 4/8/12 semaines ; échec partiel signalé ; ligne de total par entité non faite
**Impact si l'hypothèse est fausse** : Pagination et total par entité à ajouter en gros volume ; un paramètre multi-semaines côté API serait plus efficace
**Réponse utilisateur** : _en attente_

### H-128 · P8-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:28
**Question** : Seuil de risque critique ?
**Hypothèse retenue par défaut** : criticité (probabilité × impact) ≥ 15 sur 25, constante dans le code
**Impact si l'hypothèse est fausse** : changer une constante ou en faire un paramètre
**Réponse utilisateur** : _en attente_

### H-129 · P8-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:28
**Question** : Définition de retard et dépassement ?
**Hypothèse retenue par défaut** : retard = projet non clos/archivé dont la fin prévue est passée sans fin réelle, ou ayant une tâche non terminée échue ; dépassement = consommé > estimé (>0), écart = consommé − estimé
**Impact si l'hypothèse est fausse** : la liste des retards change
**Réponse utilisateur** : _en attente_

### H-130 · P8-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:28
**Question** : Affectations en attente et délais ?
**Hypothèse retenue par défaut** : projet visible et entité cible dans le périmètre ; délais agrégés par entité cible en jours calendaires, ANNULEE exclues ; un projet renvoyé compte pour l'entité qui l'a renvoyé
**Impact si l'hypothèse est fausse** : les délais changent
**Réponse utilisateur** : _en attente_

### H-131 · P8-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:28
**Question** : Occupation et projets non affectés ?
**Hypothèse retenue par défaut** : occupation reprise du plan de charge P7-T06 (non recalculée) ; projets non affectés couverts par les affectations en attente et la file P5 ; déploiements récents reportés à P13 ; DTO/orchestrateurs/contrôleurs /api/reporting laissés à P8-T02..T05
**Impact si l'hypothèse est fausse** : ajouter une requête ou commencer P8-T02 par ces couches
**Réponse utilisateur** : _en attente_

### H-132 · P8-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:38
**Question** : Projets non affectés du tableau de bord ?
**Hypothèse retenue par défaut** : affectations en attente de réponse (entité cible, jours d'attente), brouillons exclus
**Impact si l'hypothèse est fausse** : changer la requête et le DTO
**Réponse utilisateur** : _en attente_

### H-133 · P8-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:38
**Question** : Entité racine du comparatif Directeur ?
**Hypothèse retenue par défaut** : direction dirigée par le Directeur, divisions = sous-entités directes ; autre rôle → 403 (un Directeur par délégation serait refusé)
**Impact si l'hypothèse est fausse** : ouvrir aux délégataires
**Réponse utilisateur** : _en attente_

### H-134 · P8-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:38
**Question** : Jalons du tableau de bord ?
**Hypothèse retenue par défaut** : carte = tous les jalons à 90 jours ; liste filtrée sur l'horizon 30/60/90
**Impact si l'hypothèse est fausse** : filtrage à déplacer dans le service
**Réponse utilisateur** : _en attente_

### H-135 · P8-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:38
**Question** : Charges et route ?
**Hypothèse retenue par défaut** : conversion heures → jours-homme dans le mapper (heures_par_jour) ; cumul des retards sans les dépassements de charge ; route /portefeuille (entrée de menu existante)
**Impact si l'hypothèse est fausse** : modifier mapper ou route
**Réponse utilisateur** : _en attente_

### H-136 · P8-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:41
**Question** : Projets à affecter et charge par service du chef de division ?
**Hypothèse retenue par défaut** : affectations en attente de réponse dans son périmètre (widget Projets non affectés) ; comparatif des services en j-h (estimé, consommé, reste, écart) avec graphique ; widget comparatif garde l'id technique 'divisions'
**Impact si l'hypothèse est fausse** : ajouter un widget ou une requête dédiée
**Réponse utilisateur** : _en attente_

### H-137 · P8-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:41
**Question** : Un Directeur peut-il consulter le tableau de division ?
**Hypothèse retenue par défaut** : non, politique réservée à CHEF_DIVISION (le Directeur a son tableau) ; traductions ar/en des 8 clés à relire
**Impact si l'hypothèse est fausse** : ajouter le rôle Directeur et choisir la division
**Réponse utilisateur** : _en attente_

### H-138 · P8-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:49
**Question** : Tâche bloquée / critique ?
**Hypothèse retenue par défaut** : bloquée = au moins un ticket EstBloquant non terminé ; critique = EstCritique (chemin critique) ; liste = union
**Impact si l'hypothèse est fausse** : changer le prédicat de TachesBloqueesOuCritiquesAsync
**Réponse utilisateur** : _en attente_

### H-139 · P8-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:49
**Question** : Équipe à constituer ?
**Hypothèse retenue par défaut** : projet EnCours sans MembreProjet actif à la date de référence ; Brouillon et EnAffectation exclus
**Impact si l'hypothèse est fausse** : ajuster le filtre sur Statut
**Réponse utilisateur** : _en attente_

### H-140 · P8-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:49
**Question** : Charge par agent et feuilles à valider ?
**Hypothèse retenue par défaut** : charge = reste à faire (j-h) des tâches non terminées dont l'agent est responsable, agents actifs du service chef inclus, sans comparaison à la capacité ; feuilles = Soumise des agents du périmètre hors celles de l'acteur, attente depuis la soumission
**Impact si l'hypothèse est fausse** : ajouter la comparaison à la capacité
**Réponse utilisateur** : _en attente_

### H-141 · P8-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:57
**Question** : Quel rôle porte la politique du tableau Agent ?
**Hypothèse retenue par défaut** : rôle AGENT ajouté au claim de tout agent sans entité dirigée (délégataire ou non) ; Moi.Roles n'est plus vide pour un simple agent (4 assertions AuthDevTests adaptées) ; les chefs n'ont pas ce menu et reçoivent 403
**Impact si l'hypothèse est fausse** : revoir tout contrôle supposant 'aucun rôle = agent simple'
**Réponse utilisateur** : _en attente_

### H-142 · P8-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 08:58
**Question** : Prochaine tâche, échéances, temps de la semaine ?
**Hypothèse retenue par défaut** : prochaine = première tâche ouverte triée par priorité décroissante puis fin prévue puis WBS ; échéances = tâches et tickets en retard ou à 14 jours max ; temps de la semaine = toutes saisies lundi-dimanche quel que soit le statut de feuille ; tri de priorité en mémoire (priorité stockée en texte)
**Impact si l'hypothèse est fausse** : paramétrage ou tri à ajuster
**Réponse utilisateur** : _en attente_

### H-143 · P8-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 09:05
**Question** : Portée du filtre ?entite ?
**Hypothèse retenue par défaut** : le filtre s'applique à tout le tableau (projets, alertes, comparatif), périmètre réduit à l'entité sans jamais l'élargir ; entité inconnue ou hors périmètre → 403 au message identique ; chef de division sur sa propre division = vue sans filtre
**Impact si l'hypothèse est fausse** : filtrer le comparatif seul demande un changement mineur
**Réponse utilisateur** : _en attente_

### H-144 · P8-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 09:05
**Question** : Niveaux du fil d'Ariane ?
**Hypothèse retenue par défaut** : le tableau s'arrête à Direction → Division → Service ; Projet, Phase, Tâche, Ticket, Agent fournis par le composant générique FilAriane mais non branchés (pages sans fil)
**Impact si l'hypothèse est fausse** : brancher les liens projets et agents, hors périmètre de la tâche
**Réponse utilisateur** : _en attente_

### H-145 · P8-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 09:12
**Question** : Versions des bibliothèques d'export et licences ?
**Hypothèse retenue par défaut** : ClosedXML 0.105.0 (MIT) + PDFsharp-MigraDoc 6.2.4 (MIT, net10.0) ; PdfPig 0.1.16 (Apache 2.0) dans le projet de test seulement ; ClosedXML tire SixLabors.Fonts 1.0.0 sous Six Labors Split License (Apache 2.0 pour usage open source) : licence à faire valider ; System.Security.Cryptography.Pkcs transitif (CVE NU1902/NU1903) relevé en référence directe 10.0.13
**Impact si l'hypothèse est fausse** : changer les versions dans Directory.Packages.props ; retirer la référence Pkcs quand PDFsharp sera corrigé
**Réponse utilisateur** : _en attente_

### H-146 · P8-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 09:12
**Question** : Polices du PDF ?
**Hypothèse retenue par défaut** : PDFsharp core n'a pas de police par défaut : polices système sous Windows, sinon Liberation Sans/DejaVu Sans lues dans /usr/share/fonts (Geist woff2 illisible) ; non testé sous Linux, l'image Docker devra installer fonts-liberation ou fonts-dejavu-core, sans police l'export PDF échoue avec erreur explicite
**Impact si l'hypothèse est fausse** : export PDF indisponible sous Docker sans police
**Réponse utilisateur** : _en attente_

### H-147 · P8-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 09:13
**Question** : Langue, logo et nom de fichier des exports ?
**Hypothèse retenue par défaut** : titres et colonnes en français côté serveur (boutons front en 3 langues) ; logo générique = sigle de l'entité (3 initiales max) sur fond bleu, entité = dernier élément du fil (Directeur/Division) ou 'Service'/'Agent' ; fichier nommé rapport-{type}.{ext} par le front
**Impact si l'hypothèse est fausse** : paramètre de culture au mapper ; logos officiels à remplacer (H-007)
**Réponse utilisateur** : _en attente_

### H-148 · P8-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 09:20
**Question** : Destinataires des rapports planifiés ?
**Hypothèse retenue par défaut** : responsable actif de chaque entité seulement (ni délégataires ni intérimaires), périmètre calculé pour lui avec ses délégations actives ; rapport selon le niveau de l'entité
**Impact si l'hypothèse est fausse** : ajouter les délégataires : une requête de plus
**Réponse utilisateur** : _en attente_

### H-149 · P8-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 09:20
**Question** : Contenu, cadence et configuration SMTP ?
**Hypothèse retenue par défaut** : corps HTML = sections du tableau de bord du rôle + Excel en pièce jointe (pas de PDF) ; cron Jobs:CronRapportHebdomadaire (0 0 8 ? * MON) et Jobs:CronRapportMensuel (0 0 8 1 * ?) à 08:00 Africa/Casablanca ; Courriel:DossierEml en développement sinon SMTP BCL (Courriel:Hote/Port/Ssl/Utilisateur/MotDePasse/Expediteur via variables Courriel__*), rien configuré par défaut ; clés à reporter dans la documentation de déploiement
**Impact si l'hypothèse est fausse** : sans Courriel:Hote en production aucun rapport ne part
**Réponse utilisateur** : _en attente_

### H-150 · P8-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 09:20
**Question** : Chef sans e-mail ou en erreur SMTP ?
**Hypothèse retenue par défaut** : échec journalisé (id du chef et type d'exception, sans adresse) et ignoré, sans nouvelle tentative avant la prochaine échéance ; aucun envoi SMTP réel testé
**Impact si l'hypothèse est fausse** : ajouter une reprise
**Réponse utilisateur** : _en attente_

### H-151 · P9-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 09:33
**Question** : Éléments commentables et mentions ?
**Hypothèse retenue par défaut** : projet, phase, tâche, ticket (DIAGRAMME ajouté avec la modélisation) ; mention = @matricule analysé dans le texte, sans table ; mention d'un agent non membre = simple texte sans événement ni erreur ; événement AgentMentionne seulement pour un agent actif membre du projet, hors auteur
**Impact si l'hypothèse est fausse** : une table commun.mention serait un changement de schéma ; 422 si mention invalide
**Réponse utilisateur** : _en attente_

### H-152 · P9-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 09:33
**Question** : Droits et concurrence sur les commentaires ?
**Hypothèse retenue par défaut** : seul l'auteur modifie ou supprime (403) ; suppression logique en cascade des réponses ; dernier écrit gagne (pas de Version) ; Profondeur = 0 dans les réponses POST/PUT, calculée seulement au GET ; hors périmètre ou absent = 404 indistinguable
**Impact si l'hypothèse est fausse** : ajouter modération ou jeton de concurrence
**Réponse utilisateur** : _en attente_

### H-153 · P9-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 09:42
**Question** : Droits de suppression et conservation des fichiers ?
**Hypothèse retenue par défaut** : seul l'auteur du téléversement supprime (403 pour un autre) ; suppression logique, le fichier reste sur disque (pas de purge ni de balayage d'orphelins si la transaction échoue après écriture)
**Impact si l'hypothèse est fausse** : ajouter l'accès du chef de projet ou une purge différée
**Réponse utilisateur** : _en attente_

### H-154 · P9-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 09:42
**Question** : Extensions, taille et contrôle du contenu ?
**Hypothèse retenue par défaut** : liste blanche par défaut pdf, doc(x), xls(x), ppt(x), odt, ods, txt, csv, png, jpg, jpeg, gif, zip, md ; 25 Mo ; section PiecesJointes (PiecesJointes__*), dossier par défaut LocalApplicationData/Gprojet/pieces-jointes hors wwwroot ; type MIME déduit de l'extension ; extension seule contrôlée (pas de magic bytes) ; seule la première partie fichier est lue ; IAnalyseurFichier neutre par défaut (H-008, risque en production sans antivirus)
**Impact si l'hypothèse est fausse** : changer la configuration ou brancher ClamAV
**Réponse utilisateur** : _en attente_

### H-155 · P9-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 10:15
**Question** : Table des préférences de notification ?
**Hypothèse retenue par défaut** : ajout de commun.preference_notification (agent_id, type, est_active, audit, unique partiel (agent_id,type)), défaut tout actif ; schéma passé à 63 tables : database/01-schema.sql, 04-mld.md, migration 20261030094537_NotificationPreferences, et CLAUDE.md modifié par l'exécuteur (60 → 63 tables, à relire)
**Impact si l'hypothèse est fausse** : changement de schéma et de documentation
**Réponse utilisateur** : _en attente_

### H-156 · P9-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 10:15
**Question** : Package SignalR client ?
**Hypothèse retenue par défaut** : Microsoft.AspNetCore.SignalR.Client 10.0.13 (MIT) dans Directory.Packages.props pour le front et les tests ; test SignalR en long polling (le serveur de test n'ouvre pas de WebSocket)
**Impact si l'hypothèse est fausse** : retirer le package et passer au polling
**Réponse utilisateur** : _en attente_

### H-157 · P9-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 10:15
**Question** : Destinataires, textes, liens, résumé ?
**Hypothèse retenue par défaut** : une seule personne concernée par notification (titulaire, pas le délégataire), acteur jamais notifié, type désactivé = ni diffusion ni mail ; textes stockés en français, libellés de type localisés ; liens /projets/a-affecter ou /projets/{id}[/planification] à vérifier ; résumé quotidien 07:45 Africa/Casablanca (Jobs:HeureResumeNotifications), 20 lignes max, tous les non lus sans limite de date ; pas de déduplication des AlerteNonAffectation
**Impact si l'hypothèse est fausse** : rédaction côté front, délégataires, filtre de date du résumé
**Réponse utilisateur** : _en attente_

### H-158 · P9-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 12:52
**Question** : Bouton S'abonner dans le front ?
**Hypothèse retenue par défaut** : non, front laissé en suivi : il faudrait AbonnementsApiClient, service, composant, textes 3 langues et tests bUnit (back prêt : GET /api/abonnements, PUT/DELETE /api/abonnements/{Projet|Phase|Tache|Ticket}/{cibleId})
**Impact si l'hypothèse est fausse** : environ une demi-journée de front restant
**Réponse utilisateur** : _en attente_

### H-159 · P9-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 12:52
**Question** : Quels changements de statut notifient les abonnés ?
**Hypothèse retenue par défaut** : phase validée/rejetée, ticket transité, tâche démarrée/terminée (nouvel événement StatutElementModifie), projet seulement sur AffectationAcceptee ; renvois, annulations et réaffectations ne notifient pas ; abonné déjà destinataire direct non doublé ; si le destinataire direct a désactivé son type l'abonné ne reçoit pas non plus ; recalcul du périmètre par abonné à chaque événement
**Impact si l'hypothèse est fausse** : ajouter des cas dans ChangementDeStatut ; optimisation si beaucoup d'abonnés
**Réponse utilisateur** : _en attente_

### H-160 · P9-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 12:52
**Question** : Abonnements d'un élément supprimé et comparateur de schéma ?
**Hypothèse retenue par défaut** : abonnements non purgés (cible_id sans FK, ligne orpheline inoffensive) ; scripts/comparer-schema.py modifié pour exclure le schéma quartz (315 écarts préexistants depuis P5-T10, tables absentes de 01-schema.sql) afin d'obtenir 0 écart ; alternative : ajouter les tables quartz à 01-schema.sql
**Impact si l'hypothèse est fausse** : à valider par l'utilisateur ; 03-tests-integrite.sql ne couvre pas le schéma commun
**Réponse utilisateur** : _en attente_

### H-161 · P9-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 13:01
**Question** : Politique de l'endpoint de vérification de chaîne ?
**Hypothèse retenue par défaut** : politique existante Administration (Directeur ou ResponsableEntite, seule politique d'administration du projet), donc un chef de service peut lancer la vérification ; la réponse ne contient que ids, positions et empreintes ; PolitiqueEstDirecteur si réservé aux Directeurs
**Impact si l'hypothèse est fausse** : changer la politique du contrôleur
**Réponse utilisateur** : _en attente_

### H-162 · P9-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 13:01
**Question** : Limites de la frise et de la chaîne ?
**Hypothèse retenue par défaut** : frise d'un ticket modifié 3 fois = 4 entrées (1 création + 3 modifications), sans pagination ; suppression de la toute dernière ligne non détectable par la chaîne seule (ancrage de la dernière empreinte hors base à prévoir) ; champs sensibles masqués par liste de refus (garde défensive) ; front non livré (panneau de frise à faire sur les pages projet/phase/tâche/ticket)
**Impact si l'hypothèse est fausse** : ancrage externe, pagination, front de suivi
**Réponse utilisateur** : _en attente_

### H-163 · P10-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 13:51
**Question** : Versions de modèle et cycle de statut ?
**Hypothèse retenue par défaut** : une version = nouveau modèle vide du projet numéroté dernier+1 en BROUILLON, sans copie profonde ; seul un modèle BROUILLON est modifiable (422 sinon) ; statut en lecture seule, cycle BROUILLON/EN_VALIDATION/VALIDE/FIGE à livrer plus tard
**Impact si l'hypothèse est fausse** : endpoint de duplication et de changement de statut à ajouter
**Réponse utilisateur** : _en attente_

### H-164 · P10-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 13:51
**Question** : Droits d'écriture sur la modélisation ?
**Hypothèse retenue par défaut** : écriture = droit d'écriture du suivi de projet (ISuiviProjetService.PeutEcrireAsync : chef de l'entité détentrice ou délégataire, chef de projet, membres non observateurs) ; observateur lit mais reçoit 403 à l'écriture ; projet clos ou archivé = 422 ; lecture = PeutVoirProjet, hors périmètre = 404 ; pas de rôle modélisation séparé
**Impact si l'hypothèse est fausse** : créer un rôle dédié
**Réponse utilisateur** : _en attente_

### H-165 · P10-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 13:51
**Question** : Règles de validation ajoutées au-delà du SQL ?
**Hypothèse retenue par défaut** : unicité de nom_technique d'association dans le modèle, du nom d'index dans l'entité, du nom de paramètre dans la méthode, des valeurs entières d'une énumération ; valeur entière obligatoire en stockage ENTIER et interdite en TEXTE ; paramètre obligatoire ne suit pas un optionnel ; association réflexive = même entité sur au moins 2 pattes, rôle snake_case distinct exigé sur toutes ses pattes (donc rôle à poser avant de la rendre réflexive) ; attribut libellé désigné seulement à la modification ; sgbd_cible non exposé
**Impact si l'hypothèse est fausse** : assouplir ExigerRolesSiReflexive ou retirer une règle
**Réponse utilisateur** : _en attente_

### H-166 · P10-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 13:55
**Question** : Les routes de modélisation sont-elles couvertes par la table anti-fuite ?
**Hypothèse retenue par défaut** : non : AntiFuiteProjetsTests.Endpoints() ne retient que le namespace Controllers.Projets et la liste ControleursPhases ; les routes api/projets/{projetId}/modeles/... sont protégées par PeutVoirProjet et par ModelisationApiTests.Perimetre_ (404 sur 14 URL de lecture et en écriture avec un vrai modèle) mais échappent à la table de profils ; à ajouter à l'anti-fuite dans une tâche ultérieure de P10
**Impact si l'hypothèse est fausse** : une régression de périmètre sur ces routes ne serait attrapée que par ModelisationApiTests
**Réponse utilisateur** : _en attente_

### H-167 · P10-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 14:11
**Question** : Sens de identifiant et de libellé requis ?
**Hypothèse retenue par défaut** : règle 1 : au moins un attribut est_identifiant sur la racine de la hiérarchie (entités ENTITE/REFERENTIEL ; VALEUR et INTERFACE exclues ; un identifiant UUID nommé id se confond avec la clé primaire) ; règle 6 (AVERTISSEMENT) : libellé requis pour une entité REFERENTIEL ou référencée par une FK ou une table d'association, libellé hérité accepté
**Impact si l'hypothèse est fausse** : règle 1 sans objet si l'id technique implicite suffit ; gravité ou périmètre de la règle 6 à ajuster
**Réponse utilisateur** : _en attente_

### H-168 · P10-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 14:11
**Question** : Dérivation des noms MLD du contrôle de conflits ?
**Hypothèse retenue par défaut** : tables schema_bd.nom_technique, héritage selon la stratégie de la racine (TPH par défaut, TPT, TPC), colonnes techniques id/xmin/audit/suppression logique, FK = (rôle de la patte référencée ou nom de l'entité)_id placée côté patte max 1 (en 1-1 côté min 1 sinon 2e patte), table d'association dans le schéma de l'entité de la 1re patte, attributs calculés sans colonne ; le générateur P11 devra reprendre exactement cette dérivation
**Impact si l'hypothèse est fausse** : faux positifs ou conflits manqués
**Réponse utilisateur** : _en attente_

### H-169 · P10-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 14:11
**Question** : Cardinalités, cycles et modèle de la plateforme ?
**Hypothèse retenue par défaut** : seuls card_min hors {0,1} et binaire (1,1)-(1,1) signalés (la base rend les cardinalités manquantes impossibles) ; cycle d'héritage refusé en 422 par l'API donc injecté en SQL dans le test ; aucune définition du modèle de la plateforme dans le dépôt : modèle représentatif construit dans le test via l'API T01 (agent, entité organisationnelle réflexive, projet, membre_projet N-N porteuse, phase, tâche, ticket) ; à rejouer sur le vrai modèle saisi au bootstrapping ; route coherence non couverte par l'anti-fuite (H-166) ; Mapping dépend désormais de Services (record DefautCoherence)
**Impact si l'hypothèse est fausse** : règles à ajouter ; rejouer le contrôle sur le vrai modèle
**Réponse utilisateur** : _en attente_

### H-170 · P10-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 14:39
**Question** : Règles R8, R10 et R1 de la transformation ?
**Hypothèse retenue par défaut** : R8 : composition = CASCADE, agrégation = SET NULL, simple/polymorphe = association.regle_suppression (RESTRICT par défaut), SET NULL sur colonne NOT NULL devient RESTRICT ; R10 TPH : colonne discriminant varchar(63) NOT NULL + CHECK IN des entités concrètes, créée seulement si la racine a des sous-entités, colonnes des sous-entités toujours nullables ; TPT : sous-table = id (PK, FK CASCADE) + ses attributs/FK, audit et suppression logique dans la racine ; TPC : colonnes techniques selon l'entité concrète ; R1 : id UUID = PK, autre identifiant NOT NULL UNIQUE, avec_concurrence sans colonne (xmin), noms de contraintes fk_/ux_/ck_ coupés à 63 caractères ; ENUM = varchar(30) alors qu'un code peut faire 50
**Impact si l'hypothèse est fausse** : revoir les ON DELETE, le discriminant, la longueur des ENUM
**Réponse utilisateur** : _en attente_

### H-171 · P10-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 14:39
**Question** : Persistance et régénération du MLD ?
**Hypothèse retenue par défaut** : UNIQUE et CHECK non enregistrés (pas de table dédiée) : recalculés à chaque GET/POST depuis le MCD, noms recalculés (une table/colonne renommée à la main n'y apparaît pas) ; régénération retrouve chaque élément par sa source MCD puis par son nom ; surchargé dont la source a disparu = conservé avec conflit 'source' ; cle_etrangere sans est_surchargee donc FK toujours recalculées ; colonne technique renommée à la main non reconnue (une colonne recalculée est ajoutée à côté) ; conflits sortis seulement au POST ; échange de noms entre deux colonnes = 409 ; FK vers entité sans table = colonne sans contrainte ; index saisis (INDEX_ENTITE) non traités, prévus P11 ; génération = droit de modifier le modèle, BROUILLON uniquement ; dérivation de noms unique TransformationMcdMld.Calculer, ControleCoherence la lit (légers changements de comportement du contrôle : discriminant TPH, colonnes d'audit TPT, ordre TPH)
**Impact si l'hypothèse est fausse** : G P11 doit appeler TransformationMcdMld.Calculer ; ouvrir la génération aux modèles EN_VALIDATION/VALIDE
**Réponse utilisateur** : _en attente_

### H-172 · P10-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 15:10
**Question** : Source du SQL et ré-exécution du script ?
**Hypothèse retenue par défaut** : le DDL part du MLD persisté (état après T03 et surcharges) complété des UNIQUE/CHECK recalculés, rapprochés par source (attribut, patte, nom) ; si le MCD a changé depuis la dernière génération du MLD, le SQL reflète l'ancien MLD (pas d'avertissement de péremption) ; script ré-exécutable sans erreur (IF NOT EXISTS, FK en drop puis add) mais ce n'est pas une migration : une table existante n'est pas modifiée
**Impact si l'hypothèse est fausse** : avertissement de péremption à ajouter ; migrations de schéma = tâche séparée
**Réponse utilisateur** : _en attente_

### H-173 · P10-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 15:10
**Question** : Valeurs par défaut, index et noms de contraintes du DDL ?
**Hypothèse retenue par défaut** : valeur par défaut = expression SQL copiée telle quelle (seuls ;, -- et /* refusés en 422), donc un défaut texte non quoté (ACTIF) donne du SQL invalide ; PK au nom PostgreSQL par défaut (<table>_pkey) ; UNIQUE toujours émis en index uniques (partiels si suppression logique) ; index non uniques ou composites de index_entite non générés (T03 ne les met pas dans le MLD) ; CHECK d'énumération triés par code ; identifiants quotés si non snake_case ou mot réservé (pg_get_keywords R et T) ; R5 avec deux côtés (0,1) place la FK sur la 2e patte
**Impact si l'hypothèse est fausse** : scinder littéral/expression dans le métamodèle ; étendre T03 aux index
**Réponse utilisateur** : _en attente_

### H-174 · P10-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-10-30 15:27
**Question** : Valeurs par défaut et types physiques : liste blanche ?
**Hypothèse retenue par défaut** : attribut.valeur_defaut limité à : nombre signé, true/false/null, texte entre apostrophes (apostrophes doublées), now(), current_date, current_timestamp, uuidv7(), gen_random_uuid() — refus en 400 à la saisie et 422 à la génération ; types physiques limités à integer, bigint, smallint, numeric[(p[,s])], varchar[(n)], text, boolean, date, time, timestamp [with|without time zone], timestamptz, uuid, jsonb, bytea, double precision, real, suffixe [] optionnel (couvre correspondance_type) ; motif dupliqué entre ReglesModelisation et GenerateurMpdPostgres (couches), un test garantit l'identité ; un défaut texte non quoté (ACTIF) est refusé ; le générateur P11 devra traduire ces littéraux SQL en C#
**Impact si l'hypothèse est fausse** : élargir la liste (char(n), json, interval, inet…) ; modèles existants avec un défaut hors liste = 422 jusqu'à correction
**Réponse utilisateur** : _en attente_

### H-175 · P10-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-02 09:17
**Question** : Critère « 60 tables » et associations N:N reconnues ?
**Hypothèse retenue par défaut** : le critère s'applique au schéma de référence actuel : 64 tables métier de database/01-schema.sql (hors quartz et __EFMigrationsHistory) → 59 entités + 5 associations N:N : org.agent_competence, planif.baseline_tache, planif.dependance_tache (réflexive), modelisation.entite_interface (pure, réflexive), modelisation.index_attribut ; restent des entités lien_ticket, rattachement, validation_phase (pas d'unicité sur la paire) et membre_projet (3 FK) ; règle de reconnaissance : exactement 2 FK NOT NULL, table non référencée, et soit aucune colonne métier soit unicité sur la paire
**Impact si l'hypothèse est fausse** : assouplir le critère ou la règle d'unicité
**Réponse utilisateur** : _en attente_

### H-176 · P10-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-02 09:17
**Question** : Connexion de la rétro-ingénierie et pertes assumées ?
**Hypothèse retenue par défaut** : service interne recevant une connexion ouverte, aucun endpoint HTTP et jamais de chaîne de connexion venue d'une requête (SSRF/fuite) ; pertes : FK composites ou vers table hors catalogue gardées en attributs, CHECK non énumération, index non uniques, héritage TPT non reconnu, PK id non UUID (commun.historique bigint) devient identifiant UUID, ltree/inet/time/inconnus = TEXTE_LONG, tableaux = JSON, numeric sans précision/real/double = DECIMAL(38,10), défauts hors liste blanche ignorés, associations 1-N nommées fk_<table>_<colonne>, module = schéma en majuscules, libellé = premier de libelle/nom/intitule/titre/code/numero
**Impact si l'hypothèse est fausse** : page de rétro-ingénierie à venir avec cas d'usage restreint
**Réponse utilisateur** : _en attente_

### H-177 · P10-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-02 09:17
**Question** : Format d'échange JSON et performance de l'import ?
**Hypothèse retenue par défaut** : formatVersion 1, références par code de module et noms techniques, sortie déterministe sans id ni horodatage, entite_interface absente du format (absente de l'API T01), fichier en corps application/json borné à 5 Mo (413) lu en flux, lecture stricte (propriété inconnue refusée) ; l'import enregistre chaque élément aussitôt (environ un millier d'enregistrements pour le modèle de référence dans une transaction), durée non mesurée ; erreurs de structure toutes listées, erreurs de service à la première
**Impact si l'hypothèse est fausse** : optimiser l'import volumineux ; ajouter entite_interface
**Réponse utilisateur** : _en attente_

### H-178 · P10-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-02 09:52
**Question** : Résultat du dogfooding : 0 écart ou écarts justifiés ?
**Hypothèse retenue par défaut** : 630 écarts entre database/01-schema.sql et le SQL régénéré du modèle de la plateforme, tous listés dans database/modele-plateforme.ecarts.txt et justifiés dans docs/modules/modelisation.md (22 lignes dont la somme fait 630) : 362 lignes = 181 objets identiques à leur nom près (116 FK avec ON DELETE, 56 CHECK d'énumération, 9 index uniques : noms fk_/ck_/ux_ du générateur contre noms automatiques PostgreSQL, le format d'échange ne portant pas de surcharge de MLD) et 268 écarts de fond que le métamodèle ou le générateur ne savent pas exprimer ; aucun écart ne rend le schéma régénéré plus strict
**Impact si l'hypothèse est fausse** : à relire par l'utilisateur ; le critère accepte écarts listés et justifiés
**Réponse utilisateur** : _en attente_

### H-179 · P10-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-02 09:52
**Question** : Lacunes du générateur et de la rétro-ingénierie révélées ?
**Hypothèse retenue par défaut** : INDEX_ENTITE non traduit en MLD/MPD (93 index non uniques et 22 index uniques composites absents, index_attribut ne peut pas viser une colonne de FK) à traiter en P11 ou plus tard ; 54 CHECK métier non exprimables ; ENUM = varchar(30) contre longueurs 1 à 20, ENTIER = integer contre smallint/bigint ; ltree, inet, char(n), colonne générée, identité de l'historique non exprimés ; la rétro-ingénierie T05 lit les index uniques partiels à prédicat métier comme des unicités simples (schéma plus strict, corrigé ici par 4 ajustements) et ne reconnaît pas les CHECK IN à une valeur ni les IN numériques (corrigé par ajustement) : proposition de correction dans UniciteCatalogue
**Impact si l'hypothèse est fausse** : tâche de suivi pour la rétro-ingénierie ; extension du générateur en P11
**Réponse utilisateur** : _en attente_

### H-180 · P10-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-02 09:53
**Question** : Outillage et fichiers du dogfooding ?
**Hypothèse retenue par défaut** : comparer-schema.py étendu avec --gauche/--droite (fichiers SQL chargés chacun seul dans cmp_gauche/cmp_droite, mêmes requêtes et mêmes exclusions, --auto-test inchangé) ; portage C# ComparateurSchema dans les tests car la CI n'a ni psql ni Python (les deux peuvent dériver) ; ajustements en code de test (AjustementsModelePlateforme) ; nature d'association déduite de l'ON DELETE (CASCADE = composition, SET NULL = agrégation) ; modèle versionné dans database/modele-plateforme.json (360 Ko), .sql et .ecarts.txt, régénérables par GP_REGENERER_MODELE_PLATEFORME=1 ; comparer-schema.py arrête l'instance pg-test à la fin : ne pas le lancer pendant un dotnet test ; racine d'espaces de noms Gprojet.Backend
**Impact si l'hypothèse est fausse** : dérive script/portage C# ; régénérer le JSON si les noms changent
**Réponse utilisateur** : _en attente_

### H-181 · P10-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-02 10:29
**Question** : Bibliothèque du canevas (suite de H-009) ?
**Hypothèse retenue par défaut** : Cytoscape.js 3.34.4 (MIT), déjà auto-hébergé sous wwwroot/lib/cytoscape-3.34.4 depuis P6-T11 (vue PERT), plutôt que JointJS : aucun téléchargement, aucune nouvelle bibliothèque, garde de liste fermée inchangée ; largeur des étiquettes calculée approximativement en JS, rendu réel non vérifié
**Impact si l'hypothèse est fausse** : changer la bibliothèque derrière gpDiagrammes ; la partie .NET (nœuds et liens calculés) ne change pas
**Réponse utilisateur** : _en attente_

### H-182 · P10-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-02 10:29
**Question** : Droits, types d'éléments et de diagrammes ?
**Hypothèse retenue par défaut** : placer, déplacer, supprimer un élément et créer/renommer un diagramme exigent le droit d'écriture du projet et un modèle non FIGE (un modèle EN_VALIDATION ou VALIDE peut donc être mis en page) ; les changements sémantiques (liens, entités, attributs, héritage) exigent BROUILLON (422) ; éléments placables ENTITE, ASSOCIATION, ENUMERATION (NOTE et TABLE refusés en 400, énumérations acceptées par l'API mais non dessinées) ; seulement les diagrammes MCD et CLASSES (T08 étend aux documentaires) ; x,y = centre du nœud borné à ±10 000 000, jeton de version (409) ; ExigerEcritureVueAsync ajouté à DroitsModelisation sans toucher au contrôle T01
**Impact si l'hypothèse est fausse** : une ligne dans DroitsModelisation ; stockage du texte des notes
**Réponse utilisateur** : _en attente_

### H-183 · P10-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-02 10:29
**Question** : Cohérence entre éditeur et modèle sémantique ?
**Hypothèse retenue par défaut** : POST .../diagrammes/{d}/liens crée l'association et ses 2 pattes en une transaction via IAssociationService (règles T01 réutilisées), puis la place ; nouvelle entité depuis l'éditeur = 2 appels (création T01 puis placement), l'entité reste créée si le placement échoue ; formulaire rapide d'attribut sans DECIMAL ni ENUM ; un élément placé dont l'entité/association est supprimée est ignoré par le front mais non purgé par le backend (element_id polymorphe sans FK) ; routes des diagrammes hors énumération de l'anti-fuite
**Impact si l'hypothèse est fausse** : purge des placements orphelins ; ajouter les routes à l'anti-fuite
**Réponse utilisateur** : _en attente_

### H-184 · P10-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-02 15:32
**Question** : PlantUML et BPMN : quel rendu sans serveur ni filigrane ?
**Hypothèse retenue par défaut** : PlantUML sans aperçu (pas de serveur Java ni service externe), texte conservé avec message clair ; BPMN édité en texte (flux Mermaid flowchart ou XML en texte sans aperçu), bpmn-js non embarqué donc pas de filigrane (suite de H-010)
**Impact si l'hypothèse est fausse** : service de rendu PlantUML interne ou bpmn-js (MIT avec filigrane bpmn.io) dans une tâche dédiée
**Réponse utilisateur** : _en attente_

### H-185 · P10-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-02 15:32
**Question** : Stockage du langage et des liens, exigences, taille ?
**Hypothèse retenue par défaut** : le schéma n'a ni colonne de langage ni table de liens : source_texte porte le texte et contenu (jsonb) porte {langage (Mermaid par défaut, PlantUml, Xml), liens[{type,id}]} sans clé étrangère ; liens vers tickets limités au même projet que le modèle (même 422 si inexistant ou d'un autre projet : existence non révélée) ; liens vers exigences refusés en 422 tant que le module Exigences n'existe pas ; texte max 50 000 caractères (400), 50 liens max ; MCD/classes sans texte ni lien (400) ; changement de famille par PUT 422 ; placement d'entités sur un diagramme documentaire 422 ; tous les types sauf MLD acceptés
**Impact si l'hypothèse est fausse** : table de liaison avec intégrité référentielle (schéma, MLD, migration) ; brancher les exigences ; élargir les tickets au périmètre de l'acteur
**Réponse utilisateur** : _en attente_

### H-186 · P10-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-02 15:32
**Question** : Mermaid : version, poids et sécurité ?
**Hypothèse retenue par défaut** : mermaid 11.12.0 épinglé (MIT, npm pack, SHA-256 07e37dfa97b337ccc85365d57eddf99b9706f09db3b59b260d0333b23b343c4b consigné dans le README et vérifié par une garde de test), bundle de 2,7 Mo chargé à la demande à l'ouverture d'un diagramme Mermaid ; securityLevel strict, parse puis render en série, dernier rendu valide conservé en cas d'erreur, anti-rebond 400 ms ; rendu réel non vérifié en navigateur
**Impact si l'hypothèse est fausse** : mise à jour de version ; poids à la première ouverture
**Réponse utilisateur** : _en attente_

### H-187 · P10-T09
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 08:33
**Question** : Qui est l'architecte et quel est le circuit de validation ?
**Hypothèse retenue par défaut** : architecte = membre actif du projet dont l'agent a la fonction ARCHITECTE (org.fonction) ; valideurs = chef de projet + architectes, à défaut le droit d'écriture décide ; circuit BROUILLON→EN_VALIDATION (droit d'écriture), EN_VALIDATION→VALIDE ou →BROUILLON (refus motivé), VALIDE→FIGE ou →BROUILLON (réouverture motivée), FIGE définitif ; le soumetteur peut valider s'il est chef de projet ou architecte ; soumission et validation exigent 0 ERREUR de cohérence (422) ; motif sans colonne dédiée : tracé par l'audit existant du changement de statut, par un commentaire du projet et par la notification au chef de projet ; notifications via les types VALIDATION_DEMANDEE et VALIDATION_RESULTAT
**Impact si l'hypothèse est fausse** : rôle projet ARCHITECTE = changement de schéma ; colonne de motif
**Réponse utilisateur** : _en attente_

### H-188 · P10-T09
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 08:33
**Question** : Versions, comparaison et exports ?
**Hypothèse retenue par défaut** : nouvelle version = copie profonde via le JSON de T05 puis diagrammes et éléments remappés (rien créé en cas d'échec) ; comparaison : un élément ajouté ou supprimé = une seule ligne (descendants non listés), champ modifié = ancienne et nouvelle valeur, diagrammes par type et nom, éléments par entité placée ; exports : SVG des MCD/classes et PDF côté serveur (mise en page recalculée comme le canevas, PDFsharp), PNG côté navigateur via cy.png (Cytoscape 3.34.4 sans SVG natif), SVG d'un diagramme documentaire depuis le rendu Mermaid côté navigateur (422 côté serveur), PNG Mermaid best-effort par canevas (foreignObject peut être refusé), PDF documentaire = titre, type, liens et texte source sans image ; PDF sous Linux : polices Liberation Sans ou DejaVu requises
**Impact si l'hypothèse est fausse** : export PNG Mermaid dépendant du navigateur ; polices dans l'image Docker
**Réponse utilisateur** : _en attente_

### H-189 · P10-T09
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 08:33
**Question** : La génération du MLD est-elle possible sur un modèle validé ?
**Hypothèse retenue par défaut** : non : la génération du MLD (T03) exige un modèle BROUILLON, donc elle est refusée sur un modèle VALIDE ou FIGE, alors que le générateur de code (P11) devrait tourner sur un modèle validé ; comportement préexistant non modifié
**Impact si l'hypothèse est fausse** : à trancher avant P11 : autoriser la génération MLD/MPD en lecture sur VALIDE/FIGE
**Réponse utilisateur** : _en attente_

### H-190 · P11-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 10:54
**Question** : Scriban, statut du modèle et cohérence ?
**Hypothèse retenue par défaut** : Scriban 7.5.3 (BSD-2-Clause, publié le 2026-10-24, net8.0/netstandard2.0, toutes les 6.x ont des avis de sécurité NuGet ouverts, pas les 7.x), version épinglée dans Directory.Packages.props ; le moteur et le service ne font que lire le modèle : aucune restriction de statut (BROUILLON, VALIDE, FIGE acceptés, résout H-189), seuls comptent le périmètre (404) et l'absence d'ERREUR au contrôle de cohérence (chaque défaut rapporté comme erreur du template coherence)
**Impact si l'hypothèse est fausse** : ajouter un contrôle de statut dans GenerationOrchestrator
**Réponse utilisateur** : _en attente_

### H-191 · P11-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 10:54
**Question** : Mode de surcharge des templates ?
**Hypothèse retenue par défaut** : pas de colonne est_surchargee sur template_generation : clé de surcharge = nom ; priorité template de la configuration du projet > global (config_id NULL) > embarqué, à niveau égal la plus grande version ; un template en base sans homologue embarqué s'ajoute ; est_defaut ignoré (informatif)
**Impact si l'hypothèse est fausse** : modifier ResolutionTemplates
**Réponse utilisateur** : _en attente_

### H-192 · P11-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 10:54
**Question** : Modèle de rendu : navigations, module, pluriels ?
**Hypothèse retenue par défaut** : multiplicité lue sur la patte de l'entité source (MERISE), nom et navigabilité sur la patte visée (rôle = nom de FK, R2), nom par défaut au pluriel du dernier mot pour une collection (travail → Travaux) ; module sans nom_technique : expose code, nom, schema et namespace ; méthodes et index absents du modèle de rendu (à ajouter en T02 si besoin) ; table d'exceptions des pluriels dans PlurielFrancais.Exceptions ; sortie vide = pas de fichier ; les 3 templates demonstration-* devront être retirés du catalogue embarqué en T02
**Impact si l'hypothèse est fausse** : modifier ModeleRendu.Navigations ; les démos seraient produites dans les vraies générations
**Réponse utilisateur** : _en attente_

### H-193 · P11-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 14:21
**Question** : Socle, autorisation et périmètre des applications générées ?
**Hypothèse retenue par défaut** : tout le code C# dont dépendent les couches générées vient de templates backend-commun-* (exceptions, IUtilisateurCourant, IUnitOfWork/UnitOfWork avec audit, suppression logique et xmin→409, 23505→409, 23503→400, DbContext partial, GestionnaireExceptions ProblemDetails) ; csproj, Program.cs et enregistrement DI = P11-T03 (le test fournit un csproj minimal) ; [Authorize] au niveau de la classe sans ltree ni périmètre (application sans notion de projet), droits plus fins par [Authorize(Policy)] sur la classe partial dans un fichier manuel, jamais d'endpoint anonyme
**Impact si l'hypothèse est fausse** : template de périmètre dédié si nécessaire ; T03 reprend les types communs
**Réponse utilisateur** : _en attente_

### H-194 · P11-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 14:21
**Question** : Énumérations, héritage, N:N, UNIQUE, portée des couches ?
**Hypothèse retenue par défaut** : deux enums de même nom (Entities et Contracts, mappés par nom par Mapperly), stockage TEXTE par ValueConverter généré, ENTIER par HasConversion<int>, portée supplémentaire ParEnumeration réservée aux templates embarqués (le schéma n'a que 3 portées) ; repository/service/orchestrateur/contrôleur seulement pour une racine d'agrégat concrète (contrôleur si generer_api), pas de DTO de création/modification pour une entité abstraite, entités VALEUR/INTERFACE sans rien ; exclus : méthodes du modèle, attributs calculés, associations n-aires ou porteuses (type AUTRE) ; héritage TPH/TPT/TPC géré par les templates mais non compilé par le test ; N:N via UsingEntity<Dictionary<string,object>> sur les colonnes du MLD, retrait = suppression physique de la ligne de jointure, liens par liste d'identifiants (400 si inconnu) ; UNIQUE en index uniques ux_ sans filtre NOT est_supprime (fidèle au MLD : une suppression logique bloque la réutilisation de la valeur) ; liste paginée page/taille (200 max) triée par Id sans total
**Impact si l'hypothèse est fausse** : T03/T07 : tester un modèle avec héritage, arbitrer les uniques avec suppression logique, ajouter méthodes et associations porteuses
**Réponse utilisateur** : _en attente_

### H-195 · P11-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 14:22
**Question** : Garde d'architecture appliquée à la DLL générée ?
**Hypothèse retenue par défaut** : ReglesDeCouches et DependancesEntreCouchesTests changent de signature (Func<Types> au lieu de Assembly, règle Orchestration lue par Cecil sans charger l'assembly) pour appliquer les 13 règles à la DLL générée via Types.FromFile ; contenu des règles inchangé sauf que la règle Orchestration compte désormais aussi les enums de Repositories parmi les types interdits (légèrement plus stricte) ; les analyseurs CA ne s'appliquent pas aux .g.cs (Roslyn) : le zéro avertissement porte sur le compilateur, Mapperly et NuGet
**Impact si l'hypothèse est fausse** : à relire : la garde NetArchTest ne doit jamais être affaiblie
**Réponse utilisateur** : _en attente_

### H-196 · P11-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 14:47
**Question** : Fichiers régénérés ou générés une seule fois ?
**Hypothèse retenue par défaut** : les *.g.cs et database/01-schema.sql sont régénérés à chaque fois et jamais modifiés à la main ; tous les autres fichiers du socle (slnx, props, global.json, csproj, Program.cs, appsettings, Dockerfile, compose, .env.example, CI, README, .gitignore, .dockerignore) sont générés une fois puis appartiennent à l'équipe : indicateur GenereUneSeuleFois sur DefinitionTemplate et FichierGenere (une surcharge en base le garde, un template ajouté seulement en base vaut régénéré) que P11-T05 et P12 doivent respecter
**Impact si l'hypothèse est fausse** : P11-T05 et P12 doivent respecter l'indicateur
**Réponse utilisateur** : _en attente_

### H-197 · P11-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 14:47
**Question** : Base de données du projet généré ?
**Hypothèse retenue par défaut** : script database/01-schema.sql produit par GenerateurMpdPostgres à partir du même MLD que les configurations EF, réexécutable (IF NOT EXISTS), sans migration EF ni application au démarrage ; docker-compose le monte dans /docker-entrypoint-initdb.d, ailleurs psql -f (documenté dans le README) ; une évolution du modèle sur une base existante demande un script de migration écrit à la main ; chaîne de connexion ConnectionStrings:Base
**Impact si l'hypothèse est fausse** : migrations versionnées = P11-T05 ou plus tard
**Réponse utilisateur** : _en attente_

### H-198 · P11-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 14:48
**Question** : Authentification de l'application générée ?
**Hypothèse retenue par défaut** : jetons JWT d'un fournisseur OIDC (Authentification__Autorite et __Audience), sans eux l'application refuse de démarrer en Production ; mode développement (utilisateur fictif fixe) actif seulement si Authentification__ModeDeveloppement=true est posé explicitement ET environnement Development (sinon exception), absent d'appsettings.Development.json ; toute l'API exige un utilisateur authentifié, seuls /health et /openapi (en développement) sont anonymes ; ajoute le paquet Microsoft.AspNetCore.Authentication.JwtBearer 10.0.13 (aligné ASP.NET Core 10.0.13) ; à revoir si Keycloak avec BFF à cookies comme GestionProjet
**Impact si l'hypothèse est fausse** : autre schéma d'authentification
**Réponse utilisateur** : _en attente_

### H-199 · P11-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 14:48
**Question** : Front, image Docker, CI et classement en base ?
**Hypothèse retenue par défaut** : P11-T03 ne génère aucun projet front (commentaire dans la .slnx réservant <Nom>-Front, T04 l'ajoutera dans socle-solution et socle-csproj-backend) ; image Docker unique, le backend servira le front comme GestionProjet ; docker-compose et .gitlab-ci.yml vérifiés seulement par leur contenu (ni Docker ni GitLab lancés) ; pas de .editorconfig généré ; méthodes Add{Prefixe}Infrastructure/Repositories/Services/Orchestration/Web avec point d'extension static partial void Completer ; test d'héritage compilé laissé ouvert pour T07
**Impact si l'hypothèse est fausse** : modèle à une seule image à confirmer
**Réponse utilisateur** : _en attente_

### H-200 · P11-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 15:12
**Question** : Icônes, police et authentification du front généré ?
**Hypothèse retenue par défaut** : Font Awesome, Geist et logo sont des binaires qui ne sortent pas d'un template texte : le front généré n'a ni icônes ni logo, police système, import de polices en ligne de la charte retiré ; le front n'ouvre pas de session OIDC : en développement avec ModeDeveloppement il fonctionne, en production avec JWT l'API répond 401 tant que l'équipe n'a pas ajouté un BFF ou un fournisseur de jeton
**Impact si l'hypothèse est fausse** : écart visuel avec la GED ; ajout binaire ; BFF en tâche ultérieure
**Réponse utilisateur** : _en attente_

### H-201 · P11-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-03 15:12
**Question** : Fichiers Razor générés, pagination, contrôles ?
**Hypothèse retenue par défaut** : pas de .g.razor (le composant s'appellerait X_g) : pages et composants régénérés = X.razor avec en-tête @* <auto-generated> *@ et code-behind manuel X.razor.cs partial ; régénérés : *.g.cs, pages/composants .razor, Textes.resx, wwwroot/css/app.css ; générés une fois : csproj front et tests, Program.cs, App.razor, _Imports.razor, index.html, MainLayout.razor, app.front.css ; pages seulement pour les racines concrètes avec generer_api ET generer_pages ; contrôle selon le type C# (controle_ui pour texte court/zone de texte) ; 1:N en liste déroulante alimentée par le service lié (champ Guid texte si l'entité liée n'a pas de pages), N:N en cases à cocher (disparaît sans pages) ; backend sans total : 20 par page, page suivante supposée si page pleine, listes déroulantes limitées aux 200 premiers ; clés d'énumération Enum.{Classe}.{Membre} sans module (doublon possible entre modules) ; textes uniquement par Textes.resx (fr)
**Impact si l'hypothèse est fausse** : recherche et total à ajouter ; clés d'énumération avec module
**Réponse utilisateur** : _en attente_

### H-202 · P11-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-04 08:41
**Question** : Manifeste, fichiers générés une fois, conflits ?
**Hypothèse retenue par défaut** : pas de table fichier_genere : fichier versionné .generation/manifeste.json dans le dossier cible (empreintes SHA-256 des seuls fichiers régénérés, triées, sans date) ; les fichiers GenereUneSeuleFois ne figurent pas au manifeste (au développeur dès leur création, jamais proposés à la suppression) ; un fichier présent sur le disque mais absent du manifeste à un chemin que le générateur veut écrire = CONFLIT (confirmation requise) ; un conflit non confirmé garde l'ancienne empreinte donc reste un conflit ; le plan est recalculé à l'application (jamais repris de la prévisualisation), empreinte du disque revérifiée avant chaque écriture ; 7 statuts : NOUVEAU, INCHANGE, MODIFIE_PAR_GENERATEUR, CONFLIT, SUPPRIME_DU_MODELE, IGNORE_UNE_SEULE_FOIS, MANUEL
**Impact si l'hypothèse est fausse** : table fichier_genere = schéma, MLD, migration
**Réponse utilisateur** : _en attente_

### H-203 · P11-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-04 08:41
**Question** : Exposition, droits et exécution de la régénération ?
**Hypothèse retenue par défaut** : dossier cible fixé côté serveur Generation:EspaceTravail/{projetId:N}/{modeleId:N} (défaut %LocalAppData%/Gprojet/generation, à fixer en production), jamais de chemin fourni par HTTP ; GET .../generation/previsualisation (projet visible) et POST .../generation/application {cheminsConfirmes} (droit d'écriture du suivi, 403 observateur, 422 projet clos, possible sur un modèle VALIDE ou FIGE) sous verrou du projet ; pas d'interface front ; exécution ECHEC si erreurs de génération ou écriture refusée, un conflit laissé en attente compte comme SUCCES ; fichiers écrits dans la transaction mais non annulés si le commit échoue ; inventaire disque : tous les fichiers hachés à chaque plan (shortcut) ; DossierCibleDisque crée le dossier dès la prévisualisation ; liens symboliques et jonctions refusés
**Impact si l'hypothèse est fausse** : interface front ; annulation des écritures disque
**Réponse utilisateur** : _en attente_

### H-204 · P11-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-04 08:41
**Question** : Avis de sécurité GHSA-g27p-qf6j-c96c sur WebAssembly.Server ?
**Hypothèse retenue par défaut** : avis High (CVE-2026-102870, exécution de code via le débogueur Blazor WebAssembly) publié entre deux exécutions : Microsoft.AspNetCore.Components.WebAssembly.Server relevé de 10.0.13 à 10.0.14 dans Directory.Packages.props du dépôt ET dans le template socle-directory-packages-props (test d'alignement des versions) ; build 0 avertissement ; les autres paquets ASP.NET restent en 10.0.13
**Impact si l'hypothèse est fausse** : relever les autres paquets ASP.NET à 10.0.14 pour l'alignement complet
**Réponse utilisateur** : _en attente_

### H-205 · P11-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-04 09:09
**Question** : Configuration de génération et schéma ?
**Hypothèse retenue par défaut** : aucun changement de schéma : config_generation porte stack back, stack front, architecture, dépôt GitLab (texte informatif validé : chemin ou identifiant, URL/espaces/préfixes de jeton glpat- ghp_ gho_ github_pat_ xoxb- eyj refusés) et branche cible (nom de référence Git) ; namespace racine sur modele_domaine (NamespaceRacine) ; SGBD cible unique POSTGRESQL ; aucune option générique stockée ; version_modele déjà présente dans execution_generation ; DELETE de la configuration remet les valeurs par défaut sans supprimer la ligne ni les templates surchargés
**Impact si l'hypothèse est fausse** : migration et MLD pour options et colonnes
**Réponse utilisateur** : _en attente_

### H-206 · P11-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-04 09:09
**Question** : Sortie ZIP : verbe, bornes, transport ?
**Hypothèse retenue par défaut** : POST api/projets/{p}/modeles/{m}/generation/zip seulement (enregistre une exécution : un GET n'a pas d'effet de bord) ; ZIP construit en mémoire, trié, horodatage et attributs fixes, déterministe, bornes 10 000 fichiers et 100 Mo, noms d'entrée revérifiés contre le zip-slip ; modèle incohérent = 422 et exécution ECHEC enregistrée ; transmis au navigateur en base64 via gpTelecharger (borne pratique quelques dizaines de Mo)
**Impact si l'hypothèse est fausse** : client attendant un GET ; flux pour les gros ZIP
**Réponse utilisateur** : _en attente_

### H-207 · P11-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-04 09:09
**Question** : Personnalisation des templates par l'équipe ?
**Hypothèse retenue par défaut** : limitée aux templates embarqués (PUT accepte seulement les noms embarqués, 404 sinon ; couche et portée reprises de l'embarqué) ; rendu d'essai dans le bac à sable sur ModeleExemple (2 modules, 2 entités, 1 énumération, 1 association) : invalide = 422 avec ligne et colonne, rien enregistré ; un template peut réussir l'essai et échouer sur un modèle réel (ECHEC + rapport à la génération) ; création d'un template de nom nouveau non prévue ; DELETE d'une surcharge = retour à l'embarqué
**Impact si l'hypothèse est fausse** : extension aux templates de nom nouveau
**Réponse utilisateur** : _en attente_

### H-208 · P11-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-04 10:02
**Question** : Résultat du dogfooding de la génération ?
**Hypothèse retenue par défaut** : squelette généré depuis database/modele-plateforme.json : 1519 fichiers, compile -warnaserror, 13 règles de couches et 236 tests bUnit générés passent, SQL appliqué sur base jetable, /health 200 et les 59 listes GET 200 ; comparaison avec le code réel : 1217 écarts tous assumés (STRUCT-COUCHE 2, STRUCT-MODULE 42, ENT-TABLE 4, ENT-CLASSE 1, ENT-COLONNE 1, ENT-PROPRIETE-TYPE 81, ENT-NAVIGATION 78, EF-FK-NOM 106, EF-INDEX 125, EF-INDEX-DEFINITION 11, EF-CHECK 161, DTO-ABSENT 172, DTO-PROPRIETE 433) documentés dans docs/modules/generation.md et docs/modules/generation.ecarts.txt (régénérable par GP_REGENERER_DOGFOODING=1) ; concordent exactement : 4 projets de la solution, 9 dossiers de couches du backend, noms des 59 classes d'entité, noms de propriété et nullabilité des colonnes, toutes les FK avec ON DELETE
**Impact si l'hypothèse est fausse** : le test DogfoodingGenerationTests dépend du code réel : toute évolution des entités, DTO, configuration EF ou dossiers le fait échouer jusqu'à régénération et relecture du diff
**Réponse utilisateur** : _en attente_

### H-209 · P11-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-04 10:02
**Question** : Corrections apportées aux templates et au modèle ?
**Hypothèse retenue par défaut** : 5 corrections mesurées : (1) namespaces de modules relatifs à la racine (rétro-ingénierie produisait des namespaces absolus : Gprojet.Backend.Backend…) — RetroIngenierieMcd, AjustementsModelePlateforme, modele-plateforme.json régénéré, .sql et 630 écarts inchangés ; (2) valeurs d'énumération commençant par un chiffre → membre Valeur1 ; (3) jeton de concurrence nommé VersionLigne si la lignée a déjà un attribut Version (variable de rendu entite.jeton, 5 templates) ; (4) noms de navigation uniques sur tout le modèle (rôle de la patte source, puis nom d'association, puis numéro) ; (5) commun.historique sans jeton xmin par ajustement déclaratif
**Impact si l'hypothèse est fausse** : renommage de propriétés générées seulement ; modèles sans collision inchangés
**Réponse utilisateur** : _en attente_

### H-210 · P11-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-04 10:02
**Question** : Limites restantes du générateur ?
**Hypothèse retenue par défaut** : le modèle de la plateforme n'a pas d'héritage : aucune hiérarchie TPH/TPT/TPC compilée (H-195 reste ouverte) ; H-194 (N:N porteuses non générées), H-198 (front sans OIDC), H-200 (icônes et police) restent ouvertes ; la nullabilité des propriétés de DTO de type référence n'est pas comparée (seul le type CLR) ; pages Razor comparées par dossier seulement ; pluriels de routes générées mot à mot (entite-organisationnelles) ; noms d'énumération issus de la rétro-ingénierie (ProjetStatut au lieu de StatutProjet) ; le code réel utilise des DTO de cas d'usage (Saisie…Dto), pas les 4 DTO CRUD générés
**Impact si l'hypothèse est fausse** : tâche de suivi pour héritage et N:N porteuses
**Réponse utilisateur** : _en attente_

### H-211 · P12-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 10:19
**Question** : Que faire si GitLab échoue pendant la création avec option ?
**Hypothèse retenue par défaut** : Le projet reste créé, les dépôts déjà créés restent liés, l'API répond 502 sans jeton ; reprise idempotente du service, sans endpoint de reprise
**Impact si l'hypothèse est fausse** : Pour tout annuler il faudrait changer l'ordre ou compenser
**Réponse utilisateur** : _en attente_

### H-212 · P12-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 10:20
**Question** : Faut-il un groupe parent GitLab ?
**Hypothèse retenue par défaut** : Groupe créé à la racine sous le code du projet en minuscules
**Impact si l'hypothèse est fausse** : Ajouter Gitlab:GroupeParentId si l'instance impose un groupe racine
**Réponse utilisateur** : _en attente_

### H-213 · P12-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 10:20
**Question** : Endpoints et UI de gestion des dépôts GitLab ?
**Hypothèse retenue par défaut** : Aucun endpoint ni UI en T02 (option à la création seulement) ; à prévoir en T03 ou plus tard
**Impact si l'hypothèse est fausse** : Pas de lecture des liens tant que non livrés
**Réponse utilisateur** : _en attente_

### H-214 · P12-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 10:20
**Question** : Contenu du modèle de merge request et protection de branche ?
**Hypothèse retenue par défaut** : Modèle unique en dur .gitlab/merge_request_templates/Default.md ; main : push personne, merge développeurs
**Impact si l'hypothèse est fausse** : Politique de branches à ajuster
**Réponse utilisateur** : _en attente_

### H-215 · P12-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 11:43
**Question** : Quel dépôt cible pour l'envoi du code généré ?
**Hypothèse retenue par défaut** : Le dépôt Backend lié au projet
**Impact si l'hypothèse est fausse** : Prévoir un paramètre de type de dépôt
**Réponse utilisateur** : _en attente_

### H-216 · P12-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 11:43
**Question** : Endpoint HTTP et client front d'envoi vers GitLab ?
**Hypothèse retenue par défaut** : Seule la méthode d'orchestrateur existe ; endpoint POST generation/envoi-gitlab à ajouter plus tard
**Impact si l'hypothèse est fausse** : Pas d'accès depuis l'UI
**Réponse utilisateur** : _en attente_

### H-217 · P12-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 11:43
**Question** : Fichiers de templates à générer une seule fois déjà présents ?
**Hypothèse retenue par défaut** : Ignorés (jamais réécrits)
**Impact si l'hypothèse est fausse** : Mise à jour manuelle nécessaire
**Réponse utilisateur** : _en attente_

### H-218 · P12-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 11:43
**Question** : Historique et nettoyage de l'envoi GitLab ?
**Hypothèse retenue par défaut** : Aucune ExecutionGeneration enregistrée ; branche orpheline non nettoyée en cas d'échec partiel ; appels réseau pendant le verrou projet
**Impact si l'hypothèse est fausse** : Branches orphelines à supprimer à la main
**Réponse utilisateur** : _en attente_

### H-219 · P12-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 12:59
**Question** : Comment stocker le lien ticket ↔ MR/commit ?
**Hypothèse retenue par défaut** : Commentaire de ticket avec marqueur [gitlab:<référence>] (pas de nouvelle table)
**Impact si l'hypothèse est fausse** : Un lien structuré exigerait une table planif.lien_gitlab (schéma, MLD, migration)
**Réponse utilisateur** : _en attente_

### H-220 · P12-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 12:59
**Question** : Comment identifier l'auteur GitLab ?
**Hypothèse retenue par défaut** : Par courriel (user_email, commit.author.email) ; auteur inconnu = événement ignoré
**Impact si l'hypothèse est fausse** : Courriel GitLab masqué ou différent : prévoir un champ gitlab_username sur org.agent
**Réponse utilisateur** : _en attente_

### H-221 · P12-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 12:59
**Question** : Imputation « Time 2h » : catégorie, date, cibles ?
**Hypothèse retenue par défaut** : Catégorie DEVELOPPEMENT, date de réception, premier ticket cité seulement, un seul Time par MR
**Impact si l'hypothèse est fausse** : Cas multi-tickets ou Time ajouté après coup non imputés
**Réponse utilisateur** : _en attente_

### H-222 · P12-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 13:00
**Question** : Transitions automatiques et pipelines ?
**Hypothèse retenue par défaut** : MR open/reopen → EN_REVUE, merge → A_TESTER si le workflow le permet (sinon ignoré) ; pipelines finals : lien seulement
**Impact si l'hypothèse est fausse** : Ticket en A_FAIRE non transité
**Réponse utilisateur** : _en attente_

### H-223 · P12-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 13:00
**Question** : Piste d'audit sur endpoint anonyme et secret ?
**Hypothèse retenue par défaut** : cree_par = agent système (Guid.Empty) sans auteur explicite ; secret Gitlab__SecretWebhook hors dépôt, vide = tout refusé
**Impact si l'hypothèse est fausse** : Secret à configurer côté serveur et côté GitLab
**Réponse utilisateur** : _en attente_

### H-224 · P12-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 13:49
**Question** : Quel dépôt et quelle branche de base pour l'onglet Code ?
**Hypothèse retenue par défaut** : Un seul dépôt consulté par projet (ordre Backend, Frontend, Infra), branche créée depuis main
**Impact si l'hypothèse est fausse** : Le code des dépôts Frontend/Infra n'est pas visible dans le ticket
**Réponse utilisateur** : _en attente_

### H-225 · P12-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 13:49
**Question** : Quelles branches, commits et plafonds affichés ?
**Hypothèse retenue par défaut** : Branches au préfixe feature/<numéro minuscule>- (5 max), commits = différence avec main (20 max)
**Impact si l'hypothèse est fausse** : Une branche manuelle au nommage différent n'apparaît pas
**Réponse utilisateur** : _en attente_

### H-226 · P12-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 13:49
**Question** : L'onglet relit-il les liens du webhook ?
**Hypothèse retenue par défaut** : Non : interrogation GitLab en direct, sans relire les commentaires [gitlab:…]
**Impact si l'hypothèse est fausse** : Deux sources de vérité possibles
**Réponse utilisateur** : _en attente_

### H-227 · P12-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 15:00
**Question** : Comment lier une phase à un milestone/tag GitLab ?
**Hypothèse retenue par défaut** : Sans table : milestone retrouvé par son titre (Code - Nom), tag lié par la release côté GitLab
**Impact si l'hypothèse est fausse** : Phase renommée = nouveau milestone ; persistance exigerait table + MLD + migration
**Réponse utilisateur** : _en attente_

### H-228 · P12-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 15:00
**Question** : D'où viennent les tickets des notes de version ?
**Hypothèse retenue par défaut** : Numéros lus dans les titres de commits et de MR fusionnées entre deux tags (pas le corps du message) ; tag précédent obligatoire
**Impact si l'hypothèse est fausse** : Numéro dans le seul corps du message ignoré
**Réponse utilisateur** : _en attente_

### H-229 · P12-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-05 15:00
**Question** : UI des releases et release déjà publiée ?
**Hypothèse retenue par défaut** : API seule (pas d'écran) ; release déjà existante sur le tag = 409 GitLab remonté en 502 ; publication refusée sur projet clos
**Impact si l'hypothèse est fausse** : Écran à planifier, gestion du doublon à ajouter
**Réponse utilisateur** : _en attente_

### H-230 · P13-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 09:00
**Question** : Nom de la table de déploiement ?
**Hypothèse retenue par défaut** : deploiement.execution_deploiement (entité ExecutionDeploiement) car une entité Deploiement dans le namespace Deploiement casse la compilation du squelette généré (116 CS0118)
**Impact si l'hypothèse est fausse** : Renommage de table et migration avant les tâches suivantes
**Réponse utilisateur** : _en attente_

### H-231 · P13-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 09:01
**Question** : API de la table execution_deploiement et UI des environnements ?
**Hypothèse retenue par défaut** : Modèle, migration et MLD seulement ; API seule pour les environnements, pas d'écran
**Impact si l'hypothèse est fausse** : API des exécutions attendue en T02+ ; UI à planifier
**Réponse utilisateur** : _en attente_

### H-232 · P13-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 09:01
**Question** : Secrets et référentiel des types d'environnement ?
**Hypothèse retenue par défaut** : Aucun champ secret ni mot de passe (URL avec user:pass@ rejetée) ; types en CHECK + enum (DEV, RECETTE, PREPROD, PROD), pas de table de référence
**Impact si l'hypothèse est fausse** : Colonnes ou table de référence à ajouter plus tard
**Réponse utilisateur** : _en attente_

### H-233 · P13-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 09:01
**Question** : Qui peut être responsable et qui peut écrire ?
**Hypothèse retenue par défaut** : Responsable = agent actif de l'équipe ou chef de l'entité (règle du RAID) ; projet clos = 422 ; non habilité = 403
**Impact si l'hypothèse est fausse** : Règle à ajuster
**Réponse utilisateur** : _en attente_

### H-234 · P13-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 09:45
**Question** : Comment déclencher le déploiement dans GitLab ?
**Hypothèse retenue par défaut** : Création d'un pipeline sur le tag avec variables DEPLOY_ENV et DEPLOY_VERSION (pas de play de job manuel) ; le .gitlab-ci.yml du projet branche son job sur ces variables
**Impact si l'hypothèse est fausse** : Remplacer CreerPipelineAsync par un play de job si le pipeline cible impose un job manuel nommé
**Réponse utilisateur** : _en attente_

### H-235 · P13-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 09:45
**Question** : Qui peut déployer en PROD ?
**Hypothèse retenue par défaut** : Rôle hiérarchique autre qu'Agent (chef de service, division, direction) en plus du droit d'écriture projet ; chef de projet non hiérarchique refusé (403)
**Impact si l'hypothèse est fausse** : Ajouter le rôle ChefProjet si on veut l'autoriser
**Réponse utilisateur** : _en attente_

### H-236 · P13-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 09:45
**Question** : Où stocker pipeline et tickets inclus ?
**Hypothèse retenue par défaut** : 3 colonnes sur execution_deploiement (pipeline_id varchar, pipeline_url, tickets_inclus texte séparé par virgules), sans nouvelle table ; statut REUSSI du schéma exposé comme Reussi ; liste vide au premier déploiement ; pas d'index sur pipeline_id
**Impact si l'hypothèse est fausse** : Migration si bigint ou jsonb voulu ; index à ajouter si l'historique grossit
**Réponse utilisateur** : _en attente_

### H-237 · P13-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 09:45
**Question** : Course entre webhook terminal et enregistrement du pipeline_id ?
**Hypothèse retenue par défaut** : Un webhook terminal reçu avant l'enregistrement du pipeline_id est ignoré (négligeable, non couvert)
**Impact si l'hypothèse est fausse** : Statut resté EN_COURS dans ce cas rare ; UI absente (API seule)
**Réponse utilisateur** : _en attente_

### H-238 · P13-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 10:05
**Question** : Le webhook pipeline vérifie-t-il le dépôt de l'événement ?
**Hypothèse retenue par défaut** : L'exécution est retrouvée par le seul pipeline_id (unique par instance GitLab, webhook protégé par X-Gitlab-Token) ; pas de comparaison project.id / dépôt lié, pas d'index unique sur pipeline_id
**Impact si l'hypothèse est fausse** : Un porteur du secret avec charge forgée pourrait clore un déploiement : ajouter le contrôle project.id == dépôt lié (défense en profondeur)
**Réponse utilisateur** : _en attente_

### H-239 · P13-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 10:18
**Question** : Où conserver l'état de santé des environnements ?
**Hypothèse retenue par défaut** : En mémoire, sans table (perdu au redémarrage, non partagé entre réplicas) ; recréé par la sonde périodique
**Impact si l'hypothèse est fausse** : Ajouter etat_sante, derniere_sonde_le, latence_ms avec migration si on veut persister
**Réponse utilisateur** : _en attente_

### H-240 · P13-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 10:19
**Question** : Que signifie « KO après le délai » ?
**Hypothèse retenue par défaut** : KO immédiat sur timeout (5 s, Deploiement:TimeoutSondeSecondes) ou erreur réseau, sans seuil de N échecs ; sonde immédiate limitée à une par 10 s
**Impact si l'hypothèse est fausse** : Faux KO possibles sur coupure brève
**Réponse utilisateur** : _en attente_

### H-241 · P13-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 10:19
**Question** : Quelles cibles SSRF autoriser ?
**Hypothèse retenue par défaut** : http/https seulement ; loopback, lien local (169.254.x, métadonnées cloud), non spécifiée, multicast refusés ; RFC1918 autorisé (réseau interne de l'État) ; AutoriserHotesLocaux réservé aux tests
**Impact si l'hypothèse est fausse** : Un utilisateur peut faire sonder un hôte interne en /health (aucun contenu renvoyé)
**Réponse utilisateur** : _en attente_

### H-242 · P13-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 10:19
**Question** : Version déployée, journaux, chemin /health ?
**Hypothèse retenue par défaut** : Dernier déploiement REUSSI (version, pipeline_url) ; lien vers le dernier succès après un échec ; /health ajouté à l'URL saisie ; job Quartz persistant dont l'intervalle peut ne pas se mettre à jour
**Impact si l'hypothèse est fausse** : Lien de journaux trompeur après échec ; URL déjà en /health donne /health/health
**Réponse utilisateur** : _en attente_

### H-243 · P13-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 11:46
**Question** : Quel statut pour « en attente d'approbation » et pour un refus ?
**Hypothèse retenue par défaut** : PLANIFIE réutilisé pour l'attente, ANNULE pour un refus (motif dans commentaire), sans nouveau statut
**Impact si l'hypothèse est fausse** : Ajouter EN_ATTENTE_APPROBATION et REFUSE au CHECK, à l'enum et migrer si on veut distinguer
**Réponse utilisateur** : _en attente_

### H-244 · P13-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 11:46
**Question** : Qui approuve un déploiement en PROD ?
**Hypothèse retenue par défaut** : Tout chef (ChefService, ChefDivision, Directeur) dont le périmètre contient le projet, jamais l'auteur de la demande (séparation des tâches) ; agents et observateurs 403 ; sans délégation ni quorum
**Impact si l'hypothèse est fausse** : Règle à ajuster dans ExigerApprobateur
**Réponse utilisateur** : _en attente_

### H-245 · P13-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 11:46
**Question** : Le rollback PROD exige-t-il une approbation, quelle cible ?
**Hypothèse retenue par défaut** : Oui, même règle sans dispense d'urgence ; cible = dernière version REUSSI différente de l'actuelle (un second rollback vise donc la version remplacée) ; tickets inclus vides
**Impact si l'hypothèse est fausse** : Dérogation d'urgence à ajouter ; cible à restreindre
**Réponse utilisateur** : _en attente_

### H-246 · P13-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 11:46
**Question** : Expiration et notification des demandes d'approbation ?
**Hypothèse retenue par défaut** : Pas d'expiration ; aucune notification des approbateurs (à brancher via événements de domaine) ; date de début conservée à l'approbation
**Impact si l'hypothèse est fausse** : L'approbateur doit consulter l'historique pour voir les demandes PLANIFIE
**Réponse utilisateur** : _en attente_

### H-247 · P13-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 12:07
**Question** : Approuver une demande PROD sur un projet clos ou après arrêt du processus ?
**Hypothèse retenue par défaut** : ApprouverAsync ne revérifie pas l'écriture projet (vérifiée à la demande) : un projet clos avec demande en attente peut encore être approuvé ; une exécution EN_COURS sans pipeline après arrêt entre commit et appel GitLab n'est pas reprise (comme T02)
**Impact si l'hypothèse est fausse** : Ajouter ExigerEcriture à l'approbation et une reprise des exécutions orphelines
**Réponse utilisateur** : _en attente_

### H-248 · P13-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 15:42
**Question** : Comment calculer fréquence, délai et taux d'échec DORA ?
**Hypothèse retenue par défaut** : Fenêtre sur FinLe (sinon DebutLe), REUSSI et ECHEC seuls ; fréquence = REUSSI hors rollback par semaine ; délai = médiane et moyenne de FinLe - DebutLe (l'historique ne porte pas les dates des tickets) ; taux d'échec = (ECHEC + REUSSI suivi d'un rollback) / (REUSSI + ECHEC) hors rollbacks
**Impact si l'hypothèse est fausse** : Écart avec la formule du backlog ; délai à repartir de la date de fusion du premier ticket inclus
**Réponse utilisateur** : _en attente_

### H-249 · P13-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 15:42
**Question** : Comment calculer le temps de rétablissement et le classement ?
**Hypothèse retenue par défaut** : Médiane entre le premier échec d'une série et le REUSSI suivant (échec non rétabli ignoré) ; classement = niveau le plus faible des indicateurs calculables, seuils documentés (fréquence 7/1/0,25 par semaine, délai 24/168/720 h, échec 5/10/15 %, rétablissement 1/24/168 h)
**Impact si l'hypothèse est fausse** : Seuils à valider avec les parties prenantes
**Réponse utilisateur** : _en attente_

### H-250 · P13-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 15:42
**Question** : Quel périmètre et quel environnement pour les indicateurs ?
**Hypothèse retenue par défaut** : Par projet et par environnement seulement (PROD par défaut), pas d'agrégat par niveau hiérarchique ; jours 1..365 sinon 400
**Impact si l'hypothèse est fausse** : Agrégat hiérarchique à ajouter suivant le patron du Reporting
**Réponse utilisateur** : _en attente_

### H-251 · P13-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-09 15:42
**Question** : Où sont les actions d'approbation et le graphique ?
**Hypothèse retenue par défaut** : Approbation/refus PROD sur la page Historique ; Sonder, Déployer, Rollback sur la page Environnements ; cartes DORA sans graphique Chart.js ; dialogue de saisie sans FluentValidation partagé
**Impact si l'hypothèse est fausse** : CSS et pages vérifiés par bUnit seulement, revue visuelle requise
**Réponse utilisateur** : _en attente_

### H-252 · P14-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 09:42
**Question** : Quels schémas et quelles tables pour cadrage, exigences et écrans ?
**Hypothèse retenue par défaut** : 14 tables dans 3 schémas : cadrage (idee, session_atelier, post_it, vote), exigences au pluriel (exigence, user_story, critere_acceptation, regle_gestion, terme_glossaire, demande_changement, lien_tracabilite), conception (ecran, champ_ecran, action_ecran) ; 81 tables au total ; analyse est un mot réservé PostgreSQL et un schéma exigence ferait collision avec l'entité (CS0118)
**Impact si l'hypothèse est fausse** : Renommer un schéma impose une nouvelle migration et une régénération
**Réponse utilisateur** : _en attente_

### H-253 · P14-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 09:42
**Question** : Comment modéliser la traçabilité ?
**Hypothèse retenue par défaut** : Une seule table typée exigences.lien_tracabilite : exigence_id et une cible parmi écran, ticket, entité du modèle, règle de gestion (clés étrangères réelles, num_nonnulls = 1, index unique partiel par cible) ; cas d'utilisation, test et merge request hors périmètre
**Impact si l'hypothèse est fausse** : Colonnes ou tables à ajouter en P15 (recette) ou pour les MR
**Réponse utilisateur** : _en attente_

### H-254 · P14-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 09:42
**Question** : Périmètre, numérotation et rattachement des idées ?
**Hypothèse retenue par défaut** : projet_id sur les racines seulement (les enfants passent par leur parent) ; idée rattachée à un projet existant (NOT NULL) ; numéro (projet_id, numero) jamais réutilisé, comme ticket ; un vote par agent et par cible
**Impact si l'hypothèse est fausse** : Dénormaliser projet_id pour le reporting ; idées avant création du projet impossibles
**Réponse utilisateur** : _en attente_

### H-255 · P14-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 09:42
**Question** : Conversions et cohérence inter-projets ?
**Hypothèse retenue par défaut** : Idée ou post-it vers exigence en SET NULL ; user story vers ticket par user_story.ticket_id ; post_it.contenu renommé libelle ; la cohérence de projet entre cibles est laissée aux services des tâches suivantes
**Impact si l'hypothèse est fausse** : Risque de liens inter-projets tant que les services ne les contrôlent pas
**Réponse utilisateur** : _en attente_

### H-256 · P14-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 10:32
**Question** : Couleur des post-its et votes sur idées ?
**Hypothèse retenue par défaut** : Pas de colonne couleur (le front regroupe par champ groupe) ; votes sur post-it seulement, limite fixe de 5 votes par agent et par session ; votes sur idée non livrés
**Impact si l'hypothèse est fausse** : Ajouter une colonne couleur (schéma, MLD, migration) ou l'API de vote d'idée
**Réponse utilisateur** : _en attente_

### H-257 · P14-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 10:32
**Question** : Conversion post-it ou idée en ticket ?
**Hypothèse retenue par défaut** : Non livrée : un ticket exige phase et tâche ; seule la conversion en exigence existe (statut Brouillon, source et lien conservés, 409 si déjà convertie)
**Impact si l'hypothèse est fausse** : Cas d'usage de conversion en ticket à ajouter
**Réponse utilisateur** : _en attente_

### H-258 · P14-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 10:33
**Question** : Mode anonyme et droits des participants ?
**Hypothèse retenue par défaut** : Anonymat fixé à la création de la session ; l'auteur n'est jamais renvoyé (EstMien ne révèle que l'identité de l'appelant) ; animateur = créateur, chef = rôle hiérarchique non agent ; les autres modifient seulement leurs propres post-its ; session terminée 409, limites 200 post-its
**Impact si l'hypothèse est fausse** : Règles à ajuster
**Réponse utilisateur** : _en attente_

### H-259 · P14-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 10:33
**Question** : Minuteur et orchestration des exigences ?
**Hypothèse retenue par défaut** : Minuteur calculé par l'horloge serveur, expiration déduite côté client sans job serveur, écriture permise après expiration ; pas d'Orchestration/Exigences ni CRUD d'exigences (conversion portée par AtelierOrchestrator et IdeeOrchestrator)
**Impact si l'hypothèse est fausse** : Job d'expiration ou refus d'écriture à ajouter ; CRUD exigences en T04
**Réponse utilisateur** : _en attente_

### H-260 · P14-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 13:49
**Question** : Où stocker le scoring RICE et selon quelles formules ?
**Hypothèse retenue par défaut** : 3 colonnes ajoutées à cadrage.idee (reach, impact, confiance) ; effort 1..5 partagé entre RICE et valeur/effort ; RICE = R×I×C÷E, impact dans {0,25 ; 0,5 ; 1 ; 2 ; 3}, confiance de 0 à 1 (UI 100/80/50 %), arrondi à 2 décimales AwayFromZero
**Impact si l'hypothèse est fausse** : Échelle d'effort à changer par migration si on veut des personnes-mois
**Réponse utilisateur** : _en attente_

### H-261 · P14-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 13:49
**Question** : Comment classer les idées incomplètes et la priorité MoSCoW ?
**Hypothèse retenue par défaut** : Idée aux critères incomplets : « Non évalué », sans rang, après les classées ; MoSCoW reste sur l'exigence (priorite), pas de colonne sur l'idée
**Impact si l'hypothèse est fausse** : Colonne MoSCoW sur idee à ajouter si voulu
**Réponse utilisateur** : _en attente_

### H-262 · P14-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 13:49
**Question** : Que fait-on de l'empathy map et des post-its sans groupe ?
**Hypothèse retenue par défaut** : Type présent au schéma mais hors des 6 modèles : traité comme libre ; post-it sans groupe accepté, seul un groupe hors modèle est refusé (422) ; un post-it existant hors modèle ne peut plus être modifié sans rattachement
**Impact si l'hypothèse est fausse** : Groupe obligatoire ou entrée de catalogue à ajouter
**Réponse utilisateur** : _en attente_

### H-263 · P14-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 13:50
**Question** : Quel contenu pour la note de cadrage ?
**Hypothèse retenue par défaut** : 7 sections fixes, Markdown généré en code simple (pas Scriban) ; idées retenues ou converties classées RICE, exigences Must, risques tirés du SWOT, prochaines étapes en compteurs ; contenu échappé, jamais d'auteur cité
**Impact si l'hypothèse est fausse** : Règles de NoteCadrage à ajuster
**Réponse utilisateur** : _en attente_

### H-264 · P14-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 15:24
**Question** : Comment versionner une exigence après une demande de changement ?
**Hypothèse retenue par défaut** : Numéro stable EXG-nnn + colonne version ; une demande acceptée crée une nouvelle ligne en version+1, courante et Validée ; l'ancienne devient Obsolète, en lecture seule et consultable ; user stories et liens de traçabilité migrent vers la version courante ; idee_id/post_it_id restent sur la v1 (conversion toujours « déjà convertie »)
**Impact si l'hypothèse est fausse** : Trois colonnes ajoutées à exigence (version, version_precedente_id, est_courante) et deux à demande_changement ; unicité (projet, numéro, version)
**Réponse utilisateur** : _en attente_

### H-265 · P14-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 15:24
**Question** : Quels statuts pour les demandes de changement ?
**Hypothèse retenue par défaut** : CHECK existant conservé (SOUMISE, EN_ANALYSE, ACCEPTEE, REJETEE, REALISEE) : pas de Brouillon, Soumise à la création, Analysée = EN_ANALYSE, Validée = ACCEPTEE, REALISEE inutilisé
**Impact si l'hypothèse est fausse** : Ajouter BROUILLON au CHECK si voulu
**Réponse utilisateur** : _en attente_

### H-266 · P14-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 15:24
**Question** : Qui décide et selon quelles règles ?
**Hypothèse retenue par défaut** : Chef (rôle non agent) dont le périmètre contient le projet, jamais le demandeur (403) ; accepter exige l'analyse d'impact (422) ; rejet avec motif obligatoire ; décision sous verrou projet, 409 si déjà décidée ; exigence Validée/Rejetée réservée aux chefs, sans séparation des tâches
**Impact si l'hypothèse est fausse** : Règles à ajuster
**Réponse utilisateur** : _en attente_

### H-267 · P14-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 15:24
**Question** : Qu'est-ce qui n'est pas livré ?
**Hypothèse retenue par défaut** : Estimation des user stories (pas de colonne), conversion user story vers ticket, détail d'impact par composant (une seule colonne impact_charge_jh, 0 à 9999), notification du demandeur à la décision ; critère Gherkin en 3 champs d'une ligne (500 max, 50 par story) ; glossaire unique sans casse ; docs/modules/modelisation.md non recalé
**Impact si l'hypothèse est fausse** : Fonctions à ajouter ensuite ; la documentation de modélisation affiche encore 821 écarts
**Réponse utilisateur** : _en attente_

### H-268 · P14-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-10 15:47
**Question** : Services/Cadrage/AtelierService utilise Contracts.Cadrage.LimitesCadrage (constantes) : entorse à « Services ne dépend pas de Contracts » ?
**Hypothèse retenue par défaut** : Dette héritée de P14-T02 : seules deux constantes de limites (post-its par session, votes par agent) sont lues dans Contracts, aucun DTO ; le test d'architecture le tolère ; à déplacer vers Common lors d'une prochaine passe
**Impact si l'hypothèse est fausse** : Couplage Services→Contracts à supprimer pour respecter strictement les couches
**Réponse utilisateur** : _en attente_

### H-269 · P14-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-11 09:14
**Question** : Comment représenter l'arborescence des écrans ?
**Hypothèse retenue par défaut** : conception.ecran n'a pas de parent : arbre = modules fonctionnels puis écrans, parcours portés par action_ecran.ecran_cible_id ; boucles de parcours permises, aucun contrôle de cycle
**Impact si l'hypothèse est fausse** : Colonne parent, migration et contrôle de cycle à ajouter si l'arborescence stricte est voulue
**Réponse utilisateur** : _en attente_

### H-270 · P14-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-11 09:14
**Question** : Positions du wireframe, longueur et visibilité des champs ?
**Hypothèse retenue par défaut** : Positions x/y non stockées (ordre des champs en grille à deux colonnes, le glisser-déposer renumérote) ; longueur effective = celle de l'attribut, surcharge validée en unitaire mais non exposée par l'API ; lecture seule et visibilité non gérées
**Impact si l'hypothèse est fausse** : Colonnes dédiées sur champ_ecran et migration
**Réponse utilisateur** : _en attente_

### H-271 · P14-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-11 09:14
**Question** : Comment la fiche écran alimente-t-elle le générateur ?
**Hypothèse retenue par défaut** : Par ecran.entite_id (écran de plus petit numéro si plusieurs), seulement pour les entités du modèle généré ; le template front-page-edition ne consomme que l'ordre et l'obligatoire effectif, puis les attributs absents de la fiche ; composant et actions exposés dans entite.ecran mais inutilisés par les templates ; sans fiche la sortie est inchangée
**Impact si l'hypothèse est fausse** : Correspondance par nom technique et templates liste/détail à étendre
**Réponse utilisateur** : _en attente_

### H-272 · P14-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-11 09:14
**Question** : Quelles entités pour une fiche écran ?
**Hypothèse retenue par défaut** : Le front liste les entités de tous les modèles du projet (Entité (Modèle vN)) ; le serveur impose seulement un modèle du même projet
**Impact si l'hypothèse est fausse** : Restreindre à un modèle précis
**Réponse utilisateur** : _en attente_

### H-273 · P14-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-11 15:28
**Question** : Comment traiter les maillons cas d'utilisation et test, et les merge requests ?
**Hypothèse retenue par défaut** : Aucune table pour cas d'utilisation et test (recette en P15) : colonnes « non disponibles », hors détection, trou ExigenceSansTest jamais émis ; les MR se déduisent des commentaires [gitlab:chemin!iid] des tickets liés du même projet, en lecture seule, sans créer de trou
**Impact si l'hypothèse est fausse** : Brancher ces maillons quand ils seront modélisés
**Réponse utilisateur** : _en attente_

### H-274 · P14-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-11 15:28
**Question** : Quelles exigences et quels maillons entrent dans la détection de trous ?
**Hypothèse retenue par défaut** : Seules les exigences courantes À valider ou Validée comptent ; écran et entité exigés pour une exigence fonctionnelle, ticket exigé pour toute exigence prise en compte ; entité sans exigence = entité principale d'un écran ; règles de gestion affichées sans créer de trou ; tous les écrans comptent
**Impact si l'hypothèse est fausse** : Le nombre de trous change (règles centralisées dans DetecteurTrousTracabilite)
**Réponse utilisateur** : _en attente_

### H-275 · P14-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-11 15:28
**Question** : Où l'utilisateur crée-t-il les liens de traçabilité ?
**Hypothèse retenue par défaut** : Ni API ni écran de création ou suppression des liens exigences.lien_tracabilite n'existe : la matrice ne lit que des liens existants, les tests les insèrent en SQL
**Impact si l'hypothèse est fausse** : En usage réel la matrice reste vide tant qu'un écran de gestion des liens n'existe pas : à planifier
**Réponse utilisateur** : _en attente_

### H-276 · P14-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-11 15:28
**Question** : Plafond et export ?
**Hypothèse retenue par défaut** : Au-delà de 5000 exigences ou écrans : 400 plutôt qu'une troncature ; export CSV seul, séparateur point-virgule, UTF-8 avec BOM, libellés en français côté serveur ; formules neutralisées
**Impact si l'hypothèse est fausse** : Pagination et traduction de l'export à ajouter si besoin
**Réponse utilisateur** : _en attente_

### H-277 · P15-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-12 13:42
**Question** : Dans quelle tâche créer le ticket d'anomalie (ticket.tache_id obligatoire) ?
**Hypothèse retenue par défaut** : TacheId obligatoire dans CreerAnomalieDto ; la page propose un sélecteur de tâches du projet
**Impact si l'hypothèse est fausse** : Si fausse : résolution automatique d'une tâche Recette, sans changement de schéma
**Réponse utilisateur** : _en attente_

### H-278 · P15-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-12 13:42
**Question** : Quel plan permet de lancer une campagne ?
**Hypothèse retenue par défaut** : Plan non archivé avec au moins un cas actif (pas nécessairement Valide), sinon 409
**Impact si l'hypothèse est fausse** : À durcir si la recette exige un plan validé
**Réponse utilisateur** : _en attente_

### H-279 · P15-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-12 13:42
**Question** : Comment calculer la couverture des exigences ?
**Hypothèse retenue par défaut** : Exigences courantes hors Rejetee/Obsolete ; un cas actif d'un plan non archivé couvre l'exigence de même numéro ; EnEchec si dernier résultat Echec/Bloque, Passee si tous Passe/NonApplicable, sinon NonExecutee ; pourcentage couvertes/total arrondi à 0,1
**Impact si l'hypothèse est fausse** : Changer la règle modifie CalculCouverture uniquement
**Réponse utilisateur** : _en attente_

### H-280 · P15-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-12 13:42
**Question** : Cycle de vie des exécutions et campagnes ?
**Hypothèse retenue par défaut** : Exécution exécutée non modifiable (409), re-test pour recommencer ; campagne démarrée à la première exécution, fermée par Terminer ; validation du PV hors périmètre (P15-T06)
**Impact si l'hypothèse est fausse** : Faible
**Réponse utilisateur** : _en attente_

### H-281 · P15-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-12 13:43
**Question** : Qui peut écrire dans la recette ?
**Hypothèse retenue par défaut** : ExigerEcritureAsync comme le module exigences (observateur : 403), sans restriction aux chefs
**Impact si l'hypothèse est fausse** : Ajouter une restriction de rôle si nécessaire
**Réponse utilisateur** : _en attente_

### H-282 · P15-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-26 09:09
**Question** : SLA de correction des vulnérabilités par criticité ?
**Hypothèse retenue par défaut** : Critique 7 j, élevée 30 j, moyenne 90 j, faible 180 j (constantes dans DelaiCorrection.cs)
**Impact si l'hypothèse est fausse** : Changer 4 constantes ou passer en référentiel
**Réponse utilisateur** : _en attente_

### H-283 · P15-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-26 09:09
**Question** : Comment dériver criticité et sévérité de ticket d'un constat GitLab ?
**Hypothèse retenue par défaut** : Criticité = sévérité GitLab (Info/Unknown = aucune, absente = moyenne) ; CVSS 3.1 base seulement, score issu de cvss_vectors si présent ; ticket Critique→Critique, Élevée→Majeure, autres→Mineure
**Impact si l'hypothèse est fausse** : Score souvent nul si GitLab ne fournit pas le vecteur ; mapping à ajuster
**Réponse utilisateur** : _en attente_

### H-284 · P15-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-26 09:09
**Question** : Cible et dédoublonnage de l'import de rapport ?
**Hypothèse retenue par défaut** : TacheId choisie par l'appelant (un ticket exige une tâche) ; empreinte SHA-256 source|CVE-ou-nom|emplacement ; constat corrigé puis réapparu non rouvert ; pas de calcul de dépassement de SLA
**Impact si l'hypothèse est fausse** : Doublons possibles si la ligne SAST décale ; pas de réouverture automatique
**Réponse utilisateur** : _en attente_

### H-285 · P15-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-26 09:29
**Question** : Quel paramètre impose la checklist de sécurité avant validation de phase ?
**Hypothèse retenue par défaut** : securite.checklist_obligatoire_phase (BOOLEEN, défaut false) ; vrai : phase sans checklist ou incomplète refusée (409) ; tous les points doivent être jugés, pas forcément conformes
**Impact si l'hypothèse est fausse** : Garde-fou inactif par défaut
**Réponse utilisateur** : _en attente_

### H-286 · P15-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-26 09:29
**Question** : Où s'applique le garde-fou et quels modèles de checklist ?
**Hypothèse retenue par défaut** : Soumission et approbation du dernier niveau de validation (pas au démarrage) ; modèles OWASP Top 10 2021 et ASVS 4.0 en catalogue statique, NATIONAL/AUTRE refusés ; seuils de risque Faible ≤4, Moyen ≤9, Élevé ≤16, Critique au-delà
**Impact si l'hypothèse est fausse** : Catalogue à passer en base si des modèles personnalisés sont voulus
**Réponse utilisateur** : _en attente_

### H-287 · P15-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-26 09:41
**Question** : Faut-il une table PV dédiée et un export HTML/PDF du PV ?
**Hypothèse retenue par défaut** : Le PV est une vue de qualite.campagne_test (reserves, valide_par_id, valide_le, statut VALIDEE) ; commentaire de validation stocké dans reserves ; livré en JSON seulement ; couverture non figée dans le PV
**Impact si l'hypothèse est fausse** : Plusieurs signataires, versions du PV, export imprimable ou couverture figée demanderaient migration et export
**Réponse utilisateur** : _en attente_

### H-288 · P15-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-26 09:41
**Question** : Qui peut valider un PV de recette ?
**Hypothèse retenue par défaut** : Chef de projet actif, ou chef de l'entité détentrice / délégataire du droit Affecter, avec l'écriture sur le projet ; membre simple et observateur : 403
**Impact si l'hypothèse est fausse** : Règle de validation métier à ajuster
**Réponse utilisateur** : _en attente_

### H-289 · P16-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-26 16:06
**Question** : Quels types d'éléments le wiki peut-il lier ?
**Hypothèse retenue par défaut** : Seuls [[ticket:NUMERO]] ; titre masqué hors périmètre
**Impact si l'hypothèse est fausse** : Ajouter exigence/tâche = une alternative dans LiensWiki + requête de titres
**Réponse utilisateur** : _en attente_

### H-290 · P16-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-26 16:06
**Question** : Faut-il des pages front pour le wiki dans cette tâche ?
**Hypothèse retenue par défaut** : Non : migration, MLD, API et tests seulement (comme P15-T04/T05)
**Impact si l'hypothèse est fausse** : 4 dossiers front restent comptés en STRUCT-MODULE
**Réponse utilisateur** : _en attente_

### H-291 · P16-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-26 16:06
**Question** : Les modèles de pages sont-ils propres à chaque projet ?
**Hypothèse retenue par défaut** : Non : catalogue fixe en code (compte rendu, décision, procédure, spécification)
**Impact si l'hypothèse est fausse** : Modèles par projet = nouvelle table
**Réponse utilisateur** : _en attente_

### H-292 · P16-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-26 16:06
**Question** : Limite de la comparaison de versions ?
**Hypothèse retenue par défaut** : Refus (422) au-delà de 4 millions de produits de lignes
**Impact si l'hypothèse est fausse** : Seuil à ajuster si pages très longues
**Réponse utilisateur** : _en attente_

### H-293 · P16-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 08:58
**Question** : Quel est le format officiel des livrables Word/PDF ?
**Hypothèse retenue par défaut** : A4 portrait, Arial, bleu 004C8C, page de garde avec sigle/entité, sommaire, en-tête/pied de page (prolonge H-007)
**Impact si l'hypothèse est fausse** : Mise en page à adapter si un modèle officiel est fourni
**Réponse utilisateur** : _en attente_

### H-294 · P16-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 08:58
**Question** : Quel modèle de domaine et quels diagrammes documenter ?
**Hypothèse retenue par défaut** : Dernière version du modèle ; MCD/classes en SVG dans le Word, autres types en texte source, tous en annexe du PDF
**Impact si l'hypothèse est fausse** : Anciens lecteurs Word affichent un blanc pour le SVG
**Réponse utilisateur** : _en attente_

### H-295 · P16-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 08:58
**Question** : Contenu de chaque livrable ?
**Hypothèse retenue par défaut** : SFG=exigences+glossaire ; SFD=user stories, règles, écrans ; DAT=génération, schémas, environnements, dépôts ; cahier de recette=plans, cas, campagnes sans résultats (PV en P15-T06)
**Impact si l'hypothèse est fausse** : Sections à enrichir sur demande
**Réponse utilisateur** : _en attente_

### H-296 · P16-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 08:58
**Question** : Faut-il un bouton de téléchargement front ?
**Hypothèse retenue par défaut** : Non : API seule dans cette tâche ; valeurs de listes affichées sous leur code
**Impact si l'hypothèse est fausse** : Page front et libellés traduits à prévoir
**Réponse utilisateur** : _en attente_

### H-297 · P16-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 09:28
**Question** : Faut-il un front Scrum dans cette tâche ?
**Hypothèse retenue par défaut** : Non : API seule (comme P15-T04/T05)
**Impact si l'hypothèse est fausse** : Pages sprint, poker, rétrospective à prévoir
**Réponse utilisateur** : _en attente_

### H-298 · P16-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 09:28
**Question** : Unité de planification et cartes de poker ?
**Hypothèse retenue par défaut** : Points d'histoire portés par sprint_ticket.points ; cartes 0,0.5,1,2,3,5,8,13,21,34,55,89 ; ticket sans points = 0
**Impact si l'hypothèse est fausse** : Estimation en heures du ticket non utilisée
**Réponse utilisateur** : _en attente_

### H-299 · P16-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 09:28
**Question** : Comment sont calculés burndown, burnup et CFD ?
**Hypothèse retenue par défaut** : Reconstruits depuis commun.historique (statut initial supposé À faire) ; ligne idéale linéaire du périmètre initial à 0 ; changement hors application non vu
**Impact si l'hypothèse est fausse** : Pas de table de snapshots
**Réponse utilisateur** : _en attente_

### H-300 · P16-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 09:28
**Question** : Règles de sprint, capacité, poker, rétrospective ?
**Hypothèse retenue par défaut** : Un sprint EN_COURS par projet, sans chevauchement ; ticket dans un seul sprint non clôturé ; capacité = somme des disponibilités (défaut jours ouvrés moins absences, non pondérée par quota) ; une rétrospective par sprint (BIEN/A_AMELIORER/ACTION) ; poker : votes cachés jusqu'à révélation
**Impact si l'hypothèse est fausse** : Règles à ajuster selon retour utilisateur
**Réponse utilisateur** : _en attente_

### H-301 · P16-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 10:14
**Question** : Que signifie « ticket bloqué > N jours » ?
**Hypothèse retenue par défaut** : est_bloquant et statut hors catégorie TERMINE ; jours civils depuis le dernier changement de statut (sinon création) ; strict ; règle temporelle exécutée une fois par séjour dans un statut
**Impact si l'hypothèse est fausse** : Pas de relance quotidienne
**Réponse utilisateur** : _en attente_

### H-302 · P16-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 10:14
**Question** : Profondeur de chaînage maximale et alerte ?
**Hypothèse retenue par défaut** : 5 ; au-delà BOUCLE au journal et notification AUTOMATISATION au chef de projet
**Impact si l'hypothèse est fausse** : Publication en mémoire sans outbox : crash après commit = règles non exécutées
**Réponse utilisateur** : _en attente_

### H-303 · P16-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 10:14
**Question** : Droits et portée des actions ?
**Hypothèse retenue par défaut** : Actions en tant que système (CHANGER_STATUT vérifie seulement l'appartenance au workflow) ; gestion des règles réservée au chef de projet/chef d'entité et délégataires ; ESCALADER = priorité +1 et notification du chef de projet ; tickets seulement ; 5 actions max
**Impact si l'hypothèse est fausse** : Transitions et rôles non contrôlés par les règles
**Réponse utilisateur** : _en attente_

### H-304 · P16-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 10:14
**Question** : Front, paramètre d'alerte existant et horaire du job ?
**Hypothèse retenue par défaut** : Pas de front (API seule) ; alerte.delai_ticket_bloque_jours non utilisé (durée par règle) ; job quotidien 06:30 Africa/Casablanca
**Impact si l'hypothèse est fausse** : Pages de gestion des règles à prévoir
**Réponse utilisateur** : _en attente_

### H-305 · P16-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 10:51
**Question** : Front et versionnement de l'API publique ?
**Hypothèse retenue par défaut** : Pas de front (API seule) ; /api/v1 = alias de /api réécrit avant routage, jeton accepté uniquement sur /api/v1, pas de document OpenAPI séparé
**Impact si l'hypothèse est fausse** : Pages jetons/webhooks et OpenAPI v1 à prévoir
**Réponse utilisateur** : _en attente_

### H-306 · P16-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 10:51
**Question** : Portée des webhooks et stockage du secret ?
**Hypothèse retenue par défaut** : Webhook rattaché à un projet, géré par chef de projet/chef d'entité ; secret stocké en clair en base (nécessaire pour signer), jamais renvoyé ni journalisé ; pas de rotation (supprimer/recréer)
**Impact si l'hypothèse est fausse** : Chiffrement au repos à prévoir avec la gestion des secrets (P18)
**Réponse utilisateur** : _en attente_

### H-307 · P16-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 10:51
**Question** : Fiabilité de la livraison des webhooks ?
**Hypothèse retenue par défaut** : File en mémoire sans outbox, 3 essais (1 s, 5 s), envois séquentiels, pas de journal de livraison ; redémarrage = livraisons perdues ; URL https publiques uniquement (SSRF), même en développement
**Impact si l'hypothèse est fausse** : Outbox et journal à prévoir si besoin de garanties
**Réponse utilisateur** : _en attente_

### H-308 · P16-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 10:51
**Question** : Limites des jetons ?
**Hypothèse retenue par défaut** : 120 requêtes/min par jeton (réglable ApiPublique:LimiteParMinute), 20 jetons actifs/agent, 10 webhooks/projet, validité 1 à 365 jours ; pas de dernier_usage ; un jeton ne peut pas gérer les jetons
**Impact si l'hypothèse est fausse** : Limite non paramétrable par jeton
**Réponse utilisateur** : _en attente_

### H-309 · P16-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 11:12
**Question** : Front et transport du fichier d'import ?
**Hypothèse retenue par défaut** : Pas de front (API seule) ; contenu en JSON base64, 5 Mo et 1000 éléments max
**Impact si l'hypothèse est fausse** : Assistant de correspondance à construire sur la simulation
**Réponse utilisateur** : _en attente_

### H-310 · P16-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 11:12
**Question** : Que devient la structure source (responsables, hiérarchie) ?
**Hypothèse retenue par défaut** : Responsables/assignés non importés ; hiérarchies aplaties (epic Jira = tâche) ; parents rapprochés par clé ; dates de fin → DateFinPrevue
**Impact si l'hypothèse est fausse** : Affectations à refaire après import
**Réponse utilisateur** : _en attente_

### H-311 · P16-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 11:12
**Question** : Règle tâche/ticket et statuts à l'import ?
**Hypothèse retenue par défaut** : Types bug/incident/sous-tâche/question = tickets (modifiable), le reste = tâches ; statut résolu par correspondance explicite, nom, catégorie, sinon initial ; statut posé sans suivre les transitions du workflow
**Impact si l'hypothèse est fausse** : Lignes rejetées si le type de ticket par défaut est absent
**Réponse utilisateur** : _en attente_

### H-312 · P16-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-27 11:12
**Question** : Événements publiés à l'import ?
**Hypothèse retenue par défaut** : Aucun événement (webhooks/automatisation) par élément importé, seul le glissement de planning
**Impact si l'hypothèse est fausse** : Pas de rafale de notifications ; règles non déclenchées
**Réponse utilisateur** : _en attente_

### H-313 · P17-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 10:03
**Question** : Quel est le périmètre de la recherche globale ?
**Hypothèse retenue par défaut** : Projets, tâches, tickets, agents, filtrés par périmètre ; exigences, wiki et commentaires non inclus ; accessible à tout agent authentifié
**Impact si l'hypothèse est fausse** : Extension = nouvelles projections + index GIN
**Réponse utilisateur** : _en attente_

### H-314 · P17-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 10:03
**Question** : Racinisation et extraits ?
**Hypothèse retenue par défaut** : websearch_to_tsquery en configuration française sans recherche par préfixe (« affect » ne trouve pas forcément « affectation ») ; extraits tronqués à 160 caractères sans ts_headline
**Impact si l'hypothèse est fausse** : Recherche par préfixe à ajouter si besoin
**Réponse utilisateur** : _en attente_

### H-315 · P17-T01
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 10:04
**Question** : Quelles commandes dans la palette Ctrl+K ?
**Hypothèse retenue par défaut** : 9 pages ouvertes à tout agent + aide des raccourcis, pour ne jamais mener à une page interdite ; palette pilotée au clavier, JS (palette.js) non testé en navigateur
**Impact si l'hypothèse est fausse** : Commandes d'action métier à ajouter plus tard
**Réponse utilisateur** : _en attente_

### H-316 · P17-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 10:32
**Question** : Que signifie « filtres combinables » ?
**Hypothèse retenue par défaut** : Réalisé par le langage de requête (ET/OU/NON, parenthèses) saisi dans un champ, avec la liste des champs à l'écran ; pas de constructeur visuel de filtres
**Impact si l'hypothèse est fausse** : Constructeur visuel à ajouter si besoin
**Réponse utilisateur** : _en attente_

### H-317 · P17-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 10:32
**Question** : Cibles et partage des vues ?
**Hypothèse retenue par défaut** : Cibles projets, tâches, tickets (agents exclus) ; vue partagée = lisible par les agents de l'entité choisie et de ses sous-entités, un chef au-dessus ne la voit pas sauf entité englobante ; propriétaire seul modifie/supprime ; dernier écrit gagne
**Impact si l'hypothèse est fausse** : Règle de visibilité à confirmer
**Réponse utilisateur** : _en attente_

### H-318 · P17-T02
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 10:32
**Question** : Syntaxe des valeurs et messages ?
**Hypothèse retenue par défaut** : Codes stockés insensibles à la casse (priorite >= HAUTE = OU d'égalités selon l'ordre de l'énumération) ; statut = code du workflow, categorie = A_FAIRE/EN_COURS/TERMINE ; texte insensible à la casse ; messages d'erreur en français seulement ; != et comparaisons sur énumération nullable excluent les NULL
**Impact si l'hypothèse est fausse** : Messages à traduire en/ar
**Réponse utilisateur** : _en attente_

### H-319 · P17-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 10:50
**Question** : Où stocker favoris et récents, et quels éléments ?
**Hypothèse retenue par défaut** : localStorage par utilisateur (pas de table de préférences, pas de synchro entre navigateurs) ; favoris limités aux pages du catalogue de la palette, 5 récents max ; pas de favori d'entité (ticket/projet)
**Impact si l'hypothèse est fausse** : Favoris d'entités = endpoint périmètré à prévoir
**Réponse utilisateur** : _en attente_

### H-320 · P17-T03
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 10:50
**Question** : Contenu de « Ma journée » (réunions, temps à saisir) ?
**Hypothèse retenue par défaut** : Réunions omises (aucune entité réunion dans le modèle) ; échéances du jour = api/moi/tickets à DateEcheance = aujourd'hui + tâche prochaine à DateFinPrevue = aujourd'hui, date du navigateur ; temps à saisir = jour ouvré lundi-vendredi sans saisie, jours fériés ignorés
**Impact si l'hypothèse est fausse** : Réunions à ajouter si un module réunion apparaît
**Réponse utilisateur** : _en attente_

### H-321 · P17-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 11:00
**Question** : Que couvre la lecture hors ligne ?
**Hypothèse retenue par défaut** : Coquille de l'application et ressources statiques uniquement ; aucune donnée d'API mise en cache (aucune fuite entre utilisateurs, rien à purger à la déconnexion) ; hors ligne, les pages s'ouvrent mais leurs données affichent l'état d'erreur avec un bandeau
**Impact si l'hypothèse est fausse** : Données hors ligne = stockage par utilisateur purgé à la déconnexion, à prévoir
**Réponse utilisateur** : _en attente_

### H-322 · P17-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 11:00
**Question** : Comment tester le mode hors ligne (E2E) ?
**Hypothèse retenue par défaut** : Playwright absent du dépôt : test automatisé du contenu du service worker (ressources, stratégies, exclusions API/auth) et du composant, sans navigateur réel ; enregistrement, installation et navigation hors ligne réelles non vérifiés
**Impact si l'hypothèse est fausse** : E2E navigateur à ajouter si Playwright est introduit
**Réponse utilisateur** : _en attente_

### H-323 · P17-T04
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 11:00
**Question** : Mises à jour et icônes de la PWA ?
**Hypothèse retenue par défaut** : Navigations servies depuis index.html en cache (gabarit Blazor), mise à jour appliquée au rechargement suivant sans écran dédié ; icônes 192/512 dérivées du logo, sans variante maskable
**Impact si l'hypothèse est fausse** : Écran de mise à jour et icône maskable à prévoir
**Réponse utilisateur** : _en attente_

### H-324 · P17-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 11:20
**Question** : Peut-on ajuster le jeton --text-tertiary de la charte pour le contraste ?
**Hypothèse retenue par défaut** : Oui, une seule valeur : #9CA3AF (2,5:1) → #667085 (≥ 4,5:1) dans app.gp.css, app.css de la charte intact ; la distinction avec --text-secondary (#6B7280) est réduite ; test de contraste ajouté dans CharteTests
**Impact si l'hypothèse est fausse** : Décision charte à confirmer par l'utilisateur
**Réponse utilisateur** : _en attente_

### H-325 · P17-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 11:20
**Question** : Quelle est la portée de l'audit axe et de la déclaration ?
**Hypothèse retenue par défaut** : 19 tests (15 pages en français, connexion, accessibilité, 2 pages en arabe), Chromium seul, directeur A0001, base de démonstration avec un projet vide ; déclaration « partiellement conforme » RGAA 4 / WCAG 2.2 AA, contact générique ; audit manuel (lecteur d'écran, clavier, états riches Gantt/diagrammes/graphiques) non fait
**Impact si l'hypothèse est fausse** : Audit manuel et jeu de données riche à prévoir
**Réponse utilisateur** : _en attente_

### H-326 · P17-T05
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 11:20
**Question** : Projet de tests E2E et outillage Playwright ?
**Hypothèse retenue par défaut** : Troisième projet de tests tests/Gprojet-E2E.Tests (hors suite par défaut, option --avec-e2e de tests-complets.py) ; Microsoft.Playwright 1.55.0 épinglé, Chromium téléchargé hors dépôt ; axe-core 4.10.3 auto-hébergé (MPL-2.0) ; PaletteTests instable une fois (NavigationManager), passe seul
**Impact si l'hypothèse est fausse** : Installation de Chromium requise pour rejouer l'audit
**Réponse utilisateur** : _en attente_

### H-327 · P17-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 11:53
**Question** : L'arabe a-t-il été relu par un locuteur natif ?
**Hypothèse retenue par défaut** : Non : traduction non relue ; terminologie unifiée sur « موظف » pour agent ; points douteux : « مصلحة » vs « خدمة », « معلم » (jalon), « تذكرة » (ticket), registre des messages longs
**Impact si l'hypothèse est fausse** : Relecture native à prévoir avant mise en production
**Réponse utilisateur** : _en attente_

### H-328 · P17-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 11:53
**Question** : Calendrier et chiffres en arabe (ar-MA) ?
**Hypothèse retenue par défaut** : Calendrier grégorien et chiffres latins 0-9, comme fr-MA ; documenté et testé dans I18nTests
**Impact si l'hypothèse est fausse** : Chiffres arabo-indiens à prévoir si demandé
**Réponse utilisateur** : _en attente_

### H-329 · P17-T06
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 11:53
**Question** : Quel est le périmètre du contrôle RTL ?
**Hypothèse retenue par défaut** : 17 pages/vues × 3 largeurs en arabe, Chromium seul, base de démonstration sans tâche ni ticket (Kanban/Gantt/PERT vides) ; non vérifiés : glisser-déposer RTL, barres du Gantt, graphiques Chart.js, dialogues et palette ouverts, impression, lecteurs d'écran RTL ; code projet PRJ-… coupé sur 3 lignes dans l'en-tête de fiche à 1280 px (non corrigé)
**Impact si l'hypothèse est fausse** : Contrôle manuel RTL avec données réelles à prévoir
**Réponse utilisateur** : _en attente_

### H-330 · P17-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 12:08
**Question** : Qui voit le parcours d'accueil et quel contenu selon le rôle ?
**Hypothèse retenue par défaut** : Utilisateurs authentifiés avec identifiant seulement ; « chef » = DIRECTEUR, CHEF_DIVISION, CHEF_SERVICE, RESPONSABLE_ENTITE, sinon parcours agent (Ma journée, Temps, Tâches, Aide) ; étapes « Affecter en cascade » et « Créer un projet » conditionnées aux droits (mêmes gardes que le menu) en supposant que le BFF émet ces claims
**Impact si l'hypothèse est fausse** : Parcours à ajuster selon les rôles réels
**Réponse utilisateur** : _en attente_

### H-331 · P17-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 12:08
**Question** : Quand le parcours est-il marqué comme vu, et sans stockage ?
**Hypothèse retenue par défaut** : À toute fermeture (Passer, croix, Échap, Terminer, ouverture d'une page) ; stockage local par utilisateur ; stockage indisponible : une fois par chargement de page, sans boucle
**Impact si l'hypothèse est fausse** : Rejouable depuis /aide
**Réponse utilisateur** : _en attente_

### H-332 · P17-T07
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 12:08
**Question** : Où est le manuel utilisateur ?
**Hypothèse retenue par défaut** : Aucun manuel dans l'application : page /aide très courte (revoir le parcours, raccourcis, lien /accessibilite), aucune URL externe ; info-bulles « ? » sur Portefeuille et Feuille de temps seulement ; arabe rédigé sans relecture native
**Impact si l'hypothèse est fausse** : Manuel complet et plus d'info-bulles à prévoir
**Réponse utilisateur** : _en attente_

### H-333 · P17-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 12:45
**Question** : L'environnement « docker compose » exigé par le test de validation a-t-il été utilisé ?
**Hypothèse retenue par défaut** : Non : démon Docker non démarré, et l'app compose tourne en Production sans authentification de développement ; validation sur l'hôte local (pg-test --demo + backend Development + Chromium) ; pour rejouer sous compose : Docker Desktop, POSTGRES_PASSWORD dans deploy/.env, données de démo (04-donnees-demo.sql) et authentification de test
**Impact si l'hypothèse est fausse** : Preuve docker compose à produire par l'utilisateur ou dans une tâche dédiée
**Réponse utilisateur** : _en attente_

### H-334 · P17-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 12:45
**Question** : Création de phase, tâche et ticket par l'interface ?
**Hypothèse retenue par défaut** : Le front n'offre aucune UI de création de phase, tâche ou ticket (lecture, kanban, replanification seulement ; phases issues du modèle de type à la création du projet) : ces objets sont créés par API en préparation de test, l'UI couvre leur affichage et le déplacement kanban
**Impact si l'hypothèse est fausse** : Écarts fonctionnels du produit à confirmer ; E2E de création à ajouter quand l'UI existera
**Réponse utilisateur** : _en attente_

### H-335 · P17-T08
> **Statut** : OUVERTE · **Bloquante** : non · **Date** : 2026-11-30 12:45
**Question** : Quelle est la couverture des rôles et variantes des parcours E2E ?
**Hypothèse retenue par défaut** : 6 parcours en français, Chromium, rôles A0001/A0002/A0008/A0009/A0010/A0014 ; validation de temps couverte, pas le rejet ; non couverts : délégation, intérim, observateur, réaffectation, annulation, tableaux de bord division/service/agent, ar/en ; avancement directeur vérifié par hausse, pas par valeur absolue
**Impact si l'hypothèse est fausse** : Parcours complémentaires à prévoir
**Réponse utilisateur** : _en attente_