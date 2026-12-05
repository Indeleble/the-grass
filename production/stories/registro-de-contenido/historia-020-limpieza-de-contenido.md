# Historia 020: Limpieza de `TheGrass.Content`

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-contenido-deuda
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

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
- [x] TD-041, TD-076: escapado de punteros JSON, nombres de cabecera, nombrado de elementos por ID y clave raíz tienen un solo sitio (`JsonPointerText`, `SchemaValidator.SchemaReference`/`SchemaVersion`, `EntryListValidator.Id`/`IdOf`, `FileReport.RootKey`; comprobado por búsqueda de los literales en `src/Content`).
- [x] TD-075: `JsoncDocument.Rewrite` por debajo de 30 líneas y `JsoncReader.cs` dividido (`JsoncDocument.cs`).
- [x] La batería pasa sin cambiar ningún test de comportamiento (`tests/` sin cambios).

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04. Se hace al cerrar la épica (historias del MVP).

## Fuera de alcance
- Cambios de mensajes o de reglas.

## Archivos
- src/Content/JsonPointerText.cs (nuevo)
- src/Content/JsoncDocument.cs (nuevo)
- src/Content/JsoncReader.cs
- src/Content/SchemaTree.cs
- src/Content/SchemaValidator.cs
- src/Content/ErrorMessages.cs
- src/Content/FileReport.cs
- src/Content/EntryListValidator.cs
- src/Content/ReferenceValidator.cs
- src/Content/LayerComposer.cs
- src/Content/LayerValidator.cs
- src/Content/ParameterOwnership.cs
- src/Content/TableBinding.cs

13 archivos: pasar de 6 tiene permiso retroactivo del usuario (2026-12-05); al encargarse el desarrollo no lo había dado (error de la sesión principal). `SchemaConventions.cs`, previsto, no necesitó cambios.

## Casos de prueba
N/A — refactor

## Evidencias
**Tipo**: Lógica · **Exigido**: toda la batería en verde antes y después.
**Fallo inicial** (lo rellena /dev-story): no aplica (refactor, sin fase roja). Línea base antes de tocar nada: `dotnet test TheGrass.sln` — 2058 + 55 pasan, 0 fallan.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 2058 + 55 pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios. Soak: no aplica (Content).

## Desviaciones y decisiones
- Se adelanta antes de cerrar la épica por decisión del usuario (2026-12-05, centrarse en la deuda); la 011 y la 019 están hechas.
- `/story-readiness` no consta ejecutado.
- Más de 6 archivos: permiso retroactivo del usuario (2026-12-05); al encargarse el desarrollo no lo había dado (error de la sesión principal).
- Archivo nuevo `JsonPointerText.cs` para escapar, desescapar y encadenar punteros; sustituye a `SchemaTree.Child`.
- Cabecera, ID y clave raíz se quedan en el tipo que ya los declaraba (`SchemaValidator`, `EntryListValidator`, `FileReport`), sin un tipo nuevo de constantes.

## Dependencias
- Depende de: historias 011 y 019 de esta épica
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin fase roja.)
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No aplica.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 3 de 3 (aplazados: ninguno) · **Desviaciones**: 13 archivos (permiso retroactivo del usuario, 2026-12-05); sin `/story-readiness` (aceptado) · **Evidencias**: build 0 advertencias, `dotnet test TheGrass.sln` 2143 + 55 en verde (rama completa, con 024 y 025), formato sin cambios, búsqueda de literales en `src/Content`, `tests/` sin cambios en los commits de la 020; soak no aplica
**Revisión**: /revisar-codigo APPROVED (sesión de desarrollo); sugerencias descartadas por el usuario · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · Fusión en `main`: todavía no (usuario)

## Decisiones fuera del diseño
- `JsonPointerText.cs` para los punteros; cabecera, ID y clave raíz en el tipo que ya los declaraba · se queda, 2026-12-05
