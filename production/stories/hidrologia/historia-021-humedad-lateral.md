# Historia 021: Humedad lateral

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-17)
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
- [x] CA-43: balance 0 y mismo resultado en cualquier orden y con 1 o 16 hilos. — `TheResult_IsTheSameInAnyOrderAndWith1Or16Threads`
- [x] CA-12: muros, roca y escalones no dejan pasar humedad. — `AWall_BetweenAPondAndDrySoil_LetsNothingThrough` y `ClosedFacesTests`
- [x] CA-11: junto a una charca en limo, a los 30 días H ≥ `humedad_seco_max_pct` hasta `alcance_humedad_lateral_m` y no a tres veces esa distancia. — `BesideAPondInSilt_After30Days_TheSoilIsMoistUpToTheReachAndNotAtThreeTimesIt`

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
**Verde final** (lo rellena /dev-story), sobre 51ee4e3f:
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 1477 + 8157 pasan, 0 fallan; build sin warnings.
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Water"`: 28 pasan, 0 fallan.
- `dotnet format --verify-no-changes` sobre los cuatro archivos `.cs` de la historia: sin cambios.
- `tools/comprobar-premisas.ps1`: sin hallazgos.
- CA-11 se cumple con los valores actuales de datos: no hay calibración que pasar a systems-designer. El test copia esos valores (limo, 15 %, 2 m); no los lee de `data/`.
- El test del cuarto del hueco con lámina estaba mal montado (el sitio casi lleno cedía a vecinos secos); se corrigió en f83a60fa, antes del `feat`.
- Las clases nuevas no están montadas: ningún archivo de `src/` ni de `tools/` las referencia.

**Decisiones propias**:
- El umbral de escalón vertical no existe en `data/` ni en la especificación: entra como parámetro de `ClosedFaces.Derive`. [PREGUNTA: aplicada la recomendada, el valor se fija en `data/` al montar; no se inventa aquí]
- Un muro construido cierra las cuatro caras de su celda (así una línea en diagonal también corta).
- Una pared de roca cierra solo las caras hacia vecinos cuya superficie está por debajo de su coronación.

## Dependencias
- Depende de: production/stories/hidrologia/historia-020-cubo-del-suelo.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `LateralMoisture.cs`, `ClosedFaces.cs` y sus dos archivos de tests (una pasada, en la misma sesión, tras premisas y batería rápida)
Sin cambios obligatorios. ADR-0013 D7: conforme. TDD: test antes que `feat`.
1. `ClosedFaces.Derive` recibe `verticalStepMinUnits`, que hoy no tiene valor en `data/` ni en la especificación (`ClosedFaces.cs:28`) — Consecuencia: quien lo monte tendrá que elegir un número de diseño — Propuesta: deuda (disparador: la historia que monte la humedad lateral en la raíz; clave nueva en `data/water/hydrology/`).
2. `ClosedFaces.Derive` recorre el mapa entero y no se deriva por trozos sucios como pide ADR-0013 D9 (`ClosedFaces.cs:28`) — Consecuencia: si se llama tras cada edición, el coste crece con el mapa — Propuesta: deuda (disparador: la historia que la monte); medir con SimCli.
3. Un muro cierra su celda aunque esté enterrado bajo un relleno (`ClosedFaces.cs:96`) — Consecuencia: el suelo por encima de un muro enterrado no recibiría humedad lateral — Propuesta: deuda (disparador: conectar `StandingWalls.Finished` al montar).
4. El test de CA-11 copia los valores de limo y el 15 % en lugar de leerlos de `data/` (`LateralMoistureTests.cs:23`) — Consecuencia: una recalibración en `data/` puede romper CA-11 sin que falle ningún test — Propuesta: deuda (disparador: primer cambio de `lateral_k_mm_per_day` o `dry_max_moisture_pct`).

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS). Decision propia confirmada: en 024, si varios aportes de un sistema superan su saldo se conceden por orden de celda y peticionario sin reparto proporcional.
