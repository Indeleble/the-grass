# Historia 006: Entradas del paso y extracciones

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r31-hidrologia
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 12 y casos límite de reparto
**Pruebas**: `pruebas.md` (en borrador), CA-15a, CA-15b, CA-15c, CA-15h
**Requisitos**: TR-agua-020
**ADR**: ADR-0020 — Canales y obras hidráulicas (aprobado), D7
**Resumen del ADR**: servido = mín(pedido, agua al empezar el paso); reparto a igual fracción en enteros; lo servido vuelve con el resumen.
**Versión del ADR**: 2026-12-03
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: producto en 64 bits; lotes cortando solo entre celdas.
- Prohibido: sumar extracciones por celda antes del núcleo o recortarlas por trozo.
- Límite: `apply_sources` ≤ 0,15 ms con 10.000 entradas (la cifra es de la GPU; en la gemela se anota la medida).

## Criterios de aceptación
- [x] CA-15a y CA-15c: con 10 m³ y peticiones de 8 y 12, se sirven 4 y 6; sin agua o sin peticiones, 0 y sin error. — `ShortWater_IsSharedInTheSameFraction`, `NoWater_ServesNothing`, `NoRequests_TakeNothing`
- [x] CA-15b: las 6 permutaciones de tres peticiones dan las mismas entregas; las unidades sobrantes se dan una a una en orden canónico. — `AnyOrderOfArrival_GivesTheSameDeliveries`, `LeftOverUnits_FollowTheSystemBeforeTheRequester`
- [x] CA-15h (parte del núcleo): extracciones antes que lluvia y aportes; un traslado suma lo servido a su celda de descarga en el mismo paso. — `Withdrawals_GoBeforeDeposits`, `Transfer_PutsWhatItServedInTheDestinationAfterEveryExtraction` (lluvia: historia 014)
- [x] Lo servido por entrada vuelve en el resumen del paso, en el orden de entrada, y el balance es exacto. — `ServedAmounts_ComeBackInTheOrderOfTheInputAndTheBalanceIsExact`

## Notas de implementación
- Orden: celda, ordinal del sistema, identificador de quien pide (agua-nucleo §2).
- Comprobado en el código (2026-12-12): `CpuWaterSolver.ThrowIfNotSupported` rechaza hoy toda entrada; esta historia admite `Withdrawals`, `Transfers` y `Deposits`. `WaterChunkSummary` no lleva lo servido: se le añade aquí.
- De CA-15h, lo del saldo («el aporte no usa todavía el saldo») es de la historia 024.

## Fuera de alcance
- Historia 024: saldo por sistema. Historia 014: de dónde sale la lluvia.

## Archivos
- src/Simulation/Water/WaterSources.cs
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/WaterStepInput.cs
- src/Simulation/Water/WaterChunkSummary.cs
- tests/Simulation.Tests/Water/WaterSourcesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter WaterSourcesTests`, con las dos propiedades de lo servido solo como firmas (2026-12-12).
- Los tests con entradas (`ShortWater_…`, `NoWater_…`, `Transfer_…`, `ServedAmounts_…`, `WaterPutIntoADryChunk_…`, etc.): `System.NotSupportedException : The twin does not take step inputs yet.`
- `CellBeyondTheMap_…`: se esperaba `ArgumentOutOfRangeException` y llega `NotSupportedException`.
- `NegativeAmounts_AreRejected` (3 casos): no se lanza ninguna excepción.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` (2026-12-12): Presentation 1.119 pasan; Simulation 6.835 pasan, 1 omitido, 0 fallan. `dotnet build` sin warnings y `dotnet format --verify-no-changes` en verde. Sin soak (no hay línea base). Medida: `apply_sources` con 10.000 extracciones en la gemela, 0,24 ms (Release, mejor de 50; la cifra de 0,15 ms es de la GPU).

**Desviaciones y decisiones propias**:
- La gemela no ordena las peticiones: recibe las listas ya en orden canónico (las cierra `agua.entradas`, historia 015) y `WaterStepInput` rechaza otro orden. `AnyOrderOfArrival_…` hace de ordenación el propio test.
- Con la misma celda, sistema y quien pide en las dos listas, la extracción va antes que el traslado.
- `WaterStepInput` rechaza cantidades negativas, y la gemela rechaza en `BeginStep` las celdas fuera del mapa.
- Lo servido vuelve en `WaterChunkSummary.ServedWithdrawals` y `ServedTransfers`, cada una en el orden de su lista.
- La lluvia sigue sin admitirse (historia 014): de «extracciones antes que lluvia y aportes» se prueba la parte de los aportes.
- El test de la historia 004 que comprobaba que las entradas no admitidas lanzan usa ahora lluvia en vez de un depósito.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `WaterSources.cs`, `CpuWaterSolver.cs`, `WaterStepInput.cs`, `WaterChunkSummary.cs`, `WaterSourcesTests.cs`
1. `CpuWaterSolver` sigue por encima de las ~300 líneas — Consecuencia: cuesta más mantenerlo al añadir cotas y lluvia — Propuesta: deuda (disparador: historia 007), sacando el resumen por trozo a su clase (la misma entrada que en la historia 005).

## Dependencias
- Depende de: production/stories/hidrologia/historia-004-gemela-nucleo-de-superficie.md
- Desbloquea: historias 014, 015 y 024 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
