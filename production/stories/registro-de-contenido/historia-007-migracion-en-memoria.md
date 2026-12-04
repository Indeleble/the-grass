# Historia 007: Migración de esquema en memoria

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/registro-de-contenido-007-migracion-en-memoria
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), compatibilidad con datos
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01; criterios de ADR-0007 (Decisión 4, «Criterios de validación»: v1→v2)
**Requisitos**: TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: pasos de `version_esquema` n a n+1 sobre el árbol, antes de validar; los archivos no se reescriben.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: migrar en memoria.
- Prohibido: reescribir archivos.
- Límite: ver historia 011.

## Criterios de aceptación
- [ ] CA-RC007-1: GIVEN un archivo de prueba v1 y su equivalente v2 THEN, tras migrar, los dos dan el mismo árbol y el mismo hash del modelo.
- [ ] CA-RC007-2: GIVEN pasos 1→2 y 2→3 THEN se aplican en orden; el archivo en disco no cambia.
- [ ] CA-RC007-3: GIVEN una versión sin paso de migración o mayor que la conocida THEN error con archivo, versión leída y versión esperada.
- [ ] Determinismo: mismo árbol de entrada, mismo árbol de salida.
- [ ] Rendimiento: ver historia 011.

## Notas de implementación
- Árbol `JsonNode`; el paso lo registra el dueño del esquema.
- De la revisión de la 004 (TD-027): `JsoncDocument.LineOf` (`src/Content/JsoncReader.cs`) lanza `KeyNotFoundException` con los nodos que la migración añada o mueva; hay que tenerlo en cuenta antes de validar el árbol migrado.

## Fuera de alcance
- Migración de guardados (ADR-0012).

## Archivos
- src/Content/SchemaMigrations.cs
- tests/Simulation.Tests/Datos/SchemaMigrationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-002-hash-del-contenido.md; production/stories/registro-de-contenido/historia-003-ensamblado-content-y-jsonc.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
