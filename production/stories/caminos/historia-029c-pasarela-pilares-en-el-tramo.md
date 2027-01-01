# Historia 029c: Pasarela: los pilares se guardan en el tramo

> **Épica**: pasarelas (`production/epics/pasarelas.md`; aplazada. Movida desde caminos el 2026-12-16: los pilares son de la pasarela)
> **Estado**: Partida (2026-12-25) en [029c-1](historia-029c-1-pasarela-la-red-guarda-los-pilares.md), [029c-2](historia-029c-2-pasarela-publicar-los-pilares.md) y [029c-3](historia-029c-3-pasarela-construir-fija-los-pilares.md); no se ejecuta. Con el guardado ya hecho, la publicación y la captura eran más de 5 archivos
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-029c-pilares-en-el-tramo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: revisión de la 024b, punto 3. Los pilares de una pasarela ya trazada se recalculan con los caminos de `RoadId` anterior (`RoadPlanChecks.RoadsBefore`): borrar uno de esos caminos los mueve.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 9 (posición de los pilares, camino bajo una pasarela)
**Pruebas**: `pruebas.md` (en borrador), CA-62g, CA-62i, CA-62k
**Requisitos**: TR-cam-005, TR-cam-008, TR-cam-011
**ADR**: [ADR-0016 — Geometría compartida](../../../docs/40-decisiones/adr-0016-geometria-compartida.md) (aprobado), D10; ADR-0003, ADR-0004, ADR-0006, ADR-0012 (aprobados)
**Resumen del ADR**: pilares con la geometría compartida, en milímetros enteros; se fijan al confirmar el plano.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el estado cambia por comando; colecciones con orden estable.
- Prohibido: deducir de la red actual dónde está un pilar ya confirmado.
- Límite: proporcional a los pilares.

## Criterios de aceptación
- [ ] Al confirmar con `roads.build` un plano con una pasarela, su tramo guarda los pilares (distancia, punto y celda) y son iguales a los que `RoadPlanEvaluator.PiersOf` dio para ese plano. Casos de CA-62g (9,00 m y 9,01 m) y de CA-62i (borde entre celdas).
- [ ] GIVEN un camino, y después una pasarela que lo cruza WHEN se borra el camino THEN los pilares de la pasarela no cambian en número, distancia, punto ni celda.
- [ ] CA-62k tras borrar ese camino: un camino nuevo que cruza la celda de un pilar guardado no es construible (`crosses_pier`), y uno que solo cruza la celda donde caería un pilar recalculado sí.
- [ ] Partir el camino de debajo sigue sin moverlos (regresión de la 024b).
- [ ] Los pilares guardados entran en el estado canónico de la red: dos redes que solo difieren en un pilar dan hash distinto.
- [ ] Un tramo que no es pasarela no guarda ningún pilar.

## Notas de implementación
- `RoadsBefore` deja de usarse para pasarelas de la red; la vista de una pasarela construida lee los pilares del tramo.
- El guardado en disco de la red es de la [021a](historia-021a-guardado-de-la-red.md), que se hace antes y sin pilares: esta historia amplía esa sección (sube su versión) y añade su ida y vuelta.
- Si hacen falta más de 6 archivos de `src/` (por ejemplo, códecs o el plano listo para confirmar), se para y se consulta.

## Fuera de alcance
- Guardar y cargar (021). Editar o desmantelar la pasarela (011). La madera (010d).

## Archivos
- src/Simulation/Roads/RoadSection.cs
- src/Simulation/Roads/RoadNetwork.cs
- src/Simulation/Roads/RoadNetwork.Reader.cs
- src/Simulation/Roads/BuildRoadHandler.cs
- src/Simulation/Roads/FootbridgePlan.cs
- tests/Simulation.Tests/Roads/FootbridgeStoredPiersTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. Implementadas: [010b-3](historia-010b-3-construir-el-plano.md), [024b](historia-024b-pasarela-sobre-y-bajo.md)
- Desbloquea: 010d. No bloquea el guardado de caminos (021a) ni el montaje (019a a 019c)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
