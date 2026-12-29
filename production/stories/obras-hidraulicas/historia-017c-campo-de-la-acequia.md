# Historia 017c: El campo de la acequia: distancia y fondo por teselas

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: En curso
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
- [ ] La distancia se mide desde el pie del talud: con 0,5 m de ancho, 0,3 m de hondo y los datos de la 017b, la altura dibujada llega al terreno a 0,25 m del eje; con 1 m, a 0,5 m. Tolerancia: 1 mm en las muestras.
- [ ] En recta a 0°, 20° y 45° y en arcos de 2 y 5 m, el borde interpolado se desvía ≤ 0,05 m del trazo desplazado, sin cortes.
- [ ] El fondo sale de las soleras publicadas, interpolado por la longitud del trazo (la cara *i* está en (*i* + ½) · T/n), y baja sin escalones.
- [ ] Una acequia en pendiente de 0,003 conserva el ancho de su fondo: el recorte de `DrawnDistance` no actúa dentro de una misma acequia; entre dos distintas, sí.
- [ ] En T, Y y cruce manda el suelo más bajo, sin depender del orden. Dos teselas vecinas repiten las mismas muestras en su borde común.
- [ ] Donde la solera queda más honda que 0,3 m, el talud se mantiene y la boca se abre `[PREGUNTA: aplicada la recomendada; a 1,2 m, el máximo, la de 0,5 m mediría 1,4 m en la boca. La alternativa es una pared más vertical]`.
- [ ] Solo se rehacen las teselas que dice `DitchMirror`; sin cambios no se recalcula ni se reserva memoria.
- [ ] Rehacer una tesela con 100 m de acequia: ≤ 2 ms de mediana en Release. El prototipo da unos 3,6 ms (122 ms por 3,4 km), así que hay que recorrer solo las muestras cercanas al trazo.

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
**Verde final** (lo rellena /dev-story):
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
