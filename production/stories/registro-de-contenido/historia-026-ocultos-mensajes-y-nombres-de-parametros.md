# Historia 026: Archivos ocultos y mensajes de error del cargador

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/registro-de-contenido-026-ocultos-y-mensajes
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007
**Requisitos**: TR-datos-001, TR-datos-006
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: todo `data/` se valida al arrancar, con errores que nombran archivo y motivo.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo fallo es un `ContentError` con su archivo y un motivo claro.
- Prohibido: ignorar en silencio un archivo no oculto.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-RC026-1 (decisión 3, 2026-12-05): un `.jsonc` sin cargador sigue siendo error, salvo que él o alguna de sus carpetas esté oculto o empiece por punto.
- [ ] CA-RC026-2 (decisión 7): un mod cuyos datos superan la profundidad de lectura queda «Con error» con un motivo en español que dice que están anidados demasiado y el máximo.
- [ ] CA-RC026-3 (TD-121): un mod que intenta cambiar un archivo de parámetros, o un `x-ref` que lo nombra, recibe un motivo que dice que es un archivo de parámetros y no una tabla.

## Fuera de alcance
- Que los mods cambien parámetros (pregunta abierta, historia 014).

## Archivos
- src/Content/ContentLoader.cs
- src/Content/ErrorMessages.cs
- src/Content/LayerValidator.cs
- src/Content/ReferenceValidator.cs
- src/Content/ModdedContent.cs
- src/Content/LayerTableSchema.cs
- tests/Simulation.Tests/Datos/

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-023-parametros-sueltos-y-fallos-del-cargador.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
