# Historia 031: Las pasarelas en la raíz

> **Épica**: montaje (`production/epics/montaje.md`); la lanza la épica [pasarelas](../../epics/pasarelas.md)
> **Estado**: Partida (2026-12-25) en [031a](historia-031a-las-reglas-de-la-pasarela-en-la-raiz.md) (reglas y obstáculos, MVP) y [031b](historia-031b-las-rutas-de-la-pasarela-en-la-raiz.md) (rutas); no se ejecuta. Sus criterios siguen aquí como referencia
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-031
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 8 y 9 y pasarela; `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 15
**Pruebas**: hidrología CA-19g; caminos CA-53g
**Requisitos**: TR-cam-003, TR-cam-009, TR-cam-011
**ADR**: ADR-0029 (aprobado), D3, D4 y D7; ADR-0012, ADR-0014, ADR-0016 (aprobados)
**Resumen del ADR**: la raíz registra procesos, estados y comandos de cada sistema y solo conecta; lo que aún no tiene sistema tiene un neutro anotado.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-17, `main` en 0db8a3ea)**:
- Nada de `src/Simulation/Session/` construye nada de pasarelas, ni de caminos todavía: `SessionRoads.cs` lo crea [019a](historia-019a-red-y-comandos-de-caminos-en-la-raiz.md) y `SessionRoadPorts.cs`, [019c](historia-019c-uso-barro-rejilla-y-rescate-en-la-raiz.md), que deja la rejilla «sin tableros» (CA-MON019c-5) y la lista «sin corte de pasarela» (CA-MON019c-1).
- Lo que se conecta aquí lo crean las historias de la épica y aún no existe: `FootbridgeRulesFactory` y `RoadObstacles` (029d); `RouteCellSource`, `BuiltDecks` y `RouteGridFactory` (029e); `FootbridgeDeck` y `FootbridgeCutProcess` (018).
- El rescate (caminos 020) no tiene código en `main`; su ficha deja fuera la parte de la pasarela de CA-53g.
**Reglas del manifiesto (esta capa)**:
- Obligatorio: procesos y estados por las listas de registro, con su fase y sus aristas en la lista dorada.
- Prohibido: lógica de la pasarela en `Session/`; dobles en la composición del juego base.

## Criterios de aceptación
- [ ] CA-MON031-1: `GameSession.Build` monta el plano de caminos con las reglas de la pasarela sacadas de `data/` y con el lector de obstáculos real (029d): en un mundo montado por la raíz, una pasarela sobre un acopio a 2,00 m no es construible (`deck_over_stockpile`) y, sin el acopio, sí. La fuente de edificios es el neutro de 029d y queda anotada en `AbsentSystems`.
- [ ] CA-MON031-2: la rejilla de rutas se monta con la fuente real con tableros y altura libre (029e), en lugar de la de 019c: con una pasarela construida, sus celdas de tablero son transitables y la altura libre de debajo sale de `movement.jsonc`; en un mundo cargado, la rejilla y las zonas son iguales a las incrementales.
- [ ] CA-MON031-3: el proceso del corte por agua (018) está en la lista dorada por su ID, con su fase y sus aristas: después de que se publique la lámina del paso y antes de que la rejilla de rutas lea los tramos cortados. Lee el agua montada en 018 de montaje, sin doble.
- [ ] CA-MON031-4 (CA-MON019-7; hidrología CA-19g): GIVEN dos mundos montados por la raíz con la misma semilla y el mismo cauce, uno con una pasarela construida sobre él y otro sin ella, WHEN una crecida sube hasta pasar del tablero y luego baja THEN en cada paso el flujo y la lámina son los mismos en los dos (± ε_v), la cota publicada en las celdas bajo el tablero es la del agua e hidrología no publica ningún estado del tablero; la pasarela pasa a Cortada y vuelve con `histeresis_agua_m`.
- [ ] CA-MON031-5 (caminos CA-53g): GIVEN un colono a rescatar cuyo sitio con salida más cercano está dentro de una pasarela construida WHEN corre `roads.rescue` montado THEN va al siguiente sitio que no lo está. Las posiciones de colonos pueden ser un doble mientras no haya colonos; la pasarela, no.
- [ ] CA-MON031-6: los pilares (029c) y el estado Cortado entran en el hash y en el guardado; guardar con la pasarela Cortada y el agua dentro de la banda de histéresis, cargar y continuar da el mismo hash que sin guardar.

## Hash montado
**Lo cambia a propósito** (entran un proceso y estado nuevos): dos ejecuciones con el mismo hash nuevo y **renovar la línea base con OK del usuario** (017, D18).

## Notas de implementación
- La raíz solo conecta: si falta un `Register`, una declaración de proceso, un estado guardable o un puerto en caminos, se para y se consulta, no se escribe aquí.
- `[PREGUNTA: aplicada la recomendada — el registro va en un archivo propio, SessionFootbridges.cs, para no engordar SessionRoads.cs; la alternativa es añadirlo a SessionRoads.cs]`.
- `[PREGUNTA: aplicada la recomendada — CA-53g se cierra aquí; si el rescate de caminos 020 no excluye ya los tableros a través de la rejilla, el cambio en RescueProcess.cs entra como quinto archivo, con su test antes]`.
- Los archivos están contados sobre lo que dejarán 019a y 019c. Al activar la épica se vuelve a contar contra `main`; con más de 5, se parte antes de implementar.

## Fuera de alcance
- Las reglas, la geometría, la rejilla y el corte en sí (historias de la épica pasarelas). El colono que ya está dentro de una pasarela cuando se corta (rutas). Edificios reales. Vista y render de la pasarela.

## Archivos (5 de producción como mucho)
- src/Simulation/Session/SessionFootbridges.cs (nuevo)
- src/Simulation/Session/SessionRoads.cs (lo crea 019a)
- src/Simulation/Session/SessionRoadPorts.cs (lo crea 019c)
- src/Simulation/Session/AbsentPorts.cs
- src/Simulation/Roads/RescueProcess.cs (lo crea caminos 020; solo si CA-MON031-5 lo pide)
- tests/Simulation.Tests/Session/SessionFootbridgesTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: la épica [pasarelas](../../epics/pasarelas.md) activada y, de ella, caminos [018](../caminos/historia-018-pasarela-tablero-y-paso-cortado.md), [029c](../caminos/historia-029c-pasarela-pilares-en-el-tramo.md), [029d](../caminos/historia-029d-pasarela-reglas-y-obstaculos-del-plano.md), [029e](../caminos/historia-029e-pasarela-fuente-real-de-la-rejilla.md) y [010d](../caminos/historia-010d-pasarela-al-construir.md). De montaje: [019c](historia-019c-uso-barro-rejilla-y-rescate-en-la-raiz.md) (y con ella caminos 020 y 021b). Hecha: 018.
- Desbloquea: el cierre de la épica pasarelas.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash cambia a propósito: renovar la línea base con OK del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
