# Revisión previa: sesion/r778-caminos-074 (87c6373b, historia herramientas-de-trazado 074)

Sesión r785, 2026-12-25, solo lectura, sin subagentes y sin `dotnet`. Primera pasada sobre `e2bf998e`; segunda, sobre `c689558b`; tercera, sobre `55f90d44`, `b419fcff` y `85ecea6d`; esta, cuarta, sobre `cdcb56e4`, `903465be`, `93e2da85` y `87c6373b`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

Los casos están calculados a mano sobre el código, no ejecutados. Coordenadas en mm para escribir el test antes del arreglo.

## Hallazgos abiertos
Ninguno es un defecto encontrado en el código de producción: faltan una comprobación en un test y una evidencia.

9. **Menor. El test de la cadena no mira el tercer extremo.** `RoadPlanEndGroupOrderTests.cs`, `Ends_InAChainBesideAStreet_ShareOneStopInEveryOrder`: `Where(item => item.Original < 2)` solo compara T y U. W está a 1,1 m de U y debe compartir la parada (CA-H074-2).
   - Escenario: si una regresión deja fuera a W, con T y U en el pie de T (110000) y W en el suyo (112400), quedan a 2,4 m, que respetan la separación. El plano sale construible en todos los órdenes y ni este test ni el de veredictos lo ven.
   - Arreglo: `item.Original < 3`. Según el código, los tres toman el pie de U, (111300,100000), con la calle del plano y con la construida, así que debería pasar sin tocar producción. Si falla, hay un defecto que mirar.
10. **Menor. Falta el hash del día 1 tras el arreglo.** CA-H074-4 está marcado con «hash del día 1 sin cambios», pero el último valor de la ficha es de la primera ronda de arreglos. `93e2da85` cambia el orden en que se resuelve todo plano de caminos y no se anotó otro, aunque se pidió en la pasada anterior.
    - Arreglo: SimCli con semilla 1, un día, y anotar los hash de las 12:00 y las 24:00 (esperados `85950f9b58720786` y `6a4b46b6f363a794`).

## Hallazgos cerrados
1. **Serio.** Un grupo ya no reúne los dos extremos de un tramo, y un tramo sin longitud da `min_ring`. Con test.
2. **Medio.** Si se descarta el pie, gana el extremo del tramo donde estaba. Test en los dos órdenes.
3. **Medio.** `Meetings` descarta el cruce a menos de la separación de la parada común, también si es de la red. Con tests.
4. **Menor.** La X a mano sobre una calle comparte parada en los dos órdenes.
5. **Menor.** Comentario corregido.
6. **Medio, cerrado para dos extremos.** En una calle del plano gana el pie del extremo que no busca a otro; en una construida, la pareja directa se acepta. Tests en los dos órdenes, con `AssertBuildable`. En la construida la posición depende del orden (el primero del plano), que es el desempate de CA-H074-3.
7. **Menor.** Comentario en `TerrainFollowingProfile.cs`: el 1 es el parámetro de `min_ring`, igual que en `RoadPlanTopology.cs:195`.

8. **Menor.** Los tramos se resuelven en un orden dado por lo dibujado y el resultado vuelve en el orden pedido; el grupo toma el primer punto de su clase que aceptan todos. La clave incluye todos los campos del tramo, así que solo empatan tramos idénticos. `Place` usa el mismo punto que validó la unión. Los casos del 8 dan una parada en todos los órdenes.

## Lo que se pidió juzgar
- **Unión directa hasta unos 2,5 m: ni defecto ni pregunta.** La regla 11 mide el contacto hasta el eje (1,5 m) y después manda: con el pie a menos de `separacion_nodos_min_m` (2 m) de un nodo, el extremo se une a ese nodo. El máximo es √(1,5² + 2²) = 2,5 m. Es la decisión del usuario del 2026-12-21 (CU-21), y ya se prueba con 2,36 m. Un tope absoluto de 1,5 m la incumpliría.
- **Tope a través de otros:** la especificación no lo fija. Está bien como `[PREGUNTA: aplicada la recomendada]`.
- **Test `Ends_WhoseFootLiesOnASectionOfTheirOwnGroup_DoNotCutItShort`:** el cambio es correcto. El segundo trazo se une a la calle que toca, a 1,3 m, en vez de moverse 3,1 m; la calle no se recorta y las dos paradas quedan a 2,8 m. Ya comprueba también que el plano es construible.
- **Seis archivos: aceptable.** No pasa del límite de CLAUDE.md («más de 6»). Supera los 5 de una ficha, pero el sexto cierra un hallazgo serio y está reclamado. Los últimos arreglos no añaden ninguno.
- **Nuevo desempate (cuarta ronda):** la especificación no lo fija y está bien como `[PREGUNTA: aplicada la recomendada]`. Tiene un efecto visible: si dos extremos del mismo plano se buscan entre sí, ya no se queda quieto el que se dibujó primero, sino el del trazo que arranca más al oeste. Un trazo nuevo puede mover hasta 1,5 m el extremo de otro aún sin construir. Lo construido no se mueve.

## Comprobado
- `comprobar-premisas.ps1` sobre el árbol de r778: sin hallazgos. Árbol limpio. Los commits de tests (`55f90d44`; `cdcb56e4` y `903465be`) van antes que sus arreglos (`b419fcff`; `93e2da85`), con fallo inicial por aserción en la ficha.
- Determinismo: aritmética entera, uniones por distancia y después por índice, ordenación estable, sin diccionarios.
- Baterías y hash: tomados de la ficha, no repetidos. Falta el hash final (hallazgo 10).
- Deuda EXACTA, ambas con destino: TD-467 (historia 075) y TD-481 (`TerrainFollowingProfile.cs`; se mide en la 076, CA-H076-7). La rama toca `PointAt`, pero no su búsqueda. Las de CARPETA no las he evaluado una a una.

## Para la principal
- Al integrar: cerrar TD-531 y actualizar el hash `b8dd4e089ab7259d` de `sesiones.md` (hoy `85950f9b58720786`, según la ficha).
- Para el usuario: las cuatro `[PREGUNTA: aplicada la recomendada]` de la ficha (qué punto dibujado gana; no usar el pie sobre un tramo propio; tope a través de otros; desempate por lo dibujado, que sustituye al de la decisión 2 de la 069).
