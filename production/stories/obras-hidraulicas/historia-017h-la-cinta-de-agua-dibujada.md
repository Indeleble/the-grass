# Historia 017h: El agua de la acequia se dibuja dentro de ella

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: sesion/r1206-agua
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31

## Contexto
**Origen**: opción E del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md), elegida por el usuario el 2026-12-29.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: CA-41.
**ADR**: ADR-0017 (aprobado), D5, D7 y nota del 2026-12-28; ADR-0020 (aprobado), D2 «Vista».
**Ensamblados**: Game (sombreadores)

### Qué hay hoy (leído en el código, `5ab0ee280`)
- La textura del agua da, por celda, nivel y profundidad. La 012b pondrá en una celda con zanja el nivel η y la profundidad η − fondo.
- **Problema:** con esa profundidad la lámina del juego creería mojados los 4 m² de la celda. En una ladera, a un lado de la acequia el terreno queda por debajo de η, y saldría agua sobre la hierba.

### Lo que se pide a la 012b
Que en una celda con zanja escriba nivel = η y profundidad = **η − cota del terreno** (negativa si el agua cabe en la acequia). Así la lámina la da por seca y vuelve a dibujar cuando la acequia rebosa, sin casos especiales. `[PREGUNTA: aplicada la recomendada; la alternativa es un tercer canal en la textura]`

## Criterios de aceptación
- [x] Cada vértice toma el nivel de sus dos celdas de la cadena; cada píxel se descarta si el nivel no pasa de la forma tallada (`ditch_field.gdshaderinc`).
- [x] Color y opacidad son los de la lámina del juego, con el mismo código. Tras compartirlo, el río y las zanjas de 2 m tienen 0 píxeles distintos.
- [x] **V3**: en planta, 0 píxeles de agua fuera de la boca de la acequia, también en una ladera del 20 %.
- [x] Una acequia seca no enseña agua, aunque pase junto a una mojada o al río.
- [x] En la boca del río y en la de una zanja de 2 m, la cinta se retira donde ya dibuja la lámina: ni hueco ni doble transparencia. Si la acequia cae a una zanja más baja, la cinta acaba en la orilla con su nivel y la lámina de la zanja sigue con el suyo (r1137).
- [x] **Extremo que desagua** (046): igual, la cinta acaba en el extremo del trazo con su nivel, y ladera abajo sigue la lámina. En la captura se anota cuánta tierra sin tallar queda entre los dos `[PREGUNTA: aplicada la recomendada: no se dibuja nada nuevo hasta verlo; si se nota, historia aparte]`.
- [x] La escena de prueba incluye una de 0,2 m (tallada bien solo tras la [045](historia-045-el-terreno-talla-acequias-estrechas.md); hasta entonces se anota, no falla).
- [ ] **Captura** (la revisa el usuario) en una escena de prueba con niveles puestos a mano: seca, a media altura y llena, con escalones de 1 a 3 cm entre celdas; no se ven cuadrados ni peldaños.
- [x] Revisión de `godot-shaders-specialist` antes de `Implementada`.

## Archivos
Producción: 5 (≤ 5). Aparte, solo de prueba: `src/Game/Terrain/Trial/DitchWaterTrial.cs` y `.tscn`.
- src/Game/Water/ditch_water.gdshader (nuevo)
- src/Game/Water/water_look.gdshaderinc (nuevo: color y opacidad, sacados de la lámina)
- src/Game/Water/water_surface.gdshader
- src/Game/Water/DitchWaterView.cs (nuevo)
- src/Game/Water/WaterSurfaceView.cs (comparte los uniformes de aspecto)

## Fuera de alcance
- El valle (017i). Ondas y sonido. El movimiento visible del agua que pide CA-27: tampoco lo tiene hoy la lámina.

## Dependencias
- Depende de: **012b, con el cambio pedido arriba**; 017d, 017e y 017g.
- Desbloquea: 017i.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Evidencias
**Exigido**: capturas revisadas por el usuario y revisión de sombreadores.
**Fallo inicial**: N/A (Visual).
**Verde final** (2026-12-31): `dotnet build TheGrass.sln -m:1`, 0 avisos; `dotnet format --verify-no-changes`, sin cambios; rápidas (`--filter "Category!=Slow"`): 3.824 de Presentation y 12.190 de Simulation (1 omitido), 0 fallos. Sin lentas ni hash: solo presentación, en `src/Game`.
**Medido** en `res://Terrain/Trial/DitchWaterTrial.tscn` (RTX 4070 portátil, 1920×1080):
- **Lámina** (`--water-sheet`, `--water-compare`): boca de la zanja y boca del río, con el sombreador de `main` y con el nuevo, sin acequias en la lámina: 0 píxeles distintos.
- **V3** (`--water-v3`): seis vistas en planta (una, la ladera del 20 %), secas, a media altura y llenas: 0 píxeles fuera de la boca en 17 de 18, y 0 de cinta en seco. En la 18.ª, dos acequias a 20 cm llenas: 2.591 píxeles (1,5 cm cada uno), todos en una franja de 3 cm del lomo que las separa. Ahí el campo del terreno (muestras de 25 cm) ya talla el suelo: el agua llena el hueco dibujado.
- **Seca junto a mojada** (llenas las impares, secas las pares): 0 en rectas, arcos, ladera y bocas; entre las dos a 20 cm, los mismos 2.591. En los cruces, 2.053: la seca y la mojada comparten celda, y con ella el nivel.

