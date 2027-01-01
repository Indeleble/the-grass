# Historia 017c: El campo de la acequia: distancia y fondo por teselas

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1129-campo-acequia
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1129: desbloqueada, con 013 y 017b integradas)

## Contexto
**Origen**: opción E del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md), elegida por el usuario el 2026-12-29.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: CA-41 (la forma sigue la curva).
**ADR**: ADR-0017 (aprobado), D5, D7 y nota del 2026-12-28; ADR-0020 (aprobado), D2 «Vista».
**Ensamblados**: Presentation, sin Godot

### Qué hay hoy (leído en el código, `5ab0ee280`)
- `DugField` saca la forma de excavaciones publicadas y de celdas que han bajado; cada forma tiene un fondo único. La acequia no baja celdas y su fondo cae a lo largo del trazo.
- La 013 publica `PublishedDitch` (trazo, caras con la cota de su solera desde el inicio y celdas) y `DitchMirror` dice qué trozos rehacer; la 017b dejó los valores `ditch_*` en `DitchView`.
- `DugFieldTile` (distancia y fondo) y `DugRuling` (manda el suelo más bajo) sirven tal cual. `DugFieldUploadPump` solo acepta un `DugField`.
- **Trampa:** `DugRuling.DrawnDistance` recorta la distancia al pie del talud cuando dos muestras vecinas tienen fondos distintos. En una acequia en pendiente pasa siempre y le comería parte del fondo, que en la de 0,5 m mide 0,2 m.

### Decisión: campo propio, no el de las zanjas
Con el campo común, las zanjas de 2 m también pagarían la muestra de 0,25 m (4 veces más memoria y cálculo) y las dos compartirían margen, pie y talud. `[PREGUNTA: aplicada la recomendada: campo aparte, con el mismo tipo de tesela]`

## Criterios de aceptación
Test antes en todos; aserción que falla en el primero: `TileOf` da `null` bajo una acequia.
- [x] La distancia se mide desde el pie del talud: con 0,5 m de ancho, 0,3 m de hondo y los datos de la 017b, la altura dibujada llega al terreno a 0,25 m del eje; con 1 m, a 0,5 m. Tolerancia: 1 mm en las muestras. — `Update_OfAStraightDitch_ReachesTheGroundAtHalfItsWidthFromItsAxis`. La tesela guarda la distancia al borde dibujado, como la de las zanjas; el pie va 150 mm dentro.
- [x] En recta a 0°, 20° y 45° y en arcos de 2 y 5 m, el borde interpolado se desvía ≤ 0,05 m del trazo desplazado, sin cortes. — `Update_OfASlantedDitch_…`, `Update_OfAnArc_…`.
- [x] El fondo sale de las soleras publicadas, interpolado por la longitud del trazo (la cara *i* está en (*i* + ½) · T/n), y baja sin escalones. — `Update_OfBedsThatFall_InterpolatesThemAlongTheTraceWithoutSteps`.
- [x] Una acequia en pendiente de 0,003 conserva el ancho de su fondo: el recorte de `DrawnDistance` no actúa dentro de una misma acequia; entre dos distintas, sí. — `Update_OfASlopingDitch_…`, `Update_OfTwoDitchesWithAnotherBed_…`.
- [x] En T, Y y cruce manda el suelo más bajo, sin depender del orden. Dos teselas vecinas repiten las mismas muestras en su borde común. — `Update_OfAJunction_…`, `Update_OfNeighbourTiles_…`, `Update_OfABranchIntoAnotherDitch_…`.
- [x] Donde la solera queda más honda que 0,3 m, el talud se mantiene y la boca se abre `[PREGUNTA: aplicada la recomendada; a 1,2 m, el máximo, la de 0,5 m mediría 1,4 m en la boca. La alternativa es una pared más vertical]`. — `Update_OfADeepBed_KeepsTheDistanceAsFarAsTheBankNeeds`.
- [x] Solo se rehacen las teselas que dice `DitchMirror`; sin cambios no se recalcula ni se reserva memoria. — `Update_RemakesOnlyTheTilesThatTheChangeReaches`, `Apply_OfThePublicationAlreadyTaken_AllocatesNothing`.
- [x] Rehacer una tesela con 100 m de acequia: ≤ 2 ms de mediana en Release. El prototipo da unos 3,6 ms (122 ms por 3,4 km), así que hay que recorrer solo las muestras cercanas al trazo. — `DitchFieldTimeTests` (Release, sola y ya compilada).

## Archivos
Producción: 5 (≤ 5).
- src/Presentation/View/DitchField.cs (nuevo)
- src/Presentation/View/DitchShape.cs (nuevo)
- src/Presentation/View/DugFieldTile.cs (`DugRuling` y el recorte)
- src/Presentation/View/DugFieldUploadPump.cs (recibe cualquier fuente de teselas)
- src/Presentation/View/DugField.cs (la implementa)

## Fuera de alcance
- Subirlo a la tarjeta (017d) y dibujarlo (017e).

## Dependencias
- Depende de: 017b y 013, integradas en `main`.
- Desbloquea: 017d, 017f y 017g.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Evidencias
**Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~View.DitchFieldTests" -m:1`, con `DitchField` solo como firmas:
- `Update_OfADitch_GivesATileUnderIt`: `Assert.NotNull() Failure: Value is null` (`TileOf` da `null` bajo una acequia).
- Los demás, `NullReferenceException` al leer esa tesela, y `Apply_…`, `NotImplementedException`.
**Verde final** (2026-12-29):
- `dotnet build TheGrass.sln`: 0 avisos; `dotnet format --verify-no-changes` sin cambios.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 3.730 de Presentation y 11.634 de Simulation (1 omitido), 0 fallos; tras el último cambio, las rápidas de Presentation otra vez, en verde.
- Lentas en Release de `View`: 2 de 2. El tiempo de la tesela dio 3,15 ms de mediana sin calentar el compilado y falló (8,05 ms) al medirse a la vez que otra prueba lenta: se mide ya compilada y sin otras pruebas a la vez.
**Capturas**: no aplica. Nada usa todavía este campo (017d y 017e).

**Desviaciones y decisiones propias**:
- Dos extremos en el mismo punto se unen en redondo, para que dos acequias seguidas no dejen un tabique. `[PREGUNTA: aplicada la recomendada]`
- Un ramal que acaba sobre el trazo de otra lleva su fondo plano hasta ese trazo (el extremo plano se adelanta lo que mide el pie, 150 mm), para que no quede un umbral de unos 5 cm. `[PREGUNTA: aplicada la recomendada]`
- En los codos el trazo se une en redondo (las zanjas cortan el lado de fuera en recto, como sus celdas).
- `DitchField` crea su propio `DitchMirror`, con una muestra más de margen, porque la tesela lee un anillo alrededor.
- El recorte de `DrawnDistance` distingue ahora por «tirada»: cada acequia es una y cada fondo de zanja es otra, así que las zanjas no cambian.
- El criterio de 2 ms se mide con 400 cuerdas de 250 mm (más que en curvas de 2 m).

## Revisión de código
Autorrevisión de la sesión sobre `main...HEAD` (con `tools/comprobar-antes-de-revisar.ps1`). No sustituye a la revisión antes de integrar; la rama es dibujo, así que puede hacerla la principal.
- Solo `src/Presentation`, sin Godot; sin valores de diseño nuevos en el código; las zanjas mantienen sus pruebas en verde.
- Límite conocido: cada cambio de acequias vuelve a preparar las formas de todas (no las teselas); con kilómetros de acequia se verá en la medida de la 017i.
- Hallazgos abiertos: ninguno.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
