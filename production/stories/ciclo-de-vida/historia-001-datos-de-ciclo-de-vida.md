# Historia 001: Datos de ciclo de vida (tablas y parámetros)

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/dev-ciclo-datos
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), «Parámetros (van a data/)», F1 a F7
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-01 (la parte que no son los nombres)
**Requisitos**: TR-datos-001, TR-idioma-001
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0026 — Identificadores en inglés (estado: aprobado)
**Resumen del ADR**: el contenido y sus parámetros viven en `data/` con esquema validado e IDs estables; las claves son inglés británico con unidad al final.
**Versión del ADR**: ADR-0007 2026-11-30 · ADR-0026 2026-12-05
**Ensamblado**: Simulation (datos en `data/`)
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: claves y valores en inglés con el glosario (`female_probability`, `orientation_weights`, `female_fertility_by_age`, `male_fertility_by_age`; los términos que falten se añaden al glosario en esta historia); `schema_version` 1; unidad al final del nombre.
- Prohibido: valores de balance en el código; nombres en español; el nombre de la tabla cambia el hash de datos, así que se fija ahora.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [x] (`BaseData_Stages_*`, `BaseData_MortalityByAge_*`, `BaseData_*Fertility*`, `BaseData_SexAndOrientation_*`, `BaseData_FunerarySpecies_*`) CA-01 (tablas): GIVEN `data/settlers/lifecycle/` WHEN se carga THEN hay cinco etapas (infancia, adolescencia, adultez, madurez, vejez) con `capacidad_laboral` 0; 0,7; 1; 1; 1 (con las claves en inglés); `riesgo_por_edad` y `fertilidad_por_edad` con los puntos de F2 y F5; `prob_mujer` 0,5; `pesos_orientacion` 90 / 5 / 5; `fertilidad_hombre_por_edad` 16 → 0; 18 → 1; 50 → 1; 65 → 0; y al menos una especie funeraria.
- [x] (`BaseData_Parameter_HasItsProposedValue`) Todos los parámetros de la tabla «Valores» de la especificación existen con su valor propuesto y su rango en el esquema (edades, tasas, factores de salud y carencia, parejas, concepción, gestación, posparto, `v_min_funeraria`); solo los de este sistema.
- [x] (`Load_*OutOfItsRange*`, `Load_Fertility*`, `Load_Negative*`) Un valor fuera del rango del esquema se rechaza al validar contra él (una prueba por un parámetro de cada tipo: real, lista de pares, pesos).
- [x] (`Load_TwiceTheSameData_GivesTheSameContentHash`) Determinismo: el hash de `data/` es estable entre dos cargas.
- [x] Rendimiento: sin impacto esperado — solo datos.

## Notas de implementación
- Los rangos seguros salen de la tabla «Valores» y de «Parámetros» de la especificación; lo que no esté se marca `[PREGUNTA]`.
- El inicio de la madurez y de la vejez **no** se declara aquí: son `edad_inicio_declive_anios` y `edad_declive_fuerte_anios` de atributos (único dueño del número; CA-06).
- `especies_funerarias` es una lista de IDs de especie de vegetación, «por confirmar»; si vegetación aún no tiene el catálogo en `data/`, se escribe chopo y taray como IDs de texto y se anota la dependencia en la 018.
- Las listas de nombres no van aquí: las escribe la 002.
Todo valor nuevo va a `data/` (`data/settlers/lifecycle/lifecycle.jsonc` → claves del glosario).

## Fuera de alcance
- Historia 002: las tres listas de nombres.
- Historia 003: el tipado en C# y las validaciones cruzadas (p. ej. `edad_pareja_min_anios` ≥ `edad_fin_adolescencia_anios`).

