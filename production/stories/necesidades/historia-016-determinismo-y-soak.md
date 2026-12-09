# Historia 016: Determinismo y soak de veinte años

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/necesidades-016-determinismo-y-soak
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), regla 22 y casos 20 y 21
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-40 y CA-50
**Requisitos**: TR-nec-001, TR-nec-002
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado); ADR-0004 — Números exactos (estado: aprobado)
**Resumen del ADR**: el hash del estado por sistema permite comparar ejecuciones; las simulaciones con semilla fija son idénticas a 1x, 5x y 50x.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation, tools
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el hash de necesidades es idéntico con colonos procesados en cualquier orden.
- Prohibido: ningún nivel fuera de 0 a 100; ninguna deriva acumulada.
- Límite: la simulación a 50x cumple el presupuesto por paso (TR-nec-001).

## Criterios de aceptación
- [ ] CA-40: GIVEN la misma semilla y el mismo registro de comandos y los colonos procesados en orden de ID y en orden inverso WHEN se simulan 20 días THEN el hash del estado al final de cada día es idéntico; también a 1x, 5x y 50x.
- [ ] CA-50: GIVEN 12 colonos, la semilla fija del soak, 20 años de juego y un arnés que repone 18 kg de comida al día y la leña necesaria WHEN termina THEN F4 de recursos cuadra para `comida`, `lena` y `ceniza`, ningún nivel sale de 0 a 100, la ceniza solo crece, no hay dos ejecuciones con hash distinto ni muertes por privación, y se anota la leña y la comida consumidas por año.
- [ ] Rendimiento: coste por paso de 12 y de 500 colonos medido, dentro del presupuesto del ADR.

## Notas de implementación
- El soak necesita SimCli (bucle-y-hash 012); hasta entonces el criterio CA-50 se cierra como desviación anotada y se ejecuta con un arnés de test largo.
Todo valor nuevo va a `data/` (sin valores nuevos).

## Fuera de alcance
- Calibración conjunta de balance (se hace con los datos de este soak).

## Archivos
- tests/Simulation.Tests/Settlers/Needs/NeedsDeterminismTests.cs
- tests/Simulation.Tests/Settlers/Needs/NeedsSoakHarness.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Needs/`, escrito antes que la implementación y en verde; `/soak-test` cuando exista SimCli.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 007, 009, 010, 012, 014, 015
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
