"""Planilla Excel para que el cliente resuelva las fotos que el script no pudo emparejar solo.

export: lee salida/matches.csv y los competidores de la API y genera salida/revision-cliente.xlsx,
        con una fila por carpeta ambiguous/unmatched: foto, hasta 3 candidatos y una columna
        "Respuesta" (1, 2, 3 o Ninguno).
import: lee la planilla devuelta y actualiza matches.csv (respuesta 1-3 -> matched con ese
        competidor; Ninguno -> unmatched; vacío -> sin cambios). Guarda copia matches.antes.csv.

El token de administrador se lee de ALAS_ADMIN_TOKEN; la planilla no lleva email ni teléfono.
"""

from __future__ import annotations

import argparse
import csv
import difflib
import io
import os
import shutil
from pathlib import Path

import import_competitor_photos as icp

MAX_CANDIDATES = 3
FUZZY_MIN = 0.75
PENDING = {"ambiguous", "unmatched"}
FIELDS = ["folder", "competitor_id", "competitor_name", "country", "status", "chosen_file"]
NONE_ANSWER = "Ninguno"


def _folder_target(folder: str) -> tuple[str, str | None]:
    parsed = icp.parse_folder_name(folder) or (folder, None)
    return icp.normalize(parsed[0]), parsed[1]


def _score(target: str, competitor: dict) -> float:
    full = icp._full_name(competitor)
    tokens = set(target.split())
    if tokens and tokens <= set(full.split()):
        return 1.0
    return difflib.SequenceMatcher(None, target, full).ratio()


def candidates(row: dict, competitors: list[dict]) -> list[dict]:
    """Propuesto del CSV primero; luego homónimos exactos; si no hay, nombres parecidos.
    Desempata por país de la carpeta y por parecido; máximo MAX_CANDIDATES."""
    target, ioc = _folder_target(row["folder"])
    by_id = {c["id"]: c for c in competitors}
    chosen: list[dict] = []
    if row.get("competitor_id") in by_id:
        chosen.append(by_id[row["competitor_id"]])

    exact = [c for c in competitors if icp._full_name(c) == target]
    pool = exact or [c for c in competitors if _score(target, c) >= FUZZY_MIN]
    pool.sort(key=lambda c: (not icp._same_country(c, ioc), -_score(target, c)))
    for competitor in pool:
        if len(chosen) >= MAX_CANDIDATES:
            break
        if competitor not in chosen:
            chosen.append(competitor)
    return chosen


def describe(competitor: dict) -> str:
    parts = [f"{competitor.get('nombre', '')} {competitor.get('apellido', '')}".strip(),
             competitor.get("pais", ""), competitor.get("club", "")]
    born = (competitor.get("fechaNacimiento") or "")[:4]
    if born.isdigit() and int(born) > 1900:
        parts.append(f"nac. {born}")
    if competitor.get("surfScoresCode"):
        parts.append(f"SurfScores {competitor['surfScoresCode']}")
    return " · ".join(p for p in parts if p)


def apply_answers(rows: list[dict], answers: dict[str, tuple[str, list[str]]],
                  competitors_by_id: dict[str, dict]) -> list[dict]:
    for row in rows:
        answer, ids = answers.get(row["folder"], ("", []))
        answer = (answer or "").strip()
        if answer.lower() == NONE_ANSWER.lower():
            row.update(competitor_id="", competitor_name="", country="", status="unmatched")
        elif answer.isdigit() and 1 <= int(answer) <= len(ids) and ids[int(answer) - 1] in competitors_by_id:
            competitor = competitors_by_id[ids[int(answer) - 1]]
            row.update(competitor_id=competitor["id"],
                       competitor_name=f"{competitor['nombre']} {competitor['apellido']}",
                       country=competitor.get("pais", ""), status="matched")
    return rows


def _read_rows(out: Path) -> list[dict]:
    with open(out / "matches.csv", encoding="utf-8", newline="") as handle:
        return list(csv.DictReader(handle))


def _png_thumb(path: Path, side: int = 110) -> io.BytesIO:
    from PIL import Image

    image = Image.open(path).convert("RGB")
    image.thumbnail((side, side))
    buffer = io.BytesIO()
    image.save(buffer, "PNG")
    buffer.seek(0)
    return buffer


