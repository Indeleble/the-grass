# Historia 039: Núcleo de humedad en GPU

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Partida (2026-12-16) en 039a, 039b y 039c
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: — (partida)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

**Versión del ADR**: ADR-0013 2026-12-01

## Por qué se partió
El informe de preparación del 2026-12-16 no la dio por lista: era L, sin «Fuera de alcance», y juntaba el sombreador, las lecturas asíncronas con el hilo de render y la paridad con todas las reglas de la gemela.

## En qué se partió
- [039a](historia-039a-humedad-gpu-buferes-y-sombreador.md): búferes y sombreador del subpaso normal.
- [039b](historia-039b-humedad-gpu-foto-y-percolacion.md): foto, sumas de percolación, guardado e hilo de render.
- [039c](historia-039c-humedad-gpu-paridad.md): paridad de tormenta, cortes, aportes y películas.
- [039d](historia-039d-acceso-publico-al-agua-del-suelo.md): acceso público al agua del suelo, antes de la 039a (2026-12-25).
- [039e](historia-039e-humedad-en-la-partida-con-gpu.md): activación en la partida con GPU (2026-12-25).

No se implementa nada desde esta ficha.
