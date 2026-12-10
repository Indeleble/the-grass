# Historia 013: Códecs de comando y la cola en el hash

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-guardado
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 8, 10 y 12 (guardado de la cola)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15d, CA-15e
**Requisitos**: TR-tiempo-014 (parte: códecs, cola y secuencias), TR-guardado-002 (parte)
**ADR**: ADR-0003 — Comandos (estado: aprobado), D11; ADR-0002 D11 (escritor canónico y hash)
**Resumen del ADR**: cada tipo tiene un códec escrito a mano (ID de texto, versión, campos en orden fijo) sobre el escritor canónico; la cola pendiente con sus claves y los contadores de secuencia son estado.
**Versión del ADR**: ADR-0003 2026-11-30; ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: códec a mano sobre el escritor canónico; todo sistema con estado implementa `IHashableState` con test de doble ejecución; entra en el hash la cola y las secuencias.
- Prohibido: meter en el hash resultados o contadores de diagnóstico; IDs enteros de carga en lo exportado.
- Límite: sin presupuesto propio.
- (manifiesto 2026-12-08b) La secuencia del jugador se asigna al sellar; el número del tique no se guarda ni entra en el hash; las órdenes en cola se guardan en orden y sin secuencia, con el contador de claves.

## Criterios de aceptación
- [x] CA-C013-1: GIVEN cada tipo registrado (falsos, incluido uno de tamaño variable y uno con instante) WHEN se escribe y se lee THEN se obtiene un comando igual; un test falla si un tipo registrado no tiene códec.
- [x] CA-C013-2: GIVEN una cola con comandos pendientes de jugador, sistema y mod y órdenes selladas THEN `WriteState` escribe contadores y comandos en orden de clave; dos ejecuciones dan el mismo hash, y cambiar una secuencia o un campo lo cambia.
- [x] CA-C013-3 (parseo): ID de tipo desconocido, versión mayor que la registrada, datos truncados o número de elementos negativo → `InvalidDataException` que nombra el tipo cuando se conoce; una versión anterior soportada se lee; el comando `default` de cada tipo hace ida y vuelta salvo que su forma lo prohíba. (confirmado por el usuario, 2026-12-05: excepciones)
- [x] CA-C013-4: el registro de órdenes (paso, secuencia, comando, resultado) hace ida y vuelta.
- [x] CA-C013-5 (TD-158, añadido 2026-12-07): GIVEN comandos y contadores pendientes de un mod WHEN se escribe la cola THEN el emisor se escribe con su ID de texto, no con el índice de `EmitterTable`; cargar con un mod más o menos no cambia de dueño ningún comando ni contador (ADR-0003, nota del 2026-12-07).

## Notas de implementación
- El ID de texto del tipo se escribe, nunca el entero de carga; las referencias a contenido, según ADR-0006 P4 y ADR-0012 D1.
- ADR-0002 solo define el escritor: el lector canónico (`ICanonicalReader`) se crea aquí, con la interfaz de ADR-0012 «Interfaces», y es el único: guardado-y-carga 001 lo endurece, no crea otro. (confirmado por el usuario, 2026-12-05)
- Más de 6 archivos si el lector crece: parar y consultar.
- TD-158 (comandos 003, 2026-12-08): la cola no conserva el ID de texto del emisor y `EmitterTable` no permite pasar de índice a ID. Esta historia o la 014 debe añadir esa consulta (CA-C013-5 la necesita).
- TD-172 (comandos 003): las claves pendientes llevan `Step = 0` hasta aplicarse; no escribirlo como un paso real.

## Fuera de alcance
- Historia 014: importar en un mundo nuevo. Formato del archivo: épica guardado-y-carga.

## Archivos
- src/Simulation/Commands/ICommandCodec.cs
- src/Simulation/Commands/CommandQueueState.cs
- src/Simulation/Hashing/ICanonicalReader.cs
- src/Simulation/Hashing/CanonicalReader.cs
- src/Simulation/Commands/CommandQueue.cs (añadido: `partial`, contadores e ID de texto por emisor)
- tests/Simulation.Tests/Commands/CommandCodecTests.cs
- tests/Simulation.Tests/Commands/CommandQueueStateTests.cs
- tests/Simulation.Tests/Hashing/CanonicalReaderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): 2026-12-10, build sin avisos y, con esqueletos,
`dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~CanonicalReaderTests|FullyQualifiedName~CommandCodecTests|FullyQualifiedName~CommandQueueStateTests"`
→ `Con error: 38, Superado: 0, Total: 38`. Todos por `System.NotImplementedException` (en los `Assert.Throws`, «Expected: InvalidDataException · Actual: NotImplementedException»).
**Verde final** (lo rellena /dev-story): 2026-12-10, `dotnet test TheGrass.sln` → 4.307 de Simulation y 605 de Presentation, 0 fallos; build sin avisos; `dotnet format --verify-no-changes` limpio.
**Criterios → tests**: C013-1 `CommandCodecTests.WriteThenRead_*`, `Write_ARegisteredTypeWithoutACodec_ThrowsNamingIt`, `CommandQueueStateTests.WriteState_WithAHandledTypeWithoutACodec_ThrowsNamingIt` · C013-2 `CommandQueueStateTests.WriteState_*`, `Hash_*` · C013-3 `CommandCodecTests.Read_*`, `CheckShape_*`, `CanonicalReaderTests` · C013-4 `*OrderLog*` · C013-5 `WriteState_OfTheSameModWithAnotherSetOfMods_WritesTheSameBytes` (solo la escritura; cargar es CA-C014-4).

