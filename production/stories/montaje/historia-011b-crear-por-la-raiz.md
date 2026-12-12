# Historia 011b: Crear por la raíz: entrega, registro de órdenes y auditoría

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Bloqueada — espera a 023 (y con ella a estado-de-la-partida 004) y a 015
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: la que asigne la principal
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
Sale de partir la [011](historia-011-crear-y-cargar-por-la-raiz.md), que entregó la carga. Aquí va lo que necesita la creación y el registro de órdenes. Los criterios conservan su identificador de la 011.
**Especificación**: `docs/10-sistemas/partida/guardado` e `inicio-y-fin` (aprobadas)
**Requisitos**: TR-guardado-002, TR-partida-002, TR-tiempo-006
**ADR**: ADR-0029 (aprobado), D2, D9, D10 historia 11; ADR-0012 (aprobado), D2, D13, P7; ADR-0024 (aprobado), D1–D5
**Resumen del ADR**: crear = el orquestador de ADR-0024 llena el mundo montado por la raíz; la entrega (pausa a 1x, primera publicación completa con `StandAt`) es de ADR-0024 D5. La raíz conecta el registro de órdenes.
**Versión del ADR**: ADR-0029 2026-12-12 · ADR-0012 2026-12-02 · ADR-0024 (vigente)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: TD-359 (parte: `StandAt` al crear)
**Comprobado en el código (2026-12-12)**: `GameSession.Deliver` y `SessionLoad.Load` existen (011). El orquestador no existe (estado-de-la-partida 004) y el registro de órdenes no está en el guardado (015).

## Criterios de aceptación
- [ ] CA-MON011-4 (parte de crear): GIVEN una partida creada por el orquestador sobre la raíz THEN termina con `StandAt` y una publicación completa; al guardarla en ese paso y cargarla, las dos publicaciones son iguales canal a canal (`TerrainPublisher`, `SettlerPublication`, `GameStateChannel`): mismas filas y mismas versiones por trozo.
- [ ] CA-MON011-5: el registro de órdenes tras cargar es igual al de antes de guardar, y una orden dada después se añade detrás.
- [ ] CA-MON011-7 (revisión de montaje, M-3): crear la partida por el orquestador y dar un paso da cero violaciones de `resources.audit`, también con existencias iniciales. Entran por `resources.enter` o, si el orquestador las pone directamente, se llama a `Restart` de la cuenta al terminar la creación.
- [ ] Continuidad (criterio 4 de ADR-0029, sobre una partida creada): N días seguidos dan el mismo hash que N/2 + guardar + cargar + N/2.

## Notas de implementación
- La entrega al crear usa `GameSession.Deliver`, la misma que la carga: no se escribe otra.
- Si hay que llamar a `Restart` de la cuenta, la llamada va en el orquestador (estado-de-la-partida 004) o en `GameSession`; si cae en un archivo del orquestador, se añade a la lista de archivos.
- «Mismas versiones por trozo» sobre un terreno editado depende de rejilla-del-terreno 012; en una partida recién creada son 0 en los dos lados y no la necesita.
- Si 023 o 015 ya dejan cumplido un criterio, aquí solo queda su test.

## Fuera de alcance
- La carga (011). `Game` (013). Fundadores (ADR-0024, espera a D7). Versiones por trozo guardadas (rejilla-del-terreno 012).

## Archivos
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionLoad.cs (conexión del registro de órdenes, si 015 no la deja hecha)
- tests: `Session/SessionCreationTests.cs` (nuevo), `Session/SessionContinuityTests.cs`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 005, 010a, 011, 015, 023.
- Conflictos: `GameSession.cs` con 010b, 013, 014 y 018 a 020; no a la vez.
- Desbloquea: Ninguna.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (La línea base nace en 017.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
