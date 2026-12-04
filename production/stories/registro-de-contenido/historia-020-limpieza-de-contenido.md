# Historia 020: Limpieza de `TheGrass.Content`

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/registro-de-contenido-020-limpieza-de-contenido
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: la batería existente de `tests/Simulation.Tests/Datos/`
**Requisitos**: TR-datos-001
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: lectura, validación y convenciones de `data/` en `TheGrass.Content`.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: refactor sin cambios de comportamiento.
- Prohibido: mezclarlo con cambios funcionales.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] TD-041, TD-076: escapado de punteros JSON, nombres de cabecera, nombrado de elementos por ID y clave raíz tienen un solo sitio.
- [ ] TD-075: `JsoncDocument.Rewrite` por debajo de 30 líneas y `JsoncReader.cs` dividido.
- [ ] La batería pasa sin cambiar ningún test de comportamiento.

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04. Se hace al cerrar la épica (historias del MVP).

## Fuera de alcance
- Cambios de mensajes o de reglas.

## Archivos
- src/Content/SchemaTree.cs
- src/Content/ParameterOwnership.cs
- src/Content/SchemaConventions.cs
- src/Content/SchemaValidator.cs
- src/Content/JsoncReader.cs
- src/Content/JsoncDocument.cs (si se separa)

## Casos de prueba
N/A — refactor

## Evidencias
**Tipo**: Lógica · **Exigido**: toda la batería en verde antes y después.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 011 y 019 de esta épica
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
