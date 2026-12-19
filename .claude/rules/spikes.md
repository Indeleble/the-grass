# Reglas: prototipos y spikes

Se aplican siempre, en todas las sesiones y subagentes. Nacen de la auditoría `production/informes/revisiones/auditoria-spikes-2026-12-19.md`: dos prototipos con PROCEED definitivo (`geometria-uniones`, `alineacion-trazado`) llegaron a los ADR y a la especificación pero nunca a una historia, y el dibujo de caminos del juego quedó sin curvas, uniones ni imán sin que nadie lo hubiera planificado.

## Un spike no está cerrado hasta que su decisión llega a una historia
1. Todo prototipo o spike termina con una sección `## Destino`: una tabla con una fila por decisión, condición, parámetro propuesto para `data/`, cambio propuesto a la especificación o `[PREGUNTA]`, con las columnas `| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |`.
2. Estados: **A** (con historia), **B** (en ADR o especificación, sin historia aún: exige «épica aplazada: <archivo>» que exista), **D** (descartada: la fila lleva el texto «motivo: …» en alguna celda) y **N/A** (dato de medida ya aplicado).
3. Un veredicto PROCEED, CONCLUYENTE, SUFICIENTE o PARCIAL que se adopta no está **cerrado** mientras quede una celda vacía. KILL y PENDIENTE no la exigen.
4. `prototypes/indice.md` lista **todas** las carpetas de `prototypes/` (también los spikes), con veredicto, quién lo decidió y fecha, y si su Destino está completo.
5. Quien escribe una épica y dice «Fuera de esta épica: X (épica Y)» crea `production/epics/Y.md` (aplazada si hace falta) con una fila de pendiente que cite el spike. Una historia con «historias posteriores» en «Fuera de alcance» enlaza a una historia o a una fila del bloque pendiente de la épica.
6. `/create-epics` y `/create-stories` leen el `## Destino` de los spikes que citan los ADR de la épica. La última historia que cierra una fila la marca A al hacer `/story-done`.
7. `tools/comprobar-spikes.ps1` lo vigila (sin modelo). Lo pasa la principal al integrar ramas que toquen `prototypes/`, `docs/30-investigacion/` o `production/epics/`.
