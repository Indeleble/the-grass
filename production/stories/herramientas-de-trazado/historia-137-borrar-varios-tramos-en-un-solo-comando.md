# Historia 137: Borrar varios tramos en un solo comando, todos o ninguno

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-27) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: regla 15, «borrar un nodo»; previa r865, N1 y N2
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 4 y 15; `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 11 y «Estados y transiciones» · **ADR**: ADR-0003 (aprobado); ADR-0016 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **APIs de Godot**: ninguna
> **Cambia la simulación**: sí (comando nuevo).

## Diseño
Lo que el jugador confirma es un conjunto de tramos rayados, así que se envía **un comando con la lista de tramos** (`roads.delete_segments`, `DeleteSegmentsCommand`), no uno por marca. Borrar un nodo de extremo o de unión es borrar los tramos que llegan a él: la herramienta los pone en la lista (133) y la simulación no necesita un comando de nodo. Así el resultado no depende del orden de las marcas ni de cómo cambie el grado de un nodo a mitad.
`roads.delete_segment` y `roads.dismantle` se quedan como están (los usan los mods).

## Criterios de aceptación
- [x] CA-H137-1: con la lista de los tres tramos de una unión, los tres se eliminan como con `DeleteSegment` (lo terminado queda `Dismantled`; lo que no, `Cancelled` con su orden). Cada vecino que compartía bordes o unión se rehace sin ellos: cancela como mucho una orden y pide como mucho una (se cuentan las creadas y las canceladas). Ningún tramo de la lista pide orden.
- [x] CA-H137-2 (todo o nada): si uno de la lista no cumple `RoadEliminations.CanEnd` (`Dismantling`, pasarela terminada también si está `BeingReplaced`, u orden que no se puede soltar), se rechaza con `not_editable`; si uno no existe o está en estado final, con `no_such_target`. Si hay de los dos, gana `no_such_target` esté donde esté. En todos los casos red, órdenes y hash no cambian.
- [x] CA-H137-3 (en reemplazo): un tramo `BeingReplaced` que no es pasarela se elimina y su obra nueva se cancela. Da los mismos estados, órdenes y hash con la lista {viejo} y con {viejo, obra nueva}. Con solo la obra nueva, esta se cancela y el viejo vuelve a `Built` (o a `Cut`), como hoy.
- [x] CA-H137-3b (obra con id menor que el viejo): se monta con `RoadNetwork.Split` sobre el viejo en reemplazo. Con las dos partes y la obra en la lista, las partes quedan `Dismantled` y la obra `Cancelled`, sin excepción. Con una sola parte, la otra vuelve a `Built` (o a `Cut`).
- [x] CA-H137-4: `CheckShape` rechaza una lista sin asignar (`default`), vacía, con un id 0 (uno negativo no se puede construir: lo impide `RoadSectionId`), con repetidos o sin ordenar de menor a mayor. (Que dos órdenes de marcado den el mismo comando lo prueba CA-H133-7.)
- [x] CA-H137-5: una lista de un solo tramo deja la misma red y las mismas órdenes que `DeleteSegmentCommand`.
- [x] CA-H137-6: ida y vuelta del códec, comparada elemento a elemento, con 1 y con 3 tramos (la igualdad del `record` no mira dentro de la lista); un id de 0 o menos en el flujo da `InvalidDataException`. `roads.delete_segments` sale en el registro de comandos de la partida, con códec y manejador.
- [x] CA-H137-7: mismo hash en dos ejecuciones y tras guardar y cargar.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` La regla 15 dice qué pasa con dos ramas y con una unión, no con un extremo: borrar un extremo borra su único tramo (lo aplica la 133).
- `[PREGUNTA: aplicada la recomendada]` La dependencia de la 079 era solo por compartir la carpeta de tests: ningún criterio usa su código y sus reclamos (r888) no tocan estos archivos. Se puede desarrollar ya.

## Archivos (6)
Sexto, aprobado al arreglar la previa (m1): `src/Simulation/Roads/CancelRoadHandler.cs`, que pasa a usar `EndAll`.
`src/Simulation/Roads/EditRoadCommands.cs`, `EditRoadCodecs.cs`, `DeleteSegmentsHandler.cs` (nuevo: `EditRoadHandlers.cs` ya pasa de 300 líneas), `src/Simulation/Session/SessionRoads.cs` y `EditRoadHandlers.cs` (`RoadEliminations.EndAll`, compartido por los tres borrados; no cambia su comportamiento).
Tests: `tests/Simulation.Tests/Roads/DeleteSegmentsTests.cs` y `DeleteSegmentsNeighboursTests.cs` (nuevos; el segundo, sobre la partida montada, con encargos y taludes reales), `EditRoadGame.cs` (el montaje que estaba dentro de `EditRoadTests`) y `CutUnfinishedRoadGame.cs`. Fijan la lista de comandos y hay que ampliarlos: `Roads/EditRoadTests.cs`, `Session/GameSessionTests.cs`, `Session/SessionRoadsTests.cs`.
El identificador `roads.delete_segments` lo añade la principal al glosario.

