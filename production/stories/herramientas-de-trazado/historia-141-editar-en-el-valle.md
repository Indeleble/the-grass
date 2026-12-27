# Historia 141: En el valle: clic, resaltado, Supr y lo marcado rayado

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Implementada (2026-12-27; capturas pendientes de que las revise el usuario) · **Capa**: Presentación · **Tipo**: UI · **Estimación**: M
> **Origen**: r417 H4 (pantalla de Editar)
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 15 y Requisitos visuales · **ADR**: ADR-0017 (aprobado); ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Game · **Visible**: sí.

## Criterios de aceptación
- [x] CA-H141-1: con Editar elegido, lo que hay bajo el cursor sobre un camino construido se resalta (solo contorno), y el clic lo selecciona (relleno y contorno): se distinguen sin color.
- [x] CA-H141-2: Supr deja lo seleccionado rayado en diagonal; si no se puede borrar, el motivo aparece junto al cursor, en inglés y en español. Con el camino entero seleccionado, el texto dice que se borra por tramos y que otro clic elige el tramo.
- [x] CA-H141-3: sin herramienta, o en Trazar, no se ve resaltado ni selección de Editar.
- [x] CA-H141-4: lo rayado se ve con Caminos en cualquier subherramienta y, tenue, con Terreno; sin herramienta, no (regla 7). Lo que está en cola se ve también sin herramienta (regla 8).
- [x] CA-H141-5: Intro en Editar no hace nada todavía: el nodo publica la petición de confirmar y nadie la escucha hasta la 142. En esta historia no se puede enviar ningún borrado (el botón Confirmar tampoco: CA-H145-3).
- [ ] CA-H141-6: capturas (resaltado, seleccionado, marcado, motivo, rayado tenue) revisadas por el usuario.
- [x] CA-H141-7: en Trazar con marcas pendientes el clic no pone puntos, sale el aviso de marcas pendientes (`RoadToolInput.ErasuresPending` y `Refused`, historia 140) y el fantasma del imán no anuncia un punto que el clic va a rechazar.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` Sin colores nuevos en `data/`: resaltado y selección usan `changing_colour` y lo marcado `not_buildable_colour`, de `data/game/tools/drawing.jsonc`. La forma (contorno, relleno, rayado diagonal) es la que distingue.

## Archivos (6)
`src/Game/Tools/RoadEditNode.cs` (nuevo: oye clic y Supr, resuelve la acción `edit_delete` y dibuja), `src/Game/Tools/RoadToolSession.cs` (le da cada fotograma lo que dibuja, también cuando el plano no ha cambiado), `src/Game/Valley/ValleyView.cs` (monta el controlador de la 133, el `RoadToolSlot` de la 140 en el selector y el aviso de subherramienta de la 145), `src/Game/Tools/RoadToolNode.cs` (cablea el aviso de marcas pendientes en Trazar). `src/Game/Tools/RoadEditMarksDrawing.cs` (nuevo, quinto archivo): el dibujo, aparte de la entrada, para que cada clase tenga una sola tarea. `src/Presentation/Tools/RoadShapePieces.cs` (nuevo, sexto archivo): las piezas de lo que se dibuja, porque `Game` no puede nombrar la geometría de la simulación (`Game_NamesNoWorkingStateOfTheSimulation`). Test: `tests/Presentation.Tests/Tools/RoadShapePiecesTests.cs`.
De `RoadToolNode.cs` sale además `MetresPerPixelAt`, que `RoadEditPicking` necesita: se comparte, no se copia. El eje de un solo punto (un nodo) se dibuja como disco (`RoadShapePieces`). `Take` y `Hover` cada fotograma, también fuera de Editar, con `null` sobre la interfaz; Intro y Supr pasan por `DialogInputGuard` y por el campo de texto con teclado.
Los textos `tools.edit.*` son de la historia 148.

## Fuera de alcance
La ficha del camino y sus nodos dibujados (épica `edicion-de-caminos`); confirmar desde el panel (142).

## Dependencias
140, 145 y 148 (los textos).

## Rendimiento
Sin reservas por fotograma: las mallas se rehacen solo cuando cambia lo que se dibuja.

## Evidencias
El dibujo y la entrada en `Game` son presentación pura, sin test propio (la lógica es de la 131, 133, 140 y 145); las piezas sí lo tienen (`RoadShapePiecesTests`). Capturas pendientes de que las revise el usuario (CA-H141-6). Jugado con el MCP de Godot en este worktree. En `production/informes/evidencias/herramientas-de-trazado-141/`:

| Captura | Qué debe mirar el usuario |
|---|---|
| `01-resaltado` | CA-1: bajo el cursor, solo contorno |
| `02-camino-seleccionado-y-motivo` | CA-1 y CA-2: camino entero relleno, y el motivo tras Supr |
| `03-tramo-seleccionado` | CA-1: el tramo, tras otro clic |
| `04-tramo-marcado` | CA-2: rayado diagonal tras Supr |
| `05-terreno-tenue-y-pendiente` | CA-4: con Terreno, tenue y con «pendiente» |
| `06-sin-herramienta` | CA-3 y CA-4: no se ve nada; el selector sigue marcando el plano pendiente |
| `07-trazar-con-marcas-pendientes` | CA-7: no pone punto, sale el aviso y no hay fantasma ni imán |
| `08-supr-con-trazos-sin-confirmar` | CA-2: el motivo con trazos pendientes |
| `09-nodo-de-dos-ramas` | CA-1 y CA-2: nodo seleccionado y su motivo |
| `10-en-cola-sin-herramienta` | CA-4: borrado en cola, sin herramienta |
| `11-en-motivo-camino-entero`, `12-en-trazar-con-marcas` | CA-2 y CA-7 en inglés |

- **La 10 necesitó un parche temporal** (sin commit y ya retirado) que enviaba el borrado con Intro: en esta historia no se puede enviar ninguno. Las 11 y 12, otro que forzaba el inglés, porque el juego toma el idioma del sistema.
- CA-5: con un tramo marcado, Intro y el botón Confirmar no envían nada; la marca sigue ahí.
- No probado en el juego: el motivo de pasarela terminada o tramo en desmontaje (`tools.edit.not_erasable`), que usa el mismo camino que los demás; y Supr e Intro con un campo de texto con el teclado. Con el diálogo de descartar abierto, Supr no marca nada e Intro responde al diálogo.
- Las capturas 01 a 05 son del código de `4490aebec`; las 06 a 12, de antes de mover las piezas a `Presentation`. El último commit de código (`32e952be7`, los motivos como claves escritas) no se ha vuelto a jugar: lo cubre `NoLiteralsInCodeTests`.

**Fallo inicial** (`41a343393`, solo firmas): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadShapePieces" -m:1` — 7 fallan y 1 pasa, por aserción: `Assert.Equal() Failure: Values differ`, `Assert.Single() Failure: The collection was empty`. El primer commit de la historia, el dibujo, es anterior a este test.

