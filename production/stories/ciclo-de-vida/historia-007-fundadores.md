# Historia 007: Fundadores (`crear_colono_inicial`)

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-ciclo-007
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 24, requisito 14, caso 22
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-02
**Requisitos**: TR-ciclo-001, TR-ciclo-007
**ADR**: ADR-0003 — Comandos (estado: aprobado); ADR-0024 (estado: aprobado)
**Resumen del ADR**: los fundadores se escriben con comandos aplicados sin dar un paso, en orden de `CommandKey`; un rechazo hace fallar la creación entera.
**Versión del ADR**: ADR-0003 2026-11-30 · ADR-0024 2026-12-03
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la firma `crear_colono_inicial(edad)` (en inglés, el nombre lo da el glosario: p. ej. `settlers.create_founder`) no cambia ni elige sexo u orientación: los sortea este sistema por fundador y por clave; `contador_nacimiento` = −edad × 365,25.
- Prohibido: forzar sexo u orientación para equilibrar; parentesco o pareja entre fundadores.
- Límite: 12 fundadores; sin impacto de rendimiento.

## Criterios de aceptación
- [x] CA-02: GIVEN un fundador de 30 años WHEN se crea THEN su `contador_nacimiento` es −10.957,5 días naturales (± 1e-9), no tiene padres ni pareja, está Vivo, su sexo y su orientación salen de las tiradas por clave `lifecycle.sex` y `lifecycle.orientation`, y su nombre, de la lista que le toca. — `CreateFounder_AgedThirty_…`, `…_IsAliveWithoutParentsOrPartner`, `…_TraitsComeFromTheRollsKeyedByTheNewId`
- [x] GIVEN 12 fundadores creados WHEN se crean en cualquier orden de llamada THEN cada uno recibe ids consecutivos por el orden del comando y la misma ficha (caso 22: ninguno emparejado ni gestando). — `…_TwelveSentInAnyCallOrder_GivesTheSameSheetsByCommandOrder`
- [x] Un fundador con edad negativa se rechaza con `ArgumentOutOfRangeException`; el comando rechazado hace fallar la creación entera (ADR-0024). — `…_NegativeAge_CannotEvenBeBuilt` (la excepción; el fallo de la creación entera lo prueba el orquestador, estado-de-la-partida 008)

## Notas de implementación
- El orquestador de creación (ADR-0024, épica estado-de-la-partida 008) llama a este comando; esta historia solo ofrece el comando y su manejador.
- Origen y secuencia del comando declarados como en las demás (TR-ciclo-007).

## Fuera de alcance
- Número y edades de los fundadores (inicio y fin); colocación en el campamento (transporte).

## Archivos
- src/Simulation/Settlers/Lifecycle/CreateFounderCommand.cs
- src/Simulation/Settlers/Lifecycle/CreateFounderHandler.cs
- tests/Simulation.Tests/Settlers/Lifecycle/CreateFounderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde; /soak-test si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~CreateFounderTests"` → 11 de 11 fallan con las firmas vacías:
- 10 con `System.NotImplementedException` (`CreateFounderCommand.Declaration` o `CreateFounderHandler`).
- `CreateFounder_NegativeAge_CannotEvenBeBuilt`: `Assert.Throws() Failure: No exception was thrown / Expected: typeof(System.ArgumentOutOfRangeException)`.

**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Simulation 3436 y Presentation 491 pasan, 0 fallan; `dotnet build` sin warnings; `dotnet format --verify-no-changes` limpio.

## Desviaciones
- Soak aplazado: no existe SimCli (respuesta del usuario).
- Las dependencias comandos 004 (resultados y rechazos) y 005 (atomicidad) figuraban `Lista` al implementar. Comandos 004 ya está integrada en `main`. La 005 sigue `Lista` y no afecta: solo trata la atomicidad de un comando que toca dos dueños, y este escribe únicamente en `SettlerTable`.
- Dos desviaciones menores respecto a ADR-0003 (puntos 2 y 3 de la revisión de código): el comando aún no tiene códec (TD-191) y la edad negativa se comprueba en el constructor, no en la comprobación de forma del registro.
- El id del fundador ya se puede leer desde el resultado (comandos 004): `Emit` devuelve el `CommandTicket` y, tras `ApplyPending`, `CommandQueue.Outcomes.TryGet` da en `ResultValue` el id que devuelve `Apply`, hasta la siguiente llamada a `ApplyPending`. Comprobado leyendo el código; ningún test de esta historia lo ejercita. Lo usará el orquestador (estado-de-la-partida 008).
- TD-130 sin resolver: esta historia no arranca la población. Quien monte el arranque debe sumar `LifecycleRollPurposes.TextIds` al registro de propósitos y registrar `CreateFounderCommand.Declaration` y `CreateFounderHandler`.
- Los innatos de atributos (regla 24) no son de esta historia.

