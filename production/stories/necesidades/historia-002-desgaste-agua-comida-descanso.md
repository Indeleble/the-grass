# Historia 002: Desgaste de agua, comida y descanso (F1)

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/necesidades-002-desgaste-agua-comida-descanso
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-09

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), regla 3 y F1
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-02, CA-03, CA-04, CA-05 y CA-14
**Requisitos**: TR-nec-001, TR-nec-002
**ADR**: ADR-0004 — Números exactos (estado: aprobado); ADR-0002 — Bucle, fases, orden y hash (estado: aprobado)
**Resumen del ADR**: cantidades y niveles pequeños con sumas durante cientos de años en enteros y `Ratio`, sin deriva; el coste por paso es O(N colonos).
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: aritmética exacta en el tipo del ADR-0004; el desgaste se calcula por paso con `dt_h` de `partida/tiempo`.
- Prohibido: `double` en el estado; puntos de desgaste hardcodeados.
- Límite: O(N) por paso.

## Criterios de aceptación
- [x] CA-02: GIVEN un adulto con agua 100 WHEN pasan 24 h sin servirse THEN el agua vale 4 (± 1e-6); con comida 100, 52. (`Worn_AnAdultForADayWithoutServing_LosesTheDailyWear`)
- [x] CA-03: GIVEN un adulto con agua 100 WHEN pasa un paso de 60 s THEN baja 0,066667, y 60 pasos bajan 4: no depende de partir la hora. (`Worn_OneStepOfSixtySeconds_…`, `Worn_SixtyStepsOfSixtySeconds_…`)
- [x] CA-04: GIVEN un niño de 13,0 años y un adulto de 14,0 años con comida 100 WHEN pasan 24 h THEN 76 y 52; con 13,999 años la comida baja 0,016667 en un paso de 60 s y con 14,0, 0,033333 (corregido el 2026-12-09 junto con `pruebas.md`: F1 da la mitad de lo que decía antes). (`Worn_FoodForADay_…`, `Worn_OneStepAroundTheEndOfChildhood_…`)
- [x] CA-05 y CA-14 (cerrados por la historia 003: calor de 32,8): GIVEN un niño con plaza (descanso 100, calor 100, `Tmin_hogar` 3 °C) y un adulto despiertos 16 h THEN el descanso vale 36 en los dos y el calor 32,8 en el niño: el factor del niño solo toca agua y comida. **Parcial:** descanso 36 en los dos y calor sin desgaste fijo cubiertos aquí (`Worn_RestForSixteenHoursAwake_…`, `Worn_WarmthWithoutFixedWear_…`); el calor de 32,8 depende de F4 (historia 003).
- [x] Determinismo: misma entrada, mismo nivel en cualquier orden de colonos. (`Worn_TwoSettlersOfDifferentAge_DoNotDependOnTheOrderOfTheCalls`)
- [x] Rendimiento: O(N) por paso, sin asignaciones por colono. Por construcción (`Ratio` por valor, O(1) por colono); sin test de asignaciones.

## Notas de implementación
- La edad del colono se lee de ciclo de vida (puerto de lectura con doble); el factor del niño y la edad de fin de infancia son datos (`edad_fin_infancia_anios`, de ciclo de vida: se lee, no se duplica).
- El descanso baja solo despierto y sube durmiendo (historia 006).
Todo valor nuevo va a `data/` (`needs.jsonc` → `*_pts_por_h`).

## Fuera de alcance
- Historia 003: el calor. Historia 006: lo que sube un servicio.

