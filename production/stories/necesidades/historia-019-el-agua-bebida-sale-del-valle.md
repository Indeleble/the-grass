# Historia 019: El agua bebida sale del valle y lo servido sube el nivel

> **Épica**: necesidades · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: tanda A7 de `triaje-deuda-y-errores-2026-12-24.md` (primera mitad) y decisión del usuario del 2026-12-24. **Paga**: TD-319 (en la parte de necesidades).
> **Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (aprobada), reglas 13 y 21 · **ADR**: ADR-0020 D7 y ADR-0012 (aprobados)
> **CAMBIA EL HASH Y EL FORMATO DE GUARDADO**: visto bueno del usuario dado el 2026-12-24. Nada visible.

## La decisión
«Que el agua que se beba un colono desaparezca del origen y por ahora simplemente desaparezca.» La orina es una idea futura y queda fuera.

## Comprobado en el código
- `WaterExtraction.cs` acumula lo servido en `_toReturn` y lo devuelve con `DepositDay`, que nadie llama.
- `WaterExtraction.Receive` no tiene llamador: el nivel de agua nunca sube.
- `IWaterSource` no tiene forma de devolver respuestas; en `src/` solo existe el neutro `AbsentWaterSource`.

## Criterios de aceptación
- [ ] CA-H019-1: un adulto que bebe 3 l en un día genera extracciones por 3,0 l y ningún aporte. `DepositDay`, `_toReturn` y la celda de la casa desaparecen de `WaterExtraction`.
- [ ] CA-H019-2: con un doble de hidrología que responde R pasos después, `needs.step` sube el nivel de agua por lo servido en el paso en que llega la respuesta, antes de decidir, y el colono puede volver a pedir. Hoy falla: el nivel no sube.
- [ ] CA-H019-3: si el colono muere antes de la respuesta, esta se consume sin error y sin subir ningún nivel.
- [ ] CA-H019-4: con 0 l servidos el nivel no cambia y el colono deja de esperar respuesta.
- [ ] CA-H019-5: varias respuestas en un paso se aplican por identificador de colono, sea cual sea el orden en que lleguen.
- [ ] CA-H019-6: guardar y cargar con una extracción sin respuesta da el mismo hash; la sección `settlers.needs` pasa a la versión 2 y una de la versión 1 se rechaza con su mensaje.
- [ ] CA-H019-7: /soak-test con semilla fija; el hash cambia y se renueva la línea base (OK del usuario dado).

## Archivos (5, recontados)
| Archivo | Cambio |
|---|---|
| `src/Simulation/Settlers/Needs/WaterExtraction.cs` | Quita la vuelta y `WaterPorts.Homes`; recoge las respuestas en orden de colono |
| `src/Simulation/Settlers/Needs/IWaterSource.cs` | `TakeServed()` con implementación por defecto vacía, para no tocar `AbsentPorts.cs` (reclamado por r323) |
| `src/Simulation/Settlers/Needs/NeedsStepProcess.cs` | Aplica las respuestas antes de decidir |
| `src/Simulation/Settlers/Needs/NeedsSavableState.cs` | Versión 2 |
| `src/Simulation/Session/SessionStates.cs` | `WaterPorts` sin casa |

Tests: `WaterExtractionTests.cs`, `NeedsStepProcessTests.cs`, `NeedsSavableStateTests.cs`.

## Fuera de alcance
- **El adaptador real con hidrología.** Hoy no se puede conectar en 5 archivos: `SessionWater` crea `WaterSimulation` sin identificadores de sistema (una extracción lanzaría), el resumen publica lo servido por posición y no por colono, y el puerto de la partida está en `SessionPorts.cs` (reclamado por r323). Fila pendiente en la épica.
- TD-321 (con 0 l, elegir en el paso siguiente): toca `ServiceDecision.cs`. Sigue abierta.
- El puerto `IHomeCellSource` y `IWaterSource.Deposit` se quedan sin uso desde necesidades: su retirada toca `SessionPorts.cs` y `AbsentPorts.cs`. Fila pendiente en la épica.
- Fundadores: historia 020.

## Dependencias
Después de integrar `sesion/r748-errores-ciclo` (toca `SessionStates.cs`) y de la historia 018 (toca `NeedsStepProcess.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
