# Historia 005: Atomicidad: un comando, una operación, aunque toque dos dueños

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/comandos-005-atomicidad-entre-duenos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md` (estado: aprobado), regla 46; criterios de ADR-0003 (D6)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15f (a1) — rechazo sin cambio de estado
**Requisitos**: TR-trazado-011 (parte: comando atómico)
**ADR**: ADR-0003 — Comandos (estado: aprobado), D6
**Resumen del ADR**: el manejador valida todo sin mutar y solo entonces aplica; la operación que toca dos dueños es del dueño de la operación, que recibe por constructor la interfaz estrecha de escritura del otro con el par `Can…`/`Apply…`; un plano de zonas o acequias es un comando que se acepta o rechaza entero.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: se aplica entero o nada; las interfaces de escritura entre dueños se inyectan solo en manejadores.
- Prohibido: aplicar un comando desde dentro de otro.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-C005-1: GIVEN un comando falso «plantar» cuyo manejador consume del libro de existencias de otro dueño falso WHEN falla la comprobación propia o la del libro THEN ninguno de los dos estados cambia; WHEN pasan las dos THEN cambian los dos en la misma aplicación.
- [ ] CA-C005-2: GIVEN un comando de tamaño variable (`ImmutableArray` de elementos) con un elemento inválido THEN se rechaza entero y no se aplica ningún elemento.
- [ ] CA-C005-3: GIVEN un efecto sobre otro dueño que no hace falta en el mismo instante WHEN el manejador lo pide THEN sale como un comando nuevo de origen sistema que se aplica en el paso siguiente.
- [ ] CA-C005-4 (tipo de valor): un comando con `ImmutableArray` en `default` es un error de forma al emitir (`ArgumentException`); un array vacío lo decide cada tipo. (confirmado por el usuario, 2026-12-05)

## Notas de implementación
- Las interfaces estrechas llevan un marcador común para que la historia 006 las reconozca. (confirmado por el usuario, 2026-12-05: marcador `IOwnerWriteAccess`)
- Recursos como dueño único de las cantidades y el comando de zona por tramos de fila se implementan en las épicas de recursos y de zonas; aquí solo el patrón, con dobles.

## Fuera de alcance
- Historia 006: test de arquitectura. Historia 007: lotes de planos de edificios.

## Archivos
- src/Simulation/Commands/IOwnerWriteAccess.cs
- src/Simulation/Commands/CommandQueue.cs
- tests/Simulation.Tests/Commands/CommandAtomicityTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-003-cola-y-emisores.md
- Desbloquea: historia 006 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
