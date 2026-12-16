# Historia 013: Transitabilidad del paso

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-013-transitabilidad
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8
**Pruebas**: `pruebas.md` (en borrador), CA-23, CA-32, CA-32b, CA-32c, CA-83, CA-83b, CA-83c, CA-91
**Requisitos**: TR-cam-001
**ADR**: ADR-0014 — Rutas (aprobado), D2
**Resumen del ADR**: vecindad de 8; no se puede dar si el destino está ocupado o con banda intransitable, un muro corta, o la pendiente pasa del máximo fuera de un mismo camino construido; G1: diagonal junto a ocupada sin muro, permitida.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: transitabilidad simétrica.
- Prohibido: que un sendero exima de la pendiente.
- Límite: sin asignaciones por consulta.

## Criterios de aceptación
- [ ] CA-32: 29,999999° sí, 30,000001° no; entre sitios del mismo camino construido a 31° sí.
- [ ] CA-32b y CA-23: muro o pared cortan el paso salvo por camino construido; en obra, sin el efecto del camino.
- [ ] CA-32c: la pendiente del tablero es la del tablero.
- [ ] CA-83 y CA-83b: una celda con acopio no se puede pisar, con camino o sin él, y el tramo sigue Construido; al vaciarse el acopio vuelve a poder pisarse.
- [ ] CA-83c: un montón suelto, en camino o en terreno, no impide el paso.
- [ ] CA-91: la pila de un almacenamiento sobre un camino se pisa a la velocidad del camino.

## Notas de implementación
- Usa `StepGeometry.IsOpen` para las caras con muro.
- Acopios, pilas de almacenamiento y montones llegan por la ocupación de la rejilla (`CellOccupancy`, ADR-0008; `rejilla-del-terreno/historia-009`), que escriben sus dueños (terraformación 010, almacenamiento, recursos 012). Aquí solo se lee: los tests ponen la ocupación con un doble.

## Fuera de alcance
- 016: mantener la rejilla.

## Archivos
- src/Simulation/Roads/StepPassability.cs
- src/Simulation/Roads/IRouteSurface.cs
- tests/Simulation.Tests/Roads/StepPassabilityTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (2026-12-13, commit fd968cd9): no compila, `CS0246` con `StepPassability` e `IRouteSurface`.
**Verde final** (commit 24fbda5b): 25/25 de `StepPassabilityTests`; rápidas 7373 (simulación) y 1303 (presentación) en verde; `dotnet format` limpio. Roads no tiene pruebas lentas. Sin soak (desviación, «Cierre sin soak»).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: StepPassability.cs, IRouteSurface.cs, StepPassabilityTests.cs
1. `[PREGUNTA: aplicada la recomendada — un escalón solo corta el paso si es cara de muro o pared de roca, o si la pendiente pasa del máximo]` — Consecuencia: el escalón de 1 m de CA-23 da 26,6° en 2 m; si la obra no lo marca como pared, se puede pisar. — Propuesta: confirmar con el usuario antes de la 016.
2. Un paso se cierra si cualquiera de sus dos sitios está ocupado o con agua profunda, no solo el destino (letra de ADR-0014 D2), para que sea simétrico como exige el mismo D2. — Consecuencia: un colono dentro de un sitio cerrado no tiene salida y le toca el rescate. — Propuesta: nada (historia 020).
3. El sitio bajo un tablero sin `min_clearance` (D4) no se mira aquí. — Consecuencia: hoy se pasaría bajo un tablero bajo. — Propuesta: deuda (disparador: historias 016 y 024).

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-016-primitivas-del-paso-y-su-coste.md; production/stories/rejilla-del-terreno/historia-008-canales-por-cara.md; production/stories/rejilla-del-terreno/historia-009-entidades-sobre-la-rejilla.md
- Desbloquea: historias 016, 019, 023 y 024 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
