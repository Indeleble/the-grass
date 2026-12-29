# Historia 017e: El terreno talla la acequia por píxel

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: En curso (implementada; falta la revisión de `godot-shaders-specialist`)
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
Producción: 6 (la ficha contaba 4; `CLAUDE.md` admite 6).
- src/Game/Terrain/ditch_field.gdshaderinc (nuevo)
- src/Game/Terrain/dug_field.gdshaderinc (refactor: la lectura de un campo, para las dos; la usa también la lámina)
- src/Game/Terrain/terrain_surface.gdshader
- src/Game/Terrain/Trial/DugTrial.cs (`--dug-ditches`)
- src/Game/Terrain/Trial/DugTrial.Gpu.cs (vistas y parte «sin acequias»)
- src/Presentation/View/DugTrialShapes.cs
Tests: DugTrialShapesTests.cs.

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
**Verde final** (2026-12-29): `dotnet build TheGrass.sln -m:1` 0 avisos; `dotnet format --verify-no-changes` sin cambios; `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: 3.734 de Presentation y 11.634 de Simulation (1 omitido), 0 fallos. Sin lentas ni hash: solo presentación.
**Capturas** (2026-12-29, en `production/informes/evidencias/obras-hidraulicas-017e/`; **las revisa el usuario**, la sesión no las da por aprobadas):
- `DugTrial -- --dug-ditches --dug-shots`: 20 vistas `ditch-*`. `sun-low-*`: con `--dug-low-sun`.
- Las 11 vistas sin acequias, antes y después: idénticas byte a byte.
- Con `--dug-gaps`, 20 vistas: 0 píxeles sin dibujar (magenta no unido al cielo).

**GPU** (`gpu.txt`; RTX 4070 portátil, 1080p, sin otra compilación; `--dug-ditches --dug-gpu`):

| Vista | `main` | Ahora, sin construir acequias | Ahora, con acequias |
|---|---|---|---|
| 150 m, zanjas | 0,75 | 0,80 | 0,90 |
| Junto al cruce (la peor) | 1,58 | 1,76 | **2,36** |
| A ras | 1,13 | 1,26 | 1,53 |
| Acequias cada 4 m, 10 m | — | — | 2,05 |
| Acequias cada 4 m, 40 m | — | — | 1,40 |

Cabe en 2,5 ms. No llega a las metas de la investigación (≤ 2,0 con acequias; acequias ≤ +0,35): las acequias cada 4 m cuestan 1,1 ms a 10 m (2,06 frente a 0,93), casi todo por escribir la profundidad, y construir el campo sube 0,6 ms la vista del cruce aunque apenas tenga acequias a la vista. Se probó saltar la lectura del campo cuando no hay teselas en los trozos del rayo: ahorra 0,06 ms y no se dejó. El valle con hierba y caminos no se ha medido con acequias (017i).

**Desviaciones y decisiones propias**:
- Junto a una acequia el avance es `max(0,1 m, distancia al borde)`: dentro y en el borde, el de la 017b; fuera, hasta el borde, que no puede saltarse. `[PREGUNTA: aplicada la recomendada]`
- Los pasos: los 64 de la 017b solo mientras el rayo está junto a una acequia; si no, los 32 de hoy.
- C3, solo para las acequias: el rayo llega a 1/4 de píxel del suelo; y un píxel tan ancho como hondo es la acequia (0,3 m, sacado de `data/`) solo se pinta, sin rayo ni profundidad. No se ha puesto tope de pasos por distancia ni se ha medido C3 por separado. Las rayas de lejos siguen (017j). `[PREGUNTA: aplicada la recomendada]`
- La acequia lleva el color de las zanjas.
- Las acequias de prueba son inventadas: sobre la ladera la solera sigue al terreno, sin pendiente de obra.

**Para quien mire las capturas y para la revisión de sombreadores**:
- En el cruce de 1 m con 0,5 m (`ditch-cross-10`) queda un pequeño resalte, sin huecos; parece del campo (017c), al mezclar dos soleras que difieren milímetros. No comprobado.
- Con sol bajo, y algo con el normal, motas oscuras al pie del talud (`sun-low-t-10`), probablemente de la sombra. No comprobado.
- Sin suavizado de bordes, igual que las zanjas: a 4 aumentos el borde se escalona píxel a píxel.
- Lejos (más de unos 60 m) las de 0,5 m salen a trozos (`ditch-dense-40`, `ditch-150`): 017j.

## Revisión de código
Pendiente: la de sombreadores (`godot-shaders-specialist`, criterio de la ficha) y la de antes de integrar. La sesión iba sin subagentes.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
