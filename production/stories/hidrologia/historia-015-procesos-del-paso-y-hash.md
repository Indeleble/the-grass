# Historia 015: Procesos del paso y hash del agua

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r76-hidrologia
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0 y regla 17
**Pruebas**: `pruebas.md` (en borrador), CA-22a, CA-18e (publicación por celda)
**Requisitos**: TR-agua-005, TR-agua-007
**ADR**: ADR-0002 — Bucle y determinismo (aprobado), D3, D4, D7, D11; ADR-0001 D13
**Resumen del ADR**: subfases `water.inputs`, `water.step` y `water.publish`; cada proceso declara su `ProcessDescriptor`; el estado del agua entra en el hash.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ID `<system>.<name>`; xxHash64 por sistema.
- Prohibido: que otro sistema lea el solver.
- Límite: paso sin agua con coste casi nulo.

## Criterios de aceptación
- [ ] Los tres procesos corren en la fase 2 en el orden 2a, 2b, 2c; los comandos de la fase 1 se ven en el agua del mismo paso.
- [ ] La publicación da el resumen del paso k − R y, bajo petición en p, la lámina a partir de p + R, con su número de paso.
- [ ] El hash incluye lámina, caudales (por sus bits), entradas y resúmenes pendientes; dos mundos con la misma semilla dan el mismo hash (CA-22a).
- [ ] Un test de `WaterProcessesTests` fija la lista dorada `water.inputs`, `water.step`, `water.publish` en un mundo de prueba. La lista dorada de la raíz es de montaje 018 (CA-MON018-2); la de `ProcessScheduleTests` es de procesos falsos y no se toca.

## Notas de implementación
- El resto por cara (`WaterState.RemainderAt`) es estado y entra en el hash junto con los caudales (decisión D9 del 2026-12-12; agua-nucleo §2).
- Los procesos, el hash y el guardado se montan en la partida en montaje 018 (ADR-0029 D4); ningún host los registra por su cuenta. Aquí, mundo de prueba.
- CA-22a incluye además suelo, acuífero y días sin lámina: sus historias amplían `WaterStateHashing`.

## Fuera de alcance
- 016: guardado.

## Archivos
- src/Simulation/Water/WaterProcesses.cs
- src/Simulation/Water/WaterPublication.cs
- src/Simulation/Water/WaterStateHashing.cs
- tests/Simulation.Tests/Water/WaterProcessesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WaterProcessesTests"` — los 18 tests fallan con `System.NotImplementedException` (solo firmas en `WaterProcesses` y `WaterPublication`):
```
Con error! - Con error:    18, Superado:     0, Omitido:     0, Total:    18
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-006-entradas-y-extracciones.md; historia-008-retardo-y-estado-exportable.md; production/stories/bucle-y-hash/historia-006-fases-del-paso.md; production/stories/bucle-y-hash/historia-011-hash-del-mundo-y-ejecutor-en-linea.md
- Desbloquea: historias 016, 025 y 029 de esta épica; production/stories/montaje/historia-018-agua-en-la-raiz.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
