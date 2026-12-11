# Historia 021: Cota máxima del agua por trozo hacia la cámara

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (permisos de las historias 007 y de hidrologia P-W)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-021-cota-del-agua-para-la-camara
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: la carpeta `src/Simulation/Water/` (épica de hidrología) y las de cámara (historia 007).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 1 y 5
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-13, CA-13b con la publicación real
**Requisitos**: TR-camara-006
**ADR**: ADR-0017 (estado: aprobado), D12; ADR-0010 (estado: aprobado)
**Resumen del ADR**: la cota máxima de superficie por trozo de agua se publica como columna; la cámara usa la mayor de los trozos bajo ella y sus vecinos.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Simulation y Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: conservador: la cámara nunca queda bajo el agua.
- Prohibido: lecturas de la GPU añadidas; publicar cambiando estado.
- Límite: sin recorrer celdas al publicar.

## Criterios de aceptación
- [ ] GIVEN agua en un trozo THEN la vista conoce su cota máxima tras la publicación; un trozo seco no limita.
- [ ] `IWaterSurfaceView` devuelve la mayor de los trozos bajo el punto y sus vecinos.
- [ ] La publicación no cambia el hash.

## Notas de implementación
- El resumen por trozo ya lo guarda el estado del agua (hidrología 002).

## Fuera de alcance
- Dibujar el agua.

## Archivos
- src/Simulation/Water/WaterCeilingPublisher.cs
- src/Presentation/View/WaterCeilingMirror.cs
- tests/Presentation.Tests/View/WaterCeilingMirrorTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests xUnit escritos antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-012-limites-de-suelo-y-agua.md, production/stories/hidrologia/historia-002-estado-y-contratos.md y production/stories/hidrologia/historia-015-procesos-del-paso-y-hash.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
