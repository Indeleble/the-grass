# Historia 029: La hierba en la partida: montaje y guardado

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — espera a la 028 (5 archivos de producción contados contra `4366270e`, r781; `GameSession.cs` está reclamado por r323; la línea base necesita OK del usuario)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-029-hierba-en-la-partida
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Condición previa**: ninguna (`src/Simulation/Vegetation/` ya existe y está autorizada).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 21 y 24; «Casos límite» (guardado)
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-01, CA-33, CA-35
**Requisitos**: TR-veg-005, TR-veg-006
**ADR**: [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) — raíz de composición (estado: aprobado); [ADR-0012](../../../docs/40-decisiones/adr-0012-guardado-y-carga.md) — guardado (estado: aprobado); [ADR-0008](../../../docs/40-decisiones/adr-0008-rejilla-del-terreno.md) — rejilla del terreno, D7 (estado: aprobado)
**Resumen del ADR**: 0029: cada sistema se monta en la raíz con sus puertos; la lista dorada fija el orden de los procesos; 0012: cada dueño exporta e importa su estado en su sección; 0008 (D7): la rejilla publica al cerrar la fase 1 las celdas cambiadas de ese paso (`TerrainChangeSet`), y vegetación las lee en la fase 2 con un proceso suyo.
**Versión del ADR**: 0029 = 2026-12-12, 0012 = 2026-12-02, 0008 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] `GameSession` monta la hierba; SimCli y el juego usan esa misma raíz.
- [ ] La raíz compone `FreeCells` (historia 026) con todos los dueños reales en `FreeCellSources`: agua, recursos (montones), acopios, caminos (`RoadSurfaceCells`), obras y edificios (`IRoadObstacleReader`). Si [caminos 010d-1](../caminos/historia-010d-1-pasarela-construir-sin-tocar-el-terreno.md) ya está hecha, `RoadSurfaceCells` recibe su `IRoadDecks` y un test en la partida comprueba que bajo el tablero crece hierba; si no, lo monta [montaje 031a](../montaje/historia-031a-las-reglas-de-la-pasarela-en-la-raiz.md). Un test en la partida comprueba que la celda bajo un camino empezado no está libre y no le crece hierba: esos dueños son opcionales y sin test uno sin montar no se notaría.
- [ ] Un proceso diario la actualiza al cerrar el día, después de los de hidrología; la lista dorada de orden lo incluye.
- [ ] Otro proceso, de cada paso (fase `PerStep`), lee `TerrainChangeSet` y vacía las celdas cambiadas con la operación de la 028. Solo usa los cambios si son del paso en curso. También está en la lista dorada.
- [ ] CA-33 en la partida: una obra a mediodía deja a 0 la hierba verde y seca de sus celdas y entrega su masa **en ese mismo paso**, sin esperar al cierre del día. El test hace la obra en un paso que no cierra el día, y otro caso la hace en el que lo cierra.
- [ ] Sin humedad (el lector vacío de hoy) la hierba se queda en 0 en todo el mapa y nada falla.
- [ ] CA-35 con hierba (verde, seca y humedad efectiva), con una humedad de prueba: guardar a mitad de año, cargar y seguir da el mismo hash que no parar. Un guardado sin la sección de la hierba se rechaza con su mensaje.
- [ ] Soak corto (`--seed 1 --days 10`), dos veces, con el mismo hash; línea base renovada con OK del usuario.
- [ ] Rendimiento: el de la 028, medido ahora en la partida.

## Notas de implementación
- Es el cableado pronto de la épica (práctica 4). Antes se apoyaba en la 012 y la 013, que son de plantas y quedan aplazadas: ahora crea ella `SessionVegetation`, como `SessionRoads`.
- El cambio de terreno no puede esperar al proceso diario: `TerrainChangeSet` solo guarda lo de un paso, así que al cerrar el día la obra de mediodía ya no está. El agua lo lee igual (`WaterProcesses.cs`, `TerrainChanges.Step == step`).
- Si la obra cae en el paso que cierra el día, primero se vacía la celda (fase 2) y luego corre el paso diario (fase 3): la hierba puede empezar a crecer desde 0 ese mismo día.
- El guardado va en la misma historia: `SessionStates.RequireSavable` no deja montar un estado del hash que no se pueda guardar.
- `vegetation` sigue entre los sistemas ausentes: faltan las plantas.

## Fuera de alcance
- La humedad real (021) y el arranque de la hierba en su objetivo (021b).
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Session/SessionVegetation.cs (nuevo)
- src/Simulation/Session/GameSession.cs
- src/Simulation/Vegetation/VegetationDayProcess.cs (nuevo)
- src/Simulation/Vegetation/VegetationTerrainChangeProcess.cs (nuevo)
- src/Simulation/Vegetation/HerbaceousSaving.cs (nuevo)
- Test: tests/Simulation.Tests/Session/SessionVegetationTests.cs (nuevo) y ProcessOrderGoldenTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 028.
- Desbloquea: 021b, 030; después del MVP, 012 y 033.
- Conflictos: `GameSession.cs` con r323, hidrología 033a y 034d.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
