# Historia 034: Publicación de la foto de H

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Partida (2026-12-16) en 034a y 034b
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

**Versión del ADR**: ADR-0013 2026-12-01; ADR-0010 2026-12-01

## Por qué se partió
El informe de preparación del 2026-12-16 no la dio por lista: tocaba 7 archivos de producción sin contar los decoradores del solver. La excepción D27 (quedarse entera con 7) deja de hacer falta al partirla en puerto y consumidor.

## En qué se partió
- [034a](historia-034a-foto-de-la-humedad-y-puerto.md): foto y puerto en `IWaterSolver`, con decoradores y stub de GPU.
- [034c](historia-034c-la-gemela-toma-la-foto.md): la gemela toma la foto (2026-12-25).
- [034b](historia-034b-foto-publicacion-hash-y-guardado.md): petición en p − R_h, entrega al cierre, hash y guardado.
- [034d](historia-034d-capa-humedad-y-aportes-del-dia.md): capa publicada y aportes del día (2026-12-25).

No se implementa nada desde esta ficha.
