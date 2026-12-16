# Historia 013a: Datos de la generación a la vista de terraformación

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/terraformacion-013a-datos-de-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: tocar archivos de la generación del mapa (épica `generacion-del-mapa`, todas sus historias de código cerradas o bloqueadas). `[PREGUNTA: aplicada la recomendada: se escribe en esta épica, que es la que la necesita; la principal puede moverla a la de generación]`
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 7 (afloramientos) y regla 3, punto 4 (mapa estático del agua); `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobado), entrega a la rejilla
**Pruebas**: criterios de abajo
**Requisitos**: TR-terra-009, TR-terra-010
**ADR**: ADR-0008 (estado: aprobado), D1 y D3 (traspaso a la rejilla); ADR-0009 (estado: aprobado), mapa estático del agua
**Resumen del ADR**: la generación entrega a la rejilla un traspaso tipado (`InitialTerrain`); lo derivado de la semilla no se guarda.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: registros de solo lectura; celdas en orden canónico.
- Prohibido: que terraformación lea `GeneratedMap.Content` ni los tipos internos de la generación.
- Límite: sin copia por paso; se entrega una vez al empezar la partida.

## Criterios de aceptación
- [ ] El traspaso de la generación incluye los afloramientos: identificador estable, celdas, cota de base por celda y volumen inicial, en el orden de la generación.
- [ ] El traspaso incluye el mapa estático del agua (cauce, ramblas, meandros, charca) como lo define ADR-0009.
- [ ] Mismo mapa y semilla, mismos datos entregados en dos ejecuciones; recalcularlos tras cargar da lo mismo (no se guardan).

## Notas de implementación
- La revisión del 2026-12-12 dice que `Outcrop` y `StaticWaterMap` son `internal`. Están en el mismo ensamblado que terraformación, así que la visibilidad no impide leerlos; lo que falta es un contrato: hoy solo se llega a ellos por `GeneratedMap.Content`, que es interno de la generación. Esta historia publica registros propios del traspaso (`InitialOutcrop`, `InitialStaticWater` o un campo de `InitialTerrain`) y deja la generación como está por dentro.
- Pasar estos datos a terraformación al empezar la partida es de la raíz de composición (ADR-0029).

## Fuera de alcance
- El volumen vivo del afloramiento (013) y su guardado (022).

## Archivos
- src/Simulation/World/Terrain/InitialTerrain.cs
- src/Simulation/World/Terrain/InitialOutcrop.cs
- src/Simulation/World/Terrain/InitialStaticWater.cs
- src/Simulation/MapGeneration/TerrainHandOff.cs
- tests/Simulation.Tests/MapGeneration/TerrainHandOffTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial**: build roto, faltaban InitialOutcrop, InitialStaticWater y los campos de InitialTerrain (commit 70951f4b).
**Verde final**: TerrainHandOffTests 6/6 (4 rápidas + 2 lentas), format limpio; el hash de la generación y de la partida no cambia (los campos nuevos no se guardan). Revisión propia: sin hallazgos.

## Revisión de código
**Resultado**: APPROVED · 2026-12-16 · revisión retroactiva de la épica en una pasada (filtro previo: premisas y batería completa).

Sin hallazgos en arquitectura, determinismo, datos, TDD ni código limpio. Nota para quien consuma el traspaso: la roca de los afloramientos llega como `FillStrata` (`src/Simulation/MapGeneration/TerrainHandOff.cs:29`), es decir con `FillCount > 0`; ver el defecto anotado en la 013c.

## Dependencias
- Depende de: production/stories/generacion-del-mapa/historia-013-afloramientos-y-roca.md, historia-015-mapa-estatico-del-agua.md y historia-020-volcado-a-la-rejilla.md (las tres implementadas)
- Desbloquea: historias 013 y 018 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED o APPROVED WITH SUGGESTIONS
