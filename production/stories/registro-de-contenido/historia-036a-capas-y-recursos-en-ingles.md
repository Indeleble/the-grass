# Historia 036a: Operaciones de capa y recursos en inglés (ADR-0026 M-5, parte 1)

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/migracion-ingles
> **Versión del manifiesto**: 2026-12-06
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/recursos/recursos-y-materiales/especificacion.md` (estado: aprobado), definición de recurso: unidad y masa por unidad
**Pruebas**: criterios de ADR-0026 (4)
**Requisitos**: TR-idioma-001, TR-mods-001
**ADR**: ADR-0026 (estado: aprobado); ADR-0007 (estado: aprobado)
**Resumen del ADR**: R4 y R2: operaciones `anadir`/`sustituir`/`parchear` → `add`/`replace`/`patch`; unidad `pieza` → `piece`; campos `unidad` → `unit` y `masa_por_unidad_kg` → `mass_per_unit_kg`.
**Versión del ADR**: 2026-12-06
**Ensamblado**: Content, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: operaciones de capa y campos de contenido en inglés.
- Prohibido: alias en español.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-RC036a-1: `LayerComposer` nombra las operaciones `add`, `replace`, `patch` en sus errores. — `LayerComposerTests`, `ContentLoaderLayerTests`, `LayerValidationTests`
- [ ] CA-RC036a-2: la unidad `piece` se lee y `pieza` falla con error en inglés que lista las unidades. — `ResourceDefinitionTests`
- [ ] CA-RC036a-3: `ResourceDefinition` lee `unit` y `mass_per_unit_kg`. — `ResourceDefinitionTests`
- [ ] CA-RC036a-4: los comentarios de `ContentLayer` citan las operaciones nuevas.

## Notas de implementación
- `ContentLayer.cs` solo cambia comentarios (por eso M-5 se parte en dos: 7 archivos > 6).

## Archivos
- src/Content/LayerComposer.cs
- src/Content/ContentLayer.cs (comentarios)
- src/Simulation/Resources/ResourceUnit.cs
- src/Simulation/Resources/ResourceDefinition.cs
- tests/Simulation.Tests/Datos/ (LayerComposerTests, ContentLoaderLayerTests, LayerValidationTests) y Recursos/ResourceDefinitionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Decisiones propias
(se rellenan al implementar)

## Desviaciones
- M-5 del ADR partida en 036a y 036b: con `ContentLayer.cs` (comentarios), `StableHash.cs` y `WorldSeed.cs` eran 7 archivos.
- Soak: no aplica si no cambia el comportamiento de `Simulation` (solo cambian nombres de campos y valores leídos de datos).

## Dependencias
- Depende de: 035
- Desbloquea: 036b

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
