# Historia 039a: Humedad en GPU: búferes y sombreador del subpaso normal

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-039a-humedad-gpu-sombreador
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
Parte de la [039](historia-039-nucleo-de-humedad-en-gpu.md).
**Condición previa: permiso del usuario** (`src/WaterGpu/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: criterios de ADR-0013 (necesitan Godot con ventana, fuera de `dotnet test`)
**Requisitos**: TR-agua-009, TR-agua-017
**ADR**: ADR-0013 (aprobado), D1, D2, D5
**Resumen del ADR**: F2, F3, F4 y F7 en sombreadores enteros del mismo dispositivo que el agua; con la misma entrada, GPU y gemela dan el mismo hash.
**Versión del ADR**: 2026-12-01
**Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice` (verificar con Context7 en 4.7.2 antes)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada cambio del núcleo, a la vez en gemela y GPU; aritmética solo entera.
- Prohibido: leer `data/`.
- Límite: ≤ 2,5 ms de GPU por subpaso a 4 km (dato), dentro de los 4 ms de GPU por fotograma del agua.

## Criterios de aceptación
- [ ] Con el mismo estado de entrada (lámina, W y restos, capas) y un subpaso normal de humedad (infiltración lenta, cubo, lateral), GPU y gemela dan el mismo hash de lámina y suelo con N = 5, 25 y 37.
- [ ] Las tablas φ y ψ que usa son las que genera `Simulation`, subidas por el solver.
- [ ] Sin capas de suelo, todos los casos existentes del arnés de superficie dan lo mismo que antes.
- [ ] El solver sigue declarando que no ejecuta la humedad (032b): la partida no cambia hasta la 039c. El arnés la ejercita construyendo la entrada a mano.
- [ ] Se anotan los ms por subpaso medidos con marcas de GPU a 4 km.

## Fuera de alcance
- Foto, sumas de percolación e hilo de render (039b). Tormenta, factor, trozos sucios, aportes y películas (039c). El reparto entre fotogramas (046b).

## Archivos
- src/WaterGpu/GpuSoilBuffers.cs (nuevo)
- src/WaterGpu/soil_step.glsl (nuevo)
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuWaterCore.cs
- Test: casos nuevos en tests/WaterGpu.Harness/

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: casos del arnés antes que la implementación, con Godot con ventana y su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 029c, 032a.
- Desbloquea: 039b.
- Conflictos: `src/WaterGpu/` con 034a y 046b; en serie.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
