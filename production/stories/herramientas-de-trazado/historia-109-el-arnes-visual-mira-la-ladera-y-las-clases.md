# Historia 109: El arnés visual mira la ladera y afirma las clases

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (escrita por r775; tanda T18 de `plan-cierre-mvp-2026-12-25.md`)
> **Capa**: Herramienta de desarrollo
> **Tipo**: Datos
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b

## Contexto
**Origen**: CA-H064-2 y CA-H064-3, abiertos en la 064.
- El sitio de ladera de `crossing_on_slope` (3200, 800) no está confirmado y no se ve pendiente (`tests/visual/escenarios.jsonc:108-123`; `complex_*` en S usa el mismo sitio).
- Ningún `esperado/*.json` afirma clases ni motivos (`discard` y `too_short` solo afirman `parts` vacío): no se podían afirmar porque la vista previa no contestaba en pausa. La publicación 018 (`Hecha`) lo resuelve.

**Especificación**: `interfaz/herramientas-de-trazado` (aprobada). **ADR**: ADR-0011 (aprobado).

## Criterios de aceptación
- [ ] CA-H109-1: un test genera el valle con la semilla de los escenarios y comprueba que entre los clics de `crossing_on_slope` hay al menos 2 m de desnivel (cota máxima menos mínima del suelo en los cuatro clics; el valle se genera con `SeedText` y `MapGenerator`, sin Godot, y el test lleva `Category=Slow` si pasa de 10 s); falla con las coordenadas de hoy (o, si ya las cumple, se anota el desnivel medido y se quita la `[PREGUNTA]` del archivo). Los escenarios que usan el mismo sitio se mueven con él. `[PREGUNTA: aplicada la recomendada — 2 m como mínimo para llamarlo ladera; constante del test]`
- [ ] CA-H109-2: en una ejecución real, ningún escenario termina en `TIMEOUT`; si alguno lo hace, se anota cuál y por qué, sin subir `max_wait_frames` para taparlo.
- [ ] CA-H109-3: cada `esperado/*.json` de los escenarios no complejos afirma `parts` (clase) y `reasons` además de `pieces` y `cut_failed`; al menos uno es `NotBuildable` con su motivo (el quiebro agudo) y otro `Buildable`. Lo que salga distinto de lo que pide la especificación no se fija como esperado: va como hallazgo.
- [ ] CA-H109-4: dos ejecuciones seguidas dan los mismos JSON.

## Archivos
Producción: **0**. Solo `tests/visual/escenarios.jsonc`, `tests/visual/esperado/*.json`, `tests/visual/README.md` y el test en `tests/Presentation.Tests/Visual/`. Se ejecuta con `tools/captura-caminos.ps1` (no se modifica).

## Fuera de alcance
Fijar referencias de imagen (CA-H064-6, del usuario); cambiar el ejecutor. Si `parts` o `reasons` no se pueden comparar sin tocar `src/`, la historia para y lo dice.

## Dependencias
064 y publicación 018 (integradas). **Tras la [041](historia-041-la-parte-ajustada-a-la-vista.md)** (r796): la 041 cambia las clases de los trazos con quiebros redondeados, y fijarlas antes obligaría a rehacer los esperados. Necesita una sesión que pueda ejecutar Godot con ventana de render.

## Evidencias

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia el juego.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
