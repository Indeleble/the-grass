# Épica: Números exactos y reglas de calidad de la solución
> **Capa**: Base · **Estado**: Lista · **Historias**: sin crear — `/create-stories numeros-exactos` · **Manifiesto**: 2026-12-03c · **Orden**: 1
> **Especificación**: transversal, sin especificación propia; requisitos de `docs/10-sistemas/partida/tiempo/especificacion.md` y de las especificaciones citadas en cada TR (aprobadas) · **Módulo**: números exactos (`TheGrass.Simulation`)

## Visión general
Cantidades en `long` de unidad mínima, `Ratio` y acumulador racional compartido, y reales en `double` con `DetMath` propio sin FMA, con vectores dorados. Como primera épica de la Base incluye las reglas de calidad de los `.csproj` (`TreatWarningsAsErrors`, `Nullable`) y la ampliación del test de arquitectura (sin `float` salvo la lista cerrada del caudal, sin Godot, sin `Random` ni `DateTime`). Su primera historia hace de piloto del flujo TDD.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0004 | `long` por magnitud, `Ratio`, `RationalAccumulator`; `double` con `DetMath`; exención nominal del caudal `float32` | aprobado |
| ADR-0011 | Reglas de referencias entre ensamblados que comprueba el test de arquitectura | aprobado |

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
- **Bloqueado (ADR-0021, sin escribir):** qué tipos (`DetMath`, `Ratio`) expone `ModApi`, que no puede referenciar `Simulation` (manifiesto, pregunta 2; revisión M8). El resto de la épica no depende.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación de ADR-0004 verificados con test (no hay `pruebas.md` propio)
- Build sin warnings, `dotnet format` y test de arquitectura en verde
- /soak-test sin regresiones si la épica toca la simulación (cuando exista `tools/SimCli`)
