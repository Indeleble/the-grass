# Historia 029g: Pasarela: textos de sus motivos

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Rama**: sesion/r1078-pasarela-construir
> **Capa**: Funcionalidad
> **Tipo**: Datos
> **Estimación**: S
> **Última actualización**: 2026-12-28

## Contexto
**Origen**: decisiones de la 024b: códigos de `FootbridgePlan` sin texto. **Corregida el 2026-12-25 contra el código**: el panel lee `tools.reason.<código>` de `tools.po` a través de `PlanMarkBuilder.ReasonKeys`; unas claves `reasons.roads.` en un `roads.po` nuevo no se verían nunca, y hoy un rechazo de pasarela saldría como `tools.reason.unknown`.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0027, ADR-0016 D8 (aprobados)

## Criterios de aceptación
- [x] `tools.po` en inglés y español tiene `tools.reason.<código>`, con comentario `#.`, para:

| Código | Español | Inglés |
|---|---|---|
| `deck_clearance` | No queda altura para pasar entre el camino y la pasarela | There is not enough headroom between the road and the footbridge |
| `span_over_road` | El camino es demasiado ancho para salvarlo sin un pilar | The road is too wide to span without a pillar |
| `pier_on_road` | Un pilar quedaría en medio de un camino | A pillar would stand on a road |
| `crosses_pier` | El camino pasa por un pilar de la pasarela | The road runs through a footbridge pillar |
| `deck_over_building` | Una pasarela no puede pasar sobre un edificio | A footbridge cannot cross over a building |
| `deck_over_stockpile` | Una pasarela no puede pasar sobre un acopio | A footbridge cannot cross over a stockpile |
| `junction_on_crossing` | Una pasarela solo se puede cruzar o unir por sus extremos | A footbridge can only be met at its ends |
| `pillar_height` | Un pilar sería demasiado alto | A pillar would be too tall |
| `deck_cuts_terrain` | El terreno atraviesa el tablero | The ground cuts through the deck |

- [x] `PlanMarkBuilder` asigna cada uno de los 9 códigos de la tabla a su clave. El test los nombra uno a uno con las constantes de `FootbridgePlan` (no por reflexión: `WoodCost` y `WaterDepthNote` son constantes de la misma clase y no son motivos). Test antes: hoy sale `tools.reason.unknown`.
- [x] La cobertura de idiomas sigue en verde.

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
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~FootbridgeReasonTexts"`): los 9 casos de `AFootbridgeReason_IsMarkedWithItsOwnKey` fallan con `Expected: "tools.reason.<código>" Actual: "tools.reason.unknown"`.
**Verde final**: `tests/Presentation.Tests` entero, 3507 superados y 1 con error: `PlanTriangulationSpeedTests.ALargeAreaOf100M_…` (156 ms frente a 100 ms, medida de tiempo ajena al cambio), que pasa al repetirlo con los de texto (976 de 976).

## Revisión de código
Repaso de la propia sesión sobre el diff; **la revisión independiente previa a la integración está pendiente**.
- `junction_on_crossing` sale también cuando una pasarela del plano cruza otra (las dos son del mismo nivel y se unen): el texto se cambió tras la revisión previa (H1) para que valga para los dos casos.
- Ninguna deuda abierta toca estos archivos que no se haya mirado en la 029c-3. Sin defectos abiertos que yo haya visto.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Se ve en la de la 111.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores sin recopilar; soak de 10 dias no repetido desde caminos 041
