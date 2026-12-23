---
tipo: revision-previa
rama: sesion/r683-fichas-zanja
revisor: r684-previa-zanja
fecha: 2026-12-23
alcance: 14 fichas de la herramienta de terreno (086, 087, 087a, 088a, 088b0, 088b, 088b2, 088b3, 088c0, 088c, 088d0, 088d, 089a, 089b); solo documentos, sin dotnet ni Godot
---

# Previa r683: la zanja se traza como un camino (H3)

Filtro sin modelo: no aplica (solo `production/`). Contrastado con la especificación de herramientas de trazado (reglas 17-19, `pruebas.md`), ADR-0016, el glosario y el código de `7ce90638`. Los números de ficha citados son de la rama revisada.

## Verificado y correcto
- Citas de código ciertas: `RoadPlanSurface.cs:71-78` (`CellsOf`) y `:91-110` (`Rectangles`, privado), `PathFootprint.Cells(polygons, axes, x, z)` lanza con <3 vértices (087a lo cubre: eje degenerado sin excepción), `GridResolve.CellSizeMm = 2000`, `WorkOrderRejections` 1-10 sin el 11, `ArchitectureTests.cs:25` abre `Geometry.` a `Presentation`, `ValleyView.cs:198` crea el `ToolPlan` de terreno, `IWorldReaders` aún sin lector de terraformación (lo añade 086).
- CA citados existen en `pruebas.md` (CA-56c, 57, 58, 59b, 59c, 76, 77b, 71c, 97, 100, CA-03d, 14, 15c, 17b, 19). CA-59c cuadra con 087 (fondo único, taludes fuera de la banda).
- Grafo sin ciclos: 086, 087a, 088a, 088b0 → 087 → 088b3 / 088d0 / 089a → 088b → 088b2 → 088c (+088c0, 020a) → 089b → 088d. Archivos de producción: 086 4 · 087a 2 · 087 3 · 088a 4 · 088b0 2 · 088b 3 · 088b2 3 · 088b3 3 · 088c0 1 · 088c 4 · 088d0 2 · 088d 5 · 089a 1 · 089b 4. Todas ≤ 5.
- Decisiones del usuario recogidas: zanja lineal sin pendiente, excavar en el río espera (087 y 088c), muro de piedra por defecto (088a), paso 0,25 m, nivelar/inclinado/terraza fuera de H3. `[PREGUNTA]` presentes en lo inventado (anchos, pasos, `plan_changes_nothing`).

## Hallazgos

1. **MEDIO · 087a:28, 088c:32, 088a:25 · lo dibujado no es lo excavado.** El encargo se compone de celdas de 2 m (`StrokeBand.Cells` = centros bajo el ancho más las que cruza el eje), pero se dibuja la banda del ancho exacto (`Outline`), y 088c pide a la captura que «la banda dibujada coincide con lo excavado». Con el ancho mínimo (1 m) se excava una fila de 2 m; con 2 m, según el desfase, una o dos filas. La especificación (`especificacion.md:577`) dice «mínimo ≥ lado de la celda (→ ADR)» y 088a fija el mínimo en 1 m sin `[PREGUNTA]`. Escenario: el usuario traza 1 m y ve una raya fina; el valle recibe una zanja de 2 m. Arreglo: o se dibujan las celdas efectivas (contorno de `Cells`), o se redondea el ancho a la celda, o se marca `[PREGUNTA]` y el criterio de captura deja de prometer coincidencia exacta.
2. **MEDIO · 087:45 y 088c:45 · encargo atascado sin salida en H3.** Una zanja que pisa el cauce es Construible sin nota (CA-71c/77b) y sus cortes bajo agua «no se aplican nunca solos». El encargo queda abierto para siempre, bloquea `overlaps_work_order` en sus celdas y ninguna ficha de H3 da cancelarlo (088b/088c sacan del alcance la ficha del encargo y Ctrl+clic). Escenario: primera zanja que empieza dentro del río. Falta decidir: cancelar desde el panel, o una nota; hoy no hay `[PREGUNTA]`.
3. **MENOR · 087:42 · el test de cruce puede fallar por diseño.** Fondo 0,5 m bajo la lámina no asegura que el agua entre: si el lecho de la celda de orilla (o del primer anillo de talud, cortes bajo agua que no se aplican) queda por encima del fondo, hay un labio sin cortar y el agua no pasa. La ficha dice «la sesión para y lo dice», pero el resultado condiciona toda H3. Fijar qué hace la principal si ocurre (p. ej. empezar con el talud en seco o hacer 018) o dar el fondo respecto al lecho de la celda vecina.
4. **MENOR · 088c0:45 · «En paralelo con: 087» es falso.** 088c0 depende de 088b3, que depende de 087; además `TerraformingPlan` solo es nombrable desde `Presentation` cuando 087 amplía la prueba de arquitectura. Quitar 087 de la lista (088b2 tampoco: va después de 088b).
5. **MENOR · 088a:25 · afirmación errónea sobre el glosario.** Dice que `height_step_m` y `min_area_m2` no tienen fila; ya existen (`glosario-de-identificadores.md:316` y `:391`). Quitar el encargo a la principal; las únicas filas nuevas son `default_ditch_width_m`, `default_ditch_depth_m`, `stroke_width_step_m` y `plan_changes_nothing`.
6. **MENOR · 088a:25 y 088b:23 · profundidad sin tope.** El valor por defecto va de 0,05 a 20 y el ajuste solo tiene suelo (> 0). La captura de H3 con orilla a 3 m sobre la lámina exige ~10 pulsaciones desde 1 m y nada impide 500 m. Añadir un máximo (`max_ditch_depth_m`) o `[PREGUNTA: aplicada la recomendada]`.
7. **MENOR · 087a:7 · estimación S dudosa.** `Polygons` con bisel, `Cells`, `Outline` con test de polígono simple (autointersección) y el refactor de caminos es M. `Outline` solo lo usa 088c0, que ya tiene el plan B (una pieza por polígono): moverlo a una historia posterior o reestimar M.
8. **MENOR · fichas e índices.** Los archivos `historia-087-evaluador-del-plano-de-area.md` y `historia-088c-excavar-y-rellenar-en-el-valle.md` ya no dicen lo que hacen (se conservan por los enlaces de la épica), y `production/epics/herramientas-de-trazado.md` no está en el diff: faltan las filas de 087a, 088b0, 088b3, 088c0, 089a y 089b y el nuevo contenido de 087/088c. Trabajo de la principal al integrar (`comprobar-epicas.ps1`, `comprobar-spikes.ps1`: la fila pendiente de curvas de la zanja que cita 087a). Fusión posible sin pasar de 5 archivos: 088b3 + 088c0 (4 archivos, una ficha menos y sin su dependencia); las demás no se deben fundir (capas distintas o ya en 5).

