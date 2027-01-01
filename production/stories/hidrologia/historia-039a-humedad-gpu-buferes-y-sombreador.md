# Historia 039a: Humedad en GPU: búferes y sombreador del subpaso normal

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada — espera a la 039d (4 archivos de producción contados contra `4366270e`, sesión r781). Necesita Godot con ventana y GPU
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Modelo**: Opus, con revisión de `godot-shaders-specialist`
> **Rama**: historia/hidrologia-039a-humedad-gpu-sombreador
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Parte de la [039](historia-039-nucleo-de-humedad-en-gpu.md).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado) · **Requisitos**: TR-agua-009, 017
**ADR**: ADR-0013 (aprobado), D1, D2, D5, D7, D12 · **Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice` (verificar con Context7 en 4.7.2 antes)
**Manifiesto**: cada cambio del núcleo, a la vez en gemela y GPU; solo enteros; no leer `data/`; ≤ 2,5 ms de GPU por subpaso a 4 km.

## Criterios de aceptación
- [ ] Con la misma entrada (lámina, W y restos, capas, caras cerradas) y un subpaso normal (infiltración lenta, cubo, evaporación libre y lateral, en el orden de `SoilStep.Run`), GPU y gemela dan el mismo hash de lámina, suelo y restos con N = 5, 25 y 37.
- [ ] Las tablas φ y ψ son las de `Simulation` (039d), subidas por el solver.
- [ ] Sin capas de suelo, los casos existentes del arnés dan lo mismo que antes.
- [ ] La partida no cambia: `RunsSoilMoisture` sigue falso y `BeginStep` sigue rechazando trabajo de suelo salvo por una costura interna que solo usa el arnés.
- [ ] Se anotan los ms por subpaso a 4 km con marcas de GPU.

## Fuera de alcance
- Foto, sumas e hilo de render (039b). Tormenta, factor, trozos sucios, aportes y películas (039c). Activar en la partida (039e).

## Archivos
- src/WaterGpu/GpuSoilBuffers.cs (nuevo)
- src/WaterGpu/soil_step.glsl (nuevo)
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuWaterCore.cs
- Test: casos nuevos en tests/WaterGpu.Harness/

## Evidencias
**Tipo**: Integración · **Exigido**: casos del arnés antes que la implementación, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 029c, 032a (hechas), 039d. Desbloquea: 039b.
- Conflictos: `src/WaterGpu/` con 046b y 034a; en serie.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado.
