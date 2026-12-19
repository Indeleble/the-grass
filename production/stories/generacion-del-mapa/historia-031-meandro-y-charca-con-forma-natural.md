# Historia 031: Meandro abandonado y charca con forma natural

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Bloqueada (hasta que el usuario apruebe el cambio de especificación de `production/informes/decisiones/2026-12-19-formas-naturales-propuesta.md`, pase `/propagate-design-change` y estén hechas la 033 y la 030)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: (por asignar)
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-19

## Contexto
**Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobado, 2026-12-12; regla 3, charca, y regla 4, meandros abandonados, en la versión propagada; V9)
**Pruebas**: `pruebas.md` de generación: CA-07a, CA-07b, CA-07c, CA-07d (reescrito), CA-12e, CA-11b
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 (aprobado, 2026-12-01) D2 (aperturas, en la versión propagada), D5 (semillas del drenaje), D6, D8, D9; ADR-0005
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Azar solo por `Rolls` del propósito `mapgen.meanders` (clave: meandro y nodo; la charca con una palabra propia que no choca); sin `System.Random` ni orden de hash.
- Prohibido: relajar un criterio para que pase.

## Hoy
Círculo exacto de radio `meander_radius_m` 45, ancho `meander_width_m` 6 y apertura fija (200° meandros, 150° charca): `AbandonedMeanders.cs:42-61` y `:97-110`; la charca reutiliza el arco, `StartPond.cs:49-63`, y su boca sale de R·sin(apertura/2), `:61`.

## Alcance
Propuesta (b): radio R·(1 − v·w(θ)) con `Wander` (de la 030) sobre el arco, nodos cada `meander_wander_wavelength_m`, v = `meander_radius_variation`; apertura ± `tec_meander_aperture_spread_deg`; ancho de `meander_min_width_m` en los extremos a `meander_width_m` en el centro, ondulado. Solo encoge: las reservas actuales (`DryStreams.cs:131`, `NoiseMask.cs:57`, `StartPond.cs:31-37`) siguen valiendo y no se tocan. La conexión de la charca sale de su primer punto real.

## Criterios de aceptación
- [ ] CA-H031-1 (no es círculo): en cada meandro y en la charca de las semillas de prueba, (radio máx. − radio mín. del eje respecto al centro) ≥ 0,1 × `meander_radius_m`, y el ancho medido varía al menos 1 celda entre extremos y centro.
- [ ] CA-H031-2 (CA-07d reescrito): cada vértice del eje está entre (1 − `meander_radius_variation`) × `meander_radius_m` − √2/2·celda y `meander_radius_m` + √2/2·celda del centro; el ancho, entre `meander_min_width_m` y `meander_width_m` (± una celda); la apertura, en 200° ± dispersión (150° la charca).
- [ ] CA-H031-3 (curvatura): el radio de curvatura del eje es ≥ 15 m en todo punto (la banda no se solapa consigo misma).
- [ ] CA-H031-4 (garantías intactas): CA-07a, CA-07b (fondo `pond_depth_m` bajo el cauce; conexión del ancho y fondo del cauce, unida al primer punto del arco), CA-07c (con 0, 2 y 5 meandros: número exacto, ninguno toca el cauce, desagüe sobre la orilla), CA-12e y CA-11b siguen en verde; la celda de la charca más cercana al inicio está a ≤ `max_pond_to_start_distance_m` (V9).
- [ ] CA-H031-5 (neutro): con `meander_radius_variation` = 0, `tec_meander_aperture_spread_deg` = 0 y `meander_min_width_m` = `meander_width_m`, las celdas de meandro y de charca de `valle-1` son las de la versión 6.
- [ ] CA-H031-6 (determinismo): dos generaciones iguales dan el mismo hash; `GeneratorVersion` = 7 y dorados nuevos.
- [ ] CA-H031-7 (visual): captura cenital de la charca y de un meandro de la semilla `development` comparada con la anterior; la revisa el usuario. Una sesión sin vista lo anota y deja la historia sin cerrar.

## Archivos de producción (contados contra el código del 2026-12-19: 4)
- `src/Simulation/MapGeneration/AbandonedMeanders.cs` (`Arc` `:42-61` con radio y ancho por vértice; `Carve` `:97-110` con medio ancho local; `Place` `:67-93` con la apertura)
- `src/Simulation/MapGeneration/StartPond.cs` (`Build` `:49-63` con rolls; boca desde el primer punto del arco; `Carve` `:71-86` con ancho local)
- `src/Simulation/MapGeneration/MapSkeleton.cs` (`:123`, pasa `rolls.Meanders` a `StartPond.Build`)
- `src/Simulation/MapGeneration/GeneratedMap.cs` (`GeneratorVersion` 6 → 7)
- Tests: `LandformTests.cs` (reescribir `Meander_IsAnArcOfItsRadiusAndWidth` `:169-190`), `ValleyGuarantees.Start.cs`, `ValleyHashTests.cs`.

## Fallo inicial esperado
`Meander_IsNotACircle` (CA-H031-1): `Assert.True(spread >= 4.5)` falla con `spread` ≤ 1,42 m (la tolerancia de la rejilla del círculo de hoy), con las firmas que reciben `Rolls` ya compilando.

## Hash y soak
El hash del valle **cambia** (versión 7). Cambian las celdas del mapa estático del agua (meandros y charca), que usa hidrología: el asentamiento del agua y el punto del día 1 12:00 cambian. Línea base en la 032.

## Preguntas
- `[PREGUNTA]` Si el usuario prefiere la alternativa 2 de la propuesta (espiral de Euler, sin orilla irregular), cambian el alcance y CA-H031-1/2.

## Dependencias
- Depende de: aprobación y propagación de la propuesta; historias 033 y 030 (`Wander.cs`, versión 6)
- Desbloquea: historia 032

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (en la 032, tras renovar la línea base).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario (CA-H031-7).
