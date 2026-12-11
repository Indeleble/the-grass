# Historia 003: Recursos del MVP en `data/`

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r2-datos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), regla 12 y Parámetros
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-08d, CA-10
**Requisitos**: TR-recur-004
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: el contenido y sus parámetros viven en `data/` con esquema validado e IDs estables.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: IDs ASCII; un ID nunca se renombra ni se reutiliza.
- Prohibido: valores en el código.
- Límite: —

## Criterios de aceptación
- [x] CA-10: existen `tierra`, `piedra`, `madera`, `lena` y `residuos_vegetales` en m³ con sus etiquetas y atributos; ninguno tiene deterioro. — `BaseData_Resource_HasItsUnitMassAndTags`, `BaseData_Earth_Declares…` (el esquema no admite deterioro)
- [x] CA-08d: `ceniza` tiene `enmienda`; `tierra` declara `mo_pct` y `ph` con el rango de `mundo/suelo`; un valor fuera se rechaza. — `BaseData_Earth_Declares…`, `BaseData_EarthWithAPhOutsideItsRange…`
- [x] CA-REC003-3: existen `comida` (kg, masa 1, `alimento`), `ceniza` (masa 600 kg/m³ provisional), `serrin` y `compost` según la tabla de la regla 12. — `BaseData_Resource_HasItsUnitMassAndTags`
- [x] Determinismo: hash de `data/` estable. — `BaseData_Catalogue_HashesTheSameEveryTime`
- [x] Rendimiento: sin impacto.

## Notas de implementación
- Masas y rangos, tal como están en Parámetros de la especificación; lo que no esté se marca `[PREGUNTA]`, no se inventa.
- Los sustratos salen del catálogo de generación; si no existe aún en `data/`, se para y se consulta.

## Fuera de alcance
- Nombres traducidos y aspecto.

## Archivos
- data/recursos/recursos_base.jsonc
- tests/Simulation.Tests/Recursos/MvpResourcesDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test … --filter MvpResourcesDataTests`: 13 fallan con «resources/resources.jsonc [$] the file is missing» (commit `2dc6dd6b`, 2026-12-11).
**Verde final** (lo rellena /dev-story): `--filter "…MvpResourcesDataTests|…DataFolderTests"`: 19 pasan, 0 fallan; `dotnet format --verify-no-changes` sin cambios (2026-12-11).

## Desviaciones y decisiones propias
- Rutas en inglés (ADR-0026): `data/resources/resources.jsonc`; el test se llama `MvpResourcesDataTests` en `tests/Simulation.Tests/Resources/`.
- [PREGUNTA: aplicada la recomendada] IDs: `earth`, `stone`, `wood`, `firewood`, `plant_residue`, `food`, `ash`, `sawdust`, `compost`. Etiquetas: `construction`, `fill`, `fuel`, `food_item` (la que ya cita necesidades), `amendment`, `compostable`.
- [PREGUNTA: aplicada la recomendada] `plant_residue` lleva `compostable` (regla 12); CA-10 de `pruebas.md` aún dice que no tiene etiquetas: hay que corregir `pruebas.md`.
- [PREGUNTA: aplicada la recomendada] Rangos de `organic_matter_pct` (0–12) y `ph` (3,5–10) escritos aquí hasta que suelo tenga sus datos.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `data/resources/resources.jsonc`
1. Los rangos de `organic_matter_pct` y `ph` quedarán duplicados cuando suelo tenga sus parámetros — Consecuencia: cambiar uno y no el otro deja rangos distintos — Propuesta: deuda (disparador: primera historia de datos de suelo).

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-002-esquema-y-validacion-del-catalogo.md
- Condición previa: sustratos de generación disponibles como datos
- Desbloquea: sistemas que usan recursos

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 4 de 4 (CA-10, CA-08d, CA-REC003-3 y determinismo); rendimiento sin impacto · **Desviaciones**: soak aplazado (no existe SimCli); CA-10 de `pruebas.md` dice que el residuo vegetal no tiene etiquetas y la regla 12 le pone `compostable` (pendiente de propagar); la historia 002, de la que depende, sigue sin cerrar · **Evidencias**: `MvpResourcesDataTests`, `DataFolderTests`; test `2dc6dd6b` antes que feat `13498a23`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-405

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