## Fichas de más
Ninguna sobra: 088b0 (2 archivos) no cabe en 088b (3 → 5 sin margen), 088d0 paga TD-512 con su commit `fix` aparte y 089a es el único evaluador del relleno; fundir 089a en 087 mezclaría H3 de la zanja con lo posterior que el usuario pidió después.

## Repaso tras los arreglos (`4de30ab3`..`sesion/r683-fichas-zanja`, solo fichas)
| H | Estado | Verificado en |
|---|---|---|
| 1 | Corregido | Ancho mínimo y paso de 2 m (088a, 088b CA-59b); 088b3 dibuja el contorno de las celdas de `StrokeBand.Cells`; 088c reescribe el criterio de captura (una o dos filas). Queda un `[PREGUNTA]` aplicada, pendiente del usuario: sube el mínimo de la especificación aprobada de 1 a 2 m solo para la zanja, y necesita `/propagate-design-change` si lo confirma. |
| 2 | Corregido | Nueva 088e «Cancelar la última zanja» (botón en el panel, comando `terraforming.cancel` ya existente), enlazada desde 087, 088c y su «Desbloquea». 4 archivos de producción; el quinto solo si falta un lector de encargos abiertos, con parada anotada. |
| 3 | Corregido | 087 fija qué hacer si el agua no entra en el test de cruce. |
| 4 | Corregido | 087, 088b y 089a ya no listan 088c0 ni 087 como paralelas. |
| 5 | Corregido | 088a ya no dice que faltan `height_step_m` y `min_area_m2` en el glosario. |
| 6 | Corregido | `max_ditch_depth_m` = 5 (088a, con comprobación cruzada) y tope en 088b CA-58. |
| 7 | Corregido | 087a sin `Outline`: sigue S, con alcance recortado anotado. |
| 8 | Corregido en fichas | 088c0 absorbida por 088b3 (4 archivos); sin referencias sueltas a `088c0` ni `Outline` salvo notas históricas. El índice de épica sigue siendo trabajo de la principal al integrar, como se dijo. |

Hallazgos nuevos: ninguno. Comprobado: 088b3 queda en 4 archivos de producción, y las dependencias no crean ciclos (088e → 088c).
Para la principal al integrar: actualizar `production/epics/herramientas-de-trazado.md` (filas 087a, 088b0, 088b3, 088e, 089a, 089b; 088c0 ya no existe), pasar `comprobar-epicas.ps1` y `comprobar-spikes.ps1`, y llevar el `[PREGUNTA]` del ancho mínimo al usuario.

Nota de proceso: el árbol de este worktree queda limpio; los archivos sin seguimiento que mencioné en la primera ronda ya no están.

Veredicto: APROBADA
Hallazgos abiertos: 0
