# Historia 006: Game no puede llegar al estado de trabajo de la simulación

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A2; medida M3)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `GameSession.World` (`src/Simulation/Session/GameSession.cs:170`) es público. Sus usos de hoy son inofensivos, pero otro podría leer a medio paso o escribir sin comando con los tests en verde.
**Qué hace**: `World` pasa a interno y la sesión ofrece solo lo que Game necesita.
**Especificación**: N/A (calidad interna) · **ADR**: ADR-0010 y ADR-0029 (aprobados) · **Ensamblado**: Simulation y Game · **APIs de Godot**: ninguna nueva

## Criterios de aceptación
- [ ] CA-H006-1: un test por reflexión comprueba que `GameSession` no expone `SimulationWorld` en ningún miembro público.
- [ ] CA-H006-2: la sesión da el ejecutor con hilos, la vista entre pasos y el número de paso mediante miembros propios; Game no nombra `SimulationWorld`.
- [ ] CA-H006-3: un test sobre el código de `src/Game` falla si aparece `.Session.World` o `SimulationWorld`.
- [ ] CA-H006-4: sin cambio de comportamiento: batería rápida en verde, con los tests que usaban `World` leyendo por acceso interno; SimCli día 1 12:00 con el mismo hash que `main`.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción:
- src/Simulation/Session/GameSession.cs
- src/Game/HostedGame.cs (`:63`)
- src/Game/SessionHost.cs (`:121`)
- src/Game/Valley/ValleyTools.cs (`:62`)

Si SimCli usa `World`, se cuenta al empezar; con más de 6 archivos, se para.

## Fuera de alcance
Cambiar `SimulationWorld` o `BetweenStepsView`.

## Dependencias
Ninguna de esta épica. `ValleyTools.cs` lo toca la 162-2 de herramientas: detrás de ella.

## Evidencias
**Exigido**: test, con fallo inicial por aserción.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
