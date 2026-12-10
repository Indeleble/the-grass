# Historia 006: Servicio de agua, comida y descanso (F2) y escala k

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-necesidades-006
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 14, 16, 21 y 23, F2 y F6
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-06, CA-07, CA-15, CA-16, CA-17, CA-89, CA-90 y CA-96
**Requisitos**: TR-nec-002, TR-nec-005
**ADR**: ADR-0004 — Números exactos (estado: aprobado); ADR-0003 — Comandos (estado: aprobado)
**Resumen del ADR**: una sola operación indivisible de recursos por servicio; cantidades exactas; las existencias iniciales aplican `k` una sola vez.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el servicio calcula la cantidad con F2 y la escala `k`; el comando retira `k × cantidad natural` sin multiplicar la existencia.
- Prohibido: aplicar `k` a valores de `data/`.
- Límite: O(1) por servicio.

## Criterios de aceptación
- [x] CA-06 y CA-07: GIVEN un adulto con agua 60 en una fuente con agua de sobra WHEN bebe THEN toma 1,25 l y su agua vale 100; con comida 70 consume 0,9375 kg y con comida 40, 1 kg (el tope) y pasa a 72. — `Serve_AnAdultWithSixtyOfWater_…`, `Serve_Food_…`
- [x] CA-15, CA-16 y CA-17: GIVEN descanso 36 y plaza durante `noche` THEN vale 100; si llega a su hogar a las 02:00 vale 70; sin plaza duerme 8 h y vale 96. — `Slept_…` (3 tests, en el arnés: no hay transporte)
- [x] CA-89 y CA-90: GIVEN `k` = 6,0875 y un adulto con comida 70 WHEN come THEN retira 5,7070 kg y su nivel pasa a 100; 12 adultos con 3.287 kg consumen 109,6 kg por día (± 1 %) y la comida se agota hacia el día 31. — `Serve_FoodWithTheCalendarFactor_…`, `FoodOfTwelveAdults_…` (arnés)
- [ ] CA-96 (**parcial**: solo se prueba que `k` se aplica una vez; la creación de las existencias iniciales es de inicio-y-fin): GIVEN `lena_inicial_campamento_m3` = 1 y `dias_comida_inicial` = 30 WHEN se crean las existencias iniciales THEN se aplica `k` una sola vez (6,0875 m³ y 3.287 kg con 12 colonos) y ningún valor de `data/` lleva `k` aplicado. — `InitialStocks_ApplyTheCalendarFactorOnce`, `BaseData_Service_…` (la creación real de existencias es de inicio-y-fin, ver Desviaciones)
- [x] Determinismo: sin azar. — `Feed_TwiceTheSameColony_EatsExactlyTheSame`
- [x] Rendimiento: O(1) por servicio. — por construcción (acceso por índice, sin recorridos ni búsquedas)

## Notas de implementación
- El servicio es un comando de recursos «consumido por una necesidad» con emisor `colonos/necesidades` (TR-nec-005); el efecto en el nivel se aplica al llegar el comando (fase 1 del paso siguiente).
Todo valor nuevo va a `data/` (`needs.jsonc` → `*_pts_por_unidad`, `kg_max_comida`, `descanso_pts_por_h`).

## Fuera de alcance
- Historia 007: la leña. Historia 009: elegir de dónde se sirve. Historia 010: el agua que sale de hidrología.

## Archivos
Cambio funcional (5 de código y 2 de datos):
- src/Simulation/Settlers/Needs/NeedService.cs
- src/Simulation/Settlers/Needs/FlowScale.cs
- src/Simulation/Settlers/Needs/NeedsDefinition.cs
- src/Content/NeedsTyping.cs
- src/Content/NeedsRules.cs
- data/settlers/needs/needs.jsonc y needs.schema.json (`points_per_unit`, `max_units_per_service`, `shelterless_rest_factor`)
- tests/Simulation.Tests/Settlers/Needs/NeedServiceTests.cs y NeedsDefinitionTests.cs

Refactor aparte (TD-277, deuda; cuenta fuera del límite de 6):
- src/Content/NeedsDefinitionValidator.cs → más NeedsJson.cs, NeedsTyping.cs, NeedsRules.cs y NeedsScheduleRules.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Needs/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Settlers.Needs.NeedServiceTests|FullyQualifiedName~Settlers.Needs.NeedsDefinitionTests"`: 23 fallan, 28 pasan (los de 001 a 005). Fallan los 18 de `NeedServiceTests` y los 5 nuevos de `NeedsDefinitionTests`:

```
System.NotImplementedException : NeedsDefinition { ... ShelterlessRestFactor = Ratio { Numerator = 0, Denominator = 1 } } ...FlowScale ...
Assert.Throws() Failure: Exception type was not an exact match          (descanso: NotImplementedException)
Assert.Equal() Failure: Collections differ                              (puntos y topes sin leer)
Assert.Throws() Failure: No exception was thrown                        (punto o tope sueltos, x2)
Assert.Equal() Failure: Values differ                                   (factor_descanso_al_raso sin leer)
```

