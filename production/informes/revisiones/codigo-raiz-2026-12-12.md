---
titulo: Revisión de código de la raíz (montaje 007, 008a, 008b y 010a)
sistema: montaje
estado: borrador
fecha: 2026-12-12
relacionados:
  - docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md
  - docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md
  - docs/40-decisiones/adr-0012-guardado-y-carga.md
  - docs/40-decisiones/adr-0021-modapi-y-mods.md
  - docs/20-arquitectura/manifiesto-de-control.md
  - production/stories/montaje/historia-011-crear-y-cargar-por-la-raiz.md
---

# Revisión de código de la raíz — 2026-12-12

Sesión r42-revision-raiz. Revisión independiente con los criterios de `/revisar-codigo`, **solo lectura**: no se compiló ni se ejecutaron tests (las otras sesiones lo hacían a la vez). Ámbito: `src/Simulation/Session/*` y los procesos nuevos (`LifecycleDailyChain`/`LifecycleDailyProcess`, `NeedsStepProcess`, `ShelterProcess`, `SettlerAges`) en `9fae09e0`.

**Veredicto: CHANGES REQUESTED para la historia 011.** 010a cumple sus criterios, pero el montaje tal como está **no puede cargar una partida** (B-1) y conecta varias piezas a estado que la carga sustituye (B-2). TDD y separación de commits: correctos (test antes que `feat` en 007, 008a, 008b y 010a; refactor `af31b15c` aparte).

## Bloqueantes (para 011)

**B-1. Cargar lanza siempre: la raíz empieza una partida nueva de necesidades.**
`src/Simulation/Session/SessionStates.cs:76` llama a `needs.StartNewGame()` incondicionalmente, y `NeedsSavableState.ImportState` (`src/Simulation/Settlers/Needs/NeedsSavableState.cs:93-96`) lanza «Needs can only be loaded before the game starts» si ya hay partes. ADR-0029 D2 exige que cargar importe en el mundo recién montado por la misma raíz; con este montaje `SaveCoordinator.Restore` fallará en la sección `settlers.needs`. El propio comentario de la línea 75 lo reconoce, pero la historia 011 no lo recoge.
Propuesta: `SessionRequest` distingue crear/cargar (o la creación de ADR-0024 llama a `StartNewGame`), y la raíz no lee `Needs.Parts`/`Needs.Rules` al montar (ver B-2). Añadir a 011 un criterio explícito.

**B-2. Piezas atadas al montaje a las partes y reglas de necesidades que la carga reemplaza.**
`NeedsSavableState.Start` construye partes nuevas (`NeedsSavableState.cs:108-112`) y reglas guardadas que mandan sobre `data/` (`saved.Over(_data)`). Los procesos leen las partes por `Func` (bien), pero estas piezas capturan las del montaje y, tras cargar, escribirían o leerían objetos muertos, en silencio:
- `SessionStates.cs:77-78` — `HealthInputs` con `needs.Parts.Levels`: `IsInDeprivation` (riesgo de muerte y concepción) leería niveles congelados.
- `SessionStates.cs:118-121` — `SetWorkdayHandler` con `Parts.Workdays` y una `WorkdayDerivation` de las reglas de `data/`, no de las guardadas: la jornada que pide el jugador iría a un libro que nadie lee y se validaría con otro máximo.
- `SessionStates.cs:130-137` — `NeedsLifecycleEvents` con `Levels`, `Shelter`, `Rest`… : muertes y nacimientos tras cargar no crearían ni borrarían filas de necesidades reales (desincronización de hash con la partida no guardada).
- `SessionProcesses.cs:87-102` — `needs.step` toma `NeedsDefinition` de las reglas de `data/` (desgaste, servicio, `_restNeed`), mientras sus partes usan las guardadas: dos fuentes de verdad si un guardado trae umbrales distintos.
Propuesta: que todas lean por `() => states.Needs.Parts`/`Rules` como `NeedsStepProcess`, o que la raíz se construya después de saber si crea o carga. El test de continuidad de hash de 011 debe incluir una muerte, un nacimiento y un `SetWorkday` **después** de cargar; sin eso B-2 pasa los tests.

