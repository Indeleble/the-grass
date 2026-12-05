# Historia 002: Esquema del catálogo y validaciones cruzadas

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/recursos-y-materiales-002-esquema-y-validacion-del-catalogo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), reglas 1, 2, 4, 5; Parámetros
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-03, CA-03b, CA-04
**Requisitos**: TR-recur-004
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: JSONC validado con JSON Schema en `TheGrass.Content`, más validaciones cruzadas; mods de datos añaden con el mismo esquema.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content (`TheGrass.Content`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esquema, IDs ASCII en minúsculas, unidad en el nombre del campo.
- Prohibido: JsonSchema.Net en `Simulation`; lógica en datos.
- Límite: —

## Criterios de aceptación
- [ ] CA-03: GIVEN datos que citan `roble_tablon`, inexistente THEN se rechaza nombrando el dato y el ID.
- [ ] CA-03b: etiqueta o atributo no declarados, `tierra` con sustrato que no está en el catálogo de prueba y un mod con unidad «fanega» se rechazan nombrando el campo; un mod que añade un recurso con una etiqueta nueva declarada se acepta.
- [ ] CA-04: un mod que define `madera` ya definida se rechaza por ID duplicado.
- [ ] CA-REC002-4: un valor de atributo fuera de los declarados o de su rango se rechaza.
- [ ] Determinismo: errores en orden estable.
- [ ] Rendimiento: dentro del presupuesto de carga de datos.

## Notas de implementación
- De la revisión de la 001 (2026-12-05):
  - La definición no tiene el nombre visible (regla 1): añadirlo aquí; después cambia el tipo y el hash de contenido.
  - Los atributos no se validan al construirse (mínimo mayor que máximo, no finitos, lista discreta vacía o repetida, IDs repetidos): el esquema y los validadores deben rechazarlo.
  - Hay dos vías de conversión de cantidades (`ResourceUnits.ToMinimumUnits` y `QuantityConverter`): elegir una antes de convertir.
  - `ResourceDefinition` es un `record` con `ImmutableArray`: `==` da «distinto» entre definiciones iguales creadas por separado.
  - El esquema usa los nombres de campo `unidad` y `masa_por_unidad_kg`.
- El catálogo de sustratos es de generación: aquí con datos de prueba. La validación de especies (CA-24b) es de vegetación.
- (confirmado por el usuario, 2026-12-05: esquema en data/schemas/ según las convenciones de la épica de registro; si su historia 005 fija otra ruta, manda esa)

## Fuera de alcance
- Historia 004: deterioro. Historia 003: datos del MVP.

## Archivos
- data/schemas/recurso.schema.json
- src/Content/ResourceCatalogBinding.cs
- src/Content/ResourceCrossValidator.cs
- tests/Simulation.Tests/Recursos/ResourceCatalogValidationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida datos de prueba contra el esquema, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-001-definicion-tipada-del-catalogo.md; production/stories/registro-de-contenido/historia-010-referencias-y-validaciones-cruzadas.md; production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md
- Condición previa (permiso del usuario): carpetas nuevas bajo `data/`.
- Desbloquea: historias 003 y 004

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
