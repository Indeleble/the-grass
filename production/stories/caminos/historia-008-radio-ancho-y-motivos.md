# Historia 008: Radio, ancho y motivos del plano

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r114-caminos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 2, 5 y 13
**Pruebas**: `pruebas.md` (en borrador), CA-06, CA-07, CA-08, CA-10, CA-19
**Requisitos**: TR-trazado-012
**ADR**: ADR-0016 — Geometría compartida (aprobado), D3
**Resumen del ADR**: la orden lleva los trazos ya ajustados; el radio mínimo lo aplica el ajuste.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validar los trazos canónicos, no las muestras.
- Prohibido: reajustar en el manejador.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] CA-08 y CA-10: un trazo con radio menor que `radio_curva_min_m` es no construible en el evaluador; el que sale del ajuste de la geometría lo cumple.
- [x] CA-19: un ancho fuera de rango se queda en el límite y se marca ajustado.
- [x] Un plano con algún motivo bloqueante no es confirmable; los ajustes no bloquean.

## Notas de implementación
- La herramienta ajusta con `StrokeFitting` y `ArcRadius`; el evaluador solo comprueba.

## Fuera de alcance
- La interfaz de la herramienta.

## Comprobado contra main (2026-12-13, 708d7144)
- Dependencias hechas: caminos 004 y geometría compartida 006 (`StrokeFitting`, `ArcRadius`).
- `IRoadRulesReader` gana `Types` (radio y anchos por tipo). Sigue sin cargador desde `data/`: lo monta la historia del manejador.

## Archivos
- src/Simulation/Roads/RoadPlanLimits.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadPlan.cs
- src/Simulation/Roads/RoadPlanReasons.cs
- tests: Roads/RoadPlanLimitsTests.cs, Roads/RoadPlanJunctionsTests.cs (reglas de prueba)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (2026-12-13): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Roads"` → 11 fallan (`NotImplementedException` y motivos `min_radius` / `adjusted_width` ausentes), 177 pasan (entre ellos los dos de trazo ajustado, que sin comprobación no podían tener el motivo).
**Verde final** (2026-12-13): `dotnet test TheGrass.sln --filter "Category!=Slow"` → 1259 + 7272 en verde; `dotnet format --verify-no-changes` limpio. No hay pruebas lentas en `Roads`. Sin soak (orden de la sesión).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS (hecha por la misma sesión)
1. El evaluador comprueba con el ancho ya limitado, pero el plano sigue con el pedido — Consecuencia: un manejador que construya desde el plano tal cual pondría un ancho fuera de rango — Propuesta: la historia 010 construye desde `RoadPlanLimits.Clamped`.
2. Identificador nuevo `adjusted_width`; `min_radius` sale del glosario — Consecuencia: falta el primero — Propuesta: lo añade la principal.
3. El constructor de `RoadPlanRules` tiene 5 parámetros — justificado: es el conjunto de reglas cargadas, una sola vez.

## Dependencias
- Depende de: production/stories/caminos/historia-004-evaluador-nodos-cruces-y-solapes.md; production/stories/geometria-compartida/historia-006-ajuste-del-trazo-libre-de-caminos.md
- Desbloquea: historia 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
