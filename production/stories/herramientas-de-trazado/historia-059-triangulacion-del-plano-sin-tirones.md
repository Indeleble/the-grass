# Historia 059: La triangulación del plano no produce tirones en trazos largos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
> **Rama**: sesion/r478-caminos-059
> **Capa**: Presentación
> **Tipo**: Lógica (medida con test) + UI
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: hallazgo m5 de la previa de la 040 (`production/informes/revisiones/previa-r464-caminos-040.md`) y medida de la sesión r464: en un plano de 600 m (1858 vértices) el corte de las piezas tarda 2,5 ms por clic, pero la triangulación tarda **160 ms y se hace dos veces por clic**, unos 320 ms de tirón. La causa es que `EarCutting.ShortestEar` recorre todo el contorno de la pieza por cada triángulo que saca (coste cuadrático en los vértices de la pieza).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), requisitos de rendimiento del plano; ADR-0016 (aprobado) D6 (presupuesto por clic) y ADR-0017 D9.
**Ensamblado**: Presentation (y Game para el uso).

## Criterios de aceptación
- [ ] CA-H059-1: buscar la «oreja» más corta no recorre todo el contorno por cada triángulo (por ejemplo, con una lista de candidatas que se actualiza solo en los vecinos del triángulo cortado). Test de equivalencia: sobre los trazos del test de propiedad de la 040 (semilla fija), la malla resultante cubre la misma área, sin solapes, con los mismos triángulos (o el mismo conjunto, si el desempate lo exige explícito y determinista).
- [ ] CA-H059-2: la malla de una pieza se guarda mientras su geometría no cambie: un clic que cambia una pieza no vuelve a triangular las demás, y el plano no se triangula dos veces por clic. Test: contador de triangulaciones por pieza en un trazo de varias piezas.
- [ ] CA-H059-3: medida (en `Slow` si pasa de 10 s): el mismo plano de 600 m (1858 vértices) tarda por clic **menos de lo que fija `data/` para el presupuesto del plano** (el valor sale de ADR-0016 D6; la historia no inventa el número: si falta en `data/`, `[PREGUNTA]`). La medida inicial de 160 ms por triangulación queda en la ficha como línea base.
- [ ] CA-H059-4: sin reservar memoria por fotograma al dibujar; la reconstrucción solo ocurre al cambiar la versión del plano (se conserva CA-H040-4).

## Archivos
Producción: 3 (a recontar contra `main`).
- src/Presentation/Tools/PlanPieceMesh.cs (búsqueda de orejas y caché por pieza)
- src/Presentation/Tools/PlanMarkModel.cs (no triangular dos veces)
- src/Game/Tools/PlanDrawing.cs (usar la malla guardada)

## Fuera de alcance
Hilos: si hace falta mover la triangulación fuera del hilo principal, es otra historia (propuesta en el informe de la 059).

## Dependencias
- Depende de: 040 integrada. En serie con la 058 por `PlanMarkModel.cs`.

## Evidencias
### Fallo inicial
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMeshCacheTests|FullyQualifiedName~PlanTriangulationSpeedTests" -m:1`, con la firma `PlanMeshCache` sin caché (cuenta todas las piezas y llama a `PlanPieceMesh.Of`) y el corte de la 040 sin tocar:
- `TheSamePieces_WithOtherClasses_AreNotTriangulatedAgain` (CA-2): `Assert.Equal()` línea 26: esperado 5, real 10.
- `OneChangedPiece_IsTheOnlyOneTriangulatedAgain` (CA-2): `Assert.Equal()` línea 50: esperado 6, real 10.
- `TheWholePlanOf600M_IsTriangulatedWithinTheBudget` (CA-1/3): `Assert.True()`: `86,86 ms for 1340 vertices, over 2 ms`.
- `AClickOnThePlanOf600M_IsTriangulatedWithinTheBudget` (CA-3): `Assert.True()`: `89,28 ms per click, over 2 ms`.
- `GridStrokes_AreCutIntoTheSameEars_AsStory040` (CA-1) pasa: es la red de equivalencia contra una copia del corte de la 040 (el oráculo), no puede fallar antes del cambio.

**Línea base:** 160 ms por triangulación, dos por clic (sesión r464, plano de 600 m, 6 piezas, 1858 vértices, prueba temporal descartada). El plano del test es una reconstrucción (zigzag de 4 lados de 150 m con giros de 30° y un cruce en el primero, aristas a 1 m): 5 piezas, 1340 vértices, 87 ms por triangulación.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
