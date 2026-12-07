# Historia 017: Índice por trozo de la red y candidatos para el punto del eje

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-geometria-017
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), pilares y uniones junto a un camino
**Pruebas**: criterios de validación 1 y 2 de ADR-0015
**Requisitos**: TR-cam-008 (búsqueda de pilares junto a un camino)
**ADR**: ADR-0015 (estado: aprobado), D1; ADR-0016 (estado: aprobado), D10; ADR-0008 (estado: aprobado), D6
**Resumen del ADR**: los tramos de la red usan la lista por trozo de ADR-0008 D6, sin otra estructura; el índice acota candidatos y `ClosestPointOnAxis` decide en milímetros; el índice es derivado y reconstruido = incremental.
**Versión del ADR**: ADR-0015 2026-12-07 · ADR-0016 2026-12-02 · ADR-0008 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: índice derivado con «reconstruido = incremental»; clave total que acaba en id.
- Prohibido: recorrer toda la red para una consulta con índice.
- Límite: sin presupuesto propio; el del imán y los pilares se mide en la herramienta de caminos.

## Criterios de aceptación
- [ ] CA-GEO017-1: GIVEN polilíneas muestreadas al azar (semilla fija) WHEN se dan de alta THEN cada tramo está en todos los trozos que toca su eje y en ningún otro, incluido un eje sobre el borde entre dos trozos y uno que cruza una esquina.
- [ ] CA-GEO017-2: tras altas, cambios y bajas aleatorias, el índice es igual al construido desde cero.
- [ ] CA-GEO017-3: GIVEN un punto y un radio en mm THEN el tramo más cercano hallado con el índice es el mismo que recorriendo toda la red (empate: menor id), y sin ninguno dentro del radio no hay resultado.
- [ ] Determinismo: independiente del orden de alta.

## Notas de implementación
- Reutiliza `ChunkIndex<TId>` de entidades 011; no crea otra estructura.
- `[PREGUNTA: aplicada la recomendada: se indexa por el eje, no por el ancho; quien consulta suma el medio ancho al radio]`

## Fuera de alcance
- La red de caminos como estado y su evaluador (épica de caminos); el imán (Presentación); canales (obras hidráulicas).

## Archivos
- src/Simulation/Geometry/NetworkChunkIndex.cs
- tests/Simulation.Tests/Geometry/NetworkChunkIndexTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
```
dotnet test TheGrass.sln --filter "FullyQualifiedName~NetworkChunkIndexTests"
Con error ...NetworkChunkIndexTests.RandomSampledAxes_AreInEveryChunkTheyTouchAndInNoOther
Con error ...NetworkChunkIndexTests.NearestWithTheIndex_IsTheNearestOfTheWholeNetwork
   System.NotImplementedException : The method or operation is not implemented.
Con error! - Con error: 27, Superado: 0, Omitido: 0, Total: 27
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-005-muestreo-de-arcos.md; production/stories/geometria-compartida/historia-009-punto-del-eje-mas-cercano.md; production/stories/entidades/historia-011-indices-espaciales-y-reservas.md
- Desbloquea: evaluador de caminos y pilares (épica de caminos, sin crear)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
