# Historia 015: Registro de órdenes en el guardado (`command-log`)

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-montaje-015
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado` (aprobada)
**Requisitos**: TR-guardado-002
**ADR**: ADR-0012 (aprobado), D4 y P7 (decisión del usuario, 2026-12-02: el registro de órdenes del jugador se guarda **entero**, fuera del hash; si la sección está dañada se entra con el registro vacío desde ese paso y se avisa); ADR-0003 (aprobado), P13; ADR-0029 (aprobado), D10 («`OrderLog` … la raíz debe conectarlo»)
**Resumen del ADR**: el registro de órdenes es una sección lateral del guardado, fuera del hash, escrita con los códecs de los comandos.
**Versión del ADR**: ADR-0012 2026-12-02 · ADR-0029 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: M1
**Comprobado en el código (2026-12-12)**: `CommandQueue.OrderLog` se llena en `CommandQueue.cs:157` y no se vacía; `CommandCodecs.WriteOrderLog`/`ReadOrderLog` existen (`ICommandCodec.cs:61,75`) y nadie los llama. El formato ya tiene la sección: `SideSectionIds.CommandLog = "command-log"` (`SectionIndex.cs:13`), `SaveFileWriter.CommandLog` y `SaveFileReader.CommandLog` con el aviso `SaveWarning.CommandLogLost`. `SaveCoordinator` no la rellena.

## Criterios de aceptación
- [ ] CA-MON015-1: GIVEN un mundo con órdenes del jugador aplicadas y rechazadas WHEN se guarda y se carga THEN el registro cargado es igual (paso, secuencia, comando y resultado) y el hash del estado no cambia por tener o no registro.
- [ ] CA-MON015-2: la copia del registro se toma en la frontera del paso, en el mismo momento que las secciones del estado; su serialización va fuera del hilo de la simulación (con 005).
- [ ] CA-MON015-3: GIVEN la sección `command-log` dañada THEN la carga entra con el registro vacío y devuelve el aviso `CommandLogLost`; el resto de la partida carga igual.
- [ ] CA-MON015-4: un tipo de orden sin códec hace fallar el guardado nombrando el tipo (la raíz lo evita al montar, 010a).
- [ ] CA-MON015-5: 20.000 órdenes se guardan y cargan (medida de ADR-0012: ≈ 0,5 MB); se anota el tamaño obtenido.

## Notas de implementación
- Revisión r36: ADR-0029 D10 llama a la sección `registro-ordenes`; su nombre vigente es `command-log` (ADR-0026, manifiesto 2026-12-12b, tabla de nombres). La nota en ADR-0029 es de la principal.
- Revisión r36 (CA-2): el registro solo crece, así que la copia en la frontera puede ser el número de entradas (las anteriores no cambian) y la serialización lee hasta ahí fuera del hilo; si `OrderLog` no garantiza que lo anterior no cambia, copia entera. Elegirlo con el test, sin cambiar el formato.
- `OrderLog` necesita poder restaurarse (p. ej. `Restore(IEnumerable<LoggedOrder>)`), sin exponer mutación pública fuera de la carga.
- Revisión de montaje, M-2: el registro usa los códecs de los comandos, que escriben los IDs de texto en línea y sin lista delante (ADR-0012 D1) ni alias (D11); aquí no se cambia el formato (TD-430).
- `[PREGUNTA: aplicada la recomendada: el registro sigue creciendo sin límite en memoria (P7 decide guardarlo entero); si se mide un coste excesivo, deuda con disparador en el soak de 017]`.

## Fuera de alcance
- Repetición de órdenes (`OrderLogReplay` ya existe). Conexión en la raíz al cargar (011).

## Archivos
- src/Simulation/Commands/OrderLog.cs
- src/Simulation/Saving/SaveCoordinator.cs
- src/Simulation/Saving/WorldLoader.cs
- tests/Simulation.Tests/Guardado/CommandLogSectionTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 001, 002 (códecs de los comandos que entran en el registro), 005 (comparte `SaveCoordinator`).
- Desbloquea: 011.
- En paralelo con: 004, 007, 008a.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
