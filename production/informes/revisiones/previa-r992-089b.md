# Revisión previa: `sesion/r992-089b` (historia 089b)

Revisor: r993, solo lectura, 2026-12-27. Diff `main...sesion/r992-089b`, punta `0a771acda`. Sin compilar ni pasar tests: build, formato y pruebas son los que declara la ficha. Pasados sin modelo: `comprobar-historia.ps1` y `comprobar-deuda.ps1`, sin hallazgos. Abiertas las 7 capturas.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

El relleno funciona según el código y las capturas. Los tres hallazgos y la deuda de la primera pasada están cerrados en la rama.

## Repaso (r995, 2026-12-27, punta `0b7499a67`)
Solo lectura, sin compilar: el verde final es el que declara la ficha. Leído solo lo cambiado desde `0a771acda`, sin lo que llega de `main`.
- **Hallazgo 1, cerrado** (`39dd9249b` test, `dfcb0b2fb` arreglo). `AreaLabelPoint` da un punto interior del mayor anillo simple del área; los tests cubren rectángulo, cóncava, cruzada y con hueco. Si el área no cubre nada, no hay punto y se usa el de antes. Zanja y caminos no cambian. En la captura 06 el motivo sale centrado en el área; en la 05, a 20 m, ya se lee dentro de la pantalla.
- **Hallazgo 2, cerrado.** El comentario de `_Process` solo dice que se piden en el mismo fotograma y que las mallas pueden llegar en distintos; «Desviaciones» no da el parpadeo por resuelto.
- **Hallazgo 3, cerrado.** El punto 4 de «Capturas» cita `suavizado-del-terreno` (S1 y S2) y aclara que «sin casillas» vale para el plano, no para lo construido.
- **Deuda, cerrada** (`3bafda86b`). Los tres tests deciden con la pasada más rápida y siguen escribiendo el percentil 95; el tope sigue en 100 ms.
- Son 10 archivos de producción: los tres nuevos son el arreglo del hallazgo 1 y la ficha lo declara. Sin hallazgos nuevos.

Lo que sigue es la primera pasada, tal como se escribió.

## Hallazgos
1. **Menor. El motivo de un área se escribe en un lado, no sobre ella** (`src/Game/Tools/PlanLabels.cs:89`, `MiddleOf`).
   - Toma el punto medio de la lista de vértices, que vale para la línea de una zanja. En un rectángulo de 4 vértices es la mitad del lado entre el 2.º y el 3.º.
   - Se ve en la captura 06: «El plano no cambia el terreno» sale centrado en el borde derecho. En la 05, a 20 m, ese borde queda fuera de la pantalla: el área está en rojo sin motivo y el panel solo dice «1 problema».
   - La función es anterior, pero las áreas llegan al juego con esta rama y el archivo es nuevo de ella.
   - **Arreglo**: que la marca de un área lleve un punto interior de su forma (también si es cóncava, cruzada o con hueco), calculado en Presentation con su test antes. La zanja y los caminos no cambian.
2. **Menor. Un comentario promete más de lo que hace el código** (`src/Game/Tools/TerrainToolNode.cs`, `_Process`: «so neither shows doubled or missing for a frame»).
   - El cambio de orden es correcto: antes, el plano se pedía un fotograma después del fantasma. Pero cada `PlanDrawing` tiene su propia `PreviewLane` y recoge su malla por su lado, así que las dos pueden llegar en fotogramas distintos.
   - Además, el fantasma usa ahora la clase que `TakeDrawing` recordó en el fotograma anterior: cambia de color un fotograma después de la respuesta. No se aprecia, pero conviene saberlo.
   - **Arreglo**: que el comentario diga solo que se piden en el mismo fotograma, y que «Desviaciones» no dé el parpadeo por resuelto.
3. **Menor. El borde dentado queda sin destino en la ficha** («Capturas», punto 4).
   - **Arreglo**: citar `production/epics/suavizado-del-terreno.md` (S1 y S2) y avisar en «Qué debe mirar» de que lo ya construido sí sale dentado; ahora le pide comprobar «sin casillas».

## Lo que pedía mirar la principal
- **7 archivos de producción: justificado.** Cinco son la historia; `TerrainToolKeys` y `CursorText` salen del nodo para tener test. `PlanDrawing` corrige un fallo real (los textos se iban con la malla) y `PlanLabels` es su corte, porque tenía 345 líneas en `main` (ahora 276). Van en commits aparte y la ficha lo declara. Partirla dejaría los textos fuera de sitio en el juego.
- **Punto decimal en español: no es un defecto.** La regla 9 de `interfaz/idioma-y-textos` (aprobada) fija punto decimal y coma de miles en todos los idiomas, y `data/locale/es/language.po` la cumple. El «120,75 m» del test sale de su catálogo de prueba. Cambiarlo es decisión del usuario.
- **Borde dentado: no se puede solucionar ahora.** Es el terreno construido por casillas, igual que en las zanjas; el plano sin confirmar sale recto. Lo recoge la épica `suavizado-del-terreno`, aplazada: necesita antes un spike sobre Terrain3D, una nota o ADR sobre el ADR-0017 y un cambio de especificación.
- **Test de tiempo: sí es deuda solucionable** (abajo).

## Deuda solucionable de la primera pasada (cerrada)
- `tests/Presentation.Tests/Tools/PlanTriangulationSpeedTests.cs`, `AClickThatDrawsAStraightStrokeOf600M_…`: 129,94 ms contra 100 ms con otra sesión compilando. Ya falló en `2026-12-27-bateria-c.md` (47,8 ms a solas), que pedía anotarlo si se repetía.
  - **Arreglo**: decidir con la pasada más rápida, como ya hace `CostsPerVertex` en el mismo archivo (la carga solo suma tiempo), y seguir escribiendo el percentil 95. Vale para los tres tests que usan `PercentileOnTheWorkerMs`. No subir el tope de 100 ms, que es el de ADR-0016 D7. Es solo un archivo de test.

Queda apuntado, sin solución ahora: el borde dentado (épica `suavizado-del-terreno`) y el color de la tierra de relleno (`[PREGUNTA]` de terraformación que cita la ficha).

## Comprobado al leer
- **CA-1 y CA-2**: el clic vale con Excavar y Rellenar. Al rellenar, las teclas de ancho y la rueda no cambian nada. Los cortes por diálogo y por campo de texto siguen en el nodo. Las teclas de la zanja hacen lo mismo que antes.
- **CA-3**: paso, área mínima y ancho mínimo salen de `data/`; `Fill` se pone al construir y `_ground` antes de conectar el nodo de terreno.
- **CA-4**: sin cambios no se rehacen el texto del cursor, el fantasma ni el dibujo. Los archivos tocados no pasan de 300 líneas.
- **Textos de las marcas**: con `TopLevel` quedan en su punto del mapa y se siguen ocultando con el dibujo. El arreglo vale también para los caminos.
- El test va antes que la implementación y el fallo inicial está anotado.
- La última partida jugada es anterior a `26b414fb0`, que solo reescribe la función de altura sin cambiar el cálculo. Al arreglar el hallazgo 1 hay que volver a jugar y repetir las capturas 05 y 06.

## Capturas para el usuario (2)
1. `02-area-cruzada-con-hueco.png`: el plano sigue lo dibujado, respeta el hueco y se lee la cota.
2. `04-relleno-confirmado-terreno-subido.png`: el relleno construido, con el borde dentado y el color de la tierra, que ya se sabe que faltan.
