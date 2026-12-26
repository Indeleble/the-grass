# Historia 041c: El texto del radio mínimo sirve para Ajustada y para No construible

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r876-marcas-041
> **Capa**: Presentación · **Tipo**: Datos · **Estimación**: XS
> **Origen**: CA-H041-3 de la [041](historia-041-la-parte-ajustada-a-la-vista.md), partida el 2026-12-25.
> **ADR**: ADR-0027 (aprobado)

## Criterios de aceptación
- [x] `tools.reason.min_radius` pasa a «Limited by this road's minimum radius» / «Limitada por el radio mínimo de este camino», que vale para una parte «Ajustada» (arco abierto al mínimo) y para una «No construible» (arco por debajo, o quiebro sin sitio para su arco). El validador de idiomas sigue en verde.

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
**Fallo inicial** (M2 de la previa; `TheMinimumRadiusText_IsTrueOfAnAdjustedPartAndOfOneThatCannotBeBuilt`, en/es): Expected "Limited by this road's minimum radius", Actual "Curve held to this road's minimum radius"; Expected "Limitada por el radio mínimo de este camino", Actual "Curva al radio mínimo de este camino".
**Verde final** (M2): `Presentation.Tests` rápidas 2574/2574; `Simulation.Tests` de `Content` 2110, 0 fallos (las 10 de rendimiento salen como omitidas).

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; falta el repaso de la previa) · Archivos: `tools.po` (en, es), RoadToolInputReasonTextsTests
Sin hallazgos. El código no cambia; la clave es la misma.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
- [ ] Si cambia la simulación: /soak-test. (N/A)
- [ ] Si cambia lo visible: captura y revisión por el usuario. (Se ve en la de la 041b.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