def export(out: Path, competitors: list[dict]) -> int:
    from openpyxl import Workbook
    from openpyxl.drawing.image import Image as XlImage
    from openpyxl.styles import Alignment, Font, PatternFill
    from openpyxl.worksheet.datavalidation import DataValidation

    pending = [r for r in _read_rows(out) if r["status"] in PENDING]
    book = Workbook()
    sheet = book.active
    sheet.title = "Revisión"
    ids_sheet = book.create_sheet("ids")
    ids_sheet.sheet_state = "hidden"

    sheet.append(["Foto", "Carpeta en Drive", "Opción 1", "Opción 2", "Opción 3",
                  "Respuesta (1, 2, 3 o Ninguno)", "Comentario"])
    for cell in sheet[1]:
        cell.font = Font(bold=True, color="FFFFFF")
        cell.fill = PatternFill("solid", fgColor="0B3B5C")
        cell.alignment = Alignment(wrap_text=True, vertical="center")
    for column, width in zip("ABCDEFG", (16, 26, 34, 34, 34, 16, 30)):
        sheet.column_dimensions[column].width = width

    answer = DataValidation(type="list", formula1=f'"1,2,3,{NONE_ANSWER}"', allow_blank=True)
    sheet.add_data_validation(answer)
    wrap = Alignment(wrap_text=True, vertical="center")
    for index, row in enumerate(pending, start=2):
        options = candidates(row, competitors)
        texts = [f"{n}) {describe(c)}" for n, c in enumerate(options, start=1)]
        texts += ["—"] * (MAX_CANDIDATES - len(texts))
        if not options:
            texts[0] = "No hay nadie parecido en la plataforma"
        sheet.append(["", row["folder"], *texts, "", ""])
        ids_sheet.append([row["folder"], *[c["id"] for c in options]])
        sheet.row_dimensions[index].height = 86
        for cell in sheet[index]:
            cell.alignment = wrap
        answer.add(f"F{index}")
        photo = out / row["chosen_file"]
        if photo.exists():
            image = XlImage(_png_thumb(photo))
            sheet.add_image(image, f"A{index}")
    sheet.freeze_panes = "C2"
    book.save(out / "revision-cliente.xlsx")
    return len(pending)


def import_answers(out: Path, competitors: list[dict]) -> int:
    from openpyxl import load_workbook

    book = load_workbook(out / "revision-cliente.xlsx")
    ids = {r[0]: [v for v in r[1:] if v] for r in book["ids"].iter_rows(values_only=True) if r and r[0]}
    answers = {}
    for folder, response in ((r[1], r[5]) for r in book["Revisión"].iter_rows(min_row=2, values_only=True)):
        if folder:
            answers[folder] = (str(response if response is not None else "").strip().removesuffix(".0"), ids.get(folder, []))

    rows = _read_rows(out)
    before = {r["folder"]: r["status"] for r in rows}
    shutil.copyfile(out / "matches.csv", out / "matches.antes.csv")
    apply_answers(rows, answers, {c["id"]: c for c in competitors})
    with open(out / "matches.csv", "w", newline="", encoding="utf-8") as handle:
        writer = csv.DictWriter(handle, fieldnames=FIELDS, extrasaction="ignore")
        writer.writeheader()
        writer.writerows(rows)
    return sum(1 for r in rows if r["status"] != before[r["folder"]])


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("action", choices=["export", "import"])
    parser.add_argument("--out", type=Path, default=Path("salida"))
    parser.add_argument("--api", required=True, help="Base de la API, p. ej. https://stage.example/api/v1")
    parser.add_argument("--token-env", default="ALAS_ADMIN_TOKEN")
    args = parser.parse_args()
    token = os.environ.get(args.token_env, "").strip()
    if not token:
        parser.error(f"Define la variable de entorno {args.token_env} con un token de administrador.")
    competitors = icp._list_competitors(args.api.rstrip("/"), token)
    if args.action == "export":
        print(f"Filas para el cliente: {export(args.out, competitors)} -> {args.out / 'revision-cliente.xlsx'}")
    else:
        print(f"Filas actualizadas: {import_answers(args.out, competitors)} (copia previa en matches.antes.csv)")


if __name__ == "__main__":
    main()
