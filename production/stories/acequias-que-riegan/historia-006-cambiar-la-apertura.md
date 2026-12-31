# Historia 006: Orden para cambiar la apertura de una compuerta

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Bloqueada (002)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: abrir y cerrar es una orden del jugador, al instante y sin colono.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 6.
**Pruebas**: CA-11 y CA-12.
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0020 (D1 y D6), ADR-0003; aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- Cambiar `OpeningPermille` de la fila ya llega al agua: 0 es cerrada en la gemela y en la GPU.
- **La media rompe la GPU**: `GpuChannelRecords.ThrowIfUnsupported` la rechaza y la gemela la trata como abierta.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] Cerrar una compuerta a través pone a 0 la apertura de su fila y vale desde el paso siguiente; abrirla la devuelve a 1000. El ancho no cambia.
- [ ] En una de borde solo cambia el registro.
- [ ] CA-12: cerrada con agua aguas arriba, el agua se acumula, rebosa por las celdas y el balance es 0.
- [ ] La posición media se rechaza hasta la 011, con su motivo; la apertura no cambia.
- [ ] Una compuerta que no existe se rechaza. Poner la apertura que ya tiene se acepta y no cambia nada.

## Archivos
Producción: 3 (≤ 5).
- `src/Simulation/HydraulicWorks/SetGateOpeningCommand.cs` (nuevo)
- `src/Simulation/HydraulicWorks/SetGateOpeningCodec.cs` (nuevo)
- `src/Simulation/HydraulicWorks/SetGateOpeningHandler.cs` (nuevo)
Tests: `tests/Simulation.Tests/HydraulicWorks/SetGateOpeningTests.cs` y `tests/Simulation.Tests/Water/ShutGateTests.cs` (CA-12).

## Fuera de alcance
- Registrar la orden en la partida: [007](historia-007-cableado-de-las-compuertas.md). La ficha con los tres botones: [017](historia-017-la-ficha-de-la-compuerta.md).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: orden gates.set_opening]`.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada en la partida hasta la 007.

## Dependencias
- **Depende de**: 002.
- **Desbloquea**: 007, 011 y 017.
- **En serie con**: `r1238-031-032` (reclama `src/Simulation/Water/*` y `src/Simulation/HydraulicWorks/*`): se reparte cuando esté integrada.

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
