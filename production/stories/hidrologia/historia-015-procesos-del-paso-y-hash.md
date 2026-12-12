# Historia 015: Procesos del paso y hash del agua

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-015-procesos-y-hash
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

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
- [ ] La lista dorada de procesos se actualiza.

## Notas de implementación
- El resto por cara (`WaterState.RemainderAt`) es estado y entra en el hash junto con los caudales (decisión D9 del 2026-12-12; agua-nucleo §2).
- La raíz de composición del mundo real puede no existir: la historia registra los procesos en un mundo de prueba, como las épicas de la Base.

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
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-006-entradas-y-extracciones.md; historia-008-retardo-y-estado-exportable.md; production/stories/bucle-y-hash/historia-006-fases-del-paso.md; production/stories/bucle-y-hash/historia-011-hash-del-mundo-y-ejecutor-en-linea.md
- Desbloquea: historias 016, 025 y 029 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
