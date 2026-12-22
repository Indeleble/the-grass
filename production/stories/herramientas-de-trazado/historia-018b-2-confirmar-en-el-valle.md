# Historia 018b-2: Confirmar el camino en el valle y seguir su orden

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Partida (en 018b-2a, 018b-2b y 018b-2c, 2026-12-22)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-018b-2
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: parte 2 de 2 de la [018b](historia-018b-confirmar-y-seguir-la-orden.md) (D114: «el jugador traza un camino, lo confirma y ve construirse»). Es la última del camino más corto en esta épica.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 4 y 8 (marca «en cola», plano que vuelve); Requisitos visuales («en cola»)
**Requisitos**: TR-trazado-007, TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0016 (aprobado) D2 y D7; ADR-0003 (aprobado) D5 y D8; ADR-0027 (aprobado).
**Versión del ADR**: ADR-0003 2026-11-30; ADR-0011 2026-12-01; ADR-0016 2026-12-02; ADR-0027 2026-12-08
**Ensamblado**: Game · **APIs de Godot**: `Node3D`, `Label3D`, `_Process`

## Criterios de aceptación
- [ ] CA-H018b-2: «confirmar» llama a la confirmación (025, que delega en 016); enviada la orden, el plano se ve con la marca «en cola» (`tools.status.queued`) hasta que llega su resultado.
- [ ] CA-H018b-3: si la orden se rechaza o se retira, el plano vuelve con su motivo en texto (`tools.rejected.<código>`, en `en` y `es`).
- [ ] CA-H018b-4: con la partida corriendo (007), la orden se aplica en el paso siguiente; en pausa, al reanudar (regla 8).
- [ ] CA-H018b-7 (revisión independiente r322, hallazgo 14, medio): con el diálogo de descartar abierto, el teclado no actúa fuera de él (Espacio, 1-5 y cámara quedan bloqueados): el adaptador de entrada lee `IsDialogOpen` antes de entregar las teclas; test en `tests/Presentation.Tests` y captura del diálogo. Cumple CA-H017b-4, que hoy no se cumple porque «Descartar» sigue desactivado.
- [ ] CA-H018b-5: cada fotograma lee el seguidor de órdenes sin reservar memoria por fotograma.
- [ ] CA-H018b-6: captura revisada por el usuario: un camino trazado, confirmado, «en cola» en pausa y aplicado al reanudar (el terreno de la obra cambia; el camino se ve con render 022 y 023). En el informe se anota el tiempo observado entre mover un punto y ver el resultado, frente al objetivo de 100 ms.

## Archivos
Producción: 4, con tope de 5.
- src/Game/Tools/RoadToolSession.cs (de 018b-1)
- src/Game/Tools/PlanDrawing.cs (de 018a-1: marca «en cola»)
- data/locale/en/tools.po (de 017a)
- data/locale/es/tools.po (de 017a)

## Fuera de alcance
Cancelar lo confirmado; dibujar los caminos construidos (render 022 y 023).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md). Si el cableado pide lógica nueva fuera de `Presentation`, se para: esa lógica va con TDD en `Presentation`.

## Dependencias
- Depende de: 018b-1; 007 (hecha); en la simulación, caminos 010c (obra en modo de validación) y montaje 019a-2, 019b y 020b, sin los que `roads.build` no se acepta en la partida real. No depende de la pasarela.
- Para **ver** el camino construido: render 022 y 023 (ADR-0017 D7).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
