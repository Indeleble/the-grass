# Impacto: cancelar la última zanja en el modo de validación (2026-12-24)

Cambio admin aprobado por el usuario el 2026-12-24 («sí, aplica los cambios»).

**Decisión:** en H3 (modo de validación) se puede cancelar el último encargo de la herramienta de terreno mientras siga sin terminar, aunque haya empezado; al pulsar, sin diálogo; lo hecho se queda; un encargo terminado no se cancela. Acequias y edificios (`extension.md`), caminos y el juego con obras y colonos no cambian.

## Texto antiguo → nuevo
`interfaz/herramientas-de-trazado/especificacion.md`

| Sitio | Antiguo | Nuevo |
|---|---|---|
| Regla 2, fila «Cancelar o retirar el último plano confirmado» | Desactivado si ha empezado o está aplicado en el modo de validación | Igual, con la excepción de terreno en el modo de validación |
| Regla 6, última viñeta | «En el modo de validación (regla 8) no hay cancelación de lo confirmado.» | Lo mismo, salvo el último encargo de terreno sin terminar; prevalece sobre «solo actúa mientras no haya empezado» solo en ese caso |
| Regla 8, modo de validación | «Una vez aplicado, no se puede cancelar.» | «…salvo el último encargo de la herramienta de terreno mientras siga sin terminar (regla 6).» |
| Regla 8, Ctrl+Mayús+Z | En el modo de validación, ya aplicado: no actúa | Excepción: con la herramienta de terreno cancela el último encargo sin terminar, sin diálogo |

`pruebas.md`
- **CA-25e:** se añaden los casos de terreno en modo de validación (sin terminar: cancela sin diálogo; terminado: desactivado).
- **CA-26:** «la acción de cancelarlo se ve desactivada» → desactivada salvo el último encargo de terreno sin terminar.

## Afectados
- **088e:** pasa de `Bloqueada` a `Lista` (sigue tras la 088c); fila de la épica actualizada.
- **087 y 088c:** solo mencionan la pregunta; no se tocan (la 088c la está escribiendo otra sesión y aún dirá «bloqueada»).
- **`extension.md`** (regla 8 citada para edificios y acequias): sigue siendo cierto, sin cambios.
- **Requisitos TR:** ninguno. TR-trazado-010 es la consulta de la vista previa y no trata de cancelar.
- **ADR, `data/`, código y tests:** sin cambios. El código y sus tests son de la 088e.
