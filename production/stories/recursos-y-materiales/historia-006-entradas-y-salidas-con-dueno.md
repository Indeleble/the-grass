# Historia 006: Entradas y salidas por comando, con tipo y dueño declarado

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/recursos-y-materiales-006-entradas-y-salidas-con-dueno
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), reglas 6, 13 y 14
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-05, CA-06b, CA-11, CA-11b, CA-11d
**Requisitos**: TR-recur-005, TR-recur-001
**ADR**: ADR-0003 — Comandos (D6, D10, aprobado)
**Resumen del ADR**: toda entrada o salida es un comando con tipo; recursos rechaza lo que no tenga tipo o cuyo emisor no sea su dueño declarado; dos dueños del mismo par fallan al arrancar.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validar forma al emitir y estado al aplicar; entero o nada; formas de devolución de `data/`.
- Prohibido: escribir existencias directamente; `float` en un comando.
- Límite: —

## Criterios de aceptación
- [ ] CA-11: entrada sin tipo, con tipo inexistente o emitida por quien no es dueño: las tres rechazadas, nada cambia y el error nombra comando y causa; salida sin tipo o con forma de devolución no listada, igual.
- [ ] CA-11d: lo emitido por la interfaz o en nombre del jugador se rechaza.
- [ ] CA-06b: salida de 0,5 con 0,3: rechazada, siguen 0,3.
- [ ] CA-05: una entrada de 2,5 piezas por comando se rechaza.
- [ ] CA-11b: 10 m³ iniciales antes del paso 0 entran; una entrada inicial después se rechaza.
- [ ] CA-REC006-6: dos dueños declarados del mismo par (recurso, tipo) fallan al arrancar.
- [ ] Determinismo: orden de la cola de comandos.
- [ ] Rendimiento: sin búsquedas por texto.

## Notas de implementación
- El mecanismo del registro de dueños es de la épica de comandos: aquí se declara y se rechaza.
- Las formas de devolución (`terreno`, `atmosfera`) son una lista de `data/`.

## Fuera de alcance
- Dueños de mods de código: ADR-0021.

## Archivos
- src/Simulation/Resources/ResourceCommands.cs
- src/Simulation/Resources/ResourceCommandHandlers.cs
- src/Simulation/Resources/ResourceOwnership.cs
- data/recursos/formas_devolucion.jsonc
- tests/Simulation.Tests/Recursos/EntryAndExitTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-005-sitios-lotes-y-mezcla.md; épica comandos (cola y registro de dueños)
- Desbloquea: historias 009 y 010

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