## Desviaciones
- `/soak-test` aplazado: no existe SimCli (decisión del usuario).
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-08b (la vigente).
- Un archivo más que los de la lista (`CommandQueue.cs`); son 5 de código, dentro de 6.

## Decisiones propias
- Los códecs se apuntan en `CommandCodecs`, aparte de `CommandTypeRegistry`; un tipo con manejador y sin códec hace fallar `WriteState` aunque no haya ninguno pendiente.
- Decidido (2026-12-10): las órdenes en cola del buzón, sin sellar, no entran en el hash: llegan de fuera en cualquier momento de tiempo real; la 014 las exporta.
- Decidido (2026-12-10): de la clave de cada pendiente se escriben origen, emisor y secuencia; etapa e instante se deducen del comando y el paso no se conoce (TD-172).
- La cola anota ella el último número y el ID de texto de cada emisor, sin tocar `CommandSink`, el buzón ni `EmitterTable`.
- `SystemId` = `commands`. El registro de órdenes no entra en el hash (ADR-0012 D4 lo pone en sección aparte).
- El lector no rechaza todavía `NaN`, un `bool` distinto de 0/1, UTF-8 no válido ni un contador mayor que los bytes restantes: son los criterios de guardado-y-carga 001.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: `ICommandCodec.cs`, `CommandQueueState.cs`, `CommandQueue.cs`, `CanonicalReader.cs`, `ICanonicalReader.cs`
Sin cambios obligatorios. Aplicado en la propia revisión: renombrado `ReadTextId` → `ReadEntry`.
1. Los cuatro comandos reales (`CreateFounder`, `Die`, `GiveBirth`, `SetWorkday`) no tienen códec — Consecuencia: el primer mundo que junte la cola con sus manejadores falla al calcular el hash — Propuesta: deuda (disparador: bucle-y-hash 011).
2. El contador de secuencia está dos veces (sink o buzón, y la cola) — Consecuencia: si la 014 restaura solo uno, el hash y los tiques divergen tras cargar — Propuesta: arreglar en la 014 (restaurar ambos o dejar un solo dueño).
3. `CommandQueueState.cs` contiene una parte `partial` de `CommandQueue` (para no pasar de 6 archivos) y la clase suma unas 360 líneas — Consecuencia: cuesta encontrar el código — Propuesta: deuda (disparador: siguiente historia que toque la cola).
4. Un códec cuyo constructor valide (por ejemplo `Ratio` en `GiveBirth`) lanzaría otra excepción que `InvalidDataException` con datos corruptos — Consecuencia: la carga rompería en lugar de rechazar — Propuesta: arreglar al escribir esos códecs (misma deuda que la 1).

## Dependencias
- Depende de: production/stories/comandos/historia-008-registro-de-ordenes.md; production/stories/comandos/historia-009-instante-y-viaje-encadenado.md; production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md
- Desbloquea: historia 014 de esta épica; production/stories/bucle-y-hash/historia-011-hash-del-mundo-y-ejecutor-en-linea.md; production/stories/guardado-y-carga/historia-001-lector-canonico.md

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado: no existe SimCli)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (no cambia nada visible)
- [ ] /revisar-codigo aprobado. (no ejecutado: autorrevisión sin contexto limpio, APPROVED WITH SUGGESTIONS)

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 5 de 5 (aplazados: ninguno) · **Desviaciones**: `/soak-test` NOT ASSESSED (no existe SimCli, aceptada); sin `/revisar-codigo` (autorrevisión de la sesión que implementó); `CommandQueue.cs` añadido a los archivos (5 de código) · **Evidencias**: `CommandCodecTests`, `CommandQueueStateTests`, `Hashing/CanonicalReaderTests`; en el cierre, build sin avisos, `dotnet test TheGrass.sln` 4.623 + 605 sin fallos y formato limpio
**Revisión**: autorrevisión, APPROVED WITH SUGGESTIONS (1, 3 y 4 en deuda: TD-314 y TD-315; 2 resuelta en la 014) · **Captura revisada por**: N/A
**Verdict**: COMPLETE WITH NOTES (cierre autorizado por el usuario el 2026-12-10)

## Decisiones fuera del diseño
- Las órdenes del buzón sin sellar no entran en el hash (`CommandQueueState`) · se queda, 2026-12-10
- De la clave de cada pendiente solo se escriben origen, emisor y secuencia (`CommandQueue.WriteState`) · se queda, 2026-12-10
