# Historia 009: Trabajo, madera y plantas del plano

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/caminos-009-coste-del-plano
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 6 y F5
**Pruebas**: `pruebas.md` (en borrador), CA-22 (recuento), CA-42
**Requisitos**: TR-cam-008
**ADR**: ADR-0004 (aprobado); ADR-0016 (aprobado), D5
**Resumen del ADR**: cantidades exactas; la huella es la de la geometría compartida.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `long` en unidades enteras.
- Prohibido: acumular en `double`.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] CA-42: 100 m × 2 m = 100 h; pasarela de 10 m a 1 m = 50 h y 2,0 m³ (a 3 m: 70 h y 3,0 m³); la de pilares sobre fondo de 6 m suma 126 h y 5,7 m³.
- [x] CA-22 (recuento): las plantas de la huella que no cubre la terraformación se cuentan y suman `horas_retirar_planta`.

## Notas de implementación
- `horas_retirar_planta` es de otro sistema: si no está en datos, se pide como parámetro y se anota.

## Fuera de alcance
- Retirar las plantas (010).

## Archivos
- src/Simulation/Roads/RoadWorkCost.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- tests/Simulation.Tests/Roads/RoadWorkCostTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `d5d68a88`, CS0246 «RoadWorkRates no se encontró» (los tipos no existían).
**Verde final** (lo rellena /dev-story): `58def77a`, 9/9 de `RoadWorkCostTests` y 661/661 de `Roads` y `Architecture`.

## Dependencias
- Depende de: production/stories/caminos/historia-002-datos-de-desplazamiento-uso-y-pasarela.md; historia-004-evaluador-nodos-cruces-y-solapes.md; production/stories/geometria-compartida/historia-008-supercubierta-y-huella-de-camino.md
- Desbloquea: historia 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Desviaciones
- `RoadPlanEvaluator.cs` no se ha tocado: el plano todavía no publica costes (`PlanEvaluation.AddCost`). Faltan lo que da las plantas (no hay lector en `IWorldReaders`), la huella de la terraformación del camino (terraformación 014a) y las pasarelas en el plano (017, 024). El cálculo está en `RoadWorkCost`; lo engancha la 010. [PREGUNTA: aplicada la recomendada, no publicar un coste parcial]
- `plant_removal_h` no está en `data/`: entra como parámetro (`RoadWorkRates.PlantRemovalWork`), como dice la nota de implementación.
- Sin soak (memoria «Cierre sin soak»).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: RoadWorkCost.cs, RoadWorkCostTests.cs
1. El evaluador no publica trabajo ni madera — Consecuencia: la herramienta no puede enseñar el coste ni entrar en la huella de confirmación — Propuesta: deuda (disparador: historia 010).
2. Cada parte se redondea a la mitad hacia arriba (ADR-0004 pide no redondear en silencio; está documentado en el tipo) — Consecuencia: si la 010 recalcula la madera desde otras partes, lo reservado y lo gastado pueden diferir en 1 cm³ — Propuesta: deuda (disparador: historia 010; reservar el mismo valor que publica el plano).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
