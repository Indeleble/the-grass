# Historia 008: Riesgo anual y probabilidad diaria de morir

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-ciclo-008
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 10 y 11, F2, F3, F8, caso 11
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-07, CA-08, CA-09, CA-10, CA-13
**Requisitos**: TR-ciclo-001, TR-ciclo-002
**ADR**: ADR-0004 — Números exactos (estado: aprobado)
**Resumen del ADR**: factores no enteros como `Ratio`, probabilidades de datos con `Chance` en enteros, comparaciones exactas con 1/365,25 días.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tabla de riesgo interpolada linealmente, constante tras el último punto; `p` = min(1, riesgo × `dias_naturales_del_dia` / 365,25); la comparación de la tirada es estrictamente menor (en 010).
- Prohibido: valores de la tabla, factores o referencias en el código; trascendentes.
- Límite: O(1) por colono y día.

## Criterios de aceptación
- [x] CA-07: GIVEN Salud efectiva 50 sin carencias WHEN se calcula el riesgo anual THEN a los 30 años vale 0,003; a los 40, 0,006333; a los 3, 0,007; a los 0, 0,030; a los 100 y a los 120, 1,000.
- [x] CA-08 y CA-09: GIVEN 65 años y Salud efectiva 31,5 THEN 0,08295 (± 1e-9); con una necesidad En carencia o Agotada, 0,24885; `factor_salud` vale 1, 0,5 y 1,49 para Salud 50, 100 y 1, y se acota a [`factor_salud_min`, `factor_salud_max`].
- [x] CA-10: GIVEN riesgo 0,003 WHEN un día completo THEN `p` = 0,00005 (± 1e-9); con el primer día parcial de las 06:00, 0,0000375; con riesgo 100, `p` = 1.
- [x] CA-13: GIVEN `riesgo_extra_anual` 0,5 WHEN a los 30 años THEN el riesgo es 0,503: el término se suma, no se multiplica; con 0 (MVP), 0,003.

## Notas de implementación
- Salud efectiva y `riesgo_extra_anual` y el estado de carencia al cierre del día entran por puertos de lectura mínimos con dobles (atributos, salud y necesidades no tienen épica todavía).
- La probabilidad se entrega como `Chance` en enteros; el cociente con `dias_naturales_del_dia` se hace con `Ratio` sin pérdida.
- F8 (esperanza de vida) no se calcula en el código: la mide el soak (026).

## Fuera de alcance
- Historia 010: sortear con la tirada y emitir `die`. Historia 026: la cohorte de CA-51.

## Archivos
- src/Simulation/Settlers/Lifecycle/DeathRisk.cs
- src/Simulation/Settlers/Lifecycle/AgeTable.cs
- src/Simulation/Settlers/Lifecycle/RatioMath.cs
- src/Simulation/Settlers/Lifecycle/IHealthInputs.cs
- tests/Simulation.Tests/Settlers/Lifecycle/DeathRiskTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~DeathRiskTests"` — 16 fallan, 0 pasan, todos con `System.NotImplementedException` en `DeathRisk..ctor` (DeathRisk.cs:10): `YearlyRisk_*` (tabla CA-07, CA-08/09, factor de salud, extra CA-13) y `DailyChance_*` (CA-10).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 2829 pasan, 0 fallan · `dotnet build` 0 warnings · `dotnet format --verify-no-changes` OK. El primer verde dio 2 fallos de `DailyChance_*` por un error del propio test (días naturales 6,0875 escritos como 24351/4000 en vez de 487/80); se corrigió el test en el commit de la implementación, no el comportamiento.

## Dependencias
- Depende de: 003, 006; `production/stories/numeros-exactos/`
- Desbloquea: 010, 014

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: aún no existe SimCli; desviación permitida.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Resultado: APPROVED WITH SUGGESTIONS (revisión lean de la misma sesión, 2026-12-06).
- **RatioMath duplica aritmética de `Ratio`.** Hay copias parecidas en `StepTiming` (Presentation) y el MCD en `SettlerAge`. Consecuencia: tres sitios que arreglar si cambia la reducción o el desbordamiento. Arreglo: operadores en `Ratio` (ModApi); toca la API pública y pide decisión del usuario. Disparador: la tercera historia que necesite aritmética de `Ratio`.
- **`1461/4` días por año repetido** en `DeathRisk` y `SettlerAge` (privadas). Consecuencia: si una cambia, la edad y la probabilidad diaria se desacoplan. Arreglo: una constante compartida cuando se toque `SettlerAge`.
- **`DailyChance` devuelve `Ratio`, no `Chance`.** `Chance` no existe como tipo: es `KeyedRandom.Chance(key, numerador, denominador)`. La historia 010 pasará numerador y denominador del `Ratio`; sin pérdida.
- **Sin validación en el uso** de tabla vacía o edades repetidas: confía en el cargador (lo valida `LifecycleDefinition`). Consecuencia: una definición hecha a mano puede lanzar `IndexOutOfRange` o dividir por cero. Aceptado.
- **TD-126** (los 100 años y la tasa 1 que cierran la tabla) no se toca: esta historia lee la tabla, no la valida. Sigue abierta con su disparador.

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 4 de 4 · **Desviaciones**: soak NOT ASSESSED (sin SimCli, permitido); sin fusionar en `main` (lo hace la principal) · **Evidencias**: `DeathRiskTests` (16 casos), 2829 tests en verde, build 0 warnings, format OK
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- Puerto `IHealthInputs` con tres lecturas por `SettlerId` (`EffectiveHealth`, `ExtraYearlyRisk`, `IsInDeprivation`) (IHealthInputs.cs) · se queda, 2026-12-06 `[PREGUNTA: aplicada la recomendada]`
- `DailyChance` y `YearlyRisk` devuelven `Ratio` exacto, no redondeado (DeathRisk.cs) · se queda `[PREGUNTA: aplicada la recomendada]`
- `RatioMath` interno nuevo, un archivo más que los previstos (4 de 6 fuera de tests) · se queda
- Constantes `100` (por ciento) y `1461/4` en código como constantes universales, con comentario.
