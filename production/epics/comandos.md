# Épica: Comandos
> **Capa**: Base · **Estado**: Lista · **Historias**: 19 (15 hechas, 4 implementadas sin cerrar; contadas en las cabeceras el 2026-12-13) · **Manifiesto**: 2026-12-04c · **Orden**: 4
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
| ADR-0021 D7, D8 | Fachadas tipadas, `ICommandResults`, descarte al fallar, sin suspensión | aprobado |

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
| TR-mods-002 | Un mod envía comandos, no escribe estado | ✅ ADR-0003, ADR-0021 D7 |
| TR-mods-005 (parte) | Descartar los comandos pendientes de un mod que falla | ✅ ADR-0003 D10, ADR-0021 D8 |

Los comandos concretos de cada sistema (terra-004, recur-001, recur-003, nec-005, proc-002, obras-004, edif-003, suelo-006, veg-008, cult-002, min-001, ciclo-007, ctrans-004, ohid-002, panel-004) se cierran en la épica de su sistema.

## Bloqueos
Sin bloqueos por ADR. ADR-0021 (aprobado) fija la superficie (historia 015), el descarte y la falta de reintento; el presupuesto de operaciones va al vertical slice (bucle-y-hash 025) y las fachadas de edificios y obras, con esos sistemas.

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Tipos de comando, registro y forma](../stories/comandos/historia-001-tipos-de-comando-y-forma.md) · M | Lógica | Hecha | 0003, 0007 |
| 002 | [`CommandKey`: orden total](../stories/comandos/historia-002-clave-de-orden.md) · S | Lógica | Hecha | 0003 |
| 003 | [Cola y emisores](../stories/comandos/historia-003-cola-y-emisores.md) · M | Lógica | Hecha | 0003 |
| 004 | [Resultados, rechazos y diagnóstico](../stories/comandos/historia-004-resultados-y-rechazos.md) · S | Lógica | Hecha | 0003 |
| 005 | [Atomicidad entre dueños](../stories/comandos/historia-005-atomicidad-entre-duenos.md) · S | Lógica | Hecha | 0003 |
| 006 | [Test de arquitectura de comandos](../stories/comandos/historia-006-test-arquitectura-comandos.md) · S | Lógica | Hecha | 0003 |
| 007 | [Buzón del jugador](../stories/comandos/historia-007-buzon-del-jugador.md) · M | Lógica | Hecha | 0003 |
| 008 | [Registro de órdenes y repetición](../stories/comandos/historia-008-registro-de-ordenes.md) · M | Lógica | Hecha | 0003 |
| 009 | [Instante y viaje encadenado](../stories/comandos/historia-009-instante-y-viaje-encadenado.md) · S | Lógica | Hecha | 0003, 0002 |
| 010 | [Dueños de entradas y salidas de recursos](../stories/comandos/historia-010-registro-de-duenos-de-recursos.md) · S | Lógica | Hecha | 0003, 0007 |
| 011 | [Retención por llamada de mod](../stories/comandos/historia-011-retencion-por-llamada-de-mod.md) · S | Lógica | Hecha | 0003 |
| 012 | [Huella de confirmación](../stories/comandos/historia-012-huella-de-confirmacion.md) · S | Lógica | Hecha | 0003, 0002 |
| 013 | [Códecs y la cola en el hash](../stories/comandos/historia-013-codecs-y-hash-de-la-cola.md) · M | Lógica | Hecha | 0003, 0002 |
| 014 | [Guardar y cargar la cola](../stories/comandos/historia-014-guardar-y-cargar-la-cola.md) · S | Integración | Hecha | 0012, 0003 |
| 015 | [Comandos de mod: ticket y resultado](../stories/comandos/historia-015-comandos-en-modapi.md) · M | Integración | Hecha | 0021, 0003 |
| 016 | [Etapa de nacimientos](../stories/comandos/historia-016-etapa-de-nacimientos.md) · S | Lógica | Hecha | 0003 |
| 017 | [La causa de muerte viaja como entero](../stories/comandos/historia-017-la-causa-de-muerte-viaja-como-entero.md) · S | Lógica | Hecha | 0003 |
| 018 | [La variante de lote es un valor](../stories/comandos/historia-018-la-variante-de-lote-es-un-valor.md) · M | Lógica | Hecha | 0003 |
| 019 | [Entradas y salidas de recursos sin texto ni clases](../stories/comandos/historia-019-entradas-y-salidas-sin-texto-ni-clases.md) · M | Lógica | Hecha | 0003 |
| 020 | [La repetición del registro es fiel y el cierre diferido no se pierde al cargar](../stories/comandos/historia-020-repeticion-del-registro-y-cierre-diferido-al-cargar.md) · M | Lógica | Lista | 0002, 0003 |
| 021 | [La huella del plano tiene versión y no genera basura](../stories/comandos/historia-021-huella-del-plano-con-version-y-sin-basura.md) · S | Lógica | Implementada | 0003, 0016, 0002 |
| 022 | [La cola se lee de un guardado en su propia clase](../stories/comandos/historia-022-la-cola-se-lee-de-un-guardado-en-su-propia-clase.md) · M | Lógica | Lista | 0003 |
| 023 | [La llamada de un mod falla al emitir](../stories/comandos/historia-023-la-llamada-de-un-mod-falla-al-emitir.md) · S | Lógica | Lista | 0003 |

Notas de la división (2026-12-03):
- Las historias 012 y 013 esperan a la 001 de bucle-y-hash (escritor canónico); la 014, al contrato `ISavableState` (`production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md`); la 015, a numeros-exactos 011.
- Carpetas nuevas `src/Simulation/Commands/` y `tests/Simulation.Tests/Commands/` (y `src/Simulation/Hashing/` en la 013): permiso del usuario, no concedido.
- Las decisiones `[PREGUNTA: aplicada la recomendada …]` están en cada historia. Revisión del qa-tester: **NOT ASSESSED** (sesión sin subagentes).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación de ADR-0003 verificados con test (códec ida y vuelta, repetición desde el registro)
- /soak-test sin regresiones
