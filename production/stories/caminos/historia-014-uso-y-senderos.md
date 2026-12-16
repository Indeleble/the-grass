# Historia 014: Uso y senderos

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-014-senderos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 7 y F4
**Pruebas**: `pruebas.md` (en borrador), CA-24, CA-25, CA-26, CA-27a, CA-27b, CA-28, CA-47
**Requisitos**: TR-cam-009
**ADR**: ADR-0014 (aprobado); ADR-0004 (aprobado)
**Resumen del ADR**: capa dispersa del uso por celda; cambios diarios en `roads.daily`.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: uso en entero de punto fijo, con redondeo fijo.
- Prohibido: `float` acumulado.
- Límite: capa dispersa; paso diario proporcional a las celdas con uso.

## Criterios de aceptación
- [x] CA-24 a CA-26: valores de F4 por día de juego (± 0,01), sin `factor_calendario`.
- [x] CA-27a y CA-27b: histéresis.
- [x] CA-28: con agua visible el uso no crece.
- [x] CA-47: el uso se registra bajo un camino y aflora al desmantelar si ya era sendero.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada]` TR-cam-009: uso en milésimas de travesía, resolución de una celda, decaimiento aplicado cada día a las celdas de la capa; las piedras de borde son del render.

## Fuera de alcance
- Quién produce las travesías (colonos).

## Archivos
- src/Simulation/Roads/WearLayer.cs
- src/Simulation/Roads/DailyRoadsProcess.cs
- tests/Simulation.Tests/Roads/WearLayerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): CS0246, no existen `WearLayer`, `PathWearRule`, `IWearWater` ni `DailyRoadsProcess`.
**Verde final** (lo rellena /dev-story): rápidas en verde (7394 de simulación, 1303 de presentación); formato limpio. Sin pruebas lentas en `Roads`. Sin soak (decisión del usuario).

## Dependencias
- Depende de: production/stories/caminos/historia-002-datos-de-desplazamiento-uso-y-pasarela.md; production/stories/bucle-y-hash/historia-009-pasos-diarios-y-diferidos.md
- Desbloquea: historia 015 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: WearLayer.cs, DailyRoadsProcess.cs, WearLayerTests.cs
1. La partida no registra `roads.daily` ni la capa de uso (`Session` es de otra tarea) y nadie llama a `AddTraversal` — Consecuencia: en el juego no nacen senderos y el uso no entra en el hash — Propuesta: deuda (disparador: montaje de caminos en la partida; guardado en la historia 021, rejilla de rutas y `DailyChangeStep` en la 016).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
