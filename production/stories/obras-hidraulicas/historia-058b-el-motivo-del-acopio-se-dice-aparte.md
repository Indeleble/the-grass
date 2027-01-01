# Historia 058b: El motivo del acopio se dice aparte

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), arreglo de la revisión previa
> **Arreglo de**: previa-r1320-058.md, hallazgo 1 (medio)
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1320-058
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
Desde la [058a](historia-058a-no-se-traza-una-acequia-sobre-un-acopio.md) un acopio impide trazar una acequia, con el mismo motivo que un camino o un edificio. El acopio automático nace al borde de lo excavado y no se dibuja: el jugador ve la acequia en rojo sin saber qué estorba ni qué hacer. La regla no cambia; cambia lo que se dice.
**Especificación**: `agua/obras-hidraulicas`, regla 3.
**ADR**: ADR-0020 (aprobado); ADR-0027 (textos en archivos de idioma).
**Ensamblados**: Simulation, Presentation

## Criterios de aceptación
- [x] Una cara con un acopio en una de sus celdas da un motivo propio, `ditch_face_in_stockpile`, igual en la vista previa y en el comando. Test antes. — `BuildDitchTests.Build_ThroughACellWithAStockpile_IsRejected`, `DitchPlanEvaluatorTests.Evaluate_AStockpileOnACell_GivesTheReasonOfTheHandler`
- [x] El motivo va al final de los numerados: los códigos que ya guarda el registro de órdenes no cambian. — `BuildDitchTests.CodeOf_TheLastReasons_KeepTheirNumbers`
- [x] Su texto, en inglés y en español, dice que es un acopio de tierra excavada y que se trace al lado. — `DitchReasonTextsTests.TheStockpileInTheWay_SaysWhatItIsAndWhatToDo`
- [x] `ditch_face_occupied` sigue siendo el de caminos y edificios, y su texto deja de nombrar el acopio. — `DitchReasonTextsTests.TheRoadOrBuildingInTheWay_DoesNotNameTheStockpile` y los tests de camino y edificio, sin cambios

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/HydraulicWorks/DitchFaceUse.cs
- src/Simulation/HydraulicWorks/DitchReasons.cs
- src/Presentation/Tools/DitchRejectionTexts.cs
- data/locale/en/tools.po
- data/locale/es/tools.po

Tests: `BuildDitchTests.cs`, `DitchPlanEvaluatorTests.cs`, `DitchReasonTextsTests.cs`, `DitchPlanControllerTests.cs` (recuento de motivos) y `StockpileReasonTextsTests.cs`.

## Fuera de alcance
- Señalar en el plano la cara que falla, dibujar los acopios y la herramienta para colocarlos, vaciarlos y retirarlos: ver «Destino de lo que queda fuera».

## Qué cambia en el hash, la huella y el soak
No debería cambiar el hash: solo cambia el número de un rechazo. Hash con río una vez.

## Dependencias
- Depende de: 058a (misma rama).

## Destino de lo que queda fuera
Hallazgo 2 de la previa: filas para la principal, que es quien escribe las épicas.

| Id | Pendiente | Dónde va | Estado |
|---|---|---|---|
| a | Señalar en el plano la cara que falla: `DitchFinding` ya la lleva y `DitchSight` marca la acequia entera | [obras-hidraulicas 061](historia-061-el-plano-senala-la-cara-que-falla.md) | Con historia |
| b | Dibujar los acopios | [render-de-instancias](../../epics/render-de-instancias.md), fila RI5 | Con fila |
| c | Herramienta para colocar, vaciar y retirar acopios. Conecta el texto `tools.stockpile_reason.ditch_in_footprint` (058) y paga TD-511 | [terraformacion 056](../terraformacion/historia-056-herramienta-de-acopios.md) | Con historia |

## Evidencias
**Fallo inicial** (2027-01-01, `dc3789f08`), con el motivo declarado y numerado pero sin usar. `dotnet test -m:1` filtrado: 4 fallan en `BuildDitchTests` y `DitchPlanEvaluatorTests`, y 6 en `DitchReasonTextsTests`:
```
Build_ThroughACellWithAStockpile_IsRejected(x: 0 / 4 / 10)  Assert.Equal() Expected: ReasonCode { Id = 20 }  Actual: ReasonCode { Id = 7 }
Evaluate_AStockpileOnACell_GivesTheReasonOfTheHandler  Assert.Equal() Expected: "ditch_face_in_stockpile"  Actual: "ditch_face_occupied"
TheStockpileInTheWay_SaysWhatItIsAndWhatToDo(en / es)  Assert.Equal() Expected: "tools.ditch_reason.ditch_face_in_stockpile"  Actual: "tools.reason.unknown"
TheRoadOrBuildingInTheWay_DoesNotNameTheStockpile(en / es)  Assert.DoesNotContain() Found: "stockpile" / "acopio"
EveryDitchReason_HasItsText(ditch_face_in_stockpile, en / es)  Assert.False() Expected: False  Actual: True
```
`CodeOf_TheLastReasons_KeepTheirNumbers` nace en verde: fija los números.

**Verde final** (código de `2e8639b17`, más el recuento de motivos de `DitchPlanControllerTests`):
- `dotnet build TheGrass.sln`: 0 avisos, 0 errores. `dotnet format --verify-no-changes` en las carpetas tocadas: limpio.
- Rápidas (`Category!=Slow`, Debug): simulación 12.429 pasan y 1 omitido; presentación 4.171 pasan. La primera pasada dio 1 fallo en presentación, el recuento de motivos fijado a 19; corregido y repetida entera.
- Lentas de `Session` y `SimCli` en Release: 70 pasan. `HydraulicWorks` y `Preview` no tienen.
- SimCli `--seed 1 --days 1` con río (Release, 8 hilos): día 1 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, sin rechazos ni violaciones de conservación. El hash no cambia: no hace falta soak.

## Decisiones propias
- Con varias cosas en la cara manda la primera celda, y en una misma celda, el camino o edificio antes que el acopio, y este antes que una obra, como hasta ahora.
- Texto: «Aquí hay un acopio de tierra excavada. Traza la acequia por al lado» / «There is a stockpile of dug earth here. Draw the ditch beside it».

## Revisión de código
Pendiente de la revisión independiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-d.md (commit c9ee8d331), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por buenas las capturas. Panel en ingles solo probado por tests.
