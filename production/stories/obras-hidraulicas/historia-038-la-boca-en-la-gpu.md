# Historia 038: La boca de la acequia en la GPU

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH3
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1168-boca-gpu
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1168: arreglos de la revisión r1170)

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
- [x] La palabra de cara pasa a 8 bits de ancho (hasta 200 cm) y 24 de solera con signo, **sin memoria nueva**. Test antes en `GpuChannelRecordsTests` (aserción que falla: una fila de −7.000 unidades se rechaza). Ida y vuelta exacta con −50.000, −7.000, 0, 15.000 y 30.000 unidades y con anchos de 20 y 100 cm. — `ASignedBed_GoesAndComesBackExactly`
- [x] 200 cm se acepta y 201 se rechaza; −8.388.608 y 8.388.607 unidades se aceptan, y una más allá se rechaza. Los rechazos llevan su mensaje. — `TheEdgesOfTheFaceWord_AreAccepted`, `BeyondTheFaceWord_IsRefusedWithItsReason`
- [x] El fondo de la zanja que recibe la GPU es el de la 037: capacidad 0 en la celda del hueco. — `TheHollowCellOfAMouth_HasNoDitchBelowIt`
- [x] Caída y remanso, como en la gemela. Casos nuevos del arnés, con las condiciones de paridad de `channel-water-straight0`: `channel-water-mouth-out` (sale de un hueco de 1 m con 0,5 m de agua, hondo 0,6), `channel-water-mouth-dry` (hondo 0,3: 0 unidades en los dos solvers) y `channel-water-mouth-in` (cae a un hueco; después el hueco sube y remansa). — arnés, los tres PASS
- [x] Acequia más honda que el hueco (fila positiva, lo normal en un cauce poco hondo; revisión r1162): caso `channel-water-mouth-deep`, que sale de un hueco de 0,5 m con 5 cm de agua, hondo 0,6 m y 0,5 m de ancho. La primera fila vale +1.000 unidades; mismas condiciones de paridad, entra agua y quedan 0 unidades fuera de la acequia. — arnés `channel-water-mouth-deep`, PASS
- [x] Los casos de canal que ya existen no cambian su resultado. — arnés, salida idéntica antes y después
- [x] Revisión de `godot-shaders-specialist` antes de `Implementada`. — ver «Revisión de código»

## Archivos
Producción: 4 (≤ 5; los dos últimos, por la revisión r1170).
- src/Simulation/Water/GpuChannelRecords.cs
- src/WaterGpu/water_step.glsl
- src/Simulation/World/Terrain/TerrainEditor.cs
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs
Tests: `tests/Simulation.Tests/Water/GpuChannelRecordsTests.cs`; `tests/WaterGpu.Harness/ChannelWaterMaps.cs` y `ChannelWaterCases.cs`; `FaceChannelTests.cs`, `TerrainSavingTests.cs` y `BuildDitchTests.cs`.

## Fuera de alcance
- El nivel que lee la vista ([012b](historia-012b-la-lamina-de-la-acequia-en-la-gpu.md)).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro: solo avisos de carpeta, ninguno exacto.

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
**Verde final** (2026-12-30, código en `235f0ace8`):
- `dotnet build TheGrass.sln` y el del arnés sin avisos; `dotnet format --verify-no-changes` limpio.
- Rápidas de `TheGrass.sln`: Presentation 3.801, Simulation 11.811 y 1 omitido, 0 fallos. Lentas de `Water` en Release: 106 y 5 omitidos (conocidos), 0 fallos.
- Arnés (RTX 4070 Laptop): los 40 casos de canal sin los de coste, PASS. Los 36 que ya existían, con la misma salida (huecos, caudales, restos y subpasos) con el código de antes y el de ahora; `channel-memory` se compara aparte porque imprime tiempos.
- `mouth-in` con `surface_seen_from` devolviendo `side.surface`: FAIL (paso 50, IoU 0,94737, 119 unidades en una celda); restaurado, PASS. `mouth-out` y `mouth-deep` no tienen caída.
- SimCli con río, semilla 1, día 1: `53c88b320adbd892` (12:00) y `0c6d60f624eafa2c` (24:00), sin cambios.

**Arreglos de la revisión r1170** (2026-12-30, código en `55591405b`):
- Fallo inicial, con aserción: 6 casos de `CanApply_AChannelBeyondTheGpuRecord_IsRefused` y 2 de `CanApply_AChannelBesideAHigherCell_…` (Expected False, Actual True); 3 de `Import_AMalformedChannel_IsRejected`, `ADitchAtTheDeepestOfItsWord_…` y `ARiseThatLeavesTheDitchTooDeep_Throws` (no lanzan); `Build_WindingInACell…` y `Build_WithAFaceOf5115Millimetres_…` (la orden se aplica).
- Verde final: rápidas de `TheGrass.sln`, Presentation 3.801, Simulation 11.852 y 1 omitido, 0 fallos. Lentas de `Water` en Release: 106 y 5 omitidos (conocidos), 0 fallos. `HydraulicWorks` y `World/Terrain` no tienen lentas.
- Arnés: 14 casos de canal, PASS (las cuatro bocas, `channels-rejected`, tabla, caudales, `straight0`, `moved`, `grow` y subpasos hondos). El sombreador no cambia.
- SimCli con río, semilla 1, día 1: `53c88b320adbd892` (12:00) y `0c6d60f624eafa2c` (24:00), sin cambios.

## Decisiones propias
- Mensajes de rechazo: «The face record holds a width of up to 200 cm.» y «The face record holds a bed in 24 signed bits of elevation units.».
- Casos de boca: terreno a 10,00 m, acequia plana de 10 caras, el hueco grande es el depósito de `channel-water-tank` (20 × 20). `mouth-in` acaba en un hueco de 3 × 3 con 0,3 m de agua, recibe 5 L/s por la cabecera y desde el paso 200 al 299 el hueco sube.
- La rejilla rechaza con `InvalidChannel`, al construir y al cargar, lo que el registro no puede guardar: más de 200 cm de ancho, más de 5.114 mm de largo, solera por debajo de −8.388.608 o zanja de más de 4.194.303 unidades de hondo (contado desde la celda más alta de la cara, con lo que lleve encima). Si el terreno de al lado sube después, el registro lanza en vez de truncar el hondo.
- `[PREGUNTA: aplicada la recomendada]` Una acequia que recorre más de 5.114 mm por una sola cara se rechaza con `ditch_face_too_long`; no se recorta a 511 cm, porque eso cambiaría la pendiente sin decirlo.

## Desviaciones
- `Record_OfAFaceOf1414Mm_…` cambia la palabra esperada y los casos rechazados de solera pasan de −1 y 65.536 a los límites de 24 bits: describían el formato antiguo.

## Revisión de código
`godot-shaders-specialist` (2026-12-30, solo lectura): APROBADA con 2 menores, resueltos: comentario de `move_channelled_face` corregido (`235f0ace8`) y la caída del sombreador comprobada quitándola (ver «Verde final»).

Revisión independiente r1170 (2026-12-30, `production/informes/revisiones/previa-r1168-boca-gpu.md`): CON DEFECTOS, 1 medio y 1 menor, los dos arreglados en `55591405b`. Falta el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
