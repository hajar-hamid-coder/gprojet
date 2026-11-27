# Suite de tests : durée et lancement (P16-T07)

## Lancer la suite complète sans dépendre de la session

```
python scripts/tests-complets.py --detache    # processus autonome, rend la main tout de suite, survit à la fermeture du terminal
python scripts/tests-complets.py --etat       # progression
python scripts/tests-complets.py --attendre   # attend la fin (sondage 30 s, aucun jeton) ; sortie 0 = SUCCES, 1 = échec, 2 = aucune suite
```

`--detache` relance le script dans un processus détaché (Windows : `DETACHED_PROCESS` + nouveau groupe, avec sortie du job de la session
si elle l'autorise ; Linux : `start_new_session`). Sa sortie va dans `.claude/resultats-tests/detache-<horodatage>.log`. Un refus (suite déjà en
cours) est affiché immédiatement. Les autres options (`--force`, `--exclure`, `--avec-e2e`, `--phase`) sont transmises.

## Mesure de base (25/11/2026, `python scripts/analyser-trx.py`)

1065 tests backend, **64 min** : 679 unitaires = 0,4 min ; 386 intégration = 60 min.

| Classe | Tests | Avant |
|---|---|---|
| `AntiFuiteProjetsTests` | 14 | 10 min |
| `ModelisationApiTests` | 22 | 9 min |
| `RapportsPlanifiesTests` | 3 | 135 s |
| 347 autres tests d'intégration | 347 | médiane 3,2 s (démarrage d'un hôte par test) |

## Leviers appliqués

1. **Une application partagée** : `PgTestFixture.FabriqueStandard()` (Development + base de test) est créée une fois par exécution et partagée par
   toutes les classes dont la configuration est standard (32 classes + `AntiFuiteProjetsTests` + `ValidationPhaseApiTests`). Les classes qui
   modifient la configuration (horloge factice, dossier, réglage, capteur d'événements, compteur) gardent leur propre fabrique.
   L'isolation des données reste le suffixe aléatoire de chaque test.
2. **Journalisation allégée** : `JournalisationAllegee` (`Serilog__MinimumLevel__Default=Warning`) : au niveau Information chaque commande SQL EF
   partait sur la console de la suite (plusieurs Mo de JSON par classe).
3. **Pooling Npgsql actif sur les bases de test** (`PgTestFixture.ChainePour`) : la chaîne d'administration désactivait le pooling et les bases de test en
   héritaient, donc chaque commande EF ouvrait une connexion PostgreSQL neuve (30 à 100 ms sous Windows). Mesure sur une requête HTTP de
   `ModelisationApiTests` : 250 à 900 ms avant, nettement moins après. C'est le levier principal, devant le partage de l'application.
4. **`RapportsPlanifiesTests`** : base jetable vide dédiée (`PgTestFixture.ChaineIsoleeAsync()`) : le job envoie un courriel par chef de TOUTE la base,
   donc sa durée croissait avec le volume laissé par les autres classes.
5. **`AntiFuiteProjetsTests`** : application partagée (le balayage et ses 14 tests sont conservés tels quels).

## Après (mesures du 27/11/2026, classes isolées, `dotnet test` lot par lot)

| Classe / lot | Tests | Avant | Après |
|---|---|---|---|
| `AntiFuiteProjetsTests` | 14 | 10 min | quelques secondes (14 tests ≈ 6 s) |
| `ModelisationApiTests` | 22 | 9 min | ≈ 1,5 min (dont 2 tests de 33 et 38 s : rétro-ingénierie du schéma et import du modèle de la plateforme) |
| `RapportsPlanifiesTests` | 3 | 135 s | ≈ 8 s |
| Lot des 3 classes lourdes | 39 | 26 min | 2,05 min |
| 16 classes d'intégration converties (lot A) | 86 | n/a | 51 s |
| 16 classes d'intégration converties (lot B) | 82 | n/a | 49 s |
| 31 classes non converties (fabrique propre) | 182 | n/a | 1,5 min |
| Architecture + génération/dogfooding | 36 | n/a | 1,6 min |

Tous les tests mesurés passent (aucun test supprimé ni modifié dans son assertion). La mesure de référence reste la suite complète :
`python scripts/tests-complets.py --detache` puis `python scripts/analyser-trx.py` (objectif ≤ 35 min).

## Points d'attention

- Une application partagée garde l'état de ses singletons (caches, horloge) entre tests : les classes qui injectent un double (horloge, capteur,
  compteur, dossier) restent sur leur propre fabrique. Toute nouvelle classe qui ne change pas la configuration utilise `pg.FabriqueStandard()`
  et ne la dispose pas.
- Les tests qui parcourent toute la base (`RapportsPlanifiesTests`) doivent utiliser `pg.ChaineIsoleeAsync()`.
