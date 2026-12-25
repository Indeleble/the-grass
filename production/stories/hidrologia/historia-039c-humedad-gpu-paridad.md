# Historia 039c: Humedad en GPU: paridad de tormenta, cortes, aportes y películas

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada — espera a 035 y 039b (4 archivos de producción contados contra `4366270e`, sesión r781; activar la humedad en la partida pasa a la 039e). Necesita Godot con ventana y GPU
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-039c-humedad-gpu-paridad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Parte de la [039](historia-039-nucleo-de-humedad-en-gpu.md).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado) · **Requisitos**: TR-agua-009, 017
**ADR**: ADR-0013 (aprobado), D1, D4, D6, D9 · **Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice` (verificar con Context7 en 4.7.2 antes)
**Manifiesto**: solo enteros; no leer `data/`; el hash igual, sin tolerancias; ≤ 2,5 ms de GPU por subpaso a 4 km.

## Criterios de aceptación
Cada uno, un caso del arnés con la misma entrada en gemela y GPU:
- [ ] Primer paso de una tormenta con lluvia pendiente, y los pasos siguientes.
- [ ] Un trozo sucio con W_max menor (035).
- [ ] Aportes al suelo (024, 032a), incluido uno sobre un trozo seco sin calcular.
- [ ] Factor de percolación por tramo distinto de 1.
- [ ] Un mapa con películas en trozos sin calcular (040).
- [ ] Se anotan los ms por subpaso a 4 km, con y sin tormenta.

## Fuera de alcance
- `RunsSoilMoisture` sigue falso (039e). Reparto entre fotogramas (046b).

## Notas de implementación
- `SoilStep.Reaching` es interno: la GPU calcula por su cuenta qué trozos activan la tormenta y los aportes.

## Archivos
- src/WaterGpu/soil_step.glsl
- src/WaterGpu/water_sources.glsl
- src/WaterGpu/GpuSoilBuffers.cs
- src/WaterGpu/GpuWaterSolver.cs
- Test: casos nuevos en tests/WaterGpu.Harness/

## Evidencias
**Tipo**: Integración · **Exigido**: casos del arnés antes que la implementación, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 024, 032b, 035, 039b, 040. Desbloquea: 039e.
- Conflictos: `src/WaterGpu/` con 046b; en serie.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado.
