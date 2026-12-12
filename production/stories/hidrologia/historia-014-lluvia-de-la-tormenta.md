# Historia 014: Lluvia de la tormenta

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r73-hidrologia
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 4 y 5
**Pruebas**: `pruebas.md` (en borrador), CA-06a, CA-07a, CA-07b, CA-46
**Requisitos**: TR-agua-007
**ADR**: ADR-0023 — Microclima (aprobado), D7; ADR-0001 D6, D8
**Resumen del ADR**: la lluvia del paso es la diferencia entre fracciones acumuladas aplicadas a la lámina total, en enteros.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `IRainSource` puro; clima nunca escribe la entrada del agua.
- Prohibido: lámina × fracción en `double`; entregar una tormenta de otro día.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-46: con un doble de clima (lámina L, duración D, inicio k0), los pasos k0 a k0 + D − 1 reciben las diferencias de fracción, la suma es L exacta y fuera no llueve.
- [ ] CA-07b: tormenta de 20 mm en 1, 2 y 3 h: total exacto y nunca en un solo paso.
- [ ] CA-06a: la lluvia total de la estación es la del doble (80, 48 y 112 mm).
- [ ] CA-07a (parte de superficie): en roca, lo que llega a la rambla es la lluvia sobre la ladera.

## Notas de implementación
- `IRainSource.TryGetStormStep` devuelve L en la unidad mínima, F(j − 1) y F(j) en Q16 y la marca de primer paso (agua-nucleo §2). El doble es del test: `mundo/clima` no está implementado.
- La parte de infiltración de CA-07a la cubre la historia 018.

## Fuera de alcance
- 018: infiltración de la tormenta.

## Archivos
- src/Simulation/Water/IRainSource.cs
- src/Simulation/Water/StormRain.cs
- src/Simulation/Water/WaterStepInput.cs
- tests/Simulation.Tests/Water/StormRainTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~StormRainTests|FullyQualifiedName~InputsOfLaterStories"` → 12 fallan, 1 pasa (13):
- `StormRainTests` (CA-46, CA-06a, CA-07b, región): `System.NotImplementedException` en `StormRain.At`.
- `Rain_OnADryMap_WetsEveryCell`, `RainOfAStep_IsNotServedToAWithdrawalOfThatStep`: `NotSupportedException : The twin does not take rain yet.`
- `NegativeRain_IsRejected`: `Assert.Throws() Failure: No exception was thrown`.
- Pasa `InputsOfLaterStories_AreNotSilentlyIgnored` (ahora con la región 1): hoy el gemelo rechaza cualquier lluvia.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-006-entradas-y-extracciones.md
- Desbloquea: historia 018 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