## Importantes

**I-1. Neutros que pueden dar resultados falsos sin que la lista de ausentes lo diga.**
- `AbsentNeedSupply` no es un puerto: está fijo en `SessionStates.cs:149,152` y `SessionProcesses.cs:95`. `SessionPorts.AbsentSystems` marca `needs_resources_bridge` solo por `Reservations` (`SessionPorts.cs:40`). Si una historia (012) da reservas reales, el consumo y la quema siguen yendo a un sumidero que no hace nada: **se sirve sin descontar recursos** (abundancia inventada, contra D7) y la cabecera de SimCli dirá que el puente está presente.
- `AbsentHomeCellSource` devuelve la celda 0 (`AbsentPorts.cs:65`), una celda real del mapa, no «no hay». Con agua real y edificios ausentes (la combinación de la historia 018), todos los colonos sacarían y verterían agua en la esquina (0) en silencio.
Propuesta: `AbsentNeedSupply` como puerto de `SessionPorts` ligado a la misma bandera que `Reservations` (o una sola propiedad para el puente); que la raíz falle al montar si `Water` es real y `HomeCells` neutro, o que el neutro diga «sin casa» (p. ej. `bool TryGetHomeCell`) — esto toca la interfaz y es decisión de diseño.

**I-2. La auditoría de conservación se monta pero nadie puede leerla.**
`RequireAudit` (`SessionProcesses.cs:46-56`) garantiza que `ConservationCheck` exista, pero `GameSession` no expone `Violations` (`Processes` es `internal`, `GameSession.cs:141`). Historia 016 (CA-MON016-3) dejó el destino «sin conectar hasta 010a/010b» y 010a no lo conecta: el efecto práctico es el que D3 quería evitar (auditoría apagada en silencio para SimCli y `Game`). Propuesta: `GameSession.ConservationViolations` (como `ModFailures`) en 010b.

**I-3. D7 abierto: salud tiene dos neutros fuera de la regla.**
- `UnmountedHealth` (`SessionStates.cs:55-60`) no se llama `Absent…`, lee `data/` (puntos de referencia) y su sistema no aparece en `AbsentSystems` (solo `attributes`, por el proceso). Ya documentado en historia 010a, «Bloqueo».
- Además, `HealthInputs.ExtraYearlyRisk` devuelve 0 fijo (`src/Simulation/Settlers/Needs/HealthInputs.cs:30-31`): es un neutro del sistema de salud (N5) que vive fuera de la raíz, sin nombre `Absent…` y sin entrada en la lista. La historia 010a no lo menciona.
Recomendación (coincide con la (a) de 010a): admitir en D7 `AbsentEffectiveHealth` con entrada de referencia y, en la misma nota, un puerto `IExtraDeathRisk` con `AbsentExtraDeathRisk` junto a la raíz; `health` en `AbsentSystems`. La referencia no es «no hay nada», pero tampoco abundancia: el factor de salud queda en 1 (`DeathRisk.cs:62-68`). Decisión del usuario (modo admin sobre ADR aprobado).

**I-4 (posible, sin test). Muerte por privación y cierre del día en el mismo paso.**
`needs.step` (fase 2) emite `lifecycle.die` por privación (`NeedsStepProcess.cs:159`), pero el colono sigue vivo hasta la fase 1 siguiente. Si ese paso cierra el día, `lifecycle.daily` no lo excluye (solo excluye a sus propios sorteados, `LifecycleDailyProcess.cs:46-49`): puede formar pareja, concebir o volver a ser sorteado. En el segundo caso hay dos `DieCommand` en la cola y, si `InstantMs` es igual, gana el emisor ordinal menor (`settlers.lifecycle` < `settlers.needs`, `CommandKey`): **la causa quedaría «natural» en vez de privación**. Determinista, pero falso. Propuesta: test en 007/008 con un colono que muere de privación en el paso de cierre; si se confirma, que `lifecycle.daily` excluya también los sentenciados por necesidades (C17 lo pide para «los que van a morir»).

