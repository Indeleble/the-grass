# Historia 041c: El texto del radio mínimo sirve para Ajustada y para No construible

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Implementada
> **Rama**: sesion/r876-marcas-041
> **Capa**: Presentación · **Tipo**: Datos · **Estimación**: XS
> **Origen**: CA-H041-3 de la [041](historia-041-la-parte-ajustada-a-la-vista.md), partida el 2026-12-25.
> **ADR**: ADR-0027 (aprobado)

## Criterios de aceptación
- [x] `tools.reason.min_radius` pasa a «Curve held to this road's minimum radius» / «Curva al radio mínimo de este camino». El validador de idiomas sigue en verde.

## [PREGUNTA: aplicada la recomendada]
Un solo código y un texto neutro: la clase ya va con su icono y su texto.

## Archivos (2)
`data/locale/en/tools.po`, `data/locale/es/tools.po`.

## Dependencias
Ninguna. Puede ir en la misma rama que la 041.

## Evidencias
**Tipo**: Datos.
**Fallo inicial** (`tests/Presentation.Tests`, `TheMinimumRadiusText_DoesNotSayTheCurveIsStillTooTight`, en/es): Expected "Curve held to this road's minimum radius", Actual "The curve is too tight for this road"; Expected "Curva al radio mínimo de este camino", Actual "La curva es demasiado cerrada para este camino".
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 2574/2574, Simulation 10208 (6 omitidos), 0 fallos; lentas de `Content`, `Session` y `SimCli` (cambió `data/`): 440 (1 omitido), 0 fallos. Sin cambios en la simulación: sin soak.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; falta el repaso de la previa) · Archivos: `tools.po` (en, es), RoadToolInputReasonTextsTests
Sin hallazgos. El código no cambia; la clave es la misma.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
- [ ] Si cambia la simulación: /soak-test. (N/A)
- [ ] Si cambia lo visible: captura y revisión por el usuario. (Se ve en la de la 041b.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
