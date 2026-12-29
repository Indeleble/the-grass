# Revisión previa a integrar: r1104-acequia-datos

- **Rama:** `sesion/r1104-acequia-datos` (`4fb0713cf`..`24d5f3016`, 11 commits), contra `main` en `c98ffcc26`.
- **Historias:** obras-hidraulicas 001 (tipos de acequia) y 003 (solera y volumen, F1).
- **Revisor:** sesión independiente `r1106-revision-datos`, 2026-12-29. Solo lectura; no se ha compilado ni ejecutado ningún test. Repaso de `7b5cc42e9`..`24d5f3016` el mismo día.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

La primera pasada (`7b5cc42e9`) quedó CON DEFECTOS, con los cuatro hallazgos de abajo. Los cuatro están arreglados.

## Repaso de los arreglos
Test en `ad0c5ac07`, código en `6cbc0970e`, fichas en `24d5f3016`: el test va antes.

| Hallazgo | Resultado |
|---|---|
| 1 (medio) | Cerrado. Caída y solera en `Int128` con `Exact.Rounded`, sin copia local; ni la pendiente mayor posible desborda. La profundidad se compara con el máximo antes de pasar a `int`. Tests: las dos pendientes del hallazgo, denominador máximo y pendiente enorme (`ditch_too_deep`). |
| 2 (menor) | Cerrado. `ArgumentException` con `Fault` o si no hay una cota por cara; tests con cotas de menos y de más. |
| 3 (menor) | Cerrado. Dos casos con `LoadWithMods`: el mod queda en `WithError`, se nombra el parámetro y siguen los dos tipos base. |
| 4 (menor) | Cerrado. `TryLength` devuelve `AmountOutOfRange` y conserva el error previo de `TryAmount`; tests en los dos límites de `int`. |

- Sin hallazgos nuevos. `comprobar-historia.ps1`: sin problemas; `git diff --check`: limpio; `comprobar-deuda.ps1`: las mismas TD-123 y TD-535 exactas, sin disparador cumplido.
- Batería no repetida: las cifras tras los arreglos son las de las fichas. Los 18 casos rápidos de más coinciden con los añadidos.

## Hallazgos de la primera pasada (líneas de `7b5cc42e9`)
1. **[MEDIO] Una pendiente que el cargador acepta hace fallar el cálculo de la solera.** `src/Simulation/HydraulicWorks/DitchBed.cs:77` y `:80`.
   - `DropOf` multiplica `slope.Numerator * lengthMm * UnitsPerMm` en 64 bits, y `Rounded` dobla el resultado. `QuantityConverter.TryFactor` admite cualquier fracción cuyos dos términos quepan en `long`.
   - Escenario: un mod escribe 1/300 tal como lo imprime un `double`, `0.0033333333333333335`. Está en rango y queda como 6666666666666667 / 2·10¹⁸. Con una cara de 2 m el producto es 1,3·10²⁰ (tope: 9,2·10¹⁸), así que el mod carga sin error y `Resolve` lanza `OverflowException` al trazar. También ocurre con `0.00333333333333333` (17 decimales), al doblar.
   - Además, `2 * divisor` queda fuera del `checked`: con un denominador mayor que 4,6·10¹⁸ da la vuelta en silencio. La 005 recibirá la pendiente en un comando, que puede traer cualquier `Ratio`.
   - Arreglo: calcular en `Int128` con `Exact.Rounded` (`src/Simulation/Geometry/ArcFromTangent.cs:225`, `internal`, mismo ensamblado), que ya redondea al más cercano y, sin negativos, da lo mismo. Quita también la copia local de `Rounded`. Acotar la caída antes de pasarla a `long`: una pendiente enorme debe acabar en `ditch_too_deep`, no en excepción. Test antes, con las dos pendientes de arriba y con una enorme.
2. **[MENOR] `DitchBed.Resolve` da por buena una cadena que no lo es.** `DitchBed.cs:54-72`.
   - Una `ChannelChain` con `Fault` llega sin caras: devuelve `Reason` nulo, que según su documentación significa «se puede excavar», con volumen 0.
   - Si `faceGrounds` tiene más elementos que caras, los que sobran se ignoran; si tiene menos, sale un `IndexOutOfRangeException` sin explicación.
   - La 005 y la 014 van a llamar a esta función: un olvido suyo quedaría oculto.
   - Arreglo: `ArgumentException` si `chain.Fault` no es `None` o si los tamaños no coinciden, con un test de cada caso.