## Para la historia 011 (estado fuera del hash o del guardado)

- **`OrderLog`** (`CommandQueue.cs:59`) crece y no se guarda ni entra en el hash: ya asignado a 015/011 (M1).
- **Versiones por trozo de `TerrainChangeRecorder`**: sin comprobar; ya es CA-MON011-6 (A3).
- **`ModFailures`** (`GameSession.cs:53,135`) se pierden al cargar. D6 dice «nunca se descartan»; aceptable si el informe de SimCli es por ejecución, pero conviene decirlo en 011.
- **Contador de pasos con dos fuentes:** `SessionRequest.CompletedSteps` inicia `ModHost` (`GameSession.cs:165`) y el cargador fija `SimulationStep.StepCount` por su lado; nada comprueba que coincidan. Propuesta: que `Build` haga `Resume` con el mismo valor o falle si difieren tras cargar.
- `LifecycleDailyProcess.Drawn` y `ConservationCheck._violations/_seen` quedan fuera del hash a propósito y es correcto: el primero solo vive dentro del paso (`lifecycle.daily` y `needs.shelter` son `DayClose` del mismo paso, ordenados por arista), el segundo se reinicia al cargar (`ResourceSites.cs:323`).

## Orden de etapas y procesos — sin hallazgos

- `GameSession` sigue D3 en orden (comentarios 1–10). Comandos con códec (`RequireCodecs`), estados guardables (`RequireSavable`) y auditoría (`RequireAudit`) fallan al montar nombrando la pieza.
- Aristas: `needs.step` tras `work.assign` (neutro), `lifecycle.daily` tras `attributes.daily` (neutro, D5), `needs.shelter` tras `lifecycle.daily`; `terrain.changes` con ancla `Last`; `mods.host` único en fase 4 (D6). `SubscriberPhase` no se registra.
- `SettlerAges` lee `StepCount` en fase 2 (pasos al empezar) y `lifecycle.daily` lee `context.CompletedSteps` (contando el que cierra): coherente con lo documentado.

## Determinismo — sin hallazgos

Sin `Random`, `DateTime` ni iteración de diccionarios con efecto en `Session`; emisores y ausentes en orden ordinal; `KeyedRandom` por propósito registrado; `IRegistrationOrder` permite a los tests barajar procesos, publicadores, estados y mods.

## Menores

- `GameSession` constructor ~50 líneas (`GameSession.cs:55-105`), por encima de la pauta de 30; se lee bien por pasos numerados: excepción aceptable si se justifica en la revisión.
- Lógica de ausentes repartida: `SessionPorts.AbsentSystems` pone `attributes` y `work` a `true` y `SessionProcesses.AbsentSystems` los corrige con `SetPresence` (`SessionPorts.cs:35,44`; `SessionProcesses.cs:63-68`). Una sola fuente evitaría que diverjan.
- Dos `NeedService` distintos: el de las partes (con agua) y el de `needs.step` con `AbsentNeedSupply` solo para `Slept` (`SessionProcesses.cs:94-95`). Funciona, pero un tercer uso del segundo no consumiría nada.
- `Mods = [.. request.Mods]` (`GameSession.cs:103`) no sigue el `order.Reorder` aplicado a los demás: inocuo hoy.

## Para la principal

- Añadir a la historia 011 los criterios de B-1 y B-2 (cargar sobre la raíz; muerte, nacimiento y `SetWorkday` después de cargar dentro del test de continuidad).
- Decisión de usuario: D7 salud (I-3), puerto de consumo y celda de casa (I-1).
- 010b: exponer las violaciones de conservación (I-2).
- I-4 pide un test antes de decidir.
