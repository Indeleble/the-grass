# Historia 040: Construir una acequia con ancho, hondo, bocas y toma elegidos

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH2 y OH9
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1183-construir
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1183: implementación y arreglos de la revisión)

## Contexto
**Origen**: decisiones del usuario del 2026-12-29 (tamaño libre, toma ajustable desde la primera versión). Fuente: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §2 y §6.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 3 y F1.
**Pruebas**: CA-10, CA-49, CA-50, CA-53, CA-54 y CA-56.
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0020 (aprobado), D2 y nota del 2026-12-29; ADR-0011 (aprobado), comandos.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código)
- `ditches.build` va por la versión 1: trazo, tipo, pendiente, `Pins` y caras. El manejador rechaza cualquier `Pins` (`ditch_fixed_beds_unsupported`) y toma ancho y hondo del tipo.

## Criterios de aceptación
- [x] `ditches.build` versión 2 añade ancho (cm), hondo (0,1 mm), `OpensAtStart` y `OpensAtEnd`; el códec los lee y escribe. Test antes (aserción que falla: una orden de 0,2 × 0,3 m construye una de 0,5 × 0,5). La versión 1 se rechaza `[PREGUNTA: aplicada la recomendada: sin partidas ni repeticiones publicadas, no se migra]`. — `Build_WithAChosenWidthAndDepth_DigsThem`, `Codec_ReadsBackWhatItWrites`, `Codec_AnEarlierVersion_IsRefused` (antes `Codec_VersionOne_IsRefused`; la 041 subió la orden a la versión 3)
- [x] **Rangos del tipo**: ancho 0,19 y 1,01 m → `ditch_width_out_of_range`; hondo 0,19 y 1,01 → `ditch_depth_out_of_range`; 0,20 y 1,00 se aceptan. — `Build_WithASectionOutOfTheRangeOfItsType_IsRejected`, `…AtTheEndOfTheRange_IsAccepted`
- [x] **Toma**: se admite una solera fijada, solo en la cara 0. Su hondo va de 0,05 m a 1,5 m bajo el terreno; fuera, `ditch_intake_out_of_range` (0,04 y 1,51 se rechazan; 0,05 y 1,50 se aceptan). En llano con hondo 0,5: a 0,1 m, solo cambia la primera cara (las demás a 0,5); a 0,8, todas a 0,8. Una solera fijada en otra cara sigue dando `ditch_fixed_beds_unsupported`. — `Build_WithAnIntake_*`, `Resolve_Intake*`, `Build_WithASecondFixedBed_IsRejected`
- [x] **Boca**: en el extremo marcado, F1 usa la celda de tierra (037) y la fila lleva la marca (044). Si la celda de fuera no está más baja que la de tierra, `ditch_mouth_without_hole`. El manejador no mira el agua ni adivina bocas. — `Build_WithAMouth_*`, `Build_WithAnIntakeInAMouth_MeasuresItFromTheLand`
- [x] Con las dos bocas y una sola cara no hay celda de tierra: se rechaza con `ditch_mouth_without_hole`. — `Build_OfOneFaceWithBothMouths_IsRejected`
- [x] La acequia guardada lleva los cuatro valores y la toma; al cargar, sus caras cuadran con la rejilla, también las bocas con la marca de sus caras. — `Load_MouthsThatAreNotTheMarkedCanals_*`, `SavedWithMouthsAndAnIntake_*`, `SavedWithAChosenSectionAndAnIntake_*`
- [x] **En el valle** (decisión del usuario, 2026-12-31: se quita la mitad de 0,3 m, que cubre CA-49 con zanja controlada; bajar el caudal del río queda pendiente en la épica). Texto anterior, `SessionDitchesValleyTests`, semilla 1: desde el río, con boca: 30 m, desde el primer paso, en la primera orilla con el terreno 0,45–0,50 m sobre el lecho. Hondo 0,3: 0 unidades tras 2 días; 0,5: ≥ 1 cm en la última celda antes de 2 días. Si no hay una orilla así, la sesión para y lo dice. Sustituye al caso actual, que toma con 0,3 y sin boca.
  - **A medias** (r1183). Cumplido: 0,5 m recibe ≥ 1 cm (`TheWaterOfTheRiver_GetsThroughAMouthIntoADitchDeepEnough`).
    **No se cumple** «0,3: 0 unidades»: el río de la semilla 1 lleva en las orillas de 0,45–0,50 m una mediana de 41 cm
    (p10 36, p90 42; pico hasta el paso 960), no 2–10 cm. En la primera orilla la acequia de 0,3 m tiene 20 cm en la
    última celda al paso 120. De 2.971 orillas, una sola se queda en 14 cm o menos (puesto 3522 del cauce, 11 cm).
    Resuelta (usuario, 2026-12-31): se quita la mitad de 0,3 m.
- [x] Las razones nuevas van **al final** de la lista numerada de `DitchReasons`; las que hay no cambian de número. — `CodeOf_AReason_KeepsItsNumber` (16 a 19)

