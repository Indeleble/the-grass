# Épica: Números exactos y reglas de calidad de la solución
> **Capa**: Base · **Estado**: Hecha (soak pendiente hasta que exista SimCli) · **Historias**: 22 (22 hechas; contadas en las cabeceras el 2026-12-12) · **Manifiesto**: 2026-12-04c · **Orden**: 1
> **Especificación**: transversal, sin especificación propia; requisitos de `docs/10-sistemas/partida/tiempo/especificacion.md` y de las especificaciones citadas en cada TR (aprobadas) · **Módulo**: números exactos (`TheGrass.ModApi.Numerics` y `TheGrass.Simulation.Numerics`)

## Visión general
Cantidades en `long` de unidad mínima, `Ratio` y acumulador racional compartido, y reales en `double` con `DetMath` propio sin FMA, con vectores dorados. Como primera épica de la Base incluye las reglas de calidad de los `.csproj` (`TreatWarningsAsErrors`, `Nullable`) y la ampliación del test de arquitectura (sin `float` salvo la lista cerrada del caudal, sin Godot, sin `Random` ni `DateTime`). Su primera historia hace de piloto del flujo TDD.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0004 | `long` por magnitud, `Ratio`, `RationalAccumulator`; `double` con `DetMath`; exención nominal del caudal `float32` | aprobado |
| ADR-0011 | Reglas de referencias entre ensamblados que comprueba el test de arquitectura | aprobado |
| ADR-0021 D1, D6 | Los tipos numéricos exactos viven en `ModApi`; superficie con versión y lista dorada | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-determinismo-003 | Reales deterministas y trascendentes reproducibles | ✅ ADR-0004 |
| TR-determinismo-004 | Cantidades exactas con un solo criterio | ✅ ADR-0004 |
| TR-determinismo-005 (parte numérica) | Mismo resultado con 1 y con N hilos: reducciones en orden fijo | ✅ ADR-0004 D9 |
| TR-tiempo-002 | Tiempo con aritmética exacta | ✅ ADR-0004 |
| TR-tiempo-009 | Flujos × k con acumulador racional sin deriva | ✅ ADR-0004 D3 |
| TR-agua-023 | Exención del caudal `float32` en el test de arquitectura (la lista se rellena con el estado del agua) | ✅ notas de ADR-0001 y ADR-0004 |

Los demás TR que cita ADR-0004 (terra-003, alm-002, nec-002, obras-001, edif-001, trab-002, suelo-005, proc-003, proc-004, recur-002, clima-002, cult-004, ciclo-002, atrib-001, ocio-006, cam-010, mapa-009) usan estos tipos y se cierran en la épica de su sistema.

