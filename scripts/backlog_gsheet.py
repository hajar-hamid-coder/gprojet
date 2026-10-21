#!/usr/bin/env python3
"""Synchronisation du backlog vers Google Sheets (temps réel), via un compte de service.

Mêmes feuilles que backlog/BACKLOG.xlsx (« Ordre d'exécution », P0 … P19, « Hypothèses », « Légende ») :
le classeur Excel est construit en mémoire puis ses valeurs sont envoyées en 2 appels d'API.

Configuration (jamais versionnée) — variables d'environnement, ou bloc "env" de .claude/settings.local.json :
  GP_GSHEET_CLE  chemin du fichier JSON de la clé du compte de service (hors du dépôt)
  GP_GSHEET_ID   identifiant du Google Sheet (partagé en Éditeur avec l'e-mail du compte de service)

Sans configuration : ne fait rien. En cas d'erreur réseau : avertissement, la transition n'est jamais annulée.
Manuel : python scripts/backlog_gsheet.py
"""
from __future__ import annotations

import json
import os
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import backlog as bl  # noqa: E402

PORTEES = ["https://www.googleapis.com/auth/spreadsheets"]


def configuration() -> tuple[str, str] | None:
    cle, ident = os.environ.get("GP_GSHEET_CLE"), os.environ.get("GP_GSHEET_ID")
    if not (cle and ident):
        local = bl.RACINE / ".claude" / "settings.local.json"
        if local.exists():
            env = json.loads(local.read_text(encoding="utf-8")).get("env", {})
            cle, ident = cle or env.get("GP_GSHEET_CLE"), ident or env.get("GP_GSHEET_ID")
    if not (cle and ident):
        return None
    if Path(cle).resolve().is_relative_to(bl.RACINE.resolve()):
        raise RuntimeError("la clé du compte de service doit être HORS du dépôt (le dépôt GitHub est public).")
    return cle, ident


def valeurs(ws) -> list[list]:
    """Valeurs d'une feuille openpyxl en tableau 2D (cellules vides → chaîne vide, pourcentages lisibles)."""
    lignes = []
    for ligne in ws.iter_rows():
        rang = []
        for c in ligne:
            v = c.value
            if isinstance(v, float) and c.number_format == "0%":
                v = f"{round(v * 100)} %"
            rang.append("" if v is None else v)
        lignes.append(rang)
    while lignes and not any(lignes[-1]):
        lignes.pop()
    return lignes


def synchroniser() -> str:
    conf = configuration()
    if conf is None:
        return "Google Sheets non configuré (GP_GSHEET_CLE / GP_GSHEET_ID) : rien à faire."
    import gspread  # import tardif : le backlog fonctionne sans cette dépendance
    import backlog_excel

    cle, ident = conf
    classeur = gspread.service_account(filename=cle, scopes=PORTEES).open_by_key(ident)
    wb = backlog_excel.construire()
    existantes = {f.title: f for f in classeur.worksheets()}
    for nom in wb.sheetnames:
        if nom not in existantes:
            existantes[nom] = classeur.add_worksheet(title=nom, rows=300, cols=12)
    plages = [f"'{nom}'!A1:Z1000" for nom in wb.sheetnames]
    classeur.values_batch_clear(body={"ranges": plages})
    classeur.values_batch_update(body={
        "valueInputOption": "RAW",
        "data": [{"range": f"'{nom}'!A1", "values": valeurs(wb[nom])} for nom in wb.sheetnames],
    })
    return f"Google Sheet synchronisé ({len(wb.sheetnames)} feuilles)."


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    try:
        print(synchroniser())
    except Exception as e:  # noqa: BLE001 — la synchro ne doit jamais bloquer le backlog
        print(f"AVERTISSEMENT : synchronisation Google Sheets impossible : {type(e).__name__}: {e}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
