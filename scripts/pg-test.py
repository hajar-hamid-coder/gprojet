#!/usr/bin/env python3
"""Instance PostgreSQL 18 jetable pour les tests (aucun mot de passe, aucune donnée réelle).

  python scripts/pg-test.py demarrer [--vide | --demo]
                                                initdb + start sur le port 55432, base gp_test
                                                (schéma + données de référence sauf --vide ;
                                                --demo ajoute database/04-donnees-demo.sql ;
                                                --vide et --demo sont incompatibles)
  python scripts/pg-test.py sql "SELECT 1"      exécute une requête sur gp_test
  python scripts/pg-test.py fichier chemin.sql  exécute un fichier SQL sur gp_test
  python scripts/pg-test.py arreter [--force]   stoppe et supprime l'instance (laissée en marche si une
                                                autre suite de tests l'utilise, sauf --force)
  python scripts/pg-test.py suites              dit si une suite de tests tourne (fiable sous Git Bash)
  python scripts/pg-test.py chaine              affiche la chaîne de connexion Npgsql

Binaires : variable PG_BIN, sinon C:\\Program Files\\PostgreSQL\\18\\bin, sinon le PATH.
"""
import os
import shutil
import subprocess
import sys
from pathlib import Path

RACINE = Path(__file__).resolve().parent.parent
DONNEES = RACINE / ".pgtest" / "data"
JOURNAL = RACINE / ".pgtest" / "pg.log"
PORT = os.environ.get("PG_TEST_PORT", "55432")
BASE = "gp_test"
CHAINE = f"Host=localhost;Port={PORT};Database={BASE};Username=postgres"


def binaire(nom: str) -> str:
    candidats = [os.environ.get("PG_BIN", ""), r"C:\Program Files\PostgreSQL\18\bin"]
    for dossier in candidats:
        for ext in ("", ".exe"):
            p = Path(dossier) / f"{nom}{ext}"
            if dossier and p.exists():
                return str(p)
    trouve = shutil.which(nom)
    if not trouve:
        sys.exit(f"ERREUR : {nom} introuvable (définis PG_BIN).")
    return trouve


def lancer(*args: str, verifier: bool = True) -> subprocess.CompletedProcess:
    return subprocess.run(args, check=verifier, capture_output=True, text=True, encoding="utf-8", errors="replace")


def psql(*args: str) -> subprocess.CompletedProcess:
    return lancer(binaire("psql"), "-p", PORT, "-U", "postgres", "-d", BASE, "-v", "ON_ERROR_STOP=1", *args)


def en_marche() -> bool:
    return DONNEES.exists() and lancer(binaire("pg_ctl"), "-D", str(DONNEES), "status", verifier=False).returncode == 0


def demarrer(vide: bool, demo: bool = False) -> None:
    if vide and demo:
        sys.exit("ERREUR : --vide et --demo sont incompatibles.")
    if en_marche():
        print(f"Déjà démarrée (options ignorées : arrêter d'abord pour recréer). {CHAINE}")
        return
    if DONNEES.exists():
        shutil.rmtree(DONNEES)
    DONNEES.parent.mkdir(parents=True, exist_ok=True)
    lancer(binaire("initdb"), "-D", str(DONNEES), "-U", "postgres", "-A", "trust", "-E", "UTF8", "--locale=C")
    # Pas de capture ici : le processus postgres hériterait des tubes et bloquerait l'attente (Windows).
    subprocess.run([binaire("pg_ctl"), "-D", str(DONNEES), "-o", f"-p {PORT}", "-l", str(JOURNAL), "-w", "start"],
                   check=True, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    lancer(binaire("psql"), "-p", PORT, "-U", "postgres", "-d", "postgres", "-c", f"CREATE DATABASE {BASE};")
    if not vide:
        for f in ("01-schema.sql", "02-donnees-reference.sql"):
            psql("-q", "-f", str(RACINE / "database" / f))
        if demo:
            psql("-q", "-f", str(RACINE / "database" / "04-donnees-demo.sql"))
    mode = "vide" if vide else "schéma + référence" + (" + démo" if demo else "")
    print(f"Instance de test prête ({mode}). {CHAINE}")


def autres_suites_de_tests() -> list[int]:
    """PID des testhost en cours, hormis celui qui appelle ce script (la fixture lance python depuis son testhost)."""
    try:
        if os.name == "nt":
            sortie = lancer("tasklist", "/FI", "IMAGENAME eq testhost.exe", "/FO", "CSV", "/NH", verifier=False).stdout
            pids = [int(l.split('","')[1]) for l in sortie.splitlines() if l.startswith('"testhost')]
        else:
            pids = [int(p) for p in lancer("pgrep", "-f", "testhost", verifier=False).stdout.split()]
    except (OSError, ValueError, IndexError):
        return []
    return [p for p in pids if p != os.getppid()]


def arreter(force: bool = False) -> None:
    # Deux suites de tests partagent cette instance : la première qui finit ne doit pas la supprimer sous l'autre.
    if not force and (autres := autres_suites_de_tests()):
        print(f"Instance laissée en marche : une autre suite de tests l'utilise (testhost {', '.join(map(str, autres))}). "
              "Elle sera arrêtée par la dernière suite, ou avec : python scripts/pg-test.py arreter --force")
        return
    if en_marche():
        lancer(binaire("pg_ctl"), "-D", str(DONNEES), "-m", "fast", "-w", "stop")
    shutil.rmtree(DONNEES.parent, ignore_errors=True)
    print("Instance de test arrêtée et supprimée.")


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    if len(sys.argv) < 2:
        print(__doc__)
        return 1
    cmd, reste = sys.argv[1], sys.argv[2:]
    try:
        if cmd == "demarrer":
            demarrer("--vide" in reste, "--demo" in reste)
        elif cmd == "arreter":
            arreter("--force" in reste)
        elif cmd == "suites":
            pids = autres_suites_de_tests()
            print(f"SUITE EN COURS : testhost {', '.join(map(str, pids))}. N'en lance pas une seconde." if pids
                  else "AUCUNE suite de tests en cours.")
        elif cmd == "chaine":
            print(CHAINE)
        elif cmd == "sql":
            print(psql("-c", " ".join(reste)).stdout)
        elif cmd == "fichier":
            print(psql("-f", reste[0]).stdout)
        else:
            print(__doc__)
            return 1
    except subprocess.CalledProcessError as e:
        print(f"ERREUR ({' '.join(e.cmd[:1])}) :\n{e.stdout}\n{e.stderr}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
