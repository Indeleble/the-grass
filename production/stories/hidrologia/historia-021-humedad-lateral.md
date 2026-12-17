# Historia 021: Humedad lateral

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r227-hidrologia-021
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 9 y F7
**Pruebas**: `pruebas.md` (en borrador), CA-11, CA-12, CA-43
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 — Humedad y acuífero (aprobado), D7
**Resumen del ADR**: por recolección; cada cara limita q a un cuarto del agua cedible y a un cuarto del hueco; las caras cerradas llegan como máscara.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: las dos celdas de la cara calculan el mismo entero.
- Prohibido: depender del orden de recorrido.
- Límite: sin presupuesto propio en la gemela.

## Criterios de aceptación
- [ ] CA-43: balance 0 y mismo resultado en cualquier orden y con 1 o 16 hilos.
- [ ] CA-12: muros, roca y escalones no dejan pasar humedad.
- [ ] CA-11: junto a una charca en limo, a los 30 días H ≥ `humedad_seco_max_pct` hasta `alcance_humedad_lateral_m` y no a tres veces esa distancia.

## Notas de implementación
- Si CA-11 no se cumple con los valores de datos, es calibración: se anota para systems-designer, no se retoca el valor en la historia.

## Fuera de alcance
- 022: cuándo se ejecuta.

## Archivos
- src/Simulation/Water/LateralMoisture.cs
- src/Simulation/Water/ClosedFaces.cs
- tests/Simulation.Tests/Water/LateralMoistureTests.cs
- tests/Simulation.Tests/Water/ClosedFacesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~LateralMoistureTests|FullyQualifiedName~ClosedFacesTests"`, con firmas que compilan y no hacen nada: 15 fallan y 2 pasan (los controles negativos: llano sin caras cerradas y escalón bajo el umbral). Aserciones que fallan:
- CA-11, `BesideAPondInSilt_After30Days_…`: `Assert.True` — `H at 1 cells: 0`
- CA-12, `AWall_BetweenAPondAndDrySoil_LetsNothingThrough`: `Assert.True` — `without the wall the moisture gets there`
- CA-12, `AWall_ClosesTheFourFacesOfItsCell`: `Assert.Equal() Failure: Collections differ`, `Actual: []` (igual en roca, escalón y esquina)
- CA-43, `TheResult_IsTheSameInAnyOrderAndWith1Or16Threads`: `Assert.NotEqual` sobre la huella inicial (nada se ha movido)
- D7, `EachFace_GivesAtMostAQuarterOfWhatTheGiverCanCede`: `Expected: 1000`, `Actual: 0`
- D7, `ASheet_GivesWholeUnitsOf100Millilitres`: `Expected: 3`, `Actual: 7`
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-020-cubo-del-suelo.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
