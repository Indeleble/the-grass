# Historia 017: Bit de tablero (`OnDeck`) en el marco publicado del colono

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Bloqueada — la historia 007 (marcos de colonos) no está hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/publicacion-a-la-vista-017-bit-de-tablero
> **Versión del manifiesto**: 2026-12-07
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), regla 9 (pasarelas)
**Pruebas**: criterio de validación 10 de ADR-0018 (colono a la altura del tablero; aquí, solo el dato)
**Requisitos**: TR-render-004 (parcial: lo que falta es la revisión de la animación, que no afecta), TR-cam-005
**ADR**: ADR-0010 (estado: aprobado), D7 y nota del 2026-12-07; ADR-0014 (estado: aprobado), D4; ADR-0018 (estado: aprobado), D11
**Resumen del ADR**: la posición del colono lleva un bit de superficie; el marco publicado lo copia para que la vista tome la altura del tablero y no la del terreno.
**Versión del ADR**: ADR-0010 2026-12-07 · ADR-0014 2026-12-07 · ADR-0018 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: columnas contiguas en orden de id.
- Prohibido: `float` en la publicación.
- Límite: sin asignaciones por paso.

## Criterios de aceptación
- [ ] CA-PUB017-1: GIVEN un publicador sintético con un colono sobre tablero y otro en el suelo WHEN se publica THEN `Flags` marca `OnDeck` solo en el primero, sin alterar la marca de salto.
- [ ] CA-PUB017-2: GIVEN una fusión de publicaciones THEN el bit es el del paso más nuevo; `default(ColonistFrame)` no está sobre tablero.
- [ ] Determinismo: orden por id.

## Notas de implementación
- Quién pone el bit de verdad es colonos/transporte (épica sin crear): aquí el publicador es sintético.

## Fuera de alcance
- Altura del tablero y dibujo del colono (épica de render de instancias); islas vivas, cota del agua y estado de las plantas de la misma nota de ADR-0010 (épicas de caminos, agua y vegetación).

## Archivos
- src/Simulation/Publication/ColonistFrame.cs
- src/Simulation/Publication/PublicationWriter.cs
- tests/Simulation.Tests/Publicacion/ColonistFramesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-007-marcos-de-colonos-y-recorrido.md
- Desbloquea: render de los colonos (épica de render de instancias, sin crear)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
