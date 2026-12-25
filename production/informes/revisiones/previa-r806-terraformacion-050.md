# Revisión previa: r806-terraformacion-050 (`main...sesion/r806-terraformacion-050`, `6649d712`)

> **Fecha**: 2026-12-25 · **Sesión**: r807 (solo lectura, sin `dotnet` ni subagentes) · **Pasada**: 1.ª

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 2 (los hallazgos 2 y 3)

El cálculo es correcto y cumple la decisión del usuario: la cara y el trabajo siguen la línea dibujada. Los tres arreglos caben en la rama (5 archivos de producción).

## Hallazgos
1. **Medio. La vista previa da por construible un largo que el envío rechaza** (`WorkOrderValidation.cs:240-251`, `WhyNotPlanned`). `ConfirmWorkOrder.cs:111` rechaza `LengthMm` menor que el número de celdas; `Evaluate` no.
   - Escenario: `Evaluate([], [muro de 9 celdas, LengthMm = 0])` da `None` con trabajo 0; con un largo negativo, trabajo negativo. Al enviarlo, `CommandTypeRegistry.CheckShape` lanza `ArgumentException`.
   - Es la clase de TD-512, cerrada en la 088d0, y contradice el comentario de la línea 250: «the query must not offer what would not be sent». La ficha lo deja como decisión propia; no vale.
   - Arreglo: la misma comprobación en `WhyNotPlanned`, para que cubra `Evaluate`, `PlannedSectionsOf` y los lotes, con una condición compartida con `CheckWalls`. Recomendado: motivo `WallTooLow`, con su comentario ampliado, sin código ni texto nuevos. Test antes: largos `int.MinValue`, 0, n−1 (rechazo) y n (válido), solo y en un lote. Corregir la decisión en la ficha.
   - De paso, `ConfirmWorkOrder.cs:110` dice «none can be left without a face»: lo que se garantiza es un largo; con 1 mm y menos de 0,1 m de alto, `FaceAreaCm2` da 0.
2. **Menor. Fórmula del reparto duplicada** (`Walls.cs`, `LengthMmAt`, y `Geometry/ChannelResolve.cs:55`): la misma expresión `⌊L(k+1)/n⌋ − ⌊Lk/n⌋` en 64 bits. Arreglo: una función en `Simulation/Geometry` (cabe en `ChannelResolve.cs`) usada por las dos, en un `refactor(...)` aparte. La acequia debe conservar su comprobación de `ushort`, sobre el valor en 64 bits. Los tests actuales de ambas cubren el cambio.
3. **Menor. Glosario atrasado** (`docs/20-arquitectura/glosario-de-identificadores.md:488`): dice «versión 6» de `terraforming.confirm`; es la 7, con el largo opcional de la línea de cada muro. Está en borrador y la 093 lo actualizó en su propio commit.

Para el arreglo hay que reclamar `WorkOrderValidation.cs`, `ChannelResolve.cs` y el glosario; ahora no los tiene nadie.

## Comprobado y conforme (por lectura)
- **Octantes y sentidos**: el largo no depende de la orientación; los tests cubren 16 direcciones y los pares de caras opuestas. Dibujar al revés invierte el reparto: 1 mm como mucho por celda, igual que la acequia.
- **Celdas sin segmento** (D101): conservan su parte; el reparto va por posición en la línea.
- **Determinismo**: solo enteros, producto en 64 bits, sin orden de diccionario. El `SinCos` está solo en los tests.
- **Guardado del comando**: escritura y lectura simétricas, también en lotes; las versiones 1 a 6 se leen sin largo. El estado y su hash no cambian.
- **Huella**: el largo no entra, pero viaja en el comando y cuenta en el trabajo; la vista previa y el dueño evalúan lo mismo.
- **Sin límite superior de largo**: lo acepta la ficha; un muro con `int.MaxValue` no desborda. Solo un mod puede pedirlo, y paga más trabajo.
- **Filtro**: `comprobar-premisas` y `comprobar-historia`, sin problemas. Test antes que implementación y refactor aparte. `git merge-tree` con `main`, sin conflictos. Los verdes son los que declara la ficha; no he ejecutado tests.

## Apuntado, con destino
- **TD-482** (EXACTA): la demolición y la piedra comprometida aún miden por orientación (`WallDemolition.cs:173`, `CommittedEarth.cs:64`). Lo recoge la 050b, `Lista`. Hasta la 088d ninguna herramienta envía `LengthMm`.
- **Para la principal**: la fila de la 050 en `production/epics/terraformacion.md` sigue `Lista`. La línea 612 de la especificación (aprobada) dice que el muro guarda la orientación «para su longitud»: propagar con la 050b.
