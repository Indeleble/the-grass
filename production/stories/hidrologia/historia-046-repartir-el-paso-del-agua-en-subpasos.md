# Historia 046: Repartir los subpasos del agua entre fotogramas, con presupuesto de GPU (TD-485)

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Partida (2026-12-16) en 046a y 046b
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

**Versión del ADR**: ADR-0001 2026-11-29; ADR-0002 2026-11-30; ADR-0010 2026-12-01 (con sus notas)

## Por qué se partió
El informe de preparación del 2026-12-16 no la dio por lista: 6 archivos de producción (tope de una historia Lista: 5) y sin campo `Rama`.

## En qué se partió
- [046a](historia-046a-presupuesto-del-solver-en-datos.md): el dato (`WaterViewBinding`, jsonc y schema), con CA-HID046-7.
- [046b](historia-046b-bomba-de-subpasos.md): la bomba (`RenderThreadWaterSolver`, `GpuWaterPort`, `SessionHost`), con CA-HID046-1 a 6, 8 y 9, el enfoque y los riesgos.

## `[PREGUNTA]` aplicadas, y dónde quedan
- 2,8 ms de GPU para el solver, en datos de presentación y fuera del hash (046a).
- Igualdad bit a bit del reparto en GPU, sin tolerancia; si falla, se arregla en el solver o se consulta (046b).
- 100 ms como tope de «sin tirones» (046b).
- El mismo presupuesto también con tormenta (046b).

No se implementa nada desde esta ficha.
