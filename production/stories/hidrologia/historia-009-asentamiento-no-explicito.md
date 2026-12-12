# Historia 009: Asentamiento no explícito

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r64-hidrologia
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 16
**Pruebas**: `pruebas.md` (en borrador), CA-21d (parte de superficie); generación `pruebas.md`, CA-19a y CA-19b
**Requisitos**: TR-agua-010
**ADR**: ADR-0001 — Método del agua (aprobado), D12; ADR-0009 — Generación del mapa (aprobado), D13
**Resumen del ADR**: primero un método no explícito (priority-flood con llenado y desborde) y después unos días del solver.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el asentamiento es de hidrología; determinista.
- Prohibido: el agua asentada en el hash del valle.
- Límite: 0,6 s a 4 km (medido en el spike) dentro de los 50 s del asentamiento.

## Criterios de aceptación
- [ ] En un mapa a mano, cada depresión recibe agua hasta su nivel de desborde según el caudal y la salida, y las celdas del cauce tienen la lámina de régimen con `n_manning_asentamiento`.
- [ ] Todas las celdas del cauce y de la charca inicial tienen lámina ≥ `profundidad_visible_min_m` (CA-19a y CA-19b de generación).
- [ ] El resultado es un `WaterState` en unidades enteras, igual en dos ejecuciones.
- [ ] El terreno y el mapa estático no cambian (CA-28 de generación).

## Notas de implementación
- Referencia: `Depresiones.cs` de `prototypes/spike-agua-gpu-multirresolucion` o `spike-agua-fotogramas-optimizacion` (se reescribe).
- Recibe como argumentos el terreno, las celdas del cauce y de la charca, el caudal, `n_manning_asentamiento` y `profundidad_visible_min_m` (no depende de `MapGeneration`); los dos últimos salen de los datos de la historia 011.
- `[PREGUNTA: aplicada la recomendada]` La salida no explícita queda un 12–19 % por debajo en volumen y la completa la historia 010 con días del solver.

## Fuera de alcance
- 010: días del solver y convergencia. El suelo y el acuífero (017–023).

## Archivos
- src/Simulation/Water/DepressionFill.cs
- src/Simulation/Water/ChannelSteadyDepth.cs
- src/Simulation/Water/WaterSettlingStart.cs
- tests/Simulation.Tests/Water/WaterSettlingStartTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter FullyQualifiedName~WaterSettlingStartTests` con `WaterSettlingStart.Build` sin comportamiento: 8 fallan, 0 pasan.
```
System.NotImplementedException : The method or operation is not implemented.   (7 casos)
A_channel_that_does_not_reach_its_entry_from_its_exit_is_rejected: Expected: typeof(System.ArgumentException), Actual: typeof(System.NotImplementedException)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-002-estado-y-contratos.md; historia-011-datos-de-hidrologia.md
- Desbloquea: production/stories/generacion-del-mapa/historia-021-asentamiento-del-agua.md (con la 010)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
