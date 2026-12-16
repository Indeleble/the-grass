# Historia 016c-1: El tramo de vaciado dentro de un encargo

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r189-vaciado
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-15

## Contexto
Parte de la historia 016c (ver [índice](historia-016c-cierre-sobre-un-acopio.md)): el cableado del vaciado que dejó sin cablear la 026 (CA-94d y CA-94e como ejecución, no solo como cálculo).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 3 (punto 1), 5 y 14
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-94d, CA-94e
**Requisitos**: TR-terra-002
**ADR**: ADR-0006 (estado: aprobado); ADR-0008 (estado: aprobado)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un sistema no escribe el estado de otro (el almacenamiento, por su puerto).
- Prohibido: perder contenido.

## Criterios de aceptación
- [x] CA-94d (cableado): un encargo cuya huella pisa un acopio o un almacenamiento lleva un tramo `SegmentTask.Emptying` antes que todos los demás (`SegmentOrder`, `WorkOrderValidation`); al aplicarlo, el contenido va al siguiente por cercanía y el acopio desaparece; los tramos que tocan sus celdas no se aplican hasta entonces.
- [x] CA-94e (cableado): con agua en el acopio, el tramo queda Bajo agua (`UnderwaterProcess`), ni él ni los que lo tocan se aplican, y al bajar el agua sigue.
- [x] Sin sitio en los demás acopios el tramo sigue Pendiente y no se mueve nada (nunca se pierde contenido).

## Notas de implementación
- `ClearingOfStores` entra como parámetro opcional (`null` = sin vaciado) de `WorkOrderValidation` y `ApplySegmentHandler`, para no tocar a los que los construyen; la raíz de composición de `src/` aún no los crea, así que el hash de la partida no cambia.
- El tramo lleva las celdas del almacén; el almacén se halla por ellas (`StoresOn`), sin columna nueva en `Segments`. La huella que se pasa a `Clear` son las celdas de los tramos de vaciado del mismo encargo.
- [PREGUNTA: aplicada la recomendada] el trabajo del tramo es `default` (0 ms): el coste de transportar no está en `data/`; decidir al cablear con colonos.
- El cierre que usa el vaciado (`CancelWorkOrderHandler`, `ClosingSurroundings`) es la 016c-2.

## Fuera de alcance
- El cierre que pisa un acopio (CA-94h): 016c-2. El desbordamiento a un acopio automático nuevo (decisión de la 026).

## Archivos
- src/Simulation/World/Terraforming/SegmentOrder.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terraforming/ValidationModeExecutor.cs
- src/Simulation/World/Terraforming/UnderwaterProcess.cs
- tests/Simulation.Tests/World/Terraforming/EmptyingTests.cs (nuevo; y una guarda de parámetros en `ConfirmWorkOrderTests.cs`)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `4704961d`, 5 de 6 en `EmptyingTests` fallan (esqueleto: `OrderStepKind.Emptying` y el parámetro opcional, sin comportamiento).
**Verde final**: `b4820a7d`, rápidas 1423 + 7981 en verde, lentas de Terraforming 12/12, `dotnet format` limpio, build sin warnings. Sin soak: nada en `src/` crea aún el vaciado, el hash no cambia (D18: la línea base no se renueva).

## Dependencias
- Depende de: 016b-3 y 026 (integradas).
- Desbloquea: 016c-2.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No se ha pasado: ningún camino de `src/` activa el vaciado todavía.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-15 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los de la lista
1. `WaitsForEmptying` recorre los tramos del encargo en cada validación (con `ToArray` de los tramos) — Consecuencia: coste lineal por tramo con encargos muy grandes; el conjunto de celdas solo se construye si hay un vaciado pendiente — Propuesta: medir con SimCli cuando la raíz de composición lo active.
2. `ApplySegmentHandler` roza las 300 líneas — Consecuencia: legibilidad — Propuesta: extraer el vaciado a una clase cuando la 016c-2 lo vuelva a tocar.
3. Un vaciado sin sitio (`NoRoom`) queda Pendiente y el ejecutor de validación lo reenvía cada paso — Consecuencia: ruido en las órdenes, no en el estado — Propuesta: que el aviso lo decida la 016c-2 o la 025.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