**Capturas** (2026-12-31, `production/informes/evidencias/obras-hidraulicas-017h/`, 13 vistas × seca, media y llena; **las revisa el usuario**, la sesión no las da por aprobadas). Qué debe mirar:
- `straights-10`, `arcs-10`, `diagonals-10`: sin cuadrados ni peldaños, con escalones de 1 a 3 cm entre celdas.
- `cross-10`, `junctions-40`: el agua sigue de una acequia a otra. `slope`: la ladera.
- `river-mouth-10`, `trench-mouth-10`: el paso a la lámina. `beside-river-10-dry`: seca junto al río.
- `deep-10`: 0,5 m de hondo, el valor por defecto; el agua llega al talud. Al fondo, dos a 20 cm.
- `outfall-10`: entre el final de la acequia y donde la ladera baja hasta su solera quedan unos 0,6 m de tierra sin tallar (cálculo sobre el relieve de la escena).
- `narrow-10`: la de 0,2 m solo enseña agua llena; a media altura, nada. Es la talla de la 045.

**Decisiones propias**:
- La boca es donde la forma tallada queda bajo el suelo que habría sin acequia, no el ancho nominal: con más de 0,3 m de hondo la boca se abre (017c).
- Dentro de una boca la lámina solo dibuja si su nivel supera ese suelo; si no, manda la cinta. Por eso la lámina también lee el campo de la acequia.
- En los cruces, plantilla (valor 2; `plan_fill` usa el 1): una sola cinta por píxel.
- `[PREGUNTA: aplicada la recomendada: se queda el nivel de la simulación, como pide el primer criterio]` **Cuesta abajo la acequia parece más vacía de lo que está.** El nivel se mide desde la cara más baja de la celda y el fondo dibujado va en rampa: se pierde medio escalón de solera por celda (1 cm al 1 %, 5 cm al 5 %, 20 cm al 20 %). Se ve en `slope-half`: secas salvo al pie. Sumar el calado al fondo dibujado lo arregla en pendiente, pero sube el agua remansada otro tanto. Se decide jugando la 017i.

**Para la 017f y la 017i**: en el valle, `Terrain3DView.ShareDitches` hay que llamarlo también con el material de la lámina; si no, el río se ve dentro de una acequia seca que corra a su lado.
**Visto y ajeno**: unos puntos claros en el talud de la zanja junto a la boca (`trench-mouth-10-dry`), también en seco: son del terreno (017e).

**Revisión del usuario** (2026-12-31): capturas aceptadas por ahora. Las marcas repetidas de la diagonal fina y la ladera, que parece vacía, se revisan jugando en el valle (017i).

## Revisión de código
**`godot-shaders-specialist`** (2026-12-31, una pasada, solo lectura): 5 hallazgos. Los arreglos posteriores están medidos, pero no los ha vuelto a ver. Revisión previa de la principal (`previa-r1206-agua.md`): APROBADA.

| Hallazgo | Comprobado | Resultado |
|---|---|---|
| 1 Serio: en pendiente el agua se dibuja baja | Sí, `slope-half` | Decisión del usuario (arriba). El salto de nivel con caídas de más del 30 % sí se arregla: una celda con el agua dentro de su acequia nunca es un hueco |
| 2 Medio: una cinta pinta en la vecina seca | Sí, 4.969 píxeles con 20 cm entre bocas | La cinta no pasa de su propia boca: quedan los 2.591 del lomo |
| 3 Medio: la lámina se ve en una seca junto al río | Sí, `beside-river-10-dry` | La lámina se recorta en la boca |
| 4 Menor: una seca de id menor corta a la otra en un cruce | No se da: comparten celda y nivel | Descartado |
| 5 Menor: la de 0,2 m, a media altura, sin agua | Sí | Anotado; 045 |

Encontrado además por la sesión, y arreglado: con 0,5 m de hondo el agua no llegaba al talud, doble agua en los cruces, líneas sobre el río en la boca y malla sin normal.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
