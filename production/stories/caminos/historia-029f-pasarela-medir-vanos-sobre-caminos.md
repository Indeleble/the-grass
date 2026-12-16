# Historia 029f: Pasarela: medir los vanos sobre caminos en una pasarela larga

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/caminos-029f-medir-vanos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: revisión de la 024b, punto 5. `FootbridgePiers.SpansOver` avanza de 0,1 mm en 0,1 mm (`Before`, `After`), y una consulta lo llama varias veces por tramo.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 9
**Pruebas**: `pruebas.md` (en borrador), CA-62f, CA-62h, CA-62j
**Requisitos**: TR-cam-005, TR-trazado-010
**ADR**: ADR-0016 — Geometría compartida (aprobado), D7 y criterios de validación 4 y 5
**Umbral**: consulta de vista previa completa, **p95 < 100 ms** (ADR-0016; `docs/20-arquitectura/rendimiento.md`, «Presupuestos de la vista previa», provisional y sin medir). No hay presupuesto aprobado propio de `SpansOver`: se mide la consulta entera y se informa de su parte.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: aritmética entera; el resultado no cambia con la optimización.
- Prohibido: tiempo real dentro de `src/Simulation` (el cronómetro va en el test).
- Límite: proporcional a las celdas que cruza la pasarela, no a su largo en décimas de milímetro.

## Criterios de aceptación
- [ ] Se mide en Release, con calentamiento y al menos 100 repeticiones, la evaluación de un plano de una pasarela sobre llano en cuatro casos: 12 m y 120 m, cada uno cruzando un camino en perpendicular y corriendo a lo largo de un camino en todo su largo. Se anotan mediana y p95, el tiempo dentro de `SpansOver` y el equipo. `[PREGUNTA: aplicada la recomendada]` «pasarela larga» = 120 m.
- [ ] El informe queda en `production/informes/rendimiento/<fecha ISO>-pasarela-vanos-sobre-caminos.md`, con veredicto contra p95 < 100 ms en cada caso.
- [ ] Si algún caso no cumple: primero un test de equivalencia (mismos vanos, al 0,1 mm, que la implementación actual en rectas, diagonales y curvas con semilla fija), después la búsqueda de los límites por bordes de celda o por bisección, y se vuelve a medir. Si sigue sin cumplir, se para y se informa: no se cambia el presupuesto.
- [ ] Si todos cumplen, no se toca `src/` y la historia se cierra con el informe (desviación de TDD: medición).

## Notas de implementación
- El arnés es un test con `[Trait("Category", "Slow")]` o un programa desechable; un umbral de reloj no entra como aserción en la batería.
- `FootbridgePlan.cs` es también de la 029c: esta historia solo toca `FootbridgePiers.cs`.

## Fuera de alcance
- Fantasma y captura de la vista previa. El resto del evaluador.

## Archivos
- src/Simulation/Roads/FootbridgePiers.cs (solo si no cumple)
- tests/Simulation.Tests/Roads/FootbridgeSpansTests.cs (nuevo)
- production/informes/rendimiento/ (informe)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: informe de medición; test de equivalencia antes que la optimización si la hay.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. Implementada: [024b](historia-024b-pasarela-sobre-y-bajo.md)
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
