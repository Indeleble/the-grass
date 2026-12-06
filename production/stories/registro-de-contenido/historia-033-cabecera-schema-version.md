# Historia 033: Cabecera `schema_version` (ADR-0026 M-2)

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/migracion-ingles
> **Versión del manifiesto**: 2026-12-06
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), su archivo de datos lleva la cabecera
**Pruebas**: criterios de ADR-0026 (4) y ADR-0007
**Requisitos**: TR-idioma-001, TR-datos-004
**ADR**: ADR-0026 (estado: aprobado); ADR-0007 (estado: aprobado)
**Resumen del ADR**: R3: la cabecera `version_esquema` pasa a `schema_version`. [decisión del usuario, P4] Sin paso de migración: `schema_version` sigue en 1.
**Versión del ADR**: 2026-12-06
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un cambio de esquema exige migración, **salvo esta migración** (P4, anotada en esta historia).
- Prohibido: aceptar la clave vieja como alias.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-RC033-1: un archivo con `schema_version: 1` carga; `data/partida/tiempo/tiempo.jsonc` y su esquema usan la clave nueva. — `SchemaValidatorTests`, `SchemaMigrationTests`, `DataFolderTests`
- [ ] CA-RC033-2: un archivo con `version_esquema` falla con un error en inglés que nombra archivo, línea y la clave `schema_version`. — `SchemaValidatorTests`
- [ ] CA-RC033-3: los errores de versión posterior o sin migración citan `schema_version`. — `SchemaMigrationTests`, `MigratedFileErrorTests`
- [ ] CA-RC033-4: no hay paso de migración nuevo y `schema_version` sigue en 1 (anotado en el informe).

## Notas de implementación
- Los datos de pega de los tests con cabecera cambian en esta historia; las demás claves de pega, en M-6.

## Archivos
- src/Content/SchemaValidator.cs
- data/partida/tiempo/tiempo.jsonc
- data/partida/tiempo/tiempo.schema.json
- tests/Simulation.Tests/Datos/ (todos los datos de pega con cabecera) y Time/

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Decisiones propias
(se rellenan al implementar)

## Desviaciones
- Excepción P4 a «un cambio de esquema exige migración»: una copia de datos con la clave vieja no se migra, falla al cargar.
- Soak: no aplica si no cambia el comportamiento de `Simulation`.

## Dependencias
- Depende de: 032
- Desbloquea: 034

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
