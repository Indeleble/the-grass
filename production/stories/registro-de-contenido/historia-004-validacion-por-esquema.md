# Historia 004: Validación por esquema con todos los errores en una pasada

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-contenido-004
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 17 (contenido en `data/`)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b (un valor inválido se rechaza con un mensaje que lo nombra); criterios de ADR-0007 (Decisión 6a, preguntas 3 y 4, «Criterios de validación»)
**Requisitos**: TR-datos-001, TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: un JSON Schema 2020-12 por archivo, con `$schema` y `version_esquema`; todos los errores de un archivo en una pasada, con mensajes en español y el texto técnico entre paréntesis.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: JSONC con un esquema por archivo; todos los errores de una pasada como `archivo:línea [clave] motivo`; esquemas escritos a mano.
- Prohibido: parar en el primer error; lógica en `data/`.
- Límite: ver historia 011.

## Criterios de aceptación
- [ ] CA-RC004-1: GIVEN un archivo de prueba con diez errores (tipo, rango, obligatorio ausente, clave desconocida, valor fuera de un conjunto cerrado, entre otros) WHEN se valida THEN salen los diez, cada uno con archivo, línea, clave con ID y motivo.
- [ ] CA-RC004-2: GIVEN errores `required`, `type`, `enum`, `minimum` y `additionalProperties` THEN el motivo está en español y conserva el texto técnico entre paréntesis.
- [ ] CA-RC004-3: GIVEN un archivo sin `$schema` o sin `version_esquema` entero THEN es un error.
- [ ] CA-RC004-4: GIVEN un archivo válido THEN no hay errores.
- [ ] Determinismo: los errores salen en orden de línea y clave.
- [ ] Rendimiento: ver historia 011.

## Notas de implementación
- Los diez casos se escriben de nuevo desde SP-5 (el prototipo no se copia).
- Los textos de error son texto de herramienta, no valores de diseño.

## Fuera de alcance
- Referencias entre tablas y validaciones cruzadas (historia 010).

## Archivos
- src/Content/SchemaValidator.cs
- src/Content/ErrorMessages.cs
- tests/Simulation.Tests/Datos/SchemaValidatorTests.cs
- tests/Simulation.Tests/Datos/SchemaFixtures.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SchemaValidatorTests|FullyQualifiedName~JsoncReaderTests"`, solo con las firmas):
```
...SchemaValidatorTests.Validate_FileWithTenErrors_ReportsAllOfThemWithFileLineKeyAndReason [FAIL]
...SchemaValidatorTests.Validate_ValidFile_HasNoErrors [FAIL]
...SchemaValidatorTests.Validate_HeaderMissingOrWrong_IsAnError(...) [FAIL]
...SchemaValidatorTests.Validate_Errors_ComeOrderedByLineAndThenKey [FAIL]
  System.NotImplementedException (SchemaValidator.Validate)
...JsoncReaderTests.TryRead_SyntaxError_GivesOneErrorWithFileLineAndKey(...) [FAIL]
  DoesNotContain "LineNumber": el motivo aún lo lleva
Con error! - Con error:    36, Superado:    27, Omitido:     0, Total:    63
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-003-ensamblado-content-y-jsonc.md
- Desbloquea: historias 005, 009, 010 y 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
