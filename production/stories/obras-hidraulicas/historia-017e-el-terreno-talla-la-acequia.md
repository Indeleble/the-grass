# Historia 017e: El terreno talla la acequia por píxel

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: sesion/r1132-tallar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1116: partida de la [017](historia-017-ver-la-acequia-y-su-agua.md))

## Contexto
**Origen**: opción E del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md), elegida por el usuario el 2026-12-29.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: CA-41.
**ADR**: ADR-0017 (aprobado), D5, D7 y nota del 2026-12-28; ADR-0020 (aprobado), D2 «Vista».
**Ensamblados**: Game (sombreadores) y Presentation (formas de prueba)

### Qué hay hoy (leído en el código, `5ab0ee280`)
- `dug_paint` baja por el rayo hasta el fondo, con avances de hasta 1 m: saltaría una acequia. `dug_floor` ya toma el más bajo entre lo tallado y el suelo.

## Criterios de aceptación
- [x] El suelo que ve el rayo es el más bajo entre zanja, acequia y terreno. Junto a una acequia, el avance y los pasos son los de la 017b; donde no hay tesela de acequia, son los de hoy.
- [x] Sin teselas de acequia, 0 píxeles distintos en las vistas de `DugTrial`.
- [x] `DugTrial` enseña los casos del prototipo sobre Terrain3D: 0,5 y 1 m a 0°, 20° y 45°; arcos de 2, 5 y 20 m; T, Y y cruce; en ladera y sobre relieve irregular; y la boca en una zanja de 2 m.
- [x] Con fondo magenta (`--dug-gaps`), 0 píxeles sin dibujar. Un objeto dentro de la acequia se ve bien tapado, y la sombra del sol cae sobre el talud y el fondo.
- [x] **GPU** con el medidor de la 017a: terreno ≤ 2,5 ms en la peor vista, también con acequias cada 4 m a pantalla llena. Si no cabe, se para y se informa.
- [ ] **Captura** (la revisa el usuario), a 10 y 40 m, con cámara alta y baja: bordes sin dientes; 0,5 y 1 m se distinguen a 40 m; uniones sin huecos.
- [ ] Revisión de `godot-shaders-specialist` antes de `Implementada`.

## Archivos
Producción: 7 (la ficha contaba 4; el séptimo, `DugFieldTile.cs`, lo pide el arreglo 1 de la revisión).
- src/Game/Terrain/ditch_field.gdshaderinc (nuevo)
- src/Game/Terrain/dug_field.gdshaderinc (refactor: la lectura de un campo, para las dos; la usa también la lámina)
- src/Game/Terrain/terrain_surface.gdshader
- src/Game/Terrain/Trial/DugTrial.cs (`--dug-ditches`)
- src/Game/Terrain/Trial/DugTrial.Gpu.cs (vistas y parte «sin acequias»)
- src/Presentation/View/DugTrialShapes.cs
- src/Presentation/View/DugFieldTile.cs (tolerancia entre soleras)
Tests: DugTrialShapesTests.cs, DitchFieldTests.cs.

## Fuera de alcance
- El valle (017f), el agua (017h) y las rayas de lejos (017j).

