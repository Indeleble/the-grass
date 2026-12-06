# Historia 006: Edad, etapas y capacidad laboral

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-ciclo-004
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 4 a 7, F1, casos límite 14 y 17
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-03, CA-04, CA-05, CA-06, CA-49, CA-60
**Requisitos**: TR-ciclo-002
**ADR**: ADR-0004 — Números exactos (estado: aprobado)
**Resumen del ADR**: cantidades y factores exactos (`long`, `Ratio`), sin deriva, intermedios en 128 bits; `double` solo donde el ADR lo permite.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la edad no se guarda: función del contador que ve quien lee (fases 1 y 2, el del inicio del paso; 3 a 6, el del final); la de un Fallecido es la edad al morir; aritmética `checked`.
- Prohibido: guardar la edad o la etapa; repetir `edad_inicio_declive_anios` y `edad_declive_fuerte_anios` de atributos; `float`.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [x] CA-03 (`YearsAt_AFullYearLater_AddsOneYear`, `YearsAt_HalfAYearLater_AddsHalfAYear`, `YearsAt_OneStepOf60Seconds_AddsTheExpectedFractionAndIsContinuous`): GIVEN un fundador de 30 años WHEN el contador avanza 365,25 días naturales THEN su edad es 31,0 (± 1e-9); a 182,625 días, 30,5; en un paso de 60 s, la edad aumenta 1,1574e-5 años (6,0875 / 1.440 / 365,25 = 1,15741e-5; ± 1e-9; corregido el 2026-12-06 por aprobación del usuario: la cifra 1,157e-5 estaba a 4e-9) y es continua entre pasos.
- [x] CA-04 (`YearsAt_TheCountersOfTwoPhasesOfTheSameStep_DifferByExactlyOneStep`): GIVEN la edad leída con el contador de dos fases del mismo paso WHEN el paso cierra el día THEN la de la fase 2 es la del inicio y la de la fase 3 la del final, con la diferencia de `paso_mundo_s` / 86.400 × `factor_calendario` / 365,25.
- [x] CA-05 y CA-06 (`StageAt_TheEdgesOfEveryStage_BelongToTheRightStageAndCapacity`, `StageAt_ChangedDeclineLimits_MoveTheStartOfMaturityAndOldAge`): GIVEN edades 13,999; 14,0; 16,999; 17,0; 45,999; 46,0; 55,999 y 56,0 WHEN se pregunta la etapa THEN son infancia, adolescencia, adolescencia, adultez, adultez, madurez, madurez y vejez y `capacidad_laboral` 0; 0,7; 0,7; 1; 1; 1; 1; 1; con los límites de atributos cambiados a 40 y 50, 40,0 y 50,0 son madurez y vejez.
- [x] CA-60 y CA-49 (`StageAt_ChildhoodEndOf12_IsTheOnlyOwnerOfThatNumber`, `WorkCapacityAt_AnAdolescent_Is0Point7`; «no cumple `edad_pareja_min_anios`» lo aplica la historia 013, que es quien lee ese parámetro): GIVEN `edad_fin_infancia_anios` 12 WHEN se pregunta la etapa de 12,0 THEN es adolescencia (único dueño del número para necesidades); un adolescente de 14 a 16 trabaja con capacidad 0,7 y no cumple `edad_pareja_min_anios`.
- [x] Tipo de valor (`YearsAt_ABirthAfterTheCounter_Throws`, `YearsAt_BornAtTheCounter_IsZero`): la edad no negativa; un colono con `contador_nacimiento` posterior al contador (error de entrada) lanza `ArgumentOutOfRangeException`.

## Notas de implementación
- El tipo de la edad es el de ADR-0004 (fracción de día natural con `Ratio`/`long`); `double` solo para publicar el valor.
- Los dos límites de atributos entran por un puerto de lectura mínimo (`edad_inicio_declive_anios`, `edad_declive_fuerte_anios`), con doble en el test, hasta que exista la épica de atributos.
- Necesidades dejará de tener `edad_adulta_anios` y leerá la etapa (propuesta de propagación, sin tocar aquí).

