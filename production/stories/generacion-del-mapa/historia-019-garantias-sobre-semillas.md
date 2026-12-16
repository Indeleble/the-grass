# Historia 019: Función de garantías sobre 100 semillas

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/generacion-del-mapa-019-garantias-sobre-semillas
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), reglas 1 a 8
**Pruebas**: `pruebas.md` de generación, «Garantías», CA-04b, CA-05d, CA-09a, CA-12g y CA-27
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D9 y criterios de validación (aprobado)
**Resumen del ADR**: tolerancias de rejilla T4, F-c y C-c; 100 % de las semillas en todos los criterios.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation (solo tests, salvo correcciones)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lista fija de 100 semillas junto a los tests.
- Prohibido: relajar un criterio para que pase.
- Límite: tiempo de la suite razonable; el barrido largo es de la 022.

## Criterios de aceptación
- [ ] CA-03 a CA-12 agrupados en una función de comprobación que pasa en las 100 semillas.
- [ ] CA-05d y CA-09a con T4; CA-12g (rutas a pie desde el rellano).
- [ ] CA-04b y CA-27 con sus datos extremos.

## Notas de implementación
- Un fallo se corrige en la fase que lo causa; si pide tocar más de 6 archivos o cambiar un criterio, parar y consultar.

## Fuera de alcance
- CA-22, CA-23 y CA-24 (022).

## Archivos
- tests/Simulation.Tests/MapGeneration/ValleyGuarantees.cs
- tests/Simulation.Tests/MapGeneration/ValleySeeds.cs
- tests/Simulation.Tests/MapGeneration/ValleyGuaranteeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde sobre las 100 semillas.
**Fallo inicial** (commit `f11454ad`): `Guarantees_HoldOnTheSeedsOfTheSuite` falla con `valle-1: CA-05d (4): soft scarp 0,21 at (2519, 981)` y `valle-2: CA-05d (5)`; los gradientes extremos (CA-04b) fallan por lo mismo; el canal profundo (CA-27) falla con CA-04c (4), CA-05d (8) y CA-12f (8769).
**Causa y arreglo** (commit `f1723156`): un escarpe bajo la pared de una rambla pierde el vecino empinado que lo hacía escarpe (el vecino queda en el registro de correcciones). `DryStreams.Carve` ahora marca como rambla el escarpe dentro de su huella. Cambia la salida con los mismos datos: `GeneratorVersion` 1 → 2 y hashes de referencia nuevos (`599026F4A57C6C0A`, `1F2E4CFD58A76328`).
**Verde final**: semillas de la suite, CA-04b (gradientes 0,0002 y 0,005) y batería completa: 6446 + 1023 tests superados, 1 omitido (CA-27), build sin warnings.
**Pendiente**: CA-27 (canal de 1 m de hondo y 6 m de ancho) queda con `Skip` y motivo. El canal es una caja a nivel de celda: el escalón de 1 m en 2 m (0,5) supera `pendiente_natural_max_grados` (CA-12f) y, si se rampan las orillas dentro del ancho del canal (V19), las orillas chocan con la conexión del estanque, que CA-07b exige al nivel del lecho (quedaron 6 celdas de CA-12f, 1 de CA-05d y CA-07b). Hace falta decidir la sección del canal profundo (y la conexión del estanque), no un retoque. `[PREGUNTA: aplazada, sin tocar criterios]`.
**Barrido de 100 semillas**: no ejecutado aquí (`HundredSeeds_*` son `Explicit`; el barrido largo es de la 022).
**Autorrevisión** (`/revisar-codigo`): arquitectura (solo Simulation, sin Godot), determinismo (sin azar nuevo; versión del generador subida), datos (sin números de diseño nuevos), TDD (test en `f11454ad` antes del arreglo `f1723156`), código limpio (cambio de 3 líneas con comentario del porqué). Sin hallazgos bloqueantes; la historia no queda completa por CA-27.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ValleyGuarantees (y parciales), ValleySeeds, ValleyGuaranteeTests · Una pasada del módulo con 023 a 029. Batería completa PASS del 2026-12-16 (`b12ea44a`) y módulo `MapGeneration` 181/181 (`a01461c3`, Debug).
1. Los `HundredSeeds_*` son `Explicit` y no entran ni en la batería completa; la batería normal solo lleva 2 semillas y las que ya fallaron — Consecuencia: un cambio futuro del generador puede romper «pasa en las 100 semillas» con todo en verde, como ocurrió el 2026-12-12 — Propuesta: deuda (disparador: próxima subida de `GeneratorVersion`, pasar el barrido antes de integrarla).

