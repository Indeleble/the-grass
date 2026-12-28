# Historia 029c-1: Pasarela: la red guarda, guarda en disco y suma al hash los pilares

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: En curso · **Rama**: sesion/r1072-pasarela-tipo
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: [029c](historia-029c-pasarela-pilares-en-el-tramo.md), partida el 2026-12-25 (`RoadNetwork.Saving.cs` ya existe: eran más de 5 archivos).
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 D10, ADR-0012, ADR-0006 (aprobados)
> **Permiso**: el de `src/Simulation/Roads/`.

## Criterios de aceptación
- [ ] La red admite anotar en un tramo sus pilares (distancia, punto y celda) y los devuelve en el mismo orden; un tramo sin anotar no tiene ninguno.
- [ ] Dos redes que solo difieren en un pilar dan hash distinto.
- [ ] Guardar y cargar conserva los pilares; la versión de la sección `roads.network` sube a 2 y una de versión 1 carga sin pilares.
- [ ] Un guardado con un pilar fuera del mapa se rechaza sin cambiar la red.

## Archivos (3)
`src/Simulation/Roads/RoadSection.cs`, `RoadNetwork.cs`, `RoadNetwork.Saving.cs`.

## Notas (comprobado contra `63ec7d7e`, r796)
- El dato ya existe: `FootbridgePier(DistanceTenthMm, Point, Cell)` en `FootbridgePiers.cs`; se reutiliza, sin tipo nuevo.
- `StateVersion` es 1 y `ImportState` llama a `ThrowIfUnreadable(…, oldestReadable: 1)`: la lectura de pilares depende de la versión leída.
- Con la red sin tramos la exportación no gana bytes: el punto del día 1 12:00 no cambia (SimCli no traza caminos).
- Partir (`Split`) no reparte pilares y no hace falta: partir un tablero ya se rechaza (`EditRoadHandlers.cs:247`). Mover un nodo de un tablero sin empezar lo trata la [029c-3](historia-029c-3-pasarela-construir-fija-los-pilares.md).
- Deuda: TD-465 (filas muertas, `RoadNetwork.cs`) sigue en «Espera»; su disparador no es esta historia.

## Dependencias
Ninguna sin hacer.
**Series por archivo (cruce r796, con las fichas sin cerrar)**: `RoadNetwork.cs`: 032, 035, herramientas 052a y 080; `RoadNetwork.Saving.cs`: 032 y herramientas 052a.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (solo con las firmas `RememberPiers` y `PiersOf`): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FootbridgePierStorageTests"`, 16 de 16 fallan.
```
StateVersion_IsTwo: Assert.Equal() Failure: Values differ
RememberPiers_OutsideTheMap_IsRejectedAndChangesNothing: Assert.Throws() Failure: Exception type was not an exact match
PiersOf_GivesThemBackInTheOrderTheyWereGiven: System.NotImplementedException
```
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