**Verde final** (`32e952be7`): build sin avisos y formato correcto. Rápidas: `Presentation.Tests` 2825 pasan, 0 fallan. `Simulation.Tests` 10694 pasan, 1 omitida, 0 fallan, sobre `4490aebec`; el último commit solo toca `RoadEditNode.cs` y se repitieron las 506 de arquitectura. Lentas de `Presentation.Tests` en `Tools`, en Release: 4 pasan. Lentas de simulación y hash con río: no se pasan, no cambian ni la simulación ni `data/`.

## Decisiones propias
- El motivo sigue al cursor hasta que cambia aquello de lo que habla: subherramienta, plano, marcas o selección; sin nada seleccionado, también lo que hay bajo el cursor. No se sale de la ventana.
- Con Terreno, lo marcado lleva además el texto «pendiente» (regla 7).
- Lo que está en cola va rayado sin contorno y con el texto «En cola» (regla 8), uno solo aunque haya varias órdenes.
- El resaltado lleva un borde oscuro, para que se vea sobre lo ya seleccionado. El disco de un nodo es 1,6 veces el ancho de su camino.
- Con marcas pendientes, Trazar no muestra ni el imán ni el fantasma. El clic en el último punto sigue confirmando (CA-H140-6), sin anuncio.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (autorrevisión; falta la independiente) · Commit: `32e952be7` · Archivos: los 6 de «Archivos» y su test
- Arquitectura: `Game` solo reenvía la entrada y dibuja; no envía órdenes ni nombra la geometría de la simulación.
- TDD: `41a343393` (test) antes de `4490aebec` (piezas). `a7d9aa49a` y `af8820c64` son dibujo y cableado sin test; las piezas estaban ahí y se sacaron al fallar la prueba de arquitectura.
- Encontrado por las pruebas y arreglado: geometría en `Game`, y una clave de texto creada desde una variable.
- `RoadEditMarksDrawing.cs` tiene 317 líneas (orientativo, 300), con la capa anidada que solo usa él. Sin hallazgos abiertos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
