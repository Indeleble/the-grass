# Historia 029: Construir y guardar una acequia con pared

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR6
> **Estado**: Bloqueada (028 y la decisión C7)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: la pared es parte de la acequia: se construye, ocupa y corta el paso con ella.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 3 (pared y ocupación).
**Pruebas**: CA-62, CA-63 (rechazo) y CA-61.
**Requisitos**: TR-ohid-001, TR-ohid-002.
**ADR**: ADR-0020 (notas del 2026-12-31), ADR-0008; aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `DitchProfile` y el guardado de `Ditches` (versión 2) no llevan pared.
- `ObstacleRise` ya hace que una celda cuente más alta para el agua, y hoy solo lo usan los muros: con dos dueños de la misma elevación hay que decidir quién manda en una celda con muro y pared.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] La opción de pared viaja en la orden y se guarda; una partida guardada con la versión anterior se lee como sin pared o se rechaza, según la regla de versiones vigente.
- [ ] La celda con pared queda ocupada y corta el paso, en las celdas que fije C7.
- [ ] Más de 1 m de pared: `ditch_wall_too_high` y no se construye nada.
- [ ] Quitar la acequia quita su elevación y no la de un muro que comparta celda.
- [ ] Guardar, cargar y seguir da el mismo hash.

## Archivos
Producción: 5 (≤ 5).
- `src/Simulation/HydraulicWorks/BuildDitchCommands.cs`
- `src/Simulation/HydraulicWorks/BuildDitchCodecs.cs`
- `src/Simulation/HydraulicWorks/BuildDitchHandler.cs`
- `src/Simulation/HydraulicWorks/IDitchReader.cs`
- `src/Simulation/HydraulicWorks/Ditches.Saving.cs`
Tests: `tests/Simulation.Tests/HydraulicWorks/DitchWallTests.cs`.

## Fuera de alcance
- El motivo y sus textos: [031](historia-031-la-opcion-de-pared-en-la-herramienta.md). El agua: [030](historia-030-el-agua-sobre-la-pared.md).

## Preguntas abiertas
- El recuento es provisional: se repite con C7 decidida. Si la ocupación pide otro archivo, se parte.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
**Cambia el hash** de toda partida con acequias (dato nuevo por acequia).

## Dependencias
- **Depende de**: 028; C7.
- **Desbloquea**: 030 y 031.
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
