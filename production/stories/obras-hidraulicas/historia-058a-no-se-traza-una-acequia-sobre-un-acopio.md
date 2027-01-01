# Historia 058a: No se traza una acequia sobre un acopio

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), arreglo de la revisión de módulo
> **Arreglo de**: modulo-obras-hidraulicas-2027-01-01.md, M4 (medio)
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1320-058
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
La otra mitad de la [058](historia-058-no-hay-acopio-sobre-una-acequia.md), decidida por el usuario el 2027-01-01.
**Especificación**: `agua/obras-hidraulicas`, regla 3.
**ADR**: ADR-0020 (aprobado).
**Ensamblados**: Simulation

## Criterios de aceptación
- [x] Un trazo que pasa por una celda con acopio no es construible, y la vista previa dice por qué. Test antes. — `DitchPlanEvaluatorTests.Evaluate_AStockpileOnACell_GivesTheReasonOfTheHandler`, `Evaluate_BesideAStockpile_IsBuildable`, `DitchReasonTextsTests.TheStockpileInTheWay_SaysWhatItIsAndWhatToDo` (desde la 058b)
- [x] El comando lo rechaza igual que la vista previa. — el mismo test del evaluador, `BuildDitchTests.Build_ThroughACellWithAStockpile_IsRejected`, `Build_BesideAStockpile_IsAccepted`, `SessionDitchesTests.Build_OverAStockpile_DigsNothing`

## Archivos
Producción: 6 (previstos 4; se suman la raíz, que le da los acopios, y el comentario del motivo).
- src/Simulation/HydraulicWorks/DitchFaceUse.cs
- src/Simulation/Preview/DitchPlanEvaluator.cs
- src/Simulation/HydraulicWorks/DitchReasons.cs (solo el comentario)
- src/Simulation/Session/SessionDitches.cs
- data/locale/en/tools.po (texto del motivo)
- data/locale/es/tools.po (texto del motivo)

Tests: `BuildDitchTests.cs`, `DitchPlanEvaluatorTests.cs`, `SessionDitchesTests.cs`, `BuiltDitchRig.cs` (firma) y `StockpileReasonTextsTests.cs`.

## Qué cambia en el hash, la huella y el soak
Puede cambiar el hash: hash con río; soak si cambia.

## Dependencias
- Depende de: 057 (comparte `DitchPlanEvaluator.cs`).

## Evidencias
**Fallo inicial** (2027-01-01), con las firmas puestas y sin consultar los acopios: `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~Stockpile&(...BuildDitchTests|...DitchPlanEvaluatorTests|...SessionDitchesTests)"` (5 fallan, 3 pasan: los casos de al lado y el sentido de la 058) y `dotnet test tests/Presentation.Tests -m:1 --filter "...StockpileReasonTextsTests"` (2 fallan):
```
Build_ThroughACellWithAStockpile_IsRejected(x: 0 / 4 / 10)  Assert.False() Expected: False  Actual: True
Evaluate_AStockpileOnACell_GivesTheReasonOfTheHandler  Assert.Equal() Expected: NotBuildable  Actual: Buildable
Build_OverAStockpile_DigsNothing  Assert.Empty() Failure: Collection was not empty
TheReasonOfADitchOverSomething_NamesTheStockpile(en / es)  Assert.Contains() Not found: "stockpile" / "acopio"
```
**Verde final** (`5da0fd18e`):
- `HydraulicWorks`, `DitchPlanEvaluatorTests` y `SessionDitches*` (rápidas): 398 pasan.
- `dotnet build TheGrass.sln`: 0 avisos, 0 errores. `dotnet format --verify-no-changes` sobre los archivos de la rama: limpio.
- Rápidas de la solución (`Category!=Slow`): presentación 4.167 pasan; simulación 12.427 pasan y 1 omitido; 0 fallan.
- Lentas en Release: `World` 3, `Water` 159 (4 omitidos), `SimCli` 30 y `Session` 40; 0 fallan. `HydraulicWorks` y `Preview` no tienen.
- SimCli `--seed 1 --days 1` con río (Release, 8 hilos): día 1 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, sin rechazos ni violaciones de conservación. El hash no cambia: no hace falta soak.

## Decisiones propias
- **Sustituida por la [058b](historia-058b-el-motivo-del-acopio-se-dice-aparte.md)** (hallazgo 1 de la revisión previa): el acopio tiene motivo propio, `ditch_face_in_stockpile`, y `ditch_face_occupied` recupera su texto. Lo que decía: no hay motivo nuevo: se usa `ditch_face_occupied` y su texto pasa a nombrar el acopio («Estorba un camino de tierra, un acopio o algo construido»). Un motivo propio obligaba a tocar 7 archivos de producción, más del tope de 6.
- Cuenta cualquier acopio, también vacío, sin preparar o automático, y en cualquiera de las dos celdas de la cara, igual que un camino o un edificio.
- Consecuencia para el jugador: el acopio automático nace junto a lo excavado y puede estorbar a una acequia que salga de ahí. Hoy no se dibujan los acopios ni hay herramienta para quitarlos: destino en la [058b](historia-058b-el-motivo-del-acopio-se-dice-aparte.md#destino-de-lo-que-queda-fuera), filas a, b y c. El motivo propio de la 058b dice qué estorba y qué hacer.

## Revisión de código
Pendiente de la revisión independiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
