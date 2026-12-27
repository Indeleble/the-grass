# Revisión previa: sesion/r998-088d (historia herramientas 088d, el plano de la presa)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1005-previa-r998 (solo lectura, Opus) · **Diff**: `main...sesion/r998-088d` hasta `47038f196`
> **Repaso**: 2026-12-27, sesión r1009-repaso-r998 (solo lectura, Opus), solo `47038f196..beb4c259d`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

No queda deuda apuntada: los cuatro hallazgos están arreglados en la rama.

## Repaso de los arreglos
Leído el diff, sin compilar ni pasar tests: las cifras de pruebas y hash son las de la ficha. `comprobar-historia.ps1 -Rama` y `git diff --check`, limpios. El último commit (`beb4c259d`) es posterior al verde final anotado: solo quita un `using`, y los tipos que usa el archivo están en otros espacios de nombres.

1. **[MEDIO] Repasar un muro cobraba otra vez todo el largo: resuelto** (`d7ca80acf` test, `745252bfa` arreglo).
   - `FreeWallLines.OwnParts` da una `WallLine` por tanda de celdas propias, con `Line` y `LengthMm` recortados a ella. 20 m y encima 22 m: la segunda línea es 1 celda y 1 m, desde el borde del primer muro.
   - Seguido a mano: ida y vuelta, cruce recto y en diagonal por una esquina, línea sobre el borde entre dos filas, y L y dibujo cerrado (conservan el largo entero). Las celdas llegan en orden de avance también si la línea va hacia el norte o el oeste, así que una celda ajena de por medio siempre separa las partes.
   - Cada parte conserva al menos 1 mm por celda, lo que exige el comando. Todo son enteros: sin efecto en el determinismo.
   - Los tests fallan con el código anterior (42 m³ en vez de unos 22). Otro, con 500 planos al azar, comprueba que no se mide más de lo dibujado ni queda celda abierta.
   - Queda por diseño, y la ficha lo dice: la celda compartida mide solo en el primer muro. El total puede quedar corto en lo que la línea recorre de esa celda (1 m entre centros; algo más si el trazo acaba en otro punto o va en diagonal). No es un defecto: entra en el margen de una celda pedido.
2. **[MENOR] El test de cruce no podía fallar por la coronación: resuelto** (`727c600f2`).
   - `AFreeWallAcrossANarrowValley_…`, recto y en diagonal, llena un valle que no se puede rodear. Falla si el agua pasa antes de llegar a la coronación, si no rebosa o si el nivel no se queda en ella; sin rebose subiría cerca de 1 m más. La ficha anota que con el muro 5 cm más bajo falla.
3. **[MENOR] El test de cruce tardaba 11 min: resuelto** (`c3fe902c4`); ahora 3 min 7 s, según la ficha.
   - **Sigue pudiendo fallar**: `AssertHolds` no cambia. Un muro que no retiene se estabiliza igual, pero no supera al río libre en más de 3 mm; el agua dentro del muro y el desnivel se miran en todas las láminas.
   - Ahora falla también si el agua no se estabiliza en un día. Compara cinco láminas (120 pasos) de los cuatro niveles, y el cambio de lado aguas arriba y abajo ocurre antes de guardar la primera.
   - Para en el paso 390 con los mismos niveles que el día entero (1 mm menos en la diagonal), con 51 y 54 mm de subida frente a 3 de tolerancia.
4. **[MENOR] Frase falsa de la ficha: resuelto** (`a3c89764f`). Distingue el tramo intermedio del primero y el último.

Las secciones siguientes son de la primera revisión; lo que remitía a los hallazgos 1 y 2 ya se cumple.

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `World/Terraforming`, `comprobar-historia.ps1 -Rama` y `git diff --check`: sin hallazgos.
- `comprobar-deuda.ps1 -Rama`: solo TD-503 y TD-511, por carpeta. Sus disparadores no se cumplen.
- No se han repetido la batería, el hash ni el test lento. Sus cifras son las de la ficha.

## Criterios contra tests
| Criterio | Resultado |
|---|---|
| CA-H088d-1, 2 y 3 | Cumplen: vaguada, dos trazos con una coronación, 3 m justos y 1 cm más, altura 0 y negativa. |
| CA-100 y material en el coste | Cumplen: 20 m³ y 160 h; el material coincide con lo que reserva el encargo. Con trazos repasados, también (hallazgo 1, resuelto). |
| Quiebros y celdas compartidas | Cumplen en celdas y forma. El largo, también (hallazgo 1, resuelto). |
| Muro oblicuo | Cumple: celdas contiguas por un lado y coste a 30° igual al de la línea. |
| `CommandOf` igual a lo evaluado | Cumple: los dos salen de `ResolvedPlan.Of`; el test compara celdas, cara, cotas, trabajo y material. |
| Cruce con agua | Cumple en retener y no colarse. La coronación, en el valle estrecho (hallazgo 2, resuelto). |
| Prefijo del coste | Cumple. |

## Si el test de cruce comprueba lo que dice
- **Retiene**: sí. Sube 51 y 54 mm sobre el mismo río sin muro, y la tolerancia es de 3 mm. Exige además un desnivel de al menos 50 mm entre los dos lados; hubo 264 y 123 mm.
- **No se cuela**: sí. Lee el agua publicada de las celdas del muro, y parte de ellas estaban mojadas antes de levantarlo.
- **No demuestra** que se pueda embalsar 2 m: el agua rodea los extremos. La ficha ya lo avisa.

## Lo comprobado sin hallazgo
- **Determinismo**: todo son enteros de 64 y 128 bits. El largo usa coma flotante solo para una primera estimación que después ajustan los enteros. El `HashSet` de celdas no se recorre.
- **Ocho orientaciones**: la frontera de 22,5° se decide con enteros; hay tests a los dos lados de cada una y en ambos sentidos.
- **Línea sobre el borde entre dos filas**: 20 m dan 22 celdas y 20 m³, como dice la ficha.
- **Fuera del mapa**: `not_on_map` sin excepción, también en el borde este, que queda fuera.
- **Prueba desechable del revisor**: 3.000 planos al azar en llano, de 1 a 3 trazos con quiebros, cruces y tramos de milímetros. `CheckShape` y la validación los aceptaron todos. En 105 faltaba alguna celda tocada. En los 20 que listé, todo viene de tramos de pocos milímetros al principio de un trazo o de trazos que son solo eso (hallazgo 4).
- Los 65 tests rápidos del muro libre pasan en una copia de la rama.
- **Huella y hash**: `WallMaterials` no entra en ninguno de los dos; el trabajo y las secciones ya estaban en la huella.
