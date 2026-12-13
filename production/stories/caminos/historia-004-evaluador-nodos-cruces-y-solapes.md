# Historia 004: Evaluador: nodos, cruces y solapes

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r78-caminos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 1 y 5
**Pruebas**: `pruebas.md` (en borrador), CA-01, CA-02, CA-05, CA-05b, CA-05c, CA-05d, CA-18
**Requisitos**: TR-cam-008, TR-trazado-010
**ADR**: ADR-0016 — Geometría compartida (aprobado), D7, D8
**Resumen del ADR**: `IPlanEvaluator` puro con interfaces de lectura; motivos estables y huella.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo lectura; mismo resultado en vista previa y manejador.
- Prohibido: leer el agua del momento.
- Límite: coste proporcional a los trozos tocados.

## Criterios de aceptación
- [ ] CA-01 y CA-02: cruce en X y unión en T crean un nodo compartido.
- [ ] CA-05 y CA-05b: separación mínima entre nodos y desvío al nodo cercano, marcado como ajustado.
- [ ] CA-05c y CA-18: reutiliza un paralelo cercano; un solape es no construible con su motivo.
- [ ] CA-05d: anillo de dos nodos no, de tres sí.
- [ ] El evaluador no puede escribir en la red (TD-204): `IRoadNetworkReader` solo tiene consultas y entra en `IWorldReaders`; el test de arquitectura `tests/Simulation.Tests/Architecture/ReadOnlyReadersTests.cs` (nuevo) falla si una interfaz de lectura de `Preview` tiene métodos que devuelven `void` o propiedades con `set`, o si un evaluador convierte `world` a una clase concreta.

## Notas de implementación
- Los motivos son IDs en inglés (ADR-0026); la lista se documenta en el informe.
- Usa `AxisQueries` y `Predicates`; el enganche sin imán es de este evaluador.
- `IWorldReaders` es hoy una interfaz marcador vacía: esta historia le añade el lector de la red (`IRoadNetworkReader Roads { get; }`), que implementan el estado y la captura (`geometria-compartida/historia-015`, bloqueada; los tests usan un lector de prueba).

## Fuera de alcance
- 005: forma y límites de las uniones. 006–007: alturas.

## Archivos
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadPlanTopology.cs
- src/Simulation/Roads/IRoadNetworkReader.cs
- src/Simulation/Roads/RoadPlanReasons.cs
- src/Simulation/Preview/IWorldReaders.cs
- tests/Simulation.Tests/Roads/RoadPlanTopologyTests.cs
- tests/Simulation.Tests/Architecture/ReadOnlyReadersTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~RoadPlanTopologyTests|FullyQualifiedName~ReadOnlyReadersTests"` — 14 de 14 tests de `RoadPlanTopologyTests` y `WorldReaders_ExposeTheRoadNetworkReader` fallan:
```
Con error ...RoadPlanTopologyTests.Plan_CrossingASection_SharesAnXNodeWithIt — System.NotImplementedException : The method or operation is not implemented.
Con error ...RoadPlanTopologyTests.Ring_OfTwoNodes_IsNotBuildable — System.NotImplementedException : TheGrass.Simulation.Roads.RoadPlanRules
Con error ...ReadOnlyReadersTests.WorldReaders_ExposeTheRoadNetworkReader — Assert.NotNull() Failure: Value is null
```
Las reglas de lectura (interfaces que escriben, conversión del mundo a una clase) pasan ya con sus fixtures: comprueban el propio test.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-001-tipos-de-camino-en-datos.md; historia-003-la-red-como-estado.md; production/stories/geometria-compartida/historia-009-punto-del-eje-mas-cercano.md; production/stories/geometria-compartida/historia-013-evaluador-evaluacion-y-huella.md
- Desbloquea: historias 005 a 010 y 017 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
