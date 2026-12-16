# Historia 022: Guardado de la terraformación

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Partida (2026-12-16) en 022a y 022b
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Por qué se partió
El informe de preparación del 2026-12-16 (ruta hacia ver un camino construido en el valle) la dejó sin estar lista: listaba dos archivos de producción, pero contra el código de `main` hay que hacer `ISavableState` de `WorkOrders` (con `Segments` y `Walls`), de `Stockpiles` y de `LiveOutcrops`, que hoy ni siquiera entra en el hash. Además dependía de la 025 y decía esperar a la 035; ninguna hace falta: `WorkOrders._blockedFrom` ya existe en `main` y la 035 está aplazada (épica muros-editables; cada historia suya ampliará luego el guardado).

## En qué se partió
- [022a](historia-022a-guardado-de-encargos-tramos-y-muros.md): `WorkOrders`, `Segments` y `Walls` (encargos con su estado anterior de Bloqueado, lotes, tramos, reservas, comprometida, muros, paredes y escalones).
- [022b](historia-022b-guardado-de-acopios-y-afloramientos.md): `Stockpiles` y `LiveOutcrops` (acopios y volumen vivo de cada afloramiento; la referencia de roca no se guarda).

No se implementa nada desde esta ficha.