## Dependencias
- Depende de: 017a (con su objetivo cumplido) y 017d.
- Desbloquea: 017f, 017h y 017j.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Evidencias
**Exigido**: capturas revisadas por el usuario, medida de GPU y revisión de sombreadores.
**Fallo inicial** (solo de las formas de prueba; lo visual no lleva test): `dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~DugTrialShapesTests"`: `Ditches_…` y `DenseDitches_…` fallan con `System.NotImplementedException`; 1 pasa.
Arreglo 1 de la revisión: `Update_OfACrossingWithNearlyTheSameBed_LeavesNoBumpOnTheBottom`, 4 casos: `Assert.InRange() Failure: Range: (0 - 1), Actual: 24` (mm de resalte).
**Verde final** (2026-12-29, tras los arreglos): `dotnet build TheGrass.sln -m:1` 0 avisos; `dotnet format --verify-no-changes` sin cambios; `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: 3.747 de Presentation y 11.634 de Simulation (1 omitido), 0 fallos. Lentas de `Presentation.Tests/View` en Release: 2 de 2. Sin hash: solo presentación.
**Capturas** (2026-12-29, en `production/informes/evidencias/obras-hidraulicas-017e/`; **las revisa el usuario**, la sesión no las da por aprobadas):
- `DugTrial -- --dug-ditches --dug-shots`: 21 vistas `ditch-*` (nueva, `ditch-grazing`, a ras a lo largo de una). `sun-low-*`: con `--dug-low-sun`.
- Las 11 vistas sin acequias, antes y después: idénticas byte a byte.
- Con `--dug-gaps`, 21 vistas: 0 píxeles sin dibujar (magenta no unido al cielo).

**GPU** (`gpu.txt`; RTX 4070 portátil, 1080p, sin otra compilación; `--dug-ditches --dug-gpu`, vista a vista con `--dug-gpu-view=`):

| Vista | `main` | Sin construir acequias | Con acequias, antes de la revisión | Con acequias, ahora |
|---|---|---|---|---|
| 150 m, zanjas | 0,75 | 0,81 | 0,90 | 0,90 |
| Junto al cruce (la peor) | 1,58 | 1,78 | 2,36 | **2,26** |
| A ras | 1,13 | 1,28 | 1,53 | 1,54 |
| Acequias cada 4 m, 10 m | — | — | 2,04 | 1,55 |
| Acequias cada 4 m, 40 m | — | — | 1,40 | 1,24 |
| Acequias cada 4 m, a ras | — | — | 1,75 | 1,38 |

Cabe en 2,5 ms, con 0,24 de margen. No llega a las metas de la investigación (≤ 2,0 con acequias; acequias ≤ +0,35: son +0,47 junto al cruce). El valle con hierba y caminos no se ha medido con acequias (017i).

**Desviaciones y decisiones propias**:
- Junto a una acequia el avance es `max(0,1 m, distancia al borde)`: dentro y en el borde, el de la 017b; fuera, hasta el borde, que no puede saltarse. `[PREGUNTA: aplicada la recomendada]`
- Dentro de la acequia el avance también llega hasta el borde (`abs` de la distancia).
- Los pasos: los 64 de la 017b solo mientras el rayo está junto a una acequia; si no, los 32 de hoy.
- C3, solo para las acequias: el rayo llega a 1/4 de píxel del suelo; y un píxel tan ancho como hondo es la acequia (0,3 m, sacado de `data/`) solo se pinta, sin rayo ni profundidad. No se ha puesto tope de pasos por distancia ni se ha medido C3 por separado. Las rayas de lejos siguen (017j). `[PREGUNTA: aplicada la recomendada]`
- La acequia lleva el color de las zanjas.
- Las acequias de prueba son inventadas: sobre la ladera la solera sigue al terreno, sin pendiente de obra.

**Para quien mire las capturas y para la revisión de sombreadores**:
- Sin suavizado de bordes, igual que las zanjas: a 4 aumentos el borde se escalona píxel a píxel.
- Lejos (más de unos 60 m) las de 0,5 m salen a trozos (`ditch-dense-40`, `ditch-150`): 017j.

## Revisión de código
**`godot-shaders-specialist` (2026-12-29): 5 hallazgos. Falta su repaso y la revisión de antes de integrar.**

| Hallazgo | Comprobado | Arreglo |
|---|---|---|
| 1 Resalte en los cruces | Sí: 24 mm con soleras a 0,1 mm | `DugRuling` solo recorta si difieren más de 2 cm; con test, y otro de que no vuelve la ranura |
| 2 Motas al pie | La causa era otra: el sesgo por la normal de la sombra de Godot saca el punto del talud a la sombra de enfrente. Sin sesgo no hay motas | En las acequias, `NORMAL` es la del terreno y la del talud va en `NORMAL_MAP`. Además, junto a una acequia se biseca con `gap < 0` |
| 3 Pasos agotados | Sí: 213 píxeles en `ditch-grazing`, 92 en `ditch-low` | El punto baja al suelo; 0 píxeles en acequias |
| 4 `closing` de la entrada | Sí, por lectura | Se calcula en cada paso |
| 5 Coste junto al cruce | Sí, sombras: 1,68 de 2,36 ms, y 0,54 de los 0,60 que añaden las acequias | Rayo de sombra propio de la acequia: acaba justo bajo tierra, sin afinar. La sombra se conserva |

- **Probado y no aplicado (junto al cruce):** leer el campo una sola vez en sombras (sube el pase de cámara 0,17 ms); leer las acequias solo al acabar el rayo de la zanja (−0,03 a −0,07 ms, no compensa); **quitar la sombra de las acequias: 2,16 ms, solo −0,09**.
- **Propuesta, fuera de esta historia:** el mismo rayo barato para la sombra de las zanjas deja el cruce en 1,97 ms, pero cambia las vistas de hoy (`deep` 18.147 píxeles y `plug` 25.621, de 746.496): hay que mirarlas antes.
- **De antes, sin tocar para no cambiar las vistas sin acequias:** en el labio de las zanjas hay rayos que agotan los 32 pasos (hasta 5.428 píxeles en `deep`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
