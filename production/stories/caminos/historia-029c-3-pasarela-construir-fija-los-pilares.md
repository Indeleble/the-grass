# Historia 029c-3: Pasarela: construir fija los pilares y el plano lee los fijados

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Bloqueada (espera a la 029c-2)
> **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: S
> **Origen**: [029c](historia-029c-pasarela-pilares-en-el-tramo.md), partida el 2026-12-25.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 D10, ADR-0003 (aprobados)

## Criterios de aceptación
- [ ] Al confirmar con `roads.build` un plano con pasarela, su tramo guarda pilares iguales a los de `RoadPlanEvaluator.PiersOf`. Casos de CA-62g (9,00 m y 9,01 m) y CA-62i.
- [ ] GIVEN un camino y después una pasarela que lo cruza WHEN se borra el camino THEN los pilares no cambian.
- [ ] CA-62k tras borrarlo: un camino por la celda de un pilar guardado no es construible (`crosses_pier`); uno por la celda donde caería el recalculado, sí.
- [ ] Partir el camino de debajo sigue sin moverlos.
- [ ] La vista previa con la captura y el comando dan la misma huella.
- [ ] Mover un nodo de una pasarela sin empezar (`MoveNodeHandler`, que retira el tramo y añade otro) deja en el tramo nuevo los pilares de su trazo nuevo, no una lista vacía. Test antes.

## Archivos (3)
`src/Simulation/Roads/BuildRoadHandler.cs`, `FootbridgePlan.cs` (`RoadsBefore` deja de usarse para las pasarelas de la red), `EditRoadHandlers.cs`.

## Dependencias
029c-2. En serie por `BuildRoadHandler.cs` con 029d-2 y 010d-1.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
