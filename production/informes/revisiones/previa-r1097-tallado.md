# Revisión previa: `sesion/r1097-tallado` (suavizado 005 y 006)

Revisión independiente (`r1098-revision-tallado`), 2026-12-29, sobre `main...3e5aede64`. Leídos todo el código y los tests nuevos. Las sondas se hicieron en una copia temporal fuera del repositorio (`%TEMP%\r1098-sonda`, sin borrar: se puede eliminar): escena de prueba con vistas añadidas, un test del campo y un cálculo aparte del recorrido del rayo. No he repetido la batería.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 6
Deuda solucionable pendiente: 1

## Medio
**M1. Un tapón de 2 m en una zanja ancha se ve a rayas y deja ver lo de detrás** (`terrain_surface.gdshader`, `dug_step`; lo agrava `b1d16ac97`).
- **Causa:** sobre el fondo, el rayo avanza de una vez hasta el pie del talud. `dug_step` supone que el suelo no sube antes, pero sí sube donde la forma deja de valer. Si el paso es más largo que el tapón, el rayo cae al otro lado y la búsqueda de la pared ni empieza.
- **Visto:** zanja de 10 m de ancho y 7 de hondo con una fila de casillas rellena. La pared del tapón sale en franjas y entre ellas se ve la zanja de detrás. Sin sombras sigue igual. Con sombras aparecen además franjas de luz en el suelo de delante, que sin tapón no salen.
- **Calculado:** rayos de 5 a 35° que deberían dar en un tapón de 2 m y lo atraviesan:

| Zanja (ancho × fondo) | Hoy | Paso anterior a `b1d16ac97` | Avance horizontal ≤ 1 m, 32 pasos |
|---|---|---|---|
| 4 × 2 m | 0 % | 0 % | 0 % |
| 6 × 3 m | 3 % | 0 % | 0 % |
| 8 × 3 m | 12 % | 0 % | 0 % |
| 10 × 5 m | 29 % | 19 % | 0 % |

- Con tapones de 4 m no atraviesa ninguno. Las capturas de la rama solo prueban un tapón de 14 m.
- **Arreglo:** limitar a 1 m el avance horizontal de cada paso y subir `dug_ray_steps_max` a 32. Con 12 pasos, hasta el 18 % de los rayos se queda corto; con 32, el 2 % en el peor caso. Si cambia el dato, cambia también el valor de la migración 4→5. El coste se mide en la 007. Captura nueva: tapón de una fila en una zanja de 8 a 10 m.

## Menores
**m1. Redondear la profundidad reduce los píxeles sin dibujar, pero no los elimina** (`DUG_DEPTH_GRID_M`).
- Dos cálculos casi iguales pueden caer a lados distintos del redondeo, y entonces difieren 1 cm.
- **Medido** con fondo magenta y 25 vistas fijas de 1600×900: 6 vistas con entre 1 y 4 píxeles sueltos dentro de las zanjas. Al mover la cámara cambiarían de sitio. A 3,4 km del origen no empeora.
- Con `rendering/driver/depth_prepass/enable=false`: 0 en las 25.
- **Arreglo:** desactivar la pasada previa y quitar el redondeo, si las capturas siguen limpias. El coste de toda la escena se mide en la 007.

**m2. La luz de la pared depende de dónde mira la cámara** (`dug_paint`, rama `wall`).
- La normal es la dirección del rayo al revés, así que la misma pared se aclara u oscurece al girar la vista. Sale de leer el código; no lo he capturado.
- **Arreglo:** normal según el eje en que salta el campo entre `above` y `at`, orientada hacia el lado cavado.

**m3. El cruce de la escena no es el que publica el juego, y la ficha y el README dan una causa equivocada** (`DugTrialShapes.cs`; ficha 006, «Pendiente»; README de evidencias).
- La escena da a cada encargo toda su banda. El juego no: `ResolvedPlan.Dig` descarta las casillas que ya están al fondo o por debajo.
- Con las casillas reales y fondos iguales, la muesca de la esquina desaparece. Lo que queda en las esquinas agudas es el resto normal entre dos taludes, y el campo coincide con el ideal.
- **Arreglo:** la escena quita las casillas ya cavadas y añade un cruce con fondos distintos, que cierra también lo que falta del hallazgo 7 del especialista. Corregir los dos textos según «Para una historia».

**m4. Las formas de prueba van en el ensamblado del juego** (`DugTrialShapes.cs`). Es pública y sin guarda, así que entra en Release, aunque solo la usa `DugTrial`, que va con `#if TOOLS`. **Arreglo:** `#if DEBUG` en todo el archivo.

