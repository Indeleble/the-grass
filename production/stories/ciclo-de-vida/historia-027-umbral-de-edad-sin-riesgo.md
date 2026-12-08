# Historia 027: Umbral de edad sin riesgo

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-ciclo-027
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 10, F2, F3, caso 13, requisito 17, «Parámetros» (validación)
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-95, CA-96, CA-97, CA-98, CA-07, CA-01, CA-59 (parte del umbral)
**Origen**: `production/informes/cambios-de-diseno/propuesta-2026-12-08-muerte-solo-causas-explicitas.md` (N1)
**Requisitos**: TR-datos-001, TR-ciclo-001
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0004 — Números exactos (estado: aprobado)
**Resumen del ADR**: el parámetro vive en `data/` con esquema, se valida al cargar y se convierte a una estructura tipada; la comparación de la edad con el umbral es exacta (`Ratio`).
**Versión del ADR**: ADR-0007 2026-11-30 · ADR-0004 2026-11-30
**Ensamblado**: Simulation, Content
**APIs de Godot**: Ninguna (solo Simulation y Content)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `mortality_free_until_age_years` en `data/` con esquema; por debajo (`edad < umbral`) el riesgo anual es exactamente 0, incluido el riesgo extra; desde el umbral, F2 como hoy; un valor fuera de rango se rechaza sin recortar, nombrando el parámetro.
- Prohibido: el 30 escrito en el código; rampa o interpolación desde 0; quitar los puntos de la tabla que quedan por debajo del umbral; subir `schema_version`.
- Límite: sin coste añadido apreciable (una comparación por colono y día).

## Criterios de aceptación
- [x] CA-01 y CA-07: GIVEN los `data/` base WHEN se cargan THEN `mortality_free_until_age_years` vale 30; a los 0 y 3 años el riesgo anual es 0 y a los 30, 40, 100 y 120 es el de siempre (0,003; 0,006333; 1,000; 1,000). — `BaseData_Typed_ExposesTheMortalityFreeAge`, `BaseData_YearlyRisk_IsZeroBelowTheMortalityFreeAgeAndTheTableFromIt`
- [x] CA-95: GIVEN el umbral 30, Salud efectiva 1 y una carencia WHEN se calcula el riesgo a los 0, 14 y 29,99 años THEN vale exactamente 0; a los 30,0 vale 0,01341. — `YearlyRisk_BelowTheMortalityFreeAge_IsExactlyZero`, `YearlyRisk_AtTheMortalityFreeAge_IsTheWholeFormula`
- [x] CA-96: GIVEN un colono de 20 años y riesgo extra 100 WHEN corre el paso diario THEN no se emite `die`; uno de 30 años con el mismo riesgo extra muere ese día (`p` = 1). — `Run_WithAMortalityFreeAgeOf30_OnlyKillsFromThatAge`
- [x] CA-97: GIVEN el umbral 0 THEN a los 0 y 3 años el riesgo vale 0,030 y 0,007; con el umbral 20, a los 19,999 vale 0 y a los 20, 0,002375. — `YearlyRisk_WithAnotherMortalityFreeAge_CutsThereAndNowhereElse`
- [x] CA-98 y CA-59: GIVEN un umbral negativo o mayor que la edad del último punto de `mortality_by_age` WHEN se cargan los datos THEN se rechazan con un error que nombra el parámetro; 0 y la edad del último punto se aceptan. — `Load_NegativeMortalityFreeAge_IsRejectedByName`, `Load_MortalityFreeAgeAfterTheLastPoint_IsRejectedByNameNamingTheTable`, `Load_MortalityFreeAgeAtItsLimits_IsValid`

## Notas de implementación
- El corte va en `DeathRisk.YearlyRisk`, antes de leer la tabla; F3 no cambia.
- En `lifecycle.jsonc`, comentario junto a la tabla: los puntos por debajo del umbral (0, 1, 5 y 14 años) no actúan con el umbral 30 y se conservan para que un dato o un mod pueda bajarlo.
- El parámetro entra en `LifecycleDefinition.WriteCanonical`: cambia la huella del contenido; si hay un hash dorado que la incluya, se actualiza y se anota.
- `schema_version` no sube (decisión del usuario: no hay archivos publicados).
- Cambio de valor de balance: revisado por el systems-designer (`production/informes/cambios-de-diseno/revision-systems-designer-2026-12-08-muerte.md`); anotarlo en el informe.
- Los tests existentes que fuerzan una muerte con un colono de menos de 30 años se ajustan (edad de 30 o más, o umbral 0).

## Fuera de alcance
- Historia 028: el nombre de la causa. Historia 026: CA-100 y la cohorte estadística. `colonos/salud`: la retirada de `riesgo_extra_anual`.

