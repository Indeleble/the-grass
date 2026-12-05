# Historia 022: Rendimiento de la carga y errores de archivos migrados

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/registro-de-contenido-022-rendimiento-de-la-carga
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007 («Criterios de validación», M9)
**Requisitos**: TR-datos-001, TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: presupuesto de arranque de 2 s para el juego base y 500 ms por mod; migración en memoria.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: medir y anotar; errores con `archivo:línea [clave] motivo`.
- Prohibido: meter las medidas en la batería normal.
- Límite: 2 s para cargar y validar el juego base y 500 ms por mod (a confirmar).

## Criterios de aceptación
- [ ] CA-RC022-1 (antes CA-RC011-4): GIVEN 1.000 entradas sintéticas WHEN se mide en la máquina de referencia THEN la carga queda por debajo de 2 s (medida anotada; fuera de la batería normal).
- [ ] CA-RC022-2 (antes CA-RC011-5): GIVEN ese juego base y la capa de un mod sintético con 1.000 cambios WHEN se mide THEN el mod añade menos de 500 ms a la carga (medida anotada; fuera de la batería normal). `[PREGUNTA: aplicada la recomendada: 1.000 cambios y medir lo que añade el mod sobre la carga sin él]`
- [ ] CA-RC022-3 (TD-073): el error de un archivo migrado indica que se migró desde la versión N.

## Notas de implementación
- De la 024 (2026-12-05): cada rama de un esquema se evalúa por cada valor y su coste no está medido; incluir en la medida un esquema con ramas.
- El usuario permite (2026-12-05) que la historia pase de 6 archivos si hace falta.
- Cada capa recompone las aceptadas y revalida enteras las tablas que toca: el coste puede superar los 500 ms por mod (revisión de la 009). Si no se cumple, anotar la medida y consultar antes de optimizar.

## Fuera de alcance
- Optimizar la composición de capas sin consultar.

## Archivos
- src/Content/SchemaMigrations.cs
- src/Content/JsoncReader.cs
- src/Content/ErrorMessages.cs
- tests/Simulation.Tests/Datos/SchemaMigrationTests.cs
- tests/Simulation.Tests/Datos/ContentLoaderPerformanceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 011 y 021 de esta épica (production/stories/registro-de-contenido/)
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
