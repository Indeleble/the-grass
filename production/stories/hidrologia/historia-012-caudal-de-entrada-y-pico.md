# Historia 012: Caudal de entrada y pico de crecida

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r62-hidrologia
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 2 y 3, F1
**Pruebas**: `pruebas.md` (en borrador), CA-03a, CA-03b, CA-03c, CA-05a, CA-05b, CA-05c, CA-30
**Requisitos**: TR-agua-007
**ADR**: ADR-0005 — Azar determinista (aprobado); ADR-0004 (aprobado)
**Resumen del ADR**: azar por clave con un propósito registrado; volúmenes en enteros con acumulador.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: propósito de azar propio; aritmética `checked`.
- Prohibido: sortear el tipo de año (es de clima).
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-03a a CA-03c: con un doble de clima, el factor del año se aplica como dice F1, y hidrología no avanza ningún azar al cambiar de año.
- [ ] CA-05a: exactamente `dias_pico_crecida` días seguidos, nunca el día 1, los mismos con la misma semilla; 100 semillas con 14 de 15 empiezan el día 2.
- [ ] CA-05b y CA-05c: valores del ejemplo; el pico no lleva `factor_calendario`.
- [ ] CA-30: 15.778,8 m³ por día de juego con factor 6,0875 (en unidades de 0,1 L, sin perder el resto).

## Notas de implementación
- `IYearTypeSource` (normal, seco, húmedo) es el contrato con clima. El propósito de azar del inicio del pico es `hydrology.flood_peak_day`. `[PREGUNTA: aplicada la recomendada]`
- El propósito se declara en `HydrologyRollPurposes.TextIds` (precedente: `LifecycleRollPurposes`); quien lo entrega al registro de la partida es la raíz (ADR-0029; montaje 018).

## Fuera de alcance
- 013: meter el volumen en las celdas de entrada.

## Archivos
- src/Simulation/Water/RiverInflow.cs
- src/Simulation/Water/FloodPeak.cs
- src/Simulation/Water/IYearTypeSource.cs
- src/Simulation/Water/HydrologyRollPurposes.cs
- tests/Simulation.Tests/Water/RiverInflowTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RiverInflowTests"`, con solo las firmas. Fallan los tests de `RiverInflowTests`, todos por `System.NotImplementedException : The method or operation is not implemented.` en `HydrologyRollPurposes.get_TextIds()` (por ejemplo `TakeStep_DryYear_HalvesEverySeasonAndStopsSummer`, `Includes_PeakOfFourteenDaysOfFifteen_AlwaysStartsOnTheSecondDay`, `TakeStep_ASummerDay_LetsInTheWholeVolume`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-011-datos-de-hidrologia.md; production/stories/azar-determinista/historia-002-azar-por-clave.md; production/stories/azar-determinista/historia-005-registro-de-propositos.md
- Desbloquea: historias 013 y 028 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
