# Revisión previa: sesion/r998-088d (historia herramientas 088d, el plano de la presa)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1005-previa-r998 (solo lectura, Opus) · **Diff**: `main...sesion/r998-088d` (`5be80b565` test → `4a1abbe45` feat → `ed44e3cdd` test → `9dc0311ff` docs → `ab9bf0231` refactor → `47038f196` docs)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 4

Los cuatro hallazgos se pueden arreglar en la rama. Son los mismos que cuentan como deuda solucionable. Solo el 1 toca código de producción.

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `World/Terraforming`, `comprobar-historia.ps1 -Rama` y `git diff --check`: sin hallazgos.
- `comprobar-deuda.ps1 -Rama`: solo TD-503 y TD-511, por carpeta. Sus disparadores no se cumplen.
- No se han repetido la batería, el hash ni el test lento. Sus cifras son las de la ficha.

## Hallazgos
1. **[MEDIO] Repasar un muro ya dibujado cobra otra vez todo el largo.**
   - **Dónde**: `src/Simulation/World/Terraforming/FreeWallLines.cs:25-43`.
   - **Qué pasa**: las celdas que ya son de otro tramo se quitan, pero `LengthMm` y `Line` siguen siendo los del tramo entero. Las celdas que quedan se reparten todo el largo.
   - **Escenario**: muro de piedra de 2 m en llano. Se dibujan 20 m y después un segundo trazo de 22 m por encima, para alargarlo.
   - **Medido** (evaluador de la rama):

     | Dibujo | Piedra | Muros del comando |
     |---|---|---|
     | Un trazo de 22 m | 22 m³ | 12 celdas, 22 m |
     | 20 m y encima 22 m | **42 m³** | 11 celdas, 20 m; y **1 celda con 22 m** |
     | Un trazo de 18 m que vuelve 20 m | **38 m³** | 10 celdas, 18 m; y **1 celda con 20 m** |

   - **Consecuencia**: el trabajo sale del mismo largo y sube igual. El encargo reserva esa piedra (`CommittedEarth.WallNeeds`), así que no es solo la vista previa. La sección de esa única celda publica como trozo la línea entera, y la 088d4b la dibujaría encima del primer muro.
   - **Caso leve**: en un cruce, las 10 celdas del segundo trazo se reparten los 20 m de 11. Los trozos de `Line` quedan corridos respecto a sus celdas, menos de una celda.
   - **Arreglo**: que `LengthMm` y `Line` sean solo los de la parte que ocupa celdas propias. Si queda en dos partes, una `WallLine` por parte. El quiebro normal de una L no debe perder largo apreciable. Test antes: 20 m y encima 22 m cuesta lo que un trazo de 22 m, con un margen de una celda. Hay que ajustar el criterio «`LengthMm` de su tramo dibujado».
   - `Of_ALineThatComesBackOverItself_…` pasa por este caso, pero solo mira que no se repitan celdas.
2. **[MENOR] El test de cruce no puede fallar por la coronación.**
   - **Dónde**: `tests/Simulation.Tests/World/Terraforming/DamAcrossTheGullyTests.cs:112`.
   - **Qué pasa**: el agua llega a 4301 y 4337 mm, y las coronaciones están a 6685 y 6664. Con más de 2,3 m de margen, «no pasa de la coronación» se cumple siempre. La ficha marca ese criterio como cumplido.
   - **Arreglo**: un test pequeño en un valle artificial estrecho, que el agua no pueda rodear, donde se llene y rebose. No he comprobado que el montaje de tests actual lo permita con agua. Si no lo permite, la ficha debe decir que esa parte no está probada y qué historia la recoge.
3. **[MENOR] El test de cruce tarda 11 min y sigue mucho después de estabilizarse.**
   - **Dónde**: `DamAcrossTheGullyTests.cs:57`.
   - **Qué pasa**: corre 1.440 pasos con el muro. Según la ficha, el nivel se estabiliza hacia el paso 270 y después no se mueve más de 1 mm.
   - **Arreglo**: parar cuando el nivel de los dos muros y del río libre no cambie más de 1 mm durante 4 láminas seguidas (120 pasos), con un mínimo de 360 pasos y el día entero como tope; si llega al tope sin estabilizarse, falla. Así además se comprueba la estabilización, que hoy ninguna aserción exige.
   - **Ganancia**: hasta un 75 % de los pasos con muro. El llenado previo del río no se acorta y no lo he medido aparte. Cambia el «tras 1 día» del criterio, que era una recomendada aplicada: anotarlo como `[PREGUNTA: aplicada la recomendada]`.
4. **[MENOR] Una frase de la ficha no es cierta.**
   - **Dónde**: «Decisiones propias», tramo con menos de 1 mm por celda: «sus celdas ya las tocan los vecinos».
   - **Qué pasa**: falla si el tramo corto es el primero y arranca en una esquina de la rejilla. Con (16000, 12000) → (15997, 11999) → (16101, 25078) queda fuera una celda que la línea solo toca en su extremo.
   - **Consecuencia**: ninguna en el juego. Un tramo intermedio no deja hueco, porque los vecinos comparten sus dos puntos.
   - **Arreglo**: corregir la frase.

## Criterios contra tests
| Criterio | Resultado |
|---|---|
| CA-H088d-1, 2 y 3 | Cumplen: vaguada, dos trazos con una coronación, 3 m justos y 1 cm más, altura 0 y negativa. |
| CA-100 y material en el coste | Cumplen: 20 m³ y 160 h; el material coincide con lo que reserva el encargo. Con trazos repasados, hallazgo 1. |
| Quiebros y celdas compartidas | Cumplen en celdas y forma. El largo, hallazgo 1. |
| Muro oblicuo | Cumple: celdas contiguas por un lado y coste a 30° igual al de la línea. |
| `CommandOf` igual a lo evaluado | Cumple: los dos salen de `ResolvedPlan.Of`; el test compara celdas, cara, cotas, trabajo y material. |
| Cruce con agua | Cumple en retener y no colarse. Coronación, hallazgo 2. |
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
