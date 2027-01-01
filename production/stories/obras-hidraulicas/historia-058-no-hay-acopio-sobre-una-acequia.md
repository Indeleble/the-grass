# Historia 058: No hay acopio sobre una acequia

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
El acopio automático puede nacer sobre una acequia seca; al llegar el agua queda mojado y las obras esperan una tierra inservible. Decidido por el usuario el 2027-01-01: acopios y acequias se excluyen en los dos sentidos (la otra mitad, [058a](historia-058a-no-se-traza-una-acequia-sobre-un-acopio.md)).
**Especificación**: `mundo/terraformacion`, regla 5; `agua/obras-hidraulicas`, regla 3.
**ADR**: ADR-0020 (aprobado).
**Ensamblados**: Simulation

## Criterios de aceptación
- [x] Una celda con acequia no admite acopio, ni puesto por el jugador (con su motivo y texto) ni automático. Test antes. — `StockpileTests.Place_OnACellWithADitch_IsRejectedWithItsReason`, `SessionDitchesTests.PlaceStockpile_OverADitch_LeavesNone`, `StockpileReasonTextsTests.TheReasonOfADitch_HasAText`, `StockpileSurplusTests.Automatic_SkipsTheCellsWithADitch`
- [x] El sobrante va a la celda libre más cercana que no sea acequia. — `StockpileSurplusTests.Automatic_SkipsTheCellsWithADitch`

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/World/Terraforming/StockpilePlacement.cs
- src/Simulation/World/Terraforming/StockpileCommands.cs
- data/locale/en/tools.po (texto del motivo)
- data/locale/es/tools.po (texto del motivo)

Tests: `StockpileTests.cs`, `StockpileSurplusTests.cs`, `SessionDitchesTests.cs` (en el commit de la 058a) y `StockpileReasonTextsTests.cs`.

## Qué cambia en el hash, la huella y el soak
Puede cambiar el hash: hash con río; soak si cambia.

## Dependencias
- Depende de: —.

## Evidencias
**Fallo inicial** (2027-01-01), `dotnet test tests/Simulation.Tests -m:1 --filter "...Place_OnACellWithADitch|...Automatic_SkipsTheCellsWithADitch"` y `dotnet test tests/Presentation.Tests -m:1 --filter "...StockpileReasonTextsTests"`:
```
Place_OnACellWithADitch_IsRejectedWithItsReason(x: 20 / x: 21)  Assert.Equal() Expected: False  Actual: True
Automatic_SkipsTheCellsWithADitch  Assert.Equal() Expected: [1299] (19,20)  Actual: [1236] (20,19, con acequia)
TheReasonOfADitch_HasAText(en / es)  Assert.False() Expected: False  Actual: True
```
**Verde final** (`5da0fd18e`, junto con la 058a):
- `World.Terraforming` entera en Debug, lentas incluidas: 1.113 pasan.
- `dotnet build TheGrass.sln`: 0 avisos, 0 errores. `dotnet format --verify-no-changes` sobre los archivos de la rama: limpio.
- Rápidas de la solución (`Category!=Slow`): presentación 4.167 pasan; simulación 12.427 pasan y 1 omitido; 0 fallan.
- Lentas en Release: `World` 3, `Water` 159 (4 omitidos), `SimCli` 30 y `Session` 40; 0 fallan. `HydraulicWorks` y `Preview` no tienen.
- SimCli `--seed 1 --days 1` con río (Release, 8 hilos): día 1 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, sin rechazos ni violaciones de conservación. El hash no cambia: no hace falta soak.

## Decisiones propias
- «Celda con acequia» son las **dos** celdas de la cara, las de columna bloqueada, como recomienda M4; no solo la baja, que es la regla para sembrar y edificar.
- `[PREGUNTA: aplicada la recomendada]` El texto del motivo (`tools.stockpile_reason.ditch_in_footprint`) está en los dos idiomas, pero nada lo enseña todavía: no existe la herramienta de acopios, y ninguno de sus otros motivos tiene texto. Lo conectará la historia que haga esa herramienta: fila c de la [058b](historia-058b-el-motivo-del-acopio-se-dice-aparte.md#destino-de-lo-que-queda-fuera).
- El motivo es el número 15, al final: los números se guardan en el registro de órdenes.
- TD-511 (`StockpileCommands.cs`, esfuerzo M: vaciar un acopio con algo reservado) no se paga aquí: no cabe y es otro comportamiento. Va con la misma herramienta (fila c).

## Revisión de código
Pendiente de la revisión independiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
