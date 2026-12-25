# Historia 039c: Humedad en GPU: paridad de tormenta, cortes, aportes y películas

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-039c-humedad-gpu-paridad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
Parte de la [039](historia-039-nucleo-de-humedad-en-gpu.md).
**Condición previa: permiso del usuario** (`src/WaterGpu/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: criterios de ADR-0013 (necesitan Godot con ventana, fuera de `dotnet test`)
**Requisitos**: TR-agua-009, TR-agua-017
**ADR**: ADR-0013 (aprobado), D1, D4, D6, D9
**Resumen del ADR**: con la misma entrada, GPU y gemela dan el mismo hash, también en la tormenta, con trozos sucios, factor de percolación y trozos sin calcular.
**Versión del ADR**: 2026-12-01
**Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice` (verificar con Context7 en 4.7.2 antes)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada cambio del núcleo, a la vez en gemela y GPU; aritmética solo entera.
- Prohibido: leer `data/`; relajar la igualdad de hash a una tolerancia.
- Límite: ≤ 2,5 ms de GPU por subpaso a 4 km (dato).

## Criterios de aceptación
- [ ] Mismo hash que la gemela en el primer paso de una tormenta con lluvia pendiente (018, 032b).
- [ ] Mismo hash con un trozo sucio con W_max menor (035) y con aportes al suelo (024, 032a).
- [ ] Mismo hash con el factor de percolación por tramo (033a).
- [ ] Mismo hash en un mapa con películas en trozos sin calcular (040, D19).
- [ ] El solver pasa a declarar que ejecuta la humedad: una partida con agua en GPU monta el suelo por la misma raíz (033a) y, con semilla fija, da el mismo hash que la gemela en el primer cierre de día.
- [ ] Se anotan los ms por subpaso de humedad medidos a 4 km, con y sin tormenta, frente a los 2,5 ms.

## Fuera de alcance
- El reparto entre fotogramas (046b) y el presupuesto de tormenta. Bajar el coste por subpaso más allá del límite. La capa Humedad en pantalla.

## Archivos
- src/WaterGpu/soil_step.glsl
- src/WaterGpu/water_sources.glsl
- src/WaterGpu/GpuSoilBuffers.cs
- src/WaterGpu/GpuWaterSolver.cs
- `RenderThreadWaterSolver.cs`: tendrá que reenviar la humedad cuando la calcule la GPU (revisión previa de r767)
- Test: casos nuevos en tests/WaterGpu.Harness/

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: casos del arnés antes que la implementación, con Godot con ventana y su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 024, 032b, 033a, 035, 039b, 040.
- Conflictos: `src/WaterGpu/` con 046b; en serie.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
