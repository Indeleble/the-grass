# Historia 029: Solver de GPU: proyecto, búferes y arranque

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-029-solver-de-gpu
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** para crear el proyecto `src/WaterGpu` (`TheGrass.WaterGpu`), que depende de GodotSharp, y añadirlo a la solución.
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: criterios de validación de ADR-0001 (necesitan Godot con ventana, fuera de `dotnet test`)
**Requisitos**: TR-agua-002, TR-agua-022
**ADR**: ADR-0001 — Método del agua (aprobado), D2, D13, D16; ADR-0029 — Raíz de composición (aprobado)
**Resumen del ADR**: despacho directo en el `RenderingDevice` principal; el adaptador solo implementa `IWaterSolver` y se inyecta por los puertos de la raíz.
**Versión del ADR**: ADR-0001 2026-11-29 (con sus notas); ADR-0029 2026-12-12
**Ensamblado**: WaterGpu, Game
**APIs de Godot**: `RenderingDevice` (verificar con Context7 en 4.7.2 antes)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el estado que se exporta es el que se cargó.
- Prohibido: leer `data/`, decidir subpasos, ordenar entradas.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] `Load` seguido de `ExportState` devuelve el mismo `WaterState`: lámina, caudales y resto por cara.
- [ ] Un equipo sin compute falla al arrancar con un diagnóstico.
- [ ] `Game` inyecta el solver de GPU por `SessionPorts`, sin otro montaje.

## Notas de implementación
- El resto por cara es estado que se exporta y se carga (decisión D9 del 2026-12-12; agua-nucleo §2): unos 32 MB de GPU a 4 km.
- La GPU lleva el resto en `float` y `WaterState` en coma fija de 2⁻³⁰. `[PREGUNTA: aplicada la recomendada: el núcleo cuantiza el resto a múltiplos de 2⁻²⁴ al acabar cada paso, que caben exactos en los dos formatos, para que cargar continúe igual]`
- La otra mitad del solver: historia 029b (núcleo) y 029c (lecturas asíncronas).

## Fuera de alcance
- Núcleo (029b), lecturas asíncronas (029c), render del agua y núcleo de humedad en GPU (sin historia todavía).

## Archivos
- src/WaterGpu/WaterGpu.csproj
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuWaterBuffers.cs
- TheGrass.sln
- src/Game/TheGrass.Game.csproj
- src/Game/SessionHost.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: prueba con Godot con ventana, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias

- **Antes de empezar (029, 029b y 029c):** revisión de diseño con Fable de la equivalencia entre la GPU y la gemela en CPU (decisión del usuario, 2026-12-12). No se implementa sin su informe en `production/informes/revisiones/`.
- Depende de: production/stories/hidrologia/historia-015-procesos-del-paso-y-hash.md; production/stories/montaje/historia-013-game-monta-con-hilo.md; production/stories/montaje/historia-018-agua-en-la-raiz.md
- Desbloquea: historia 029b de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
