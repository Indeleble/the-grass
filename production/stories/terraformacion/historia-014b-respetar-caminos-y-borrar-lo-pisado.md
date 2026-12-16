# Historia 014b: Respetar caminos y borrar lo pisado

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Partida en 014b-1 a 014b-4 (2026-12-16); no se ejecuta, este archivo queda como índice
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-16

## Contexto
**Especificación**: [terraformación](../../../docs/10-sistemas/mundo/terraformacion/especificacion.md) (estado: aprobado), reglas 8, 11 y 12; [caminos](../../../docs/10-sistemas/logistica/caminos/especificacion.md) (estado: aprobado), reglas 9, 11 y 12
**ADR**: [ADR-0003](../../../docs/40-decisiones/adr-0003-comandos.md), [ADR-0008](../../../docs/40-decisiones/adr-0008-rejilla-del-terreno.md), [ADR-0016](../../../docs/40-decisiones/adr-0016-geometria-compartida.md) y [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) (los cuatro aprobados)

## Partes

| Parte | Criterios | `src/` | Estado | Depende de |
|---|---|---|---|---|
| [014b-1](historia-014b-1-respetar-caminos-franja-y-talud.md) La opción, la franja y el talud contra el camino | CA-17c, CA-32, CA-50c (talud) | 6 | Lista | — |
| [014b-2](historia-014b-2-obra-ajena-sobre-un-camino.md) Solape, quién manda y borrar lo pisado | CA-17d, CA-50c (celdas compartidas), CA-50e, CA-50f | 4-5 | Bloqueada | 014b-1 |
| [014b-3](historia-014b-3-pasarela-bajo-obra-ajena.md) Obra ajena bajo una pasarela | CA-87a, CA-87b | 6 | Bloqueada | 014b-2 |
| [014b-4](historia-014b-4-restos-partidos-y-bordes-absorbidos.md) Encargos de los restos y bordes absorbidos | CA-50d, CA-50g, CA-88a a CA-88d | 6 | Bloqueada | 014b-2 |

Orden: 014b-1 → 014b-2 → 014b-3 → 014b-4. La 014b-3 y la 014b-4 no dependen una de otra, pero comparten `RoadWorkOrders.cs` y `WorkOrderValidation.cs` y no van en paralelo.

## Por qué así
- Son cuatro y no dos (D68): contra el código de `main`, «borrar lo pisado, pasarela y restos» juntos pasan de 10 archivos de `src`, y la pasarela no cabe en la 014b-2 (serían 7).
- Ninguna parte espera a caminos 011, 018 o 024: el lado de caminos entra por `IRoadFootprintReader`, por el puerto de lo pisado (014b-2) y por `IRoadWorkOrders`, y se prueba con dobles.
- De CA-50e, la revalidación misma es de la 025; la 014b-2 deja comprobado lo que la 025 necesita leer.

## Fuera de la partición
En `src/Simulation/Roads/`, sin ficha todavía y necesario para que ocurra en la partida: el `IRoadFootprintReader` real sobre la red (`RoadFootprints`, pendiente desde caminos 010c), el adaptador del puerto de lo pisado (partir y borrar tramos) y la llamada a la sustitución de encargos (014b-4).
