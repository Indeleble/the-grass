# Historia 015b: Montar la captura desde la réplica y poner precio al plano

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Partida (2026-12-17) en 015b-1, 015b-2 y 015b-3
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01

## Por qué se partió
La ficha contaba 4 archivos suponiendo que la tasación se reutilizaba sobre la captura sin más. Contra `main` (2026-12-17) no es así: `WorkOrderValidation` recibe `WorkOrders` y `ClearingOfStores` concretos y lee ocupación, bloqueo por canal, encargos, muros y acopios, que no se publican. Con el puerto, los lectores de la captura y el montaje en `Presentation` salen más de 5 archivos de producción.

## Qué se publica y dónde
| Lo que lee la tasación | Se publica en | Llega a la captura en | Lo lee |
|---|---|---|---|
| Cota del suelo | ya publicado (`Relief`) | 015a | 015b-2 |
| Columna | ya publicado, por región (014b) | 015a | 015b-2 |
| `Occupancy` e `IsColumnLocked` | [022](historia-022-ocupacion-y-bloqueo-por-canal-publicados.md), por región | 015a | 015b-2 |
| Red de caminos | 013a; en la raíz, 013b | 015a | 015b-2 |
| Encargos, muros, acopios y previsión | [023](historia-023-ordenes-muros-y-acopios-publicados.md); en la raíz, [024](historia-024-publicador-de-encargos-en-la-raiz.md) | 015a (referencia) | 015b-2 |

## En qué se partió
- [015b-1](historia-015b-1-la-tasacion-lee-encargos-y-acopios-por-puerto.md): puerto; `WorkOrderValidation` lee encargos y acopios por interfaz.
- [015b-2](historia-015b-2-lector-de-tierras-de-la-captura.md): la tasación sobre la captura da lo mismo que sobre el estado (CA-H015b-1 y 4).
- [015b-3](historia-015b-3-montar-la-captura-desde-la-replica.md): montar la captura en `Presentation` y declarar la región (CA-H015b-2, 3, 5 y 6).

No se implementa nada desde esta ficha.
