# Revisión previa: r810-render-023c (`main...sesion/r810-render-023c`, `0df02d4c`)

> **Fecha**: 2026-12-25 · **Sesión**: r813 (solo lectura, sin `dotnet`, Godot ni subagentes) · **Pasada**: 1.ª

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 4

La deuda solucionable son los mismos cuatro hallazgos: 1 medio y 3 menores.

## Filtro sin modelo
- `comprobar-historia -Rama`: 1 historia, sin problemas. `comprobar-deuda -Rama`: solo TD-534 (EXACTA).
- `comprobar-premisas` no se ha pasado: solo mira `Simulation` y `ModApi`, que la rama no toca.
- `git merge-tree` con `main` (`80d341ae`): sin conflictos. Árbol de la rama limpio.
- El verde es el que declara la ficha: aquí no se ha ejecutado ninguna prueba del proyecto.

## Hallazgos

**1 · medio · un camino recto largo en diagonal tarda segundos en verse.** `src/Presentation/View/RoadFieldTracker.cs:54`, `src/Presentation/View/RoadFieldUploadPump.cs:49`, `src/Presentation/View/RoadFieldTile.cs:165`.
- El rastreador marca todos los trozos de la caja del tramo. Un tramo recto tiene un eje de solo dos puntos (`RoadNetwork.cs`, `AxisOf`), así que en diagonal la caja es casi toda terreno sin camino.
- La bomba gasta el tope de 2 por fotograma también en los trozos vacíos, por filas de norte a sur.
- Calculado para una diagonal a 45°, con el dato base y a 60 fps:

| Largo | Trozos marcados | Con camino (aprox.) | Tiempo hasta verlo entero |
|---|---|---|---|
| 200 m | 25 | 13 | 0,2 s |
| 500 m | 144 | 34 | 1,2 s |
| 1 000 m | 529 | 67 | 4,4 s |
| 2 000 m | 2 025 | 133 | 17 s |

- No he encontrado un largo máximo de tramo en los datos ni en las herramientas; el mapa mide 4 000 m. CA-H023c-4 pide verlo «al paso siguiente». Con varios caminos a la vez, los demás esperan en la misma cola.
- El mismo recorte por caja está en `IsReachedBy`: cada trozo vacío de la diagonal crea una tesela de unos 21 KB, calcula hasta 4 225 muestras y la tira. El comentario de `RoadFieldTile.cs:154-155` («a chunk without roads allocates nothing») no se cumple ahí.
- El rastreador es de la 022, pero esta rama es la primera que lo pone en el juego.
- **Arreglo propuesto**: medir la distancia del segmento al cuadrado del trozo, no solo su caja, con una única función para marcar y para `IsReachedBy`. Son 5 archivos de producción en total. Tests antes: una diagonal de 1 000 m no marca un trozo lejos del eje, y `Generate` de ese trozo reserva 0 B.

**2 · menor · la igualdad con la tesela antigua no tiene test.** `tests/Presentation.Tests/View/RoadFieldTests.cs`, `Generate_LongRoad_IsTheSameTileAsThatOfItsPartNearTheChunk`.
- La ficha lo cita como prueba de «el mismo resultado», pero compara el código nuevo consigo mismo. Un fallo común en `Range` o en `Offer` pasaría.
- **Arreglo propuesto**: comparar todas las muestras con una referencia directa escrita en el test (mínimo sobre todos los segmentos, empate para el construido), con caminos oblicuos, solapados, de varios anchos y de un solo punto.

**3 · menor · comentario falso.** `src/Presentation/View/ValleyTerrainFeed.cs:118`: «Publications merged into one carry a network each».
- `StepPublication.Merge` vacía lo compartido, así que una publicación fusionada lleva una sola red, la última. El código es correcto; hay que corregir o quitar el comentario.

**4 · menor · el límite de 2 ms (p99) queda sin medir y sin destino.** Ficha 023c, «Tiempo de `Generate`».
- Son 2 teselas de 0,65-0,67 ms en Release, o sea unos 1,3 ms antes de copiar muestras y subir a la tarjeta. La sonda del valle no mide las teselas de camino.
- La medida pide la máquina en reposo y no bloquea. Falta escribir en la ficha qué historia o disparador la recoge.

## Lo que se pidió mirar
- **Resultado de la tesela sin LINQ: el mismo.** Traduje los dos algoritmos a Python y los comparé en 400 casos al azar (1 a 3 caminos, ejes de 1 a 5 puntos, 4 anchos, construidos y en obra): distancias y tipos idénticos muestra a muestra. En 48 no hay tesela en ninguno de los dos.
  - Diferencia teórica: ahora el empate se decide en `float`. Dos caminos a menos de una milésima de milímetro cuentan como empate y gana el construido. No se ve.
- **Coste por fotograma sin cambios**: una comparación de referencia por publicación y una cola vacía. Sin `DrawnIn`, `Update` ni `CommitTiles`.
- **Reservas**: 0 B sin red nueva, con test. Con red nueva se copian los ejes una vez y cada tesela subida reserva unos 21 KB, con el tope de 2 por fotograma.
- **Trozos sin borrar**: no los hay.
  - El rastreador marca los del tramo anterior y los del nuevo.
  - La bomba genera con las secciones más recientes, también para los trozos que esperaban.
  - `RemoveTile` libera la capa y pone a 0 la indirección en el mismo commit. Quitar un trozo que no tenía tesela no hace nada.
- **Orden**: la red que llega antes del terreno espera a `Built`; `Terrain3DView` ya tiene entonces sus texturas.
- **TDD y alcance**: `test` (`562f5f0d`) antes que `feat` (`fc07fcf3`), con 11 fallos por aserción. 4 archivos de producción, los de la ficha.
- **Capturas**: camino entero y unión continua, vistos en las tres.

## Queda apuntado (no se puede ahora)
- Capturas de CA-H023c-4: las tiene que aceptar el usuario. La de cancelar (CA-H023c-3) espera a que la interfaz cancele.
- TD-534 (faldón, `ValleyView.cs`): historia render 041, `Lista`.
- Forma real de las uniones y unión con tramo curvo: 023d (CA-H023c-7 y CA-H023c-8), bloqueada por herramientas 052b.

## Para la principal, al integrar
- Épica, fila 023c: pasa a `Implementada`.
- `hallazgos-abiertos.md`: cerrar el 5 y el 12 de r295 y J1. H11 apunta a CA-H023c-4 y debe apuntar a CA-H023c-8 (023d).
