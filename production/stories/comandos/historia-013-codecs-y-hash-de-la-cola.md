# Historia 013: Códecs de comando y la cola en el hash

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: En curso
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
- [ ] CA-C013-1: GIVEN cada tipo registrado (falsos, incluido uno de tamaño variable y uno con instante) WHEN se escribe y se lee THEN se obtiene un comando igual; un test falla si un tipo registrado no tiene códec.
- [ ] CA-C013-2: GIVEN una cola con comandos pendientes de jugador, sistema y mod y órdenes selladas THEN `WriteState` escribe contadores y comandos en orden de clave; dos ejecuciones dan el mismo hash, y cambiar una secuencia o un campo lo cambia.
- [ ] CA-C013-3 (parseo): ID de tipo desconocido, versión mayor que la registrada, datos truncados o número de elementos negativo → `InvalidDataException` que nombra el tipo cuando se conoce; una versión anterior soportada se lee; el comando `default` de cada tipo hace ida y vuelta salvo que su forma lo prohíba. (confirmado por el usuario, 2026-12-05: excepciones)
- [ ] CA-C013-4: el registro de órdenes (paso, secuencia, comando, resultado) hace ida y vuelta.
- [ ] CA-C013-5 (TD-158, añadido 2026-12-07): GIVEN comandos y contadores pendientes de un mod WHEN se escribe la cola THEN el emisor se escribe con su ID de texto, no con el índice de `EmitterTable`; cargar con un mod más o menos no cambia de dueño ningún comando ni contador (ADR-0003, nota del 2026-12-07).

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
- tests/Simulation.Tests/Commands/CommandCodecTests.cs
- tests/Simulation.Tests/Commands/CommandQueueStateTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): 2026-12-10, build sin avisos y, con esqueletos,
`dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~CanonicalReaderTests|FullyQualifiedName~CommandCodecTests|FullyQualifiedName~CommandQueueStateTests"`
→ `Con error: 38, Superado: 0, Total: 38`. Todos por `System.NotImplementedException` (en los `Assert.Throws`, «Expected: InvalidDataException · Actual: NotImplementedException»).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-008-registro-de-ordenes.md; production/stories/comandos/historia-009-instante-y-viaje-encadenado.md; production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md
- Desbloquea: historia 014 de esta épica; production/stories/bucle-y-hash/historia-011-hash-del-mundo-y-ejecutor-en-linea.md; production/stories/guardado-y-carga/historia-001-lector-canonico.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
