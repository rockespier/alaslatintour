# Importación de fotos de competidores

Toma la carpeta de Drive "Fotos Perfiles - Registro" (una subcarpeta por surfista, p. ej. `Alex Suárez (ECU)`), elige la mejor foto de cada una, la recorta a 400×400 centrada en la cara y la sube a la plataforma.

## Preparación

```bash
python -m venv .venv
.venv/Scripts/python -m pip install -r requirements.txt   # Windows
# .venv/bin/python -m pip install -r requirements.txt     # macOS/Linux
```

El token de administrador va en una variable de entorno, nunca en la línea de comandos:

```bash
export ALAS_ADMIN_TOKEN="<token de una sesión de admin>"
```

## Paso 1: preparar y revisar (no sube nada)

```bash
python import_competitor_photos.py --source "<carpeta descomprimida>" --out salida --api https://<host>/api/v1
```

Genera en `salida/`:

- `photos/<nombre>.webp`: la foto recortada de cada surfista.
- `review.html`: hoja para revisar cada recorte junto al original y al competidor emparejado.
- `matches.csv`: una fila por carpeta, con `status`:
  - `matched`: se subirá.
  - `ambiguous`: homónimos o nombre parcial; corrige `competitor_id` y cambia el estado a `matched` si corresponde.
  - `unmatched`: no hay competidor con ese nombre.
  - `no_face`: no se detectó cara; el recorte es central. Revísalo y cámbialo a `matched` si sirve.

La carpeta `00 - colores` se ignora.

## Paso 1b (opcional): revisión del cliente

Para que el cliente resuelva las filas `ambiguous` y `unmatched` sin tocar el CSV:

```bash
python client_review.py export --api https://<host>/api/v1   # genera salida/revision-cliente.xlsx
# el cliente elige 1, 2, 3 o Ninguno en la columna "Respuesta" y devuelve el archivo a salida/
python client_review.py import --api https://<host>/api/v1   # actualiza matches.csv (copia en matches.antes.csv)
```

La planilla lleva la foto, hasta 3 candidatos (nombre, país, club, año de nacimiento, código SurfScores) y nunca email ni teléfono.

## Paso 2: subir (solo con la revisión aprobada)

```bash
python import_competitor_photos.py --out salida --api https://<host>/api/v1 --apply
```

Sube solo las filas `matched` a `POST /competitors/{id}/photo`. Se puede repetir: cada subida reemplaza la foto anterior.

## Tests

```bash
python -m pytest -q
```
