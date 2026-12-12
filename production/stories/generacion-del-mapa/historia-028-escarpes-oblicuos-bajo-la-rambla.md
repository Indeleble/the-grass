# Historia 028: CA-05d en los escarpes que cruza una rambla

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Implementada
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r25-generacion
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), reglas 3 a 5
**Pruebas**: `pruebas.md` de generación, CA-04c, CA-05d y CA-12f
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D2 y D9 (aprobado)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinismo; la salida que cambia sube `GeneratorVersion`.
- Prohibido: relajar un criterio para que pase.

## Criterios de aceptación
- [x] CA-05d se cumple en las semillas de la historia 024 (`valle-25`, `26`, `43`, `45`, `49`, `54`, `58`, `80`, `93`) y en las que destapa D13.
- [x] Las celdas del eje siguen a la cota de su lecho (CA-04c) y las paredes sobre escarpe no superan la pendiente natural máxima.
- [x] `GeneratorVersion` 4 (una sola subida para las historias 027 a 029) y hashes nuevos.

## Causa
Tras el fundido de la llanura junto a la curva del inicio, los escarpes van oblicuos al eje (hasta 0,13 m/m de caída a lo ancho de la rambla). El lecho se calculaba sobre el eje, así que en el lado alto quedaba un escalón de hasta 0,4 m que el remate marcaba como roca: el escarpe de al lado perdía su vecino empinado. Además, la rejilla deja sin vecino empinado algunas celdas pegadas a la pared.

## Implementación
- El perfil entrega la caída transversal de cada escarpe (`ProfileSample.CrossSlope`, derivada del ancho de la llanura).
- En escarpe, la rambla se talla respecto al terreno de cada celda; el corte muere en el borde de la huella y la pared descuenta la caída transversal.
- El lecho declarado usa la misma profundidad y la recupera poco a poco en el llano de debajo.
- Una celda de escarpe a menos de 0,25 m de la huella es de la rambla.
- Constantes técnicas, comentadas en el código: recuperación 0,1 m/m, profundidad mínima 0,66, alcance 0,25 m, 0,3 m sobre el lecho.

## Archivos
- src/Simulation/MapGeneration/DryStreams.cs, ValleyProfile.cs, GeneratedMap.cs
- tests/Simulation.Tests/MapGeneration/ValleySeeds.cs, ValleyHashTests.cs

## Evidencias
**Fallo inicial** (generador anterior, semillas difíciles): `valle-25: CA-05d (1): soft scarp 0,18`, `valle-54: CA-05d (1): soft scarp 0,17`.

## Decisiones propias
1. En escarpe oblicuo la rambla es menos honda (mínimo 0,66 de `profundidad_rambla_m`). CA-07e solo mide terrazas. `[PREGUNTA: aplicada la recomendada; revisar el aspecto cuando haya vista]`

## Dependencias
- Depende de: historias 024 y 027
- Desbloquea: historias 010 y 019

## Verde
`dotnet test TheGrass.sln -c Release`: 1119 + 6761 superados, 2 omitidos; build y formato sin warnings.

## Barrido de 100 semillas
Release, 47 min. Pasan los datos base y la pendiente 0,0002 (todas las garantías), drenaje, afloramientos, orillas y hash. Con pendiente 0,005 queda una celda: `valle-65: CA-05d (1): soft scarp 0,21 at (2157, 2475)` (mínimo 0,2126). El canal profundo (CA-27) sigue fallando, como se esperaba (026).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario (sin vista todavía).
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: CHANGES REQUIRED · Archivos: DryStreams, ValleyProfile, GeneratedMap, ValleyHashTests
1. `valle-65` con `pendiente_cauce_min` 0,005 incumple CA-05d en una celda — Consecuencia: CA-04b no se cumple en las 100 semillas — Propuesta: pendiente; el arreglo cambia la salida y pide repetir el barrido.
2. Las cuatro constantes técnicas de la rambla (0,1, 0,66, 0,3, 0,25) están ajustadas midiendo sobre los datos base y los dos extremos de pendiente — Consecuencia: con otros datos o mods CA-05d o CA-12c pueden fallar — Propuesta: deuda (disparador: cambio de ancho o profundidad de rambla, o de pendiente de escarpe).
3. `DryStreams` pasa de 300 líneas y `Carve` de 30 — Consecuencia: cuesta más cambiar la sección de la rambla — Propuesta: refactor aparte (sacar `Section` a su archivo) junto con la 026.
