# Historia 022: El valle a partir del contenido, listo para la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r49-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobado), regla 9
**Requisitos**: TR-partida-002, TR-mapa-001
**ADR**: ADR-0029 (aprobado), D1, D2, D3; ADR-0009 (aprobado), D1, D11; ADR-0012 (aprobado), D13; ADR-0024 (aprobado), D2
**Resumen del ADR**: generar el valle es construcción, no comandos; la carga lo regenera desde la cabecera antes de aplicar lo guardado.
**Versión del ADR**: ADR-0029 2026-12-12 · ADR-0009 2026-12-01
**Decisión**: D15 del 2026-12-12: el montaje recibe el terreno ya hecho.
**Ensamblado**: Simulation (`src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-12)**: `MapGenerator.Create(purposes, bankFlatWidthM, strata, plants)` y `TerrainHandOff.Of` existen, pero solo los tests los montan (`ValleySeeds.Generate`, con sustratos, espesor y factor escritos a mano). `bankFlatWidthM` es `min_node_spacing_m`, cuyo registro `RoadLimitParameters` está en `src/Content/MapGenerationRules.cs`, que `Simulation` no ve. El espesor de la capa (`espesor_capa_m`) no está en `data/`. El factor de calendario sale de `new Calendar(…, days_per_season, …).Factor`.

## Criterios de aceptación
- [x] CA-MON022-1: con el contenido real, semilla y tamaño, una sola pieza de `Session` devuelve el `InitialTerrain` del valle; ningún valor de la generación está escrito en el código (sustratos, espesor, especies, factor de calendario y ancho de orilla salen del contenido). — `Valley_IsThatOfTheSameDataMountedByHand`, `ASizeThatIsNotOffered_IsRejected`
- [x] CA-MON022-2: el hash del valle es el mismo que el de `ValleySeeds.Generate` con los mismos datos; misma semilla, mismo hash; otra semilla, otro. — `Valley_IsThatOfTheSameDataMountedByHand`, `SameSeed_SameHash_AndAnotherSeed_Another`
- [x] CA-MON022-3: informa del avance y atiende la cancelación del generador. — `Generation_ReportsItsProgressUpToReady`, `Generation_HeedsCancellation`
- [x] CA-MON022-4: el `InitialTerrain` devuelto se puede pasar a `GameSession.Build` y el mundo da un paso. — `TheTerrain_MountsAWorldThatRunsAStep`

## Notas de implementación
- Sirve a la creación (023) y a la carga (011): es el único sitio que sabe montar un `MapGenerator`.
- Los propósitos de azar de la generación (`MapGenRollPurposes`) entran en el registro que valida la raíz (D3, paso 2); la pieza recibe el registro, no crea otro.
- `[PREGUNTA: aplicada la recomendada: `RoadLimitParameters` pasa a `Simulation` (como `MapGenerationData`), en un commit de refactor aparte]`
- El espesor de la capa es de terraformación: se usa su tabla, no se añade uno provisional.
- `src/Simulation/MapGeneration/` puede estar reclamada por una sesión de generación: comprobarlo antes.

## Fuera de alcance
- El asentamiento del agua (generación 021), la instantánea del terreno de ADR-0012 D6 y el orquestador (023).

## Archivos
- src/Simulation/Session/SessionValley.cs (nuevo)
- src/Simulation/MapGeneration/RoadLimitParameters.cs (nuevo; movido desde Content)
- src/Content/MapGenerationRules.cs
- src/Simulation/Session/GameSession.cs
- tests/Simulation.Tests/Session/SessionValleyTests.cs (nuevo)
- tests/Simulation.Tests/Content/MapGenerationRulesTests.cs (`using` del refactor)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~SessionValleyTests"` con solo las firmas: 6 de 6 fallan (`Valley_IsThatOfTheSameDataMountedByHand`, `SameSeed_SameHash_AndAnotherSeed_Another`, `Generation_ReportsItsProgressUpToReady`, `Generation_HeedsCancellation`, `ASizeThatIsNotOffered_IsRejected`, `TheTerrain_MountsAWorldThatRunsAStep`).
`System.NotImplementedException ... at GameSession.ValidatePurposes()`; `Con error: 6, Superado: 0, Total: 6`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: 1119 + 7050 superados, 0 fallan, 1 omitido; build sin warnings y `dotnet format --verify-no-changes` en verde.
**Commits**: refactor (`RoadLimitParameters` a `Simulation`) → test → feat.

## Decisiones propias
1. La pieza es `SessionValley.Generate(ValleyRequest, progreso, cancelación)` y devuelve el `InitialTerrain` junto con el `GeneratedMap` (de ahí sale el hash).
2. `GameSession.ValidatePurposes()` (público) da el registro de propósitos a quien genera antes de montar; incluye los de `MapGenRollPurposes`.
3. La semilla se pasa ya normalizada: la pieza no la normaliza (lo hará la creación, 023).

## Desviaciones
- Sin `/soak-test`: no hay línea base hasta montaje 017.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED · Archivos: SessionValley, GameSession, RoadLimitParameters, MapGenerationRules

## Dependencias
- Depende de: montaje 004, 010a; terraformación 001 (espesor de la capa en `data/`; pide permiso para `data/world/terraforming/` y `src/Simulation/World/Terraforming/`).
- Desbloquea: 011, 023.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
