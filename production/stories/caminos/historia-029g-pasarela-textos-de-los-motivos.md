# Historia 029g: Pasarela: textos de los seis motivos nuevos

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/caminos-029g-textos-de-motivos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Origen**: decisiones de la 024b: seis códigos de `FootbridgePlan` sin texto en `data/locale/`.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 9
**Pruebas**: `pruebas.md` (en borrador), CA-62c, CA-62f, CA-62j, CA-62k (los rechazos que estos textos explican)
**Requisitos**: TR-trazado-010
**ADR**: [ADR-0027 — Traducción](../../../docs/40-decisiones/adr-0027-traduccion.md) (aprobado); ADR-0026 (aprobado); ADR-0016 (aprobado), D8 (motivos estables)
**Resumen del ADR**: el texto que ve el jugador va en `data/locale/<lang>/*.po`, con clave estable; inglés es la referencia y español sale completo.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: ninguno (datos y test de `Presentation.Tests`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: inglés británico y español; comentario `#.` para el traductor.
- Prohibido: texto de jugador en el código; textos que predigan lo que podría pasar.
- Límite: sin impacto.

## Criterios de aceptación
- [ ] `data/locale/en/roads.po` y `data/locale/es/roads.po` tienen texto no vacío y no `fuzzy` para estas claves (prefijo `reasons.roads.`, como `reasons.lifecycle.`):

| Código | Cuándo | Español propuesto | Inglés propuesto |
|---|---|---|---|
| `deck_clearance` | un tablero deja sobre un camino menos de la altura libre | No queda altura para pasar entre el camino y la pasarela. | There is not enough headroom between the road and the footbridge. |
| `span_over_road` | el vano sobre un camino pasa de la separación máxima entre pilares | El camino es demasiado ancho para salvarlo sin un pilar. | The road is too wide to span without a pillar. |
| `pier_on_road` | un pilar caería en un camino que no es su acceso | Un pilar quedaría en medio de un camino. | A pillar would stand on a road. |
| `crosses_pier` | un camino nuevo pasa por la celda de un pilar | El camino pasa por un pilar de la pasarela. | The road runs through a footbridge pillar. |
| `deck_over_building` | el tablero pasa sobre un edificio | Una pasarela no puede pasar sobre un edificio. | A footbridge cannot cross over a building. |
| `deck_over_stockpile` | el tablero pasa sobre un acopio | Una pasarela no puede pasar sobre un acopio. | A footbridge cannot cross over a stockpile. |

- [ ] Un test comprueba que cada uno de los seis códigos, leído de las constantes de `FootbridgePlan`, tiene su clave en inglés y en español (mismo patrón que `Ca67_EveryCauseOfDeathOfTheGame_HasAText`), y se ve fallar antes de escribir los `.po`.
- [ ] `LocaleCoverageTests` sigue en verde (completitud y coherencia).

## Notas de implementación
- Los textos no llevan parámetros: los de los motivos son milímetros, celdas e ids, y enseñar cifras es decisión de la interfaz.
- `[PREGUNTA: aplicada la recomendada]` Los textos de la tabla son la propuesta; el usuario puede cambiarlos.

## Fuera de alcance
- Los demás motivos de caminos (`junction_on_crossing`, `deck_cuts_terrain`, `pillar_height` y los de `RoadPlanReasons`), que tampoco tienen texto. Enseñarlos en pantalla (interfaz).

## Archivos
- data/locale/en/roads.po (nuevo)
- data/locale/es/roads.po (nuevo)
- tests/Presentation.Tests/Text/FootbridgeReasonTextsTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit escrito antes que los textos y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. Implementada: [024b](historia-024b-pasarela-sobre-y-bajo.md)
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada los enseña todavía)
- [ ] /revisar-codigo aprobado.
