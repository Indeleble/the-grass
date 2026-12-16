# Historia 012: `tools/SimCli` mínimo

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: main (sesión admin del 2026-12-11)
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 10
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterio 1 de ADR-0002
**Requisitos**: TR-determinismo-006
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D7, D11; ADR-0007; ADR-0009 D7; ADR-0011
**Resumen del ADR**: SimCli corre sin ventana con el ejecutor en línea e imprime hash total y por sistema, hash de `data/`, mods, sucesos de aviso y contadores de rechazos.
**Versión del ADR**: ADR-0002 2026-12-01
**Ensamblado**: tools
**APIs de Godot**: Ninguna
**Reglas del manifiesto (tools/SimCli)**:
- Obligatorio: ejecutor en línea, mismo código de paso que el juego; imprime hashes, hash de `data/`, mods y contadores; admite hash en cada paso; prepara la semilla igual que `Game`.
- Prohibido: Godot y `WaterGpu`.
- Límite: sin presupuesto aprobado.

## Criterios de aceptación
- [x] CA-B012-1: `SimCli --seed 1 --days 2` dos veces, en procesos distintos, imprime los mismos hashes a mitad y a final de cada día, el hash de `data/` y la lista de mods (vacía). — `Run_SameSeedInTwoProcesses_...`, `Run_TwoDays_...`
- [x] CA-B012-2: con `--hash-each-step` y `--per-system` imprime además esos hashes; imprime los contadores de rechazos (y los sucesos de aviso cuando existan). — `Run_HashEachStep_...`, `Run_PerSystem_...`, `Run_WithNoCommandRejected_...` (sin sistemas, la lista siempre está vacía)
- [x] CA-B012-3 (parseo): `--days` no entero o ≤ 0, `--seed` ausente, argumento desconocido o repetido → mensaje que lo nombra y código de salida distinto de 0; datos no válidos → lista de errores y código distinto de 0. — `Run_BadArguments_...`, `Run_DataThatIsNotValid_...`
- [x] Rendimiento: imprime el tiempo total y por paso, fuera de las líneas que se comparan. — `Run_AnyRun_PrintsTheTimeInTimingLines`

## Notas de implementación
- La semilla es un texto que `Simulation` no normaliza. Mientras no exista `Presentation` con el recorte y la normalización NFC, SimCli pasa el argumento tal cual y solo admite ASCII sin espacios. (confirmado por el usuario, 2026-12-05: se enlaza el normalizador compartido cuando exista)
- Sin sistemas reales todavía: el mundo es el reloj, la cola y los datos cargados.
- Deuda a resolver aquí, por ser quien compone el primer mundo real (origen: historia 011):
  - TD-331: un sistema que no se pase a `SimulationWorld` queda fuera del hash sin error.
  - TD-332: la semilla y `world_step_s` no entran en el hash ni están en la lista de ADR-0002 D11. Cambiar la lista del ADR requiere aprobación.

## Fuera de alcance
- Agua, mods reales, generación.

