# Épica: Comandos
> **Capa**: Base · **Estado**: Lista · **Historias**: sin crear — `/create-stories comandos` · **Manifiesto**: 2026-12-03c · **Orden**: 4
> **Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (órdenes y repetición) y requisitos de comando de las especificaciones aprobadas · **Módulo**: comandos (`TheGrass.Simulation`)

## Visión general
Única vía de escritura entre dueños: forma del comando, cola única con `CommandKey`, emisores con secuencia, validación al aplicar y rechazo, buzón del jugador sellado por paso, registro de órdenes, huella de confirmación, lotes y atomicidad, registro de dueños de entradas y salidas de recursos y códecs para guardado y repetición.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0003 | Cola única, orden total, validación al aplicar, huella, registro | aprobado |
| ADR-0002 D10 | Crédito de tiempo y viaje encadenado (instante del traspaso) | aprobado |
| ADR-0004 | Cantidades de comando en `long` | aprobado |
| ADR-0007 | IDs de contenido | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-tiempo-003 | Registro de órdenes sellado y cola en pausa | ✅ ADR-0003 |
| TR-trazado-006 | Cola con número de secuencia | ✅ ADR-0003 |
| TR-trazado-002 | Confirmación atómica con huella | ✅ ADR-0003 D7 |
| TR-trazado-005 | Sin deshacer en la simulación | ✅ ADR-0003 D9 |
| TR-trazado-011 | Planos como un comando o como lote | ✅ ADR-0003 D6 |
| TR-recur-005 | Registro de dueños de entradas y salidas | ✅ ADR-0003 D10 |
| TR-ltrans-003 (parte) | Traspasos en la fase 1, sin excepción | ✅ ADR-0003, ADR-0002 D10 |
| TR-tiempo-014 (parte) | Códecs de la cola y secuencias | ✅ ADR-0003 D11 |
| TR-mods-002 | Un mod envía comandos, no escribe estado | ✅ ADR-0003 (parcial: la superficie, ADR-0021) |
| TR-mods-005 (parte) | Descartar los comandos pendientes de un mod que falla | ✅ ADR-0003 D10 (parcial) |

Los comandos concretos de cada sistema (terra-004, recur-001, recur-003, nec-005, proc-002, obras-004, edif-003, suelo-006, veg-008, cult-002, min-001, ciclo-007, ctrans-004, ohid-002, panel-004) se cierran en la épica de su sistema.

## Bloqueos
- **Bloqueado (ADR-0021, sin escribir):** superficie de comandos en `ModApi`, límites y reintentos de un mod que falla (TR-mods-002, TR-mods-005).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación de ADR-0003 verificados con test (códec ida y vuelta, repetición desde el registro)
- /soak-test sin regresiones
