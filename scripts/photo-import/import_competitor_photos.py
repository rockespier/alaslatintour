"""Importa las fotos de perfil de los competidores desde la exportación de Drive.

Paso 1 (sin --apply): recorta cada foto a 400x400 centrada en la cara, empareja la carpeta
con un competidor de la plataforma y deja para revisión review.html y matches.csv.
Paso 2 (--apply): sube solo las filas "matched" del CSV (que se puede editar a mano).

El token de administrador se lee de una variable de entorno; nunca se pasa por argumento
ni se escribe a disco.
"""

from __future__ import annotations

import argparse
import csv
import html
import os
import re
import sys
import unicodedata
from pathlib import Path

IMAGE_EXTENSIONS = {".jpg", ".jpeg", ".png", ".webp", ".heic", ".heif"}
OUTPUT_SIZE = 400
DETECT_MAX_SIDE = 1000
IGNORED_FOLDERS = {"00 - colores"}

# Código IOC (el que usan las carpetas de Drive) -> nombre del país como lo guarda la plataforma.
IOC_TO_COUNTRY = {
    "ARG": "Argentina", "BOL": "Bolivia", "BRA": "Brasil", "CHI": "Chile", "COL": "Colombia",
    "CRC": "Costa Rica", "ECU": "Ecuador", "ESA": "El Salvador", "GUA": "Guatemala",
    "HON": "Honduras", "MEX": "México", "NCA": "Nicaragua", "PAN": "Panamá", "PAR": "Paraguay",
    "PER": "Perú", "DOM": "República Dominicana", "URU": "Uruguay", "VEN": "Venezuela",
    "USA": "Estados Unidos", "PUR": "Puerto Rico", "ESP": "España", "FRA": "Francia",
    "POR": "Portugal", "AUS": "Australia",
}

FOLDER_PATTERN = re.compile(r"^(?P<name>.+?)\s*\((?P<ioc>[A-Za-z]{3})\)$")


def normalize(value: str) -> str:
    """Sin tildes, en minúsculas y con los espacios colapsados."""
    decomposed = unicodedata.normalize("NFD", value or "")
    without_marks = "".join(ch for ch in decomposed if unicodedata.category(ch) != "Mn")
    return " ".join(without_marks.lower().split())


def parse_folder_name(name: str) -> tuple[str, str | None] | None:
    """'Alex Suárez (ECU)' -> ('Alex Suárez', 'ECU'). None para carpetas que no son de surfistas."""
    cleaned = " ".join((name or "").split())
    if not cleaned or normalize(cleaned) in IGNORED_FOLDERS:
        return None
    found = FOLDER_PATTERN.match(cleaned)
    if found:
        return found.group("name").strip(), found.group("ioc").upper()
    return cleaned, None


def _full_name(competitor: dict) -> str:
    return normalize(f"{competitor.get('nombre', '')} {competitor.get('apellido', '')}")


def _same_country(competitor: dict, ioc: str | None) -> bool:
    if not ioc or ioc not in IOC_TO_COUNTRY:
        return False
    return normalize(competitor.get("pais", "")) == normalize(IOC_TO_COUNTRY[ioc])


def match(full_name: str, ioc: str | None, competitors: list[dict]) -> tuple[str, dict | None]:
    """Empareja por nombre y apellido normalizados; desempata homónimos por país.

    matched: un único competidor exacto (o uno solo del país entre homónimos).
    ambiguous: homónimos sin desempate (sin competidor), o ningún exacto pero un único
               candidato que contiene todas las palabras de la carpeta (con competidor, a revisar).
    unmatched: nada parecido.
    """
    target = normalize(full_name)
    exact = [c for c in competitors if _full_name(c) == target]
    if len(exact) == 1:
        return "matched", exact[0]
    if len(exact) > 1:
        same_country = [c for c in exact if _same_country(c, ioc)]
        if len(same_country) == 1:
            return "matched", same_country[0]
        return "ambiguous", None

    tokens = set(target.split())
    partial = [c for c in competitors if tokens and tokens <= set(_full_name(c).split())]
    if len(partial) == 1:
        return "ambiguous", partial[0]
    return "unmatched", None


