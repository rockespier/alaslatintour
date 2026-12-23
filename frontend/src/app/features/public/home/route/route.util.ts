export interface RouteState {
  /** Parada que se muestra al inicio del carril: la primera que no terminó; si todas terminaron, la última. */
  initialIndex: number;
  /** Parada resaltada: la que está en curso; si no hay, la última terminada; antes de la temporada, la primera. */
  highlightIndex: number;
  tag: 'live' | 'next' | 'last' | null;
}

/** "YYYY-MM-DD" de una fecha de evento (medianoche UTC, sin zona). */
function eventDay(value: string): string {
  return value.slice(0, 10);
}

function localDay(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/**
 * Estado de la línea de tiempo de la ruta del tour. `events` ya viene sin cancelados y
 * ordenado por fecha de inicio; un evento está en curso desde su primer hasta su último día.
 */
export function routeState(events: { fechaInicio: string; fechaFin: string }[], today: Date): RouteState {
  if (events.length === 0) return { initialIndex: -1, highlightIndex: -1, tag: null };

  const day = localDay(today);
  const firstOpen = events.findIndex(e => eventDay(e.fechaFin || e.fechaInicio) >= day);
  const initialIndex = firstOpen < 0 ? events.length - 1 : firstOpen;

  const live = events.findIndex(e => eventDay(e.fechaInicio) <= day && eventDay(e.fechaFin || e.fechaInicio) >= day);
  if (live >= 0) return { initialIndex, highlightIndex: live, tag: 'live' };

  const lastFinished = firstOpen < 0 ? events.length - 1 : firstOpen - 1;
  if (lastFinished >= 0) return { initialIndex, highlightIndex: lastFinished, tag: 'last' };

  return { initialIndex, highlightIndex: initialIndex, tag: 'next' };
}
