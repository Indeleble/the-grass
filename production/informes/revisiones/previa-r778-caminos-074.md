# Revisión previa: sesion/r778-caminos-074 (c689558b, historia herramientas-de-trazado 074)

Sesión r785, 2026-12-25, solo lectura, sin subagentes y sin `dotnet`. Primera pasada sobre `e2bf998e`; este repaso, sobre `518f9bd1`, `d37c5d06` y `c689558b`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

Los casos están calculados a mano sobre el código, no ejecutados. Coordenadas en mm para escribir el test antes del arreglo.

## Hallazgos abiertos
6. **Medio, nuevo (lo introduce el tope). Dos extremos que se tocan se unen o no según el orden de los trazos.** `PlanEndGroups.cs`, `SharedBy` y `Accepts`: se prueba un solo punto común, el del primer miembro. Si el otro extremo no lo acepta, la pareja se rechaza sin probar el segundo.
   - Caso, ancho 1,5 m: calle S (100000,100000)→(120000,100000); T (110000,101400)→(100000,110000); U (111300,101300)→(120000,110000). T y U están a 1,30 m. T busca a U y tiene pie en S; U solo tiene pie en S.
   - Orden S, T, U: el punto es el pie de T, que queda a 1,84 m de U; U no lo pidió y se rechaza. Los pies quedan a 1,3 m: `node_spacing`. Orden S, U, T: el punto es el pie de U, T lo acepta y comparten parada.
   - Contradice CA-H074-2 (dos extremos a menos de 1,5 m, una sola parada, en los dos órdenes). Antes del tope se unían siempre. También desmiente la ficha («la unión directa no cambia»). El rechazo es seguro: no hay red corrupta.
   - La misma pareja con S ya construida se rechaza en los dos órdenes (1,84 y 1,91 m), aunque la ficha dice que «comparten el primer pie». El test del hallazgo 4 solo cubre extremos a lados opuestos.
   - Arreglo: en una pareja que se une directamente, los dos aceptan el punto común; el tope queda para los extremos arrastrados a través de otros. Tests: los dos órdenes, con S del plano y con S de la red.
7. **Menor. Un número de nodos en un campo de milímetros.** `TerrainFollowingProfile.cs:348` devuelve `new(MinRing, 1, 0)` en un `ProfileFault(Code, FromMm, ToMm)`. El 1 es el parámetro que `Ring` da a `min_ring`, no una distancia. Arreglo: decirlo en el comentario; el sitio natural, `RoadPlanEvaluator.cs`, lo tiene reclamado r691-079b.

## Hallazgos de la primera pasada
1. **Serio, cerrado.** Un grupo ya no reúne los dos extremos de un tramo (`CanShareAStop`), y un tramo sin longitud da `min_ring`. Con test.
2. **Medio, cerrado.** Si se descarta el pie, gana el extremo del tramo donde estaba. Test en los dos órdenes.
3. **Medio, cerrado.** `Meetings` descarta el cruce a menos de la separación de la parada común, también si es de la red. Tests de los dos casos.
4. **Menor, cerrado para la X a mano** (el caso descrito, en los dos órdenes). Lo que falta, a un mismo lado de la calle, va en el 6.
5. **Menor, cerrado.** Comentario corregido.

## Lo que se pidió juzgar
- **Unión directa hasta unos 2,5 m: ni defecto ni pregunta.** La regla 11 mide el contacto hasta el eje (1,5 m) y después manda: con el pie a menos de `separacion_nodos_min_m` (2 m) de un nodo, el extremo se une a ese nodo. El máximo es √(1,5² + 2²) = 2,5 m. Es la decisión del usuario del 2026-12-21 (CU-21), y ya se prueba con 2,36 m. Un tope absoluto de 1,5 m la incumpliría.
- **Tope a través de otros:** la especificación no lo fija. Está bien como `[PREGUNTA: aplicada la recomendada]`.
- **Test `Ends_WhoseFootLiesOnASectionOfTheirOwnGroup_DoNotCutItShort`:** el cambio es correcto. El segundo trazo se une a la calle que toca, a 1,3 m, en vez de moverse 3,1 m; la calle no se recorta y las dos paradas quedan a 2,8 m. Conviene que compruebe también que el plano es construible: hoy solo mira las posiciones.
- **Seis archivos: aceptable.** No pasa del límite de CLAUDE.md («más de 6»). Supera los 5 de una ficha, pero el sexto cierra un hallazgo serio y está reclamado. El arreglo del 6 y el 7 no debe añadir ninguno.

## Comprobado
- `comprobar-premisas.ps1` sobre el árbol de r778: sin hallazgos. Árbol limpio. El commit de tests va antes que el del arreglo.
- Determinismo: aritmética entera, uniones por distancia y después por índice, sin diccionarios.
- Baterías y hash: tomados de la ficha, no repetidos.
- Deuda EXACTA, ambas con destino: TD-467 (historia 075) y TD-481 (`TerrainFollowingProfile.cs`; se mide en la 076, CA-H076-7). La rama toca `PointAt`, pero no su búsqueda. Las de CARPETA no las he evaluado una a una.

## Para la principal
- Al integrar: cerrar TD-531 y actualizar el hash `b8dd4e089ab7259d` de `sesiones.md` (hoy `85950f9b58720786`, según la ficha).
- Para el usuario: las tres `[PREGUNTA: aplicada la recomendada]` de la ficha (qué punto dibujado gana; no usar el pie sobre un tramo propio; tope a través de otros).