## Archivos
- data/settlers/lifecycle/lifecycle.jsonc
- data/settlers/lifecycle/lifecycle.schema.json
- docs/20-arquitectura/glosario-de-identificadores.md (términos nuevos que falten)
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleDataTests.cs
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleDataBindings.cs, tests/Simulation.Tests/Content/DataFolderTests.cs, tests/Simulation.Tests/Time/WorldTimeDataTests.cs (registro del binding)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~LifecycleDataTests"`: los tests de `LifecycleDataTests` fallan, los de datos porque `data/settlers/lifecycle/lifecycle.jsonc` no existe y los de carga con `System.NotImplementedException : The method or operation is not implemented.` (el binding mínimo solo tiene la firma).
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln`: 2652 pasan, 0 fallan; `dotnet build` 0 warnings; `dotnet format --verify-no-changes` OK. Los 21 tests de `LifecycleDataTests` pasan. `WorldTimeDataTests.Binding_Names_AreTheEnglishOnes` y `DataFolderTests` registran `LifecycleDataBindings.Lifecycle` (reclamo de la principal). `TimeMarkTests` no carga `data/` y no necesitó cambios.

## Desviaciones y decisiones propias
- Binding mínimo en `tests/Simulation.Tests/Settlers/Lifecycle/LifecycleDataBindings.cs` y no en `src/`: `ParameterBinding` vive en `src/Content` (no reclamado) y `Simulation` no puede referenciar `Content`. La 003 decide dónde va el binding definitivo. [PREGUNTA: aplicada la recomendada — binding de prueba]
- Las edades de fin de infancia y adolescencia son `childhood_end_age_years` y `adolescence_end_age_years`; las etapas solo llevan `id` y `work_capacity` (la especificación listaba además `edad_inicio_anios` por etapa: dos dueños para el mismo número). [PREGUNTA: aplicada la recomendada]
- Glosario (lo escribe la principal), términos que faltan: etapas `stages` (`childhood`, `adolescence`, `adulthood`, `maturity`, `old_age`), `work_capacity`, `mortality_by_age`, `rate_per_year`, `age_years`, `fertility`, `health_reference_points`, `health_risk_slope`, `health_factor_min/max`, `deprivation_risk_factor`, `pair_formation_rate_per_year`, `pair_min_age_years`, `pair_max_age_gap_years`, `widowhood_wait_years`, `conception_rate_per_year`, `gestation_natural_days`, `postpartum_wait_years`, `funerary_species`, `funerary_min_viability`, `poplar`, `tamarisk`.
- Los campos «por año» (`_years`, `_per_year`) no entran en la lista de sufijos de tiempo de `SchemaConventions` (`_s`, `_h`, `_day`, `_days`), así que no llevan `x-flow`; `gestation_natural_days` sí (`x-flow: false`).
- Se cierra encadenada con 002 y 003 sin integrar (permiso de la principal; comparten el binding). Edición de una línea en `WorldTimeDataTests` y `DataFolderTests` por reclamo de la principal.
- Soak: no hay SimCli y solo cambian datos; desviación permitida.

## Dependencias
- Depende de: `production/stories/registro-de-contenido/` (esquema y validación de `data/`, ADR-0007); permiso del usuario para la carpeta `data/settlers/lifecycle/`
- Desbloquea: 003, 006, 008, 012 a 016

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: solo datos y no existe SimCli; desviación permitida)
- [x] Si cambia lo visible (N/A): captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS).

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: data/settlers/lifecycle/lifecycle.jsonc, lifecycle.schema.json, LifecycleDataTests.cs
1. `funerary_species` usa `poplar` y `tamarisk` como IDs de texto sin `x-ref`, porque vegetación aún no tiene catálogo en `data/` — Consecuencia: si vegetación nombra distinto las especies, el ciclo de vida plantará una especie que no existe sin que la carga lo detecte — Propuesta: deuda (disparador: historia 018 o catálogo de especies de vegetación)
2. Los glosarios de términos nuevos (lista en Desviaciones) no están en el glosario — Consecuencia: los nombres derivados no tienen respaldo canónico y otra sesión podría inventar sinónimos — Propuesta: arreglar ahora (la principal los añade al integrar)

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 5 de 5 · **Desviaciones**: binding mínimo en tests; soak N/A (sin SimCli) · **Evidencias**: 2652 tests en verde, build 0 warnings, format OK
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- Etapas solo con `id` y `work_capacity`; edades de fin de infancia/adolescencia en `childhood_end_age_years`/`adolescence_end_age_years` (lifecycle.jsonc) · se queda, 2026-12-06
