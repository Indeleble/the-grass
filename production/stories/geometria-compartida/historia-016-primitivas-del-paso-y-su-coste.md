# Historia 016: Primitivas del paso y su coste en milisegundos

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-geometria-016
> **Versión del manifiesto**: 2026-12-07e
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), regla 8 y F1
**Pruebas**: criterio de validación 1 de ADR-0014
**Requisitos**: TR-cam-008, TR-cam-001 (vecindad y coste por sentido), TR-cam-010
**ADR**: ADR-0014 — Rutas, conectividad y desplazamiento (estado: aprobado), D1 y D2; ADR-0016 (estado: aprobado), D10; ADR-0004 (estado: aprobado)
**Resumen del ADR**: vecindad de 8 (2000 y 2828 mm); un muro en una cara corta el paso que la cruza y la diagonal exige libres las cuatro caras de la esquina; una diagonal junto a una celda ocupada sin muro se permite (G1); coste en ms enteros por sentido con la lentitud de la celda de destino y una tabla de Tobler construida con `DetMath.Exp`.
**Versión del ADR**: ADR-0014 2026-12-07 · ADR-0016 2026-12-02
**Ensamblado**: Simulation (`TheGrass.Simulation.Geometry` y `TheGrass.Simulation.Routing`)
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: coste del paso en enteros (ms de mundo); `tobler_inv` con `DetMath.Exp`.
- Prohibido: `float` y trascendentes en `Simulation.Geometry`; `System.Math` para funciones no exactas.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-GEO016-1: GIVEN una celda THEN tiene 8 pasos en orden fijo, ortogonales de 2000 mm y diagonales de 2828 mm; GIVEN muros en caras al azar (semilla fija) THEN ningún paso ortogonal cruza una cara con muro y un paso diagonal existe si y solo si las cuatro caras que tocan la esquina están libres.
- [ ] CA-GEO016-2: GIVEN una celda ocupada sin muro junto a una diagonal THEN las primitivas no cortan la diagonal (G1); la transitabilidad por muros es la misma en los dos sentidos.
- [ ] CA-GEO016-3: la tabla de Tobler tiene 2.001 entradas (de −1000 a 1000 ‰); su mínimo está en −50 ‰, 0 ‰ vale el neutro y dos construcciones dan los mismos enteros; una pendiente fuera de rango lanza `ArgumentOutOfRangeException`.
- [ ] CA-GEO016-4: el coste es `L_mm × slowness[destino] × tobler_inv[pendiente] / v_base` en enteros con redondeo fijo: en llano, con lentitud neutra y `v_base` de 1 m/s, 2000 ms en ortogonal y 2828 ms en diagonal; subir y bajar la misma pendiente dan costes distintos; `v_base` o lentitud ≤ 0 lanzan `ArgumentOutOfRangeException`.
- [ ] Determinismo: vectores dorados de la tabla y de costes.

## Notas de implementación
- Las caras con muro llegan por una consulta mínima definida aquí: la rejilla (ADR-0008) no tiene épica todavía.
- `v_base` llega como parámetro (de `data/` cuando exista colonos/transporte); los coeficientes 3,5 y 0,05 son constantes universales con comentario.
- Carpeta nueva `src/Simulation/Routing/` (el espacio de nombres lo fija ADR-0014 D1): pide permiso del usuario.
- `[PREGUNTA: aplicada la recomendada: `slowness` y `tobler_inv` en Q10; redondeo al más cercano una sola vez, al final del producto; `v_base` en mm/s]` — ADR-0014 fija Q10 solo para `slowness`.
- `[PREGUNTA: aplicada la recomendada: el coste del paso va en esta épica junto a las primitivas; el límite de pendiente, la ocupación, el agua y los tableros son de la épica de rutas]`

## Fuera de alcance
- Rejilla de rutas, conectividad, A*, caché, campos y cola (épica de rutas, sin crear).

## Archivos
- src/Simulation/Geometry/StepGeometry.cs
- src/Simulation/Routing/ToblerTable.cs
- src/Simulation/Routing/StepCost.cs
- tests/Simulation.Tests/Geometry/StepGeometryTests.cs
- tests/Simulation.Tests/Routing/StepCostTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~StepGeometryTests|FullyQualifiedName~StepCostTests"` con solo firmas:
```
StepGeometryTests.WithoutWalls_EveryStepIsOpen [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
StepCostTests.SlopeOutsideTheTable_Throws(slopePermille: 1001) [FAIL]
  Expected: typeof(System.ArgumentOutOfRangeException)  Actual: typeof(System.NotImplementedException)
StepCostTests.NonPositiveBaseSpeed_Throws(baseSpeed: 0) [FAIL]  (el constructor vacío no lanza)
Con error! - Con error: 67, Superado: 0, Omitido: 0, Total: 67 - TheGrass.Simulation.Tests.dll
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-001-puntos-en-milimetros-y-redondeo.md (Hecha)
- Desbloquea: rejilla de rutas (épica de rutas, sin crear)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
