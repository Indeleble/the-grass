# Historia 031: Dividir un tramo usa la cota del perfil

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Hecha (2026-12-26) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo M2 (medio) de `2026-12-19-caminos-revision-independiente.md` (r357): `EditRoadHandlers.cs:262` y `:280-293` (`SplitSectionHandler.HeightAt` interpola linealmente entre las cotas de los dos nodos sea cual sea `ProfileMode`); la construcción ya usa la cota del perfil (`RoadTerraformingRequest.cs:92-93`, `RoadPlanElevation.ImposedByTheNetwork`, `TerrainFollowingProfile.cs:427-447`). Es TD-480.
> **Especificación**: `caminos` (aprobada), perfil y edición · **ADR**: ADR-0001

## Criterios de aceptación
- [x] CA-H031-1: en un tramo «seguir el terreno», dividirlo crea el nodo a la cota del perfil en ese punto; en rasante fija, a la cota lineal (sin cambio).
- [x] CA-H031-2 (test sustituido): `EditRoadTests.cs:374-382` (`SplitSection_TheNodeTakesTheHeightOfTheSectionThere`), que hoy exige la cota lineal sobre un tramo `FollowTerrain`, se reescribe para exigir la del perfil en ese modo y la lineal en rasante fija.
- [x] CA-H031-3 (reescrito tras la revisión previa, regla 3 de `caminos` `especificacion.md:92-95`: el suavizado del perfil a `longitud_suavizado_m` = 8 m cuenta dentro de `ajuste_terreno_max_m` = 0,5 m): escenario del informe, tramo de 40 m con extremos a la misma cota. (a) Sobre un lomo triangular de 3 m el nodo nace a la cota del perfil, ~2,4 m (rango 2–3 m, CA-H031-1), ya no 3 m bajo el suelo; ahí el propio tramo existente queda ~0,6 m bajo la cresta y saldría `terrain_adjustment`, así que no se exige «sin ajuste». (b) Sobre una cresta plana de 8 m, que el propio tramo puede seguir, dividir en ella y unir un camino nuevo al nodo no da `terrain_adjustment` ni excava 3 m (`SplitSection_AtTheCrestOfARidge_…`). El defecto del informe queda cerrado.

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
- Revisión previa (`previa-r387-caminos-031.md`, 3 menores) cerrada: m1 TD-481 sigue abierta: dividir añade una llamada que recalcula el perfil entero; medir cuando se trate TD-481 (esta historia solo cierra TD-480; el registro de deuda lo cambia la principal); m2 CA-H031-3 reescrito arriba; m3 `SessionFixture.Terrain` muestrea el centro de la celda y usa `GridResolve.CellSizeMm`, y el test de sesión pone el pico en 33 000 (centro de celda).

## Dependencias
Depende de: 011 (hecha). Registro: `hallazgos-abiertos.md` (r357). Cierra TD-480 (reapuntar).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
