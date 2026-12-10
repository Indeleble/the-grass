# Historia 008: Decisión de servicio por franja y urgencia

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/dev-necesidades-008
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 10, 11, 21 y 28
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-19, CA-20, CA-53, CA-54, CA-63, CA-64, CA-66, CA-67, CA-68 y CA-83
**Requisitos**: TR-nec-001
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado); ADR-0014 — Rutas, conectividad y desplazamiento (estado: aprobado)
**Resumen del ADR**: la decisión se toma en cada paso con el nivel del inicio del paso; el desplazamiento usa las primitivas de pasos y rutas; el coste es O(N).
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la decisión usa el nivel al empezar el paso; un comando emitido en `t` se aplica en la fase 1 de `t + 1`.
- Prohibido: que el jugador mande a un colono a comer o beber; umbrales hardcodeados.
- Límite: O(N) por paso a 50x.

## Criterios de aceptación
- [ ] CA-19 y CA-20: GIVEN `mediodia` y comida 90 (o `trabajo_manana` con agua 30) al empezar el paso WHEN corre THEN decide ir a comer (o interrumpe el trabajo para beber y vuelve a su puesto); con 90,001 (o 30,001) no lo hace en ese paso y sí en el siguiente.
- [ ] CA-53 y CA-54: GIVEN un colono dormido con agua 20, o al raso con descanso 25 en `trabajo_manana` WHEN corren los pasos THEN no se levanta ni interrumpe; con agua 25 en las mismas condiciones sí interrumpe.
- [ ] CA-63, CA-64 y CA-68: GIVEN un servicio que cruza el fin de la franja, agua 20 y comida 25 en `mediodia`, o una llegada a las 12:10 con servicio de 0,3 h THEN el servicio termina a su hora y esos minutos no cuentan como trabajados; atiende primero el agua y después la comida sin pasar por el hogar; emite el comando en el paso de la llegada y sale a las 12:28.
- [ ] CA-66, CA-67 y CA-83: GIVEN la franja `tarde` con agua 90, o colonos en dormir, servicio, trabajo, libre o un genérico en ocio WHEN se pregunta su destino THEN sale a beber y vuelve a casa; el destino es el hogar, la fuente, el hogar, el puesto, el hogar y el hogar durmiendo; un genérico en ocio conserva el puesto y no recibe intención de ir a trabajar.
- [ ] Determinismo: mismo resultado en cualquier orden de colonos.
- [ ] Rendimiento: O(N) por paso, sin asignaciones.

## Notas de implementación
- Las primitivas de desplazamiento y rutas son de ADR-0014 (pasos con crédito de tiempo); aquí se usan con el doble de transporte hasta que exista la épica.
- La actividad por franja es de la historia 005.
Todo valor nuevo va a `data/` (`needs.jsonc` → `duracion_servicio_h`, `umbral_servicio`, `umbral_urgente`).

## Fuera de alcance
- Historia 009: elegir la fuente y reservar. Historia 011: descanso agotado y plazas.

## Archivos
- src/Simulation/Settlers/Needs/ServiceDecision.cs
- src/Simulation/Settlers/Needs/SettlerActivity.cs
- src/Simulation/Settlers/Needs/ISettlerMovement.cs
- tests/Simulation.Tests/Settlers/Needs/ServiceDecisionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Needs/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~ServiceDecisionTests` con los esqueletos: los tests de `ServiceDecisionTests` (CA-19 a CA-83, determinismo, hash, muerte y sin asignaciones) fallan con `System.NotImplementedException` en `ServiceDecision.Run` o en `ServiceDecision.WriteState`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 002, 004, 005, 006
- Desbloquea: 009, 011, 013, 014

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
