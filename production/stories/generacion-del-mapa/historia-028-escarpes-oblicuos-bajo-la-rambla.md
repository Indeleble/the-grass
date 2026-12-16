# Historia 028: CA-05d en los escarpes que cruza una rambla

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] CA-05d en `valle-65` con `pendiente_cauce_min` 0,005 (`GeneratorVersion` 5). — `Guarantees_HoldOnTheSteepestChannelBesideAWadi` y barrido de 100 semillas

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

**Verde final**: batería completa PASS del 2026-12-16 sobre `b12ea44a` (8893 + 1439 tests, `production/informes/baterias/2026-12-16-bateria.md`); módulo `MapGeneration` sobre `a01461c3`: 181/181 (Debug, sin los `HundredSeeds_*`, que son `Explicit`).

## Decisiones propias
1. En escarpe oblicuo la rambla es menos honda (mínimo 0,66 de `profundidad_rambla_m`). CA-07e solo mide terrazas. Sustituida por la corrección de `valle-65` (D25).

## Corrección de `valle-65` (sesión r34)
**Fallo inicial** (`619c033b`): `valle-65: CA-05d (1): soft scarp 0,21 at (2157, 2475)`.
**Causa**: las paredes de la rambla pasaban la pendiente natural en diagonal sobre el escarpe oblicuo, el remate las marcaba como roca y la celda de al lado se quedaba sin vecino empinado.
**Arreglo** (`143dade6`): profundidad mínima sobre escarpe oblicuo 0,66 → 0,38 y la caída transversal se cuenta un 10 % mayor (`CrossSlopeMargin` 1,1). El refactor de la sección a `WadiSection.cs` va aparte (`36daa58b`).
Decidido por el usuario (D25, 2026-12-12): menos honda antes que relajar CA-05d; el aspecto se revisa cuando haya vista. Sustituye a la decisión 1: en los escarpes muy oblicuos la rambla puede quedarse en 0,38 m de 1 m, **también con los datos base** (el relieve base cambia). Alternativa sin medir: no colocar ramblas en los tramos oblicuos (mueve las ramblas de casi todas las semillas).
**Barrido de 100 semillas** (Release): datos base y pendientes 0,0002 y 0,005 sin fallos.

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
- [x] /revisar-codigo aprobado (con sugerencias).

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: DryStreams, WadiSection, ValleyProfile, GeneratedMap
1. `valle-65` incumplía CA-05d — Consecuencia: CA-04b no se cumplía — Propuesta: arreglado en `143dade6`.
2. Las constantes técnicas de la rambla (recuperación 0,1, mínimo 0,38, margen 1,1, 0,3 sobre el lecho, alcance 0,25) están ajustadas midiendo — Consecuencia: con otros datos o mods CA-05d o CA-12c pueden fallar — Propuesta: deuda (disparador: cambio de ancho o profundidad de rambla, o de pendiente de escarpe).
3. `DryStreams` pasaba de 300 líneas — Consecuencia: costaba cambiar la sección — Propuesta: arreglado en `36daa58b`.

Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: DryStreams, WadiSection, ValleyProfile, GeneratedMap, ValleySeeds, ValleyHashTests · Pasada del módulo: sin hallazgos nuevos propios; la sugerencia 2 sigue vigente con su disparador (ver también 024 punto 3 y 027 punto 1).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED o APPROVED WITH SUGGESTIONS; CA-27 de la 019 resuelto por la 026 (verificado)
