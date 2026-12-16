# Historia 009: Seguimiento de las órdenes: en cola, aplicada, rechazada o retirada

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114 (envío de órdenes desde `Game`).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 8 («en cola», retirar, rechazada al aplicarse, «Plano que vuelve») y tabla «Plano confirmado»
**Requisitos**: TR-trazado-006, TR-trazado-008
**ADR**: ADR-0003 (aprobado) D5 y D8; ADR-0011 (aprobado): la lógica de la interfaz vive en `Presentation`, sin Godot.
**Ensamblado**: Presentation · **APIs de Godot**: Ninguna

`Presentation` ya puede nombrar `TheGrass.Simulation.Commands` (prueba de arquitectura): usa `IPlayerCommandInbox` y `CommandOutcome` directamente, sin adaptador en `Game`.

## Criterios de aceptación
- [ ] CA-H009-1: enviar una orden por el seguidor la deja «en cola» con su tique y la etiqueta de quién la dio (herramienta y plano); el contador de órdenes en cola la cuenta.
- [ ] CA-H009-2: al leer una publicación con su resultado, la orden pasa a «aplicada» (con su valor, por ejemplo el id del camino) o a «rechazada» con su código de motivo; deja de contar en la cola.
- [ ] CA-H009-3: retirar una orden en cola llama a `TryWithdraw`; si devuelve verdadero queda «retirada»; si ya estaba sellada, sigue en cola y lo dice (regla 8).
- [ ] CA-H009-4: una orden rechazada o retirada se entrega una sola vez a su dueño (la herramienta) para que su plano vuelva, en orden de aplicación (regla 8, «Plano que vuelve»).
- [ ] CA-H009-5: un resultado con un tique que no sigue no hace nada y no lanza.

## Archivos
- src/Presentation/Tools/OrderTracker.cs (nuevo)
- src/Presentation/Tools/TrackedOrder.cs (nuevo)
- tests/Presentation.Tests/Tools/OrderTrackerTests.cs (nuevo)

## Fuera de alcance
La marca «en cola» en el mundo (018) y el contador en pantalla; el aviso de órdenes rechazadas (`interfaz/avisos`).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: `f024fc5f`, no compila (CS0234, no existe `Presentation.Tools`; CS0246, `OrderTracker` y `OrderLabel`) · **Verde final**: 8/8 de `OrderTrackerTests`; rápidas 1311 + 7759; `dotnet format` limpio.

**Para 016 y 018**: quien tome las publicaciones llama a `OrderTracker.Read` con cada una; la herramienta recoge con `TakeSettled` las aplicadas, rechazadas y retiradas. Las órdenes en cola de una partida cargada reciben tiques nuevos y el seguidor no las conoce.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: OrderTracker, TrackedOrder
1. Una partida guardada con órdenes en cola no las enseña «en cola» al cargarla: su tique cambia y no se guarda de quién eran — Consecuencia: el jugador no puede retirarlas desde su plano — Propuesta: deuda (disparador: guardar y cargar desde el juego, con la marca «en cola» de 018).

## Dependencias
- Depende de: 008.
- Desbloquea: 016.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 y a herramientas 017 y 018 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
