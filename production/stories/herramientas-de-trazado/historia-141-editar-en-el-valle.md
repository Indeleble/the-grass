# Historia 141: En el valle: clic, resaltado, Supr y lo marcado rayado

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-27) · **Capa**: Presentación · **Tipo**: UI · **Estimación**: M
> **Origen**: r417 H4 (pantalla de Editar)
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 15 y Requisitos visuales · **ADR**: ADR-0017 (aprobado); ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Game · **Visible**: sí.

## Criterios de aceptación
- [x] CA-H141-1: con Editar elegido, lo que hay bajo el cursor sobre un camino construido se resalta (solo contorno), y el clic lo selecciona (relleno y contorno): se distinguen sin color.
- [x] CA-H141-2: Supr deja lo seleccionado rayado en diagonal; si no se puede borrar, el motivo aparece junto al cursor, en inglés y en español. Con el camino entero seleccionado, el texto dice que se borra por tramos y que otro clic elige el tramo.
- [x] CA-H141-3: sin herramienta, o en Trazar, no se ve resaltado ni selección de Editar.
- [x] CA-H141-4: lo rayado se ve con Caminos en cualquier subherramienta y, tenue, con Terreno; sin herramienta, no (regla 7). Lo que está en cola se ve también sin herramienta (regla 8).
- [x] CA-H141-5: Intro en Editar no hace nada todavía: el nodo publica la petición de confirmar y nadie la escucha hasta la 142. En esta historia no se puede enviar ningún borrado (el botón Confirmar tampoco: CA-H145-3).
- [x] CA-H141-6: capturas (resaltado, seleccionado, marcado, motivo, rayado tenue) revisadas por el usuario. **Aceptadas por el usuario el 2026-12-27** (02, 09, 07, 14 y 10).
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
| `10-en-cola-sin-herramienta` | CA-4: dos borrados en cola, sin herramienta, cada tramo con su texto (en inglés) |
| `11-en-motivo-camino-entero`, `12-en-trazar-con-marcas` | CA-2 y CA-7 en inglés, de cerca: el camino entero relleno (el ramal no) y el rayado |
| `13-motivo-junto-al-panel` | CA-2: con el cursor junto al panel, el motivo se lee entero por encima |
| `14-pendiente-en-varios-tramos` | CA-4: con Terreno, «pendiente» en cada tramo marcado |

- **Las 10, 11 y 12 necesitaron un parche temporal** (sin commit y ya retirado): enviaba el borrado con Intro, porque en esta historia no se puede enviar ninguno, y forzaba el inglés, porque el juego toma el idioma del sistema.
- CA-5: con un tramo marcado, Intro y el botón Confirmar no envían nada; la marca sigue ahí.
- **«No se puede borrar» no se puede provocar hoy en el juego**, ni con el parche: no hay ningún tipo de camino que sea pasarela en `data/`, y un camino de tierra se borra al instante, sin pasar por «en desmontaje». Lo cubre `RoadEditInputTests.Delete_OnWhatCannotBeErased_SaysWhy`; se podrá ver cuando se construyan pasarelas.
- No probado en el juego: Supr e Intro con un campo de texto con el teclado; y que una ladera tape el texto «En cola» (m2). Con el diálogo de descartar abierto, Supr no marca nada e Intro responde al diálogo.
- Las capturas 01, 03, 04, 05 y 06 son anteriores a los arreglos de la revisión, que no cambian lo que enseñan (no llevan motivo y la 05 solo tiene un tramo marcado). Las 02 y 07 a 14 son del código de `63f5d7f8e` (10 a 12, más el parche).

**Arreglos de la revisión** (`previa-r924-141.md`): M1, confirmado en el juego: el panel tapaba la mitad del motivo; ahora va en una capa por encima y con fondo negro, porque sin él se mezclaba con los textos de los botones. m1: el margen del fondo deja sitio al contorno. m2: el terreno tapa el texto «En cola». m3: un texto por tramo. m4: historia 141b. m5: capturas repetidas.

**Fallo inicial** (`41a343393`, solo firmas): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadShapePieces" -m:1` — 7 fallan y 1 pasa, por aserción: `Assert.Equal() Failure: Values differ`, `Assert.Single() Failure: The collection was empty`. El primer commit de la historia, el dibujo, es anterior a este test.

**Verde final tras los arreglos** (`63f5d7f8e`): el de la historia 141b.

**Verde final** (`32e952be7`): build sin avisos y formato correcto. Rápidas: `Presentation.Tests` 2825 pasan, 0 fallan. `Simulation.Tests` 10694 pasan, 1 omitida, 0 fallan, sobre `4490aebec`; el último commit solo toca `RoadEditNode.cs` y se repitieron las 506 de arquitectura. Lentas de `Presentation.Tests` en `Tools`, en Release: 4 pasan. Lentas de simulación y hash con río: no se pasan, no cambian ni la simulación ni `data/`.

## Decisiones propias
- El motivo sigue al cursor hasta que cambia aquello de lo que habla (historia 141b). No se sale de la ventana y lleva fondo negro.
- Con Terreno, lo marcado lleva además el texto «pendiente» en cada tramo (regla 7).
- Lo que está en cola va rayado sin contorno y con el texto «En cola» en cada tramo (regla 8); el terreno tapa las dos cosas.
- El resaltado lleva un borde oscuro, para que se vea sobre lo ya seleccionado. El disco de un nodo es 1,6 veces el ancho de su camino.
- Con marcas pendientes, Trazar no muestra ni el imán ni el fantasma. El clic en el último punto sigue confirmando (CA-H140-6), sin anuncio.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (autorrevisión; falta la independiente) · Commit: `32e952be7` · Archivos: los 6 de «Archivos» y su test
- Arquitectura: `Game` solo reenvía la entrada y dibuja; no envía órdenes ni nombra la geometría de la simulación.
- TDD: `41a343393` (test) antes de `4490aebec` (piezas). `a7d9aa49a` y `af8820c64` son dibujo y cableado sin test; las piezas estaban ahí y se sacaron al fallar la prueba de arquitectura.
- Encontrado por las pruebas y arreglado: geometría en `Game`, y una clave de texto creada desde una variable.
- Tras la revisión independiente (`previa-r924-141.md`, 6 hallazgos): arreglados todos, commits `e95addb37` y `63f5d7f8e`; falta el repaso.
- `RoadEditMarksDrawing.cs` tiene 332 líneas (orientativo, 300), con la capa anidada que solo usa él.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
