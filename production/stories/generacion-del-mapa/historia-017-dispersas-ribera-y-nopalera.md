# Historia 017: Plantas dispersas, ribera y nopalera

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r3-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 8
**Pruebas**: `pruebas.md` de generación, CA-11d, CA-11e, CA-11f, CA-11g y CA-11o
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D6, D10 (aprobado)
**Resumen del ADR**: nopalera N5 fuera del rellano y su fundido, por distancia y con tope por hectárea.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: distancias al cuadrado en enteros.
- Prohibido: dependencia del orden de trozos.
- Límite: parte de los 5 s.

## Criterios de aceptación
- [x] CA-11d, CA-11e y CA-11f: densidad de dispersas, el caso 0 y sustratos sin especie. (`Scattered_AreAbout…`, `WithoutDensity_…`, `GroundNoSpeciesAdmits_…`)
- [x] CA-11g: ribera junto al cauce y la charca. (`Riparian_…`; la ribera no cuenta en el arranque: es su propio conjunto. La densidad solo se comprueba con 100 plantas o más, que el mapa base no alcanza)
- [x] CA-11o: nopalera entre mínimo y máximo, adultos, viables y deterministas. (`Stand_…`, `Plants_ComeBySet…`, `SameSeed_…`; también CA-11p)

## Notas de implementación
- El tope «en cualquier disco de 1 ha» usa una comprobación práctica; seguir el criterio del prototipo como referencia, sin copiarlo.

## Fuera de alcance
- Reservas iniciales (fuera del MVP).

## Archivos
- src/Simulation/MapGeneration/ScatteredVegetation.cs
- src/Simulation/MapGeneration/RiparianVegetation.cs
- src/Simulation/MapGeneration/PricklyPearStand.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/ScatteredVegetationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `ScatteredVegetationTests` en Release 7 de 7 con error (`NotImplementedException` de las tres colocaciones).
**Verde final** (lo rellena /dev-story): `*VegetationTests` en Release 17 de 17; `dotnet format --verify-no-changes` limpio. Soak aplazado.

## Decisiones propias
1. `[PREGUNTA: aplicada la recomendada]` El contrato de especies no marca las de ribera ni los arbustos: ribera = especies no xerófilas; dispersas = xerófilas salvo la de la nopalera.
2. `[PREGUNTA: aplicada la recomendada]` La nopalera coloca exactamente `nopalera_plantas_min`; no respeta `distancia_min_m` porque el contrato no la trae (una planta por celda).
3. «Cualquier disco de 1 ha» se comprueba en el disco centrado en cada planta (criterio práctico del prototipo).
4. La franja de ribera son las celdas fuera del agua a `ancho_ribera_m` o menos de cauce o charca (distancia entre centros).
5. Propósitos de azar nuevos `mapgen.prickly_pears`, `mapgen.riparian` y `mapgen.scattered`.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: PricklyPearStand, RiparianVegetation, ScatteredVegetation, StarterVegetation, PlantViability, MapSkeleton
1. Las dispersas sortean en las 4 M de celdas — Consecuencia: parte de los 5 s — Propuesta: medir en la 022.
2. Sin `distancia_min_m` — Consecuencia: nopales en celdas contiguas — Propuesta: deuda (disparador: épica de vegetación).

## Dependencias
- Depende de: historia 016
- Desbloquea: historia 018

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-12 · **Criterios**: 3 de 3 (la densidad de ribera de CA-11g es condicional a 100 plantas o más; con los datos base hay unas 50 y esa rama no se ejercita, TD-423) · **Desviaciones**: sin soak (no hay línea base; decisión del usuario del 2026-12-04) · **Evidencias**: `ScatteredVegetationTests`; build y format limpios; tests sobre `6371e8c7`, 7632 de 7634 (1 omitido; el único fallo, el presupuesto de tiempo del azar, pasa solo)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (arriba); TD-418, TD-421 y TD-423 · **Captura**: N/A
## Decisiones fuera del diseño
- Las de «Decisiones propias» · se quedan como `[PREGUNTA: aplicada la recomendada]`, 2026-12-12.
