# Historia 010: Confirmar y construir en modo de validación

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Bloqueada (2026-12-14: no está lista contra `main` y pasa de 6 archivos; ver «Comprobación de preparación»)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/caminos-010-confirmar-y-construir
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Comprobación de preparación (2026-12-14, sesión r131-caminos)
Veredicto: **BLOCKED**. No se ha escrito código ni tests.

**Qué falta en `main`**
1. **Pasarelas en el plano.** La 017 no está implementada (tampoco 018 ni 024) y `RoadPlanSection` no distingue una pasarela. CA-40e, CA-40f, CA-41 y los casos de pasarela de CA-64 y CA-70 no se pueden cumplir. La historia no declara esa dependencia. La madera solo la gastan las pasarelas: hoy no hay nada que reservar.
2. **Cancelar el encargo.** `IRoadWorkOrders` solo tiene `Evaluate` y `Create`. CA-54 y `roads.cancel` necesitan que terraformación ofrezca cancelar (y que caminos pueda leer el estado del encargo para CA-21), en `src/Simulation/World/Terraforming/`.
3. **Costes del plano.** El evaluador no publica ninguno (009, desviación) ni las cotas por celda que pide el encargo: el alzado es interno. El trabajo de terraformación sale de `Evaluate`, que está en un puerto de escritura; la vista previa solo puede recibir lectores (ADR-0016, D8). Hace falta una interfaz de lectura.
4. **La red no se puede leer.** `RoadNetwork` no implementa `IRoadNetworkReader` (faltan `Axis` y `SectionsNear`) y nada implementa `IRoadFootprintReader`.
5. **La partida no monta** terraformación ni caminos (`SessionStates`), así que `roads.build` no puede llegar a la raíz de composición. La historia ya lo deja fuera.

**Tamaño.** Además de los 6 archivos de la lista hacen falta, al menos, `RoadPlanEvaluator.cs`, `RoadPlan.cs`, `TerrainFollowingProfile.cs`, el lector de huellas, el avance de la obra y `RoadWorkOrders.cs`: unos 12.

**Partición propuesta** `[PREGUNTA]`
| Orden | Parte | Criterios | Archivos |
|---|---|---|---|
| 1 | **010a, el plano publica cotas y costes** (superficie por tramo, plataformas, trabajo de superficie y de terraformación; sin pasarelas) | costes de 009; CA-96 en la parte de cotas | `RoadPlan.cs`, `RoadPlanEvaluator.cs`, `TerrainFollowingProfile.cs`, `RoadPlanSurface.cs` (nuevo), interfaz de lectura de movimientos de tierra (nuevo) |
| 1 | **Terraformación: cancelar y leer el encargo de un camino** (puede ir en paralelo con 010a) | base de CA-54 y CA-21 | `World/Terraforming/RoadWorkOrders.cs` |
| 2 | **010b, `roads.build`** (comando, códec, huella, `Clamped`, `IsConfirmable`, un encargo por tramo, la red como lector) | 1.º, 2.º, CA-96, CA-64 y CA-70 sin pasarela | `BuildRoadCommands.cs`, `BuildRoadCodecs.cs`, `BuildRoadHandler.cs`, `RoadTerraformingRequest.cs`, `RoadNetwork.cs` |
| 3 | **010c, obra en modo de validación y cancelar** (incluye esperar al tramo anterior: revisión de terraformación 014a-1, punto 3) | CA-21, CA-22, CA-54 | `CancelRoadHandler.cs`, avance de la obra, lector de huellas, puerto de plantas con su doble |
| Tras 017, 024 y 018 | **Pasarela al construir** (madera publicada y reservada) | CA-40e, CA-40f, CA-41, pasarela de CA-64 y CA-70 | por detallar |
| Aparte | **Montaje de caminos en la partida** (`SessionRoads.cs`), tras integrar o descartar `sesion/r113-montaje` | — | por detallar |

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 6
**Pruebas**: `pruebas.md` (en borrador), CA-21, CA-22, CA-40e, CA-40f, CA-41, CA-54, CA-64, CA-70; y CA-96 de `mundo/terraformacion/pruebas.md` (plataforma de la unión, que construye terraformación 014a-2)
**Requisitos**: TR-cam-008, TR-trazado-010
**ADR**: ADR-0003 — Comandos (aprobado), D6, D7; ADR-0016 (aprobado); ADR-0029 — raíz de composición (**sin escribir**; sesión r8-adr-raiz)
**Resumen del ADR**: el plano viaja como comando con huella de confirmación; el manejador vuelve a evaluar.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comando con códec; IDs en inglés.
- Prohibido: aplicar un plano con huella distinta.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] El comando `roads.build` crea nodos y tramos confirmados; un plano no construible o con huella vieja se rechaza con su motivo.
- [ ] Cada tramo que ajusta el terreno pide su encargo a terraformación por el puerto de la historia 014a-1 de terraformación (grupo del camino y superficie objetivo; la plataforma de la unión, por la 014a-2). **No hay rechazo provisional** de los trazados que ajustan el terreno (decisión D3 del usuario, 2026-12-12).
- [ ] CA-21: en modo de validación, en cada tramo su encargo de terraformación termina antes que la superficie.
- [ ] CA-22: se retiran las plantas fuera de la huella de la terraformación y suman `horas_retirar_planta` (la planta deja su producto por un puerto: doble mientras no haya vegetación).
- [ ] CA-96 (terraformación): la plataforma de una unión en ladera de 10° es horizontal de lado y baja 10° en el sentido de la ladera.
- [ ] CA-40e, CA-40f y CA-41: una pasarela con accesos de rasante fija es construible sin avisos, el plano muestra la terraformación de los accesos con su coste y bajo el tablero no hay encargo ni cambio de terreno.
- [ ] CA-64 y CA-70: los caminos con terraplén o corte en el cauce, la pasarela sobre el cauce seco y el que sigue el terreno por el lecho son construibles y sin aviso.
- [ ] CA-54: cancelar un plano sin empezar no deja nada; empezado, lo hecho se queda (con un tramo de terraformación terminado como doble de «empezado»).