## Archivos
- tools/SimCli/SimCli.csproj
- tools/SimCli/Program.cs
- tools/SimCli/SimCliOptions.cs
- tools/SimCli/RunReport.cs
- TheGrass.sln
- tests/Simulation.Tests/SimCli/SimCliProcessTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit que lanza el proceso, escrito antes que la implementación y en verde; /soak-test.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~SimCliProcessTests"` con `Program.Main` en `NotImplementedException`: `Con error: 26, Superado: 0, Total: 26`. SimCli no imprime nada, p. ej. `Run_HashEachStep_PrintsOneHashPerStep: Expected: 2520 · Actual: 0` y `Run_PerSystem_...: Actual: []`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~SimCliProcessTests"` → 26 pasan, 0 fallan; build sin warnings y `dotnet format --verify-no-changes` en los archivos nuevos. La batería completa se pasa una vez al final de la sesión (con la historia 010 de entidades, que anota su resultado).

**Soak** (commit `66a914c8`, sin línea base: no se crea sin OK del usuario, así que el veredicto de `/soak-test` es `NOT ASSESSED` por línea base): semilla 1, 360 días, `--per-system`, dos ejecuciones con salida idéntica (SHA-256 `e98fc9ca79f6…`, sin las líneas `timing`). `data_hash 56a8af2a28b70ffad77d7a53b3aedc96088366db7bb01b6c5495dc6b74b77ec9`, mods ninguno, rechazos ninguno; hash final `f47126de1a814a3f` (paso 518040), 1,1 s, 2,16 µs/paso (4,57 µs/paso a 36 días, con el arranque pesando más: sin deriva al alza). SimCli no imprime memoria.

**Desviaciones**
- En `main`, sin rama de historia (sesión admin).
- El orden de compilación (SimCli antes que sus tests) se declara como dependencia de proyecto en `TheGrass.sln`; no se toca `Simulation.Tests.csproj`.
- La nota «solo admite ASCII sin espacios» queda sin efecto: `SeedText` ya existe y se enlaza, como confirmó el usuario.

**Decisiones propias**
- Opción `--data <carpeta>` (por defecto `data`, relativa al directorio actual). `[PREGUNTA: aplicada la recomendada]` Hace falta para el criterio de datos no válidos.
- Opción `--help`. `[PREGUNTA: aplicada la recomendada]` (`/soak-test` la pide).
- `--days n` corre hasta que se cierra el día n (el primero, desde las 06:00, es más corto). `[PREGUNTA: aplicada la recomendada]`
- Las franjas del día no están en `data/`: SimCli toma cada minuto como límite y no comprueba esa regla del horario. `[PREGUNTA: aplicada la recomendada, no copiar en el código los límites propuestos]`
- Códigos de salida: 2 uso, 1 datos.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión; fases de Godot N/A) · Archivos: tools/SimCli/*, TheGrass.sln, SimCliProcessTests.cs
1. La lista de bindings del juego base está repetida en `SimCli` y en `DataFolderTests` — Consecuencia: un archivo nuevo de `data/` obliga a tocar las dos; si falta en SimCli, su test falla — Propuesta: deuda (disparador: la composición de `Game` que cargue todo `data/`: composición única en `Content`).
2. SimCli no comprueba que sueño y trabajo caigan en límites de franja — Consecuencia: un horario de mod mal puesto pasaría en SimCli — Propuesta: deuda (disparador: la historia que ponga las franjas en `data/game/time`).
3. TD-331 sigue abierta: aún no hay sistemas que componer — Consecuencia: el primero que se añada podría quedar fuera del hash — Propuesta: deuda (disparador: la primera historia que añada un sistema al mundo de SimCli).
4. TD-332 no se toca (cambiar ADR-0002 D11 pide aprobación) — Consecuencia: dos semillas sin sistemas dan los mismos hashes; SimCli imprime `world_seed` aparte — Propuesta: deuda (como está).
5. SimCli no imprime memoria, que `/soak-test` mide — Consecuencia: las fugas solo se ven en los tests de soak — Propuesta: deuda (disparador: el primer sistema real en SimCli).
6. TD-333 se puede cerrar: SimCli no activa `InvariantGlobalization` y `Run_SeedWithOuterSpacesAndDecomposedLetters_...` lo cubre en un proceso de SimCli — Consecuencia: ninguna — Propuesta: cerrar TD-333 para SimCli (queda `Game`).

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-011-hash-del-mundo-y-ejecutor-en-linea.md; historia-004-datos-de-tiempo-del-mundo.md; production/stories/registro-de-contenido/historia-002-hash-del-contenido.md
- Condición previa (permiso del usuario, no concedido): crear el proyecto nuevo `tools/SimCli` y la carpeta `tests/Simulation.Tests/SimCli/`.
- Desbloquea: /soak-test en todas las épicas; historia 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
