# Historia 030: Ramblas con trazado natural

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Bloqueada (hasta que el usuario apruebe el cambio de especificación de `production/informes/decisiones/2026-12-19-formas-naturales-propuesta.md`, pase `/propagate-design-change` y esté hecha la 033)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: (por asignar)
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-19

## Contexto
**Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobado, 2026-12-12; regla 4, viñeta de ramblas, y F2, en la versión propagada)
**Pruebas**: `pruebas.md` de generación: CA-04c, CA-07e (reescrito), CA-12c, CA-12d, CA-12h
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 (aprobado, 2026-12-01) D1, D4, D6, D8 (versión del generador), D9; ADR-0005 (claves de azar)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Azar solo por `Rolls` del propósito `mapgen.wadis` (clave: rambla y nodo); sin `System.Random` ni orden de hash.
- Prohibido: relajar un criterio para que pase.

## Hoy
Rectas de cabeza a boca, perpendiculares al eje: `DryStreams.cs:165-182` (puntos), `:88-89` y `NoiseMask.cs:65` (tallado y máscara por el segmento cabeza-boca); ancho y fondo constantes.

## Alcance
Trazado de la propuesta (b): t(d) = t₀ + desvío(d), ruido de valor 1D por nodos cada `wadi_wander_wavelength_m`, |desvío| ≤ min(`wadi_max_wander_m`, medio hueco libre), rumbo a ≤ `wadi_max_turn_deg` de la perpendicular, recto en los últimos `tec_wadi_straight_mouth_m`; ancho de `wadi_head_width_m` a `max_wadi_width_m` y fondo de `wadi_head_depth_m` a `wadi_depth_m`, crecientes aguas abajo. Tallado y máscara por distancia a la polilínea (con su abscisa curvilínea), no al segmento. Sin afluentes (`[PREGUNTA]` de la propuesta: recomendado no ahora).

## Criterios de aceptación
- [ ] CA-H030-1 (sin recta): en las semillas de prueba, fuera de los últimos `tec_wadi_straight_mouth_m` + medio lecho seco, ninguna rambla tiene un tramo de más de 150 m cuyo rumbo varíe menos de 3°, y la sinuosidad (longitud / cuerda) de cada una es ≥ 1,03.
- [ ] CA-H030-2 (curvatura): el radio de curvatura del eje, medido sobre ventanas de 3 vértices separados 10 m, es ≥ 30 m en todo punto.
- [ ] CA-H030-3 (siempre baja): a lo largo del eje, |d| decrece estrictamente de vértice a vértice y el ángulo entre rumbo y perpendicular al eje es ≤ `wadi_max_turn_deg` (+ 1° de rejilla); CA-04c (F2 con `min_wadi_gradient`, última celda en el cauce) sigue en verde.
- [ ] CA-H030-4 (desvío acotado): |t − t₀| ≤ `wadi_max_wander_m` en cada vértice; ninguna celda de una rambla es de otra rambla, de un meandro o de la charca; CA-12h en verde.
- [ ] CA-H030-5 (sección): el ancho medido (CA-12c) es ≤ `max_wadi_width_m` y no decrece aguas abajo más de una celda; el fondo bajo la superficie a media anchura crece de `wadi_head_depth_m` a `wadi_depth_m` (CA-07e reescrito, con ε) fuera de los tramos de escarpe y boca; CA-12d (1) y (2) en verde.
- [ ] CA-H030-6 (neutro): con `wadi_max_wander_m` = 0, `wadi_head_width_m` = `max_wadi_width_m` y `wadi_head_depth_m` = `wadi_depth_m`, las celdas de rambla de `valle-1` son las de hoy (versión 5).
- [ ] CA-H030-7 (determinismo): dos generaciones de `valle-1` con los mismos datos dan el mismo hash; `GeneratorVersion` = 6 y los dorados nuevos fijados en `ValleyHashTests`.
- [ ] CA-H030-8 (tiempo): la generación de 4 km no tarda más de un 10 % sobre la de la versión 5 en la misma máquina (medido, anotado en Evidencias).
- [ ] CA-H030-9 (visual): captura cenital de la semilla `development` comparada con la anterior (`production/informes/capturas/2026-12-19-diagnostico-relieve-s1-formas.png`); la revisa el usuario. Una sesión sin vista lo anota y deja la historia sin cerrar.

- [ ] TD-420: `[PREGUNTA para el usuario, al aprobar el cambio de especificación]` Las ramblas quedan en ≤ 0,16 m de hondo en los 120 m del lecho seco porque la boca cumple la pendiente de cruce de las orillas (CA-12d) y el fondo siempre baja (CA-04c). ¿Se exime la boca de la rambla de CA-12d, como la de la charca? Recomendada: sí; con sí, esta historia comprueba que el fondo a 60 m de la boca queda al menos a la mitad de `wadi_depth_m`. Con no, TD-420 se cierra como comportamiento especificado.

## Archivos de producción (contados contra el código del 2026-12-19: 5)
- `src/Simulation/MapGeneration/DryStreams.cs` (trazado `:165-182`, lechos `:217-238`, tallado `:83-118`, reserva `:121-138`)
- `src/Simulation/MapGeneration/NoiseMask.cs` (máscara de ramblas `:63-67`)
- `src/Simulation/MapGeneration/Polyline.cs` (proyección con distancia y abscisa curvilínea; candidatos por tramo si CA-H030-8 lo pide)
- `src/Simulation/MapGeneration/Wander.cs` (nuevo: desvío 1D por nodos con `Rolls`; lo reutiliza la 031)
- `src/Simulation/MapGeneration/GeneratedMap.cs` (`GeneratorVersion` 5 → 6, `:25`)
- Riesgo: si el ancho variable obliga a tocar `WadiSection.cs`, son 6: se para y se consulta.
- Tests: `LandformTests.cs` (reescribir `WadiWalls_OverAScarp…` `:196-231` y `BedBeside` `:306` con la tangente local), `ValleyGuarantees.River.cs` (CA-07e y los nuevos), `ValleyHashTests.cs` (`:36`).

## Fallo inicial esperado
`Wadi_HasNoStraightReach` (CA-H030-1): `Assert.True(longest <= 150)` falla con `longest` ≈ 800-1066 m en `valle-1` (las rectas de hoy), con `Wander` y las firmas ya compilando.

## Hash y soak
El hash del valle **cambia** (versión 6; dorados `CB6CFE5519777441`/`0A9AE32426D68831` sustituidos). El punto del soak del día 1 12:00 (`f0111ffd7b28c296`) cambia: la línea base se renueva en la 032, con el OK del usuario; aquí solo se comprueba el determinismo (CA-H030-7).

## Dependencias
- Depende de: aprobación y propagación de la propuesta; historia 033
- Desbloquea: historia 031 (reutiliza `Wander.cs`; comparten `GeneratedMap.cs` y los dorados: van en cadena, no en paralelo) y 032

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (en la 032, tras renovar la línea base).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario (CA-H030-9).