## Notas de implementación
- Ver TD-402 y TD-408 sobre comandos sin códec antes de registrar el comando.
- `[PREGUNTA: aplicada la recomendada]` Sin `construccion/obras`, la obra es instantánea (modo de validación del ciclo 7).
- `[PREGUNTA: aplicada la recomendada]` Antes de que existan los acopios y las reservas de terraformación (010 y 011), un tramo de relleno que no cubre la tierra de su propio camino (CA-50b) queda «esperando tierra» (regla 4 de terraformación), no rechazado. Así el primer hito no necesita terraformación 010 ni 011.
- `BuildRoadCommands.cs` declara `roads.build` y `roads.cancel` y su método `Register(CommandTypeRegistry)`, como `Resources/ResourceCommands.cs`. Quién llama a `Register` y a los códecs (SimCli y el juego) lo decide ADR-0029: esta historia no toca la raíz de composición; sus tests registran el comando en el test.
- Los muros automáticos de un camino de rasante fija (CA-49b) necesitan terraformación 012: fuera.

- `[PREGUNTA: aplicada la recomendada]` El apoyo en un nodo compartido entre dos caminos (CA-78) es de terraformación 014a-3 y esta historia no la espera: hasta entonces, dos caminos cuyos encargos comparten celdas en un nodo se tratan como solape y el segundo se rechaza.

## Fuera de alcance
- 011: editar. Obras y reparto de trabajo.

## Archivos
- src/Simulation/Roads/BuildRoadCommands.cs
- src/Simulation/Roads/BuildRoadCodecs.cs
- src/Simulation/Roads/BuildRoadHandler.cs
- src/Simulation/Roads/CancelRoadHandler.cs
- src/Simulation/Roads/RoadTerraformingRequest.cs
- src/Simulation/Roads/RoadNetwork.cs
- tests/Simulation.Tests/Roads/BuildRoadTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 005 a 009 de esta épica (`production/stories/caminos/historia-005-evaluador-uniones-y-limites.md` a `historia-009-trabajo-madera-y-plantas.md`); production/stories/comandos/historia-012-huella-de-confirmacion.md; **production/stories/terraformacion/historia-014a-1-puerto-lector-y-grupo-del-camino.md** y **historia-014a-2-plataforma-de-la-union.md** (y con ellas terraformación 001 a 009)
- Desbloquea: historias 011, 016, 021 y 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
