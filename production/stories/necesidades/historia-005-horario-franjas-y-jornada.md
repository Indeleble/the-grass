# Historia 005: Horario, franjas y jornada configurable

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Implementada
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/necesidades-005-horario-franjas-y-jornada
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 5, 5b, 6, 7, 8 y 9
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-27, CA-51, CA-52, CA-85, CA-86, CA-87, CA-88 y CA-99
**Requisitos**: TR-nec-004, TR-datos-005
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0003 — Comandos (estado: aprobado)
**Resumen del ADR**: el horario se valida contra las franjas de tiempo al arrancar; el cambio de jornada de un edificio es un comando del jugador que se aplica en la fase 1.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: este sistema es el dueño del horario y de la jornada; una jornada nueva rige desde el día siguiente.
- Prohibido: horario o jornada hardcodeados; jornada por encima de `jornada_max_h`.
- Límite: O(1) por colono para saber su franja.

## Criterios de aceptación
- [ ] CA-51 y CA-27: GIVEN el horario propuesto WHEN se pregunta la actividad en 05:59, 06:00, 07:29, 07:30… 22:00 THEN es la de la tabla de CA-51 y las franjas cubren las 24 h; la jornada vigente vale 8 h y el tiempo libre 4 h.
- [ ] CA-52 y CA-88: GIVEN 12 colonos con puesto un día completo WHEN trabajo cuenta las horas THEN caen dentro de 07:30–12:00 y 13:30–17:00 (8 h como mucho), sin horas extra ni turnos de noche; con jornada de 6 h atributos recibe 6 h y la comida no cuenta como hora trabajada.
- [ ] CA-85 y CA-86: GIVEN una jornada configurada a inicio 06:00 y 10 h WHEN se derivan las franjas THEN `manana` 04:30–06:00, trabajo 06:00–11:37, comida 11:37–13:07 y trabajo 13:07–17:30, `dormir` mantiene sus 8 h y las franjas cubren 24 h; se rechaza un inicio o fin no múltiplo de `paso_mundo_s` y una jornada que supera `jornada_max_h`; sin configurar, un edificio tiene 09:00–18:30.
- [ ] CA-87: GIVEN un cambio de jornada emitido durante un día WHEN termina el día THEN el día en curso sigue con la jornada anterior y el siguiente usa la nueva; un colono sin puesto, el campamento y los de un edificio sin configurar siguen el horario por defecto; un genérico sigue la jornada del edificio de trabajadores de su zona de explotación (menor identificador si hay varios).
- [ ] CA-99: GIVEN la jornada por defecto y la de 10 h WHEN trabajan un día completo THEN la segunda suma como mucho 10 h y ninguna vía (jugador o mod) puede configurarla por encima del tope.
- [ ] Determinismo: la derivación de franjas es una función pura.
- [ ] Rendimiento: sin impacto esperado — las franjas se derivan al sellar la jornada, no por paso.

## Notas de implementación
- El comando de jornada se registra con ADR-0003 (origen jugador, fase 1); la jornada se guarda con el edificio (historia 015).
Todo valor nuevo va a `data/` (`schedule.jsonc` → franjas y `jornada_max_h`).

## Fuera de alcance
- Historia 008: qué decide el colono en cada franja.

## Archivos
- src/Simulation/Settlers/Needs/DaySchedule.cs
- src/Simulation/Settlers/Needs/WorkdayDerivation.cs
- src/Simulation/Settlers/Needs/SetWorkdayCommand.cs
- tests/Simulation.Tests/Settlers/Needs/DayScheduleTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Needs/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): commit `test(necesidades-005)`: 43 tests de `DayScheduleTests` en rojo con `NotImplementedException` (esqueletos mínimos).
**Verde final** (lo rellena /dev-story): 43/43 en verde; `dotnet test TheGrass.sln` completo en verde (Simulation 4111, Presentation 605); `dotnet format --verify-no-changes` limpio. Soak aplazado (no existe SimCli, desviación anotada). Autorrevisión (/revisar-codigo) hecha por la propia sesión.
**Decisión aplicada** `[PREGUNTA: aplicada la recomendada]`: un edificio con puesto y sin jornada configurada sigue las franjas derivadas de 09:00–18:30 (regla 5/5b), no la tabla del colono sin puesto; CA-85 y CA-87 dicen «horario por defecto» y chocan con la regla 5.

## Dependencias
- Depende de: 001; comandos (épica, hecha)
- Desbloquea: 008, 014

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
