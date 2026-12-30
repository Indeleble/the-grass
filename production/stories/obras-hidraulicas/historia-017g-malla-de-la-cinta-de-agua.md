# Historia 017g: La malla de la cinta de agua a lo largo del trazo

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1200-cinta
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1116: partida de la [017](historia-017-ver-la-acequia-y-su-agua.md))

## Contexto
**Origen**: opción E del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md), elegida por el usuario el 2026-12-29.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: CA-41 (dónde está el agua).
**ADR**: ADR-0017 (aprobado), D5, D7 y nota del 2026-12-28; ADR-0020 (aprobado), D2 «Vista».
**Ensamblados**: Presentation, sin Godot

### Por qué una cinta
La lámina del juego tiene un vértice cada 4 m y busca el agua de zanjas de 2 m o más. La de prueba, una malla de 0,25 m, no vale para el mapa entero. La cinta solo existe donde hay acequia. **No está probada en el prototipo**: es su recomendación.

## Criterios de aceptación
Test antes en todos; aserción que falla en el primero: una recta de 10 m da 0 vértices.
- [ ] Por trozo de vista, una tira de triángulos sobre el trazo, más ancha que la boca de la acequia en ese punto, para que la recorte la forma y no la malla.
- [ ] El ancho sale de `PublishedDitch`, no del tipo: casos de 0,2, 0,5 y 1 m (r1137).
- [ ] En una boca (la solera por encima del terreno de la celda de fuera), la cinta acaba en la cara de la orilla: no entra en el hueco `[PREGUNTA: aplicada la recomendada: la caída no se dibuja aparte]`.
- [ ] Cada vértice lleva las dos celdas de la cadena entre las que está y su peso (la celda *k* está en *k* · T/n; son las de `PublishedDitch.Cells`, n + 1 en orden desde el inicio del trazo, y n es `Faces.Count`), nunca celdas de fuera de la cadena. Los dos bordes de una misma sección llevan los mismos valores: el nivel no cambia a lo ancho.
- [ ] En arcos de 2 m no hay triángulos del revés. En la frontera entre trozos las secciones coinciden, sin hueco ni solape.
- [ ] En una unión, cada acequia trae su cinta; donde se cruzan se marca cuál dibuja, para que no se sumen dos transparencias.
- [ ] Solo se rehacen los trozos que dice `DitchMirror`.

## Archivos
Producción: 2 (≤ 5).
- src/Presentation/View/DitchWaterRibbon.cs (nuevo: la malla de un trozo)
- src/Presentation/View/ValleyDitches.cs (guarda las cintas; si la 017f no está, se crea aquí)

## Fuera de alcance
- Dibujarla (017h). La interpolación en el tiempo: la vista no interpola el agua (ADR-0010 D9).

## Dependencias
- Depende de: 013 (con las caras y las celdas de la cadena, ya publicadas en su rama) y 017c (la boca en cada punto).
- Desbloquea: 017h. En serie con 017f (comparten `ValleyDitches.cs`).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Evidencias
**Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchWaterRibbonTests" -m:1`,
con `ValleyDitches` solo como firmas: 14 fallan, 0 pasan.
- `Update_OfAStraightDitch_GivesVerticesAlongIt` (recta de 10 m): `Assert.NotEmpty() Failure: Collection was empty`.
- `Update_OfADitchOverTwoChunks_…`: `Assert.Equal() Failure: Collections differ — Expected: [0, 1], Actual: []`.
**Verde final** (lo rellena /dev-story):
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
