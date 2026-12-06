# Historia 034: Marcas de esquema `x-class`, `x-flow`, `x-owner`, `x-cites`, sufijo `_world` y unidades (ADR-0026 M-3)

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/migracion-ingles
> **Versión del manifiesto**: 2026-12-06
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), su esquema lleva las marcas
**Pruebas**: criterios de ADR-0026 (4) y ADR-0007 (unidades)
**Requisitos**: TR-idioma-001, TR-datos-004
**ADR**: ADR-0026 (estado: aprobado); ADR-0007 (estado: aprobado)
**Resumen del ADR**: R3: `x-clase`→`x-class`, `x-flujo`→`x-flow`, `x-duena`→`x-owner`, `x-cita`→`x-cites`, valor `mundo`→`world`, sufijo `_mundo`→`_world`, símbolos `ud`→`unit` y `grado`→`deg`.
**Versión del ADR**: 2026-12-06
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: marcas, valores cerrados y símbolos de unidad en inglés; sin migración (P4).
- Prohibido: aceptar las marcas viejas como alias.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-RC034-1: las cuatro marcas y el valor `world` se leen con su nombre inglés y las viejas fallan con un error en inglés que nombra archivo, línea y clave. — `SchemaConventionsTests`, `ParameterOwnershipTests`
- [ ] CA-RC034-2: el sufijo `_world` y la heurística de `_per_`/tiempo funcionan como antes con las claves nuevas. — `SchemaConventionsTests`, `TimeMarkTests`
- [ ] CA-RC034-3: los símbolos `unit` y `deg` se convierten; `ud` y `grado` se rechazan. — `QuantityConverterTests`
- [ ] CA-RC034-4: los textos de error nombran las marcas nuevas. — `ContentLoaderMessagesTests`
- [ ] CA-RC034-5: `tiempo.schema.json` usa las marcas nuevas y `data/` sigue validando. — `DataFolderTests`

## Notas de implementación
- `paso_mundo_s` conserva su nombre hasta M-4; con el sufijo `_world` solo cambia la comprobación de nombres con «mundo» en medio.

## Archivos
- src/Content/SchemaConventions.cs
- src/Content/ParameterOwnership.cs
- src/Content/SchemaTree.cs (comentario)
- src/Content/QuantityConverter.cs
- src/Content/ErrorMessages.cs
- data/partida/tiempo/tiempo.schema.json
- tests/Simulation.Tests/Datos/ (SchemaConventionsTests, ParameterOwnershipTests, QuantityConverterTests, SchemaFixtures, TimeMarkTests…)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Decisiones propias
(se rellenan al implementar)

## Desviaciones
- Excepción P4: sin paso de migración; el esquema viejo no se migra.
- Soak: no aplica si no cambia el comportamiento de `Simulation`.

## Dependencias
- Depende de: 033
- Desbloquea: 035

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
