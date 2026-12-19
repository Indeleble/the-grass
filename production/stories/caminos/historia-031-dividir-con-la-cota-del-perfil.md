# Historia 031: Dividir un tramo usa la cota del perfil

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Lista · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo M2 (medio) de `2026-12-19-caminos-revision-independiente.md` (r357): `EditRoadHandlers.cs:262` y `:280-293` (`SplitSectionHandler.HeightAt` interpola linealmente entre las cotas de los dos nodos sea cual sea `ProfileMode`); la construcción ya usa la cota del perfil (`RoadTerraformingRequest.cs:92-93`, `RoadPlanElevation.ImposedByTheNetwork`, `TerrainFollowingProfile.cs:427-447`). Es TD-480.
> **Especificación**: `caminos` (aprobada), perfil y edición · **ADR**: ADR-0001

## Criterios de aceptación
- [ ] CA-H031-1: en un tramo «seguir el terreno», dividirlo crea el nodo a la cota del perfil en ese punto; en rasante fija, a la cota lineal (sin cambio).
- [ ] CA-H031-2 (test sustituido): `EditRoadTests.cs:374-382` (`SplitSection_TheNodeTakesTheHeightOfTheSectionThere`), que hoy exige la cota lineal sobre un tramo `FollowTerrain`, se reescribe para exigir la del perfil en ese modo y la lineal en rasante fija.
- [ ] CA-H031-3: escenario del informe: tramo de 40 m con extremos a la misma cota que cruza un lomo de 3 m, dividido en la cresta → el nodo queda sobre el suelo (no 3 m por debajo) y un camino nuevo unido a él no sale con `terrain_adjustment` ni excava 3 m.

## Archivos
Producción: 1-2 (`EditRoadHandlers.cs`, y `TerrainFollowingProfile.cs` si hay que exponer `ImposedByTheNetwork`); tests no cuentan. Recontar contra `main`.

## Dependencias
Depende de: 011 (hecha). Registro: `hallazgos-abiertos.md` (r357). Cierra TD-480 (reapuntar).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
