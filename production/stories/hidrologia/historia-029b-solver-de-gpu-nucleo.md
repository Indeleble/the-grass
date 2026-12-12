# Historia 029b: Solver de GPU: núcleo de superficie

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/hidrologia-029b-solver-de-gpu-nucleo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/WaterGpu/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: criterios de validación de ADR-0001 (necesitan Godot con ventana, fuera de `dotnet test`)
**Requisitos**: TR-agua-003, TR-agua-014
**ADR**: ADR-0001 — Método del agua (aprobado), D2, D13
**Resumen del ADR**: núcleo fusionado; misma aritmética que la gemela.
**Versión del ADR**: 2026-11-29 (con sus notas)
**Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice` (verificar con Context7 en 4.7.2 antes)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada cambio del núcleo, a la vez en gemela y GPU.
- Prohibido: leer `data/`, decidir subpasos, ordenar entradas.
- Límite: 4 ms de GPU por fotograma a 60 fps.

## Criterios de aceptación
- [ ] GPU frente a gemela en los casos de las historias 004, 006 y 013: volumen ≤ 1,5·10⁻⁷ relativo e IoU ≥ 0,998.
- [ ] Mismo hash en dos ejecuciones y con el paso repartido.
- [ ] Guardar a mitad, cargar y continuar da el mismo hash que no parar.

## Notas de implementación
- El resto por cara se cuantiza como fija la historia 029.
- El núcleo fusionado puede necesitar subpasos pares; hoy `WaterSubstepPlanner` no redondea (historia 003, revisión). Si hace falta, se decide en el planificador, no en el solver.

## Fuera de alcance
- Lecturas asíncronas (029c) y núcleo de humedad (sin historia todavía).

## Archivos
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuWaterBuffers.cs
- src/WaterGpu/water_step.glsl

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: prueba con Godot con ventana, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-029-solver-de-gpu.md; historia-005-activacion-hilos-y-reparto.md; historia-006-entradas-y-extracciones.md; historia-013-entrada-y-salida-por-los-bordes.md
- Desbloquea: historia 029c de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
