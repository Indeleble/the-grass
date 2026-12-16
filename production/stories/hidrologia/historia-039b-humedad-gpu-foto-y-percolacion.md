# Historia 039b: Humedad en GPU: foto, percolación e hilo de render

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-039b-humedad-gpu-foto
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
Parte de la [039](historia-039-nucleo-de-humedad-en-gpu.md).
**Condición previa: permiso del usuario** (`src/WaterGpu/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: criterios de ADR-0013 (necesitan Godot con ventana, fuera de `dotnet test`)
**Requisitos**: TR-agua-009, TR-agua-017
**ADR**: ADR-0013 (aprobado), D2, D8, D10
**Resumen del ADR**: foto de H y sumas de percolación con lectura asíncrona y su paso de origen; el estado del suelo se exporta y se carga.
**Versión del ADR**: 2026-12-01
**Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice.BufferGetDataAsync`, `RenderingServer.CallOnRenderThread` (verificar con Context7 en 4.7.2 antes)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: aritmética solo entera; todo lo que toca el `RenderingDevice`, en el hilo de render.
- Prohibido: lectura bloqueante de la foto de H.

## Criterios de aceptación
- [ ] La foto de H y las sumas de percolación llegan por el puerto de la 034a sin lectura bloqueante en el camino normal y con su paso de origen; son iguales a las de la gemela con la misma entrada.
- [ ] `ExportState` incluye el agua del suelo, sus restos y las sumas en curso, y `Load` los sube: guardar a mitad, cargar y continuar da el mismo hash que no parar.
- [ ] A través de `RenderThreadWaterSolver`, pedir la foto y esperarla da lo mismo que contra el solver directo, y cerrar con una foto pendiente no deja a nadie esperando (casos de la 045 en verde).
- [ ] Se anotan los ms de GPU de la petición de la foto a 4 km; caben en los 4 ms por fotograma del agua.

## Fuera de alcance
- Tormenta, factor por tramo, trozos sucios, aportes y películas, y activar la humedad en la partida (039c). Publicación (034b).

## Archivos
- src/WaterGpu/GpuWaterReadback.cs
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuSoilBuffers.cs
- src/WaterGpu/soil_step.glsl
- src/WaterGpu/RenderThreadWaterSolver.cs
- Test: casos nuevos en tests/WaterGpu.Harness/

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: casos del arnés antes que la implementación, con Godot con ventana y su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 033b, 034a, 034b, 039a.
- Desbloquea: 039c.
- Conflictos: `src/WaterGpu/` con 046b; en serie.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
