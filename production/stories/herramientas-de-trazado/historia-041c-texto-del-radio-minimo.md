# Historia 041c: El texto del radio mínimo sirve para Ajustada y para No construible

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Datos · **Estimación**: XS
> **Origen**: CA-H041-3 de la [041](historia-041-la-parte-ajustada-a-la-vista.md), partida el 2026-12-25.
> **ADR**: ADR-0027 (aprobado)

## Criterios de aceptación
- [ ] `tools.reason.min_radius` pasa a «Curve held to this road's minimum radius» / «Curva al radio mínimo de este camino». El validador de idiomas sigue en verde.

## [PREGUNTA: aplicada la recomendada]
Un solo código y un texto neutro: la clase ya va con su icono y su texto.

## Archivos (2)
`data/locale/en/tools.po`, `data/locale/es/tools.po`.

## Dependencias
Ninguna. Puede ir en la misma rama que la 041.

## Evidencias
**Tipo**: Datos.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
- [ ] Si cambia la simulación: /soak-test. (N/A)
- [ ] Si cambia lo visible: captura y revisión por el usuario. (Se ve en la de la 041b.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
