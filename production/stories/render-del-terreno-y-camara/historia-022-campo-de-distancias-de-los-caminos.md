# Historia 022: El campo de distancias de los caminos, por teselas

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista. /story-readiness del 2026-12-18 contra `main` en 10f30d6c: herramientas-de-trazado 013a **Hecha** (2026-12-17; `PublishedRoadNetwork` con `Sections` en `src/Simulation/Publication/`); 015b Hecha. 5 archivos de producción recontados (sin tocar `src/Game`: P-T y P-S no intervienen; P-V ya en uso por la 015b). Sin hash montado ni soak (Presentation y datos fuera del hash); sin captura (lo visible es la 023). Serie con 019c y 023a en `terrain_view.jsonc`, su esquema y `TerrainViewBinding.cs`
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-022-campo-de-distancias-de-los-caminos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: D116: dibujar en el valle los caminos construidos y en obra.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), estados y requisitos visuales
**Requisitos**: TR-cam-004
**ADR**: ADR-0017 (aprobado) D7 (campo de distancias con signo por trozos de vista, actualización localizada); ADR-0010 (aprobado): la red publicada es un objeto inmutable; ADR-0011 (aprobado): lógica sin Godot.
**Ensamblado**: Presentation · **APIs de Godot**: Ninguna

**Comprobado en el código (main, 2026-12-14)**: cada tramo de `RoadNetwork` guarda eje (`Mm2`), ancho (`WidthMm`), tipo y estado (`RoadSection`, `RoadSectionCondition`). La red **no guarda los polígonos** de tramos ni de uniones de ADR-0016 D4: `JunctionPieces` se calcula al validar un plano y no queda en el estado. Nada de caminos se publica todavía (herramientas-de-trazado 013). `src/Presentation/View/` ya existe.

`[PREGUNTA: aplicada la recomendada: mientras la red no guarde las piezas, el campo se calcula sobre el eje con su ancho (las uniones salen redondeadas, sin la plataforma de ADR-0016 D4); cuando las guarde, solo cambia la entrada del generador]`
`[PREGUNTA: aplicada la recomendada: el generador vive en Presentation, para probarlo sin Godot; ADR-0017 D7 lo sitúa en Game, que queda solo con subir la tesela]`

## Criterios de aceptación
- [ ] CA-H022-1: para un trozo de 32 m, los tramos publicados que lo tocan dan una tesela de distancias con signo a su borde (negativa dentro), a la resolución de los datos; un trozo sin camino no tiene tesela.
- [ ] CA-H022-2: se dibujan los tramos construidos, en obra, cortados, en sustitución y en desmantelamiento, y los bloqueados con la obra empezada; no se dibujan los confirmados sin empezar, los estados finales ni las pasarelas (son mallas, D7).
- [ ] CA-H022-3: la tesela lleva un segundo canal que distingue construido de en obra.
- [ ] CA-H022-4: dos teselas vecinas coinciden en su borde común, y en una unión de tres ramas no quedan huecos.
- [ ] CA-H022-5: al cambiar la red, solo se marcan las teselas de los tramos añadidos, quitados o cambiados (con su margen); la tesela regenerada es igual a la que sale de generarlo todo.
- [ ] CA-H022-6: un tramo que desaparece deja sin tesela los trozos que se quedan sin camino.
- [ ] CA-H022-7: la resolución y el margen salen de `data/game/terrain_view/`; un valor no positivo hace fallar la carga nombrándolo.

## Archivos
- src/Presentation/View/RoadFieldTile.cs (nuevo: generador de una tesela)
- src/Presentation/View/RoadFieldTracker.cs (nuevo: teselas sucias al cambiar la red)
- data/game/terrain_view/terrain_view.jsonc (de 015b)
- data/game/terrain_view/terrain_view.schema.json
- src/Content/TerrainViewBinding.cs (de 015b)
- tests/Presentation.Tests/View/RoadFieldTests.cs (nuevo)

## Fuera de alcance
Subir la tesela y el sombreador (023); el fantasma y el plano sin confirmar (herramientas-de-trazado 018); barro, desgaste y uso; pasarelas; acequias.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende solo de: herramientas-de-trazado [013a](../herramientas-de-trazado/historia-013a-red-publicada-tipo-y-publicador.md) (tipo y publicador de la red; no espera a 013b). Los datos del terreno dibujado (015b de esta épica) ya están hechos.
- Desbloquea: 023.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 023)
- [ ] /revisar-codigo aprobado.
