# Historia 024: Paredes de rambla sobre escarpe (C2 y C5)

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r20-fix-generacion
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), reglas 3 a 5
**Pruebas**: `pruebas.md` de generación, CA-05d y CA-12f
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D2 y D9 (aprobado)
**Diagnóstico**: `production/informes/revisiones/diagnostico-generacion-garantias-2026-12-12.md`
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinismo; la salida que cambia sube `GeneratorVersion`.
- Prohibido: relajar un criterio para que pase.

## Criterios de aceptación
- [x] La pared de una rambla, combinada con la caída de un escarpe (`tec_target_scarp_slope_deg`), no supera `pendiente_natural_max_grados`.
- [ ] CA-05d se cumple en `valle-15` y `valle-21` (C5) y en las 100 semillas.
- [x] `GeneratorVersion` 3 (una sola subida, junto con la 025) y hashes de referencia nuevos.

## Archivos
- src/Simulation/MapGeneration/DryStreams.cs
- src/Simulation/MapGeneration/GeneratedMap.cs
- tests/Simulation.Tests/MapGeneration/LandformTests.cs, ValleySeeds.cs, ValleyHashTests.cs

## Fuera de alcance
- Umbral de boca (025) y canal profundo (026).

## Evidencias
**Tipo**: Lógica · **Exigido**: test antes que la implementación.
**Fallo inicial** (`dotnet test tests/Simulation.Tests -c Release --filter "FullyQualifiedName~WadiWalls_OverAScarp|FullyQualifiedName~Guarantees_HoldOnTheHardSeeds"`; 3 fallan, 4 pasan):
- `WadiWalls_OverAScarp_AreNoSteeperThanTheGroundMayBe`: pendiente combinada 0,441 frente a un máximo de 0,364.
- `valle-15: CA-05d (1): soft scarp 0,21 at (2505, 2235)` y `valle-21: CA-05d (1): soft scarp 0,21 at (1803, 3237)`.

**Verde final**: batería completa PASS del 2026-12-16 sobre `b12ea44a` (8893 + 1439 tests, `production/informes/baterias/2026-12-16-bateria.md`); módulo `MapGeneration` sobre `a01461c3`: 181/181 (Debug, sin los `HundredSeeds_*`, que son `Explicit`). El CA-05d pendiente lo cerró la 028.

## Dependencias
- Depende de: historia 023
- Desbloquea: historias 010 y 019

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Decisiones propias
1. Pared única y continua en toda la rambla (0,99·√(tan² natural − tan² escarpe) − caída del valle). Ajustarla tramo a tramo se probó y creaba un quiebro (0,371 frente a 0,364 en `valle-21`). El fondo plano pasa de 2,5 m a unos 0,4 m con los datos base. `[PREGUNTA: aplicada la recomendada del diagnóstico; revisar el aspecto de la rambla cuando haya vista]`
2. Sobre lecho seco y llanura la rambla toma toda celda a media diagonal o menos de su eje, para que no queden huecos (CA-04c).
3. `WadiCells_OnTheAxis_AreAtItsBed` compara cada celda con el lecho donde cae la celda, no en el vértice (misma tolerancia): en un escarpe el lecho baja 0,35 m entre ambos. El cambio de test va en el commit `feat`.

## Pendiente
CA-05d sigue fallando en `valle-25`, `26`, `43`, `45`, `49`, `54`, `58`, `80` y `93` (datos base). En `valle-25` la causa es un escarpe oblicuo al eje del valle: el terreno cae también a lo ancho de la rambla (unos 0,12 m/m) y se suma a la pared. Los valores son los mismos que con el generador anterior; las demás semillas no se han analizado una a una. La corrección del diagnóstico no cubre este caso y pide otra historia.

## Verde
Tests de la historia en verde; ver el barrido en la historia 019.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: DryStreams, GeneratedMap, LandformTests, ValleyHashTests
1. La pared supone terreno llano a lo ancho de la rambla — Consecuencia: CA-05d falla donde el escarpe es oblicuo — Propuesta: historia nueva (pared medida contra el terreno de cada lado).
2. El fondo plano de la rambla se estrecha a unos 0,4 m — Consecuencia: la rambla se ve distinta — Propuesta: revisión visual del usuario cuando haya vista.

Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: DryStreams, WadiSection, GeneratedMap, LandformTests, ValleySeeds, ValleyHashTests · Pasada del módulo. La sugerencia 1 quedó resuelta en la 028.
3. `WadiWalls_OverAScarp_AreNoSteeperThanTheGroundMayBe` talla sobre una muestra `ValleyForm.Terrace` (`tests/Simulation.Tests/MapGeneration/LandformTests.cs:214`) y desde la 028 la pared de un escarpe sale de otra rama (`src/Simulation/MapGeneration/DryStreams.cs:99-105`, `WadiSection.ScarpCut`) — Consecuencia: una pared demasiado empinada sobre escarpe dejaría este test en verde; solo la vería CA-05d en las semillas de la batería — Propuesta: deuda (disparador: próximo cambio de `ScarpCut` o de sus constantes), añadir el caso con muestra de escarpe.

## Cerrado por la historia 028 (2026-12-12)
CA-05d pasa en las 100 semillas con los datos base y con pendiente 0,0002; con 0,005 queda `valle-65`.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED o APPROVED WITH SUGGESTIONS; CA-27 de la 019 resuelto por la 026 (verificado)
