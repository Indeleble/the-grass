# Historia 013: Formación de parejas y viudedad

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-ciclo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 13 y 14, F4, estados «Pareja»
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-19, CA-20, CA-23, CA-24, CA-50 (pareja), CA-80 (parte de pareja)
**Requisitos**: TR-ciclo-001, TR-ciclo-005
**ADR**: ADR-0005 (estado: aprobado); ADR-0002 (estado: aprobado)
**Resumen del ADR**: tirada por clave (semilla, colono, día, `pareja` y `pareja_elige`); el paso diario recorre por id y no depende del orden de entrada.
**Versión del ADR**: ADR-0005 2026-11-30 · ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: propósitos `lifecycle.partner` y `lifecycle.partner_pick`; tras las muertes del día; los sorteados para morir no sortean ni son candidatos; cada colono sortea en orden de id y un emparejado ese día ya no sortea ni es candidato; no más de una pareja por colono; sin separación.
- Prohibido: afinidad o preferencia entre candidatos; avisos de pareja.
- Límite: coste por sorteo que sale, no por colono; medido en 026.

## Criterios de aceptación
- [x] CA-19 y CA-20: GIVEN dos adultos sin pareja, compatibles, con `p_pareja` = 0,01 y la tirada 0,0099 del primero WHEN corre el paso diario THEN eligen pareja entre los candidatos y quedan emparejados; con 0,01 exacto, no; `p_pareja` vale 0,01 con `partner_formation_rate_per_year` 0,6 (± 1e-9) y 0,0075 el primer día parcial de las 06:00 (CA-50). — `IsBelow_…`, `DailyChance_…`, `Run_WithTwoCompatibleSettlers…`, `Run_UsesTheRollOfTheDayThatCloses`
- [x] CA-23: GIVEN tres colonos sin pareja, compatibles, con tiradas que los eligen a todos WHEN corre el paso diario THEN las parejas se forman por id (el menor elige primero) y el resultado es el mismo con la lista invertida. — `Run_WithThreeWhoAllRoll…`, `Run_WithACrowd…`, `Run_WithTheListOfTheDrawnReversed…`
- [x] CA-24: GIVEN una pareja en la que muere uno WHEN se aplica la muerte con el contador c THEN el superviviente no sortea hasta c + 365,25 días naturales: en c + 359,1625 sigue en luto y en c + 365,25 (igualdad) sortea. — `Run_AfterTheDeathOfThePartner…`
- [x] CA-80 (parte): GIVEN colonos sorteados para morir el mismo día THEN no sortean pareja ni son candidatos. — `Run_WithASettlerDrawnToDie…`

## Notas de implementación
- La elección entre candidatos usa la lista de la 012 y una tirada por clave `lifecycle.partner_pick` sobre ella (todos pesan igual).
- No hay aviso ni evento visible: se ve en el mundo y en la lista.

## Fuera de alcance
- Historia 012: candidatos y compatibilidad. Historias 014 y 015: concepción.

## Archivos
- src/Simulation/Settlers/Lifecycle/PartnerFormation.cs
- src/Simulation/Settlers/Lifecycle/WidowhoodRule.cs
- src/Simulation/Settlers/Lifecycle/PartnerCandidates.cs
- tests/Simulation.Tests/Settlers/Lifecycle/PartnerFormationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~PartnerFormationTests` — `Con error: 21, Superado: 0, Total: 21`. Todos por `System.NotImplementedException` en las firmas de `PartnerRoll` y `PartnerFormation`.
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln` — Simulation 3875 pasan, Presentation 598, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK. Soak aplazado: no existe SimCli.

## Decisiones propias y desviaciones
- [PREGUNTA: aplicada la recomendada — CA-23, «lista de entrada invertida»] La tabla de colonos siempre se recorre por id y no se puede invertir; la única lista de entrada del paso es la de sorteados para morir, y es esa la que se prueba invertida.
- [PREGUNTA: aplicada la recomendada — quién llama] `PartnerFormation.Run(completedSteps, drawnToDie)` es un paso aparte: no se conecta dentro de `LifecycleDailyProcess` (fuera de los archivos de la historia) y aún no lo llama ningún bucle. Quien lo conecte le pasa los mismos `completedSteps` (TD-232) y la lista que devuelve `LifecycleDailyProcess.Run`.
- La pareja se escribe en `SettlerTable` dentro del propio paso (estado propio del sistema), sin comando: así el emparejado ya no sortea ni es candidato ese día.
- Propósitos `lifecycle.partner` y `lifecycle.partner_pick` declarados en `PartnerRoll`, con clave (colono, día). Aún no hay arranque que los registre (TD-130).
- TD-236 resuelta: `PartnerCandidates.IsAvailable` es pública y la usa quien sortea; el luto pasa a `WidowhoodRule` (refactor en commit aparte, anterior al test).
- Dependencias 009, 010 y 012 `Hecha`; versión del manifiesto puesta a 2026-12-08b (una búsqueda de reglas de ciclo de vida y parejas en el vigente no da ninguna que cambie las de la historia).
- Sin `/story-readiness` previo.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `PartnerFormation.cs`, `WidowhoodRule.cs`, `PartnerCandidates.cs`, `PartnerFormationTests.cs`
Comprobaciones: build sin warnings, format y tests en verde · ADR-0002 y ADR-0005: COMPLIANT · arquitectura: CLEAN · TDD: OK · Godot: N/A. Revisada por la misma sesión que implementó (sin subagentes).
1. «Cuántos años dura el día» se calcula de dos formas (`DeathRisk` divide por su constante; `PartnerFormation.DailyChance` usa `SettlerAge.YearsAt(días, 0)`) y la 014 necesita lo mismo — Consecuencia: una tercera copia de F3/F4/F5 — Propuesta: deuda (disparador: historia ciclo-de-vida 014).
2. Nadie llama todavía a `PartnerFormation.Run` — Consecuencia: en el juego no se forman parejas hasta que el paso diario lo llame tras las muertes, con los mismos `completedSteps` y la lista de sorteados — Propuesta: deuda junto a TD-232 (disparador: historia bucle-y-hash 009).
3. `lifecycle.partner` y `lifecycle.partner_pick` no los registra ningún arranque — Consecuencia: el primer arranque que construya `PartnerRoll` sin declararlos falla — Propuesta: deuda, añadir a TD-130.

## Dependencias
- Depende de: 009, 010, 012
- Desbloquea: 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
