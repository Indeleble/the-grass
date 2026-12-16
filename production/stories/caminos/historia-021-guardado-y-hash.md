# Historia 021: Guardado y hash de caminos

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Partida (2026-12-16) en 021a y 021b
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Por qué se partió
El informe de preparación del 2026-12-16 la dejó sin estar lista: su cabecera decía esperar a la 010b-3, la 016 y la 023, que ya están hechas; dependía de la 029c, que es de la pasarela (aplazada); y listaba dos archivos de producción cuando contra el código de `main` hay cinco estados que hacer guardables: `RoadNetwork` (que tiene `WriteState` pero no es `IHashableState`), `WearLayer`, `MudState`, `SiteWaterState` y `Passability` (que sí lo son y no son `ISavableState`).

## En qué se partió
- [021a](historia-021a-guardado-de-la-red.md): la red (`RoadNetwork`), sobre el `WriteState` que ya existe, más el parcial de guardado. Es la única que necesita el primer camino construido.
- [021b](historia-021b-guardado-de-uso-barro-agua-y-rejilla.md): `WearLayer`, `MudState`, `SiteWaterState` y `Passability`. Fuera de la ruta crítica.

No se implementa nada desde esta ficha.
