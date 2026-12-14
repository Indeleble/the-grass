# Historia 015: La captura del mundo para evaluar un plano de caminos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 012, 013 y 014)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Sesión**: Opus (lectores compartidos con la simulación)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114 (vista previa).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 5; «Se valida la física, no el agua del momento»
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7 (`WorldCapture`: copia de los trozos que toca el plano más un margen, reutilizados por versión, y referencias a los objetos publicados; lleva el paso) y D8 (los lectores de la captura viven en `TheGrass.Simulation.Preview` y se prueban contra los del estado; el evaluador es el mismo que usa `BuildRoadHandler`).
**Ensamblado**: Simulation (lectores) y Presentation (montar la captura) · **APIs de Godot**: Ninguna

**Comprobado en el código (main, 2026-12-14)**: `RoadStateReaders` (lectores del estado) implementa `IWorldReaders` con red, terreno y movimiento de tierras; `RoadPlanEvaluator.Evaluate(plan, world, result)` es puro. No hay lectores sobre lo publicado.

## Criterios de aceptación
- [ ] CA-H015-1 (ADR-0016 D8, criterio 1): GIVEN un mundo con caminos y un plano de caminos de seguir el terreno THEN `RoadPlanEvaluator` da la misma `PlanEvaluation` y la misma huella con los lectores de la captura que con `RoadStateReaders` del mismo paso.
- [ ] CA-H015-2: la captura se monta en el hilo principal con los trozos de relieve y columna que toca el plano más el margen, reutiliza los de la captura anterior cuya versión no cambió y lleva el paso de la publicación de la que sale.
- [ ] CA-H015-3: la herramienta declara en `ViewInterest.ToolRegionChunks` los trozos del plano más el margen; sin herramienta abierta, la región queda vacía.
- [ ] CA-H015-4: la profundidad del agua de hoy llega solo como nota (lector de agua de la captura); ninguna clase de parte cambia con el agua.
- [ ] CA-H015-5: un trozo que el plano necesita y aún no se ha publicado da error de consulta (validez desconocida), no una evaluación con datos que faltan.

`[PREGUNTA: aplicada la recomendada: si los lectores y la captura pasan de 6 archivos, se parte en 015a (red y terreno) y 015b (movimiento de tierras y agua)]`

## Archivos
- src/Simulation/Preview/WorldCapture.cs (nuevo)
- src/Simulation/Preview/CaptureReaders.cs (nuevo: red y terreno)
- src/Simulation/Preview/CaptureEarthworksReader.cs (nuevo)
- src/Presentation/Tools/CaptureBuilder.cs (nuevo: monta la captura desde la réplica de la vista y declara la región)
- tests/Simulation.Tests/Preview/CaptureReadersTests.cs (nuevo)
- tests/Presentation.Tests/Tools/CaptureBuilderTests.cs (nuevo)

## Fuera de alcance
Planos de terreno, muros y acequias (cada uno con su evaluador); la medida del objetivo de 100 ms (con 017, en el valle).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 012, 013 y 014.
- Desbloquea: 016.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Lectores nuevos; el hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
