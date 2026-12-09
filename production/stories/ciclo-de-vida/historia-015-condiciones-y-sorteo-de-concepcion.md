# Historia 015: Condiciones y sorteo de concepción

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-ciclo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-09

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 15 (condiciones 1 a 4), casos 18, 19, 27 y 31
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-26, CA-27, CA-28, CA-29, CA-30, CA-87, CA-91, CA-94
**Requisitos**: TR-ciclo-001, TR-ciclo-005
**ADR**: ADR-0005 (estado: aprobado); ADR-0002 (estado: aprobado)
**Resumen del ADR**: tirada por clave (semilla, gestante, día, `conception`); recorrido por id del menor de la pareja.
**Versión del ADR**: ADR-0005 2026-11-30 · ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo parejas de mujer y hombre, Vivos y sin gestación; concibe **la mujer** con propósito `conception`; condiciones: plazo de posparto, ninguna necesidad En carencia o Agotada, hogar con plaza libre (vivienda o campamento con `camp_slots`), ninguno sorteado para morir ese día; sin reserva de plaza.
- Prohibido: elegir quién gesta en una pareja de dos; aviso de embarazo o de «no concibe».
- Límite: O(parejas) por paso diario.

## Criterios de aceptación
- [x] CA-26 y CA-27: GIVEN una pareja de mujer y hombre con `p_concepcion` = 0,0075 y la tirada 0,0074 THEN concibe y queda Gestando; con 0,0075 exacto, no; con una necesidad En carencia al cierre, no concibe aunque la tirada sea 0; con todas Cubiertas o Urgentes, sí.
- [x] CA-28: GIVEN un hogar de vivienda sin plaza libre THEN no concibe aunque la tirada sea 0; con una plaza libre, sí; con el hogar en el campamento, sí si quedan plazas libres y no si está lleno.
- [x] CA-30: GIVEN una gestante cuyo parto se emitió con el contador c_P THEN con c_P + 176,5375 no concibe y con c_P + 182,625 (igualdad) sí puede.
- [x] CA-29, CA-87, CA-91 y CA-94: GIVEN parejas de dos mujeres o dos hombres, una mujer bisexual con una mujer durante 10 años, una colonia de solo hombres 30 años, o una pareja con alguien sorteado para morir ese día THEN no hay gestación y no se avisa; la colonia solo masculina no se declara extinta hasta que muere el último.

## Notas de implementación
- Estado de necesidades y plazas libres por puertos de lectura mínimos con dobles (necesidades e inicio y fin sin épica); CA-81 (el hijo, sin reserva) se prueba en la 017.
- Al concebir se guarda la fecha de parto (contador + `gestation_days`); la edad del hombre y de la mujer la da la 006.

## Fuera de alcance
- Historia 016: gestación y parto. Necesidades: prioridad del hijo para la plaza.

## Archivos
- src/Simulation/Settlers/Lifecycle/ConceptionRoll.cs
- src/Simulation/Settlers/Lifecycle/ConceptionConditions.cs
- src/Simulation/Settlers/Lifecycle/IHomeCapacity.cs
- src/Simulation/Settlers/Lifecycle/PregnancyTable.cs (adelantado de la 016, mínimo)
- tests/Simulation.Tests/Settlers/Lifecycle/ConceptionRollTests.cs
- production/informes/deuda-tecnica.md (TD-130)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ConceptionRollTests` — `Con error: 31, Superado: 3, Total: 34`. Los 31 fallan por `System.NotImplementedException` en las firmas de `ConceptionStep.Run`, `ConceptionRoll.Conceives` y `PregnancyTable`. Los 3 que pasan son la frontera 0,0074 / 0,0075 de CA-26, que usa la comparación `PartnerRoll.IsBelow` ya existente (013).
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln` — Simulation 3934 pasan, Presentation 598, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK. Soak aplazado: no existe SimCli.
Cobertura: CA-26 `IsBelow_WithTheChanceOfCa26…`, `Run_UsesTheRollOfTheMother…`, `Run_WhenTheyConceive…`; CA-27 `Run_WithTheMotherInDeprivation…`, `Run_WithOnlyTheFather…`; CA-28 `Run_ConceivesOnlyWithAFreePlaceAtHome`; CA-30 `Run_AfterABirth…`; CA-29 `Run_WithACoupleWithNoChance…`; CA-87 `Run_ForTenYearsWithTwoWomen…`; CA-91 `Run_ForThirtyYearsWithOnlyMen…`; CA-94 `Run_WithOneOfThemDrawnToDie…`.

