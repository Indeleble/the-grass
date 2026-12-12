---
titulo: Plan de corrección de las revisiones del 2026-12-12
sistema: transversal
estado: borrador
fecha: 2026-12-12
relacionados:
  - production/informes/revisiones/cableado-2026-12-12.md
  - production/informes/revisiones/historias-hidrologia-caminos-2026-12-12.md
  - production/informes/revisiones/historias-terraformacion-render-2026-12-12.md
  - production/informes/revisiones/codigo-hidrologia-001-geometria-caminos-2026-12-12.md
  - production/informes/decisiones-2026-12-12.md
---

# Plan de corrección

Aprobado por el usuario el 2026-12-12 («vamos a arreglar todo lo que dicen los informes»). Máximo 3 sesiones que compilen a la vez; las de solo documentos pueden ir además.

## Fase 0: ahora (solo documentos)
| Sesión | Modelo | Qué |
|---|---|---|
| `r8-adr-raiz` | Fable | ADR-0029, raíz de composición (D2), en borrador con alternativas. Cubre también C3 (`attributes.daily`), A4 (una sola vía de mods), C6 (puertos neutros), A1 (puente necesidades-recursos) y A7 (franjas a `data/`) |
| `r8-historias` | Opus | Corrige caminos 003-022 y terraformación; crea las historias que faltan (agua en sitios, geometría de pasarela, 014a/014b, 012b, Bloqueado y revalidación, datos de generación); reparte criterios sin dueño; aplica D3 |

## Fase 1: al terminar las sesiones r5
1. Integrar `r5-cierre`, revisar en Opus hidrología 002-004 y caminos 001-002, e integrar `r5-hidrologia`.
2. Registro de deuda: hallazgos del código (6), cerrar TD-318 y TD-408 tras comprobarlo, poner historia a TD-314 y TD-359.
3. Sesión admin (Sonnet): D1 (regla 15 y CA-19c) y D4 (995 m³) en la especificación de hidrología; TR-terra-009.
4. Sesión de historias (Opus): hidrología 005-029, render 006-021 (partir 006 y 015) e historia de corrección del canal profundo (D5).

## Fase 2: código que no depende del ADR
| Bloque | Qué | Modelo |
|---|---|---|
| Códecs | C2 (TD-314, TD-378): códec de todos los comandos con manejador | Opus |
| Geometría | TD-245, TD-305 y su test con perfil variable; hallazgos 2-6 del código. Antes de caminos 004-005 | Opus |
| Agua | Validador cruzado de `data/water/core/` | Sonnet |
| Hilos y eventos | A2 (TD-402, TD-359), A5 (TD-287), A6 (TD-325), M1 (registro de órdenes), M3 (auditoría F4) | Opus |
| Canal | D5: orillas en talud; CA-27 sin `Skip`, 100 semillas | Sonnet |

## Fase 3: montaje (necesita ADR-0029 aprobado por el usuario)
1. Raíz de composición y carga única del juego base (C1, A7, M2).
2. Cadena diaria del ciclo de vida (C3, C4; TD-232, 266, 269, 273).
3. Proceso de necesidades de la fase 2 (C5; TD-285) y puente con recursos (A1).
4. SimCli con mundo real y primera línea base del soak.
5. Revisión en Opus del montaje.

## Fase 4: seguir la base
Hidrología 005 en adelante, terraformación hasta 014a, caminos. Queda además fuera de estos informes el cierre de 41 historias `Implementada`.

## Revisiones programadas

| Revisión | Modelo | Cuándo se lanza | Dónde salta el aviso |
|---|---|---|---|
| Equivalencia GPU / gemela en CPU | Fable | Antes de implementar hidrología 029, 029b y 029c | Dependencias de la historia 029 |
| Replantear el método de ramblas y canal profundo | Opus o Fable | Solo si tras la sesión `r34-generacion` el barrido de 100 semillas sigue en rojo | Informe de esa sesión |

## Decisiones
- D1-D5: contestadas (`decisiones-2026-12-12.md`).
- Alcance de terraformación antes del primer camino: `[PREGUNTA: aplicada la recomendada: la mínima, hasta 014a; los acopios después]`.
- Pendiente del usuario: aprobar ADR-0029 (abre la fase 3).
