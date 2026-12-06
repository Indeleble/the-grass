# Historia 019: Plantado al morir

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Bloqueada — ADR-0015 sin escribir (TR-ciclo-004 y TR-ciclo-008); depende de la 018 y de las épicas de vegetación y zonas
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/ciclo-de-vida-019-plantado-al-morir
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 3, 8 y 19, casos 5 y 12
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-37, CA-71, CA-79
**Requisitos**: TR-ciclo-004 (sin ADR aprobado), TR-ciclo-008 (sin ADR aprobado), TR-ciclo-007
**ADR**: ADR-0015 (**sin escribir**); ADR-0003 (estado: aprobado)
**Resumen del ADR**: el plantado es el comando `plantar(especie, celda, etiqueta = difunto)` aplicado por vegetación en la fase 1 siguiente; el índice de candidatas y el punto de plantado dependen de ADR-0015.
**Versión del ADR**: ADR-0003 2026-11-30 · ADR-0015 no existe
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: al aplicarse una muerte se emite `plantar` en ese mismo paso con la celda dentro de la zona; las celdas de los `plantar` ya emitidos ese paso no son candidatas y `distancia_min_m` se mide también desde sus puntos; los difuntos se atienden por id (el primero se lleva la mejor celda).
- Prohibido: caminar a plantar; aviso de árbol; plantar fuera de la zona.
- Límite: el de ADR-0015.

## Criterios de aceptación
- [ ] CA-37: GIVEN una zona Bosque de difuntos con celdas libres y una muerte aplicada en el paso k WHEN corre ese paso THEN se emite `plantar(especie, celda, difunto)` dentro de la zona en el mismo paso k, y el árbol existe a lo sumo un paso después; ningún colono camina ni sale aviso.
- [ ] CA-79: GIVEN tres muertes en el mismo paso con una celda buena y varias mediocres y `distancia_min_m` THEN cada difunto elige una celda distinta, el primero por id se lleva la mejor, y si en el paso diario siguiente no existe ninguna planta nueva con su etiqueta vuelve a pendientes.
- [ ] CA-71: GIVEN una partida sin zona ni celdas candidatas WHEN muere un colono THEN no se emite `plantar`, el difunto entra en pendientes en el mismo paso, la ficha dice «sin árbol: pendiente» y ningún árbol aparece fuera de zona.

## Notas de implementación
- Usa el sitio de la 018; el comando lleva la etiqueta de origen que guarda vegetación (requisito 12).

## Fuera de alcance
- Historia 020: reintento de pendientes. Historia 021: replantar.

## Archivos
- src/Simulation/Settlers/Lifecycle/FuneralPlanting.cs
- src/Simulation/Settlers/Lifecycle/PlantFuneralTreeCommand.cs
- tests/Simulation.Tests/Settlers/Lifecycle/FuneralPlantingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde; /soak-test.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 009, 018; ADR-0015 aprobado; vegetación y zonas
- Desbloquea: 020, 021

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
