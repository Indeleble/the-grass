# Historia 017: Qué malla dibuja cada especie

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: bloqueada — falta decidir la carpeta del catálogo (`render-de-instancias.md`, RI10) y de dónde salen las mallas
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/vegetacion-017-catalogo-de-aspectos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales»; regla 11
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41 (parte)
**Requisitos**: TR-veg-007
**ADR**: [ADR-0018](../../../docs/40-decisiones/adr-0018-render-de-instancias.md) — render de instancias (estado: aprobado); [ADR-0007](../../../docs/40-decisiones/adr-0007-datos-y-convenciones.md) — registro de contenido (estado: aprobado)
**Resumen del ADR**: 0018: bloques de 128 m, un `MultiMesh` por aspecto y nivel; `Presentation` hace las listas y `Game` solo las sube; 0007: un esquema por tabla, validación al arrancar y estructuras tipadas.
**Versión del ADR**: 0018 = 2026-12-06, 0007 = 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la vista solo lee lo publicado.
- Prohibido: decidir nada de la simulación o usar azar propio.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Cada especie del catálogo tiene un aspecto con sus mallas por etapa, su material, sus variantes y sus distancias.
- [ ] Un aspecto ausente o un recurso que no carga da un diagnóstico y una malla de reserva visible; la partida no falla.
- [ ] Es dato de presentación: no entra en el hash de contenido.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- data/<carpeta por decidir>/aspects.jsonc (nuevo)
- data/<carpeta por decidir>/aspects.schema.json (nuevo)
- src/Content/AspectBinding.cs (nuevo)
- src/Content/PresentationData.cs
- Test: tests/Simulation.Tests/Content/AspectCatalogueTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Decisión del usuario (épica, preguntas 6 y 7).
- Desbloquea: 018, 019.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
