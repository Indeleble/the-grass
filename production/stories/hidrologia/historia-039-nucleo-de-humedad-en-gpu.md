# Historia 039: Núcleo de humedad en GPU

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/hidrologia-039-humedad-en-gpu
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/WaterGpu/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: criterios de ADR-0013 (necesitan Godot con ventana, fuera de `dotnet test`)
**Requisitos**: TR-agua-009, TR-agua-017
**ADR**: ADR-0013 (aprobado), D1, D2, D5, D8
**Resumen del ADR**: F2, F3, F4 y F7 en sombreadores enteros del mismo dispositivo que el agua; con la misma entrada, GPU y gemela dan el mismo hash; foto de H con lectura asíncrona.
**Versión del ADR**: 2026-12-01
**Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice`, `BufferGetDataAsync` (verificar con Context7 en 4.7.2 antes)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada cambio del núcleo, a la vez en gemela y GPU; aritmética solo entera.
- Prohibido: leer `data/`, lectura bloqueante de la foto de H.
- Límite: ≤ 2,5 ms de GPU por subpaso a 4 km (dato).

## Criterios de aceptación
- [ ] Con el mismo estado de entrada, GPU y gemela dan el mismo hash con N = 5, 25 y 37.
- [ ] (r53) Los casos de mismo hash incluyen el primer paso de una tormenta con lluvia pendiente (018, 032), un trozo sucio con W_max menor (035), aportes al suelo (024), el factor de percolación por tramo (033) y un mapa con películas en trozos sin calcular (040, D19).
- [ ] Las tablas φ y ψ que usa son las que genera `Simulation`, subidas por el solver.
- [ ] La foto de H y las sumas de percolación llegan sin lectura bloqueante y con su paso de origen.
- [ ] Guardar a mitad, cargar y continuar da el mismo hash que no parar.
- [ ] Se anotan los ms por subpaso medidos.

## Archivos
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuSoilBuffers.cs
- src/WaterGpu/GpuWaterReadback.cs
- src/WaterGpu/soil_step.glsl

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: prueba con Godot con ventana, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 029c, 032, 033, 034, 035; 024 (aportes al suelo).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
