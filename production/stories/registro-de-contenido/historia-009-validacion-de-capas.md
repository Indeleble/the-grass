# Historia 009: Validación de cada capa, capa «Con error» y hash compuesto

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-contenido-009
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), mod «Con error»
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b; criterios de ADR-0007 (Decisión 5 y 10, pregunta 1, «Determinismo y mods»)
**Requisitos**: TR-datos-006, TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: cada entrada de una capa se valida contra `$defs` antes de componer, con su archivo y línea; el resultado compuesto se revalida; datos base inválidos bloquean la partida y un mod inválido no se activa; el orden de carga entra en el hash.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: revalidar el resultado; errores con `archivo:línea [clave] motivo`.
- Prohibido: hash sobre el texto.
- Límite: 500 ms por mod (a confirmar).

## Criterios de aceptación
- [ ] CA-RC009-1: GIVEN una entrada de capa inválida THEN el error lleva el archivo y la línea de la capa, la capa queda «Con error» y no se aplica; las demás sí.
- [ ] CA-RC009-2: GIVEN entradas válidas cuyo resultado compuesto no cumple el esquema THEN el error nombra el origen, sin línea.
- [ ] CA-RC009-3: GIVEN datos base inválidos THEN no se entrega `ContentSet`.
- [ ] CA-RC009-4: GIVEN las mismas capas en dos órdenes que dan distinto resultado, o el mismo resultado THEN el orden de carga entra en el hash compuesto y los dos hashes difieren.
- [ ] Determinismo: mismo conjunto y orden, mismos errores y mismo hash.
- [ ] Rendimiento: ver historia 011.

## Notas de implementación
- Cómo se enseña «Con error» al jugador es de la interfaz.
- Deuda asignada (triaje 2026-12-04): TD-092 (test de que los cambios de una misma capa se aplican en orden) y TD-093 (casos de RFC 7396: `null` dentro de una lista de un parche; `null` en `anadir` o `sustituir`), en `tests/Simulation.Tests/Datos/LayerComposerTests.cs`. Si con ello pasa de 6 archivos, la deuda sale a otra historia.

## Fuera de alcance
- Carpeta de mods y orden efectivo (ADR-0021 D4 y D5: historia 014, vertical slice).

## Archivos
- src/Content/LayerComposer.cs
- src/Content/LayerValidator.cs
- src/Content/ErrorMessages.cs
- src/Simulation/Content/ContentSet.cs
- tests/Simulation.Tests/Datos/LayerValidationTests.cs
- tests/Simulation.Tests/Datos/LayerComposerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Datos.Layer"`, con `LayerValidator.TryBuild` y `ContentSet.Create(tables, loadOrder)` solo como firmas. Fallan los 29 casos de `LayerValidationTests`; líneas que lo muestran:
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Content.LayerValidator.TryBuild(...) in src\Content\LayerValidator.cs:line 34        (28)
   at TheGrass.Simulation.Content.ContentSet.Create(...) in src\Simulation\Content\ContentSet.cs:line 24   (1)
Con error! - Con error:    29, Superado:    29, Omitido:     0, Total:    58
```
Los 29 que pasan son `LayerComposerTests`, incluidos los 5 casos nuevos de TD-092 y TD-093: cubren comportamiento que ya existía (historia 008), así que no tienen fallo inicial.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-002-hash-del-contenido.md; production/stories/registro-de-contenido/historia-004-validacion-por-esquema.md; production/stories/registro-de-contenido/historia-008-capas-anadir-sustituir-parchear.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
