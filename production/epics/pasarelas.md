# Épica: Pasarelas
> **Capa**: Funcionalidad · **Estado**: Aplazada (después del primer hito visible) · **Historias**: 8 (5 listas, 3 bloqueadas; contadas el 2026-12-16)
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada; pasarela, CA-60 y CA-94) · **Pruebas**: `pruebas.md` del mismo subsistema · **Módulo**: Caminos (`TheGrass.Simulation.Roads`; `Routing`)
> **Manifiesto de control**: el de caminos (2026-12-08b) · Creada el 2026-12-16 por decisión del usuario tras el `/scope-check` de caminos (FAIL: +91 % de historias sobre el plan): sin vados, la primera versión jugable no cruza el río; la pasarela sale de la épica de caminos.

## Visión general
Cruzar un cauce con un camino elevado: nodos de tablero en la rejilla de rutas, el tablero en `Passability` y en las zonas, pilares que se guardan en el tramo, reglas desde `data/`, fuente real de la rejilla con altura libre, vanos medidos en pasarelas largas y los textos de los motivos nuevos. No es necesaria para dibujar y ver un camino en el valle; por eso se aplaza.

Las historias siguen en `production/stories/caminos/` (sus enlaces no se mueven). La 029c (pilares en el guardado) **se queda en caminos** porque la 021 (guardado) depende de ella.

## Decisiones que la gobiernan
- CA-60 y CA-60b (2026-12-16): celda de 2 m, 1,00 m se sube, 1,50 m no; D124 matiza la regla 12.
- Hidrología CA-19g (crecida que pasa del tablero): su criterio de montaje (CA-MON019-7) queda aquí aplazado con la épica.

## Historias
| # | Historia | Tipo | Estado | ADRs | Prioridad |
|---|---|---|---|---|---|
| 018 | Pasarela: tablero y paso cortado | Integración | Lista (tras 029a y 029b) | 0014 | P-R |
| 029a | Pasarela: nodos de tablero en la rejilla de rutas | Lógica | Lista | 0014, 0004 | P-R |
| 029b | Pasarela: el tablero en `Passability` y en las zonas | Lógica | Bloqueada (029a) | 0014 | P-R |
| 029d | Pasarela: reglas desde `data/` y obstáculos reales en el plano | Integración | Lista | 0016, 0007, 0029 | P-R |
| 029e | Pasarela: fuente real de la rejilla, con tableros y altura libre | Integración | Bloqueada (029a, 029b) | 0014, 0008, 0029 | P-R |
| 029f | Pasarela: medir los vanos sobre caminos en una pasarela larga | Integración | Lista | 0016 | P-R |
| 029g | Pasarela: textos de los seis motivos nuevos | Datos | Lista | 0027, 0026, 0016 | — |
| 010d | La pasarela al construir | Integración | Bloqueada (024a, 024b, 024c, 018, 010c) | 0003, 0016, 0014 | P-R |

## Orden
029a → 029b → 029e → 018 → 010d; 029d, 029f y 029g son independientes entre sí.

## Reglas de la épica
- No se lanza ninguna hasta cerrar el primer hito visible y la épica de caminos.
- Antes de lanzarla hay que volver a poner en montaje 019 el registro de lo suyo (reglas de la pasarela, lector de obstáculos, fuente de la rejilla con tableros) y el criterio CA-MON019-7.
