# Historia 016: Vegetación de arranque

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r3-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 8
**Pruebas**: `pruebas.md` de generación, CA-11a, CA-11b, CA-11c, CA-11j y CA-11l
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D6, D10 (aprobado)
**Resumen del ADR**: selección global ordenada por H de la clave y entrega en orden canónico.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: azar por clave; orden canónico.
- Prohibido: forzar una especie no viable.
- Límite: parte de los 5 s.

## Criterios de aceptación
- [x] CA-11a y CA-11b: especie viable y dentro de los dos discos. (`EveryPlant_IsOfASpeciesViable…`, `EveryPlant_IsInTheDisc…`)
- [x] CA-11c y CA-11j: especie de mayor madera hasta cumplir madera y leña, sin pasar los topes. (`Plants_AreOfTheSpeciesOfMostTimber…`, `WithOneSpecies_…`, `Caps_AreNeverPassed`)
- [x] CA-11l: plantas adultas. (`EveryPlant_IsAnAdult…`: edad dentro del rango de colocación, que los datos hacen adulto)

## Notas de implementación
- Usa el contrato provisional de especies (historia 004).

## Fuera de alcance
- Dispersas, ribera y nopalera (017).

## Archivos
- src/Simulation/MapGeneration/GeneratedPlant.cs
- src/Simulation/MapGeneration/PlantViability.cs
- src/Simulation/MapGeneration/StarterVegetation.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/StarterVegetationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `StarterVegetationTests` en Release con `NotImplementedException` de `StarterVegetation.Place`.
**Verde final** (lo rellena /dev-story): `StarterVegetationTests` en Release 10 de 10; `dotnet format --verify-no-changes` limpio. Soak aplazado.

## Decisiones propias
1. La viabilidad usa el contrato provisional: sustrato de la capa y banda de distancia a cauce y charca. La parte de fertilidad de F4 (`f_suelo`) no está en el contrato; la lista de sustratos hace su papel.
2. `[PREGUNTA: aplicada la recomendada]` Ninguna planta en el cauce, la charca ni su conexión, ni en el rellano y su franja de fundido (ADR-0009 D10 lo dice de la nopalera; se aplica a todas).
3. El `factor_calendario` entra en `VegetationCatalogue` (lo da el tiempo, no `data/` del mapa); solo multiplica la leña.
4. El tope de densidad es una media sobre la zona de arranque (los dos discos).
5. Propósito de azar nuevo `mapgen.starter_plants`.
6. La distancia al agua se calcula una vez para todo el mapa, en enteros (Meijster), para esta historia y la 017.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: GeneratedPlant, PlantViability, StarterVegetation, MapGenerator, MapGenerationStep, MapSkeleton
1. La transformada de distancias recorre 4 M de celdas — Consecuencia: parte de los 5 s — Propuesta: medir en la 022.
2. El contrato de especies no trae `distancia_min_m` ni fertilidad — Consecuencia: las plantas de arranque pueden quedar en celdas contiguas — Propuesta: deuda (disparador: épica de vegetación).

## Dependencias
- Depende de: historias 004 y 014
- Desbloquea: historia 017

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-12 · **Criterios**: 3 de 3 · **Desviaciones**: sin soak (no hay línea base; decisión del usuario del 2026-12-04) · **Evidencias**: `StarterVegetationTests`; build y format limpios; tests sobre `6371e8c7`, 7632 de 7634 (1 omitido; el único fallo, el presupuesto de tiempo del azar, pasa solo)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (arriba); TD-418 y TD-421 · **Captura**: N/A
## Decisiones fuera del diseño
- Las de «Decisiones propias» (la 1 y las 3 a 6 sin marca) · se quedan como `[PREGUNTA: aplicada la recomendada]`, 2026-12-12.
