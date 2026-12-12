# Historia 006: Entradas del paso y extracciones

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r31-hidrologia
> **Versión del manifiesto**: 2026-12-08b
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
- [ ] CA-15a y CA-15c: con 10 m³ y peticiones de 8 y 12, se sirven 4 y 6; sin agua o sin peticiones, 0 y sin error.
- [ ] CA-15b: las 6 permutaciones de tres peticiones dan las mismas entregas; las unidades sobrantes se dan una a una en orden canónico.
- [ ] CA-15h (parte del núcleo): extracciones antes que lluvia y aportes; un traslado suma lo servido a su celda de descarga en el mismo paso.
- [ ] Lo servido por entrada vuelve en el resumen del paso, en el orden de entrada, y el balance es exacto.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-004-gemela-nucleo-de-superficie.md
- Desbloquea: historias 014, 015 y 024 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