3. **[MENOR] CA-25 pide que se rechace un mod, y el test no pasa por un mod.** `tests/Simulation.Tests/Content/DitchTypeBindingTests.cs:43-54`.
   - `Load_ValueOutOfRange_…` cambia el archivo base. Por la capa de mods solo se prueba el caso bueno (`LoadWithMods_ModThatAddsATypeInRange_AddsIt`).
   - Tampoco se prueba por esa vía la comprobación cruzada de profundidades.
   - Arreglo: dos casos con `LoadWithMods`, un tipo de mod de 2,5 m de ancho y otro con `ditch_depth_m` mayor que su máximo. Ambos deben acabar en `WithError` nombrando el parámetro.
4. **[MENOR] `QuantityConverter.TryLength` lanza en vez de dar su error.** `src/Content/QuantityConverter.cs:67`.
   - `checked((int)amount)` lanza `OverflowException` si la longitud no cabe en `int` (más de 214 km en unidades de `Elevation`). El resto de fallos de datos del conversor vuelve como `ContentError` con su línea.
   - Las acequias no llegan ahí porque el esquema lo acota, pero el método es público y general.
   - Arreglo: devolver `ErrorMessages.AmountOutOfRange`. Añadir casos de `TryLength` a `QuantityConverterTests`, que la rama no toca: conversión exacta, más fina que la unidad y fuera de rango.

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `src/Simulation/HydraulicWorks` y `src/Content` de la rama: sin hallazgos.
- `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas. `git diff --check`: limpio.
- `comprobar-deuda.ps1 -Rama`: exactas TD-123 y TD-535. Ningún disparador se cumple: la rama no trae esquemas de mods ni pasa capas a `LoadWithPresentation`. Las otras 16 son de carpeta.
- Batería, lentas y hash: no repetidos. Las cifras son las de las fichas.

## Criterios contra tests
| Criterio | Resultado |
|---|---|
| 001: dos tipos con sus valores | Cumple. Valores y rangos iguales a los de la ficha. |
| 001: CA-25 | El código lo cubre con el esquema; el test por mod llegó con los arreglos (hallazgo 3). |
| 001: CA-40 | Cumple: ausente, 1,9, 51, 2 y 50. |
| 001: profundidad ≤ máximo | Cumple en el archivo base, con el caso de igualdad. |
| 001: tabla tipada y suma de contenido | Cumple: `WriteCanonical` escribe todos los campos y el test cambia los cinco valores uno a uno. |
| 003: CA-03 | Cumple: 60 unidades por cara; 3,27 m³ (la especificación redondea a 3,3). |
| 003: CA-04 | Cumple: la solera no sube; 2,81 m³. |
| 003: CA-05 | Cumple lo que pide la ficha (rechazo entero, primera cara). La especificación dice otra cosa: ver «Para la principal». |
| 003: CA-39 | Cumple: 42 unidades por cara y volumen con los `L_k`. Los volúmenes esperados de CA-03, CA-04 y CA-39 están recalculados a mano y coinciden. |
| 003: sin soleras fijadas | Cumple: la firma las admite y hoy se rechazan de forma explícita. |

## Lo comprobado sin hallazgo
- **F1:** coincide con la especificación, también en usar el largo de la propia cara (`L_i`). La cota es la de la celda más baja, como en `FaceChannels`.
- **Unidades:** cm × 0,1 mm × mm / 1.000 = cm³. `BedUnits` va bajo la cota de la cara, como pide `FaceChannelRow`.
- **Determinismo:** solo enteros; sin coma flotante, azar ni colecciones sin orden.
- **Arquitectura:** `Simulation` no conoce Godot ni `Content`; ningún valor de balance está en el código.
- **TDD:** en las dos historias el commit `test` va antes que el `feat`.

## Notas que no piden arreglo
- El **fallo inicial** de la 003 es `NotImplementedException`, no una aserción (práctica de épica 7). El historial ya no se puede cambiar; en las siguientes, la firma vacía debe devolver un resultado.
- La rama toca `src/Content/QuantityConverter.cs`, que no estaba en sus reclamos en la primera pasada; ya lo está.

## Para la principal
- Al cerrar la 001 y la 003, poner en su «Revisión de código» que el repaso las aprueba: hoy dicen «pendientes del repaso».
- Glosario: falta `ditch_too_deep`.
- CA-05 aprobado dice «el tramo se rechaza y los anteriores se conservan», y la ficha rechaza el trazo entero. Ya está como `[PREGUNTA]` en la 003 y la 005; lo decide el usuario antes de la 005.
