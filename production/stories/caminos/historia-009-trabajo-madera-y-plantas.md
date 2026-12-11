# Historia 009: Trabajo, madera y plantas del plano

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/caminos-009-coste-del-plano
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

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
- [ ] CA-42: 100 m × 2 m = 100 h; pasarela de 10 m a 1 m = 50 h y 2,0 m³ (a 3 m: 70 h y 3,0 m³); la de pilares sobre fondo de 6 m suma 126 h y 5,7 m³.
- [ ] CA-22 (recuento): las plantas de la huella que no cubre la terraformación se cuentan y suman `horas_retirar_planta`.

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
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-002-datos-de-desplazamiento-uso-y-pasarela.md; historia-004-evaluador-nodos-cruces-y-solapes.md; production/stories/geometria-compartida/historia-008-supercubierta-y-huella-de-camino.md
- Desbloquea: historia 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
