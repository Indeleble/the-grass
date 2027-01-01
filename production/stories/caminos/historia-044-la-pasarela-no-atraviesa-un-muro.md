# Historia 044: Una pasarela no atraviesa un muro

> **Épica**: caminos (`production/epics/caminos.md`)
> **Arreglo de**: PJ-6
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: jugando (`production/informes/evidencias/herramientas-de-trazado-161/07-DEFECTO-pasarela-atraviesa-un-muro-alto.png`).
**Especificación**: `logistica/caminos` (aprobada), regla 9; `mundo/terraformacion`, regla 9 (el muro terminado) · **ADR**: ADR-0016 (aprobado), D7 y D8.
**Ensamblados**: Simulation, Presentation (texto) y `data/locale`.

### Qué hay hoy (leído en el código, `ac6301e9f`)
- `FootbridgePlan.cs` mide el tablero contra `GroundSurface`, que lee `ITerrainReader.Surface`: la coronación de un muro no está ahí.
- `ITerrainReader.Effective` sí la cuenta, en el estado (`TerrainGrid`) y en la vista previa (`CaptureTerrainReader`).
- `ObstacleReasonsOf` solo mira edificios y acopios.

## Criterios de aceptación
- [ ] CA-H044-1. Test antes (aserción que falla: el plano sale construible): una pasarela cuyo tablero, en alguna celda de su franja con muro terminado, queda por debajo de la coronación no es construible, con el motivo `deck_through_wall` y la celda.
- [ ] CA-H044-2: con el tablero a la coronación o por encima en todo el ancho, es construible (también con un extremo apoyado sobre el muro).
- [ ] CA-H044-3: un muro fuera de la franja no cambia nada.
- [ ] CA-H044-4: la vista previa y `roads.build` dan el mismo resultado y la misma huella.
- [ ] CA-H044-5: el motivo se lee en los dos idiomas («La pasarela atraviesa un muro»).
- [ ] CA-H044-6: rápidas y lentas de lo tocado en verde; hash con río sin cambio.

## Preguntas
- `[PREGUNTA: aplicada la recomendada]` ¿Puede una pasarela pasar por encima de un muro? **Sí, si el tablero no baja de la coronación**, sin altura libre añadida. Alternativa: nunca, como los edificios.
- `[PREGUNTA: aplicada la recomendada]` Un pilar en una celda con muro, bajo un tablero que pasa por encima, se permite.

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/Roads/FootbridgePlan.cs
- src/Presentation/Tools/PlanMarkBuilder.cs
- data/locale/en/tools.po
- data/locale/es/tools.po

Tests: `tests/Simulation.Tests/Roads/` (pasarela) y el de textos de motivos.

## Fuera de alcance
- Levantar un muro a través de una pasarela ya puesta (el orden contrario): si se ve jugando, historia aparte.

## Dependencias
- No toca los archivos de caminos 043 ni 042d.

## Qué cambia en el hash, la huella y el soak
Cambia qué planos de pasarela son construibles; el hash con río no debe cambiar.

## Evidencias
**Exigido**: test antes, y una captura del rechazo en el juego.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
