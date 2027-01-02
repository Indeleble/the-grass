# Historia 049b: El agua pasa al procesador si falla la GPU

> **Épica**: montaje (`production/epics/montaje.md`)
> **Arreglo de**: auditoria-integral-detalle.md, AI-10
> **Estado**: Lista (archivos contados el 2027-01-02)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
`GpuWaterPort.Make` solo captura `NotSupportedException`. Un sombreador que no compila o un búfer que no se puede crear lanzan `InvalidOperationException` y el juego no arranca.
**ADR**: ADR-0001 (aprobado).

## Criterios de aceptación
- [ ] CA-H049b-1: ante un equipo sin cálculo en GPU, un sombreador que no compila o un recurso que no se crea, se usa el procesador y queda el motivo en `Warning`.
- [ ] CA-H049b-2: un error que no es de la GPU (argumento no válido, hilo de dibujo cerrado) no se traga.
- [ ] CA-H049b-3: si el solver falla a medio crear, libera todo lo que ya había creado (hoy no libera las lecturas ni la lámina).
- [ ] CA-H049b-4: un sombreador que el dispositivo no crea (identificador no válido) cuenta como fallo de GPU.

## Archivos
Contados sobre el código (2027-01-02), 4 de producción (`src/WaterGpu/`):
- GpuFallback.cs (nuevo, sin Godot: decide qué fallo pasa al procesador)
- GpuWaterPort.cs
- GpuWaterSolver.cs
- GpuCompute.cs

Tests: `tests/Presentation.Tests/Hosting/GpuFallbackTests.cs` (nuevo), con `GpuFallback.cs` enlazado en el `.csproj`. CA-H049b-3 y 4 necesitan GPU: los comprueba la revisión.

## Dependencias
- Ninguna. El aviso que se ve lo traduce la 049a.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa los criterios de arriba y manda donde difiera.
- CA-2: ni un objeto ya liberado: `ObjectDisposedException` es una `InvalidOperationException`, el tipo que usan los fallos de la GPU.
- CA-3: lo que hoy se pierde es lo creado dentro de `GpuWaterCore` y `GpuWaterSummary` si falla un búfer en su constructor; las lecturas aún no han creado nada y la lámina se crea la última.
- Archivos (5): `GpuFallback.cs`, `GpuWaterPort.cs`, `GpuCompute.cs`, `GpuWaterCore.cs` y `GpuWaterSummary.cs`. No entra `GpuWaterSolver.cs`.
- Tests: CA-3 y CA-4 con casos en `tests/WaterGpu.Harness/` forzando el fallo con una costura interna; sin GPU, quedan pendientes en la ficha.
- Definición de hecho: si cambia la simulación, soak (N/A).

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A con GPU sana.)
- [ ] /revisar-codigo aprobado.
