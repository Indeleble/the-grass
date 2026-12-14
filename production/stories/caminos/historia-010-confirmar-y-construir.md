# Historia 010: Confirmar y construir en modo de validación

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista (tras terraformación 014a-1 y 014a-2)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/caminos-010-confirmar-y-construir
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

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
