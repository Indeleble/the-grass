# Historia 002: Esquema del catálogo y validaciones cruzadas

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: sesion/r2-datos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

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
- [x] CA-03: GIVEN datos que citan `roble_tablon`, inexistente THEN se rechaza nombrando el dato y el ID. — `Load_DataCitingAResourceThatDoesNotExist…`
- [x] CA-03b: etiqueta o atributo no declarados, `tierra` con sustrato que no está en el catálogo de prueba y un mod con unidad «fanega» se rechazan nombrando el campo; un mod que añade un recurso con una etiqueta nueva declarada se acepta. — `Load_UndeclaredTagOrAttribute…`, `Load_EarthWithASubstrate…`, `LoadWithMods_ModWithAnUnknownUnit…`, `…NewDeclaredTag_IsAccepted`
- [x] CA-04: un mod que define `madera` ya definida se rechaza por ID duplicado. — `LoadWithMods_ModThatDefinesAResourceAlreadyDefined…`
- [x] CA-REC002-4: un valor de atributo fuera de los declarados o de su rango se rechaza. — `LoadedCatalogue_ValueOutsideTheDeclaredOnes…`, `Load_AttributeDeclaredWrongly…`
- [x] Determinismo: errores en orden estable. — `Load_SeveralFaults_ComeInTheSameOrderEveryTime`
- [x] Rendimiento: dentro del presupuesto de carga de datos. — `ContentLoaderPerformanceTests.BaseGame_*` con el catálogo; ver «Medida de carga».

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
**Fallo inicial** (lo rellena /dev-story): `dotnet test … --filter ResourceCatalogValidationTests` con las firmas del commit del test: `System.NotImplementedException` en `ResourceCatalogBinding.get_Tables()` (commit `b9190e5e`, 2026-12-11).
**Verde final** (lo rellena /dev-story): mismo filtro, 29 de 29; `--filter "FullyQualifiedName~Content|FullyQualifiedName~Resource"`, 1593 pasan, 0 fallan; `dotnet format --verify-no-changes` sin cambios (2026-12-11).

## Medida de carga (2026-12-11, sesión r3-vista)
Las medidas de `ContentLoaderPerformanceTests` cargan ahora, junto a las 1.000 entradas sintéticas, el catálogo real (`data/resources/` y sus sustratos) con su validación cruzada. Release, un proceso por método, `-explicit only` (el código sigue omitiéndolas), con otras sesiones trabajando en la máquina. Presupuesto: 2 s la base (CA-RC022-1) y 500 ms lo que añade un mod, en la primera carga (CA-RC022-2).

| Método | Primera carga | Mediana posterior | Presupuesto |
|---|---|---|---|
| `BaseGame_PlainSchema` | 357 ms | 180 ms | 2.000 ms |
| `BaseGame_BranchedSchema` | 347 ms | 218 ms | 2.000 ms |
| `Mod_PlainSchema` (lo que añade) | 329 ms | 211 ms | 500 ms |
| `Mod_BranchedSchema` (lo que añade) | 818 y 2.443 ms (falla) | 390 y 431 ms | 500 ms |

`Mod_BranchedSchema` **también falla sin el catálogo** en las mismas condiciones (versión anterior del test: 689 y 554 ms), así que no lo causa el catálogo, que va en las dos cargas que se restan. El 2026-12-06 daba 313-336 ms. Con esta máquina cargada no se puede distinguir ruido de regresión: repetir en la máquina sola. No se midieron los métodos de varios mods (TD-120).

## Archivos cambiados
`data/resources/resources.schema.json`, `src/Content/ResourceCatalogBinding.cs`, `src/Content/ResourceCrossValidator.cs`, `src/Content/ValidationPipeline.cs`, `src/Simulation/Resources/ResourceCatalogueEntries.cs` y `tests/Simulation.Tests/Resources/ResourceCatalogValidationTests.cs`.

## Desviaciones y decisiones propias
- Rutas en inglés (ADR-0026) y esquema junto a su archivo (`data/resources/`), no en `data/schemas/`.
- [PREGUNTA: aplicada la recomendada] Un solo archivo `resources.jsonc` con tres tablas: `resource_tags`, `resource_attributes` y `resources`.
- [PREGUNTA: aplicada la recomendada] El nombre visible no está en el dato: sale del ID en los archivos de idioma (`resources.<id>.name`, ADR-0027). No cambia el tipo ni el hash.
- [PREGUNTA: aplicada la recomendada] Los atributos se declaran en `resource_attributes` (clase y de dónde salen los valores) y cada recurso da sus valores o su rango.
- [PREGUNTA: aplicada la recomendada] Los sustratos de la tierra se escriben en el dato y se comprueba que cada uno sea un suelo del catálogo (la regla 4 pide no repetirlos).
- Cantidades: se convierten con `QuantityConverter`; `ResourceUnits.ToMinimumUnits` queda para las razones en partida.
- `ValidationPipeline`: los errores de referencia repetidos se quitan, porque tres tablas leen el mismo archivo.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los de arriba
1. Un mod que añade un sustrato de suelo no amplía por sí solo los valores de `substrate` de `earth` (regla 4) — Consecuencia: la tierra excavada de ese sustrato no tendría variante — Propuesta: deuda (disparador: primer mod o contenido que añada un sustrato de suelo).
2. Los IDs de recurso y las etiquetas que cita `settlers/needs` no llevan `x-ref` a este catálogo — Consecuencia: un ID mal escrito en necesidades no se rechaza al arrancar — Propuesta: deuda (disparador: cablear el consumo de necesidades con recursos).

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-001-definicion-tipada-del-catalogo.md; production/stories/registro-de-contenido/historia-010-referencias-y-validaciones-cruzadas.md; production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md
- Condición previa (permiso del usuario): carpetas nuevas bajo `data/`.
- Desbloquea: historias 003 y 004

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Intento de cierre (2026-12-11): NOT ASSESSED
- El criterio de rendimiento («dentro del presupuesto de carga de datos») no está medido: `ContentLoaderPerformanceTests` no incluye el catálogo. Lo resuelve medir la carga con el catálogo (o que el usuario acepte cerrar sin la medida).
- Lo demás está en regla: CA-03, 03b, 04, REC002-4 y determinismo con test; test `b9190e5e` antes que feat `82f2c936`; build sin warnings y formato limpio; autorrevisión APPROVED WITH SUGGESTIONS (deuda TD-406 y TD-407); soak aplazado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
