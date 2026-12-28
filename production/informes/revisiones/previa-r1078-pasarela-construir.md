# Revisión previa: `sesion/r1078-pasarela-construir` (caminos 029c-3 y 029g)

Revisión independiente de solo lectura (r1079), 2026-12-28. Diff `main...sesion/r1078-pasarela-construir`, `a840838f7..63b2b8fe6` (9 commits, 12 archivos, 7 de producción contando los dos `tools.po`).
Leído, no ejecutado: esta sesión no ha compilado ni pasado pruebas; los resultados y el hash son los que anota la rama.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (commits de texto y tests sobre `63b2b8fe6`): H1, H2 y H3 cerrados como proponen; clases tocadas en verde según la sesión. Lo que sigue es la primera revisión.

La lógica de las dos historias es correcta. Lo abierto es menor: un texto, un test intermitente y una línea en blanco. Los tres caben en la vía corta.

## Filtro sin modelo
- `comprobar-premisas.ps1` (Roads): sin hallazgos. `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas. `validar-docs.ps1`: 0 errores.
- `comprobar-deuda.ps1 -Rama`: EXACTA TD-465 (historia caminos 035), TD-495 y TD-502 (esfuerzo M; la 010d-1 recoge TD-502). Ajenas al cambio, como dice la ficha.
- Test antes que implementación en las dos historias. Árbol limpio. Se fusiona con `main` (`0e9947e41`) sin conflictos (`git merge-tree`).

## Hallazgos

### H1 (menor): el texto de `junction_on_crossing` no describe el cruce de dos pasarelas
`data/locale/es/tools.po` y `data/locale/en/tools.po`, clave `tools.reason.junction_on_crossing`
- Escenario: hay una pasarela y el jugador traza otra que la cruza. Sale «Un camino solo puede unirse a una pasarela en sus extremos», y el jugador ni traza un camino ni quiere unir nada. La regla 9 lo dice aparte: «Una pasarela no pasa sobre otra pasarela».
- El propio comentario de la clave cubre los dos casos («A road or a footbridge that meets a footbridge away from its ends»); el texto, solo uno.
- Arreglo: un texto que valga para los dos, sin código nuevo. Propuesta: «Una pasarela solo se puede cruzar o unir por sus extremos» / «A footbridge can only be met at its ends». Cambia también la tabla de la ficha 029g y `FootbridgeReasonTextsTests.cs`.

### H2 (menor): `AttachedColumnTests` mide asignaciones sin la sonda y ya ha fallado
`tests/Simulation.Tests/Entities/AttachedColumnTests.cs:287` (`AddAndCompact_WithColumnsInSteadyState_DoNotAllocate`)
- No es una regresión probable de la rama: no toca `src/Simulation/Entities` y el test pasa solo (26 de 26, según la ficha). La ficha no anota los bytes.
- Es el caso de TD-189: calienta con una sola pasada y mide diez, así que una recompilación del JIT con la máquina cargada puede sumar bytes. TD-189 nombra este archivo entre los ocho que miden a su manera, y su remedio es pasar a la sonda el archivo que falle.
- **No conviene anotarlo en `tests/suite-de-regresion.md`:** esa lista es de tests apartados o con `Slow`, y este se puede arreglar.
- Arreglo: `AllocationProbe.SteadyStateBytes(10, _ => ReplaceEveryOtherRow(table))` y esperar 0; unas 5 líneas. Hay que reclamar el archivo. La principal añade el dato a TD-189, que sigue abierta por los demás.
- Es la deuda solucionable pendiente que cuenta la cabecera.

### H3 (menor): doble línea en blanco
`tests/Simulation.Tests/Roads/FootbridgeBuildPiersTests.cs:129`. La dejó `1f7a74750`; `dotnet format` no la avisa.

## Lo que se pedía mirar
1. **Pasarela terminada: la vista previa la da por construible y la orden la rechaza. No es un defecto de esta rama.**
   - El criterio pide rechazar la orden con `NotEditable`, y lo cumple. `Validate` mira si el tramo es editable antes que la huella, así que el motivo que llega es el correcto.
   - Ya pasaba con un tramo sustituyéndose o desmantelándose: `MoveNodeHandler.Preview` nunca ha mirado si es editable.
   - Ningún jugador lo ve: en `src/`, a `Preview` solo la llama `Validate`. La herramienta de mover es herramientas 132, aplazada y bloqueada, entre otras cosas, por el puerto de esa vista previa.
   - Sí será un defecto cuando exista la herramienta, y la 132 no lo recoge: ver «Para la principal».
2. **Texto al cruzar otra pasarela:** H1.
3. **`NetworkAsBuilt.cs`: correcto que siga sin pilares para lo añadido.** Los pilares de la red solo los lee `DecksOverReasonsOf` (`FootbridgePlan.cs:295`), al que se llega desde `ReasonsOf`. Sobre esa red solo se llama a `RequestsInPlaceOf`, que saca piezas y órdenes. El comentario nuevo es cierto. Quien evalúe motivos sobre esa red tendrá que darle los pilares; el comentario ya lo avisa.
4. **`AttachedColumnTests`:** H2.

## Comprobado sin defecto
- **Construir:** los pilares se calculan antes de tocar la red y van en el orden de las piezas, igual que `built.Road` y `asked`; el `Zip` no los descoloca. Una pasarela con más de dos paradas no es construible, así que no hay un tablero en varias piezas con los pilares repetidos.
- **Mover:** los tramos del nodo son los primeros del plano, luego el pilar `i` es del tramo `i`. Los vecinos que solo rehacen su orden conservan su id y sus pilares. Se calculan sobre la red sin los tramos movidos, como la vista previa.
- **Otros sitios que crean tramos:** `Split` rechaza las pasarelas y `NodeMerge.AreAlike` las excluye. Ninguno pierde pilares.
- **`RoadsBefore` y `SharesANode`:** quitados sin dejar usos. Los dos casos de `FootbridgeCrossingTests` guardan ahora los pilares, como hace la orden; mantienen su sentido.
- **Pilares guardados sin datos:** un tablero sin pilares no bloquea caminos. Hoy no se alcanza: sin sus reglas, `BuildRoadHandler` rechaza la pasarela (`UnknownType`).
- **Textos:** los 9 códigos tienen clave en los dos idiomas, y el test los nombra uno a uno. `WoodCost` y `WaterDepthNote` quedan fuera, como pide la ficha.
- **Hash:** sin cambio según la ficha (`d0dd847bbbbb5eac`); concuerda, porque la partida aún no monta las reglas de la pasarela.
- **`PlanTriangulationSpeedTests`** (156 ms frente a 100 ms): mide tiempo de reloj y pasó al repetirlo. La rama no toca la triangulación. La cubre la batería completa.

## No solucionable ahora, con destino
- `NotEditable` en la vista previa de mover: herramientas 132 (falta escribir el criterio, abajo).
- `SessionRoads.cs:91` no pasa los obstáculos a `MoveNodeHandler`: montaje 031a, criterio ya escrito (P2).

## Para la principal (fuera de esta rama)
- **Herramientas 132, criterio nuevo:** «mover el nodo de una pasarela terminada o cortada, o de un tramo que se está sustituyendo o desmantelando, sale no construible con su motivo en la vista previa, y no se envía la orden».
- **`hallazgos-abiertos.md`:** al integrar, m7 (CA-H010d-R1) queda cerrado por la 029c-3; m9 (R2) sigue abierto en la 010d-2.
- **Decisión del usuario ya marcada en la ficha:** una pasarela terminada no se mueve. Con obra al instante toda pasarela nace terminada, así que en el MVP no se podrá mover ninguna.
