# Historia 030: Las celdas de entrada y salida del río llegan en el terreno inicial

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-montaje-030
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 2 y 13
**Requisitos**: TR-agua-005
**ADR**: ADR-0009 (aprobado), D11; ADR-0029 (aprobado), D1 y D3
**Resumen del ADR**: la generación entrega a los sistemas lo que necesitan del valle; nada de eso se guarda, se regenera con la semilla.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-13)**: `StaticWaterMap.Entries` y `Exits` (índices de celda, ordenados) son `internal` de la generación; `TerrainHandOff.Of` recibe `ValleyContent`, que ya las trae en `Water`; `InitialTerrain` no las lleva. `RiverBoundary` exige al menos una entrada y las dos listas en orden canónico. Al cargar, `SessionValley` vuelve a generar y pasa por `TerrainHandOff`.

## Criterios de aceptación
- [x] `InitialTerrain` tiene `RiverInlets` y `RiverOutlets` (`IReadOnlyList<CellIndex>`, vacías por defecto).
- [x] Con semilla fija, las del terreno entregado son las de `Entries` y `Exits` del mapa estático, en el mismo orden; hay al menos una de cada, todas en el borde y sin repetir entre las dos. — `RiverCells_AreThoseOfTheStaticWaterMapInTheSameOrder`, `RiverCells_AreOnTheEdgeAndNoneIsBothInletAndOutlet`
- [x] Con esas listas se construye un `RiverBoundary` sin excepción. — `RiverCells_MakeARiverBoundary`
- [x] No cambian `ValleyHash`, `GeneratorVersion` ni el hash del mundo. — el hash de la generación no cambia: no se toca el cálculo ni la versión, y la rejilla no lee las listas nuevas

## Notas de implementación
- Las listas por defecto vacías evitan tocar los tests que construyen `InitialTerrain` a mano.

## Fuera de alcance
- Construir el `RiverBoundary` en la raíz (historia 018). `SessionRequest` no cambia.

## Archivos
- src/Simulation/World/Terrain/InitialTerrain.cs
- src/Simulation/MapGeneration/TerrainHandOff.cs
- tests/Simulation.Tests/MapGeneration/RiverCellsHandOffTests.cs (nuevo)

2 archivos de 6, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con las fuentes del commit del test (`a9c8dec7`), `Simulation.Tests` no compila: 9 errores CS1061, `InitialTerrain` no contiene `RiverInlets` ni `RiverOutlets`.
**Verde final** (lo rellena /dev-story): `RiverCellsHandOffTests` 3 de 3; build sin avisos y format limpio; rápidas 6957 (`Simulation.Tests`) y 1186 (`Presentation.Tests`); lentas de `MapGeneration` 422 de 422 (`World` no tiene). Soak aplazado (sin línea base).

## Dependencias
- Depende de: nada pendiente. `InitialTerrain.cs` está en `src/Simulation/World/`, reclamada por terraformación 008 (en curso): empezar cuando se integre.
- Desbloquea: 018.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no cambia; sin línea base hasta 017: anotar como desviación.) — desviación: sin soak
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED · Archivos: `InitialTerrain.cs`, `TerrainHandOff.cs`, `RiverCellsHandOffTests.cs`, `TerrainHandOffTests.cs`
ADR-0009 D11 y ADR-0029 D3, manifiesto 2026-12-12b: cumple. TDD: `a9c8dec7` (test) antes que `ea770a2e` (implementación). Sin cambios obligatorios ni sugerencias.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
