# Historia 034a: Foto de H y su puerto en el solver

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-034a-foto-y-puerto
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
Parte de la [034](historia-034-foto-de-la-humedad.md). Puerto primero (`.claude/rules/sesiones.md`, práctica 6).
**Condición previa: permiso del usuario** (`src/Simulation/Water/`; `src/WaterGpu/` por el decorador).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0
**Pruebas**: criterios de ADR-0013 (D2, D8)
**Requisitos**: TR-agua-005, TR-agua-017
**ADR**: ADR-0013 (aprobado), D2, D8
**Resumen del ADR**: la foto de H es `uint16` por celda, con su paso de origen, se pide en p − R_h y trae también las sumas de percolación por trozo.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation y WaterGpu
**APIs de Godot**: Ninguna nueva (el decorador solo reenvía)

## Criterios de aceptación
- [ ] El tipo de la foto lleva H por celda (`uint16`), su paso de origen y las sumas de percolación por trozo (ADR-0013 D2, D6), y es inmutable.
- [ ] `IWaterSolver` gana pedir, intentar tomar y esperar la foto de un paso. ADR-0013 propone `SoilMoisturePhoto`, `TryTakeMoisture` y `WaitMoisture`; los nombres definitivos se fijan aquí y la ficha anota cuáles quedan.
- [ ] La gemela entrega la foto del paso pedido; pedida en el paso q y esperada después de avanzar más pasos, es la de q y no el estado vivo.
- [ ] **Stub de GPU:** la implementación por defecto del puerto es la de un solver sin humedad: pedir la foto lanza `NotSupportedException` con un mensaje que nombra el solver, sin quedarse esperando. `GpuWaterSolver` la hereda sin cambios hasta la 039b, y nadie la pide porque la 033a no monta el suelo con ese solver.
- [ ] **Decoradores:** `RiverlessWaterSolver` y `RenderThreadWaterSolver` reenvían los tres miembros al solver interior (el segundo, en el hilo de render). Un test con un doble comprueba el primero; el segundo, un caso del arnés.

## Presupuesto de rendimiento
`[PREGUNTA: aplicada la recomendada: tomar la foto en la gemela ≤ 15 ms a 4 km, 16 hilos, máquina de referencia de agua-nucleo §10, una vez al día; sin foto pedida, coste 0 por paso. Valor propuesto para data/water/core/core.jsonc como twin_moisture_photo_budget_ms = 15; se anota en Evidencias, la clave no se añade hasta que algo la lea. El coste de GPU es de la 039b.]`

## Fuera de alcance
- Quién la pide y la publica, capa dispersa, hash y guardado (034b). Lectura asíncrona en GPU (039b). La capa Humedad en pantalla.

## Archivos
- src/Simulation/Water/HumiditySnapshot.cs (nuevo)
- src/Simulation/Water/IWaterSolver.cs
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Session/SessionWater.cs
- src/WaterGpu/RenderThreadWaterSolver.cs
- Test: tests/Simulation.Tests/Water/HumiditySnapshotTests.cs (nuevo) y un caso en tests/WaterGpu.Harness/

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; el caso del arnés, con Godot con ventana y su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 032b.
- Desbloquea: 034b, 039b.
- Conflictos: `RenderThreadWaterSolver.cs` con 046b; `SessionWater.cs` con 033a; no a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
