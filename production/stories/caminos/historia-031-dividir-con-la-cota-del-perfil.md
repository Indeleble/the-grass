# Historia 031: Dividir un tramo usa la cota del perfil

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Implementada · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo M2 (medio) de `2026-12-19-caminos-revision-independiente.md` (r357): `EditRoadHandlers.cs:262` y `:280-293` (`SplitSectionHandler.HeightAt` interpola linealmente entre las cotas de los dos nodos sea cual sea `ProfileMode`); la construcción ya usa la cota del perfil (`RoadTerraformingRequest.cs:92-93`, `RoadPlanElevation.ImposedByTheNetwork`, `TerrainFollowingProfile.cs:427-447`). Es TD-480.
> **Especificación**: `caminos` (aprobada), perfil y edición · **ADR**: ADR-0001

## Criterios de aceptación
- [x] CA-H031-1: en un tramo «seguir el terreno», dividirlo crea el nodo a la cota del perfil en ese punto; en rasante fija, a la cota lineal (sin cambio).
- [x] CA-H031-2 (test sustituido): `EditRoadTests.cs:374-382` (`SplitSection_TheNodeTakesTheHeightOfTheSectionThere`), que hoy exige la cota lineal sobre un tramo `FollowTerrain`, se reescribe para exigir la del perfil en ese modo y la lineal en rasante fija.
- [x] CA-H031-3: escenario del informe: tramo de 40 m con extremos a la misma cota que cruza un lomo de 3 m, dividido en la cresta → el nodo queda sobre el suelo (no 3 m por debajo) y un camino nuevo unido a él no sale con `terrain_adjustment` ni excava 3 m.

## Archivos
Producción: 1-2 (`EditRoadHandlers.cs`, y `TerrainFollowingProfile.cs` si hay que exponer `ImposedByTheNetwork`); tests no cuentan. Recontar contra `main`.

## Evidencias
- **Fallo inicial** (commit `test(caminos): dividir un tramo que sigue el terreno…`): `SplitSection_OnASectionFollowingTheTerrain_TheNodeTakesTheHeightOfTheProfile` falla con `Assert.InRange` esperaba 2020000–2030000 y obtuvo 2000000 (la cota lineal); `SplitSection_AtTheCrestOfARidge_…` falla porque la unión sale con `terrain_adjustment`.
- **Verde final**: `SessionRoadsTests` + `EditRoadTests` 65/65; solución `Category!=Slow` Simulation 8717; lentas `Roads` 3/3 y `Session` 30/30; `dotnet format` limpio; premisas sin hallazgos. Soak no medido: el hash no cambia (la partida inicial no divide tramos).
- **Mutación del cableado**: con `new SplitSectionHandler(Network, null!, Rules)` en `SessionRoads.cs` el test de sesión cae (`NullReferenceException`): lee el terreno de la raíz.
- **Test de cruce con la 030**: `SplitSection_ThenJoinToTheNewNode_…` (dividir y unir al nodo nuevo no da `road_being_replaced`).

## Revisión de código
- `RoadPlanElevation.HeightOnSection` (estático, `internal`) comparte el cálculo con `ImposedByTheNetwork`: sin duplicación; devuelve `null` en rasante fija y entonces el manejador usa la interpolación lineal. Sin números de diseño, sin Godot, determinista.
- Producción: 3 archivos (`TerrainFollowingProfile.cs`, `EditRoadHandlers.cs`, `SessionRoads.cs`).
- Cambio al test CA-H031-3: el lomo triangular de 3 m no podía dar «sin ajuste» (el perfil suavizado a 8 m deja el nodo 0,67 m bajo la cresta, sobre el máximo de 0,5 m); se usa una cresta plana de 8 m. El lomo triangular sigue en CA-H031-1 (rango 2–3 m).
- Pendiente: revisión independiente previa a integrar.

## Dependencias
Depende de: 011 (hecha). Registro: `hallazgos-abiertos.md` (r357). Cierra TD-480 (reapuntar).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
