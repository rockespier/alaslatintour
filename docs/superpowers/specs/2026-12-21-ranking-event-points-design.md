# Ranking: puntos por evento

Estado: aprobado por Roberto el 2026-12-21.

**Por qué:** que surfistas y público vean de dónde sale cada total, como en el sitio actual.

**Qué:** la tabla pública del ranking muestra una columna por evento con los puntos de cada competidor.
- Columnas: solo eventos con resultados en esa categoría y año, numerados por fecha. Nombre en tooltip y leyenda bajo la tabla.
- Azul si suma al total, gris si se descarta, 0 si no compitió o no obtuvo puntos.
- Puntos finales (bono Prime y regla de membresía): los azules siempre suman el total.
- Móvil: scroll horizontal con el competidor fijo.
- Se quitan "Eventos" y "Variación" de esta tabla. La portada no cambia.

**Variación (API y portada):** posiciones ganadas o perdidas frente al ranking sin el último evento de la categoría; sin valor si no hay evento anterior o si el competidor debuta.

**Fuera de alcance:** activar la regla de descarte del 30%.

**Enfoques**
- Elegido: guardar el detalle con el snapshot al calcularlo; no puede divergir del total.
- Descartado: calcularlo en cada visita; puede divergir del snapshot y añade consultas.

**Despliegue:** migración y resincronizar cada circuito una vez. Un snapshot previo se muestra sin columnas de eventos.
