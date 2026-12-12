# Historia 010b: SimCli monta con la raíz, con semilla, azar y cabecera completa

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-montaje-010b
> **Sesión**: **admin** (toca `tools/SimCli`)
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: transversal; `.claude/rules/tests.md` (SimCli escribe hash del estado, de `data/` y mods)
**Requisitos**: TR-tiempo-006
**ADR**: ADR-0029 (aprobado), D1, D7 (cabecera con sistemas ausentes) y D10 historia 10 (parte SimCli); criterio 1
**Resumen del ADR**: SimCli llama a la lista del juego base y a la raíz y elige el ejecutor en línea; no construye nada más. Escribe en su cabecera los sistemas ausentes y los mods cargados.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: tools/SimCli
**APIs de Godot**: Ninguna
**Resuelve**: C1 (parte SimCli), M2; criterio 1 de ADR-0029
**Comprobado en el código (2026-12-12)**: `Program.Run` construye `CommandTypeRegistry`, `CommandQueue`, `SimulationStep` y `SimulationWorld` (`Program.cs:65-70`); `--seed` no alimenta nada; `RunReport.cs:25` escribe siempre «none» como mods.

## Criterios de aceptación
- [ ] CA-MON010b-1: `Program.cs` solo llama a `BaseGameContent.Load` y `GameSession.Build` y crea `InlineSimulationRunner`; no construye colas, registros, pasos ni mundos.
- [ ] CA-MON010b-2 (criterio 1 de ADR-0029): test de arquitectura que comprueba que `CommandQueue`, `SimulationStep` y `SimulationWorld` solo se construyen en `src/Simulation/Session/` dentro de `src` y `tools` (los tests quedan fuera).
- [ ] CA-MON010b-3: `--seed` llega a la raíz: `--seed 1 --days 3` dos veces da el mismo hash; `--seed 2`, otro.
- [ ] CA-MON010b-4: la cabecera escribe hash de `data/`, semilla, mods cargados (de la raíz) y la lista de sistemas ausentes en orden fijo.
- [ ] CA-MON010b-5: los fallos de mods del destino de D6 salen en el informe. Como SimCli corre con cero mods en el MVP, se prueba sobre `RunReport` con un destino de fallos con dos entradas (mod y día, en orden de llegada); con cero fallos la línea dice «none».
- [ ] CA-MON010b-6 (revisión r36): `--seed 1` y `--seed 2` dan hashes distintos (lo que 010a no puede exigir sin terreno distinto); el test de arquitectura de CA-2 falla hoy por `tools/SimCli/Program.cs:62-63` (fallo inicial esperado).

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: mientras no esté el orquestador (estado-de-la-partida 004), SimCli obtiene el terreno con `MapGenerator` y la semilla antes de llamar a la raíz; cuando exista, crea por el orquestador (011)]`.
- Revisión r36: ese camino provisional del terreno lo repite 013 en `Game`. Para no tener dos montajes del terreno (ADR-0029 descarta «dos raíces»), se escribe una sola vez en `src/Simulation/Session/` (p. ej. un método de la raíz o de la petición que genera el terreno con la semilla) y SimCli y `Game` lo llaman; desaparece cuando exista el orquestador. Si eso añade un archivo de `src`, sigue dentro del límite (3 de 6). Ver la decisión D-2 del informe `production/informes/revisiones/historias-montaje-raiz-2026-12-12.md`.

## Fuera de alcance
- Guardar desde SimCli (guardado-y-carga 015). Línea base (017).

## Archivos
- tools/SimCli/Program.cs
- tools/SimCli/RunReport.cs
- tests/Simulation.Tests/Architecture/SingleCompositionRootTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; salida de SimCli `--seed 1 --days 3` dos veces con el mismo hash.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 004, 010a.
- Desbloquea: 017.
- En paralelo con: 011, 013, 014.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (La línea base nace en 017.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