def square_crop_box(w: int, h: int, face: tuple[int, int, int, int] | None) -> tuple[int, int, int, int]:
    """Cuadrado (left, top, right, bottom) de lado min(w, h, 2.6*alto de la cara), centrado en la cara
    y un poco por encima de su centro para dejar aire al pecho. Sin cara: cuadrado central."""
    if face is None:
        side = min(w, h)
        left = (w - side) // 2
        top = (h - side) // 2
        return left, top, left + side, top + side

    fx, fy, fw, fh = face
    side = int(min(w, h, round(2.6 * fh)))
    cx = fx + fw / 2
    cy = fy + fh / 2 + fh * 0.15
    left = int(round(cx - side / 2))
    top = int(round(cy - side / 2))
    left = min(max(left, 0), w - side)
    top = min(max(top, 0), h - side)
    return left, top, left + side, top + side


def _slug(value: str) -> str:
    return re.sub(r"[^a-z0-9]+", "-", normalize(value)).strip("-") or "sin-nombre"


def _open_image(path: Path):
    from PIL import Image, ImageOps

    image = Image.open(path)
    return ImageOps.exif_transpose(image).convert("RGB")


def _largest_face(image) -> tuple[int, int, int, int] | None:
    """Cara más grande en coordenadas de la imagen original (detección sobre una copia reducida)."""
    import cv2
    import numpy as np

    scale = min(1.0, DETECT_MAX_SIDE / max(image.size))
    small = image.resize((max(1, int(image.width * scale)), max(1, int(image.height * scale))))
    gray = cv2.cvtColor(np.asarray(small), cv2.COLOR_RGB2GRAY)
    detector = cv2.CascadeClassifier(cv2.data.haarcascades + "haarcascade_frontalface_default.xml")
    faces = detector.detectMultiScale(gray, scaleFactor=1.1, minNeighbors=5, minSize=(40, 40))
    if len(faces) == 0:
        return None
    x, y, fw, fh = max(faces, key=lambda f: f[2] * f[3])
    return tuple(int(round(v / scale)) for v in (x, y, fw, fh))


def _list_competitors(api: str, token: str) -> list[dict]:
    import requests

    competitors: list[dict] = []
    page = 1
    while True:
        response = requests.get(
            f"{api}/competitors",
            params={"page": page, "limit": 100},
            headers={"Authorization": f"Bearer {token}"},
            timeout=30,
        )
        response.raise_for_status()
        body = response.json()
        competitors.extend(body.get("data", []))
        if page >= body.get("pagination", {}).get("totalPages", 1):
            return competitors
        page += 1


def _thumb_data_uri(image, side: int = 220) -> str:
    import base64
    import io

    copy = image.copy()
    copy.thumbnail((side, side))
    buffer = io.BytesIO()
    copy.save(buffer, "JPEG", quality=70)
    return "data:image/jpeg;base64," + base64.b64encode(buffer.getvalue()).decode()


def prepare(source: Path, out: Path, competitors: list[dict]) -> list[dict]:
    try:
        import pillow_heif

        pillow_heif.register_heif_opener()
    except ImportError:
        print("Aviso: pillow-heif no está instalado; se omiten los HEIC.", file=sys.stderr)

    photos_dir = out / "photos"
    photos_dir.mkdir(parents=True, exist_ok=True)
    rows: list[dict] = []

    for folder in sorted(p for p in source.iterdir() if p.is_dir()):
        parsed = parse_folder_name(folder.name)
        if parsed is None:
            continue
        full_name, ioc = parsed
        files = sorted(p for p in folder.rglob("*") if p.suffix.lower() in IMAGE_EXTENSIONS)
        if not files:
            continue

        best = None
        for file in files:
            try:
                image = _open_image(file)
            except Exception as error:  # archivo dañado o formato no soportado
                print(f"No se pudo abrir {file}: {error}", file=sys.stderr)
                continue
            face = _largest_face(image)
            area = face[2] * face[3] if face else 0
            if best is None or area > best[2]:
                best = (file, image, area, face)
        if best is None:
            continue

        file, image, _, face = best
        box = square_crop_box(image.width, image.height, face)
        cropped = image.crop(box).resize((OUTPUT_SIZE, OUTPUT_SIZE))
        photo_path = photos_dir / f"{_slug(full_name)}.webp"
        cropped.save(photo_path, "WEBP", quality=85)

        status, competitor = match(full_name, ioc, competitors)
        if face is None and status == "matched":
            status = "no_face"
        rows.append({
            "folder": folder.name,
            "competitor_id": competitor["id"] if competitor else "",
            "competitor_name": f"{competitor['nombre']} {competitor['apellido']}" if competitor else "",
            "country": competitor.get("pais", "") if competitor else "",
            "status": status,
            "chosen_file": photo_path.relative_to(out).as_posix(),
            "_original": _thumb_data_uri(image),
            "_cropped": _thumb_data_uri(cropped, OUTPUT_SIZE),
        })

    fields = ["folder", "competitor_id", "competitor_name", "country", "status", "chosen_file"]
    with open(out / "matches.csv", "w", newline="", encoding="utf-8") as handle:
        writer = csv.DictWriter(handle, fieldnames=fields, extrasaction="ignore")
        writer.writeheader()
        writer.writerows(rows)
    (out / "review.html").write_text(_review_html(rows), encoding="utf-8")
    return rows


