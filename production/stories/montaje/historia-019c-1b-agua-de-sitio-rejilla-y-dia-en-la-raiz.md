# Historia 019c-1b: Agua de cada sitio, rejilla de rutas y cierre del día de los caminos, en la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Bloqueada (espera a 019c-1a, 019b y la cadencia en datos 035). /story-readiness del 2026-12-18 contra `main` en 10f30d6c: el recuento de archivos queda **provisional (5)**: se repasa al llegar su turno, porque nada produce hoy las «celdas sucias» (ver PREGUNTA)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-019c-1b
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: segunda parte de la [019c-1](historia-019c-1-uso-barro-agua-de-sitio-y-rejilla-en-la-raiz.md).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8
**Requisitos**: TR-cam-003, TR-cam-009, TR-cam-011
**ADR**: ADR-0029 (aprobado), D3, D4 y D7; ADR-0002 D4, ADR-0012, ADR-0014 (aprobados)
**Resumen del ADR**: la raíz registra procesos y estados de cada sistema; una arista con un proceso que no existe es un error al montar.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`, `src/Simulation/Roads/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-18, `main` en 10f30d6c)**: `DailyRoadsProcess`, `RouteGridProcess` y `SiteWaterProcess` existen; `IWaterDepthPort`, `IRouteCellSource` e `IRouteDirtyCells` no tienen implementación de producción. **`RouteGridProcess.cs:24-25` declara aristas con `roads.underwater`, `logistics.posts`, `worksites.posts` y `settler_transport.step`, que no existen en ningún sitio**; `ProcessSchedule` lanza al registrarlo tal cual. Existen `water.publish`, `needs.step` y `work.assign` (este, como neutro en `AbsentProcesses.cs`). `SiteWaterProcess` declara `roads.route_grid` como sucesor: **no se puede registrar sin la rejilla**, por eso van juntos.

## Criterios de aceptación
- [ ] CA-MON019c1b-1: `roads.route_grid` declara aristas solo con procesos registrados: después de `water.publish` y antes de `work.assign` y de `needs.step`. Un test monta la partida y `Build` no lanza.
- [ ] CA-MON019c1b-2: `roads.daily`, `roads.route_grid` y `roads.site_water` están en la lista dorada por su ID, con su fase y sus aristas. Sin corte de pasarela.
- [ ] CA-MON019c1b-3: el agua de cada sitio, `RouteGridStep` y `DailyChangeStep` entran en el hash y en el guardado (021b); guardar, cargar y continuar da el mismo hash.
- [ ] CA-MON019c1b-4: el agua de cada sitio lee la lámina montada en 018 con la cadencia de la 035: con agua sembrada por encima del umbral en una celda, ese sitio queda como dice caminos 023.
- [ ] CA-MON019c1b-5: la rejilla lee terreno, red y agua reales, sin tableros: un tramo que pasa a `Built` (019b) cambia el coste de paso de sus celdas, y en un mundo cargado la rejilla es igual a la incremental.
- [ ] CA-MON019c1b-8 (revisión de calidad 024e, 2027-01-02): la rejilla montada lee también las paredes de roca (`IWallFaces`): una pared de roca corta el paso igual que un muro.
- [ ] CA-MON019c1b-6: `roads.daily` cierra el día del uso y del barro (019c-1a) y los costes diarios de la pasabilidad.
- [ ] CA-MON019c1b-7 (hallazgo 6 de la revisión r768 de hidrología 032b, 2026-12-24): con el suelo montado (hidrología 033a), el factor de infiltración de cada celda (`RoadInfiltration`, caminos 015) llega a la gemela como `InfiltrationConditions.RoadFactorQ16`, en la tormenta y en la lámina, y se renueva cuando cambia la red o el uso. Test sobre la raíz real: con la misma lluvia, una celda con camino construido infiltra menos que su vecina igual sin camino; sin caminos, el agua es idéntica a la de antes.

## Hash montado
**Lo cambia a propósito** (entran estados y secciones nuevas). Dos ejecuciones con el mismo hash nuevo; **la línea base se renueva con OK del usuario** (D18). Soak corto de 10 días, una vez para la tanda (ver 019c-1a).

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada — las aristas van solo a procesos que existan hoy; logistics.posts, worksites.posts y settler_transport.step entran con la historia que cree cada proceso, y roads.underwater se quita porque ningún proceso lleva ese ID (el agua de sitio es roads.site_water y ya va antes de la rejilla desde su descriptor). La alternativa es crear procesos neutros con esos IDs, que mete en la lista dorada procesos vacíos de sistemas sin código]`.
- `[PREGUNTA: aplicada la recomendada — la rejilla se alimenta de las «celdas sucias» del paso (`IRouteDirtyCells`), y hoy ni terreno, ni muros, ni huellas, ni la banda de agua, ni los tramos de la red publican qué celdas cambiaron. Primera opción: el adaptador las deduce comparando las versiones por trozo que ya existen y rehace el trozo entero (más trabajo por paso, sin tocar a nadie); si al empezar eso no cabe en el presupuesto del paso o exige un archivo de terraformación o de agua, se para y la principal parte la historia: «alimentador de celdas sucias» sería la 019c-1c]`.
- `IRouteCellSource` lee por celda: ocupación, banda de agua, barro (019c-1a), `IsBuiltRoad` y factores de superficie y vegetación. Sin pasarelas (`UnderDeckRule` nula).
- Los adaptadores van en `SessionRoadRoutes.cs`; las reglas del vadeo, la rejilla y el coste de paso, en `SessionRoadGround.cs` (de 019c-1a).
- Si la carga necesita registrar otra tabla en `SessionLoad.Register`, o sale cualquier otro archivo, se para y se consulta.

- **CA-7 no cabe en los 5 archivos de abajo**: añade la entrada del paso y el subpaso (`WaterStepInput.cs`, `SoilStep.cs`) y quien la rellena. Al repasar el recuento, cuando llegue el turno de esta historia, la principal lo separa en una historia propia (019c-1d); hasta entonces su sitio es este.

## Fuera de alcance
- Rescate (019c-2). Rutas y colonos andando. Pasarelas. Vista de caminos, del uso o del barro.

## Archivos (5 de producción, provisional)
- src/Simulation/Roads/RouteGridProcess.cs (quita las aristas inexistentes)
- src/Simulation/Session/SessionRoadRoutes.cs (nuevo: fuente de celdas, celdas sucias y agua de sitio)
- src/Simulation/Session/SessionRoadGround.cs (de 019c-1a: reglas de vadeo, rejilla y coste)
- src/Simulation/Session/SessionRoads.cs
- src/Simulation/Session/SessionPorts.cs
- tests/Simulation.Tests/Session/SessionRoadRoutesTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [019c-1a](historia-019c-1a-uso-y-barro-en-la-raiz.md), [019b](historia-019b-obra-de-caminos-hasta-construido.md) (el tramo `Built` que cambia el coste; a su vez espera a la 019a-2) y [035](historia-035-cadencia-de-la-lamina-de-caminos-en-datos.md). El CA-7, además, de hidrología 033a. Hechas: 018, 021b (al integrar). **No** espera a caminos 020.
- Desbloquea: [019c-2](historia-019c-2-rescate-en-la-raiz.md). Fuera de la ruta crítica hacia ver un camino construido.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash cambia a propósito: renovar la línea base con OK del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
