# Historia 010b: Confirmar el plano (partida)

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Partida (2026-12-14, decisión D77): no se implementa
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: —
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Por qué se partió
No estaba lista contra `main`: los pendientes de la 010a (rampa de la unión, tramo que terraformación rechaza, motivo de la unión vecina) y los lectores del estado llevaban la historia más allá de 6 archivos. Se conserva este archivo porque otras historias lo enlazan.

## Partes
| Orden | Historia | Qué |
|---|---|---|
| 1 | [010b-1, el plano listo para confirmar](historia-010b-1-el-plano-listo-para-confirmar.md) | rampa `junction_ramp_m`, rechazos de terraformación y de la unión vecina |
| 1 | [010b-2, la red como lectora y estado](historia-010b-2-la-red-como-lectora.md) | `IRoadNetworkReader`, encargo de cada tramo, lectores del estado |
| 2 | [010b-3, `roads.build`](historia-010b-3-construir-el-plano.md) | comando, códec, manejador; rechazo de D78; CA-96, CA-64 y CA-70 sin pasarela |

## Dependencias
- Las historias que dependían de la 010b dependen ahora de la 010b-3.
