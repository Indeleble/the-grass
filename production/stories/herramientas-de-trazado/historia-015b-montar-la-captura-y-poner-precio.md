# Historia 015b: Montar la captura desde la réplica y poner precio al plano

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 015a)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-015b
> **Sesión**: Opus (lectores compartidos con la simulación)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Origen**: segunda mitad de la [015](historia-015-captura-del-mundo-para-un-plano-de-caminos.md).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7 (copia de los trozos que toca el plano más un margen, reutilizados por versión) y D8 (el evaluador es el mismo que usa `BuildRoadHandler`); ADR-0010 (aprobado) D4 y D8.
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01
**Ensamblado**: Simulation (lector de tierras) y Presentation (montar la captura) · **APIs de Godot**: Ninguna

**Comprobado en el código (2026-12-16)**: `RoadPlanEvaluator` pide `IRoadEarthworksReader`, que hoy solo implementa `RoadWorkOrders` (terraformación) sobre el estado; `ViewMirror` replica capas por trozo (`MirrorLayer`) y lanza si llega una capa que no replica.

## Criterios de aceptación
- [ ] CA-H015b-1 (ADR-0016 D8, criterio 1): GIVEN un mundo con caminos y un plano de caminos de seguir el terreno THEN `RoadPlanEvaluator` da la misma `PlanEvaluation` y la misma huella con los lectores de la captura que con `RoadStateReaders` del mismo paso.
- [ ] CA-H015b-2: la captura se monta en el hilo principal con los trozos de relieve y columna que toca el plano más el margen, reutiliza los de la captura anterior cuya versión no cambió y lleva el paso de la publicación de la que sale.
- [ ] CA-H015b-3: la herramienta declara en `ViewInterest.ToolRegionChunks` los trozos del plano más el margen; sin herramienta abierta, la región queda vacía.
- [ ] CA-H015b-4: la evaluación no lee agua: el suelo entra solo por la cota y la columna, y ninguna clase de parte cambia por que haya agua sobre las celdas (ver la pregunta aplicada en 015a).
- [ ] CA-H015b-5: un trozo que el plano necesita y aún no se ha publicado da error de consulta (validez desconocida), no una evaluación con datos que faltan.
- [ ] CA-H015b-6 (deuda de la revisión de 014b): GIVEN la región [3], después [] y otra vez [3] antes de la siguiente publicación THEN la captura sigue teniendo la columna del trozo 3 (la vista la conserva) y no se queda sin coste.

## Archivos
Producción: 4, con tope de 5.
- src/Simulation/Preview/CaptureEarthworksReader.cs (nuevo)
- src/Simulation/World/Terraforming/RoadWorkOrders.cs (existe: separar la evaluación pura de la confirmación, si hace falta para reutilizarla sobre la captura)
- src/Presentation/Tools/CaptureBuilder.cs (nuevo: monta la captura y declara la región)
- src/Presentation/Tools/ColumnRegionMirror.cs (nuevo: réplica de la columna de la región)
- tests/Simulation.Tests/Preview/CaptureEarthworksReaderTests.cs y tests/Presentation.Tests/Tools/CaptureBuilderTests.cs (nuevos; no cuentan)

Si reutilizar la evaluación de terraformación sobre la captura pide tocar más de un archivo de `World/Terraforming/`, se para y esa extracción pasa a una historia propia antes.

## Fuera de alcance
Planos de terreno, muros y acequias; la medida del objetivo de 100 ms (con 018b, en el valle).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 015a; 012 y 014b (hechas).
- Desbloquea: 016.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
