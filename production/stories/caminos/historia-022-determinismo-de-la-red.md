# Historia 022: Determinismo de la red

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista (2027-01-01: 021a y montaje 019b Hechas)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-022-determinismo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 14
**Pruebas**: `pruebas.md` (en borrador), CA-56
**Requisitos**: TR-cam-011
**ADR**: ADR-0002 — Bucle y determinismo (aprobado); ADR-0029 (aprobado); ADR-0003 D7 (aprobado: huella del plano)
**Resumen del ADR**: mismo hash con la misma semilla y órdenes.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: tests
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-16)**: SimCli no lee ficheros de comandos. `BuildRoadHandler.Validate` evalúa el plano otra vez contra el estado y rechaza con `ResultChanged` si la `PlanFingerprint` del comando no coincide: un fichero fijo no puede traer la huella escrita a mano.
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comandos desde un fichero fijo en `tests/`.
- Prohibido: azar sin semilla.
- Límite: percentil 95 del último trimestre ≤ 1,2 veces el del primero.

## Criterios de aceptación
- [ ] CA-56: semillas 1, 42 y 1000, 365 días, dos veces: mismo hash; memoria del día 365 ≤ 1,1 veces la del 30.
- [ ] CA-C022-2: ningún `roads.build` del fichero se rechaza, y al final hay al menos un tramo `Built` cuyo encargo tenía un desmonte y otro cuyo encargo tenía un relleno (sin esto, el mismo hash podría ser el de una red vacía).

## Hash montado
No lo cambia (solo tests). El soak se compara con la línea base renovada tras montaje 019b.

## Notas de implementación
- El registro de caminos en la raíz es de [montaje 019a](../montaje/historia-019a-red-y-comandos-de-caminos-en-la-raiz.md) y [019b](../montaje/historia-019b-obra-de-caminos-hasta-construido.md). Esta historia **no** amplía la raíz ni SimCli.
- **Cómo corre:** un arnés xUnit monta con `GameSession.Build`, envía los comandos por `PlayerInbox` y avanza los días. Es el mismo arnés que [terraformación 023](../terraformacion/historia-023-determinismo-y-soak.md): la que se haga segunda lo reutiliza. `[PREGUNTA: aplicada la recomendada — arnés en xUnit; la alternativa es añadir --commands a SimCli, historia admin aparte]`
- **Huella del plano:** el fichero fijo guarda solo lo que dibuja el jugador (puntos, primitivas, ancho, tipo, modos) y el paso en que se envía. El arnés, parado el mundo en la frontera de ese paso, evalúa el plano con `RoadPlanEvaluator` sobre los lectores del estado montado (`RoadStateReaders`), toma `PlanEvaluation.Fingerprint()` y compone el comando con `BuildRoads.CommandOf`, igual que hará la herramienta. Los planos del fichero se separan en el tiempo de modo que ninguno se evalúe con otro `roads.build` pendiente. `[PREGUNTA: aplicada la recomendada — huella calculada por el arnés al enviar; descartadas: grabar la huella en el fichero (se rompe con cualquier cambio de datos) y un comando sin huella solo para tests (ADR-0003 D7)]`
- Si el arnés necesita llegar a los lectores montados, lo hace por miembros `internal` de `GameSession` (los tests ya ven lo interno). Si no los hay, se para y se consulta.

## Fuera de alcance
- Línea base general del soak (permiso del usuario). Ficheros de comandos en SimCli.

## Archivos (0 de producción)
- tests/Simulation.Tests/Roads/road-commands.json (nuevo)
- tests/Simulation.Tests/Roads/RoadsDeterminismTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit (con `[Trait("Category", "Slow")]` si pasa de 10 s) y /soak-test anotado.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [021a](historia-021a-guardado-de-la-red.md) y [montaje 019b](../montaje/historia-019b-obra-de-caminos-hasta-construido.md) (con ella, 019a, 020a y 020b). No espera a la 021b ni a montaje 019c. Hecha: `bucle-y-hash` 012.
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
