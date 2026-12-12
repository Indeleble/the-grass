# Historia 029: Solver de GPU: núcleo de superficie

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/hidrologia-029-solver-de-gpu
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** para crear el proyecto `src/WaterGpu` (`TheGrass.WaterGpu`), que depende de GodotSharp, y añadirlo a la solución.
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: criterios de validación de ADR-0001 (necesitan Godot con ventana, fuera de `dotnet test`)
**Requisitos**: TR-agua-002, TR-agua-003, TR-agua-014, TR-agua-022
**ADR**: ADR-0001 — Método del agua (aprobado), D2, D13
**Resumen del ADR**: núcleo fusionado y despacho directo en el `RenderingDevice` principal; el adaptador solo implementa `IWaterSolver`.
**Versión del ADR**: 2026-11-29 (con sus notas)
**Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice`, `BufferGetDataAsync` (sin verificar en 4.7.2: TR-agua-022; verificar con Context7 antes)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada cambio del núcleo, a la vez en gemela y GPU.
- Prohibido: leer `data/`, decidir subpasos, ordenar entradas.
- Límite: 4 ms de GPU por fotograma a 60 fps.

## Criterios de aceptación
- [ ] GPU frente a gemela en los casos de las historias 004, 006 y 013: volumen ≤ 1,5·10⁻⁷ relativo e IoU ≥ 0,998.
- [ ] Mismo hash en dos ejecuciones y con el paso repartido.
- [ ] Un equipo sin compute falla al arrancar con un diagnóstico.
- [ ] Se anotan los ms por paso medidos.

## Notas de implementación
- El resto por cara es estado que se exporta y se carga (decisión D9 del 2026-12-12; agua-nucleo §2): unos 32 MB de GPU a 4 km. La GPU lo lleva en `float` y la gemela en coma fija de 2⁻³⁰: hay que fijar la conversión para que cargar continúe igual.
- Probablemente se divida (proyecto y búferes; núcleo; lecturas asíncronas): si pasa de 6 archivos, se para y se consulta.
- La retrollamada de lectura y el hilo de render se verifican primero (agua-nucleo, pregunta 10).

## Fuera de alcance
- Render del agua; núcleo de humedad en GPU (historia posterior).

## Archivos
- src/WaterGpu/WaterGpu.csproj
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/water_step.glsl
- TheGrass.sln
- src/Game/TheGrass.Game.csproj

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: prueba con Godot con ventana, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-005-activacion-hilos-y-reparto.md; historia-006-entradas-y-extracciones.md; historia-013-entrada-y-salida-por-los-bordes.md; historia-015-procesos-del-paso-y-hash.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