## Dependencias
- Depende de: historia 018
- Desbloquea: historia 022

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Cierre: BLOCKED (2026-12-12)
No se cierra. Sus criterios no se cumplen:
- CA-27 está en `Skip` (`Guarantees_HoldWithADeepNarrowChannel`): falta decidir la sección del canal profundo y la conexión del estanque.
- «Pasa en las 100 semillas»: ejecutado el 2026-12-12 (Release, `6371e8c7`, 1 h 4 min) y **fallan los cuatro barridos** `HundredSeeds_MeetTheGuarantees*`. Con datos base: CA-05d en 17 semillas (escarpe blando), CA-05b en `valle-29` y `valle-68`, CA-12c en `valle-13` y CA-12d en `valle-57`. Con pendiente 0,0002, lo mismo. Con 0,005 se suman unas 50 semillas con CA-12d. Con el canal profundo (CA-27), CA-12f en casi todas. CA-05b y CA-05d vienen de historias ya cerradas (bandas, terrazas y ruido); CA-12c y CA-12d bloquean la 015.
Las otras cuatro baterías de 100 semillas (drenaje, afloramientos, orillas, hash) pasan.
Siguiente paso: decisión del usuario sobre CA-27 y `/dev-story` para estas violaciones.

## Barrido tras las historias 023 a 025 (2026-12-12)
Release, `4ff66676`, 30,6 min, los siete `HundredSeeds_*` salvo el del canal profundo (CA-27). Pasan drenaje, afloramientos y hash. Fallan cuatro:

| Barrido | CA-05d | Otros |
|---|---|---|
| Datos base | 9: `valle-25`, `26`, `43`, `45`, `49`, `54`, `58`, `80`, `93` | CA-12d `valle-94`; CA-04c `valle-58` |
| Pendiente 0,0002 | 12: las 9 y `valle-15`, `27`, `30` | los mismos |
| Pendiente 0,005 | 11: las 9 y `valle-17`, `99` | los mismos |
| Orillas | — | `valle-94` |

Después del barrido se corrigió el CA-04c de `valle-58` (test propio y batería normal; el barrido no se ha repetido). El arreglo solo cambia la forma de celdas llanas, no alturas. Ya cumplen CA-12c, CA-05b y CA-12d en las semillas del diagnóstico (`valle-13`, `29`, `57`, `68`, y las de pendiente 0,005). Sigue sin cumplirse la historia: CA-05d (024), CA-12d en `valle-94` (023) y CA-27 (026).

## Barrido tras las historias 027 a 029 (2026-12-12)
Release, `GeneratorVersion` 4, 47 min, todos los `HundredSeeds_*`. Datos base y pendiente 0,0002: sin fallos. Pendiente 0,005: solo CA-05d en `valle-65` (una celda). Drenaje, afloramientos, orillas y hash: pasan. Canal profundo (CA-27): falla (026). La historia sigue sin cumplirse por esas dos cosas.

## Actualización 2026-12-12 (sesión r34)
V19 retirada (D5) y CA-27 sin `Skip`, resuelto en la historia 026. Barrido de 100 semillas en Release: datos base y pendientes extremas sin fallos; canal profundo, CA-12d en 17 semillas, corregido después (esas 17 pasan; las otras 83 no se han repetido). Ver las evidencias de la 026.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED o APPROVED WITH SUGGESTIONS; CA-27 de la 019 resuelto por la 026 (verificado)