## Decisiones propias y desviaciones
- Decidido (2026-12-09), puerto de necesidades: no se crea un puerto nuevo: la condición 2 usa `IHealthInputs.IsInDeprivation`, que ya significa «alguna necesidad En carencia o Agotada al cierre del día».
- Decidido (2026-12-09), puerto de hogares: `IHomeCapacity.FreePlacesAtHome(colono)` devuelve plazas libres; distinguir vivienda de campamento (y restar de `camp_slots`) es de quien lo implemente.
- Decidido por el usuario (2026-12-09): el propósito de azar es `lifecycle.conception`; el registro lo exige así (`<sistema>.<propósito>`, ADR-0005) y el manifiesto ya está corregido en main. Anotado en TD-130.
- Archivos: 4 de código (máximo 6); `PregnancyTable.cs` está adelantado desde la 016.
- Desviaciones aceptadas: soak aplazado (no existe SimCli); implementada dentro de una cadena de cierres; la revisión de código la hizo la misma sesión que implementó, sin contexto limpio.
- `PregnancyTable.cs` se crea aquí (recomendación de la 014): una gestación por madre (padre y contador de fin) y el contador de su último parto. Tiene su propio identificador de hash, `settlers.lifecycle.pregnancies`.
- La parte diaria es `ConceptionStep`, en `ConceptionRoll.cs`, como `PartnerFormation`. No recibe sumidero de comandos: no puede avisar de nada.
- CA-26: no se inyecta la tirada en el paso diario; la frontera se prueba sobre la comparación en enteros y, aparte, que el paso usa la tirada (gestante, día).
- Dependencias 010, 013 y 014 implementadas en la rama sin cerrar; versión del manifiesto puesta a 2026-12-08b. Sin `/story-readiness` previo.

## Para la historia 016
- Llamar a `PregnancyTable.RecordBirth(madre, day.Counter)` al emitir `give_birth`: cierra la gestación y empieza el posparto.
- El padre es `Pregnancy.Father`, no la pareja actual.
- Falta en `PregnancyTable`: recorrer las gestaciones y borrar una sin parto (gestante muerta o sorteada para morir; hoy la fila se queda).
- La tabla va ordenada por id de la madre, pero la regla 16 asigna ids a los hijos «en el orden de las parejas»: emitir por el menor id entre madre y padre.
- Recomendado: en el paso diario, muertes → parejas → concepción → partos, para que quien pare no conciba ese mismo cierre ni con un posparto 0 de un mod.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `ConceptionRoll.cs`, `ConceptionConditions.cs`, `IHomeCapacity.cs`, `PregnancyTable.cs`, `ConceptionRollTests.cs`
Comprobaciones: build sin warnings, format y tests en verde · ADR-0005 y ADR-0002: COMPLIANT · arquitectura: CLEAN · TDD: OK · Godot: N/A. Revisada por la misma sesión que implementó (sin subagentes).
1. Nadie llama todavía a `ConceptionStep.Run` — Consecuencia: en el juego no hay gestaciones hasta que el paso diario lo llame tras muertes y parejas, con los mismos `completedSteps` y la lista de sorteados — Propuesta: deuda junto a TD-232 (disparador: historia bucle-y-hash 009).
2. Ningún arranque mete `PregnancyTable` en el `StateHasher`, y el guardado tiene que llevar sus dos tablas (gestaciones y últimos partos) — Consecuencia: sin los últimos partos, al cargar se perdería el posparto y la partida divergiría — Propuesta: deuda (disparador: historia ciclo-de-vida 024).
3. `PartnerRoll.IsBelow` es ya una comparación común y la usa también la concepción — Consecuencia: quien la busque no la encuentra por el nombre — Propuesta: deuda, moverla con `YearlyRate` (sugerencia 1 de la 014; disparador: la próxima historia que toque `PartnerFormation.cs` o `DeathRisk.cs`).
4. `ConceptionStep` tiene 6 parámetros de constructor (umbral orientativo: 4) — Consecuencia: ninguna; son sus colaboradores y no hay un grupo natural — Propuesta: descartar.
5. `ConceptionStep` y `ConceptionChance` miran cada uno quién es la mujer — Consecuencia: ninguna; la fórmula admite las fichas en cualquier orden — Propuesta: descartar.

## Dependencias
- Depende de: 010, 013, 014
- Desbloquea: 016

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado. (APPROVED WITH SUGGESTIONS.)

## Notas de cierre
**Cerrada**: 2026-12-09 · **Criterios**: 4 de 4 · **Desviaciones**: soak aplazado (sin SimCli); implementada dentro de una cadena; `PregnancyTable.cs` adelantado de la 016; 4 archivos de código · **Evidencias**: `dotnet test TheGrass.sln` (2026-12-09): Simulation 4011, Presentation 605, 0 fallos; build sin warnings; format sin cambios; test (`3acc8d11`) antes que implementación (`daf981f9`).
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, autorrevisión de la misma sesión sin contexto limpio · **Captura revisada por**: N/A
Deuda: sugerencias 1 a 3 → TD-269, TD-270 y TD-271; las 4 y 5 se descartan (6 parámetros del constructor de `ConceptionStep`; dos clases miran quién es la mujer); TD-130 ampliada con `lifecycle.conception`.
## Decisiones fuera del diseño
- `IHealthInputs.IsInDeprivation` para las necesidades; `IHomeCapacity` devuelve plazas libres (`ConceptionConditions.cs`, `IHomeCapacity.cs`) · se queda, 2026-12-09
- Propósito `lifecycle.conception` (`ConceptionRoll.PurposeId`) · se queda, 2026-12-09
- `PregnancyTable` adelantada con identificador de hash `settlers.lifecycle.pregnancies` · se queda, 2026-12-09
