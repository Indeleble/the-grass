# Historia 010b: Confirmar el plano (`roads.build`)

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Bloqueada (2026-12-14: pasa de 6 archivos; ver «Comprobación previa»)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-010b-confirmar-el-plano
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: decisión D72; segunda parte de la 010.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 6
**Pruebas**: `pruebas.md` (en borrador), CA-64, CA-70; y CA-96 de `mundo/terraformacion/pruebas.md`
**Requisitos**: TR-cam-008, TR-trazado-010
**ADR**: ADR-0003 (aprobado), D6, D7; ADR-0016 (aprobado); ADR-0029 (la raíz la monta montaje 019)
**Resumen del ADR**: el plano viaja como comando con huella de confirmación; el manejador vuelve a evaluar.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comando con códec; IDs en inglés.
- Prohibido: aplicar un plano con huella distinta.
- Límite: sin impacto esperado.

## Comprobación previa (2026-12-14, sesión r140-caminos)
**Veredicto: NEEDS WORK; no se implementa.** Las dependencias están implementadas (010a; comandos 012 Hecha; terraformación 014a-1 a 014a-3), pero la historia pasa de 6 archivos: los seis de «Archivos» no tienen margen y el «Pendiente para 010b» de la 010a pide además:

| Pendiente | Archivos fuera de la lista |
|---|---|
| Rampa `junction_ramp_m` entre plataforma y franja, antes de crear encargos | `RoadPlanSurface.cs`, `RoadPlanJunctions.cs`, `TerrainFollowingProfile.cs` |
| Un tramo que terraformación rechaza no puede verse construible | `RoadPlanEvaluator.cs`, `RoadPlanReasons.cs` |
| Revisión de la 005, punto 1 (motivo de la unión vecina) | `RoadPlanJunctions.cs` |

Además, `RoadNetwork.cs` (unas 280 líneas) no admite `Axis`, `SectionsNear` y los encargos sin pasar de 300, y los lectores del estado (`IWorldReaders`) aún no existen.

### Partición propuesta `[PREGUNTA: sin aplicar, la decide la principal con el usuario]`
| Parte | Qué | Archivos de `src/` | Orden |
|---|---|---|---|
| 010b-1, el plano listo para confirmar | rampa `junction_ramp_m`; tramo rechazado por terraformación = no construible, con motivo; motivo de la unión vecina | `RoadPlanSurface`, `RoadPlanJunctions`, `TerrainFollowingProfile`, `RoadPlanEvaluator`, `RoadPlanReasons` (5) | 1 |
| 010b-2, la red como lector | `RoadNetwork` cumple `IRoadNetworkReader` y recuerda el encargo de cada tramo; `IRoadWorkOrders` cumple `IRoadEarthworksReader`; lectores del estado | `RoadNetwork`, `World/Terraforming/RoadWorkOrders`, `RoadStateReaders` (nuevo) y, si la clase se parte, uno más (3-4) | 1, en paralelo con 010b-1 |
| 010b-3, `roads.build` | comando, códec, manejador, encargos con las celdas de nodo (test del radio `ancho_max_m` / 2); CA-96, CA-64 y CA-70 | `BuildRoadCommands`, `BuildRoadCodecs`, `BuildRoadHandler`, `RoadTerraformingRequest` (4) | 2 |

- El área de los cruces contada dos veces en la superficie (revisión de la 010a, punto 1) queda como deuda: pide el área de la unión y no bloquea construir.
- `[PREGUNTA]` para 010b-3: si el plano parte en T o en X un tramo que ya tiene encargo sin terminar, ¿qué pasa con ese encargo? La regla 6 dice que cada resto forma su propio grupo, pero no hay operación de terraformación para partirlo. Recomendada: rechazar esa unión con motivo hasta la 011.
- Nota técnica para 010b-3: `Stroke` es una clase, así que el comando no puede llevar `RoadPlan`; lleva los puntos y primitivas como valores.

## Criterios de aceptación
- [ ] El comando `roads.build` crea nodos y tramos confirmados; un plano no construible o con huella vieja se rechaza con su motivo.
- [ ] Cada tramo que ajusta el terreno pide su encargo a terraformación por el puerto de la historia 014a-1 de terraformación (grupo del camino y superficie objetivo; la plataforma de la unión, por la 014a-2). **No hay rechazo provisional** de los trazados que ajustan el terreno (decisión D3 del usuario, 2026-12-12).
- [ ] CA-96 (terraformación): la plataforma de una unión en ladera de 10° es horizontal de lado y baja 10° en el sentido de la ladera.
- [ ] CA-64 y CA-70: los caminos con terraplén o corte en el cauce, la pasarela sobre el cauce seco y el que sigue el terreno por el lecho son construibles y sin aviso. (Aquí sin los casos de pasarela, que son de la 010d.)

## Notas de implementación
- Ver TD-402 y TD-408 sobre comandos sin códec antes de registrar el comando.
- `[PREGUNTA: aplicada la recomendada]` Un tramo de relleno que no cubre la tierra de su propio camino (CA-50b) queda «esperando tierra» (regla 4 de terraformación), no rechazado.
- `BuildRoadCommands.cs` declara `roads.build` y su `Register`. `roads.cancel` es de la 010c. El registro real es de montaje 019; los tests registran el comando.
- El manejador evalúa con `RoadPlanLimits.Clamped` e `IsConfirmable`. `RoadNetwork` implementa `IRoadNetworkReader` (faltan `Axis` y `SectionsNear`) y recuerda el encargo de cada tramo.
- `IRoadWorkOrders` pasa a cumplir la interfaz de lectura que declara la 010a.
- Deuda con disparador en esta historia: revisión de la 005 (motivo de la unión vecina que se queda mal) y revisión de terraformación 014a-3, punto 1 (test del radio `ancho_max_m` / 2 de las celdas de nodo).
- Los muros automáticos de un camino de rasante fija (CA-49b) quedan fuera.
- Son 6 archivos de `src/`, sin margen.

## Fuera de alcance
- Obra y cancelar (010c). Pasarelas (010d). Editar (011). Montaje en la partida (montaje 019).

## Archivos
- src/Simulation/Roads/BuildRoadCommands.cs
- src/Simulation/Roads/BuildRoadCodecs.cs
- src/Simulation/Roads/BuildRoadHandler.cs
- src/Simulation/Roads/RoadTerraformingRequest.cs
- src/Simulation/Roads/RoadNetwork.cs
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- tests/Simulation.Tests/Roads/BuildRoadTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-010a-plano-con-cotas-y-costes.md (sin hacer); production/stories/comandos/historia-012-huella-de-confirmacion.md; production/stories/terraformacion/historia-014a-1-puerto-lector-y-grupo-del-camino.md a historia-014a-3-nodos-compartidos.md (implementadas)
- Desbloquea: production/stories/caminos/historia-010c-obra-en-validacion-y-cancelar.md; historias 011, 016, 021 y 022 de esta épica
- No va a la vez que terraformación 014c (comparten `RoadWorkOrders.cs`)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
