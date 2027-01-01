# Revisión previa de `sesion/r915-145` (herramientas 145)

Fecha: 2026-12-27 · Sesión: r917-previa-r915 · Alcance: `git diff main...sesion/r915-145` (`7591a64d5`..`1dbfc8d0e`, 6 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Los dos medios y los tres menores de la primera pasada están arreglados (ver «Repaso»). Lo que sigue a esa sección es la primera pasada, como quedó.

## Repaso (r920, 2026-12-27): `1dbfc8d0e`..`26e6cccbf`
Solo lectura de `92af8f821` (test), `e65692cd2` (arreglo) y `26e6cccbf` (ficha). Sin compilar ni pasar tests: el verde es el que anota la ficha. `comprobar-historia.ps1` y `comprobar-deuda.ps1` sobre la rama: sin hallazgos.

- **M1, cerrado.** `LostMarks` está en `PanelPlanState` y en `ShownMarks`, y vale 0 con la herramienta cerrada. Con test. La 142 ya lo recoge (CA-H142-7).
- **M2, cerrado.** Sin marcas, el motivo dura lo que la versión del plano con la que llegó (`PlanVersionAtRejection`); con marcas devueltas, se queda con ellas. Tests en las dos subherramientas.
- **m1, cerrado.** `AcceptErase` y `AskToErase` miran `_edit.Marked` y `SummaryOfMarks`, no quién tiene los botones. Con test. El diálogo de descartar va en CA-H142-8.
- **m2, cerrado.** La cola sale de las ramas de antes y de después, y entra en lo que invalida la caché. Con test de la T y del cruce.
- **m3, cerrado.**
- **`RoadEditController.cs`, quinto archivo:** justificado y reclamado. Solo añade `PlanVersionAtRejection`, puesto junto a `Rejection`; marcar, deshacer, enviar y devolver no cambian. Sigue dentro del tope de la ficha.
- **TDD:** el commit de test va antes; en `src/` solo lleva las firmas para que compile y el paso de `Queued`.

**Choque con la 140 y la 148 (ya en `main`):** ninguno. `git merge-tree` con `main` sale limpio y no comparten archivos de `src/`, tests ni `.po`. `RoadEditInput`, `RoadEditSight` y `RoadToolSlot` usan `Mark`, `Marked` y `Queued`, que no cambian; nadie más llama a `EraseSummary.Of`. `RoadEditInput` aún no se monta en `src/Game`. Sin compilar: la batería sobre las dos juntas lo confirma.

**Para la 142 (no es un defecto de esta rama):** `LostMarks` se olvida al actuar sobre las marcas. Si se pierden todas y el jugador pasa a Trazar, el estado sigue contándolas sobre los planos nuevos. Nadie lo dibuja todavía; la 142 decide cuánto dura el aviso (CA-H142-7 no lo dice).

## Filtro sin modelo
- `comprobar-premisas.ps1` (en el worktree de la rama), `comprobar-historia.ps1 -Rama` y `comprobar-deuda.ps1 -Rama`: sin hallazgos. Árbol limpio.
- No he compilado, pasado tests ni abierto el juego (lo pide el encargo). El verde es el que anota la ficha; los escenarios salen de leer el código.

## Hallazgos

### M1 · medio · el aviso de marcas perdidas no llega a ningún sitio
- CA-H133-11 pide avisar cuando un tramo pierde la marca, «nunca en silencio». `RoadEditController.LostMarks` lo cuenta, pero nadie lo lee en `src/`: `PanelPlanState` y `ShownMarks` no lo llevan, y ni la 141 ni la 142 lo recogen en sus criterios.
- Escenario: 3 tramos marcados, una publicación mata uno. El resumen pasa de 3 a 2 sin decir nada.
- Arreglo en esta rama: `LostMarks` en `PanelPlanState`, puesto por `RoadToolFeed.State` (0 con la herramienta cerrada) y dentro de `ShownMarks`, para que el fotograma avise del cambio. Con test.
- La principal añade a la 142 el criterio y su texto en los dos idiomas (ya toca los `.po` y `ToolPanel.cs`).

### M2 · medio · el motivo de un borrado rechazado se queda fijo al trazar
- `RoadToolFeed.State` (`Outcome`) enseña `EraseOutcome` siempre que el plano no tenga nada que decir. `Rejection` solo se olvida al actuar sobre las marcas, y sin marcas los botones ya son del plano.
- Escenario: en pausa se confirma un camino que cruza A, y después el borrado de A. Al reanudar, A se parte, su borrado se rechaza y no vuelve ninguna marca. El jugador pasa a Trazar: el panel sigue diciendo que no se pudo borrar sobre cada plano nuevo, hasta que vuelva a marcar algo en Editar.
- El rechazo de construir sí se va al cambiar el plano (`PlanConfirmation.Outcome` compara la versión).
- Arreglo: sin marcas, enseñarlo solo mientras `Plan.Version` sea la de cuando llegó. Test: rechazo sin marcas que vuelvan, se pone un punto y `Outcome` es nulo.

### m1 · menor · si los botones cambian de dueño con un diálogo abierto, aceptar se pierde
- `AcceptErase` vuelve a mirar `Marks`. Escenario (estrecho): solo marcas, en Trazar, con el diálogo abierto; una orden de construir se rechaza y su plano vuelve. Hay de los dos y manda Trazar, así que `Marks` es nulo: aceptar no envía nada, no vuelve a preguntar y no lo dice. Lo marcado no ha cambiado, así que CA-H145-3 pide enviarlo.
- Arreglo en esta rama: aceptar, y el resumen con el que compara, dependen de lo preguntado y de `_edit.Marked`, no de quién tiene los botones. Con test.
- `Discard` tiene el mismo cruce y ahí se pierde trabajo: se pregunta por las marcas y se vacía el plano recién vuelto, sin deshacer. El feed no sabe cuándo se abrió ese diálogo: criterio para la 142 (`ToolPanel.cs` cierra el de descartar si cambia lo que se descarta).

### m2 · menor · con otro borrado en cola, el diálogo cuenta mal las uniones
- `EraseSummary.JunctionsTakenAway` cuenta como vivo lo que ya está en cola. En pausa la cola dura hasta reanudar.
- Escenarios: cruce de cuatro ramas, se confirma el borrado de una y luego el de otra: los dos diálogos dicen 0 uniones, y al reanudar desaparece una. En una T, los dos dicen 1: la misma unión, dos veces.
- Arreglo: pasar `_edit.Queued` y quitarlo de las ramas de «antes» y de «después»; entra también en lo que invalida la caché. Tests: los dos escenarios.

### m3 · menor · línea de 152 caracteres
- `RoadToolFeed.cs:15`, en el `<summary>`: se cambió el texto sin repartir las líneas. Repartirlo.

## Las tres decisiones aplicadas
1. **Qué es una unión que desaparece** (de 3 o más ramas vivas a menos de 3): correcta, coincide con la regla 15 y con la 143. Lo que está en cola no debe contar como vivo: m2.
2. **Un reemplazo es un tramo, con la longitud del viejo:** correcta. Si una obra reemplaza a varios tramos cuenta los viejos, que es lo que se pierde.
3. **Sin marcas ni trazos manda la subherramienta:** es CA-H145-1 al pie de la letra y no se pierde nada: el plano deshecho se rehace al volver a Trazar. Se nota al jugar: queda para el visto bueno del usuario.

Las que no llevan `[PREGUNTA]` también valen. `Queued` no cuenta los borrados: la regla 8 pide la marca en el mundo, y la dan la 140 y la 141.

## El cuarto archivo, `RoadEditMarks.cs`
- Justificado: evita copiar qué está vivo y cómo se cuentan las ramas. Reclamado, en un commit `refactor` aparte (`7591a64d5`) y anotado en la ficha. Son 4 archivos, dentro del tope.
- `BranchesAt` es el mismo cálculo que estaba en `SectionsAt`, y de `IsLive` solo cambia la visibilidad (`internal`). La 133 no cambia de comportamiento: no hay que reabrir su revisión.

## Choque con `sesion/r913-140`
- **Ninguno.** `git merge-tree` entre las dos ramas, y de esta con `main`, sale limpio. No comparten ningún archivo, y la 145 no cambia ninguna firma que use la 140. Se pueden integrar en cualquier orden; después, la batería sobre las dos juntas.

## Lo que deja a la 141 y la 142
- **141:** el feed, `RoadToolSlot` y `RoadEditSight` comparten un solo `RoadEditController`, y el feed ya le pasa las publicaciones: nadie más debe hacerlo. `ValleyView` da también `() => selector.ActiveSubTool`; si falta, con los dos o con ninguno manda siempre el plano. Confirmar pide un diálogo que nadie escucha, así que no se envía nada (CA-H141-5 se cumple).
- **142:** Intro va a `RoadToolFeed.Confirm`, nunca a `RoadEditController.Confirm`, que envía sin preguntar. Aceptar puede volver a pedir el diálogo dentro de la misma llamada: hay que ocultarlo antes de llamar a `AcceptErase`, como ya hace `ToolPanel.Accept`. Cancelar y Esc llaman a `CancelErase`.
- **142, criterios que faltan** (la principal): marcas perdidas (M1) y el diálogo de descartar (m1).

## Lo que he mirado y está bien
- Cerrar la herramienta descarta el diálogo. Sin cambios no hay reservas por fotograma (con test), y el resumen solo se rehace si cambian las marcas o la red, comparadas por referencia.
- La red del resumen y la de las marcas son la misma: `TryTakeNext` las actualiza juntas, así que `network.Section` no falla con un id marcado.
- Sin Godot ni valores de diseño; test antes que la implementación, con fallos de aserción.

## Deuda
Pendiente 1: el destino de `LostMarks` (M1), que se arregla en esta rama y con un criterio en la 142. La confirmación aparte de un tramo en obra ya tiene destino en `edicion-de-caminos.md`, con su disparador.
