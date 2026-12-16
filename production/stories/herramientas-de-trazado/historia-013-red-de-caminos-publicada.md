# Historia 013: La red de caminos publicada para la vista

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Partida (2026-12-16) en 013a y 013b
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

**Versión del ADR**: ADR-0010 2026-12-01; ADR-0016 2026-12-02; ADR-0029 2026-12-12

## Por qué se partió
El informe de preparación del 2026-12-16 la dejó sin estar lista: el tipo y el publicador se pueden hacer ya, pero el registro en la raíz espera a montaje 019. Además faltaba exigir que se publiquen el tipo y el estado del tramo, sin los que `Presentation` no puede filtrar (render 022, CA-H022-2).

## En qué se partió
- [013a](historia-013a-red-publicada-tipo-y-publicador.md): tipo publicado (con tipo y estado del tramo) y publicador, sin raíz de composición. Hereda CA-H013-1, 2 y 4 y la parte de hash de CA-H013-3.
- [013b](historia-013b-red-publicada-en-la-raiz.md): registro en la raíz, tras montaje 019.

No se implementa nada desde esta ficha.
