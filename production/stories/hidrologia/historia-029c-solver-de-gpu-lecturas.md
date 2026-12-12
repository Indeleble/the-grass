# Historia 029c: Solver de GPU: lecturas asíncronas y medida

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-029c-solver-de-gpu-lecturas
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/WaterGpu/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Pruebas**: criterios de validación de ADR-0001 (necesitan Godot con ventana)
**Requisitos**: TR-agua-022
**ADR**: ADR-0001 — Método del agua (aprobado), D5
**Resumen del ADR**: el paso k usa el resumen k − R; si no ha llegado se espera.
**Versión del ADR**: 2026-11-29 (con sus notas; R = 8)
**Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice`, `BufferGetDataAsync` (sin verificar en 4.7.2: TR-agua-022; verificar con Context7 antes)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esperar antes que usar otro resumen.
- Prohibido: llamar al solver de GPU desde el hilo de simulación.
- Límite: 4 ms de GPU por fotograma a 60 fps.

## Criterios de aceptación
- [ ] `TryTakeSummary` y `WaitSummary` entregan el resumen del paso pedido, igual que el de la gemela dentro de la tolerancia de 029b.
- [ ] `RequestSheet` y `TryTakeSheet` entregan la lámina con su número de paso.
- [ ] Retrasar la llegada de una lectura no cambia el hash.
- [ ] Se anotan los ms por paso medidos, incluidos los dos casos caros: el mapa lleno de películas tras una tormenta (D19) y un embalse de 30 m, que obliga a unos 865 subpasos a todo el mapa activo.
- [ ] La lámina máxima del resumen es exactamente `techo(agua / 4)` en entero, sin `float` intermedio: el planificador da los mismos subpasos que con la gemela para el mismo estado.
- [ ] D19: el resumen cuenta las películas de los trozos no calculados, igual que la gemela.
- [ ] D20: la lectura del estado para guardar entrega el resto por cara como el mismo entero de la gemela; guardado en GPU y cargado en CPU, el estado es idéntico.

## Notas de implementación
- La retrollamada de lectura y el hilo de render se verifican primero (agua-nucleo, pregunta 10).

## Fuera de alcance
- Render del agua y núcleo de humedad (sin historia todavía).

## Archivos
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuWaterReadback.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: prueba con Godot con ventana, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-029b-solver-de-gpu-nucleo.md; historia-008-retardo-y-estado-exportable.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
