# Revisión previa: sesion/r778-caminos-074 (e2bf998e, historia herramientas-de-trazado 074)

Sesión r785, 2026-12-25, solo lectura, sin subagentes y sin `dotnet`. Diff `main...sesion/r778-caminos-074` (base `82291af3`).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5
Deuda solucionable pendiente: 0

Los casos 1-4 están calculados a mano sobre el código, no ejecutados. Cada uno trae coordenadas (mm) para escribir su test antes del arreglo.

## Hallazgos
1. **Serio. Un tramo desaparece y el plano se da por construible.** `PlanEndGroups.cs:63` (`Place`) no impide que los dos extremos de un tramo caigan en el mismo grupo.
   - Caso, ancho 4 m: S (0,0)→(7800,0); T (3700,-1000)→(-5000,-12000); U (4100,-1000)→(13000,-12000). S.inicio se une a T y S.fin a U, y T y U se unen entre sí. Los cuatro van a (0,0): S queda con longitud 0, y T y U se mueven 3,8 y 4,2 m.
   - Nada lo rechaza: `PieceReasons` (`RoadPlanEvaluator.cs:302`) y `FaultsOf` no dan motivos con un eje de un punto, y `PiecesOf` (`RoadTerraformingRequest.cs:82`) se salta la pieza. Se confirma y S no se construye.
   - Es regresión: antes se rechazaba por `node_spacing` (T y U a 0,4 m). También pasa con 1,5 m de ancho: S de 2,2 m, T (900,-700) y U (1300,-700).
   - Arreglo: que un grupo no reúna los dos extremos de un tramo (aquí, T y U al pie sobre S) y que un tramo de longitud 0 tenga siempre un motivo de rechazo.
2. **Medio. Una calle se acorta hasta el trazo que llega a su lado.** `PlanEndGroups.cs:80-90`: se descarta el pie sobre el tramo propio para no recortarlo, pero luego gana el punto de un extremo que «no busca a ningún otro», que puede ser justo el que tenía ese pie.
   - Caso, ancho 3 m: B (0,0)→(20000,0); A (17900,1500)→(17900,20000). A.inicio toca el interior de B; B.fin está a 2,58 m de A.inicio y se une a él. El punto común es (17900,1500): B pierde 2,1 m y se tuerce.
   - Contradice la decisión de la ficha. El test `Ends_WhoseFootLiesOnASectionOfTheirOwnGroup_DoNotCutItShort` solo cubre el caso en que gana el extremo de la calle.
   - Arreglo: si se descarta un pie, usar el punto dibujado del extremo de ese tramo que está en el grupo.
3. **Medio. CA-H074-2 falla si los dos extremos se cruzan.** `SectionResolver.cs:150` (`IsAJoinedEnd`) solo descarta el cruce si hay un `PlanEndJoin`, y un grupo sin pie no crea ninguno.
   - Caso, ancho 1,5 m: A (90000,100000)→(100500,100000); B (100000,99500)→(100000,110000), una esquina en L en la que ambos se pasan 0,5 m. Comparten (100500,100000), pero el cruce (100000,100000) sigue como otra parada: `min_ring` y `node_spacing`.
   - Arreglo: tratar como el mismo nodo el cruce de dos tramos del grupo a menos de la separación de la parada común, también cuando esa parada es de la red.
4. **Menor. CA-H074-2 falla si los dos extremos tocan una misma calle.** `SectionEnds.cs:172-175`: si lo más cercano es el interior de un tramo, no se mira si hay otro extremo al alcance.
   - Caso, ancho 1,5 m: calle (100000,100000)→(120000,100000); extremos (110000,100600) y (110800,99500), a 1,36 m uno de otro. Sus pies quedan a 0,8 m: `node_spacing`. Es la X a mano sin imán.
   - Arreglo: agrupar también los pies sobre un mismo tramo a menos de la separación, o acotar el criterio en la ficha con el motivo.
5. **Menor. Comentario equivocado.** `SectionEnds.cs:82`: `PlanFoot` dice ser «el extremo de un tramo tocado por otro, o el pie»; siempre es el tramo tocado y el pie sobre su eje.

## Lo que se pidió mirar
- **Grupos transitivos:** sí, un extremo puede moverse más que la distancia de unión. En el test con la red se mueve 2,1 m con un alcance de 1,5 m, y el código no pone tope. No lo cuento como hallazgo: sale de compartir una sola parada, la ficha lo declara y la vista previa lo dibuja. Los daños concretos son 1 y 2.
- **Cambio en `RoadPlanJunctionsTests`:** correcto. Las paralelas con los arranques en contacto siguen rechazadas, ahora por `junction_angle`, como pide la regla 11 (CU-21) y prueba el test nuevo. El arco conserva la frontera del solape (3000 / 3001 mm) sin que se toquen los extremos.
- **Determinismo:** correcto. Aritmética entera, grupos y miembros en el orden del plano, sin recorrer diccionarios. Como mucho hay una parada de red por grupo: cada extremo busca a uno y los de la red a ninguno. El empate depende del orden del plano, como fija CA-H074-3.

## Comprobado
- `comprobar-premisas.ps1` sobre la rama: sin hallazgos. Árbol de r778 limpio. Tests en commits anteriores al `feat`; el de `72ab5892` es posterior y cubre código ya escrito, como dice la ficha.
- Baterías y hash del día 1: tomados de la ficha, no repetidos.
- Deuda EXACTA: solo TD-467, que ya tiene historia (075, esfuerzo M, en serie detrás de esta). Las de CARPETA no las he evaluado una a una.

## Para la principal
- Al integrar: cerrar TD-531 y actualizar el hash `b8dd4e089ab7259d` de `sesiones.md`, que la ficha da por desfasado (hoy `85950f9b58720786`).
- Para el usuario: las dos `[PREGUNTA: aplicada la recomendada]` de la ficha (qué punto dibujado gana; no usar el pie sobre un tramo propio).
