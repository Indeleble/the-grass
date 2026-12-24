# Historia 020: Se distingue una planta sana, una con sed y una muerta

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: bloqueada — espera a la 019
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: S
> **Rama**: historia/vegetacion-020-estados-de-planta-legibles
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41, CA-49
**Requisitos**: TR-veg-007
**ADR**: [ADR-0018](../../../docs/40-decisiones/adr-0018-render-de-instancias.md) — render de instancias (estado: aprobado)
**Resumen del ADR**: 0018: bloques de 128 m, un `MultiMesh` por aspecto y nivel; `Presentation` hace las listas y `Game` solo las sube.
**Versión del ADR**: 0018 = 2026-12-06
**Ensamblado**: Presentation y Game
**APIs de Godot**: Las de la 019
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la vista solo lee lo publicado.
- Prohibido: decidir nada de la simulación o usar azar propio.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] CA-41 (sin tocón ni rebrote, que no están en el MVP): en una captura en gris el usuario distingue por la forma sana, con poco vigor, muerta en pie, plántula, joven y adulta.
- [ ] Un chopo en invierno se distingue de uno muerto.
- [ ] Una planta con sed se ve primero con la copa rala y después muerta; ninguna desaparece de golpe.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- La silueta de invierno la fija el art-director con el usuario (pregunta 7 de la especificación).

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Presentation/Instances/PlantInstanceLists.cs
- src/Game/Instances/plant_instance.gdshader
- Test: tests/Presentation.Tests/Instances/PlantInstanceListsTests.cs

## Casos de prueba
Preparación: partida con la semilla de prueba y la escena de los criterios. Qué mirar y condición de paso: cada criterio, en captura.

## Evidencias
**Tipo**: Visual · **Exigido**: captura con godot-mcp-runtime en `production/informes/evidencias/vegetacion-020/` y revisión del usuario anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 019. La sed se ve con datos de prueba hasta la 024.
- Desbloquea: ninguna.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