## Archivos
- src/Simulation/Settlers/Needs/NeedsWear.cs
- src/Simulation/Settlers/Needs/ISettlerAgeSource.cs
- tests/Simulation.Tests/Settlers/Needs/NeedsWearTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Needs/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): commit `298f873e` (`NeedsWearTests`, 14 tests, esqueleto de `NeedsWear` que lanza `NotImplementedException`): los 14 fallan por esa razón. Antes, commit `2fa55b50`: `BaseData_ChildConsumption_HalvesWaterAndFoodOnly` falla con el factor en 0 en vez de 0,5.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` 4.068 + 605 en verde; `dotnet format --verify-no-changes` limpio. Commit `804fd7b5`.

## Informe de implementación
- **Estado**: Implementada (sin cerrar; sin soak: no existe SimCli, desviación anotada). Autorrevisión `/revisar-codigo` hecha en línea: sin hallazgos bloqueantes; un paréntesis de claridad aplicado en commit aparte.
- **Datos** (`needs.jsonc` y su esquema, versión de esquema 1 sin migración: campos nuevos): `child_consumption_factor` (0,5) y `scales_with_age` por necesidad (agua y comida). `edad_fin_infancia_anios` no se copia: se lee de ciclo de vida (`childhood_end_age_years`) mediante `LifeStageResolver`. Hash de contenido de necesidades cambia.
- **Código**: `NeedsWear.Worn(needId, level, settler, asleep)` con `Ratio` exacto, `dt_h` inyectado, O(1) por colono y sin asignaciones; `ISettlerAgeSource` es el puerto de la edad. Se tocaron además `NeedsDefinition.cs` y `NeedsDefinitionValidator.cs` (este último reclamado por la sesión durante la historia; 4 archivos de código en total).
- **TD-278** (`default(Ratio)` vale 0/1): ya vale 0/1 por diseño de `Ratio`; aun así `NeedsWear` usa un cero explícito `new(0, 1)` y los tests no dependen de él. No se arregla nada más.
- **CA-05 / CA-14, calor**: el calor de 32,8 (F4) es de la historia 003; aquí solo se prueba que el factor del niño no toca el descanso y que el calor sin desgaste fijo no cambia. Descanso: 36 tras 16 h despierto, igual en niño y adulto; dormido no baja.
- **CA-04, cifras de un paso (resuelto el 2026-12-09):** `pruebas.md` decía 0,033333 (niño) y 0,066667 (adulto), el doble de lo que da F1. El usuario corrigió `pruebas.md` en main (0,016667 y 0,033333 por paso de 60 s); los tests ya usaban los valores de F1 (exactos: 1/60 y 1/30) y el criterio de esta historia se ha igualado.

## Dependencias
- Depende de: 001
- Desbloquea: 004, 006, 008

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. **Aplazado:** no existe SimCli (desviación aceptada por el usuario).
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. N/A: no cambia nada visible.
- [x] /revisar-codigo aprobado. Autorrevisión de la misma sesión que implementó, sin contexto limpio.

## Notas de cierre
**Cerrada**: 2026-12-09 · **Criterios**: 6 de 6 (CA-05 y CA-14: el calor de 32,8 se cerró en la historia 003) · **Desviaciones**: soak aplazado (sin SimCli); `ISettlerAgeSource` sin implementación real todavía; 4 archivos de código (el validador de datos se reclamó durante la historia) · **Evidencias**: `dotnet test TheGrass.sln` 4.068 + 605 en verde, `dotnet format --verify-no-changes` limpio, fallo inicial en `2fa55b50` y `298f873e`
**Revisión**: /revisar-codigo APPROVED (autorrevisión de la misma sesión que implementó, sin contexto limpio) · **Captura revisada por**: N/A
Pendiente anotado: la implementación real de `ISettlerAgeSource` sobre el estado de ciclo de vida la hará la historia que cablee el paso diario, junto a TD-232 (ampliada en la deuda). TD-278 resuelta: `NeedsWear` usa un cero explícito `new(0, 1)` y nada depende de `default(Ratio)`.
## Decisiones fuera del diseño
- Las cifras de un paso de CA-04 siguen a F1 (1/60 y 1/30), no a la versión antigua de `pruebas.md` · se queda, 2026-12-09 (el usuario corrigió `pruebas.md`)
