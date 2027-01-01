# Historia 046: Sin escalón en los bordes del tablero

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Arreglo de**: diagnostico/esquina-pasarela-2027-01-01.md
> **Estado**: En curso
> **Rama**: sesion/r1372-pasarelas-046
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: M · **Cambia la simulación**: sí
> **Versión del manifiesto**: 2027-01-01
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 (aprobado) D4
> **Última actualización**: 2027-01-01

## Contexto
En el extremo alto de una pasarela en ladera la tierra llega al tablero en el eje, pero no en los bordes de su ancho (captura `11-a`). Solo se rellenan las celdas a menos de una celda del nodo; las de al lado solo se excavan (`src/Simulation/Roads/AccessRamp.cs:104-107`). Cuentas, sin la franja del camino: hasta 0,19 m en el borde con la pasarela alineada con la rejilla y 0,34 m en oblicuo con un 10 % de caída lateral (máximos). `FootbridgeAsDrawnTests.cs:157` y `:168` miden solo el eje.

**Visto en las capturas de la 045 (2027-01-01):** una rendija oscura y fina entre camino y tablero, sobre todo en el extremo alto en ladera (`evidencias/caminos-045/04-…-rendija-…` y `02-…-rendija-…`). No se sabe si viene del escalón o de la subida de 10 mm: CA-H046-4 lo mira.

## Criterios de aceptación
- [ ] CA-H046-1: test antes: con la altura de `default_footbridge_end_height_m`, la tierra queda a 0,05 m o menos del tablero también en los dos bordes de su ancho, al 10, 20 y 26 %, alineada y en oblicuo. Si el talud no lo permite, se demuestra con cifras.
- [ ] CA-H046-2: la tierra no sobrepasa el tablero en ningún punto.
- [ ] CA-H046-3: no se construyen menos pasarelas con un camino por extremo que antes.
- [ ] CA-H046-4: captura del extremo alto, revisada por el usuario.

## Archivos (recontar antes de empezar)
`src/Simulation/Roads/AccessRamp.cs` y, si hace falta, `RoadPlanElevation.cs`.

## Dependencias
043 (Implementada). En serie con 042d.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
```
dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FootbridgeAsDrawnTests.OnAHillside_TheGroundReachesBothBorders" -m:1
OnAHillside_TheGroundReachesBothBordersOfTheDrawnDeck (10, 20 y 26 %, sin y con caida lateral): 5 de 5 fallan
fall 1000, across 1000: 96 faults: a step of 0,175 m at the higher end, 750 mm across
fall 2600, across 0:    80 faults: a step of 0,221 m at the higher end, -750 mm across
```
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
