# Historia 003: Ensamblado `TheGrass.Content` y lectura de JSONC

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/registro-de-contenido-003-ensamblado-content-y-jsonc
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (formato)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01; criterios de ADR-0007 (Decisión 1 y 2, nota del 2026-12-02)
**Requisitos**: TR-datos-001, TR-datos-002 (formato)
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: `data/` es JSONC leído solo por `TheGrass.Content`, el único ensamblado con JsonSchema.Net 7.4.0.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content (nuevo)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `Content` es el único que lee `data/`; referencia `Simulation`, `ModApi` y JsonSchema.Net.
- Prohibido: Godot, `Presentation`, `Game`, `WaterGpu`; TOML.
- Límite: ver historia 011.

## Criterios de aceptación
- [ ] CA-RC003-1: GIVEN JsonSchema.Net 7.4.0 WHEN se prepara la historia THEN quedan anotadas en «Evidencias» la versión, las transitivas, la licencia leída del paquete y la API que se usará; si la licencia no es MIT sin condiciones, se para y se consulta.
- [ ] CA-RC003-2: GIVEN un texto JSONC con comentarios y comas finales THEN se lee como árbol, y cada nodo conserva su número de línea.
- [ ] CA-RC003-3: GIVEN un texto con un error de sintaxis o una clave repetida en un objeto THEN hay un único error con el formato `archivo:línea [clave] motivo`.
- [ ] CA-RC003-4: GIVEN la solución THEN `Simulation` y `ModApi` no referencian `Content` ni JsonSchema.Net (test de arquitectura en verde).
- [ ] Rendimiento: sin impacto esperado — carga única al arrancar.

## Notas de implementación
- `JsonCommentHandling.Skip` y `AllowTrailingCommas` (BCL). Las líneas salen de `Utf8JsonReader`.
- Las reglas de calidad las hereda de `Directory.Build.props`.

## Fuera de alcance
- Historia 004: validación por esquema. Historia 013: carga dentro de Godot.

## Archivos
- src/Content/Content.csproj
- src/Content/JsoncReader.cs
- src/Content/ContentError.cs
- TheGrass.sln
- tests/Simulation.Tests/Simulation.Tests.csproj
- tests/Simulation.Tests/Datos/JsoncReaderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Verificación de JsonSchema.Net** (lo rellena /dev-story):
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-001-registro-por-id.md
- Condición previa (permiso del usuario, no concedido todavía): crear la carpeta y el proyecto nuevos `src/Content/` y añadir el paquete JsonSchema.Net 7.4.0.
- Desbloquea: historias 004, 006 y 007 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