**m5. Una tesela que no cabe no se vuelve a intentar** (`DugTileTextures.WriteTile`, `DugFieldUploadPump.UploadFrame`).
- La bomba la da por subida. Aunque después se libere una capa, esa zanja no se dibuja hasta que el campo cambie allí. En un camino falta pintura; aquí falta la zanja entera.
- Es difícil de alcanzar: 512 teselas son varios kilómetros de zanja.
- **Arreglo:** que `WriteDugTile` diga si cupo y la bomba vuelva a encolarla cuando se libere una capa. Con test.

**m6. La prueba de «sin teselas se dibuja igual» es anterior a los arreglos.** La ficha habla de cinco vistas y hoy hay siete. La he repetido: 25 vistas con `--dug-none`, 0 píxeles distintos entre el sombreador de `main` y el de la rama. **Arreglo:** anotarlo en la ficha.

## Deuda solucionable
**d1.** `DugTileTextures` repite casi entero `RoadTileTextures` (capas, tabla de trozos, confirmación y liberación), y `RoadTileSlots` sirve ya a los dos con nombre y aviso de caminos. **Arreglo:** sacar lo común a una clase y quitar «Road» del nombre, en un commit `refactor` aparte.

## Mirado y correcto
- **Arreglos 1 a 3 del especialista:** el rayo con cámara ortográfica, `LIGHT_VERTEX` y el avance sobre el fondo plano sin tapones. El 4 (pared) funciona salvo M1 y m2.
- **Migración de `terrain_view` 4→5:** valores congelados iguales a los del juego base; hay tests de versión 4, valores ausentes, fuera de rango y límites.
- **Subida:** respeta el tope, cada trozo se encola una vez, se lee la tesela más nueva y solo se confirma si hay algo. Sin cambios no reserva, con test. Si falla la construcción, se libera lo ya creado.
- **En el juego nada cambia:** nadie da `TerrainBuildSource.Dug` fuera de la escena de prueba.
- **Filtro:** `comprobar-premisas` y `comprobar-historia`, sin hallazgos; `comprobar-deuda`, solo CARPETA ajenas; `comprobar-antes-de-revisar -SinCompilar`, un aviso (código posterior a la ficha: solo quita un `using`). Test antes que implementación en las dos historias.

## No se puede cerrar ahora
- Captura de la 006 y margen de 6 m en zanjas de más de 5,7 m de hondo: decisión del usuario.
- Sesgo de sombra con luces puntuales: no hay ninguna en el juego.
- Para la 007: coste en GPU; volver a encolar todas las teselas si se reconstruye la vista; y que la cámara no baje de la tapa de una zanja honda, porque desde debajo el terreno no se dibuja (visto en una sonda).

## Para una historia (003/002, ya integrado; no cuenta aquí)
**Causa exacta.** Publicar solo las casillas que de verdad bajaron **ya se hace** y no lo resuelve. El defecto real sale en cruces con **fondos distintos**, lo normal en terreno con pendiente. En las casillas comunes el suelo está en el fondo más hondo, y `DugField.Judge` exige que esté justo en el de cada forma. La menos honda deja de valer ahí, se cavara antes o después, y su hueco se cierra hasta el borde de la casilla. Si la honda es la posterior, además la anula la regla de `Cells`.
- **Sonda** (zanjas de 2 y 4 m, fondos a 1 y 2 m): 37 muestras demasiado altas, hasta 0,99 m, si la honda es la posterior; 31 y 0,87 m si es la anterior. Con fondos iguales y casillas reales, 0.

**Arreglo propuesto.** Una forma vale también donde el suelo está **por debajo** de su fondo, si en esa casilla vale otra forma más honda y la casilla no se ha rellenado desde que quedó a su cota.
- **Dato que falta:** las casillas rellenadas por cada encargo. Salen de los tramos `Fill` terminados, incluidos los de cierre, que ya se guardan: no debería cambiar ni el guardado ni el hash.
- **Escenario A** (rellenar y volver a cavar más estrecho): hay relleno en medio, la ancha sigue anulada, también si la segunda va más honda.
- **Escenario B** (cancelar a medias y terminar más estrecho): la primera nunca dejó esas casillas a su cota, sigue anulada.
- **Tests:** A y B, A con la segunda más honda, y el cruce con fondos distintos en los dos órdenes y dentro de un mismo encargo.
- **Archivos previstos (4):** `PublishedEarthworks`, `WorkOrders.Excavations`, `WorkOrders` (avisar al terminar un relleno) y `DugField`. Antes de la 007. No lo he probado.
