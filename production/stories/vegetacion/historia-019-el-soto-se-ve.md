# Historia 019: El soto se ve en el valle

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: bloqueada — espera a la 018
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/vegetacion-019-el-soto-se-ve
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41 (parte)
**Requisitos**: TR-veg-007, TR-render-001
**ADR**: [ADR-0018](../../../docs/40-decisiones/adr-0018-render-de-instancias.md) — render de instancias (estado: aprobado)
**Resumen del ADR**: 0018: bloques de 128 m, un `MultiMesh` por aspecto y nivel; `Presentation` hace las listas y `Game` solo las sube.
**Versión del ADR**: 0018 = 2026-12-06
**Ensamblado**: Game
**APIs de Godot**: `RenderingServer` y `MultiMesh`, según ADR-0018 D1 (a verificar en la historia)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la vista solo lee lo publicado.
- Prohibido: decidir nada de la simulación o usar azar propio.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] En el juego se ven las plantas de la semilla donde dice la simulación, con forma distinta por especie.
- [ ] Cada especie pasa de malla completa a simplificada y a silueta con la distancia (ADR-0018 D2).
- [ ] Al mover la cámara y al cambiar plantas no hay tirones: percentil 99 dentro de `frame_time_p99_max_ms` de `terrain_view.jsonc` (RI2).
- [ ] Captura del soto junto al río, de cerca y de lejos, revisada por el usuario. Incluye el salto entre niveles (I7, RI14).
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- `godot-shaders-specialist` revisa el sombreador y `godot-csharp-specialist` el código de Godot (`sesiones.md`).

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Game/Instances/InstanceBatchView.cs (nuevo)
- src/Game/Instances/plant_instance.gdshader (nuevo)
- src/Game/Valley/ValleyView.cs
- src/Game/SessionHost.cs

## Casos de prueba
Preparación: partida con la semilla de prueba y la escena de los criterios. Qué mirar y condición de paso: cada criterio, en captura.

## Evidencias
**Tipo**: Visual · **Exigido**: captura con godot-mcp-runtime en `production/informes/evidencias/vegetacion-019/` y revisión del usuario anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 018.
- Desbloquea: 020.
- Conflictos: `ValleyView.cs` con r747 y render 023b-2 y 023c.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
