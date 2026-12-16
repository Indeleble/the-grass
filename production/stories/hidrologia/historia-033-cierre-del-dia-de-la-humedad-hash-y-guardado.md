# Historia 033: Cierre del día de la humedad y el acuífero, hash y guardado

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Partida (2026-12-16) en 033a y 033b
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

**Versión del ADR**: ADR-0013 2026-12-01; ADR-0029 2026-12-12

## Por qué se partió
El informe de preparación del 2026-12-16 no la dio por lista: ninguna historia decía quién monta `SoilLayers` en la partida (sin eso el soak no ejercita la humedad), y con el montaje el cierre, el hash y el guardado no caben en 5 archivos de producción.

## En qué se partió
- [033a](historia-033a-cierre-del-dia-y-montaje-del-suelo.md): cierre del día (CA-44) y montaje de `SoilLayers` en `SessionWater`; qué pasa con el solver de GPU mientras no tenga humedad.
- [033b](historia-033b-humedad-hash-y-guardado.md): hash y guardado (CA-22a, CA-22d).

No se implementa nada desde esta ficha.
