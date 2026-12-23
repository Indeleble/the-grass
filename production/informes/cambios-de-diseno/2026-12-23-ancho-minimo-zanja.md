# Cambio de diseño: ancho mínimo de la zanja (2026-12-23)

**Origen**: decisión del usuario del 2026-12-23 (`production/informes/decisiones-2026-12-23-zanja.md`, fila 6): en modo lineal, la zanja tiene 2 m de ancho mínimo y de paso (el lado de la celda). Los canales de 0,5 y 1 m son la acequia (obras hidráulicas).
**Modo**: admin, en `main`. Alcance acotado: no se toca el ancho de la acequia ni el de caminos.

## Aplicado
| Documento | Cambio |
|---|---|
| `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` | Regla 18: el ancho va «a pasos de `ancho_trazo_paso_m`» y se anota el motivo. Tabla de parámetros: `ancho_trazo_min_m` 1 → 2; fila nueva `ancho_trazo_paso_m` = 2. Marcado «Cambio admin 2026-12-23». |
| `.../herramientas-de-trazado/pruebas.md` | CA-59b: ahora 4 m → baja de 2 en 2 hasta 2,00 m; tope 20,00 m. |
| `docs/20-arquitectura/glosario-de-identificadores.md` | Fila `ancho_trazo_paso_m` = `stroke_width_step_m`. |
| Fichas 087a y 088a | Quitada la `[PREGUNTA]` del ancho (confirmada); 088a cita 2 / 20 y el paso. |

## Sin cambios (comprobado)
- ADR: ninguno cita `ancho_trazo_min_m` (la spec decía «→ ADR» para el mínimo ≥ celda; ya queda dentro de la regla).
- `data/`: el valor aún no existe; lo crea la 088a (`min_stroke_width_m: 2`, `stroke_width_step_m: 2`).
- `revisiones.md:65`: histórico, no se toca.

## Para la principal
- La 088a dice que las únicas filas de glosario nuevas son `default_ditch_*`, `max_ditch_depth_m`, `stroke_width_step_m`, `plan_changes_nothing`: `stroke_width_step_m` ya está añadida.
- El rango «0,5–50» del mínimo sigue en la tabla de la spec; el valor aplicado es 2 y el esquema de 088a lo limita por la comprobación cruzada de múltiplos de celda.
- Pendiente de la decisión: ficha 088e (cancelar la última zanja).
- La spec sigue `aprobado`; el cambio viene del usuario y se anotó con marca de cambio admin.