## Decisiones propias
- Decidido (2026-12-08): el ID del comando es `lifecycle.create_founder`, como `lifecycle.die` y `lifecycle.sex`, en vez del ejemplo `settlers.create_founder` de las reglas de la historia. (`CreateFounderCommand.cs`)
- Decidido (2026-12-08): la edad negativa lanza `ArgumentOutOfRangeException` al construir el comando, no se rechaza en `Validate`. (`CreateFounderCommand.cs`)
- Decidido (2026-12-08): solo los sistemas pueden enviarlo; los mods no. (`CreateFounderCommand.cs`)
- La edad es un `Ratio` en años y admite fracciones; no hay máximo (lo decide inicio y fin).
- El id del nuevo colono se calcula como `Count + 1` antes de abrir la ficha, porque las tiradas van por id y `SettlerTable` no expone el siguiente.
- El año natural medio se obtiene de `SettlerAge.YearsAt`, sin repetir la constante.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: CreateFounderCommand.cs, CreateFounderHandler.cs, CreateFounderTests.cs
1. `CreateFounderHandler.Apply` deduce el id como `Count + 1` para sortear los rasgos antes de abrir la ficha — Consecuencia: si `SettlerTable` cambiara su numeración, los rasgos saldrían de la clave de otro id sin ningún error en el código (solo lo vería el test de tiradas) — Propuesta: deuda (exponer `SettlerTable.NextId`; disparador: ciclo-de-vida 017, que necesita lo mismo al nacer)
2. El comando no tiene códec, que ADR-0003 exige a todo comando; `ICommandCodec` aún no existe — Consecuencia: no se podría guardar con la cola pendiente (en la creación se entrega vacía) — Propuesta: deuda (disparador: comandos 013)
3. La edad negativa se comprueba en el constructor y no en la comprobación de forma del registro (ADR-0003 D2) — Consecuencia: ninguna; tampoco llega a la cola y `default` es edad 0, válida — Propuesta: descartar
4. Una edad absurdamente grande desborda dentro de `Apply`, que según ADR-0003 D6 no puede fallar — Consecuencia: ninguna en la práctica; la creación falla entera igualmente (ADR-0024 D4) y las edades vienen de `data/` — Propuesta: descartar
5. `CreateFounderTests` repite la `LifecycleDefinition` y las listas de nombres de prueba de `SettlerTraitsRollerTests` — Consecuencia: un campo nuevo en la definición obliga a cambiar los dos — Propuesta: deuda (disparador: el próximo test de ciclo de vida que necesite una definición)

## Dependencias
- Depende de: 004, 005, 006; `production/stories/comandos/` (001 a 005)
- Desbloquea: `production/stories/estado-de-la-partida/historia-008-*.md` (orquestador); 009 en adelante

> **Corrección 2026-12-08 (admin):** donde esta historia dice «estado-de-la-partida 008» como orquestador, es la **004** (`historia-004-orquestador-de-la-creacion.md`); la 008 es el resumen del final.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado: no existe SimCli)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 · **Criterios**: 3 de 3 (aplazado: la parte del tercero «hace fallar la creación entera», a estado-de-la-partida 008) · **Desviaciones**: soak aplazado; dos menores respecto a ADR-0003; dependencias `Lista` al implementar (ver Desviaciones) · **Evidencias**: `CreateFounderTests`; tras traer `main`, 3458 tests de Simulation y 491 de Presentation en verde, build sin warnings y formato limpio
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · sugerencias 1, 2 y 5 a deuda (TD-190, TD-191 y TD-192); 3 y 4 descartadas · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- ID `lifecycle.create_founder` (`CreateFounderCommand.cs`) · se queda, 2026-12-08
- Edad negativa: `ArgumentOutOfRangeException` al construir el comando (`CreateFounderCommand.cs`) · se queda, 2026-12-08
- Solo los sistemas envían el comando; los mods no (`CreateFounderCommand.cs`) · se queda, 2026-12-08
