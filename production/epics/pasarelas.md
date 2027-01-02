# Épica: Pasarelas
> **Capa**: Funcionalidad · **Estado**: Reactivada para el MVP (usuario, 2026-12-28), solo con la cadena de 12 historias de `production/informes/revisiones/pasarela-plan-2026-12-28.md`; el resto sigue aplazado · **Historias**: 9 (6 listas, 3 bloqueadas; contadas el 2026-12-16, con la 029c)
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada; pasarela, CA-60 y CA-94) · **Pruebas**: `pruebas.md` del mismo subsistema · **Módulo**: Caminos (`TheGrass.Simulation.Roads`; `Routing`)
> **Manifiesto de control**: el de caminos (2026-12-08b) · Creada el 2026-12-16 por decisión del usuario tras el `/scope-check` de caminos (FAIL: +91 % de historias sobre el plan): sin vados, la primera versión jugable no cruza el río; la pasarela sale de la épica de caminos.

## Visión general
Cruzar un cauce con un camino elevado: nodos de tablero en la rejilla de rutas, el tablero en `Passability` y en las zonas, pilares que se guardan en el tramo, reglas desde `data/`, fuente real de la rejilla con altura libre, vanos medidos en pasarelas largas y los textos de los motivos nuevos. No es necesaria para dibujar y ver un camino en el valle; por eso se aplaza.

Las historias siguen en `production/stories/caminos/` (sus enlaces no se mueven). La 029c (pilares en el tramo) pasó aquí el 2026-12-16: los pilares son de la pasarela. El guardado de caminos (021a) se hace sin ellos y la 029c amplía después su sección.

## Decisiones que la gobiernan
- CA-60 y CA-60b (2026-12-16): celda de 2 m, 1,00 m se sube, 1,50 m no; D124 matiza la regla 12.
- Hidrología CA-19g (crecida que pasa del tablero): su criterio de montaje (CA-MON019-7) queda aquí aplazado con la épica.
- Caminos CA-53g, «el rescate nunca lleva dentro de una pasarela»: aplazado aquí desde caminos 020 (2026-12-16).

## Historias
| # | Historia | Tipo | Estado | ADRs | Prioridad |
|---|---|---|---|---|---|
| 018 | Pasarela: tablero y paso cortado | Integración | Lista (tras 029a y 029b) | 0014 | P-R |
| 029a | Pasarela: nodos de tablero en la rejilla de rutas | Lógica | Lista | 0014, 0004 | P-R |
| 029b | Pasarela: el tablero en `Passability` y en las zonas | Lógica | Bloqueada (029a) | 0014 | P-R |
| 029c | Pasarela: los pilares se guardan en el tramo | Integración | Lista | 0016, 0006, 0012 | P-R |
| 029d | Pasarela: reglas desde `data/` y obstáculos reales en el plano | Integración | Lista | 0016, 0007, 0029 | P-R |
| 029e | Pasarela: fuente real de la rejilla, con tableros y altura libre | Integración | Bloqueada (029a, 029b) | 0014, 0008, 0029 | P-R |
| 029f | Pasarela: medir los vanos sobre caminos en una pasarela larga | Integración | Lista | 0016 | P-R |
| 029g | Pasarela: textos de los seis motivos nuevos | Datos | Hecha | 0027, 0026, 0016 | — |
| 042 | [Rampa automática desde una pasarela](../stories/caminos/historia-042-rampa-automatica-desde-una-pasarela.md) | Lógica | Implementada | 0016 | — |
| 010d | La pasarela al construir | Integración | Bloqueada (024a, 024b, 024c, 018, 010c) | 0003, 0016, 0014 | P-R |
| 045 | [La tierra no tapa el tablero](../stories/caminos/historia-045-la-tierra-no-tapa-el-tablero-a-media-distancia.md) | Visual | Implementada | 0016, 0017 | — |
| 046 | [Sin escalón en los bordes del tablero](../stories/caminos/historia-046-sin-escalon-en-los-bordes-del-tablero.md) | Lógica | Lista | 0016 | 043 |
| — | [Montaje 031: las pasarelas en la raíz](../stories/montaje/historia-031-pasarelas-en-la-raiz.md) (es de la épica de montaje; no cuenta en el recuento de esta) | Integración | Bloqueada (épica aplazada; 018, 029c, 029d, 029e, 010d, montaje 019c) | 0029, 0012, 0014, 0016 | — |

