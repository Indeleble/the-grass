# Historia 010: Confirmar y construir en modo de validación (partida)

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Partida (2026-12-14, decisión D72): no se implementa
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: —
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Por qué se partió
No estaba lista contra `main` (pasarelas sin implementar, sin forma de cancelar el encargo, plano sin costes ni cotas, red sin lector, partida sin montar) y pasaba de 6 archivos. Se conserva este archivo porque otras historias lo enlazan.

## Partes
| Orden | Historia | Criterios |
|---|---|---|
| 1 | [010a, el plano publica cotas y costes](historia-010a-plano-con-cotas-y-costes.md) | costes de la 009; CA-96 en la parte de cotas |
| 1 | [Terraformación 014c, cancelar y leer el encargo](../terraformacion/historia-014c-cancelar-y-leer-el-encargo-de-un-camino.md) | base de CA-54 y CA-21 |
| 2 | [010b, `roads.build`](historia-010b-confirmar-el-plano.md) | 1.º y 2.º criterios, CA-96, CA-64 y CA-70 sin pasarela |
| 3 | [010c, obra en validación y cancelar](historia-010c-obra-en-validacion-y-cancelar.md) | CA-21, CA-22, CA-54 |
| tras 017, 024 y 018 | [010d, la pasarela al construir](historia-010d-pasarela-al-construir.md) | CA-40e, CA-40f, CA-41, pasarela de CA-64 y CA-70 |
| aparte | [Montaje 019, los caminos en la raíz](../montaje/historia-019-caminos-en-la-raiz.md) (ya existía; tras `sesion/r113-montaje`) | montaje en la partida |

## Dependencias
- Las historias que dependían de la 010 dependen de la 010b (016, 021) o de la 010b y la 010c (011, montaje 019).