def _review_html(rows: list[dict]) -> str:
    cards = []
    for row in rows:
        cards.append(
            f"""<figure class="{html.escape(row['status'])}">
  <div><img src="{row['_cropped']}" alt=""><img src="{row['_original']}" alt=""></div>
  <figcaption><b>{html.escape(row['folder'])}</b><br>
  {html.escape(row['competitor_name'] or '—')} {html.escape(row['country'])}<br>
  <span>{html.escape(row['status'])}</span></figcaption>
</figure>"""
        )
    return f"""<!DOCTYPE html>
<html lang="es"><head><meta charset="utf-8"><title>Revisión de fotos</title>
<style>
body{{font:14px system-ui,sans-serif;background:#0b1220;color:#e6edf3;margin:24px}}
main{{display:grid;grid-template-columns:repeat(auto-fill,minmax(300px,1fr));gap:16px}}
figure{{margin:0;padding:12px;border:1px solid #2a3550;border-radius:8px}}
figure div{{display:flex;gap:8px}} img{{width:130px;height:130px;object-fit:cover;border-radius:6px}}
img:first-child{{border-radius:50%}}
.matched span{{color:#4ade80}} .ambiguous span,.no_face span{{color:#fbbf24}} .unmatched span{{color:#f87171}}
</style></head><body>
<h1>Revisión de fotos ({len(rows)} carpetas)</h1>
<p>Edita <code>matches.csv</code> si algún emparejamiento está mal; solo se suben las filas <b>matched</b>.</p>
<main>{''.join(cards)}</main></body></html>"""


def apply(out: Path, api: str, token: str) -> int:
    import requests

    uploaded = 0
    with open(out / "matches.csv", newline="", encoding="utf-8") as handle:
        for row in csv.DictReader(handle):
            if row["status"] != "matched" or not row["competitor_id"]:
                continue
            path = out / row["chosen_file"]
            with open(path, "rb") as photo:
                response = requests.post(
                    f"{api}/competitors/{row['competitor_id']}/photo",
                    files={"file": (path.name, photo, "image/webp")},
                    headers={"Authorization": f"Bearer {token}"},
                    timeout=60,
                )
            if response.ok:
                uploaded += 1
                print(f"OK  {row['competitor_name']}")
            else:
                print(f"ERR {row['competitor_name']}: {response.status_code} {response.text[:200]}", file=sys.stderr)
    return uploaded


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Importa fotos de competidores desde la exportación de Drive.")
    parser.add_argument("--source", type=Path, help="Carpeta descomprimida de Drive (una subcarpeta por surfista)")
    parser.add_argument("--out", type=Path, required=True, help="Carpeta de salida (fotos, review.html, matches.csv)")
    parser.add_argument("--api", required=True, help="Base de la API, p. ej. https://stage.example/api/v1")
    parser.add_argument("--token-env", default="ALAS_ADMIN_TOKEN", help="Variable de entorno con el token de admin")
    parser.add_argument("--apply", action="store_true", help="Sube las filas 'matched' de matches.csv")
    args = parser.parse_args(argv)

    token = os.environ.get(args.token_env, "").strip()
    if not token:
        parser.error(f"Define la variable de entorno {args.token_env} con un token de administrador.")
    api = args.api.rstrip("/")

    if args.apply:
        print(f"Fotos subidas: {apply(args.out, api, token)}")
        return 0

    if not args.source or not args.source.is_dir():
        parser.error("--source debe ser la carpeta descomprimida de Drive.")
    rows = prepare(args.source, args.out, _list_competitors(api, token))
    summary: dict[str, int] = {}
    for row in rows:
        summary[row["status"]] = summary.get(row["status"], 0) + 1
    print(f"Carpetas procesadas: {len(rows)} {summary}")
    print(f"Revisa {args.out / 'review.html'} y {args.out / 'matches.csv'} antes de --apply.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
