# Historia 020: Los fundadores nacen con sus niveles de necesidades

> **Épica**: necesidades · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Integración · **Estimación**: S
> **Origen**: tanda A7 de `triaje-deuda-y-errores-2026-12-24.md` (segunda mitad). **Paga**: TD-325.
> **Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (aprobada) · **ADR**: ADR-0003 D6 y ADR-0029 D4 (aprobados)
> **Hash**: la partida base aún no crea fundadores, así que no debe cambiar. Nada visible.

## Comprobado en el código
`CreateFounderHandler.cs:28-34` da de alta la ficha y no avisa a nadie; los niveles solo se crean en `NeedsLifecycleEvents.ChildBorn`. El primer paso con un fundador leería un tramo de niveles vacío.

## Criterios de aceptación
- [ ] CA-H020-1: un fundador creado por comando en una partida montada tiene todas sus necesidades en el nivel inicial. Hoy falla: no tiene ninguna.
- [ ] CA-H020-2: el paso de necesidades siguiente corre sin error con ese fundador.
- [ ] CA-H020-3: el aviso de fundador solo escribe estado de necesidades (no es un nacimiento: no asigna plaza por parentesco).
- [ ] CA-H020-4: el punto del día 1 12:00 no cambia.

## Archivos (4, recontados)
| Archivo | Cambio |
|---|---|
| `src/Simulation/Settlers/Lifecycle/CreateFounderHandler.cs` | Declara el puerto del aviso y lo llama |
| `src/Simulation/Settlers/Needs/NeedsLifecycleEvents.cs` | Lo implementa: `levels.Add` |
| `src/Simulation/Session/SessionNeedsViews.cs` | `NeedsEventsView` lo reenvía |
| `src/Simulation/Session/SessionStates.cs` | Lo pasa al manejador |

## Dependencias
Después de integrar `sesion/r748-errores-ciclo` (reclama `Settlers/Lifecycle/*` y `SessionStates.cs`) y de la historia 019 (toca `SessionStates.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (mismo hash).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
