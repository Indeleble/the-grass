# Historia 015b-2: El lector de movimiento de tierras de la captura

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 015a y 015b-1; 023 Hecha). /story-readiness del 2026-12-18 contra `main` en 10f30d6c: criterios, enlaces y 4 archivos nuevos en `src/Simulation/Preview/` en orden
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-015b-2
> **Sesión**: Opus (lectores compartidos con la simulación)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: parte 2 de 3 de la [015b](historia-015b-montar-la-captura-y-poner-precio.md).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D8 (el evaluador es el mismo que usa `BuildRoadHandler`).
**Versión del ADR**: ADR-0016 2026-12-02
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-H015b-1 (ADR-0016 D8, criterio 1): GIVEN un mundo con caminos y un plano de caminos de seguir el terreno THEN `RoadPlanEvaluator` da la misma `PlanEvaluation` y la misma huella con los lectores de la captura que con `RoadStateReaders` del mismo paso.
- [ ] CA-H015b2-1: lo mismo con, por separado: una celda con `NoBuilding`, una columna bloqueada por un canal, un encargo ajeno sin terminar sobre la huella, un muro en pie junto a una excavación y un acopio bajo la huella. Cada caso da el mismo código o los mismos tramos que sobre el estado.
- [ ] CA-H015b-4: la evaluación no lee agua: el suelo entra solo por la cota y la columna, y ninguna clase de parte cambia por que haya agua sobre las celdas (ver la pregunta aplicada en 015a).

## Notas de implementación
- Parámetros de terraformación y sustratos entran por el constructor, ya cargados; no se leen de `data/` aquí.
- Si la tasación llama a un miembro de `ITerrainReader` que la captura no ofrece, se para: se amplía 022 o se abre otra historia de publicación.

## Archivos
Producción: 4, con tope de 5.
- src/Simulation/Preview/CaptureEarthworksReader.cs (nuevo)
- src/Simulation/Preview/CaptureWorkOrderSites.cs (nuevo: encargos y muros sobre lo publicado)
- src/Simulation/Preview/CaptureStores.cs (nuevo: acopios bajo la huella y previsión)
- src/Simulation/Preview/CaptureReaders.cs (de 015a: ofrece `Earthworks`)
- tests/Simulation.Tests/Preview/CaptureEarthworksReaderTests.cs (nuevo; no cuenta)

## Fuera de alcance
Montar la captura desde la réplica (015b-3); planos de terreno, muros y acequias.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 015a y 015b-1 (023 Hecha). Toca `CaptureReaders.cs` de 015a: en serie después de ella. Hash y soak: ninguno.
- Desbloquea: 015b-3 y 021b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
