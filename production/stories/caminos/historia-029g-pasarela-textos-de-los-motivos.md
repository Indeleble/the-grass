# Historia 029g: Pasarela: textos de sus motivos

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: En curso
> **Rama**: sesion/r1078-pasarela-construir
> **Capa**: Funcionalidad
> **Tipo**: Datos
> **Estimación**: S
> **Última actualización**: 2026-12-25

## Contexto
**Origen**: decisiones de la 024b: códigos de `FootbridgePlan` sin texto. **Corregida el 2026-12-25 contra el código**: el panel lee `tools.reason.<código>` de `tools.po` a través de `PlanMarkBuilder.ReasonKeys`; unas claves `reasons.roads.` en un `roads.po` nuevo no se verían nunca, y hoy un rechazo de pasarela saldría como `tools.reason.unknown`.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0027, ADR-0016 D8 (aprobados)

## Criterios de aceptación
- [ ] `tools.po` en inglés y español tiene `tools.reason.<código>`, con comentario `#.`, para:

| Código | Español | Inglés |
|---|---|---|
| `deck_clearance` | No queda altura para pasar entre el camino y la pasarela | There is not enough headroom between the road and the footbridge |
| `span_over_road` | El camino es demasiado ancho para salvarlo sin un pilar | The road is too wide to span without a pillar |
| `pier_on_road` | Un pilar quedaría en medio de un camino | A pillar would stand on a road |
| `crosses_pier` | El camino pasa por un pilar de la pasarela | The road runs through a footbridge pillar |
| `deck_over_building` | Una pasarela no puede pasar sobre un edificio | A footbridge cannot cross over a building |
| `deck_over_stockpile` | Una pasarela no puede pasar sobre un acopio | A footbridge cannot cross over a stockpile |
| `junction_on_crossing` | Un camino solo puede unirse a una pasarela en sus extremos | A road can only join a footbridge at its ends |
| `pillar_height` | Un pilar sería demasiado alto | A pillar would be too tall |
| `deck_cuts_terrain` | El terreno atraviesa el tablero | The ground cuts through the deck |

- [ ] `PlanMarkBuilder` asigna cada uno de los 9 códigos de la tabla a su clave. El test los nombra uno a uno con las constantes de `FootbridgePlan` (no por reflexión: `WoodCost` y `WaterDepthNote` son constantes de la misma clase y no son motivos). Test antes: hoy sale `tools.reason.unknown`.
- [ ] La cobertura de idiomas sigue en verde.

## Notas
- `water_depth` es una nota del plano, no un motivo: queda fuera. Los textos no llevan parámetros.
- `[PREGUNTA: aplicada la recomendada]` Los textos de la tabla son la propuesta.

## Archivos (3)
`data/locale/en/tools.po`, `data/locale/es/tools.po`, `src/Presentation/Tools/PlanMarkBuilder.cs`.

## Dependencias
Ninguna. En serie por `PlanMarkBuilder.cs` y `tools.po` con 041 y 041c.
**Series por archivo (cruce r796, con las fichas sin cerrar)**: `PlanMarkBuilder.cs`: herramientas 041; `tools.po`: herramientas 020, 021b-2, 041c, 048b, 049, 088e, 088e2 y 092, y obras-hidráulicas 015.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Se ve en la de la 111.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