## Archivos
- data/settlers/lifecycle/lifecycle.jsonc
- data/settlers/lifecycle/lifecycle.schema.json
- src/Simulation/Settlers/Lifecycle/LifecycleDefinition.cs
- src/Simulation/Settlers/Lifecycle/DeathRisk.cs
- src/Content/LifecycleBinding.cs
- tests/Simulation.Tests/Settlers/Lifecycle/DeathRiskTests.cs
- tests/Simulation.Tests/Settlers/Lifecycle/LifecycleDefinitionTests.cs
- tests/Simulation.Tests/Settlers/Lifecycle/DailyDeathRollTests.cs (construye la definición a mano)
- tests/Simulation.Tests/Settlers/Lifecycle/DieHandlerTests.cs (si construye la definición a mano)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DeathRiskTests|FullyQualifiedName~LifecycleDefinitionTests|FullyQualifiedName~DailyDeathRollTests"` → 101 pruebas, 16 fallan (con solo la firma `MortalityFreeUntilAgeYears`, sin comportamiento):
- `YearlyRisk_BelowTheMortalityFreeAge_IsExactlyZero` (CA-95, 4 casos): `Expected: 0/1 · Actual: 1341/10000` (edad 0).
- `YearlyRisk_WithAnotherMortalityFreeAge_…(20, 19.999)` (CA-97): `Expected: 0 · Actual: 0,0023749374999999999`.
- `Run_WithAMortalityFreeAgeOf30_OnlyKillsFromThatAge(20, 0)` (CA-96): muere con 20 años.
- `BaseData_Typed_ExposesTheMortalityFreeAge` (CA-01): `Expected: 30/1 · Actual: 0/1`; `BaseData_YearlyRisk_…` a los 0 y 3 años (CA-07): `Expected: 0 · Actual: 0,030`.
- `Load_MortalityFreeAge…` (CA-98, límites aceptados y «mayor que el último punto»), `…ChangesTheContentHash`: `[mortality_free_until_age_years] key not allowed`; `Load_WithoutTheMortalityFreeAge_…`: carga sin error.
- Pasan ya en rojo, como control: los negativos (los rechaza el esquema por clave desconocida), CA-97 con umbral 0 y a los 20 años, y las edades de 30 o más.
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln` → Simulation 3853 pasan, Presentation 598 pasan, 0 fallan (los de rendimiento, omitidos como siempre) · `dotnet build` sin avisos · `dotnet format TheGrass.sln --verify-no-changes` sin cambios.

## Desviaciones y decisiones
- Soak aplazado: no existe SimCli (decisión del usuario).
- `schema_version` no sube ni hay migración, aunque `lifecycle.schema.json` gana una clave obligatoria (decisión del usuario, 2026-12-08: no hay archivos publicados).
- Valor de balance nuevo (`mortality_free_until_age_years` = 30): revisado por el systems-designer (`revision-systems-designer-2026-12-08-muerte.md`, APPROVE WITH CHANGES; cifras a mano, las confirma el soak de la 026).
- La huella del contenido cambia (el parámetro entra en `WriteCanonical`); ningún hash dorado la incluía.
- CA-96 se prueba con la causa `risk`; `natural_causes` es de la 028.
- `DieHandlerTests.cs` no se ha tocado: no construye la definición.
- Decidido (2026-12-08): `MortalityFreeUntilAgeYears` es el último parámetro del record y es opcional (0 = sin umbral), para no tocar `CreateFounderTests`, `SettlerAgeTests` ni `SettlerTraitsRollerTests`, fuera de los reclamos. La carga de datos siempre lo exige.
- Decidido (2026-12-08): el esquema limita el valor a 0–150 (la definición `age_years` de las tablas) y la regla cruzada de `Content` lo limita a la edad del último punto de la tabla.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: DeathRisk.cs, LifecycleDefinition.cs, LifecycleBinding.cs, lifecycle.jsonc, lifecycle.schema.json
1. `LifecycleDefinition.MortalityFreeUntilAgeYears` es opcional (0): quien construya la definición a mano pierde el umbral sin error de compilación — Consecuencia: un test o un llamador futuro simularía muertes antes de los 30; hoy la única construcción de producción es `LifecycleBinding` — Propuesta: deuda (disparador: la próxima historia que toque `CreateFounderTests`, `SettlerAgeTests` o `SettlerTraitsRollerTests`: hacerlo obligatorio).
2. Tres dobles de `IHealthInputs` parecidos en los tests (`DeathRiskTests`, `DailyDeathRollTests`, `LifecycleDefinitionTests`) — Consecuencia: ninguna en el juego — Propuesta: descartar.

Corregido durante la revisión: el comentario de `MortalityStartsWithinTheTable` daba un motivo falso (commit aparte).

## Dependencias
- Depende de: 001, 003, 008, 010 (Hechas)
- Desbloquea: 026 (CA-100); 028 va detrás para no tocar a la vez `DailyDeathRollTests.cs`

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 («Cierra así», decisión del usuario) · **Criterios**: 5 de 5 (aplazados: ninguno) · **Veredicto**: COMPLETE WITH NOTES
**Desviaciones aceptadas por el usuario**:
- Sin soak: no existe SimCli. Las cifras de F8 las calculó a mano el systems-designer y las confirma el soak de la historia 026.
- El esquema gana una clave obligatoria sin migración ni subida de `schema_version`, aunque ADR-0007 las pediría: decisión del usuario de no subirla mientras no haya archivos publicados.
- CA-96 se prueba con la causa `risk`; `natural_causes` llega con la historia 028.

**Evidencias**: tras `git merge main` (ya al día), `dotnet build` sin avisos, `dotnet format --verify-no-changes` sin cambios y tres pasadas de `dotnet test TheGrass.sln` con 3853 tests de Simulation y 598 de Presentation en verde. Soak y capturas: ninguno.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (sugerencia 1 → TD-252; sugerencia 2 descartada) · **Captura revisada por**: N/A
**Desbloquea**: la historia 028.

## Decisiones fuera del diseño
- Campo `MortalityFreeUntilAgeYears` opcional en `LifecycleDefinition`, obligatorio en los datos (`LifecycleDefinition.cs`, `lifecycle.schema.json`) · se queda, 2026-12-08
- Límites del umbral: 0–150 en el esquema y hasta la edad del último punto de la tabla en `Content` (`LifecycleBinding.cs`) · se queda, 2026-12-08
