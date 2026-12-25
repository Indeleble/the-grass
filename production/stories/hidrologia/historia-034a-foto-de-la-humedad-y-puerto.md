# Historia 034a: Foto de H y su puerto en el solver

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista (2026-12-25, sesión r781: 4 archivos de producción contados contra `4366270e`; la gemela pasa a la 034c). El caso del arnés necesita Godot con ventana
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/hidrologia-034a-foto-y-puerto
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Parte de la [034](historia-034-foto-de-la-humedad.md). Puerto primero (`.claude/rules/sesiones.md`, práctica 6).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0
**Pruebas**: criterios de ADR-0013 (D2, D8) · **Requisitos**: TR-agua-005, 017
**ADR**: ADR-0013 (aprobado), D2, D8 · **Ensamblado**: Simulation y WaterGpu · **APIs de Godot**: Ninguna nueva

## Criterios de aceptación
- [ ] El tipo de la foto lleva H por celda (`uint16`, centésimas de tanto por ciento, 0 a 10.000), su paso de origen y las sumas de percolación por trozo, y es inmutable. `[PREGUNTA: aplicada la recomendada: la escala]`
- [ ] `IWaterSolver` gana pedir, intentar tomar y esperar la foto de un paso; la ficha anota los nombres que quedan.
- [ ] La implementación por defecto es la de un solver sin humedad: pedir lanza `NotSupportedException` con el nombre del solver, sin quedarse esperando. La heredan `CpuWaterSolver` (hasta la 034c) y `GpuWaterSolver` (hasta la 039b).
- [ ] `RiverlessWaterSolver` y `RenderThreadWaterSolver` reenvían los tres miembros (el segundo, en el hilo de render): un doble comprueba el primero; un caso del arnés, el segundo.

## Fuera de alcance
- La gemela (034c), quién pide la foto (034b), capa publicada (034d), GPU (039b).

## Archivos
- src/Simulation/Water/HumiditySnapshot.cs (nuevo)
- src/Simulation/Water/IWaterSolver.cs
- src/Simulation/Session/SessionWater.cs
- src/WaterGpu/RenderThreadWaterSolver.cs
- Test: tests/Simulation.Tests/Water/HumiditySnapshotTests.cs (nuevo) y un caso en tests/WaterGpu.Harness/

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; el caso del arnés, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 032b (hecha). Desbloquea: 034c, 034b, 039b.
- Conflictos: `RenderThreadWaterSolver.cs` con 046b y 039e; `SessionWater.cs` con 033a, 046b y vegetación 034.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