## Bloqueos
Sin bloqueos por ADR. ADR-0021 (aprobado el 2026-12-03, D1) cierra qué tipos expone `ModApi`: cantidades, `Ratio`, `RationalAccumulator`, `DetMath` y `Distributions` viven en `src/ModApi/Numerics/`. `Apportion` y la suma por particiones se quedan en `Simulation`.

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Ratio, la fracción exacta (piloto TDD)](../stories/numeros-exactos/historia-001-ratio-exacto.md) · S | Lógica | Hecha (2026-12-04; soak aplazado hasta SimCli) | 0004 |
| 013 | [Mover `Ratio` a `ModApi`](../stories/numeros-exactos/historia-013-mover-ratio-a-modapi.md) · S · refactor, tras la 001 y antes de la 012 | Lógica | Hecha (2026-12-04; soak aplazado hasta SimCli) | 0021, 0004 |
| 012 | [`default(Ratio)` vale 0/1](../stories/numeros-exactos/historia-012-ratio-default-cero.md) · S · va tras la 013 y antes de la 003 | Lógica | Hecha (2026-12-04; soak aplazado hasta SimCli) | 0004, 0021 |
| 014 | [Cantidades y `Ratio` comparables](../stories/numeros-exactos/historia-014-cantidades-comparables.md) · S · tras la 002 y antes de la 003 (decisión del usuario, 2026-12-04) | Lógica | Hecha (2026-12-04; soak aplazado hasta SimCli) | 0004, 0021 |
| 002 | [Cantidades en `long` por magnitud](../stories/numeros-exactos/historia-002-cantidades-por-magnitud.md) · M | Lógica | Hecha (2026-12-04; soak aplazado hasta SimCli) | 0004 |
| 003 | [Acumulador racional sin deriva](../stories/numeros-exactos/historia-003-acumulador-racional.md) · S | Lógica | Hecha (2026-12-04; soak aplazado hasta SimCli) | 0004 |
| 004 | [Reparto entero que conserva el total](../stories/numeros-exactos/historia-004-reparto-entero.md) · S | Lógica | Hecha (2026-12-04; soak aplazado hasta SimCli) | 0004 |
| 005 | [Test de arquitectura: `float` y matemáticas no deterministas](../stories/numeros-exactos/historia-005-test-arquitectura-numeros.md) · M | Lógica | Hecha (2026-12-04) | 0004, 0001 |
| 006 | [Test de arquitectura: azar, reloj y referencias](../stories/numeros-exactos/historia-006-test-arquitectura-azar-y-referencias.md) · S | Lógica | Hecha (2026-12-04; solo tests, sin soak) | 0005, 0011, 0007, 0006 |
| 007 | [`DetMath` exponencial y logaritmo](../stories/numeros-exactos/historia-007-detmath-exp-log.md) · M | Lógica | Hecha (2026-12-04; soak aplazado hasta SimCli) | 0004 |
| 008 | [`DetMath` seno, coseno, potencias y conversión](../stories/numeros-exactos/historia-008-detmath-trig-potencias-conversion.md) · M | Lógica | Hecha (2026-12-04; soak aplazado hasta SimCli) | 0004 |
| 009 | [Distribuciones reales](../stories/numeros-exactos/historia-009-distribuciones.md) · M | Lógica | Hecha (2026-12-04; soak aplazado hasta SimCli) | 0004, 0005 |
| 010 | [Sumas de `double` en orden fijo](../stories/numeros-exactos/historia-010-reducciones-en-orden-fijo.md) · S | Lógica | Hecha (2026-12-04; soak aplazado hasta SimCli) | 0004 |
| 011 | [Test de superficie de `ModApi`](../stories/numeros-exactos/historia-011-tipos-numericos-en-modapi.md) · S | Integración | Hecha (2026-12-04; sin cambios en la simulación, sin soak) | 0021, 0004 |
| 015 | [Test de arquitectura: otras puertas a las matemáticas no deterministas](../stories/numeros-exactos/historia-015-test-arquitectura-huecos-double-y-vectores.md) · S · tras la 005 (decisión del usuario, 2026-12-04) | Lógica | Hecha (2026-12-04; solo tests, sin soak) | 0004 |
| 016 | [Test de arquitectura: `Complex`, `Half`, `NFloat`, `BigInteger.Log` y otras puertas al reloj, al azar y al hash](../stories/numeros-exactos/historia-016-test-arquitectura-complex-half-nfloat.md) · M · tras la 015 y la 006 (decisión del usuario, 2026-12-04) | Lógica | Hecha (2026-12-04; solo tests, sin soak) | 0004, 0005 |
| 017 | [La superficie de `ModApi` obliga a subir la versión](../stories/numeros-exactos/historia-017-version-de-modapi-vigilada.md) · S · deuda, antes de azar-determinista 008 | Integración | Hecha (2026-12-05; solo tests, sin soak) | 0021 |
| 018 | [Limpieza del comprobador de APIs prohibidas](../stories/numeros-exactos/historia-018-limpieza-del-comprobador-de-apis.md) · M · deuda | Lógica | Hecha (2026-12-05; solo tests, sin soak) | 0004, 0005 |
| 019 | [Limpieza de los tests numéricos](../stories/numeros-exactos/historia-019-limpieza-de-tests-numericos.md) · S · deuda | Lógica | Hecha (2026-12-05; solo tests, sin soak) | 0004 |
| 020 | [Huecos del comprobador de hash de textos](../stories/numeros-exactos/historia-020-deuda-de-huecos-del-comprobador-de-hash.md) · M · deuda | Lógica | Hecha (2026-12-05; solo tests, sin soak) | 0005 |
| 021 | [Deuda del volcado de la superficie de `ModApi`](../stories/numeros-exactos/historia-021-deuda-del-volcado-de-modapi.md) · M · deuda | Integración | Hecha (2026-12-05; sin soak) | 0021 |
| 022 | [Volcado de `ModApi`: nulabilidad y `this`](../stories/numeros-exactos/historia-022-volcado-de-modapi-nulabilidad-y-this.md) · S · deuda | Lógica | Hecha | 0021 |

**Readiness de la 001** (`/story-readiness`, 2026-12-03): **READY**. Especificación aprobada, ADR-0004 aprobado y en su versión (2026-11-30), manifiesto 2026-12-03c, 2 archivos, 4 criterios más rendimiento, sin dependencias ni preguntas abiertas. Dos salvedades: TR-determinismo-004 figura como `resuelto` (vigente según la leyenda del registro; la lista de la skill dice `activo`), y antes de `/dev-story` hace falta el permiso del usuario para las dos carpetas nuevas.

Orden: 001 → 013 → 012 → 002 a 010 → 011. La 013 mueve `Ratio` a `ModApi` (ADR-0021 D1); la 012 (`default(Ratio)` = 0/1) va antes que la 003, que ya almacena `Ratio`.

Notas de la división (2026-12-03):
- Las reglas de calidad de los `.csproj` ya están en `Directory.Build.props`: ninguna historia las crea.
- Carpetas nuevas `src/Simulation/Numerics/` y `tests/Simulation.Tests/Numerics/`: permiso del usuario antes de la 001. `src/ModApi/Numerics/`: permiso antes de la 013.
- El criterio 8 de ADR-0005 (arquitectura) se cubre aquí, en la 006. Los criterios 2, 3 y 5 de ADR-0004 (otra CPU, juego exportado, hash de SimCli) quedan sin historia: dependen de un segundo equipo, del juego exportado y de la épica del bucle.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: historia 010 con la pieza mínima de suma por particiones; el reparto entre hilos es de bucle-y-hash]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: dominio inicial de DetMath, el probado en SP-4 (historia 007)]`
- Revisión del qa-tester: **NOT ASSESSED** (sesión sin subagentes).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación de ADR-0004 verificados con test (no hay `pruebas.md` propio)
- Build sin warnings, `dotnet format` y test de arquitectura en verde
- /soak-test sin regresiones si la épica toca la simulación (cuando exista `tools/SimCli`)

## Cierre
Cerrada el 2026-12-04 con sus 16 historias hechas y reabierta el mismo día para las historias de deuda 017 a 019 (017 a 019 hechas el 2026-12-05; las de deuda 020 y 021, añadidas ese día, quedan hechas también). Quedan pendientes fuera de ella: el soak de las historias que cambian la simulación (cuando exista `tools/SimCli`) y los criterios 2, 3 y 5 de ADR-0004 (otra CPU, juego exportado, hash de SimCli), que no tienen historia.