## Pendiente
Decisiones o propuestas que la alimentan y todavía no tienen historia (`.claude/rules/spikes.md`).

| Id | Pendiente | Decisión o fuente (ruta:ancla) | Spike (Destino) | Disparador |
|---|---|---|---|---|
| PA1 | `[PREGUNTA]` Guías de alineación en la herramienta Pasarela: «propuesta sin probar» en la especificación; no hay prueba ni decisión del usuario. Se adopta, se prueba o se descarta con su motivo | `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md`, regla 11 (línea 239) | `prototypes/alineacion-trazado/INFORME.md`, `## Destino`, fila L15a | Primera historia de presentación de la herramienta Pasarela (H8 de `production/informes/revisiones/auditoria-spikes-2026-12-19.md`) |
| PA2 | Criterio pendiente (CA-70): bajo el tablero crece hierba, pero menos. Las celdas bajo tablero siguen libres (no son camino construido) y reciben `c_tablero` = `sombra_pasarela`, clave nueva en `data/` cuyo valor hay que preguntar al usuario. La fórmula la trae vegetación 007; el paso diario (vegetación 028) pasa 0 mientras no haya pasarelas | `docs/10-sistemas/ecologia/vegetacion/especificacion.md`, F8 y pregunta 33 | — | La historia que publique las celdas bajo tablero (029b o 029e) y el montaje 031 |
| PA3 | Una pasarela confirmada y sin terminar no se ve: la malla solo dibuja las que están en pie y el suelo ya no la pinta. En el MVP no se da (obra al instante) | — | previa r1085 | La primera historia que haga que la obra de un camino dure |
| PA4 | Excavar o amontonar bajo una pasarela hecha no la toca: el pilar puede quedar en el aire o el tablero enterrado. La especificación (regla 12) dice que se borra; recomendado en su lugar que el pilar se alargue hasta 8 m (cambiaría la especificación). Aplazado por el usuario el 2026-12-28 | `docs/10-sistemas/logistica/caminos/especificacion.md`, regla 12 | — | caminos 014b-3, después del MVP |
| PA5 | La tierra que comparten los caminos de los dos extremos de una pasarela se cobra dos veces si se ordenan en pausa (4 m: 3,7 % de media, 23,5 % como máximo), y los colonos harían ese trabajo dos veces. Contar el trabajo de cada tramo con la tierra que falta al empezarlo. El usuario decidió el 2027-01-02 corregirlo cuando haya colonos | `production/stories/caminos/historia-046-sin-escalon-en-los-bordes-del-tablero.md`, «Cifras y decisiones» | — | La historia en que los colonos hagan las obras: la primera que gaste `Segment.Work` (`Segments.cs`, `WorkOrders.WorkOf`) |

## Orden
029a → 029b → 029e → 018 → 010d; 029c, 029d, 029f y 029g son independientes entre sí (029c y 029d antes de la 010d).

## Reglas de la épica
- **MVP (usuario, 2026-12-28):** se lanzan las 12 historias y el orden del plan de la pasarela, sin esperar a cerrar la épica de caminos; el orden y los puntos de abajo quedan para el resto de la épica. 018, 029a, 029b, 029e, 029f y 010d-2 no son del MVP.
- Antes de lanzarla hay que escribir su historia de montaje: registro en la raíz de lo suyo (reglas de la pasarela, lector de obstáculos, fuente de la rejilla con tableros, corte por agua), el criterio CA-MON019-7 y CA-53g. Montaje 019 está partida y sus partes no lo incluyen.
