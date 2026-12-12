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
- [ ] Las dos celdas de una cara usan el mismo entero: una sola función con los argumentos orientados como en `SurfaceFlux.Move` (`from` = oeste o norte siempre) y el cálculo marcado `precise`. Balance de agua exacto, sin una unidad de diferencia, tras ≥ 10⁵ pasos en un mapa rugoso (plantilla: sonda P1). Si no se puede garantizar, núcleo en dos pasadas como la gemela.
- [ ] D20 (2026-12-12): el resto por cara va en la GPU en el mismo entero de coma fija de 2⁻³⁰ que en la gemela; lo exportado por un solver se carga en el otro sin conversión y el estado vuelve idéntico.
- [ ] D19: un trozo con solo películas no se calcula (mismo umbral que la historia 040); conserva su agua y deja a cero caudal y resto en las dos copias.

## Notas de implementación
- El resto por cara no se cuantiza: se opera en entero (D20). Sustituye a la recomendada de la 029 (múltiplos de 2⁻²⁴).
- Un despacho fallido o un dispositivo perdido deja el solver inválido hasta `Load`, como la gemela (historia 041). `[PREGUNTA: aplicada la recomendada: qué hace la partida (recargar el último guardado o exportación) lo decide la historia que monte el solver en `Game`]`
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
- Depende de: production/stories/hidrologia/historia-029-solver-de-gpu.md; historia-005-activacion-hilos-y-reparto.md; historia-006-entradas-y-extracciones.md; historia-013-entrada-y-salida-por-los-bordes.md; historia-040-peliculas-sin-movimiento.md; historia-041-fallo-a-mitad-de-paso.md
- Desbloquea: historia 029c de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
