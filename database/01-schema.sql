-- =============================================================================
-- Plateforme de gestion des projets IT — Schéma physique (MPD) PostgreSQL 18
-- Source : Documentation/03-mcd.md + Documentation/04-mld.md
--
-- Conventions
--   * PK `id uuid` par défaut uuidv7() (natif PostgreSQL 18)
--   * Colonnes d'audit : cree_le, cree_par, modifie_le, modifie_par
--   * Suppression logique : est_supprime, supprime_le, supprime_par
--   * Concurrence optimiste : colonne système xmin (aucune colonne à créer)
--   * Énumérations : varchar + CHECK (règle R9, stockage TEXTE)
--   * Unicité « métier » : index uniques partiels WHERE NOT est_supprime
--   * cree_par / modifie_par / supprime_par : uuid d'agent SANS clé étrangère
--     (compte système, import, et pour ne pas bloquer l'archivage)
--
-- Ce script est la référence de conception. En développement, la base sera
-- créée par les migrations EF Core, qui doivent produire un schéma identique.
-- =============================================================================

CREATE EXTENSION IF NOT EXISTS ltree;

CREATE SCHEMA IF NOT EXISTS org;
CREATE SCHEMA IF NOT EXISTS projet;
CREATE SCHEMA IF NOT EXISTS planif;
CREATE SCHEMA IF NOT EXISTS temps;
CREATE SCHEMA IF NOT EXISTS commun;
CREATE SCHEMA IF NOT EXISTS modelisation;
CREATE SCHEMA IF NOT EXISTS deploiement;
CREATE SCHEMA IF NOT EXISTS cadrage;
CREATE SCHEMA IF NOT EXISTS exigences;
CREATE SCHEMA IF NOT EXISTS conception;
CREATE SCHEMA IF NOT EXISTS qualite;
CREATE SCHEMA IF NOT EXISTS securite;
CREATE SCHEMA IF NOT EXISTS wiki;

-- =============================================================================
-- SCHÉMA org — Organisation hiérarchique
-- =============================================================================

CREATE TABLE org.entite_organisationnelle (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    code            varchar(30)  NOT NULL,
    libelle         varchar(200) NOT NULL,
    sigle           varchar(30),
    niveau          varchar(20)  NOT NULL CHECK (niveau IN ('DIRECTION','DIVISION','SERVICE')),
    parent_id       uuid REFERENCES org.entite_organisationnelle(id) ON DELETE RESTRICT,
    responsable_id  uuid,                       -- FK vers org.agent ajoutée plus bas (référence circulaire)
    chemin          ltree NOT NULL,             -- ids sans tirets, ex: 0199a1...b2.0199a1...c3
    actif           boolean NOT NULL DEFAULT true,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid,
    CONSTRAINT ck_entite_parent_different CHECK (parent_id IS NULL OR parent_id <> id)
);
CREATE UNIQUE INDEX ux_entite_code        ON org.entite_organisationnelle (code) WHERE NOT est_supprime;
CREATE UNIQUE INDEX ux_entite_responsable ON org.entite_organisationnelle (responsable_id) WHERE responsable_id IS NOT NULL AND NOT est_supprime;
CREATE INDEX ix_entite_parent             ON org.entite_organisationnelle (parent_id);
CREATE INDEX ix_entite_chemin             ON org.entite_organisationnelle USING gist (chemin);

CREATE TABLE org.fonction (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    code            varchar(30)  NOT NULL,
    libelle         varchar(150) NOT NULL,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_fonction_code ON org.fonction (code) WHERE NOT est_supprime;

CREATE TABLE org.competence (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    code            varchar(30)  NOT NULL,
    libelle         varchar(150) NOT NULL,
    categorie       varchar(100),
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_competence_code ON org.competence (code) WHERE NOT est_supprime;

CREATE TABLE org.agent (
    id                uuid PRIMARY KEY DEFAULT uuidv7(),
    matricule         varchar(30)  NOT NULL,
    nom               varchar(100) NOT NULL,
    prenom            varchar(100) NOT NULL,
    email             varchar(254) NOT NULL,
    telephone         varchar(30),
    entite_id         uuid NOT NULL REFERENCES org.entite_organisationnelle(id) ON DELETE RESTRICT, -- rattachement actuel
    fonction_id       uuid REFERENCES org.fonction(id) ON DELETE SET NULL,
    capacite_hebdo_h  numeric(5,2) NOT NULL DEFAULT 40 CHECK (capacite_hebdo_h BETWEEN 0 AND 80),
    keycloak_sub      varchar(100),            -- renseigné à l'intégration Keycloak
    actif             boolean NOT NULL DEFAULT true,
    cree_le           timestamptz NOT NULL DEFAULT now(),
    cree_par          uuid,
    modifie_le        timestamptz,
    modifie_par       uuid,
    est_supprime      boolean NOT NULL DEFAULT false,
    supprime_le       timestamptz,
    supprime_par      uuid
);
CREATE UNIQUE INDEX ux_agent_matricule ON org.agent (matricule)     WHERE NOT est_supprime;
CREATE UNIQUE INDEX ux_agent_email     ON org.agent (lower(email))  WHERE NOT est_supprime;
CREATE UNIQUE INDEX ux_agent_keycloak  ON org.agent (keycloak_sub)  WHERE keycloak_sub IS NOT NULL;
CREATE INDEX ix_agent_entite           ON org.agent (entite_id);
CREATE INDEX ix_agent_fonction         ON org.agent (fonction_id);
CREATE INDEX ix_agent_recherche            ON org.agent USING gin (to_tsvector('french', matricule || ' ' || nom || ' ' || prenom));  -- recherche globale (P17-T01)

ALTER TABLE org.entite_organisationnelle
    ADD CONSTRAINT fk_entite_responsable FOREIGN KEY (responsable_id) REFERENCES org.agent(id) ON DELETE SET NULL;

CREATE TABLE org.rattachement (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    agent_id        uuid NOT NULL REFERENCES org.agent(id) ON DELETE CASCADE,
    entite_id       uuid NOT NULL REFERENCES org.entite_organisationnelle(id) ON DELETE RESTRICT,
    date_debut      date NOT NULL,
    date_fin        date,                       -- NULL = rattachement en cours
    motif           varchar(200),
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid,
    CONSTRAINT ck_rattachement_dates CHECK (date_fin IS NULL OR date_fin >= date_debut)
);
CREATE UNIQUE INDEX ux_rattachement_en_cours ON org.rattachement (agent_id) WHERE date_fin IS NULL AND NOT est_supprime;
CREATE INDEX ix_rattachement_entite          ON org.rattachement (entite_id);

CREATE TABLE org.agent_competence (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    agent_id        uuid NOT NULL REFERENCES org.agent(id) ON DELETE CASCADE,
    competence_id   uuid NOT NULL REFERENCES org.competence(id) ON DELETE CASCADE,
    niveau          smallint NOT NULL CHECK (niveau BETWEEN 1 AND 5),
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_agent_competence ON org.agent_competence (agent_id, competence_id) WHERE NOT est_supprime;
CREATE INDEX ix_agent_competence_comp   ON org.agent_competence (competence_id);

CREATE TABLE org.delegation (
    id                 uuid PRIMARY KEY DEFAULT uuidv7(),
    delegant_id        uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    delegataire_id     uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    entite_id          uuid NOT NULL REFERENCES org.entite_organisationnelle(id) ON DELETE RESTRICT,
    date_debut         date NOT NULL,
    date_fin           date NOT NULL,
    motif              varchar(200),
    peut_creer_projet  boolean NOT NULL DEFAULT false,
    peut_affecter      boolean NOT NULL DEFAULT false,
    peut_valider       boolean NOT NULL DEFAULT false,
    cree_le            timestamptz NOT NULL DEFAULT now(),
    cree_par           uuid,
    modifie_le         timestamptz,
    modifie_par        uuid,
    est_supprime       boolean NOT NULL DEFAULT false,
    supprime_le        timestamptz,
    supprime_par       uuid,
    CONSTRAINT ck_delegation_agents CHECK (delegant_id <> delegataire_id),
    CONSTRAINT ck_delegation_dates  CHECK (date_fin >= date_debut)
);
CREATE INDEX ix_delegation_delegataire ON org.delegation (delegataire_id, date_debut, date_fin);
CREATE INDEX ix_delegation_delegant    ON org.delegation (delegant_id);
CREATE INDEX ix_delegation_entite      ON org.delegation (entite_id);

CREATE TABLE org.absence (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    agent_id        uuid NOT NULL REFERENCES org.agent(id) ON DELETE CASCADE,
    date_debut      date NOT NULL,
    date_fin        date NOT NULL,
    type            varchar(20) NOT NULL CHECK (type IN ('CONGE','MALADIE','FORMATION','MISSION','AUTRE')),
    demi_journee    boolean NOT NULL DEFAULT false,
    commentaire     varchar(300),
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid,
    CONSTRAINT ck_absence_dates CHECK (date_fin >= date_debut)
);
CREATE INDEX ix_absence_agent_dates ON org.absence (agent_id, date_debut, date_fin);

CREATE TABLE org.jour_ferie (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    date_ferie      date NOT NULL,
    libelle         varchar(150) NOT NULL,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_jour_ferie_date ON org.jour_ferie (date_ferie) WHERE NOT est_supprime;

-- =============================================================================
-- SCHÉMA projet — Projets, affectation en cascade, portefeuille
-- =============================================================================

CREATE TABLE projet.type_projet (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    code            varchar(30)  NOT NULL,
    libelle         varchar(150) NOT NULL,
    description     text,
    actif           boolean NOT NULL DEFAULT true,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_type_projet_code ON projet.type_projet (code) WHERE NOT est_supprime;

CREATE TABLE projet.modele_phase (
    id                     uuid PRIMARY KEY DEFAULT uuidv7(),
    type_projet_id         uuid NOT NULL REFERENCES projet.type_projet(id) ON DELETE CASCADE,
    ordre                  smallint NOT NULL CHECK (ordre > 0),
    nom                    varchar(150) NOT NULL,
    objectif               text,
    criteres_entree        text,
    criteres_sortie        text,
    mode_enchainement      varchar(20) NOT NULL DEFAULT 'SEQUENTIEL' CHECK (mode_enchainement IN ('SEQUENTIEL','CHEVAUCHEMENT','PARALLELE')),
    pct_min_chevauchement  numeric(5,2) CHECK (pct_min_chevauchement BETWEEN 0 AND 100),
    cree_le                timestamptz NOT NULL DEFAULT now(),
    cree_par               uuid,
    modifie_le             timestamptz,
    modifie_par            uuid,
    est_supprime           boolean NOT NULL DEFAULT false,
    supprime_le            timestamptz,
    supprime_par           uuid
);
CREATE UNIQUE INDEX ux_modele_phase_ordre ON projet.modele_phase (type_projet_id, ordre) WHERE NOT est_supprime;

CREATE TABLE projet.projet (
    id                      uuid PRIMARY KEY DEFAULT uuidv7(),
    code                    varchar(30)  NOT NULL,              -- PRJ-2026-0042
    intitule                varchar(250) NOT NULL,
    description             text,
    objectifs               text,
    perimetre               text,
    type_projet_id          uuid NOT NULL REFERENCES projet.type_projet(id) ON DELETE RESTRICT,
    priorite                varchar(20) NOT NULL DEFAULT 'NORMALE' CHECK (priorite IN ('BASSE','NORMALE','HAUTE','CRITIQUE')),
    statut                  varchar(20) NOT NULL DEFAULT 'BROUILLON' CHECK (statut IN ('BROUILLON','EN_AFFECTATION','EN_COURS','SUSPENDU','CLOTURE','ARCHIVE')),
    meteo                   varchar(10) NOT NULL DEFAULT 'VERT' CHECK (meteo IN ('VERT','ORANGE','ROUGE')),
    classification          varchar(30) NOT NULL DEFAULT 'INTERNE' CHECK (classification IN ('PUBLIC','INTERNE','CONFIDENTIEL','DIFFUSION_RESTREINTE')),
    mode_ordonnancement     varchar(10) NOT NULL DEFAULT 'BLOQUANT' CHECK (mode_ordonnancement IN ('BLOQUANT','SOUPLE')),
    createur_id             uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    entite_creatrice_id     uuid NOT NULL REFERENCES org.entite_organisationnelle(id) ON DELETE RESTRICT,
    entite_porteuse_id      uuid REFERENCES org.entite_organisationnelle(id) ON DELETE RESTRICT,  -- dernière entité ayant accepté
    chef_projet_id          uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    chemin_entite           ltree NOT NULL,                     -- chemin de l'entité porteuse (ou créatrice) : filtre de périmètre
    date_debut_prevue       date,
    date_fin_prevue         date,
    date_debut_reelle       date,
    date_fin_reelle         date,
    charge_estimee_jh       numeric(10,2) NOT NULL DEFAULT 0,   -- caches recalculés par les services
    charge_consommee_jh     numeric(10,2) NOT NULL DEFAULT 0,
    avancement_pct          numeric(5,2)  NOT NULL DEFAULT 0 CHECK (avancement_pct BETWEEN 0 AND 100),
    prochain_numero_ticket  integer NOT NULL DEFAULT 1,         -- compteur atomique : UPDATE ... RETURNING
    cree_le                 timestamptz NOT NULL DEFAULT now(),
    cree_par                uuid,
    modifie_le              timestamptz,
    modifie_par             uuid,
    est_supprime            boolean NOT NULL DEFAULT false,
    supprime_le             timestamptz,
    supprime_par            uuid,
    CONSTRAINT ck_projet_dates_prevues CHECK (date_fin_prevue IS NULL OR date_debut_prevue IS NULL OR date_fin_prevue >= date_debut_prevue),
    CONSTRAINT ck_projet_dates_reelles CHECK (date_fin_reelle IS NULL OR date_debut_reelle IS NULL OR date_fin_reelle >= date_debut_reelle)
);
CREATE UNIQUE INDEX ux_projet_code         ON projet.projet (code) WHERE NOT est_supprime;
CREATE INDEX ix_projet_chemin              ON projet.projet USING gist (chemin_entite);
CREATE INDEX ix_projet_statut              ON projet.projet (statut) WHERE NOT est_supprime;
CREATE INDEX ix_projet_type                ON projet.projet (type_projet_id);
CREATE INDEX ix_projet_createur            ON projet.projet (createur_id);
CREATE INDEX ix_projet_entite_creatrice    ON projet.projet (entite_creatrice_id);
CREATE INDEX ix_projet_entite_porteuse     ON projet.projet (entite_porteuse_id);
CREATE INDEX ix_projet_chef                ON projet.projet (chef_projet_id);
CREATE INDEX ix_projet_recherche            ON projet.projet USING gin (to_tsvector('french', code || ' ' || intitule || ' ' || coalesce(description, '')));  -- recherche globale (P17-T01)

CREATE TABLE projet.affectation_projet (
    id                  uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id           uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    precedente_id       uuid REFERENCES projet.affectation_projet(id) ON DELETE SET NULL,
    entite_source_id    uuid NOT NULL REFERENCES org.entite_organisationnelle(id) ON DELETE RESTRICT,
    entite_cible_id     uuid NOT NULL REFERENCES org.entite_organisationnelle(id) ON DELETE RESTRICT,
    niveau_cible        varchar(20) NOT NULL CHECK (niveau_cible IN ('DIVISION','SERVICE')),
    statut              varchar(20) NOT NULL DEFAULT 'EN_ATTENTE' CHECK (statut IN ('EN_ATTENTE','ACCEPTEE','RENVOYEE','ANNULEE')),
    instructions        text,
    echeance_souhaitee  date,
    charge_prevue_jh    numeric(10,2),
    affecte_par_id      uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    date_affectation    timestamptz NOT NULL DEFAULT now(),
    repondu_par_id      uuid REFERENCES org.agent(id) ON DELETE RESTRICT,
    date_reponse        timestamptz,
    motif_reponse       text,
    est_active          boolean NOT NULL DEFAULT true,
    cree_le             timestamptz NOT NULL DEFAULT now(),
    cree_par            uuid,
    modifie_le          timestamptz,
    modifie_par         uuid,
    est_supprime        boolean NOT NULL DEFAULT false,
    supprime_le         timestamptz,
    supprime_par        uuid,
    CONSTRAINT ck_affectation_entites CHECK (entite_source_id <> entite_cible_id),
    CONSTRAINT ck_affectation_motif   CHECK (statut <> 'RENVOYEE' OR motif_reponse IS NOT NULL)
);
CREATE UNIQUE INDEX ux_affectation_active ON projet.affectation_projet (projet_id) WHERE est_active AND NOT est_supprime;
CREATE INDEX ix_affectation_cible_statut  ON projet.affectation_projet (entite_cible_id, statut);   -- file « Projets à affecter »
CREATE INDEX ix_affectation_source        ON projet.affectation_projet (entite_source_id);
CREATE INDEX ix_affectation_precedente    ON projet.affectation_projet (precedente_id);
CREATE INDEX ix_affectation_affecte_par   ON projet.affectation_projet (affecte_par_id);
CREATE INDEX ix_affectation_repondu_par   ON projet.affectation_projet (repondu_par_id);

CREATE TABLE projet.membre_projet (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id       uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    agent_id        uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    role_projet     varchar(20) NOT NULL DEFAULT 'MEMBRE' CHECK (role_projet IN ('CHEF_PROJET','MEMBRE','OBSERVATEUR')),
    quota_pct       numeric(5,2) NOT NULL DEFAULT 100 CHECK (quota_pct BETWEEN 0 AND 100),
    date_debut      date,
    date_fin        date,
    affecte_par_id  uuid REFERENCES org.agent(id) ON DELETE RESTRICT,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid,
    CONSTRAINT ck_membre_dates CHECK (date_fin IS NULL OR date_debut IS NULL OR date_fin >= date_debut)
);
CREATE UNIQUE INDEX ux_membre_projet_agent ON projet.membre_projet (projet_id, agent_id) WHERE NOT est_supprime;
CREATE INDEX ix_membre_agent               ON projet.membre_projet (agent_id);
CREATE INDEX ix_membre_affecte_par         ON projet.membre_projet (affecte_par_id);

CREATE TABLE projet.depot_gitlab (
    id               uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id        uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    type_depot       varchar(20) NOT NULL CHECK (type_depot IN ('BACKEND','FRONTEND','INFRA')),
    groupe_gitlab_id bigint NOT NULL,            -- groupe GitLab du projet (identique pour les trois dépôts)
    depot_gitlab_id  bigint NOT NULL,
    chemin           varchar(300) NOT NULL,      -- path_with_namespace
    url_web          varchar(500) NOT NULL,
    cree_le          timestamptz NOT NULL DEFAULT now(),
    cree_par         uuid,
    modifie_le       timestamptz,
    modifie_par      uuid,
    est_supprime     boolean NOT NULL DEFAULT false,
    supprime_le      timestamptz,
    supprime_par     uuid
);
CREATE UNIQUE INDEX ux_depot_gitlab_type ON projet.depot_gitlab (projet_id, type_depot) WHERE NOT est_supprime;

CREATE TABLE projet.jalon (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id       uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    phase_id        uuid,                       -- FK vers planif.phase ajoutée plus bas
    libelle         varchar(200) NOT NULL,
    date_prevue     date NOT NULL,
    date_reelle     date,
    statut          varchar(20) NOT NULL DEFAULT 'A_VENIR' CHECK (statut IN ('A_VENIR','ATTEINT','EN_RETARD','ANNULE')),
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE INDEX ix_jalon_projet_date ON projet.jalon (projet_id, date_prevue);
CREATE INDEX ix_jalon_phase       ON projet.jalon (phase_id);

CREATE TABLE projet.element_raid (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id       uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    type            varchar(20) NOT NULL CHECK (type IN ('RISQUE','ACTION','PROBLEME','DECISION')),
    titre           varchar(250) NOT NULL,
    description     text,
    probabilite     smallint CHECK (probabilite BETWEEN 1 AND 5),
    impact          smallint CHECK (impact BETWEEN 1 AND 5),
    criticite       smallint GENERATED ALWAYS AS (probabilite * impact) STORED,
    statut          varchar(20) NOT NULL DEFAULT 'OUVERT' CHECK (statut IN ('OUVERT','EN_COURS','CLOS','ANNULE')),
    plan_action     text,
    echeance        date,
    responsable_id  uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid,
    CONSTRAINT ck_raid_risque CHECK (type <> 'RISQUE' OR (probabilite IS NOT NULL AND impact IS NOT NULL))
);
CREATE INDEX ix_raid_projet_type ON projet.element_raid (projet_id, type, statut);
CREATE INDEX ix_raid_responsable ON projet.element_raid (responsable_id);

-- =============================================================================
-- SCHÉMA planif — Phases, tâches, tickets, workflows, ordonnancement
-- =============================================================================

CREATE TABLE planif.workflow (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    code            varchar(30)  NOT NULL,
    libelle         varchar(150) NOT NULL,
    type_element    varchar(10)  NOT NULL CHECK (type_element IN ('TACHE','TICKET')),
    est_defaut      boolean NOT NULL DEFAULT false,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_workflow_code   ON planif.workflow (code) WHERE NOT est_supprime;
CREATE UNIQUE INDEX ux_workflow_defaut ON planif.workflow (type_element) WHERE est_defaut AND NOT est_supprime;

CREATE TABLE planif.statut_workflow (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    workflow_id     uuid NOT NULL REFERENCES planif.workflow(id) ON DELETE CASCADE,
    code            varchar(30)  NOT NULL,
    libelle         varchar(100) NOT NULL,
    categorie       varchar(10)  NOT NULL CHECK (categorie IN ('A_FAIRE','EN_COURS','TERMINE')),
    couleur         varchar(7)   CHECK (couleur ~ '^#[0-9A-Fa-f]{6}$'),
    ordre           smallint NOT NULL,
    est_initial     boolean NOT NULL DEFAULT false,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_statut_workflow_code    ON planif.statut_workflow (workflow_id, code) WHERE NOT est_supprime;
CREATE UNIQUE INDEX ux_statut_workflow_initial ON planif.statut_workflow (workflow_id) WHERE est_initial AND NOT est_supprime;

CREATE TABLE planif.transition (
    id                uuid PRIMARY KEY DEFAULT uuidv7(),
    workflow_id       uuid NOT NULL REFERENCES planif.workflow(id) ON DELETE CASCADE,
    statut_depuis_id  uuid NOT NULL REFERENCES planif.statut_workflow(id) ON DELETE CASCADE,
    statut_vers_id    uuid NOT NULL REFERENCES planif.statut_workflow(id) ON DELETE CASCADE,
    libelle           varchar(100),
    roles_autorises   text[] NOT NULL DEFAULT '{}',   -- vide = tous les rôles ayant accès au projet
    cree_le           timestamptz NOT NULL DEFAULT now(),
    cree_par          uuid,
    modifie_le        timestamptz,
    modifie_par       uuid,
    est_supprime      boolean NOT NULL DEFAULT false,
    supprime_le       timestamptz,
    supprime_par      uuid,
    CONSTRAINT ck_transition_statuts CHECK (statut_depuis_id <> statut_vers_id)
);
CREATE UNIQUE INDEX ux_transition ON planif.transition (statut_depuis_id, statut_vers_id) WHERE NOT est_supprime;
CREATE INDEX ix_transition_workflow ON planif.transition (workflow_id);
CREATE INDEX ix_transition_vers     ON planif.transition (statut_vers_id);

CREATE TABLE planif.type_ticket (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    code            varchar(30)  NOT NULL,
    libelle         varchar(100) NOT NULL,
    icone           varchar(50),
    workflow_id     uuid NOT NULL REFERENCES planif.workflow(id) ON DELETE RESTRICT,
    actif           boolean NOT NULL DEFAULT true,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_type_ticket_code ON planif.type_ticket (code) WHERE NOT est_supprime;
CREATE INDEX ix_type_ticket_workflow    ON planif.type_ticket (workflow_id);

CREATE TABLE planif.phase (
    id                     uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id              uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    code                   varchar(30),
    nom                    varchar(150) NOT NULL,
    objectif               text,
    ordre                  smallint NOT NULL CHECK (ordre > 0),   -- unicité garantie par le service (renumérotation)
    statut                 varchar(20) NOT NULL DEFAULT 'A_VENIR' CHECK (statut IN ('A_VENIR','EN_COURS','EN_VALIDATION','VALIDEE','GELEE')),
    mode_enchainement      varchar(20) NOT NULL DEFAULT 'SEQUENTIEL' CHECK (mode_enchainement IN ('SEQUENTIEL','CHEVAUCHEMENT','PARALLELE')),
    pct_min_chevauchement  numeric(5,2) CHECK (pct_min_chevauchement BETWEEN 0 AND 100),
    criteres_entree        text,
    criteres_sortie        text,
    date_debut_prevue      date,
    date_fin_prevue        date,
    date_debut_reelle      date,
    date_fin_reelle        date,
    charge_estimee_h       numeric(10,2) NOT NULL DEFAULT 0,
    avancement_pct         numeric(5,2)  NOT NULL DEFAULT 0 CHECK (avancement_pct BETWEEN 0 AND 100),
    cree_le                timestamptz NOT NULL DEFAULT now(),
    cree_par               uuid,
    modifie_le             timestamptz,
    modifie_par            uuid,
    est_supprime           boolean NOT NULL DEFAULT false,
    supprime_le            timestamptz,
    supprime_par           uuid,
    CONSTRAINT ck_phase_chevauchement CHECK (mode_enchainement <> 'CHEVAUCHEMENT' OR pct_min_chevauchement IS NOT NULL),
    CONSTRAINT ck_phase_dates CHECK (date_fin_prevue IS NULL OR date_debut_prevue IS NULL OR date_fin_prevue >= date_debut_prevue)
);
CREATE INDEX ix_phase_projet_ordre ON planif.phase (projet_id, ordre) WHERE NOT est_supprime;

ALTER TABLE projet.jalon
    ADD CONSTRAINT fk_jalon_phase FOREIGN KEY (phase_id) REFERENCES planif.phase(id) ON DELETE SET NULL;

CREATE TABLE planif.validation_phase (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    phase_id        uuid NOT NULL REFERENCES planif.phase(id) ON DELETE CASCADE,
    valideur_id     uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    tour            smallint NOT NULL DEFAULT 1,     -- nouvelle soumission après rejet = tour suivant
    ordre_niveau    smallint NOT NULL,
    decision        varchar(15) NOT NULL DEFAULT 'EN_ATTENTE' CHECK (decision IN ('EN_ATTENTE','APPROUVEE','REJETEE')),
    commentaire     text,
    date_decision   timestamptz,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid,
    CONSTRAINT ck_validation_rejet CHECK (decision <> 'REJETEE' OR commentaire IS NOT NULL)
);
CREATE UNIQUE INDEX ux_validation_phase ON planif.validation_phase (phase_id, tour, ordre_niveau) WHERE NOT est_supprime;
CREATE INDEX ix_validation_valideur     ON planif.validation_phase (valideur_id, decision);

CREATE TABLE planif.livrable (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    phase_id        uuid NOT NULL REFERENCES planif.phase(id) ON DELETE CASCADE,
    libelle         varchar(200) NOT NULL,
    description     text,
    statut          varchar(20) NOT NULL DEFAULT 'A_PRODUIRE' CHECK (statut IN ('A_PRODUIRE','EN_COURS','LIVRE','VALIDE','REJETE')),
    date_prevue     date,
    date_livraison  date,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE INDEX ix_livrable_phase ON planif.livrable (phase_id);

CREATE TABLE planif.tache (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    phase_id             uuid NOT NULL REFERENCES planif.phase(id) ON DELETE CASCADE,
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,  -- dénormalisé (périmètre, reporting)
    code_wbs             varchar(20) NOT NULL,          -- 1.3
    titre                varchar(250) NOT NULL,
    description          text,
    ordre                smallint NOT NULL CHECK (ordre > 0),
    mode_execution       varchar(15) NOT NULL DEFAULT 'SEQUENTIELLE' CHECK (mode_execution IN ('SEQUENTIELLE','PARALLELE')),
    priorite             varchar(20) NOT NULL DEFAULT 'NORMALE' CHECK (priorite IN ('BASSE','NORMALE','HAUTE','CRITIQUE')),
    statut_id            uuid NOT NULL REFERENCES planif.statut_workflow(id) ON DELETE RESTRICT,
    responsable_id       uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    date_debut_prevue    date,
    date_fin_prevue      date,
    date_debut_reelle    date,
    date_fin_reelle      date,
    charge_estimee_h     numeric(8,2),
    charge_optimiste_h   numeric(8,2),
    charge_pessimiste_h  numeric(8,2),
    reste_a_faire_h      numeric(8,2),
    avancement_pct       numeric(5,2) NOT NULL DEFAULT 0 CHECK (avancement_pct BETWEEN 0 AND 100),
    marge_totale_j       numeric(6,2),                  -- calculées par le CPM
    marge_libre_j        numeric(6,2),
    est_critique         boolean NOT NULL DEFAULT false,
    est_recurrente       boolean NOT NULL DEFAULT false,
    regle_recurrence     varchar(100),                  -- format RRULE (RFC 5545)
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid,
    CONSTRAINT ck_tache_charges CHECK (
        (charge_optimiste_h  IS NULL OR charge_estimee_h IS NULL OR charge_optimiste_h <= charge_estimee_h) AND
        (charge_pessimiste_h IS NULL OR charge_estimee_h IS NULL OR charge_pessimiste_h >= charge_estimee_h)),
    CONSTRAINT ck_tache_recurrence CHECK (NOT est_recurrente OR regle_recurrence IS NOT NULL),
    CONSTRAINT ck_tache_dates CHECK (date_fin_prevue IS NULL OR date_debut_prevue IS NULL OR date_fin_prevue >= date_debut_prevue)
);
CREATE INDEX ix_tache_phase_ordre  ON planif.tache (phase_id, ordre) WHERE NOT est_supprime;
CREATE INDEX ix_tache_projet       ON planif.tache (projet_id);
CREATE INDEX ix_tache_responsable  ON planif.tache (responsable_id) WHERE NOT est_supprime;
CREATE INDEX ix_tache_statut       ON planif.tache (statut_id);
CREATE INDEX ix_tache_recherche           ON planif.tache USING gin (to_tsvector('french', code_wbs || ' ' || titre || ' ' || coalesce(description, '')));  -- recherche globale (P17-T01)

CREATE TABLE planif.dependance_tache (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    predecesseur_id uuid NOT NULL REFERENCES planif.tache(id) ON DELETE CASCADE,
    successeur_id   uuid NOT NULL REFERENCES planif.tache(id) ON DELETE CASCADE,
    type_lien       varchar(15) NOT NULL DEFAULT 'FIN_DEBUT' CHECK (type_lien IN ('FIN_DEBUT','DEBUT_DEBUT','FIN_FIN','DEBUT_FIN')),
    delai_j         numeric(6,2) NOT NULL DEFAULT 0,        -- négatif = avance
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid,
    CONSTRAINT ck_dependance_differente CHECK (predecesseur_id <> successeur_id)
);
-- Les cycles (A→B→C→A) sont détectés par Services/Planification/OrdonnancementService avant insertion.
CREATE UNIQUE INDEX ux_dependance ON planif.dependance_tache (predecesseur_id, successeur_id) WHERE NOT est_supprime;
CREATE INDEX ix_dependance_successeur ON planif.dependance_tache (successeur_id);

CREATE TABLE planif.derogation_ordre (
    id               uuid PRIMARY KEY DEFAULT uuidv7(),
    tache_id         uuid NOT NULL REFERENCES planif.tache(id) ON DELETE CASCADE,
    predecesseur_id  uuid NOT NULL REFERENCES planif.tache(id) ON DELETE CASCADE,
    agent_id         uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    justification    text NOT NULL,
    date_derogation  timestamptz NOT NULL DEFAULT now(),
    cree_le          timestamptz NOT NULL DEFAULT now(),
    cree_par         uuid,
    modifie_le       timestamptz,
    modifie_par      uuid,
    est_supprime     boolean NOT NULL DEFAULT false,
    supprime_le      timestamptz,
    supprime_par     uuid
);
CREATE INDEX ix_derogation_tache        ON planif.derogation_ordre (tache_id);
CREATE INDEX ix_derogation_predecesseur ON planif.derogation_ordre (predecesseur_id);
CREATE INDEX ix_derogation_agent        ON planif.derogation_ordre (agent_id);

CREATE TABLE planif.ticket (
    id                    uuid PRIMARY KEY DEFAULT uuidv7(),
    tache_id              uuid NOT NULL REFERENCES planif.tache(id) ON DELETE CASCADE,
    projet_id             uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,  -- dénormalisé
    numero                varchar(40) NOT NULL,          -- PRJ-2026-0042-T153
    type_ticket_id        uuid NOT NULL REFERENCES planif.type_ticket(id) ON DELETE RESTRICT,
    statut_id             uuid NOT NULL REFERENCES planif.statut_workflow(id) ON DELETE RESTRICT,
    titre                 varchar(250) NOT NULL,
    description           text,
    priorite              varchar(20) NOT NULL DEFAULT 'NORMALE' CHECK (priorite IN ('BASSE','NORMALE','HAUTE','CRITIQUE')),
    severite              varchar(20) CHECK (severite IN ('MINEURE','MAJEURE','CRITIQUE','BLOQUANTE')),
    rang                  integer NOT NULL DEFAULT 0,
    est_bloquant          boolean NOT NULL DEFAULT false,
    environnement         varchar(50),
    etapes_reproduction   text,
    criteres_acceptation  text,
    estimation_h          numeric(8,2),
    reste_a_faire_h       numeric(8,2),
    date_echeance         date,
    assigne_id            uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    rapporteur_id         uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    cree_le               timestamptz NOT NULL DEFAULT now(),
    cree_par              uuid,
    modifie_le            timestamptz,
    modifie_par           uuid,
    est_supprime          boolean NOT NULL DEFAULT false,
    supprime_le           timestamptz,
    supprime_par          uuid
);
CREATE UNIQUE INDEX ux_ticket_numero ON planif.ticket (numero);   -- jamais réutilisé, même après suppression
CREATE INDEX ix_ticket_tache_rang    ON planif.ticket (tache_id, rang) WHERE NOT est_supprime;
CREATE INDEX ix_ticket_projet        ON planif.ticket (projet_id);
CREATE INDEX ix_ticket_assigne       ON planif.ticket (assigne_id) WHERE NOT est_supprime;
CREATE INDEX ix_ticket_rapporteur    ON planif.ticket (rapporteur_id);
CREATE INDEX ix_ticket_statut        ON planif.ticket (statut_id);
CREATE INDEX ix_ticket_type          ON planif.ticket (type_ticket_id);
CREATE INDEX ix_ticket_recherche          ON planif.ticket USING gin (to_tsvector('french', numero || ' ' || titre || ' ' || coalesce(description, '')));  -- recherche globale (P17-T01)

CREATE TABLE planif.lien_ticket (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    source_id       uuid NOT NULL REFERENCES planif.ticket(id) ON DELETE CASCADE,
    cible_id        uuid NOT NULL REFERENCES planif.ticket(id) ON DELETE CASCADE,
    type_lien       varchar(15) NOT NULL CHECK (type_lien IN ('BLOQUE','DUPLIQUE','LIE_A','CAUSE')),
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid,
    CONSTRAINT ck_lien_ticket_different CHECK (source_id <> cible_id)
);
CREATE UNIQUE INDEX ux_lien_ticket ON planif.lien_ticket (source_id, cible_id, type_lien) WHERE NOT est_supprime;
CREATE INDEX ix_lien_ticket_cible  ON planif.lien_ticket (cible_id);

CREATE TABLE planif.baseline (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id       uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    libelle         varchar(150) NOT NULL,
    date_creation   timestamptz NOT NULL DEFAULT now(),
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE INDEX ix_baseline_projet ON planif.baseline (projet_id);

CREATE TABLE planif.baseline_tache (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    baseline_id     uuid NOT NULL REFERENCES planif.baseline(id) ON DELETE CASCADE,
    tache_id        uuid NOT NULL REFERENCES planif.tache(id) ON DELETE CASCADE,
    date_debut      date,
    date_fin        date,
    charge_h        numeric(8,2),
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_baseline_tache ON planif.baseline_tache (baseline_id, tache_id) WHERE NOT est_supprime;
CREATE INDEX ix_baseline_tache_tache  ON planif.baseline_tache (tache_id);

-- =============================================================================
-- SCHÉMA temps — Saisie et validation des temps
-- =============================================================================

CREATE TABLE temps.categorie_activite (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    code            varchar(30)  NOT NULL,
    libelle         varchar(100) NOT NULL,
    est_projet      boolean NOT NULL DEFAULT true,    -- false = temps hors projet (réunion de service, formation…)
    actif           boolean NOT NULL DEFAULT true,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_categorie_activite_code ON temps.categorie_activite (code) WHERE NOT est_supprime;

CREATE TABLE temps.feuille_temps (
    id               uuid PRIMARY KEY DEFAULT uuidv7(),
    agent_id         uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    semaine_debut    date NOT NULL CHECK (extract(isodow FROM semaine_debut) = 1),   -- un lundi
    statut           varchar(15) NOT NULL DEFAULT 'BROUILLON' CHECK (statut IN ('BROUILLON','SOUMISE','VALIDEE','REJETEE','VERROUILLEE')),
    date_soumission  timestamptz,
    valideur_id      uuid REFERENCES org.agent(id) ON DELETE RESTRICT,
    date_validation  timestamptz,
    motif_rejet      text,
    cree_le          timestamptz NOT NULL DEFAULT now(),
    cree_par         uuid,
    modifie_le       timestamptz,
    modifie_par      uuid,
    est_supprime     boolean NOT NULL DEFAULT false,
    supprime_le      timestamptz,
    supprime_par     uuid,
    CONSTRAINT ck_feuille_rejet CHECK (statut <> 'REJETEE' OR motif_rejet IS NOT NULL)
);
CREATE UNIQUE INDEX ux_feuille_agent_semaine ON temps.feuille_temps (agent_id, semaine_debut) WHERE NOT est_supprime;
CREATE INDEX ix_feuille_valideur_statut      ON temps.feuille_temps (valideur_id, statut);

CREATE TABLE temps.saisie_temps (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    feuille_id      uuid NOT NULL REFERENCES temps.feuille_temps(id) ON DELETE CASCADE,
    agent_id        uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,      -- dénormalisé
    date_saisie     date NOT NULL,
    duree_h         numeric(5,2) NOT NULL CHECK (duree_h > 0 AND duree_h <= 24),
    categorie_id    uuid NOT NULL REFERENCES temps.categorie_activite(id) ON DELETE RESTRICT,
    projet_id       uuid REFERENCES projet.projet(id) ON DELETE RESTRICT,           -- dénormalisé
    tache_id        uuid REFERENCES planif.tache(id) ON DELETE RESTRICT,
    ticket_id       uuid REFERENCES planif.ticket(id) ON DELETE RESTRICT,
    commentaire     varchar(500),
    source          varchar(10) NOT NULL DEFAULT 'MANUEL' CHECK (source IN ('MANUEL','CHRONO','GITLAB')),
    chrono_debut    timestamptz,
    chrono_fin      timestamptz,
    reference_gitlab varchar(100),               -- SHA de commit ou IID de merge request
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid,
    -- La règle « categorie.est_projet => tâche obligatoire » est vérifiée par le service (inter-tables).
    CONSTRAINT ck_saisie_ticket_tache CHECK (ticket_id IS NULL OR tache_id IS NOT NULL),
    CONSTRAINT ck_saisie_tache_projet CHECK (tache_id IS NULL OR projet_id IS NOT NULL),
    CONSTRAINT ck_saisie_chrono       CHECK (chrono_fin IS NULL OR chrono_debut IS NULL OR chrono_fin >= chrono_debut)
);
CREATE INDEX ix_saisie_feuille       ON temps.saisie_temps (feuille_id);
CREATE INDEX ix_saisie_agent_date    ON temps.saisie_temps (agent_id, date_saisie);
CREATE INDEX ix_saisie_projet        ON temps.saisie_temps (projet_id) WHERE projet_id IS NOT NULL;
CREATE INDEX ix_saisie_tache         ON temps.saisie_temps (tache_id)  WHERE tache_id  IS NOT NULL;
CREATE INDEX ix_saisie_ticket        ON temps.saisie_temps (ticket_id) WHERE ticket_id IS NOT NULL;
CREATE INDEX ix_saisie_categorie     ON temps.saisie_temps (categorie_id);

-- Chronomètre en cours (H-116) : un seul actif par agent ; l'arrêt le convertit en saisie CHRONO et le supprime.
CREATE TABLE temps.chronometre (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    agent_id        uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    ticket_id       uuid NOT NULL REFERENCES planif.ticket(id) ON DELETE RESTRICT,
    tache_id        uuid NOT NULL REFERENCES planif.tache(id) ON DELETE RESTRICT,
    projet_id       uuid NOT NULL REFERENCES projet.projet(id) ON DELETE RESTRICT,
    categorie_id    uuid NOT NULL REFERENCES temps.categorie_activite(id) ON DELETE RESTRICT,
    debut           timestamptz NOT NULL,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_chronometre_agent  ON temps.chronometre (agent_id) WHERE NOT est_supprime;
CREATE INDEX ix_chronometre_ticket        ON temps.chronometre (ticket_id);
CREATE INDEX ix_chronometre_tache         ON temps.chronometre (tache_id);
CREATE INDEX ix_chronometre_projet        ON temps.chronometre (projet_id);
CREATE INDEX ix_chronometre_categorie     ON temps.chronometre (categorie_id);

-- Trace des alertes de charge consommée (H-120) : une ligne tant que l'élément reste au-delà du seuil ; supprimée logiquement
-- quand il repasse en dessous, ce qui réarme l'alerte (une alerte par franchissement, pas une par exécution du job).
CREATE TABLE temps.alerte_charge (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id       uuid NOT NULL REFERENCES projet.projet(id) ON DELETE RESTRICT,
    type_element    varchar(10) NOT NULL CHECK (type_element IN ('PROJET','PHASE','TACHE')),
    element_id      uuid NOT NULL,              -- projet, phase ou tâche selon type_element (polymorphe, sans FK)
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_alerte_charge_element ON temps.alerte_charge (type_element, element_id) WHERE NOT est_supprime;
CREATE INDEX ix_alerte_charge_projet         ON temps.alerte_charge (projet_id);

-- =============================================================================
-- SCHÉMA commun — Transverse (polymorphe), paramètres, journal d'audit
-- =============================================================================

CREATE TABLE commun.parametre (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    cle             varchar(100) NOT NULL,
    valeur          text NOT NULL,
    type_valeur     varchar(10) NOT NULL CHECK (type_valeur IN ('TEXTE','ENTIER','DECIMAL','BOOLEEN','JSON')),
    description     varchar(300),
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_parametre_cle ON commun.parametre (cle) WHERE NOT est_supprime;

CREATE TABLE commun.commentaire (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    type_cible      varchar(30) NOT NULL,        -- PROJET, PHASE, TACHE, TICKET, DIAGRAMME…
    cible_id        uuid NOT NULL,
    parent_id       uuid REFERENCES commun.commentaire(id) ON DELETE CASCADE,   -- fil de discussion
    auteur_id       uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    contenu         text NOT NULL,
    est_modifie     boolean NOT NULL DEFAULT false,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE INDEX ix_commentaire_cible  ON commun.commentaire (type_cible, cible_id, cree_le);
CREATE INDEX ix_commentaire_parent ON commun.commentaire (parent_id);
CREATE INDEX ix_commentaire_auteur ON commun.commentaire (auteur_id);

CREATE TABLE commun.piece_jointe (
    id               uuid PRIMARY KEY DEFAULT uuidv7(),
    type_cible       varchar(30)  NOT NULL,
    cible_id         uuid NOT NULL,
    nom_fichier      varchar(255) NOT NULL,
    type_mime        varchar(100) NOT NULL,
    taille_octets    bigint NOT NULL CHECK (taille_octets >= 0),
    chemin_stockage  varchar(500) NOT NULL,     -- fichier hors base
    empreinte_sha256 char(64) NOT NULL,
    televerse_par_id uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    cree_le          timestamptz NOT NULL DEFAULT now(),
    cree_par         uuid,
    modifie_le       timestamptz,
    modifie_par      uuid,
    est_supprime     boolean NOT NULL DEFAULT false,
    supprime_le      timestamptz,
    supprime_par     uuid
);
CREATE INDEX ix_piece_jointe_cible ON commun.piece_jointe (type_cible, cible_id);
CREATE INDEX ix_piece_jointe_auteur ON commun.piece_jointe (televerse_par_id);

CREATE TABLE commun.notification (
    id               uuid PRIMARY KEY DEFAULT uuidv7(),
    destinataire_id  uuid NOT NULL REFERENCES org.agent(id) ON DELETE CASCADE,
    type             varchar(50)  NOT NULL,     -- AFFECTATION_RECUE, VALIDATION_DEMANDEE, ECHEANCE_PROCHE…
    titre            varchar(200) NOT NULL,
    message          text,
    lien             varchar(500),
    est_lue          boolean NOT NULL DEFAULT false,
    date_lecture     timestamptz,
    cree_le          timestamptz NOT NULL DEFAULT now(),
    cree_par         uuid,
    modifie_le       timestamptz,
    modifie_par      uuid,
    est_supprime     boolean NOT NULL DEFAULT false,
    supprime_le      timestamptz,
    supprime_par     uuid
);
CREATE INDEX ix_notification_non_lues ON commun.notification (destinataire_id, cree_le DESC) WHERE NOT est_lue AND NOT est_supprime;

-- Préférences de notification (P9-T03) : une ligne par agent et par type où l'agent s'écarte du défaut (type actif).
CREATE TABLE commun.preference_notification (
    id               uuid PRIMARY KEY DEFAULT uuidv7(),
    agent_id         uuid NOT NULL REFERENCES org.agent(id) ON DELETE CASCADE,
    type             varchar(50)  NOT NULL,
    est_active       boolean NOT NULL DEFAULT true,
    cree_le          timestamptz NOT NULL DEFAULT now(),
    cree_par         uuid,
    modifie_le       timestamptz,
    modifie_par      uuid,
    est_supprime     boolean NOT NULL DEFAULT false,
    supprime_le      timestamptz,
    supprime_par     uuid
);
CREATE UNIQUE INDEX ux_preference_notification ON commun.preference_notification (agent_id, type) WHERE NOT est_supprime;

-- Abonnements (P9-T04) : un agent suit un élément (PROJET, PHASE, TACHE, TICKET) et est notifié de ses changements de statut.
CREATE TABLE commun.abonnement (
    id               uuid PRIMARY KEY DEFAULT uuidv7(),
    agent_id         uuid NOT NULL REFERENCES org.agent(id) ON DELETE CASCADE,
    type_cible       varchar(30) NOT NULL,
    cible_id         uuid NOT NULL,
    cree_le          timestamptz NOT NULL DEFAULT now(),
    cree_par         uuid,
    modifie_le       timestamptz,
    modifie_par      uuid,
    est_supprime     boolean NOT NULL DEFAULT false,
    supprime_le      timestamptz,
    supprime_par     uuid
);
CREATE UNIQUE INDEX ux_abonnement ON commun.abonnement (agent_id, type_cible, cible_id) WHERE NOT est_supprime;
CREATE INDEX ix_abonnement_cible ON commun.abonnement (type_cible, cible_id) WHERE NOT est_supprime;

-- Journal d'audit : append-only, chaîné par empreinte (infalsifiable).
CREATE TABLE commun.historique (
    id                    bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    type_cible            varchar(30) NOT NULL,
    cible_id              uuid NOT NULL,
    action                varchar(15) NOT NULL CHECK (action IN ('CREATION','MODIFICATION','SUPPRESSION','RESTAURATION','CONSULTATION')),
    champ                 varchar(100),
    ancienne_valeur       text,
    nouvelle_valeur       text,
    agent_id              uuid,                -- sans FK : le journal ne doit jamais bloquer
    date_action           timestamptz NOT NULL DEFAULT now(),
    adresse_ip            inet,
    correlation_id        uuid,                -- regroupe les lignes d'une même requête
    empreinte_precedente  char(64),
    empreinte             char(64) NOT NULL    -- sha256(empreinte_precedente || contenu de la ligne), calculée par l'application
);
CREATE INDEX ix_historique_cible ON commun.historique (type_cible, cible_id, date_action);
CREATE INDEX ix_historique_agent ON commun.historique (agent_id, date_action);

CREATE FUNCTION commun.fn_historique_lecture_seule() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'commun.historique est en ajout seul : % interdit', TG_OP;
END;
$$;

CREATE TRIGGER tg_historique_lecture_seule
    BEFORE UPDATE OR DELETE ON commun.historique
    FOR EACH ROW EXECUTE FUNCTION commun.fn_historique_lecture_seule();

-- =============================================================================
-- SCHÉMA modelisation — Métamodèle du générateur de code
-- =============================================================================

CREATE TABLE modelisation.modele_domaine (
    id                uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id         uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    nom               varchar(150) NOT NULL,
    version           integer NOT NULL DEFAULT 1 CHECK (version > 0),
    statut            varchar(15) NOT NULL DEFAULT 'BROUILLON' CHECK (statut IN ('BROUILLON','EN_VALIDATION','VALIDE','FIGE')),
    namespace_racine  varchar(100) NOT NULL,
    sgbd_cible        varchar(20)  NOT NULL DEFAULT 'POSTGRESQL' CHECK (sgbd_cible IN ('POSTGRESQL')),
    description       text,
    cree_le           timestamptz NOT NULL DEFAULT now(),
    cree_par          uuid,
    modifie_le        timestamptz,
    modifie_par       uuid,
    est_supprime      boolean NOT NULL DEFAULT false,
    supprime_le       timestamptz,
    supprime_par      uuid
);
CREATE UNIQUE INDEX ux_modele_projet_version ON modelisation.modele_domaine (projet_id, version) WHERE NOT est_supprime;

CREATE TABLE modelisation.module (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    modele_id       uuid NOT NULL REFERENCES modelisation.modele_domaine(id) ON DELETE CASCADE,
    code            varchar(50)  NOT NULL,
    nom             varchar(150) NOT NULL,
    schema_bd       varchar(63)  NOT NULL CHECK (schema_bd ~ '^[a-z][a-z0-9_]*$'),
    namespace       varchar(100) NOT NULL,
    ordre           smallint NOT NULL DEFAULT 1,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_module_code ON modelisation.module (modele_id, code) WHERE NOT est_supprime;

CREATE TABLE modelisation.enumeration (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    module_id       uuid NOT NULL REFERENCES modelisation.module(id) ON DELETE CASCADE,
    nom             varchar(100) NOT NULL,
    nom_technique   varchar(63)  NOT NULL,
    stockage        varchar(10)  NOT NULL DEFAULT 'TEXTE' CHECK (stockage IN ('ENTIER','TEXTE')),
    description     text,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_enumeration_nom ON modelisation.enumeration (module_id, nom_technique) WHERE NOT est_supprime;

CREATE TABLE modelisation.valeur_enumeration (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    enumeration_id  uuid NOT NULL REFERENCES modelisation.enumeration(id) ON DELETE CASCADE,
    code            varchar(50)  NOT NULL,
    libelle         varchar(150) NOT NULL,
    valeur          integer,
    ordre           smallint NOT NULL DEFAULT 1,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_valeur_enumeration ON modelisation.valeur_enumeration (enumeration_id, code) WHERE NOT est_supprime;

CREATE TABLE modelisation.entite (
    id                        uuid PRIMARY KEY DEFAULT uuidv7(),
    module_id                 uuid NOT NULL REFERENCES modelisation.module(id) ON DELETE CASCADE,
    entite_parent_id          uuid REFERENCES modelisation.entite(id) ON DELETE RESTRICT,   -- héritage
    nom                       varchar(100) NOT NULL,
    nom_technique             varchar(63)  NOT NULL CHECK (nom_technique ~ '^[a-z][a-z0-9_]*$'),
    nom_pluriel               varchar(100) NOT NULL,
    libelle_ui                varchar(150),
    description               text,
    stereotype                varchar(15) NOT NULL DEFAULT 'ENTITE' CHECK (stereotype IN ('ENTITE','REFERENTIEL','VALEUR','INTERFACE')),
    est_abstraite             boolean NOT NULL DEFAULT false,
    strategie_heritage        varchar(5) CHECK (strategie_heritage IN ('TPH','TPT','TPC')),
    est_racine_agregat        boolean NOT NULL DEFAULT true,
    avec_audit                boolean NOT NULL DEFAULT true,
    avec_suppression_logique  boolean NOT NULL DEFAULT true,
    avec_concurrence          boolean NOT NULL DEFAULT true,
    generer_api               boolean NOT NULL DEFAULT true,
    generer_pages             boolean NOT NULL DEFAULT true,
    attribut_libelle_id       uuid,                -- FK vers modelisation.attribut ajoutée plus bas
    cree_le                   timestamptz NOT NULL DEFAULT now(),
    cree_par                  uuid,
    modifie_le                timestamptz,
    modifie_par               uuid,
    est_supprime              boolean NOT NULL DEFAULT false,
    supprime_le               timestamptz,
    supprime_par              uuid,
    CONSTRAINT ck_entite_heritage CHECK (entite_parent_id IS NULL OR entite_parent_id <> id)
);
CREATE UNIQUE INDEX ux_entite_nom_technique ON modelisation.entite (module_id, nom_technique) WHERE NOT est_supprime;
CREATE INDEX ix_entite_parent               ON modelisation.entite (entite_parent_id);

CREATE TABLE modelisation.entite_interface (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    entite_id       uuid NOT NULL REFERENCES modelisation.entite(id) ON DELETE CASCADE,
    interface_id    uuid NOT NULL REFERENCES modelisation.entite(id) ON DELETE CASCADE,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid,
    CONSTRAINT ck_entite_interface CHECK (entite_id <> interface_id)
);
CREATE UNIQUE INDEX ux_entite_interface ON modelisation.entite_interface (entite_id, interface_id) WHERE NOT est_supprime;
CREATE INDEX ix_entite_interface_itf    ON modelisation.entite_interface (interface_id);

CREATE TABLE modelisation.association (
    id                 uuid PRIMARY KEY DEFAULT uuidv7(),
    modele_id          uuid NOT NULL REFERENCES modelisation.modele_domaine(id) ON DELETE CASCADE,
    nom                varchar(100) NOT NULL,          -- verbe MERISE : contient, affecte…
    nom_technique      varchar(63)  NOT NULL,
    nature             varchar(15)  NOT NULL DEFAULT 'ASSOCIATION' CHECK (nature IN ('ASSOCIATION','COMPOSITION','AGREGATION','POLYMORPHE')),
    regle_suppression  varchar(10)  NOT NULL DEFAULT 'RESTRICT' CHECK (regle_suppression IN ('CASCADE','RESTRICT','SET_NULL')),
    description        text,
    cree_le            timestamptz NOT NULL DEFAULT now(),
    cree_par           uuid,
    modifie_le         timestamptz,
    modifie_par        uuid,
    est_supprime       boolean NOT NULL DEFAULT false,
    supprime_le        timestamptz,
    supprime_par       uuid
);
CREATE INDEX ix_association_modele ON modelisation.association (modele_id);

CREATE TABLE modelisation.patte (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    association_id  uuid NOT NULL REFERENCES modelisation.association(id) ON DELETE CASCADE,
    entite_id       uuid NOT NULL REFERENCES modelisation.entite(id) ON DELETE CASCADE,
    card_min        smallint   NOT NULL CHECK (card_min IN (0,1)),
    card_max        varchar(1) NOT NULL CHECK (card_max IN ('1','N')),
    role            varchar(63),                      -- obligatoire pour une association réflexive (R7)
    nom_navigation  varchar(100),
    est_navigable   boolean NOT NULL DEFAULT true,
    ordre           smallint NOT NULL DEFAULT 1,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE INDEX ix_patte_association ON modelisation.patte (association_id);
CREATE INDEX ix_patte_entite      ON modelisation.patte (entite_id);

CREATE TABLE modelisation.attribut (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    entite_id            uuid REFERENCES modelisation.entite(id) ON DELETE CASCADE,
    association_id       uuid REFERENCES modelisation.association(id) ON DELETE CASCADE,   -- association porteuse
    enumeration_id       uuid REFERENCES modelisation.enumeration(id) ON DELETE RESTRICT,
    nom                  varchar(100) NOT NULL,
    nom_technique        varchar(63)  NOT NULL CHECK (nom_technique ~ '^[a-z][a-z0-9_]*$'),
    libelle_ui           varchar(150),
    type_logique         varchar(15)  NOT NULL CHECK (type_logique IN ('TEXTE','TEXTE_LONG','ENTIER','DECIMAL','BOOLEEN','DATE','DATE_HEURE','UUID','ENUM','JSON','FICHIER')),
    longueur             integer CHECK (longueur > 0),
    precision_num        smallint CHECK (precision_num BETWEEN 1 AND 38),
    echelle              smallint CHECK (echelle >= 0),
    est_identifiant      boolean NOT NULL DEFAULT false,
    est_obligatoire      boolean NOT NULL DEFAULT false,
    est_unique           boolean NOT NULL DEFAULT false,
    est_calcule          boolean NOT NULL DEFAULT false,
    valeur_defaut        varchar(200),
    visibilite           varchar(10) NOT NULL DEFAULT 'PUBLIC' CHECK (visibilite IN ('PUBLIC','PROTEGE','PRIVE')),
    regex_validation     varchar(300),
    valeur_min           varchar(50),
    valeur_max           varchar(50),
    controle_ui          varchar(10) CHECK (controle_ui IN ('TEXTE','ZONE','NOMBRE','DATE','LISTE','CASE','FICHIER')),
    afficher_dans_liste  boolean NOT NULL DEFAULT true,
    est_filtrable        boolean NOT NULL DEFAULT false,
    est_triable          boolean NOT NULL DEFAULT true,
    ordre                smallint NOT NULL DEFAULT 1,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid,
    CONSTRAINT ck_attribut_proprietaire CHECK (num_nonnulls(entite_id, association_id) = 1),
    CONSTRAINT ck_attribut_enum         CHECK ((type_logique = 'ENUM') = (enumeration_id IS NOT NULL)),
    CONSTRAINT ck_attribut_decimal      CHECK (type_logique <> 'DECIMAL' OR precision_num IS NOT NULL),
    CONSTRAINT ck_attribut_echelle      CHECK (echelle IS NULL OR precision_num IS NULL OR echelle <= precision_num)
);
CREATE UNIQUE INDEX ux_attribut_entite      ON modelisation.attribut (entite_id, nom_technique)      WHERE entite_id IS NOT NULL AND NOT est_supprime;
CREATE UNIQUE INDEX ux_attribut_association ON modelisation.attribut (association_id, nom_technique) WHERE association_id IS NOT NULL AND NOT est_supprime;
CREATE INDEX ix_attribut_enumeration        ON modelisation.attribut (enumeration_id);

ALTER TABLE modelisation.entite
    ADD CONSTRAINT fk_entite_attribut_libelle FOREIGN KEY (attribut_libelle_id) REFERENCES modelisation.attribut(id) ON DELETE SET NULL;

CREATE TABLE modelisation.index_entite (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    entite_id       uuid NOT NULL REFERENCES modelisation.entite(id) ON DELETE CASCADE,
    nom             varchar(63) NOT NULL,
    est_unique      boolean NOT NULL DEFAULT false,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE INDEX ix_index_entite ON modelisation.index_entite (entite_id);

CREATE TABLE modelisation.index_attribut (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    index_id        uuid NOT NULL REFERENCES modelisation.index_entite(id) ON DELETE CASCADE,
    attribut_id     uuid NOT NULL REFERENCES modelisation.attribut(id) ON DELETE CASCADE,
    ordre           smallint NOT NULL DEFAULT 1,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_index_attribut ON modelisation.index_attribut (index_id, attribut_id) WHERE NOT est_supprime;
CREATE INDEX ix_index_attribut_attr   ON modelisation.index_attribut (attribut_id);

CREATE TABLE modelisation.methode (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    entite_id       uuid NOT NULL REFERENCES modelisation.entite(id) ON DELETE CASCADE,
    nom             varchar(100) NOT NULL,
    type_retour     varchar(150) NOT NULL DEFAULT 'void',
    visibilite      varchar(10)  NOT NULL DEFAULT 'PUBLIC' CHECK (visibilite IN ('PUBLIC','PROTEGE','PRIVE')),
    couche_cible    varchar(15)  NOT NULL DEFAULT 'SERVICE' CHECK (couche_cible IN ('ENTITE','SERVICE','ORCHESTRATION')),
    est_async       boolean NOT NULL DEFAULT true,
    est_statique    boolean NOT NULL DEFAULT false,
    description     text,
    ordre           smallint NOT NULL DEFAULT 1,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE INDEX ix_methode_entite ON modelisation.methode (entite_id);

CREATE TABLE modelisation.parametre_methode (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    methode_id      uuid NOT NULL REFERENCES modelisation.methode(id) ON DELETE CASCADE,
    nom             varchar(100) NOT NULL,
    type            varchar(150) NOT NULL,
    ordre           smallint NOT NULL DEFAULT 1,
    est_optionnel   boolean NOT NULL DEFAULT false,
    valeur_defaut   varchar(200),
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_parametre_methode ON modelisation.parametre_methode (methode_id, nom) WHERE NOT est_supprime;

-- ----- MLD dérivé (résultat de la transformation R1..R10) -----

CREATE TABLE modelisation.table_bd (
    id                     uuid PRIMARY KEY DEFAULT uuidv7(),
    modele_id              uuid NOT NULL REFERENCES modelisation.modele_domaine(id) ON DELETE CASCADE,
    entite_source_id       uuid REFERENCES modelisation.entite(id) ON DELETE SET NULL,
    association_source_id  uuid REFERENCES modelisation.association(id) ON DELETE SET NULL,
    nom                    varchar(63) NOT NULL,
    schema_bd              varchar(63) NOT NULL,
    est_table_association  boolean NOT NULL DEFAULT false,
    est_surchargee         boolean NOT NULL DEFAULT false,   -- ajustée à la main : protégée à la régénération
    cree_le                timestamptz NOT NULL DEFAULT now(),
    cree_par               uuid,
    modifie_le             timestamptz,
    modifie_par            uuid,
    est_supprime           boolean NOT NULL DEFAULT false,
    supprime_le            timestamptz,
    supprime_par           uuid
);
CREATE UNIQUE INDEX ux_table_bd           ON modelisation.table_bd (modele_id, schema_bd, nom) WHERE NOT est_supprime;
CREATE INDEX ix_table_bd_entite           ON modelisation.table_bd (entite_source_id);
CREATE INDEX ix_table_bd_association      ON modelisation.table_bd (association_source_id);

CREATE TABLE modelisation.colonne (
    id                  uuid PRIMARY KEY DEFAULT uuidv7(),
    table_id            uuid NOT NULL REFERENCES modelisation.table_bd(id) ON DELETE CASCADE,
    attribut_source_id  uuid REFERENCES modelisation.attribut(id) ON DELETE SET NULL,
    nom                 varchar(63)  NOT NULL,
    type_physique       varchar(100) NOT NULL,
    est_nullable        boolean NOT NULL DEFAULT true,
    est_cle_primaire    boolean NOT NULL DEFAULT false,
    valeur_defaut       varchar(200),
    ordre               smallint NOT NULL DEFAULT 1,
    est_surchargee      boolean NOT NULL DEFAULT false,
    cree_le             timestamptz NOT NULL DEFAULT now(),
    cree_par            uuid,
    modifie_le          timestamptz,
    modifie_par         uuid,
    est_supprime        boolean NOT NULL DEFAULT false,
    supprime_le         timestamptz,
    supprime_par        uuid
);
CREATE UNIQUE INDEX ux_colonne        ON modelisation.colonne (table_id, nom) WHERE NOT est_supprime;
CREATE INDEX ix_colonne_attribut      ON modelisation.colonne (attribut_source_id);

CREATE TABLE modelisation.cle_etrangere (
    id                     uuid PRIMARY KEY DEFAULT uuidv7(),
    table_id               uuid NOT NULL REFERENCES modelisation.table_bd(id) ON DELETE CASCADE,
    colonne_id             uuid NOT NULL REFERENCES modelisation.colonne(id) ON DELETE CASCADE,
    table_referencee_id    uuid NOT NULL REFERENCES modelisation.table_bd(id) ON DELETE CASCADE,
    colonne_referencee_id  uuid NOT NULL REFERENCES modelisation.colonne(id) ON DELETE CASCADE,
    patte_source_id        uuid REFERENCES modelisation.patte(id) ON DELETE SET NULL,
    nom                    varchar(63) NOT NULL,
    on_delete              varchar(10) NOT NULL DEFAULT 'RESTRICT' CHECK (on_delete IN ('CASCADE','RESTRICT','SET_NULL')),
    cree_le                timestamptz NOT NULL DEFAULT now(),
    cree_par               uuid,
    modifie_le             timestamptz,
    modifie_par            uuid,
    est_supprime           boolean NOT NULL DEFAULT false,
    supprime_le            timestamptz,
    supprime_par           uuid
);
CREATE INDEX ix_cle_etrangere_table      ON modelisation.cle_etrangere (table_id);
CREATE INDEX ix_cle_etrangere_colonne    ON modelisation.cle_etrangere (colonne_id);
CREATE INDEX ix_cle_etrangere_table_ref  ON modelisation.cle_etrangere (table_referencee_id);
CREATE INDEX ix_cle_etrangere_col_ref    ON modelisation.cle_etrangere (colonne_referencee_id);
CREATE INDEX ix_cle_etrangere_patte      ON modelisation.cle_etrangere (patte_source_id);

CREATE TABLE modelisation.correspondance_type (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    type_logique    varchar(15)  NOT NULL,
    cible           varchar(15)  NOT NULL CHECK (cible IN ('POSTGRESQL','CSHARP')),
    type_physique   varchar(100) NOT NULL,           -- {longueur}, {precision}, {echelle} remplacés par le générateur
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_correspondance_type ON modelisation.correspondance_type (type_logique, cible) WHERE NOT est_supprime;

-- ----- Diagrammes (vues) -----

CREATE TABLE modelisation.diagramme (
    id                 uuid PRIMARY KEY DEFAULT uuidv7(),
    modele_id          uuid NOT NULL REFERENCES modelisation.modele_domaine(id) ON DELETE CASCADE,
    type               varchar(20) NOT NULL CHECK (type IN ('MCD','CLASSES','MLD','SEQUENCE','CAS_UTILISATION','ACTIVITE','ETATS','COMPOSANTS','DEPLOIEMENT','BPMN','C4')),
    nom                varchar(150) NOT NULL,
    contenu            jsonb,            -- sémantique des diagrammes documentaires
    source_texte       text,             -- PlantUML / Mermaid
    statut_validation  varchar(15) NOT NULL DEFAULT 'BROUILLON' CHECK (statut_validation IN ('BROUILLON','EN_VALIDATION','VALIDE','REJETE')),
    version            integer NOT NULL DEFAULT 1,
    cree_le            timestamptz NOT NULL DEFAULT now(),
    cree_par           uuid,
    modifie_le         timestamptz,
    modifie_par        uuid,
    est_supprime       boolean NOT NULL DEFAULT false,
    supprime_le        timestamptz,
    supprime_par       uuid
);
CREATE INDEX ix_diagramme_modele ON modelisation.diagramme (modele_id, type);

CREATE TABLE modelisation.element_diagramme (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    diagramme_id    uuid NOT NULL REFERENCES modelisation.diagramme(id) ON DELETE CASCADE,
    type_element    varchar(20) NOT NULL CHECK (type_element IN ('ENTITE','ASSOCIATION','ENUMERATION','TABLE','NOTE')),
    element_id      uuid NOT NULL,       -- polymorphe : id de l'entité, association, enum ou table
    x               numeric(10,2) NOT NULL DEFAULT 0,
    y               numeric(10,2) NOT NULL DEFAULT 0,
    largeur         numeric(10,2),
    hauteur         numeric(10,2),
    style           jsonb,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE UNIQUE INDEX ux_element_diagramme ON modelisation.element_diagramme (diagramme_id, type_element, element_id) WHERE NOT est_supprime;

-- ----- Génération -----

CREATE TABLE modelisation.config_generation (
    id               uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id        uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    stack_back       varchar(20) NOT NULL DEFAULT 'DOTNET_10'   CHECK (stack_back  IN ('DOTNET_10')),
    stack_front      varchar(20) NOT NULL DEFAULT 'BLAZOR_WASM' CHECK (stack_front IN ('BLAZOR_WASM')),
    architecture     varchar(20) NOT NULL DEFAULT 'COUCHES_GP'  CHECK (architecture IN ('COUCHES_GP')),
    depot_gitlab_id  varchar(100),
    branche_cible    varchar(100) NOT NULL DEFAULT 'generation/socle',
    cree_le          timestamptz NOT NULL DEFAULT now(),
    cree_par         uuid,
    modifie_le       timestamptz,
    modifie_par      uuid,
    est_supprime     boolean NOT NULL DEFAULT false,
    supprime_le      timestamptz,
    supprime_par     uuid
);
CREATE UNIQUE INDEX ux_config_generation_projet ON modelisation.config_generation (projet_id) WHERE NOT est_supprime;

CREATE TABLE modelisation.template_generation (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    config_id       uuid REFERENCES modelisation.config_generation(id) ON DELETE CASCADE,   -- NULL = template global
    couche          varchar(15) NOT NULL CHECK (couche IN ('ENTITE','DTO','MAPPING','REPOSITORY','SERVICE','ORCHESTRATION','CONTROLLER','API_CLIENT','FRONT_SERVICE','FRONT_MODEL','PAGE','SQL','DOCKER','CI')),
    portee          varchar(10) NOT NULL DEFAULT 'ENTITE' CHECK (portee IN ('ENTITE','MODULE','MODELE')),   -- exécuté une fois par…
    nom             varchar(100) NOT NULL,
    chemin_sortie   varchar(300) NOT NULL,        -- src/{Nom}-Backend/Services/{Module}/{Entite}Service.g.cs
    contenu         text NOT NULL,                -- template Scriban
    version         integer NOT NULL DEFAULT 1,
    est_defaut      boolean NOT NULL DEFAULT false,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE INDEX ix_template_config_couche ON modelisation.template_generation (config_id, couche);

CREATE TABLE modelisation.execution_generation (
    id              uuid PRIMARY KEY DEFAULT uuidv7(),
    modele_id       uuid NOT NULL REFERENCES modelisation.modele_domaine(id) ON DELETE CASCADE,
    version_modele  integer NOT NULL,
    lanceur_id      uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    date_execution  timestamptz NOT NULL DEFAULT now(),
    statut          varchar(10) NOT NULL DEFAULT 'EN_COURS' CHECK (statut IN ('EN_COURS','SUCCES','ECHEC')),
    nb_fichiers     integer,
    branche         varchar(100),
    commit_sha      char(40),
    rapport         jsonb,
    cree_le         timestamptz NOT NULL DEFAULT now(),
    cree_par        uuid,
    modifie_le      timestamptz,
    modifie_par     uuid,
    est_supprime    boolean NOT NULL DEFAULT false,
    supprime_le     timestamptz,
    supprime_par    uuid
);
CREATE INDEX ix_execution_modele ON modelisation.execution_generation (modele_id, date_execution DESC);
CREATE INDEX ix_execution_lanceur ON modelisation.execution_generation (lanceur_id);

CREATE TABLE deploiement.environnement (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    type_environnement   varchar(10) NOT NULL CHECK (type_environnement IN ('DEV','RECETTE','PREPROD','PROD')),
    nom                  varchar(100) NOT NULL,
    url                  varchar(500),               -- http(s) uniquement ; aucun secret stocké
    serveurs             varchar(1000),              -- noms ou adresses des serveurs, un par ligne
    responsable_id       uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_environnement_type ON deploiement.environnement (projet_id, type_environnement) WHERE NOT est_supprime;
CREATE INDEX ix_environnement_responsable ON deploiement.environnement (responsable_id);

CREATE TABLE deploiement.execution_deploiement (
    id               uuid PRIMARY KEY DEFAULT uuidv7(),
    environnement_id uuid NOT NULL REFERENCES deploiement.environnement(id) ON DELETE CASCADE,
    version          varchar(100) NOT NULL,          -- version ou tag déployé
    statut           varchar(20) NOT NULL DEFAULT 'PLANIFIE' CHECK (statut IN ('PLANIFIE','EN_COURS','REUSSI','ECHEC','ANNULE')),
    debut_le         timestamptz,
    fin_le           timestamptz,
    deploye_par_id   uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    commentaire      text,
    pipeline_id      varchar(30),                    -- pipeline GitLab déclenché (identifiant en texte) ; sert à rattacher le webhook
    pipeline_url     varchar(500),
    tickets_inclus   text,                           -- numéros de ticket séparés par des virgules (livrés depuis la dernière version réussie)
    approuve_par_id  uuid REFERENCES org.agent(id) ON DELETE SET NULL,  -- approbateur d'un déploiement PROD (P13-T04) ; distinct de deploye_par_id
    approuve_le      timestamptz,
    est_rollback     boolean NOT NULL DEFAULT false, -- redéploiement d'une version précédente réussie
    cree_le          timestamptz NOT NULL DEFAULT now(),
    cree_par         uuid,
    modifie_le       timestamptz,
    modifie_par      uuid,
    est_supprime     boolean NOT NULL DEFAULT false,
    supprime_le      timestamptz,
    supprime_par     uuid,
    CONSTRAINT ck_execution_deploiement_dates CHECK (fin_le IS NULL OR debut_le IS NULL OR fin_le >= debut_le)
);
CREATE INDEX ix_execution_deploiement_environnement ON deploiement.execution_deploiement (environnement_id, debut_le DESC);
CREATE INDEX ix_execution_deploiement_deploye_par ON deploiement.execution_deploiement (deploye_par_id);
CREATE INDEX ix_execution_deploiement_approuve_par ON deploiement.execution_deploiement (approuve_par_id);

-- =============================================================================
-- SCHÉMA cadrage — Brainstorming et cadrage (idées, ateliers, post-its, votes)
-- =============================================================================

CREATE TABLE cadrage.idee (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    numero               integer NOT NULL,           -- IDE-001 : numéro lisible par projet
    titre                varchar(200) NOT NULL,
    contexte             text,
    problematique        text,
    objectifs            text,
    beneficiaires        text,
    contraintes_reglementaires text,
    statut               varchar(15) NOT NULL DEFAULT 'PROPOSEE' CHECK (statut IN ('PROPOSEE','RETENUE','ECARTEE','CONVERTIE')),
    valeur               smallint CHECK (valeur BETWEEN 1 AND 5),   -- priorisation valeur / effort
    effort               smallint CHECK (effort BETWEEN 1 AND 5),
    reach                integer CHECK (reach >= 0),                          -- RICE : personnes touchées par période
    impact               numeric(3,2) CHECK (impact IN (0.25, 0.5, 1, 2, 3)), -- RICE : échelle Intercom
    confiance            numeric(3,2) CHECK (confiance BETWEEN 0 AND 1),      -- RICE : 0,5 / 0,8 / 1 ; l'effort RICE est la colonne effort
    auteur_id            uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_idee_numero ON cadrage.idee (projet_id, numero);   -- jamais réutilisé (traçabilité)
CREATE INDEX ix_idee_auteur ON cadrage.idee (auteur_id);

CREATE TABLE cadrage.session_atelier (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    titre                varchar(200) NOT NULL,
    type_atelier         varchar(20) NOT NULL DEFAULT 'LIBRE' CHECK (type_atelier IN ('LIBRE','SWOT','CINQ_POURQUOI','PERSONA','EMPATHY_MAP','LEAN_CANVAS','MOSCOW','PARTIES_PRENANTES')),
    statut               varchar(15) NOT NULL DEFAULT 'PLANIFIEE' CHECK (statut IN ('PLANIFIEE','EN_COURS','TERMINEE')),
    animateur_id         uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    debut_le             timestamptz,
    fin_le               timestamptz,
    duree_minuteur_min   smallint CHECK (duree_minuteur_min > 0),
    est_anonyme          boolean NOT NULL DEFAULT false,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid,
    CONSTRAINT ck_session_atelier_dates CHECK (fin_le IS NULL OR debut_le IS NULL OR fin_le >= debut_le)
);
CREATE INDEX ix_session_atelier_projet ON cadrage.session_atelier (projet_id);
CREATE INDEX ix_session_atelier_animateur ON cadrage.session_atelier (animateur_id);

CREATE TABLE cadrage.post_it (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    session_id           uuid NOT NULL REFERENCES cadrage.session_atelier(id) ON DELETE CASCADE,
    auteur_id            uuid REFERENCES org.agent(id) ON DELETE SET NULL,   -- masqué à l'affichage en mode anonyme
    libelle              varchar(500) NOT NULL,      -- texte du post-it
    groupe               varchar(100),               -- regroupement ou zone du modèle d'atelier (ex. FORCES en SWOT)
    position_x           numeric(10,2) NOT NULL DEFAULT 0,
    position_y           numeric(10,2) NOT NULL DEFAULT 0,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE INDEX ix_post_it_session ON cadrage.post_it (session_id);
CREATE INDEX ix_post_it_auteur ON cadrage.post_it (auteur_id);

CREATE TABLE cadrage.vote (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    agent_id             uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    post_it_id           uuid REFERENCES cadrage.post_it(id) ON DELETE CASCADE,
    idee_id              uuid REFERENCES cadrage.idee(id) ON DELETE CASCADE,
    poids                smallint NOT NULL DEFAULT 1 CHECK (poids BETWEEN 1 AND 10),
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid,
    CONSTRAINT ck_vote_cible CHECK (num_nonnulls(post_it_id, idee_id) = 1)
);
CREATE UNIQUE INDEX ux_vote_post_it ON cadrage.vote (agent_id, post_it_id) WHERE NOT est_supprime;   -- un vote par agent et par post-it
CREATE UNIQUE INDEX ux_vote_idee ON cadrage.vote (agent_id, idee_id) WHERE NOT est_supprime;         -- un vote par agent et par idée
CREATE INDEX ix_vote_post_it ON cadrage.vote (post_it_id);
CREATE INDEX ix_vote_idee ON cadrage.vote (idee_id);

-- =============================================================================
-- SCHÉMA exigences — Exigences, user stories, règles de gestion, glossaire, changements, traçabilité
-- =============================================================================

CREATE TABLE exigences.exigence (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    numero               integer NOT NULL,           -- EXG-001
    type_exigence        varchar(20) NOT NULL CHECK (type_exigence IN ('FONCTIONNELLE','NON_FONCTIONNELLE')),
    titre                varchar(250) NOT NULL,
    description          text,
    priorite             varchar(10) NOT NULL DEFAULT 'SHOULD' CHECK (priorite IN ('MUST','SHOULD','COULD','WONT')),
    source               varchar(200),
    statut               varchar(15) NOT NULL DEFAULT 'BROUILLON' CHECK (statut IN ('BROUILLON','A_VALIDER','VALIDEE','REJETEE','OBSOLETE')),
    idee_id              uuid REFERENCES cadrage.idee(id) ON DELETE SET NULL,      -- conversion idée → exigence (lien conservé)
    post_it_id           uuid REFERENCES cadrage.post_it(id) ON DELETE SET NULL,   -- conversion post-it → exigence
    valide_par_id        uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    valide_le            timestamptz,
    version              integer NOT NULL DEFAULT 1 CHECK (version >= 1),         -- une demande de changement acceptée crée la version n+1 (même numéro)
    version_precedente_id uuid REFERENCES exigences.exigence(id) ON DELETE SET NULL,
    est_courante         boolean NOT NULL DEFAULT true,                          -- une seule version courante par numéro ; les anciennes restent consultables
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_exigence_numero ON exigences.exigence (projet_id, numero, version);
CREATE UNIQUE INDEX ux_exigence_courante ON exigences.exigence (projet_id, numero) WHERE est_courante;
CREATE INDEX ix_exigence_version_precedente ON exigences.exigence (version_precedente_id);
CREATE INDEX ix_exigence_idee ON exigences.exigence (idee_id);
CREATE INDEX ix_exigence_post_it ON exigences.exigence (post_it_id);
CREATE INDEX ix_exigence_valide_par ON exigences.exigence (valide_par_id);

CREATE TABLE exigences.user_story (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    numero               integer NOT NULL,           -- US-001
    exigence_id          uuid REFERENCES exigences.exigence(id) ON DELETE SET NULL,
    en_tant_que          varchar(200) NOT NULL,
    je_veux              text NOT NULL,
    afin_de              text,
    priorite             varchar(10) NOT NULL DEFAULT 'SHOULD' CHECK (priorite IN ('MUST','SHOULD','COULD','WONT')),
    statut               varchar(15) NOT NULL DEFAULT 'BROUILLON' CHECK (statut IN ('BROUILLON','PRETE','REALISEE','ABANDONNEE')),
    ticket_id            uuid REFERENCES planif.ticket(id) ON DELETE SET NULL,     -- story réalisée par un ticket
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_user_story_numero ON exigences.user_story (projet_id, numero);
CREATE INDEX ix_user_story_exigence ON exigences.user_story (exigence_id);
CREATE INDEX ix_user_story_ticket ON exigences.user_story (ticket_id);

CREATE TABLE exigences.critere_acceptation (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    user_story_id        uuid NOT NULL REFERENCES exigences.user_story(id) ON DELETE CASCADE,
    ordre                smallint NOT NULL DEFAULT 0,
    etant_donne          text NOT NULL,              -- Gherkin : Étant donné / Quand / Alors
    quand                text NOT NULL,
    alors                text NOT NULL,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE INDEX ix_critere_acceptation_user_story ON exigences.critere_acceptation (user_story_id, ordre);

CREATE TABLE exigences.regle_gestion (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    numero               integer NOT NULL,           -- RG-001
    titre                varchar(250) NOT NULL,
    description          text NOT NULL,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_regle_gestion_numero ON exigences.regle_gestion (projet_id, numero);

CREATE TABLE exigences.terme_glossaire (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    terme                varchar(150) NOT NULL,
    definition           text NOT NULL,
    synonymes            varchar(500),
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_terme_glossaire ON exigences.terme_glossaire (projet_id, terme) WHERE NOT est_supprime;

CREATE TABLE exigences.demande_changement (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    numero               integer NOT NULL,           -- DC-001
    titre                varchar(250) NOT NULL,
    description          text NOT NULL,
    exigence_id          uuid REFERENCES exigences.exigence(id) ON DELETE SET NULL,
    demandeur_id         uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    analyse_impact       text,
    impact_charge_jh     numeric(8,2) CHECK (impact_charge_jh >= 0),
    titre_propose        varchar(250),               -- champs de l'exigence que la demande modifie (null = inchangé)
    description_proposee text,
    statut               varchar(15) NOT NULL DEFAULT 'SOUMISE' CHECK (statut IN ('SOUMISE','EN_ANALYSE','ACCEPTEE','REJETEE','REALISEE')),
    decideur_id          uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    decide_le            timestamptz,
    motif_decision       text,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid,
    CONSTRAINT ck_demande_changement_motif CHECK (statut <> 'REJETEE' OR motif_decision IS NOT NULL)
);
CREATE UNIQUE INDEX ux_demande_changement_numero ON exigences.demande_changement (projet_id, numero);
CREATE INDEX ix_demande_changement_exigence ON exigences.demande_changement (exigence_id);
CREATE INDEX ix_demande_changement_demandeur ON exigences.demande_changement (demandeur_id);
CREATE INDEX ix_demande_changement_decideur ON exigences.demande_changement (decideur_id);

-- =============================================================================
-- SCHÉMA conception — Écrans, champs et actions
-- =============================================================================

CREATE TABLE conception.ecran (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    numero               integer NOT NULL,           -- ECR-001
    nom                  varchar(150) NOT NULL,
    module_fonctionnel   varchar(100),
    description          text,                       -- rôle de l'écran
    profils_autorises    varchar(500),
    type_ecran           varchar(20) NOT NULL DEFAULT 'FORMULAIRE' CHECK (type_ecran IN ('LISTE','DETAIL','FORMULAIRE','TABLEAU_DE_BORD','AUTRE')),
    statut               varchar(15) NOT NULL DEFAULT 'BROUILLON' CHECK (statut IN ('BROUILLON','A_VALIDER','VALIDE')),
    entite_id            uuid REFERENCES modelisation.entite(id) ON DELETE SET NULL,   -- entité principale (lien écran ↔ MLD)
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_ecran_numero ON conception.ecran (projet_id, numero);
CREATE INDEX ix_ecran_entite ON conception.ecran (entite_id);

CREATE TABLE conception.champ_ecran (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    ecran_id             uuid NOT NULL REFERENCES conception.ecran(id) ON DELETE CASCADE,
    ordre                smallint NOT NULL DEFAULT 0,
    libelle              varchar(150) NOT NULL,
    nom_technique        varchar(100) NOT NULL,
    type_champ           varchar(15) NOT NULL DEFAULT 'TEXTE' CHECK (type_champ IN ('TEXTE','ZONE_TEXTE','NOMBRE','DATE','LISTE','CASE_A_COCHER','FICHIER')),
    est_obligatoire      boolean NOT NULL DEFAULT false,
    regle_validation     varchar(500),
    source               varchar(200),
    attribut_id          uuid REFERENCES modelisation.attribut(id) ON DELETE SET NULL,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_champ_ecran_nom ON conception.champ_ecran (ecran_id, nom_technique) WHERE NOT est_supprime;
CREATE INDEX ix_champ_ecran_attribut ON conception.champ_ecran (attribut_id);

CREATE TABLE conception.action_ecran (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    ecran_id             uuid NOT NULL REFERENCES conception.ecran(id) ON DELETE CASCADE,
    ordre                smallint NOT NULL DEFAULT 0,
    libelle              varchar(150) NOT NULL,
    type_action          varchar(15) NOT NULL CHECK (type_action IN ('CREER','MODIFIER','SUPPRIMER','VALIDER','EXPORTER','NAVIGUER','AUTRE')),
    endpoint_api         varchar(300),               -- lien écran ↔ endpoint API (ex. POST /api/projets)
    message              varchar(500),               -- confirmation ou retour affiché
    ecran_cible_id       uuid REFERENCES conception.ecran(id) ON DELETE SET NULL,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE INDEX ix_action_ecran_ecran ON conception.action_ecran (ecran_id, ordre);
CREATE INDEX ix_action_ecran_cible ON conception.action_ecran (ecran_cible_id);

-- ----- Traçabilité : exigence ↔ écran / ticket / entité du modèle / règle de gestion (une cible par lien) -----

CREATE TABLE exigences.lien_tracabilite (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    exigence_id          uuid NOT NULL REFERENCES exigences.exigence(id) ON DELETE CASCADE,
    ecran_id             uuid REFERENCES conception.ecran(id) ON DELETE CASCADE,
    ticket_id            uuid REFERENCES planif.ticket(id) ON DELETE CASCADE,
    entite_id            uuid REFERENCES modelisation.entite(id) ON DELETE CASCADE,
    regle_gestion_id     uuid REFERENCES exigences.regle_gestion(id) ON DELETE CASCADE,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid,
    CONSTRAINT ck_lien_tracabilite_cible CHECK (num_nonnulls(ecran_id, ticket_id, entite_id, regle_gestion_id) = 1)
);
CREATE UNIQUE INDEX ux_lien_tracabilite_ecran ON exigences.lien_tracabilite (exigence_id, ecran_id) WHERE NOT est_supprime;
CREATE UNIQUE INDEX ux_lien_tracabilite_ticket ON exigences.lien_tracabilite (exigence_id, ticket_id) WHERE NOT est_supprime;
CREATE UNIQUE INDEX ux_lien_tracabilite_entite ON exigences.lien_tracabilite (exigence_id, entite_id) WHERE NOT est_supprime;
CREATE UNIQUE INDEX ux_lien_tracabilite_regle ON exigences.lien_tracabilite (exigence_id, regle_gestion_id) WHERE NOT est_supprime;
CREATE INDEX ix_lien_tracabilite_ecran ON exigences.lien_tracabilite (ecran_id);
CREATE INDEX ix_lien_tracabilite_ticket ON exigences.lien_tracabilite (ticket_id);
CREATE INDEX ix_lien_tracabilite_entite ON exigences.lien_tracabilite (entite_id);
CREATE INDEX ix_lien_tracabilite_regle ON exigences.lien_tracabilite (regle_gestion_id);

-- =============================================================================
-- SCHÉMA qualite — Recette : plans, cas de test, campagnes, exécutions
-- =============================================================================

CREATE TABLE qualite.plan_test (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    numero               integer NOT NULL,           -- PT-001
    titre                varchar(200) NOT NULL,
    description          text,
    version_cible        varchar(100),
    statut               varchar(15) NOT NULL DEFAULT 'BROUILLON' CHECK (statut IN ('BROUILLON','VALIDE','ARCHIVE')),
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_plan_test_numero ON qualite.plan_test (projet_id, numero);

CREATE TABLE qualite.cas_test (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    plan_test_id         uuid NOT NULL REFERENCES qualite.plan_test(id) ON DELETE CASCADE,
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,   -- dénormalisé (numérotation, périmètre)
    numero               integer NOT NULL,           -- CT-001
    titre                varchar(250) NOT NULL,
    preconditions        text,
    etapes               text,                       -- une étape par ligne (exécution pas à pas)
    resultat_attendu     text,
    priorite             varchar(10) NOT NULL DEFAULT 'NORMALE' CHECK (priorite IN ('BASSE','NORMALE','HAUTE','CRITIQUE')),
    type_cas             varchar(10) NOT NULL DEFAULT 'MANUEL' CHECK (type_cas IN ('MANUEL','AUTOMATISE')),
    nom_automatise       varchar(300),               -- classname.name du rapport JUnit (import des pipelines)
    statut               varchar(10) NOT NULL DEFAULT 'ACTIF' CHECK (statut IN ('ACTIF','OBSOLETE')),
    exigence_id          uuid REFERENCES exigences.exigence(id) ON DELETE SET NULL,                -- couverture des exigences
    critere_acceptation_id uuid REFERENCES exigences.critere_acceptation(id) ON DELETE SET NULL,   -- cas généré depuis un critère
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid,
    CONSTRAINT ck_cas_test_automatise CHECK (type_cas <> 'AUTOMATISE' OR nom_automatise IS NOT NULL)
);
CREATE UNIQUE INDEX ux_cas_test_numero ON qualite.cas_test (projet_id, numero);
CREATE UNIQUE INDEX ux_cas_test_nom_automatise ON qualite.cas_test (plan_test_id, nom_automatise) WHERE NOT est_supprime AND nom_automatise IS NOT NULL;
CREATE INDEX ix_cas_test_plan ON qualite.cas_test (plan_test_id);
CREATE INDEX ix_cas_test_exigence ON qualite.cas_test (exigence_id);
CREATE INDEX ix_cas_test_critere ON qualite.cas_test (critere_acceptation_id);

CREATE TABLE qualite.campagne_test (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    plan_test_id         uuid NOT NULL REFERENCES qualite.plan_test(id) ON DELETE CASCADE,
    numero               integer NOT NULL,           -- CAM-001
    titre                varchar(200) NOT NULL,
    type_campagne        varchar(15) NOT NULL DEFAULT 'VABF' CHECK (type_campagne IN ('VABF','VSR','NON_REGRESSION','AUTRE')),
    version              varchar(100) NOT NULL,      -- version ou tag recetté
    environnement_id     uuid REFERENCES deploiement.environnement(id) ON DELETE SET NULL,
    statut               varchar(15) NOT NULL DEFAULT 'PLANIFIEE' CHECK (statut IN ('PLANIFIEE','EN_COURS','TERMINEE','VALIDEE')),
    debut_le             timestamptz,
    fin_le               timestamptz,
    reserves             text,                       -- réserves portées au PV de recette
    valide_par_id        uuid REFERENCES org.agent(id) ON DELETE SET NULL,   -- validation métier du PV
    valide_le            timestamptz,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid,
    CONSTRAINT ck_campagne_test_dates CHECK (fin_le IS NULL OR debut_le IS NULL OR fin_le >= debut_le),
    CONSTRAINT ck_campagne_test_validation CHECK (statut <> 'VALIDEE' OR valide_le IS NOT NULL)
);
CREATE UNIQUE INDEX ux_campagne_test_numero ON qualite.campagne_test (projet_id, numero);
CREATE INDEX ix_campagne_test_plan ON qualite.campagne_test (plan_test_id);
CREATE INDEX ix_campagne_test_environnement ON qualite.campagne_test (environnement_id);
CREATE INDEX ix_campagne_test_valide_par ON qualite.campagne_test (valide_par_id);

CREATE TABLE qualite.execution_test (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    campagne_id          uuid NOT NULL REFERENCES qualite.campagne_test(id) ON DELETE CASCADE,
    cas_test_id          uuid NOT NULL REFERENCES qualite.cas_test(id) ON DELETE CASCADE,
    statut               varchar(15) NOT NULL DEFAULT 'NON_EXECUTE' CHECK (statut IN ('NON_EXECUTE','PASSE','ECHEC','BLOQUE','NON_APPLICABLE')),
    source               varchar(15) NOT NULL DEFAULT 'MANUELLE' CHECK (source IN ('MANUELLE','AUTOMATIQUE')),
    executeur_id         uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    execute_le           timestamptz,
    duree_ms             integer CHECK (duree_ms >= 0),
    etape_en_echec       smallint CHECK (etape_en_echec > 0),   -- rang de l'étape du cas en échec (exécution pas à pas)
    commentaire          text,
    pipeline_id          varchar(30),                -- pipeline GitLab d'origine (résultats automatisés)
    ticket_id            uuid REFERENCES planif.ticket(id) ON DELETE SET NULL,   -- anomalie de recette créée depuis l'échec
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid,
    CONSTRAINT ck_execution_test_date CHECK (statut = 'NON_EXECUTE' OR execute_le IS NOT NULL)
);
CREATE INDEX ix_execution_test_campagne ON qualite.execution_test (campagne_id, cas_test_id);   -- plusieurs passages par cas (re-test)
CREATE INDEX ix_execution_test_cas ON qualite.execution_test (cas_test_id);
CREATE INDEX ix_execution_test_executeur ON qualite.execution_test (executeur_id);
CREATE INDEX ix_execution_test_ticket ON qualite.execution_test (ticket_id);

-- =============================================================================
-- SCHÉMA securite — Vulnérabilités, checklists de sécurité, menaces STRIDE
-- =============================================================================

CREATE TABLE securite.vulnerabilite (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    ticket_id            uuid NOT NULL REFERENCES planif.ticket(id) ON DELETE CASCADE,   -- détail 1:1 d'un ticket VULNERABILITE
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,   -- dénormalisé (dédoublonnage, périmètre)
    source               varchar(15) NOT NULL DEFAULT 'MANUELLE' CHECK (source IN ('MANUELLE','SAST','DAST','DEPENDANCES','CONTENEURS','SECRETS','PENTEST')),
    cvss_vecteur         varchar(200),               -- CVSS:3.1/AV:N/AC:L/...
    cvss_score           numeric(3,1) CHECK (cvss_score BETWEEN 0 AND 10),
    criticite            varchar(10) NOT NULL DEFAULT 'MOYENNE' CHECK (criticite IN ('AUCUNE','FAIBLE','MOYENNE','ELEVEE','CRITIQUE')),
    cwe                  varchar(20) CHECK (cwe ~ '^CWE-[0-9]+$'),
    cve                  varchar(30) CHECK (cve ~ '^CVE-[0-9]{4}-[0-9]{4,}$'),
    actif                varchar(250),               -- composant, image, dépendance ou URL concerné
    emplacement          varchar(500),               -- fichier:ligne, paquet@version, point d'entrée
    outil                varchar(100),               -- scanner d'origine
    empreinte            varchar(64),                -- empreinte stable du constat importé (dédoublonnage)
    detectee_le          timestamptz NOT NULL DEFAULT now(),
    echeance_correction  date,                       -- SLA de correction selon la criticité
    corrigee_le          timestamptz,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_vulnerabilite_ticket ON securite.vulnerabilite (ticket_id);
CREATE UNIQUE INDEX ux_vulnerabilite_empreinte ON securite.vulnerabilite (projet_id, empreinte) WHERE NOT est_supprime AND empreinte IS NOT NULL;
CREATE INDEX ix_vulnerabilite_projet ON securite.vulnerabilite (projet_id, criticite);

CREATE TABLE securite.checklist_securite (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    phase_id             uuid REFERENCES planif.phase(id) ON DELETE SET NULL,
    referentiel          varchar(15) NOT NULL CHECK (referentiel IN ('OWASP_TOP10','ASVS','NATIONAL','AUTRE')),
    titre                varchar(200) NOT NULL,
    statut               varchar(10) NOT NULL DEFAULT 'EN_COURS' CHECK (statut IN ('EN_COURS','TERMINEE')),
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE INDEX ix_checklist_securite_projet ON securite.checklist_securite (projet_id);
CREATE INDEX ix_checklist_securite_phase ON securite.checklist_securite (phase_id);

CREATE TABLE securite.point_controle (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    checklist_id         uuid NOT NULL REFERENCES securite.checklist_securite(id) ON DELETE CASCADE,
    ordre                smallint NOT NULL DEFAULT 0,
    code                 varchar(30) NOT NULL,       -- A01:2021, V2.1.1…
    libelle              varchar(500) NOT NULL,
    statut               varchar(15) NOT NULL DEFAULT 'A_VERIFIER' CHECK (statut IN ('A_VERIFIER','CONFORME','NON_CONFORME','NON_APPLICABLE')),
    commentaire          text,
    verifie_par_id       uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    verifie_le           timestamptz,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_point_controle_code ON securite.point_controle (checklist_id, code) WHERE NOT est_supprime;
CREATE INDEX ix_point_controle_checklist ON securite.point_controle (checklist_id, ordre);
CREATE INDEX ix_point_controle_verifie_par ON securite.point_controle (verifie_par_id);

CREATE TABLE securite.menace (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    numero               integer NOT NULL,           -- MEN-001
    titre                varchar(250) NOT NULL,
    description          text,
    categorie_stride     varchar(20) NOT NULL CHECK (categorie_stride IN ('USURPATION','ALTERATION','REPUDIATION','DIVULGATION','DENI_DE_SERVICE','ELEVATION_PRIVILEGES')),
    element_cible        varchar(250),               -- composant ou flux visé du diagramme
    diagramme_id         uuid REFERENCES modelisation.diagramme(id) ON DELETE SET NULL,   -- diagramme d'architecture analysé
    probabilite          smallint CHECK (probabilite BETWEEN 1 AND 5),   -- analyse de risques simplifiée
    impact               smallint CHECK (impact BETWEEN 1 AND 5),
    contre_mesure        text,
    statut               varchar(15) NOT NULL DEFAULT 'IDENTIFIEE' CHECK (statut IN ('IDENTIFIEE','ATTENUEE','ACCEPTEE','TRANSFEREE')),
    ticket_id            uuid REFERENCES planif.ticket(id) ON DELETE SET NULL,   -- action de traitement
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_menace_numero ON securite.menace (projet_id, numero);
CREATE INDEX ix_menace_diagramme ON securite.menace (diagramme_id);
CREATE INDEX ix_menace_ticket ON securite.menace (ticket_id);

-- =============================================================================
-- SCHÉMA wiki — Wiki de projet : pages Markdown en arborescence, versions
-- =============================================================================

CREATE TABLE wiki.page_wiki (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    parent_id            uuid REFERENCES wiki.page_wiki(id) ON DELETE RESTRICT,   -- arborescence ; NULL = racine
    titre                varchar(200) NOT NULL,
    contenu              text NOT NULL DEFAULT '',   -- Markdown de la version courante
    ordre                integer NOT NULL DEFAULT 0, -- rang parmi les pages sœurs
    numero_version       integer NOT NULL DEFAULT 1 CHECK (numero_version >= 1),   -- version courante (ligne de version_page_wiki)
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE INDEX ix_page_wiki_projet ON wiki.page_wiki (projet_id, parent_id, ordre);
CREATE INDEX ix_page_wiki_parent ON wiki.page_wiki (parent_id);

CREATE TABLE wiki.version_page_wiki (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    page_id              uuid NOT NULL REFERENCES wiki.page_wiki(id) ON DELETE CASCADE,
    numero               integer NOT NULL CHECK (numero >= 1),
    titre                varchar(200) NOT NULL,      -- état de la page à cette version
    contenu              text NOT NULL,
    commentaire          varchar(300),               -- message de modification, « Restauration de la version N »
    auteur_id            uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_version_page_wiki_numero ON wiki.version_page_wiki (page_id, numero);
CREATE INDEX ix_version_page_wiki_auteur ON wiki.version_page_wiki (auteur_id);

-- =============================================================================
-- Mode Scrum (P16-T03) — sprints d'une phase (mode hybride), capacité, planning poker, rétrospective
-- =============================================================================

CREATE TABLE planif.sprint (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    phase_id             uuid NOT NULL REFERENCES planif.phase(id) ON DELETE RESTRICT,   -- le sprint vit dans une phase
    numero               integer NOT NULL CHECK (numero >= 1),                           -- numérotation par projet, attribuée par le service
    nom                  varchar(150) NOT NULL,
    objectif             text,
    date_debut           date NOT NULL,
    date_fin             date NOT NULL,
    statut               varchar(15) NOT NULL DEFAULT 'PLANIFIE' CHECK (statut IN ('PLANIFIE','EN_COURS','TERMINE')),
    points_engages       numeric(8,1),    -- figés à la clôture (vélocité)
    points_termines      numeric(8,1),
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid,
    CONSTRAINT ck_sprint_dates CHECK (date_fin >= date_debut),
    CONSTRAINT ck_sprint_cloture CHECK (statut <> 'TERMINE' OR (points_engages IS NOT NULL AND points_termines IS NOT NULL))
);
CREATE UNIQUE INDEX ux_sprint_numero ON planif.sprint (projet_id, numero) WHERE NOT est_supprime;
CREATE INDEX ix_sprint_phase ON planif.sprint (phase_id);

CREATE TABLE planif.sprint_membre (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    sprint_id            uuid NOT NULL REFERENCES planif.sprint(id) ON DELETE CASCADE,
    agent_id             uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    disponibilite_jh     numeric(5,2) NOT NULL CHECK (disponibilite_jh >= 0),   -- jours-homme disponibles sur le sprint ; capacité = somme
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_sprint_membre ON planif.sprint_membre (sprint_id, agent_id) WHERE NOT est_supprime;
CREATE INDEX ix_sprint_membre_agent ON planif.sprint_membre (agent_id);

CREATE TABLE planif.sprint_ticket (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    sprint_id            uuid NOT NULL REFERENCES planif.sprint(id) ON DELETE CASCADE,
    ticket_id            uuid NOT NULL REFERENCES planif.ticket(id) ON DELETE CASCADE,
    points               numeric(5,1) CHECK (points >= 0),   -- estimation retenue (planning poker) ; NULL = non estimé
    poker_revele         boolean NOT NULL DEFAULT false,     -- votes visibles de tous
    ajoute_le            date NOT NULL,                      -- date d'entrée dans le sprint (périmètre du burndown)
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_sprint_ticket ON planif.sprint_ticket (sprint_id, ticket_id) WHERE NOT est_supprime;
CREATE INDEX ix_sprint_ticket_ticket ON planif.sprint_ticket (ticket_id);

CREATE TABLE planif.vote_poker (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    sprint_ticket_id     uuid NOT NULL REFERENCES planif.sprint_ticket(id) ON DELETE CASCADE,
    agent_id             uuid NOT NULL REFERENCES org.agent(id) ON DELETE RESTRICT,
    valeur               numeric(5,1) NOT NULL CHECK (valeur >= 0),
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_vote_poker ON planif.vote_poker (sprint_ticket_id, agent_id) WHERE NOT est_supprime;
CREATE INDEX ix_vote_poker_agent ON planif.vote_poker (agent_id);

CREATE TABLE planif.point_retrospective (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    sprint_id            uuid NOT NULL REFERENCES planif.sprint(id) ON DELETE CASCADE,
    type_point           varchar(15) NOT NULL CHECK (type_point IN ('BIEN','A_AMELIORER','ACTION')),
    texte                varchar(500) NOT NULL,
    auteur_id            uuid REFERENCES org.agent(id) ON DELETE SET NULL,
    ticket_id            uuid REFERENCES planif.ticket(id) ON DELETE SET NULL,   -- ticket créé pour une ACTION
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE INDEX ix_point_retrospective_sprint ON planif.point_retrospective (sprint_id);
CREATE INDEX ix_point_retrospective_auteur ON planif.point_retrospective (auteur_id);
CREATE INDEX ix_point_retrospective_ticket ON planif.point_retrospective (ticket_id);

-- =============================================================================
-- Moteur d'automatisation (P16-T04) — règles « Quand / Si / Alors » d'un projet sur ses tickets
-- Jeu fermé : déclencheurs, conditions (colonnes si_*, combinées par ET) et actions sont des valeurs contrôlées, jamais une expression exécutée.
-- =============================================================================

CREATE TABLE planif.regle_automatisation (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,   -- une règle n'agit que dans son projet
    nom                  varchar(150) NOT NULL,
    est_active           boolean NOT NULL DEFAULT true,
    declencheur          varchar(25) NOT NULL CHECK (declencheur IN ('TICKET_CREE','TICKET_STATUT_MODIFIE','TICKET_INACTIF')),
    si_statut_id         uuid REFERENCES planif.statut_workflow(id) ON DELETE RESTRICT,   -- le ticket est dans ce statut
    si_priorite          varchar(20) CHECK (si_priorite IN ('BASSE','NORMALE','HAUTE','CRITIQUE')),
    si_type_ticket_id    uuid REFERENCES planif.type_ticket(id) ON DELETE RESTRICT,
    si_bloquant          boolean,                                                         -- ticket marqué bloquant et non terminé
    si_jours_inactif     smallint CHECK (si_jours_inactif BETWEEN 1 AND 365),             -- TICKET_INACTIF : plus de N jours dans son statut
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid,
    CONSTRAINT ck_regle_automatisation_inactif CHECK ((declencheur = 'TICKET_INACTIF') = (si_jours_inactif IS NOT NULL))
);
CREATE INDEX ix_regle_automatisation_projet ON planif.regle_automatisation (projet_id) WHERE NOT est_supprime;
CREATE INDEX ix_regle_automatisation_statut ON planif.regle_automatisation (si_statut_id);
CREATE INDEX ix_regle_automatisation_type ON planif.regle_automatisation (si_type_ticket_id);

CREATE TABLE planif.action_automatisation (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    regle_id             uuid NOT NULL REFERENCES planif.regle_automatisation(id) ON DELETE CASCADE,
    ordre                smallint NOT NULL CHECK (ordre >= 1),
    type_action          varchar(15) NOT NULL CHECK (type_action IN ('ASSIGNER','NOTIFIER','CHANGER_STATUT','ESCALADER')),
    agent_id             uuid REFERENCES org.agent(id) ON DELETE RESTRICT,                -- ASSIGNER : membre de l'équipe
    statut_id            uuid REFERENCES planif.statut_workflow(id) ON DELETE RESTRICT,   -- CHANGER_STATUT
    destinataire         varchar(15) CHECK (destinataire IN ('CHEF_PROJET','ASSIGNE','RAPPORTEUR')),   -- NOTIFIER
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid,
    CONSTRAINT ck_action_automatisation_parametres CHECK (
        (type_action = 'ASSIGNER') = (agent_id IS NOT NULL) AND
        (type_action = 'CHANGER_STATUT') = (statut_id IS NOT NULL) AND
        (type_action = 'NOTIFIER') = (destinataire IS NOT NULL))
);
CREATE UNIQUE INDEX ux_action_automatisation_ordre ON planif.action_automatisation (regle_id, ordre) WHERE NOT est_supprime;
CREATE INDEX ix_action_automatisation_agent ON planif.action_automatisation (agent_id);
CREATE INDEX ix_action_automatisation_statut ON planif.action_automatisation (statut_id);

-- Journal d'exécution : une ligne par règle appliquée (SUCCES), refusée à l'exécution (ECHEC) ou arrêtée par la limite de chaînage (BOUCLE).
CREATE TABLE planif.execution_automatisation (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    regle_id             uuid NOT NULL REFERENCES planif.regle_automatisation(id) ON DELETE CASCADE,
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,
    ticket_id            uuid NOT NULL REFERENCES planif.ticket(id) ON DELETE CASCADE,
    date_execution       timestamptz NOT NULL,
    profondeur           smallint NOT NULL CHECK (profondeur >= 0),                       -- rang dans la chaîne de règles déclenchées en cascade
    resultat             varchar(10) NOT NULL CHECK (resultat IN ('SUCCES','ECHEC','BOUCLE')),
    detail               varchar(1000),
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE INDEX ix_execution_automatisation_regle ON planif.execution_automatisation (regle_id, ticket_id);
CREATE INDEX ix_execution_automatisation_projet ON planif.execution_automatisation (projet_id, date_execution);
CREATE INDEX ix_execution_automatisation_ticket ON planif.execution_automatisation (ticket_id);

-- =============================================================================
-- API publique (P16-T05) — jetons d'accès personnels et webhooks sortants
-- Le jeton n'est jamais stocké en clair (empreinte SHA-256, valeur affichée une seule fois) et ne donne jamais plus que les droits de son propriétaire.
-- =============================================================================

CREATE TABLE commun.jeton_acces (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    agent_id             uuid NOT NULL REFERENCES org.agent(id) ON DELETE CASCADE,
    nom                  varchar(100) NOT NULL,
    prefixe              varchar(12) NOT NULL,                                          -- début de la valeur (non secret), pour reconnaître le jeton
    empreinte            varchar(64) NOT NULL,                                          -- SHA-256 hexadécimal de la valeur
    portee               varchar(10) NOT NULL CHECK (portee IN ('LECTURE','ECRITURE')),
    expire_le            timestamptz NOT NULL,                                          -- un jeton expire toujours
    revoque_le           timestamptz,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_jeton_acces_empreinte ON commun.jeton_acces (empreinte);
CREATE INDEX ix_jeton_acces_agent ON commun.jeton_acces (agent_id) WHERE NOT est_supprime;

CREATE TABLE commun.webhook_sortant (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    projet_id            uuid NOT NULL REFERENCES projet.projet(id) ON DELETE CASCADE,  -- ne diffuse que les événements de son projet
    nom                  varchar(100) NOT NULL,
    url                  varchar(500) NOT NULL,
    secret               varchar(80) NOT NULL,                                          -- clé HMAC-SHA256 de la signature ; jamais renvoyée après la création
    evenements           text[] NOT NULL,
    est_actif            boolean NOT NULL DEFAULT true,
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid,
    CONSTRAINT ck_webhook_sortant_evenements CHECK (cardinality(evenements) >= 1
        AND evenements <@ ARRAY['TICKET_CREE','TICKET_STATUT_MODIFIE','PHASE_VALIDEE','PHASE_REJETEE']::text[])
);
CREATE INDEX ix_webhook_sortant_projet ON commun.webhook_sortant (projet_id) WHERE NOT est_supprime;

-- =============================================================================
-- Vues enregistrées (P17-T02) — filtres personnels ou partagés
-- On stocke la requête (langage fermé), jamais de résultat : chaque lecteur la rejoue dans son propre périmètre.
-- =============================================================================

CREATE TABLE commun.vue_enregistree (
    id                   uuid PRIMARY KEY DEFAULT uuidv7(),
    agent_id             uuid NOT NULL REFERENCES org.agent(id) ON DELETE CASCADE,        -- propriétaire : seul à modifier ou supprimer
    nom                  varchar(100) NOT NULL,
    cible                varchar(10) NOT NULL CHECK (cible IN ('PROJET','TACHE','TICKET')),
    requete              varchar(500) NOT NULL,
    partage_entite_id    uuid REFERENCES org.entite_organisationnelle(id) ON DELETE SET NULL,  -- lisible par les agents de cette entité et de ses sous-entités ; NULL = personnelle
    cree_le              timestamptz NOT NULL DEFAULT now(),
    cree_par             uuid,
    modifie_le           timestamptz,
    modifie_par          uuid,
    est_supprime         boolean NOT NULL DEFAULT false,
    supprime_le          timestamptz,
    supprime_par         uuid
);
CREATE UNIQUE INDEX ux_vue_enregistree_nom ON commun.vue_enregistree (agent_id, cible, nom) WHERE NOT est_supprime;
CREATE INDEX ix_vue_enregistree_partage ON commun.vue_enregistree (partage_entite_id) WHERE NOT est_supprime AND partage_entite_id IS NOT NULL;