## Fuera de alcance
Unir lo que queda (143); borrar un nodo de dos ramas (138, épica `edicion-de-caminos`).

## Dependencias
Ninguna sin cerrar.

## Rendimiento
Sin impacto esperado: es un comando del jugador, no corre en cada tick.

## Evidencias
**Fallo inicial** (2026-12-27): dos pasos, con firmas que compilan y no hacen nada.
1. Comando sin registrar. `dotnet test tests/Simulation.Tests --filter "…Register_DeclaresTheFiveCommands|…Build_ClosesTheRegistryAndGivesEveryCommandACodec|…RequireCodecs_WithoutThoseOfRoads…"`: 3 fallos. `Assert.Equal() Failure: Collections differ at index 18 · Expected: "roads.delete_segments" · Actual: "roads.dismantle"`; `Assert.Contains() Failure · Not found: "'roads.delete_segments'"`.
2. Registrado, con forma, códec y manejador vacíos. `--filter "FullyQualifiedName~DeleteSegments"`: fallan todos menos los dos casos de `CheckShape` que se aceptan. `Expected: Dismantled · Actual: Built` (CA-1); `Assert.False() Failure` en `outcome.Applied` (CA-2); `Expected: Dismantled · Actual: BeingReplaced` (CA-3 y 3b); `CheckShape` acepta las siete listas malas (CA-4); hash distinto del de `DeleteSegment` (CA-5); la lista leída está sin asignar (CA-6); `Assert.Single() Failure: The collection contained 4 items` (CA-7).
**Verde final** (2026-12-27, sobre `1fd3e9d3`):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Simulation 10.536 pasan (6 omitidos), Presentation 2.619 pasan, 0 fallan. Build sin warnings; `dotnet format --verify-no-changes` sin cambios.
- Lentas en Release: `Roads` 26, `Session` 33 y `SimCli` 27 pasan, 0 fallan. `SimCli` falló entera la primera vez y pasó al repetirla después de compilar `tools/SimCli` en Release, sin cambiar código.
- SimCli Release, semilla 1, día 1: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, los de la línea base (SimCli no envía este comando).
- Criterios: CA-1 `…TheThreeOfAJunction…`, `…TheOneThatStaysAsksAgainOnce`, `…TheSectionAsksAgainOnce`; CA-2 `…WithOneThatCannotEnd…`, `…WithOneThatIsNotThere…`; CA-3 `…OneBeingReplaced…` (dos), `…OnlyTheNewWorks…`; CA-3b `…BothPartsOfTheOldOne…`, `…OnePartOfTheOldOne…`; CA-4 `CheckShape_…`; CA-5 `…IsTheSameAsDeleteSegment` (dos); CA-6 `Codec_…`, `Register_DeclaresTheFiveCommands`, `Build_…` y `RequireCodecs_…` de `Session`; CA-7 `…RepeatedOrSavedAndLoaded…`.
- Deuda: EXACTA, TD-465 (filas muertas al borrar), por tocar `EditRoadHandlers.cs`: ya tiene destino, caminos 035; el comando nuevo deja las mismas filas que los borrados de hoy. De las de CARPETA, ningún disparador cumplido por esta historia.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (autorrevisión; falta la independiente) · Archivos: los cinco de producción y los de test
1. Arreglado (`1fd3e9d3`): el borrado de uno, de varios y de un camino repetían el mismo cuerpo; ahora comparten `RoadEliminations.EndAll`.

Arreglos de la previa (2026-12-27):
- m1 (`970d586a`): `CancelRoadHandler` usa `RoadEliminations.EndAll`.
- m2 (`ea7e43c0`): test con dos tramos de la unión borrados y dos vecinos que rehacer. Es cobertura de un comportamiento que ya había, así que no tiene fallo inicial.
- Verde sobre `970d586a`: `Roads` rápidas en Debug 1.317 pasan (6 omitidos); lentas en Release 29 pasan.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
