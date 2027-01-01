# Revisión previa: `sesion/r1082-pasarela-raiz` (montaje 031a)

Revisión independiente de solo lectura (r1083), 2026-12-28. Diff `main...sesion/r1082-pasarela-raiz`, `af7ff67e5..8abc14580` (6 commits, 7 archivos, 3 de producción).
Leído, no ejecutado: esta sesión no ha compilado ni pasado pruebas; los resultados y el hash son los que anota la rama.

Veredicto: APROBADA
Hallazgos abiertos: 0

**Repaso corto de la principal** (`9402d53a4`, `2cfb4cc33` sobre `8abc14580`: tests, un comentario y la ficha): H1, H2 y H3 cerrados como proponen; `SessionFootbridgeTests` 15/15 según la sesión. Lo que sigue es la primera revisión.
Deuda solucionable pendiente: 0

El código de producción es correcto: no he encontrado ningún defecto de lógica. Los tres hallazgos son menores (dos de tests, uno de textos), suman menos de 20 líneas y caben en la vía corta.

## Filtro sin modelo
- `comprobar-premisas.ps1` (Session): sin hallazgos. `comprobar-historia.ps1 -Ruta`: sin problemas.
- `comprobar-deuda.ps1 -Rama`: ninguna EXACTA; 9 de CARPETA (`Session`), de carga, mods y puertos. Ningún disparador se cumple con este cambio.
- Test antes que implementación (`af7ff67e5`, luego `f5ac2d40c`), con aserciones como fallo inicial. Árbol limpio.

## Hallazgos

### H1 (menor): los datos sin pasarela se han quedado sin test
`src/Simulation/Session/SessionRoadRules.cs:46-49`; `tests/Simulation.Tests/Session/SessionRoadNetworkTests.cs:84-99`
- `Rules_HaveNoFootbridges` se quita con razón: su premisa ya es falsa, y la longitud de suavizado que miraba sigue en `Rules_TakeTheSmoothingLengthAndTheTerrainAdjustmentFromTheMovementTable`.
- El test reescrito prueba `BuildRoadHandler` con unas reglas hechas a mano. Ningún test pasa por la rama `type < 0`, que es la que daría esas reglas a la partida.
- Escenario: un mod o un cambio de datos quita la marca `footbridge`. Si `FootbridgeOf` diera el tipo `-1` en vez de `null`, `CanBeJudged` dejaría de proteger y ningún test lo vería.
- Arreglo: un test con una copia de `data/` sin la marca en `types.jsonc` que espere `Rules.Footbridge` nulo. `ContentWith` ya hace la copia; solo hay que pasarle el archivo.
- Lo demás que se pierde es aceptable: el test antiguo comprobaba también que la orden rechazada no cambia el hash, y eso lo cubre para la misma cola `BuildRoadTests.Build_APlanThatIsNotBuildable_IsRejectedAndNothingChanges`.

### H2 (menor): el test de guardado no comprueba que la pasarela esté construida
`tests/Simulation.Tests/Session/SessionFootbridgeTests.cs`, `ABuiltFootbridge_SavedLoadedAndContinued_GivesTheSameHash`
- El criterio dice «con una pasarela construida». Hoy lo está: sin orden de tierras, `RoadWorkProgress` la termina en el mismo paso. El test no lo afirma.
- Escenario: cuando la obra deje de ser instantánea, el test guardará una pasarela a medias y seguirá en verde con el mismo nombre.
- Arreglo: `Assert.Equal(RoadSectionState.Built, …)` antes de guardar, como ya hace el test de la hierba.

### H3 (menor): dos textos que no dicen lo que hay
- `src/Simulation/Session/SessionRoadRules.cs:42`: «The first type marked as footbridge» sugiere que puede haber varios y que manda el orden. `RoadTypeValidator` (`src/Content/RoadTypeValidator.cs:40-45`) rechaza el contenido con dos marcas. Arreglo: decir que la validación admite uno como mucho.
- Ficha 031a, «Decisiones»: por lo mismo, la segunda `[PREGUNTA]` (el primero marcado) no es una decisión pendiente y sobra como pregunta. Y el hallazgo P1 ya no está «sin historia»: `main` tiene la montaje 048 desde `b62df1545`, posterior a la base de la rama.

## Lo que se pedía mirar
1. **Determinismo: correcto.** Las reglas salen de tablas ya cargadas, con conversión a enteros una sola vez al montar. No hay azar, reloj ni recorridos de colecciones sin orden. `RoadDecksByType` pregunta el tipo a la red y no guarda nada.
2. **Guardado y carga: correcto.** El montaje no añade estado. Los pilares ya van en el guardado de la red (versión 2) y en su hash. Las reglas y los obstáculos se rehacen de `data/` y de los acopios al cargar, por el mismo `Mount`. `_obstacles` pregunta a `Stockpiles` en cada consulta, así que ve los acopios cargados después de montar.
3. **Test quitado y test reescrito:** solo se pierde lo de H1.
4. **P3, edificios: de acuerdo con la decisión.** La captura no publica edificios (`CaptureReaders.cs:23`). Leerlos solo en las órdenes daría otra huella y el jugador vería `ResultChanged` sin motivo. En producción las dos fuentes responden hoy lo mismo, porque el puerto es `AbsentStockpileObstacles`. Límite: una partida montada con otro puerto (hoy, solo tests) tendría hierba que respeta el edificio y pasarela que no.
5. **Tipo de pasarela, el primero marcado: correcto,** porque como mucho hay uno (H3). El índice es el de la tabla, el mismo `TypeId` que usan los tramos.

## Comprobado sin defecto
- **Vista previa y orden:** mismas reglas (`RoadPlanning.Rules`) y mismo criterio de acopio; el test manda la huella de la captura con la orden.
- **`MoveNodeHandler`:** recibe la fuente. Sin ella, la huella del test no casaría y daría `ResultChanged`, no `NotBuildable`: el test distingue el fallo, y el caso sin acopio descarta otro motivo.
- **Los otros cinco manejadores:** partir, borrar y desmantelar no admiten una pasarela terminada, y cancelar no traza tableros. No necesitan la fuente.
- **Tasas:** `WorkRatesOf` es la misma para las reglas y para `RoadWorkProgress`. Los 7 valores de datos tienen su caso.
- **Hierba:** el tablero no ocupa la celda; sigue sin quitar luz, ya apuntado (fila PA2 de `epics/pasarelas.md`).
- **Hash sin pasarelas:** `d0dd847bbbbb5eac` a las 12:00 del día 1, sin cambio según la ficha; concuerda, porque el cambio no añade estado.

## No solucionable en esta rama, con destino
- **P1, acopio bajo una pasarela ya hecha:** montaje 048, escrita y a la espera de esta. Con las reglas montadas ya se puede dar por orden directa; el jugador no llega hasta herramientas 111.
- **Fuente de edificios:** falta el sistema. Disparador: la historia que sustituya `AbsentStockpileObstacles`, apuntado en la ficha y en `SessionRoads.cs:34-35`.
- **Madera sin reservar (TD-502):** caminos 010d-2, fuera del MVP.

## Para la principal
- Conviene integrar la 048 antes que herramientas 111, que es la que deja al jugador trazar pasarelas.
- `hallazgos-abiertos.md`: al integrar, P2 y P3 quedan cerrados por la 031a; P1 pasa a la 048.
- La rama no repitió la solución entera tras corregir los dos tests en rojo (pasó su clase, 12 de 12); lo cubre la batería completa. El soak corto está pendiente.
