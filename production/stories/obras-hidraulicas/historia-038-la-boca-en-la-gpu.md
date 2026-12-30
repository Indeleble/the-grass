# Historia 038: La boca de la acequia en la GPU

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH3
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1168-boca-gpu
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1168: en curso)

## Contexto
**Origen**: el juego calcula el agua en la GPU, que hoy rechaza una solera por encima de la celda. Fuente: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §3.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 3 (boca) y regla 9.
**Pruebas**: CA-49 y CA-51, en la GPU.
**Requisitos**: TR-agua-015.
**ADR**: ADR-0020 (aprobado), D3 y nota del 2026-12-29 (palabra de cara); ADR-0001 (aprobado), D11 y D13.
**Ensamblados**: Simulation y WaterGpu · **APIs de Godot**: `RenderingDevice`, GLSL de cálculo

### Qué hay hoy (leído en el código)
- `GpuChannelRecords` empaqueta cada cara en una palabra de 16 bits de ancho y 16 de solera sin signo, y rechaza (`ThrowIfUnsupported`) la solera negativa o mayor de 65.535.
- `water_step.glsl` la lee en `move_channelled_face`.

## Criterios de aceptación
- [ ] La palabra de cara pasa a 8 bits de ancho (hasta 200 cm) y 24 de solera con signo, **sin memoria nueva**. Test antes en `GpuChannelRecordsTests` (aserción que falla: una fila de −7.000 unidades se rechaza). Ida y vuelta exacta con −50.000, −7.000, 0, 15.000 y 30.000 unidades y con anchos de 20 y 100 cm.
- [ ] 200 cm se acepta y 201 se rechaza; −8.388.608 y 8.388.607 unidades se aceptan, y una más allá se rechaza. Los rechazos llevan su mensaje.
- [ ] El fondo de la zanja que recibe la GPU es el de la 037: capacidad 0 en la celda del hueco.
- [ ] Caída y remanso, como en la gemela. Casos nuevos del arnés, con las condiciones de paridad de `channel-water-straight0`: `channel-water-mouth-out` (sale de un hueco de 1 m con 0,5 m de agua, hondo 0,6), `channel-water-mouth-dry` (hondo 0,3: 0 unidades en los dos solvers) y `channel-water-mouth-in` (cae a un hueco; después el hueco sube y remansa).
- [ ] Acequia más honda que el hueco (fila positiva, lo normal en un cauce poco hondo; revisión r1162): caso `channel-water-mouth-deep`, que sale de un hueco de 0,5 m con 5 cm de agua, hondo 0,6 m y 0,5 m de ancho. La primera fila vale +1.000 unidades; mismas condiciones de paridad, entra agua y quedan 0 unidades fuera de la acequia.
- [ ] Los casos de canal que ya existen no cambian su resultado.
- [ ] Revisión de `godot-shaders-specialist` antes de `Implementada`.

## Archivos
Producción: 2 (≤ 5).
- src/Simulation/Water/GpuChannelRecords.cs
- src/WaterGpu/water_step.glsl
Tests: `tests/Simulation.Tests/Water/GpuChannelRecordsTests.cs`; `tests/WaterGpu.Harness/ChannelWaterMaps.cs` y `ChannelWaterCases.cs`.

## Fuera de alcance
- El nivel que lee la vista ([012b](historia-012b-la-lamina-de-la-acequia-en-la-gpu.md)).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los dos.

## Qué cambia en el hash, la huella y el soak
Nada: los registros son derivados y ninguna partida tiene bocas.

## Dependencias
- Depende de: 037.
- Desbloquea: 040, 012b y 046 (el extremo abierto llega con esta misma palabra, sin cambiar el sombreador).
- En serie con: 036, 031 y 032 (sombreador y archivos del arnés).

## Evidencias
**Tipo**: Integración · **Exigido**: tests y arnés en verde; el test antes que la implementación; revisión de sombreadores.
**Fallo inicial** (2026-12-30, antes de tocar la producción):
- `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~GpuChannelRecordsTests"`: 10 fallan y 18 pasan. `ASignedBed_GoesAndComesBackExactly(-7000)`: `ArgumentOutOfRangeException : edits ('-7000') must be a non-negative value`; `(15000)`: Expected 3840020, Actual 983040020 (solera en los bits 16–31); `TheEdgesOfTheFaceWord_AreAccepted(8388607)`: rechazada por «less than or equal to '65535'».
- Arnés (`Godot_…_console.exe --path tests/WaterGpu.Harness -- --case …`, RTX 4070 Laptop): `mouth-out` FAIL (`edits ('-4000') must be a non-negative value`), `mouth-dry` y `mouth-in` FAIL (`('-7000')`). `mouth-deep` PASS (su fila es positiva) y `TheHollowCellOfAMouth_HasNoDitchBelowIt` pasa: el fondo ya lo da la 037; son cobertura.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