## Fuera de alcance
- Historia 023: publicar la edad en años enteros y la etapa. Atributos: el declive de las capacidades.

## Archivos
- src/Simulation/Settlers/Lifecycle/SettlerAge.cs
- src/Simulation/Settlers/Lifecycle/LifeStageResolver.cs
- src/Simulation/Settlers/Lifecycle/IDeclineAges.cs
- tests/Simulation.Tests/Settlers/Lifecycle/SettlerAgeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SettlerAgeTests"` — los 23 casos de `SettlerAgeTests` fallan con `System.NotImplementedException : The method or operation is not implemented.` en `SettlerAge.YearsAt` y en el constructor de `LifeStageResolver` (firmas sin comportamiento).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation.Tests 2796 pasan, 0 fallan (23 nuevos); Presentation.Tests 55 pasan · `dotnet build` 0 warnings · `dotnet format --verify-no-changes` OK. Al pasar a verde falló un test por una expectativa mal redondeada (1,157e-5 en vez de 1,1574e-5, 4e-9 de diferencia contra tolerancia 1e-9): se corrigió el test en el commit feat, la implementación no cambió.
**Soak**: NOT ASSESSED — no existe SimCli (desviación permitida hasta que exista).

## Dependencias
- Depende de: 003, 004; `production/stories/numeros-exactos/`; `production/stories/bucle-y-hash/historia-002-reloj-y-calendario.md`
- Desbloquea: 007, 008, 013, 014

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: sin SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado (con sugerencias).

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SettlerAge.cs, LifeStageResolver.cs, IDeclineAges.cs, SettlerAgeTests.cs
1. `SettlerAge.YearsAt` lleva su propio máximo común divisor en 128 bits porque `Ratio` no tiene operaciones aritméticas — Consecuencia: la misma aritmética se repetirá en otros sistemas (`StepTiming` ya tiene la suya) y habrá varias versiones con distinto manejo de desbordamiento — Propuesta: deuda (disparador: tercera copia de aritmética de `Ratio`, o una historia de operaciones de `Ratio` en ADR-0004)
2. `LifeStageResolver.WorkCapacityAt` busca la etapa en la lista con `First` en cada llamada — Consecuencia: coste lineal sobre cinco elementos por colono y consulta; irrelevante hoy, visible si 023 publica la edad de cientos de colonos por paso — Propuesta: deuda (disparador: historia 023 o medición del soak 026)
3. `LifeStageResolver` da por buenas la definición y los límites de `IDeclineAges` (que estén ordenados y las cinco etapas presentes): con una definición hecha a mano y desordenada, `First` lanza `InvalidOperationException` — Consecuencia: ninguna con datos del cargador (lo valida 003); el puerto de atributos aún no existe — Propuesta: deuda (disparador: la épica de atributos, que implementará `IDeclineAges`)
4. «No cumple `edad_pareja_min_anios`» (CA-49) no tiene test aquí — Consecuencia: si 013 olvida la edad mínima, un adolescente podría emparejarse y nada en esta historia lo detecta — Propuesta: deuda (disparador: historia 013)

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 5 de 5 (CA-49 parcial: la edad mínima de pareja es de 013) · **Desviaciones**: soak NOT ASSESSED (sin SimCli); no fusionada (sesión en paralelo) · **Evidencias**: 23 tests de `SettlerAgeTests`, suite completa en verde
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- La edad se devuelve como `Ratio` exacto en años (no `double`); `double` queda para publicar (`SettlerAge.cs`) · se queda, 2026-12-06
- 365,25 días/año como constante universal (1461/4) con comentario, igual que `Calendar` (`SettlerAge.cs`) · se queda, 2026-12-06
- Contrato de `IDeclineAges`: `DeclineStartAgeYears` y `StrongDeclineAgeYears` (nombres propios, a confirmar con la épica de atributos) (`IDeclineAges.cs`) · se queda, 2026-12-06
- Etapas por intervalos semiabiertos `[inicio, fin)`; capacidad laboral leída de `Stages` de la definición (`LifeStageResolver.cs`) · se queda, 2026-12-06
