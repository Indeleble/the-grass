# Historia 039b: Humedad en GPU: foto, percolación, guardado e hilo de render

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada — espera a 034c y 039a (5 archivos de producción contados contra `4366270e`, sesión r781). Necesita Godot con ventana y GPU
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-039b-humedad-gpu-foto
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Parte de la [039](historia-039-nucleo-de-humedad-en-gpu.md).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado) · **Requisitos**: TR-agua-009, 017
**ADR**: ADR-0013 (aprobado), D2, D8, D10 · **Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice.BufferGetDataAsync`, `RenderingServer.CallOnRenderThread` (verificar con Context7 en 4.7.2 antes)
**Manifiesto**: solo enteros; el `RenderingDevice`, en el hilo de render; nada de lectura bloqueante de la foto.

## Criterios de aceptación
- [ ] La foto (H y sumas) llega por el puerto de la 034a con su paso de origen, sin lectura bloqueante en el camino normal, e igual a la de la gemela con la misma entrada.
- [ ] `ExportState` lleva suelo, restos y sumas en curso y `Load` los sube: guardar a mitad, cargar y continuar da el mismo hash que no parar.
- [ ] `RenderThreadWaterSolver` reenvía `TakePercolation`; pedir y esperar la foto a través de él da lo mismo que contra el solver directo y cerrar con una foto pendiente no deja a nadie esperando.
- [ ] Se anotan los ms de GPU de la petición a 4 km; caben en los 4 ms por fotograma del agua.

## Fuera de alcance
- Tormenta y demás paridad (039c). Activar en la partida (039e).

## Archivos
- src/WaterGpu/GpuWaterReadback.cs
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuSoilBuffers.cs
- src/WaterGpu/soil_step.glsl
- src/WaterGpu/RenderThreadWaterSolver.cs
- Test: casos nuevos en tests/WaterGpu.Harness/

## Evidencias
**Tipo**: Integración · **Exigido**: casos del arnés antes que la implementación, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 034a, 034c, 039a, 039d. Desbloquea: 039c.
- Conflictos: `src/WaterGpu/` con 046b; en serie.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado.
