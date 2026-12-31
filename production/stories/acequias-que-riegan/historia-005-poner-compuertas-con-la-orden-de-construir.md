# Historia 005: Poner compuertas con la orden de construir

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Bloqueada (002 y 004)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1245: decisiones del usuario; r1243: creada)

## Contexto
**Origen**: una acequia y sus compuertas del mismo plano se construyen con **una** sola orden: o entra todo o nada.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 3 y 6; extensión, regla 33.
**Pruebas**: CE-33 (un comando), CA-11.
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0020 (D2 y D6), ADR-0003, ADR-0008; aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `ditches.build` es la versión 3 y exige al menos un trazo. `DitchSurvey` valida para el manejador y para la vista previa.
- El MVP construye al instante y sin gastar material (D129).

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] La orden pasa a la versión 4: trazos y compuertas; vale con solo compuertas, pero no vacía.
- [ ] Acequia con dos compuertas: se construye todo en el mismo paso. Si una compuerta no cabe, no se construye nada y el motivo dice cuál.
- [ ] Sobre una acequia ya construida, la orden solo con compuertas no cambia la acequia.
- [ ] A través nace abierta y de borde nace cerrada, sin que la orden pueda decir otra cosa.
- [ ] El resultado sigue siendo el id de la primera acequia; sin trazos, 0.
- [ ] La orden se codifica y descodifica igual, y se repite con el mismo hash.

## Archivos
Producción: 3 (≤ 5).
- `src/Simulation/HydraulicWorks/BuildDitchCommands.cs`
- `src/Simulation/HydraulicWorks/BuildDitchCodecs.cs`
- `src/Simulation/HydraulicWorks/BuildDitchHandler.cs`
Tests: `tests/Simulation.Tests/HydraulicWorks/BuildGatesTests.cs` y los de códec existentes.

## Fuera de alcance
- Cobrar material y trabajo de la compuerta: detrás del MVP, con `construccion/obras`.
- Quitar una compuerta suelta: [043](historia-043-quitar-una-compuerta.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Cambia la versión de una orden: los registros de órdenes con `ditches.build` se regeneran. El hash de la partida sin compuertas no cambia.

## Dependencias
- **Depende de**: 002 y 004.
- **Desbloquea**: 007, 013 y 015.
- **En serie con**: 015g de obras y la 018 (mismo `BuildDitchHandler.cs`); `r1238-031-032` (reclama `src/Simulation/Water/*` y `src/Simulation/HydraulicWorks/*`): se reparte cuando esté integrada.

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
