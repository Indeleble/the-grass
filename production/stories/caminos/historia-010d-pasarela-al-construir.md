# Historia 010d: La pasarela al construir

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Partida (2026-12-25) en [010d-1](historia-010d-1-pasarela-construir-sin-tocar-el-terreno.md) (MVP; no espera a la 018, que es de rutas) y [010d-2](historia-010d-2-pasarela-madera-y-edicion.md) (madera y edición, después); no se ejecuta
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-010d-pasarela-al-construir
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: decisión D72; parte de pasarela de la 010 (madera publicada y reservada).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 6 y 9
**Pruebas**: `pruebas.md` (en borrador), CA-40e, CA-40f, CA-41, CA-64, CA-70
**Requisitos**: TR-cam-008, TR-trazado-010
**ADR**: ADR-0003 (aprobado); ADR-0016 (aprobado); ADR-0014 (aprobado)
**Resumen del ADR**: el plano viaja como comando con huella; el tablero no cambia el terreno.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la pasarela reserva toda su madera o nada.
- Prohibido: encargos bajo el tablero.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-40e, CA-40f y CA-41: una pasarela con accesos de rasante fija es construible sin avisos, el plano muestra la terraformación de los accesos con su coste y bajo el tablero no hay encargo ni cambio de terreno.
- [ ] CA-64 y CA-70: los caminos con terraplén o corte en el cauce, la pasarela sobre el cauce seco y el que sigue el terreno por el lecho son construibles y sin aviso. (Aquí los casos de pasarela.)

## Notas de implementación
- La madera solo la gastan las pasarelas: el plano la publica y la confirmación la reserva.
- Antes de lanzarla se comprueba contra `main` y se fija su lista de archivos (6 como máximo).

## Fuera de alcance
- Validación, geometría, tablero y corte de la pasarela (017, 024, 018). Desmantelarla (011 y obras).

## Archivos
- Por detallar al cerrarse sus dependencias.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-017-pasarela-validacion.md, historia-024-pasarela-geometria-del-tablero-y-pilares.md, historia-018-pasarela-tablero-y-paso-cortado.md e historia-010c-obra-en-validacion-y-cancelar.md (todas sin hacer); además 029c, 029d y 029e (pilares guardados en el tramo, reglas y obstáculos reales, fuente real de la rejilla)
- Desbloquea: nada

## Criterios añadidos por la revisión r357 (2026-12-19, m7 y m9, latentes)
- [ ] CA-H010d-R1 (m7): mover un nodo de una pasarela terminada no la sustituye como si fuera un camino (`EditRoadHandlers.cs:106-108`, `180-186`, `193-199`): se desmantela, se recupera la madera y la nueva pide obra; desde caminos 040, `CanEnd` ya no prohíbe acabar una pasarela terminada (se borra al instante); quien hoy impide moverla es `IsFinishedFootbridge` de `MoveNodeHandler` (`EditRoadHandlers.cs`), y el desmantelado como obra con recuperación de madera queda para cuando las obras tengan duración (`production/epics/edicion-de-caminos.md`). Test, antes.
- [ ] CA-H010d-R2 (m9): el extremo de una pasarela con límite (`TakeEnd`, `FixedGradeProfile.cs:131-138`) no deja con la cota vieja el `adjusted_height` que otro tramo del plano ya anotó para un nodo compartido (`:168-176`). Test, antes.
- [ ] CA-H010d-R3 (TD-502, triaje r722): `BuildRoadHandler.Apply` reserva toda la madera de la pasarela o rechaza, y guarda el tramo en rasante fija, no con el modo pedido (`BuildRoadHandler.cs:68-70`). Test, antes. La excavación bajo el tablero ya no ocurre (`RoadPlanEvaluator.cs:218-222`): se fija con un test.
- [ ] CA-H010d-R4 (previa r766 de vegetación): la red recuerda qué tramo es pasarela (se guarda y entra en el hash) y la raíz se lo da a `RoadSurfaceCells` como `IRoadDecks`: bajo el tablero la celda sigue libre para la hierba (usuario, 2026-12-24). Test, antes.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
