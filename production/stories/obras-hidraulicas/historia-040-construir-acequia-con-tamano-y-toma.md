# Historia 040: Construir una acequia con ancho, hondo, bocas y toma elegidos

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH2 y OH9
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1183-construir
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1183: implementación)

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
- [ ] `ditches.build` versión 2 añade ancho (cm), hondo (0,1 mm), `OpensAtStart` y `OpensAtEnd`; el códec los lee y escribe. Test antes (aserción que falla: una orden de 0,2 × 0,3 m construye una de 0,5 × 0,5). La versión 1 se rechaza `[PREGUNTA: aplicada la recomendada: sin partidas ni repeticiones publicadas, no se migra]`.
- [ ] **Rangos del tipo**: ancho 0,19 y 1,01 m → `ditch_width_out_of_range`; hondo 0,19 y 1,01 → `ditch_depth_out_of_range`; 0,20 y 1,00 se aceptan.
- [ ] **Toma**: se admite una solera fijada, solo en la cara 0. Su hondo va de 0,05 m a 1,5 m bajo el terreno; fuera, `ditch_intake_out_of_range` (0,04 y 1,51 se rechazan; 0,05 y 1,50 se aceptan). En llano con hondo 0,5: a 0,1 m, solo cambia la primera cara (las demás a 0,5); a 0,8, todas a 0,8. Una solera fijada en otra cara sigue dando `ditch_fixed_beds_unsupported`.
- [ ] **Boca**: en el extremo marcado, F1 usa la celda de tierra (037) y la fila lleva la marca (044). Si la celda de fuera no está más baja que la de tierra, `ditch_mouth_without_hole`. El manejador no mira el agua ni adivina bocas.
- [ ] Con las dos bocas y una sola cara no hay celda de tierra: se rechaza con `ditch_mouth_without_hole`.
- [ ] La acequia guardada lleva los cuatro valores y la toma; al cargar, sus caras cuadran con la rejilla.
- [ ] **En el valle** (`SessionDitchesValleyTests`, semilla 1): desde el río, con boca: 30 m, desde el primer paso, en la primera orilla con el terreno 0,45–0,50 m sobre el lecho. Hondo 0,3: 0 unidades tras 2 días; 0,5: ≥ 1 cm en la última celda antes de 2 días. Si no hay una orilla así, la sesión para y lo dice. Sustituye al caso actual, que toma con 0,3 y sin boca.
- [ ] Las razones nuevas van **al final** de la lista numerada de `DitchReasons`; las que hay no cambian de número.

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/HydraulicWorks/BuildDitchCommands.cs
- src/Simulation/HydraulicWorks/BuildDitchCodecs.cs
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs
- src/Simulation/HydraulicWorks/DitchBed.cs
- src/Simulation/HydraulicWorks/DitchReasons.cs
Tests: `tests/Simulation.Tests/HydraulicWorks/BuildDitchTests.cs`, `DitchBedTests.cs`; `Session/SessionDitchesTests.cs` y `SessionDitchesValleyTests.cs`.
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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
