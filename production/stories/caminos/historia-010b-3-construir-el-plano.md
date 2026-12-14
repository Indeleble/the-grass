# Historia 010b-3: Construir el plano (`roads.build`)

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Bloqueada (espera a la 010b-1 y a la 010b-2)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-010b-3-construir-el-plano
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: decisiones D72, D77 y D78.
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

## Criterios de aceptación
- [ ] El comando `roads.build` crea nodos y tramos confirmados; un plano no construible o con huella vieja se rechaza con su motivo, sin cambiar nada.
- [ ] Cada tramo que ajusta el terreno pide su encargo a terraformación por el puerto (grupo del camino, superficie objetivo, plataforma de la unión y celdas de nodo) y la red lo recuerda. No hay rechazo provisional de los trazados que ajustan el terreno (D3).
- [ ] Un plano que corta en T o en X un tramo con la obra sin terminar (cualquier estado anterior a Construido) no es construible, con su motivo, también en la vista previa (D78).
- [ ] CA-96 (terraformación): la plataforma de una unión en ladera de 10° es horizontal de lado y baja 10° en el sentido de la ladera.
- [ ] CA-64 y CA-70: los caminos con terraplén o corte en el cauce y el que sigue el terreno por el lecho son construibles y sin aviso (los casos de pasarela son de la 010d).

## Notas de implementación
- `Stroke` es una clase: el comando no puede llevar `RoadPlan`; lleva los puntos y primitivas como valores.
- Ver TD-402 y TD-408 sobre comandos sin códec antes de registrar el comando.
- `[PREGUNTA: aplicada la recomendada]` Un tramo de relleno que no cubre la tierra de su propio camino (CA-50b) queda «esperando tierra» (regla 4 de terraformación), no rechazado.
- `BuildRoadCommands.cs` declara `roads.build` y su `Register`. `roads.cancel` es de la 010c. El registro real es de montaje 019; los tests registran el comando.
- El manejador evalúa con `RoadPlanLimits.Clamped` e `IsConfirmable`.
- El código del motivo de D78 va al glosario.
- Deuda con disparador aquí: revisión de terraformación 014a-3, punto 1 (test del radio `ancho_max_m` / 2 de las celdas de nodo).
- Los muros automáticos de un camino de rasante fija (CA-49b) quedan fuera.
- Son 6 archivos de `src/`, sin margen. Si el manejador necesita tocar `RoadNetwork`, se para y se consulta.

## Fuera de alcance
- Obra y cancelar (010c). Pasarelas (010d). Editar y levantar el rechazo de D78 (011). Montaje en la partida (montaje 019).

## Archivos
- src/Simulation/Roads/BuildRoadCommands.cs
- src/Simulation/Roads/BuildRoadCodecs.cs
- src/Simulation/Roads/BuildRoadHandler.cs
- src/Simulation/Roads/RoadTerraformingRequest.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadPlanReasons.cs
- tests/Simulation.Tests/Roads/BuildRoadTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-010b-1-el-plano-listo-para-confirmar.md (sin hacer) e historia-010b-2-la-red-como-lectora.md (sin hacer). Ya disponibles: production/stories/comandos/historia-012-huella-de-confirmacion.md y terraformación 014a-1 a 014a-3 y 014c (implementadas)
- Desbloquea: production/stories/caminos/historia-010c-obra-en-validacion-y-cancelar.md; historias 011, 016, 021 y 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
