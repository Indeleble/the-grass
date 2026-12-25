# Revisión previa: sesion/r778-caminos-074 (85ecea6d, historia herramientas-de-trazado 074)

Sesión r785, 2026-12-25, solo lectura, sin subagentes y sin `dotnet`. Primera pasada sobre `e2bf998e`; segunda, sobre `c689558b`; esta, tercera, sobre `55f90d44`, `b419fcff` y `85ecea6d`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 0

Los casos están calculados a mano sobre el código, no ejecutados. Coordenadas en mm para escribir el test antes del arreglo.

## Hallazgo abierto
8. **Menor. Con tres extremos en cadena sobre la misma calle, el orden de los trazos decide si el plano vale.** Es el resto del 6, que está cerrado para dos extremos. `PlanEndGroups.cs`, `CanShareAStop` y `SharedBy`: se prueba un solo punto común y, si un miembro no lo acepta, no se prueba el de otro.
   - Caso, ancho 1,5 m: calle S (100000,100000)→(120000,100000); T (110000,101400)→(100000,110000); U (111300,101300)→(111300,110000); W (112400,101300)→(120000,110000). T busca a U; U y W se buscan entre sí. Los tres tienen pie en S y ninguno queda sin buscar a otro, así que desempata el orden.
   - Orden S, T, U, W (de izquierda a derecha): U y W se unen en 111300. Al llegar T, el punto es su pie (110000), a 1,84 m de U, que no lo pidió: se rechaza. Quedan paradas a 1,3 m: `node_spacing`.
   - Orden S, U, T, W: el punto es el pie de U y los tres lo aceptan: una parada. Con W delante de U quedan dos paradas a 2,4 m, que respetan la separación.
   - Con S ya construida pasa lo mismo: `places.All` compara con `places[0]`, el primero del plano. En T, U, W, T y W distan 2,4 m y se rechaza; en U, T, W se unen.
   - T y U están a 1,30 m y no comparten parada (CA-H074-2). El rechazo es seguro: no hay red corrupta.
   - Arreglo: recorrer los puntos candidatos en la prioridad actual y tomar el primero que acepten todos; en la red, comparar cada lugar con el elegido, no con el primero. `Place` debe usar ese mismo punto. Tests: T, U, W y U, T, W, con S del plano y con S de la red. No añade archivos.

## Hallazgos cerrados
1. **Serio.** Un grupo ya no reúne los dos extremos de un tramo, y un tramo sin longitud da `min_ring`. Con test.
2. **Medio.** Si se descarta el pie, gana el extremo del tramo donde estaba. Test en los dos órdenes.
3. **Medio.** `Meetings` descarta el cruce a menos de la separación de la parada común, también si es de la red. Con tests.
4. **Menor.** La X a mano sobre una calle comparte parada en los dos órdenes.
5. **Menor.** Comentario corregido.
6. **Medio, cerrado para dos extremos.** En una calle del plano gana el pie del extremo que no busca a otro; en una construida, la pareja directa se acepta. Tests en los dos órdenes, con `AssertBuildable`. En la construida la posición depende del orden (el primero del plano), que es el desempate de CA-H074-3.
7. **Menor.** Comentario en `TerrainFollowingProfile.cs`: el 1 es el parámetro de `min_ring`, igual que en `RoadPlanTopology.cs:195`.

## Lo que se pidió juzgar
- **Unión directa hasta unos 2,5 m: ni defecto ni pregunta.** La regla 11 mide el contacto hasta el eje (1,5 m) y después manda: con el pie a menos de `separacion_nodos_min_m` (2 m) de un nodo, el extremo se une a ese nodo. El máximo es √(1,5² + 2²) = 2,5 m. Es la decisión del usuario del 2026-12-21 (CU-21), y ya se prueba con 2,36 m. Un tope absoluto de 1,5 m la incumpliría.
- **Tope a través de otros:** la especificación no lo fija. Está bien como `[PREGUNTA: aplicada la recomendada]`.
- **Test `Ends_WhoseFootLiesOnASectionOfTheirOwnGroup_DoNotCutItShort`:** el cambio es correcto. El segundo trazo se une a la calle que toca, a 1,3 m, en vez de moverse 3,1 m; la calle no se recorta y las dos paradas quedan a 2,8 m. Ya comprueba también que el plano es construible.
- **Seis archivos: aceptable.** No pasa del límite de CLAUDE.md («más de 6»). Supera los 5 de una ficha, pero el sexto cierra un hallazgo serio y está reclamado. Los últimos arreglos no añaden ninguno.

## Comprobado
- `comprobar-premisas.ps1` sobre el árbol de r778: sin hallazgos. Árbol limpio. El commit de tests (`55f90d44`) va antes que el del arreglo (`b419fcff`), con fallo inicial por aserción en la ficha.
- Determinismo: aritmética entera, uniones por distancia y después por índice, ordenación estable, sin diccionarios.
- Baterías y hash: tomados de la ficha, no repetidos. La ficha no da el hash tras `b419fcff`; conviene anotarlo con el arreglo del 8.
- Deuda EXACTA, ambas con destino: TD-467 (historia 075) y TD-481 (`TerrainFollowingProfile.cs`; se mide en la 076, CA-H076-7). La rama toca `PointAt`, pero no su búsqueda. Las de CARPETA no las he evaluado una a una.

## Para la principal
- Al integrar: cerrar TD-531 y actualizar el hash `b8dd4e089ab7259d` de `sesiones.md` (hoy `85950f9b58720786`, según la ficha).
- Para el usuario: las tres `[PREGUNTA: aplicada la recomendada]` de la ficha (qué punto dibujado gana; no usar el pie sobre un tramo propio; tope a través de otros).