## Archivos
Producción: 5, más 5 de los arreglos de la revisión (r1183): `Ditches.Saving.cs` e `IDitchReader.cs` (las bocas al cargar);
`Ditches.cs`, `World/Terrain/FaceChannels.cs` y `Water/ChannelQuantisation.cs` (solo comentarios). Tests, además: `Session/SessionDitchPublicationTests.cs`.
- src/Simulation/HydraulicWorks/BuildDitchCommands.cs
- src/Simulation/HydraulicWorks/BuildDitchCodecs.cs
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs
- src/Simulation/HydraulicWorks/DitchBed.cs
- src/Simulation/HydraulicWorks/DitchReasons.cs
Tests: `tests/Simulation.Tests/HydraulicWorks/BuildDitchTests.cs`, `DitchBedTests.cs`, `DitchesTests.cs`; `Session/SessionDitchesTests.cs` y `SessionDitchesValleyTests.cs`.
Al integrar, la principal añade las cuatro razones al glosario de identificadores.

## Fuera de alcance
- Recortar el trazo y partirlo al cruzar un hueco ([041](historia-041-recortar-en-la-boca-y-partir-al-cruzar.md)). Soleras fijadas en puntos intermedios (OH9).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
El hash con acequias. Sin ellas, nada.

## Dependencias
- Depende de: 037, 038, 039, 044 y 051.
- Desbloquea: 031, 032, 012b y 014.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (2026-12-30; `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~BuildDitchTests|FullyQualifiedName~DitchBedTests|FullyQualifiedName~SessionDitchesTests"`, solo con las firmas):
- `Build_WithAChosenWidthAndDepth_DigsThem`: `Expected: DitchProfile { WidthCm = 20, DepthUnits = 3500, … } Actual: { WidthCm = 50, DepthUnits = 3000, … }`.
- `Build_WithASectionOutOfTheRangeOfItsType_IsRejected` y `Build_WithAMouthWithoutAHollow_IsRejected`: `Assert.False() Failure` (la orden se aplica).
- `Build_WithAnIntake_FixesTheBedOfTheFirstFace`: `Assert.True() Failure` (rechazada, `ditch_fixed_beds_unsupported`).
- `Codec_VersionOne_IsRefused`: `Expected: 2 Actual: 1`.
- `Resolve_IntakeOnTheFirstFace_StartsTheBedThere`: `NotSupportedException : Fixed beds are not supported yet.`
**Verde final** (2026-12-30): build sin avisos; `dotnet format --verify-no-changes` limpio; rápidas de `TheGrass.sln`:
Presentation 3.801 y Simulation 12.026 (1 omitido), 0 fallos; lentas en Release de `SessionDitches*` (2) y `HydraulicWorks`,
0 fallos. SimCli con río, semilla 1, día 1: `53c88b320adbd892` (12:00) y `0c6d60f624eafa2c` (24:00), sin cambios.

**Arreglos de la revisión** (`previa-r1183-construir`, 3 menores, 2026-12-30):
- Fallo inicial de `Load_MouthsThatAreNotTheMarkedCanals_FailsNamingDitchAndFace` (7 casos): `Assert.Throws() Failure: No exception was thrown`.
- Verde: rápidas de `TheGrass.sln`, Presentation 3.801 y Simulation 12.033 (1 omitido), 0 fallos; lentas en Release de
  `SessionDitches*` (2), 0 fallos (`HydraulicWorks` no tiene lentas). Mismos hashes del día 1, con río.

**Decisiones propias** (`[PREGUNTA: aplicadas las recomendadas]`):
- El comando lleva los cuatro valores juntos en `DitchProfile`.
- La celda de fuera de una boca es la de arranque o llegada del trazo; la de tierra, la otra de esa cara.
- F1 recibe el tipo con el ancho y el hondo elegidos (`with`).
- La toma también vale en una acequia sin boca, y su hondo en una boca se mide desde la celda de tierra.
- `SessionDitchPublicationTests`: la acequia ancha toma su ancho de la orden, no del tipo.

`comprobar-deuda.ps1`: la rama no toca deuda abierta.

## Revisión de código
**Sesión r1249-fichas-listas (2026-12-31), solo lectura, sobre `main` en `6811c21cb`: sin defectos de comportamiento; 1 menor.** Tests leídos, no ejecutados. Antes: revisión independiente con repaso (`previa-r1183-construir.md`, aprobada, 0 abiertos).

- **Correcto:** rangos y topes salen del tipo (`data/`); `Validate` y `Apply` usan el mismo cálculo; la toma solo vale en la cara 0; una boca mide el hondo desde la orilla y guarda el fondo desde la cota de la cara; las restas no desbordan; las razones 16 a 19 van al final; al cargar se comparan ancho, largo y bocas con la rejilla. Sin Godot, azar ni reloj. El test va antes (`08fe4d708`, `b36579014`; arreglos `9bec07b20`, `1e090524c`).

| Hallazgo (sin arreglar) | Dónde | Gravedad |
|---|---|---|
| `BuildDitchHandler.cs` tiene 368 líneas y lleva dentro `DitchSurvey`, que usan el manejador y la vista previa. Conviene darle archivo propio, en un refactor aparte, antes de que lo toquen la 015g y las 005, 018 y 020 de acequias-que-riegan | `src/Simulation/HydraulicWorks/BuildDitchHandler.cs:107` | Menor |

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