**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: 4174 de simulación y 605 de presentación pasan, 0 fallan; build sin warnings; `dotnet format --verify-no-changes` limpio. El refactor de TD-277 se comprobó antes con los tests de 001 a 005 en verde. Commits: refactor `d69d79a0` → test `d838b96b` → feat `e9a4a498`.

**Desviaciones**
- `/soak-test` aplazado: no existe SimCli (decisión del usuario, 2026-12-04).
- Recursos aún no tiene comandos: el servicio sale por el puerto `IServiceSupply` (con doble en los tests), con emisor `needs` y flujo `needs.consumption`.
- CA-96: `lena_inicial_campamento_m3` y `dias_comida_inicial` no están en `data/` (son de inicio-y-fin). El test prueba que `FlowScale` aplica `k` una vez a las cantidades naturales.
- La leña (`calor_pts_por_unidad`, `m3_max_quema`) queda para la historia 007.

**Decisiones propias** — Decidido (2026-12-10): se quedan las cuatro
1. El puerto lleva la cantidad como `Ratio` exacta en la unidad del recurso (l, kg), ya con `k`; el paso a unidades mínimas con `RationalAccumulator` lo hace quien posee la existencia.
2. Puntos y tope son campos por necesidad (`points_per_unit`, `max_units_per_service`), no `agua_*`/`comida_*` sueltos; van juntos o ninguno.
3. `NeedService` no mira `service_threshold`: cuándo y de dónde se sirve es de la historia 009.
4. `Served` no recorta lo consumido a lo pedido, solo el nivel a 100.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión en línea de la sesión que implementó, sin contexto limpio y sin pasar `/revisar-codigo`) · Archivos: NeedService, FlowScale, NeedsDefinition, src/Content/Needs*
Comprobaciones OK · TDD OK · arquitectura limpia · Godot N/A · ADR-0003 y ADR-0004 sin violación (ver 1).
1. El manifiesto pide repartir `k` con `RationalAccumulator`; aquí `k` se multiplica exacto y no se pierde resto, pero el redondeo a unidades mínimas queda sin escribir — Consecuencia: si el adaptador de recursos trunca, la ceniza y el consumo derivan — Propuesta: deuda (disparador: adaptador de `IServiceSupply`, historia 009 o comandos de recursos).
2. Si el adaptador entrega menos que lo pedido por redondeo (5.707 g de 5.707,03), el nivel queda en 99,99… y no en 100 — Consecuencia: ninguna visible; CA-89 se cumple con la cantidad exacta — Propuesta: deuda (mismo disparador).
3. Nada exige puntos y tope a una fuente de agua o de comida; un mod que quite los dos falla al servir (`ArgumentException`) y no al cargar — Consecuencia: error en partida con un mod mal escrito — Propuesta: deuda (disparador: historia 009).

## Dependencias
- Depende de: 001, 002, 004
- Desbloquea: 007, 008, 009, 010

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — aplazado: no existe SimCli (desviación aceptada)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: no cambia nada visible
- [ ] /revisar-codigo aprobado. — no se pasó el skill; autorrevisión APPROVED WITH SUGGESTIONS (desviación aceptada)

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 5 de 6 (CA-96 parcial, ver arriba) · **Veredicto**: COMPLETE WITH NOTES
**Desviaciones** (aceptadas por el usuario): soak aplazado (no existe SimCli); sin `/revisar-codigo` ni contexto limpio; el refactor de TD-277 (4 archivos nuevos `src/Content/Needs*`, commit aparte) pasa del límite de 6 archivos, el cambio funcional son 5 de código y 2 de datos.
**Evidencias**: al cerrar, `dotnet test TheGrass.sln` con 4174 de simulación y 605 de presentación en verde, build sin warnings y formato limpio; `NeedServiceTests`, `NeedsDefinitionTests`.
**Revisión**: autorrevisión APPROVED WITH SUGGESTIONS (TD-280 a TD-282) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- El servicio sale por el puerto `IServiceSupply` con la cantidad exacta y ya con `k`; el redondeo lo hace quien posea la existencia (`NeedService.cs`) · se queda, 2026-12-10
- Puntos y tope van en cada necesidad (`points_per_unit`, `max_units_per_service`), juntos o ninguno (`needs.jsonc`, `NeedsRules.cs`) · se queda, 2026-12-10
- `NeedService` no decide cuándo ni de dónde se sirve: historia 009 · se queda, 2026-12-10
- `Served` no recorta lo consumido a lo pedido, solo el nivel a 100 (`NeedService.cs`) · se queda, 2026-12-10
