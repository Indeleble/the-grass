# Historia 025: Estados diarios por celda

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r105-agua
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: ninguna nueva (`src/Simulation/Water/` ya existe).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), «Estados y transiciones»
**Pruebas**: `pruebas.md` (en borrador), CA-08c, CA-08d, CA-20d, CA-20e, CA-34
**Requisitos**: TR-agua-021
**ADR**: ADR-0002 — Bucle y determinismo (aprobado), D5; ADR-0001 D5
**Resumen del ADR**: los estados del día d se evalúan como paso diario diferido en el paso R del día d + 1, con la foto del último paso de d.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: paso diario diferido declarado.
- Prohibido: evaluar con el agua que deja el paso diario.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-08c: 0,049, 0,05 y 0,051 m dan Seco o Húmedo, Con agua y Con agua.
- [ ] CA-08d (parte de esta historia): el estado del día d se evalúa con la foto del último paso de d, no con el agua que queda después; la lámina tras la evaporación (17,4 mm) la comprueba la historia de la evaporación.
- [ ] CA-34 (parte de esta historia): estados y días sin lámina del día d se evalúan en el paso R del día d + 1, con la foto del último paso de d y la fecha del anuncio de d; los tramos cortados son de la 027.
- [ ] CA-20d y CA-20e: contador de días sin lámina y franja de 10 días de juego con factor 1 y 6,0875.

## Notas de implementación
- Un estado por celda: primero que se cumple de Inundado (historia 026), Con agua, Húmedo, Seco. La humedad llega como argumento mientras no haya foto de H.
- Estados y contador de días sin lámina son estado del agua: entran en el hash y en la sección del guardado (`WaterStateHashing`, `WaterSaving`; nota de la 015). La versión de la sección sigue en 1: aún no hay guardados publicados. [PREGUNTA: aplicada la recomendada, comprobado el 2026-12-13 contra main]
- La foto del día se pide en la subfase 2c del paso que cierra el día con `WaterPublication.RequestSheet` y se publica en p + R, a tiempo para el paso diario diferido. [PREGUNTA: aplicada la recomendada: la lámina pedida tiene un solo hueco; si otro lector la pide en los R pasos antes del cierre, la foto del día no llega a tiempo y el paso diferido falla con su diagnóstico; lo resuelve la cola de la 029 o la 038]
- CA-08d y CA-34 se cubren en la parte que no depende de la evaporación (sin historia hecha) ni de los tramos cortados (027). [PREGUNTA: aplicada la recomendada]

## Fuera de alcance
- 026: Inundado. 027: tramos cortados.

## Archivos
- src/Simulation/Water/CellWaterStates.cs
- src/Simulation/Water/WaterProcesses.cs
- src/Simulation/Water/WaterStateHashing.cs
- src/Simulation/Water/WaterSaving.cs
- tests/Simulation.Tests/Water/CellWaterStatesTests.cs (nuevo)
- tests/Simulation.Tests/Water/WaterProcessesTests.cs

4 archivos de 6, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia-016-guardado-del-agua.md (implementada, en esta rama); production/stories/hidrologia/historia-011-datos-de-hidrologia.md; historia-015-procesos-del-paso-y-hash.md; production/stories/bucle-y-hash/historia-009-pasos-diarios-y-diferidos.md
- Desbloquea: historias 026 y 027 de esta épica; production/stories/recursos-y-materiales/historia-014-montones-bajo-agua.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
