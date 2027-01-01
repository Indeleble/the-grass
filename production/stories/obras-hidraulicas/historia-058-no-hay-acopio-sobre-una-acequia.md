# Historia 058: No hay acopio sobre una acequia

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), arreglo de la revisión de módulo
> **Arreglo de**: modulo-obras-hidraulicas-2027-01-01.md, M4 (medio)
> **Estado**: En curso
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
- [ ] Una celda con acequia no admite acopio, ni puesto por el jugador (con su motivo y texto) ni automático. Test antes.
- [ ] El sobrante va a la celda libre más cercana que no sea acequia.

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/World/Terraforming/StockpilePlacement.cs
- src/Simulation/World/Terraforming/StockpileCommands.cs
- data/locale/en/ (texto del motivo)
- data/locale/es/ (texto del motivo)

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
