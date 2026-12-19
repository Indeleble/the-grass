# Historia 030: Una unión sobre un tramo en reemplazo se rechaza

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Lista · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo M1 (medio) de `2026-12-19-caminos-revision-independiente.md` (r357): `RoadPlanEvaluator.cs:240-246` (`CutsOfUnfinishedRoads` solo rechaza ConfirmedNotStarted, UnderConstruction y Blocked); `RoadNetwork.cs:230-252` (`Split` copia a las partes el estado y el sustituto); `RoadNetwork.cs:197-209` (`EndReplacementsBy` pasa a Replaced todo lo que espera a ese sustituto).
> **Especificación**: `caminos` (aprobada), D78 (la T solo sobre lo terminado y estable) · **ADR**: ADR-0001

## Criterios de aceptación
- [ ] CA-H030-1: trazar un camino C que cruza o une por la mitad un tramo En reemplazo (A–B movido a B', con A–B' como sustituto) da una razón No construible con código (`unfinished_road` o uno propio en `RoadPlanReasons.cs`); no se llega a partir el tramo.
- [ ] CA-H030-2: el test del escenario del informe (mover B, trazar C sobre A–B, construir) deja de producir una T huérfana: antes del arreglo el camino C queda sin unión al terminar la obra; ahora el plan se rechaza.
- [ ] CA-H030-3: cruzar o unir un tramo terminado y estable sigue siendo construible (sin cambio).
`[PREGUNTA: aplicada la recomendada: rechazar la unión (como D78) en lugar de pasarla al sustituto, que obligaría a rehacer el plano de W]`

## Archivos
Producción: 1-2 (`RoadPlanEvaluator.cs` y, si el código es propio, `RoadPlanReasons.cs`); texto del motivo en `data/locale` si es nuevo; test en `BuildRoadTests.cs`. Recontar contra `main`.

## Dependencias
Depende de: 004, 010b-3, 011 (hechas). Registro: `hallazgos-abiertos.md` (r357).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
