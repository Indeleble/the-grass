# Historia 007: Fundadores (`crear_colono_inicial`)

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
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
- Dependencias comandos 004 (resultados y rechazos) y 005 (atomicidad) siguen `Lista`. El comando y el manejador no las necesitan, pero hoy `CommandQueue` descarta el valor devuelto por `Apply` y los rechazos: el orquestador no podrá leer el id del fundador hasta comandos 004.
- TD-130 sin resolver: esta historia no arranca la población. Quien monte el arranque debe sumar `LifecycleRollPurposes.TextIds` al registro de propósitos y registrar `CreateFounderCommand.Declaration` y `CreateFounderHandler`.
- Los innatos de atributos (regla 24) no son de esta historia.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada `lifecycle.create_founder`, como `lifecycle.die` y `lifecycle.sex`, en vez del ejemplo `settlers.create_founder` de las reglas de la historia.] (`CreateFounderCommand.cs`)
- [PREGUNTA: aplicada la recomendada de rechazar la edad negativa al construir el comando (`ArgumentOutOfRangeException`), no en `Validate`.] (`CreateFounderCommand.cs`)
- [PREGUNTA: aplicada la recomendada de que solo el origen Sistema pueda enviarlo; los mods no.] (`CreateFounderCommand.cs`)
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

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
