# Historia 005: Comando «construir acequia» y su manejador, con obra al instante

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH2 y OH9
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1112-acequia-trazar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1109: trazo sin caras, de la revisión de la 004)

## Contexto
**Origen**: plan del MVP sin colonos (D129, 2026-12-17: la obra se construye al instante) y decisión del usuario del 2026-12-23. Con este comando la acequia existe en la rejilla: sus caras tienen fila y el agua las recibe por el puerto de la 002.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 2, 3 (radio mínimo, ocupación, sin acequia bajo camino de tierra) y 10; caso límite 14 (dos acequias no comparten cara); `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 27 (un solo comando por plano, se rechaza entero).
**Pruebas**: CA-01, CA-02 (con la 002), CA-05 (rechazo), CA-07, CA-33 (ya cubierto por la rejilla: se comprueba), CA-42.
**Requisitos**: TR-ohid-001, TR-trazado-009, TR-trazado-012.
**ADR**: ADR-0020 (aprobado), D2 (el comando lleva trazo, tipo, pendiente, soleras fijadas y lista de caras; el manejador resuelve con la misma función y rechaza si no coincide; rechaza radios bajo el mínimo y trazos que se tocan a sí mismos) y pautas; ADR-0003 (aprobado), comandos; ADR-0016 (aprobado), D3.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- `BuildRoadCommands.cs`, `BuildRoadCodecs.cs` y `BuildRoadHandler.cs` (`src/Simulation/Roads/`) son el modelo de comando con trazo, codificación y manejador.
- `GridResolve.ResolveChannel` ya da los fallos `OutsideMap`, `FaceHasChannel` (también si el trazo vuelve a pasar por una cara) y `FaceOccupied` según un `IFaceReader` (`src/Simulation/Geometry/ChannelChain.cs:15`); no hay ninguna implementación fuera de los tests.
- `TerrainEdit.ChannelPlacement` pone las filas (`TerrainEditor.cs:34`) y la rejilla deriva la ocupación de la celda baja y el bloqueo de columna (`FaceChannels.Locks`/`TakesUp`; `TerrainEditor.cs:234` ya rechaza cambiar una columna bloqueada).
- La rejilla no sabe dónde hay camino: lo sabe la red de caminos (`RoadFootprints.cs`, `IRoadNetworkReader`).

## Criterios de aceptación
- [ ] `BuildDitchCommand` (trazo canónico, id del tipo, pendiente, soleras fijadas, lista de caras) con su codificación de ida y vuelta. Test antes (aserción que falla: el codec devuelve otro trazo tras ida y vuelta).
- [ ] El manejador resuelve el trazo con `GridResolve.ResolveChannel` y un `IFaceReader` propio (`DitchFaceUse`: `Channel` si la cara ya tiene fila; `Occupied` si una de sus dos celdas está bajo la huella de un camino de tierra; una pasarela no ocupa). Rechaza, con su id de `DitchReasons` y sin cambiar nada: lista de caras distinta de la resuelta; tipo desconocido; un arco con radio menor que `min_ditch_curve_radius_m` del tipo (comparación entera de cuerda y flecha, sin raíz); fuera del mapa; cara con canal (también la del propio trazo); celda con camino (CA-07); demasiado honda (CA-05, con la 003) `[PREGUNTA: CA-05 aprobado dice «el tramo se rechaza y los anteriores se conservan»; esta ficha rechaza el trazo entero porque un comando es atómico (regla 27 de la extensión). No se ha tocado CA-05: la principal decide con el usuario (/propagate-design-change) si CA-05 pasa a «rechazo entero» o si el comando admite trazos parciales]`.
- [ ] Un trazo que no cruza ninguna cara (no sale de su celda) se resuelve sin fallo y con la cadena vacía: el manejador lo rechaza con su id de `DitchReasons` (`ditch_without_faces` `[PREGUNTA: aplicada la recomendada: nombre del id]`) y sin cambiar nada; `Ditches.Add` lanzaría `ArgumentException`. Test antes: de (5100, 5100) a (5900, 5900) mm se rechaza.
- [ ] El manejador rechaza antes de resolver, cada caso con su id de `DitchReasons` y sin cambiar nada, lo que si no saldría como excepción: la pendiente negativa (`ditch_negative_slope`; lanzarían `DitchBed` y `Ditches.Add`) y cualquier solera fijada (`ditch_fixed_beds_unsupported`; `DitchBed` lanza `NotSupportedException`), todas mientras `DitchBed` no las admita `[PREGUNTA: aplicada la recomendada: nombres de los ids]`. Test antes: una pendiente de −3/1000 y un trazo con una solera fijada se rechazan.
- [ ] Aceptado: añade la acequia al registro (004) y aplica en el mismo paso un `TerrainEdit.ChannelPlacement` con, por cara, el ancho del tipo, la solera de la 003, el largo `L_k`, apertura 1000 y sin conducto. Las cotas de las celdas no cambian (CA-01). Si el editor de la rejilla no puede aplicarlo, se rechaza todo y el registro no cambia.
- [ ] CA-33 con una acequia del comando: la celda baja de cada cara queda ocupada para sembrar y edificar y las dos columnas bloqueadas para la terraformación (lo hace la rejilla; aquí solo el test).
- [ ] CA-42 (parte del comando): un trazo con rectas y arco da una sola acequia con la suma de largos = T.
- [ ] El manejador (no `IsWellFormed` de `TerrainEditor`, que hoy solo exige `LengthMm > 0`) rechaza caras de canal con largo de menos de 5 mm, que `ChannelQuantisation.LengthCm` rechazaría más tarde con `ArgumentOutOfRangeException` al llegar al agua (hallazgo de la 002). Test antes: un trazo con una cara de 4 mm se rechaza con su id de `DitchReasons` y sin cambiar nada; una de 5 mm se acepta. El umbral viene de la cuantización (5 mm = media cm, constante universal de la conversión), no de `data/`. Se hace en el manejador: con `DitchReasons.cs` ya son 5 archivos de producción y `TerrainEditor.cs` sería el 6.º.
- [ ] Mismo resultado con dos comandos en el mismo paso en cualquier orden de llegada (orden canónico de la cola); el segundo que pide una cara ya tomada se rechaza.

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/HydraulicWorks/BuildDitchCommands.cs (nuevo)
- src/Simulation/HydraulicWorks/BuildDitchCodecs.cs (nuevo)
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs (nuevo)
- src/Simulation/HydraulicWorks/DitchFaceUse.cs (nuevo)
- src/Simulation/HydraulicWorks/DitchReasons.cs (existe desde la 003: los ids de los rechazos nuevos)
Tests: `tests/Simulation.Tests/HydraulicWorks/` (nuevos). El registro en la raíz de composición es de la 006.

## Fuera de alcance
- **Tierra excavada** (regla 4, CA-08): el volumen de la 003 se calcula pero no se deja como montón `[PREGUNTA: aplicada la recomendada: el montón de tierra junto a la acequia va en la primera historia después de lo jugable mínimo, con la regla del acopio de terraformación; es pilar 3 («nada desaparece») y el usuario debe decir si lo quiere ya]`.
- Bajo agua (regla 5): con obra al instante se construye también si la celda de arranque tiene agua (no se excava la celda: es una cara) `[PREGUNTA: aplicada la recomendada: la espera «Bajo agua» llega con la obra con colonos]`.
- Demoler, compuertas, conductos, empalme como nodo de unión con agua (OH11, sin medir).

## Deuda
- `comprobar-deuda.ps1` en la fase 2 con estos archivos y con `src/Simulation/Roads/` (lectura).

## Qué cambia en el hash, la huella y el soak
Cambia con acequias; sin montar en la raíz hasta la 006. Sin soak aquí.

## Dependencias
- Depende de: 001, 003, 004.
- Desbloquea: 006, 014.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~BuildDitchTests"`, con solo las firmas; fallan todos los casos por aserción:
- `Codec_ReadsBackWhatItWrites`: `Assert.Equal() Failure: Collections differ` (el codec devuelve otro trazo, el que va de (0,0) a (1,0)).
- Los de rechazo (`Build_AnUnknownType_IsRejected`, …): `Assert.NotEqual() Failure: Expected: Not ReasonCode { Id = 0 }` (no hay id de rechazo).
- Los de aceptación (`Build_AStraightDitch_RegistersItAndDigsItsFaces`, …): `Assert.True() Failure: Expected: True, Actual: False` (no se aplica nada).
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Con la 006.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
