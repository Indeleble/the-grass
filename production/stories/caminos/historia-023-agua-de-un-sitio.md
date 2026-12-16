# Historia 023: Agua de un sitio

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-023-agua-de-un-sitio
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8 (agua profunda, histéresis, cadencia de lectura de la lámina), «Estados y transiciones» (agua de un sitio) y cadencias
**Pruebas**: `pruebas.md` (en borrador), CA-36, CA-72, CA-74, CA-97
**Requisitos**: TR-cam-001, TR-cam-007
**ADR**: ADR-0014 — Rutas (aprobado), D3 (listas de cambios); ADR-0010 (aprobado), P8 (cadencia de la lámina); ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: caminos lee la lámina cada `cadencia_lamina_caminos_pasos` pasos y publica a rutas solo los sitios que cambian de banda; el estado de agua de cada sitio es de caminos y se guarda.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: umbrales en milímetros enteros; sitios en orden de celda.
- Prohibido: que hidrología guarde el estado de un sitio de caminos; publicar la lámina entera.
- Límite: proporcional a los sitios que cambian de banda.

## Criterios de aceptación
- [x] CA-74: un sitio fuera de las pasarelas con agua que sube a 0,55 m, baja a 0,48 m y después a 0,45 m (`profundidad_vadeable_max_m` 0,5, `histeresis_agua_m` 0,05) pasa a intransitable, sigue intransitable y vuelve a transitable.
- [x] CA-36: un camino construido sobre un terraplén por el que pasa agua por encima de `profundidad_vadeable_max_m` tiene esos pasos intransitables mientras dure, y el tramo no cambia de estado.
- [x] CA-97: con `cadencia_lamina_caminos_pasos` = 15 y un sitio que cruza el umbral en el paso 7, caminos lo detecta en la lectura del paso 15, publica solo la lista de sitios que cambian de banda y no publica nada en las lecturas sin cambios.
- [x] CA-72: un camino que sigue el terreno por sitios con agua más profunda que `profundidad_vadeable_max_m` es construible; el plano lleva la nota «intransitable ahora» (dato, no motivo bloqueante).
- [x] El estado de agua de cada sitio es disperso (solo los sitios intransitables) y su exportación canónica es la misma en dos ejecuciones.

## Notas de implementación
- La lámina llega por un puerto de lectura de hidrología (`IWaterDepthReader` o el contrato de `hidrologia/historia-002`, si ya existe): doble en los tests.
- `cadencia_lamina_caminos_pasos` vive en `data/agua/` (ADR-0010; dueño hidrología, `hidrologia/historia-011`). Aquí solo se lee: hasta que exista se recibe como argumento.
- La espera bajo agua de una obra (la otra mitad de CA-97) sigue leyendo la lámina en cada paso: es de obras y terraformación 017, no de aquí.
- El proceso es de la fase 2, antes del rescate y del corte de la pasarela; declara su `ProcessDeclaration` y el registro real es de ADR-0029.
- Los sitios que cambian entran en las listas de la rejilla de rutas (016).

## Desviaciones y decisiones aplicadas
- `[PREGUNTA: aplicada la recomendada]` Puerto `IWaterDepthPort`: `CellsDeeperThan(depthMm)` (celdas más hondas que el umbral, en orden de celda) y `DepthMm(cell)`; hidrología lo implementa mantenido por cambios, sin entregar la lámina entera. El proceso `roads.site_water` (fase 2, después de `water.publish`, antes de `roads.route_grid`) lee los intransitables y las hondas, nunca el mapa.
- La cadencia (`cadence`), la histéresis y `RoadWadingRule` se reciben como argumentos; sus valores de `data/` los carga quien monte la raíz (019/ADR-0029). `SiteWaterState.ChangedThisStep` es la lista que la rejilla de rutas ha de sumar a sus celdas sucias (`IRouteDirtyCells`), cosa del montaje; `RouteGrid.cs` no cambió.
- CA-72: nota `impassable_now` (parámetros: tramo del plano y profundidad en mm) en tramos que no son pasarela, cuando el agua de hoy supera `max_wadeable_depth_m`; no entra en la huella ni es motivo. Para ello `IRoadRulesReader` gana `Wading` (nulo por defecto: sin él el plano no dice nada del agua). El código de la nota va al glosario (principal).
- CA-36: el estado de agua es de los sitios; el tramo no cambia de estado (test con un tramo Construido).

## Fuera de alcance
- La pasarela (018): su umbral es la cota del tablero, no la profundidad.
- Avisos de corte y de islas (épica de avisos).

## Archivos
- src/Simulation/Roads/SiteWaterState.cs
- src/Simulation/Roads/SiteWaterProcess.cs
- src/Simulation/Roads/IWaterDepthPort.cs
- src/Simulation/Roads/RouteGrid.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- tests/Simulation.Tests/Roads/SiteWaterTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story): commit de test sin implementación, no compilaba (sin `IWaterDepthPort`, `SiteWaterState`, `SiteWaterProcess`, `CellDepth`).
**Verde final** (lo rellena /dev-story): rápidas 7796 (Simulation) en verde; `dotnet format` sin cambios. Caminos no tiene pruebas lentas. Sin soak (aún sin línea base).

## Dependencias
- Depende de: production/stories/caminos/historia-003-la-red-como-estado.md; historia-013-transitabilidad-del-paso.md; historia-016-rejilla-de-rutas.md
- Desbloquea: historias 019 (bandas de agua reales) y 021 (guardado del agua de cada sitio) de esta épica

## Revisión de código
Fecha: 2026-12-15 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `IWaterDepthPort`, `SiteWaterState`, `SiteWaterProcess`, `RoadPlan`, `RoadPlanEvaluator` (revisión de la propia sesión)
1. `ChangedThisStep` guarda la lista en estado no hasheado y se vacía al empezar cada paso — Consecuencia: ninguna si la rejilla corre el mismo paso (orden declarado) — Propuesta: sin cambio.
2. `Impassable()` copia los sitios bloqueados en cada lectura — Consecuencia: coste proporcional a los bloqueados, dentro del límite del manifiesto — Propuesta: sin cambio.
3. La cadencia se valida en cada `Run` — Consecuencia: ninguna — Propuesta: moverla al constructor cuando el montaje (019) cargue el dato.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
