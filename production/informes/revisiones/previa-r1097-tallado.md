# Revisión previa: `sesion/r1097-tallado` (suavizado 005 y 006)

Revisión independiente (`r1098-revision-tallado`), 2026-12-29, sobre `main...3e5aede64`. Leídos todo el código y los tests nuevos. Las sondas se hicieron en una copia temporal fuera del repositorio (`%TEMP%\r1098-sonda`, sin borrar: se puede eliminar): escena de prueba con vistas añadidas, un test del campo y un cálculo aparte del recorrido del rayo. No he repetido la batería.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Repaso de los arreglos (2026-12-29, `3e5aede64..51fa360ad`)
Leído todo lo cambiado. En la copia temporal, actualizada a `51fa360ad`: compila sin avisos y pasan los 52 tests de campo, bomba, capas y subida. No he repetido la batería ni la prueba sin teselas (`--dug-none`).

| Hallazgo | Estado |
|---|---|
| M1 tapón de una fila | Cerrado: avance de 1 m como mucho y 32 pasos, también en la migración. `plug` y `plug-shallow`: pared entera, sin rayas |
| m1 píxeles sin dibujar | Cerrado: sin pasada previa ni redondeo. Contados por mí con `--dug-gaps`: 0 en 22 capturas (11 vistas, sol normal y bajo) |
| m2 luz de la pared | Cerrado, por lectura: la normal sale de las alturas vecinas, no del rayo |
| m3 cruce de la escena | Cerrado: descarta lo ya cavado, dos cruces con fondos distintos, ficha y README corregidos |
| m4 formas en Release | Cerrado: `#if DEBUG`, también en `MirrorLayer.Fill` |
| m5 tesela que no cabe | Cerrado, con dos tests: se reintenta solo al liberarse una capa |
| m6 prueba sin teselas | Cerrado: la ficha anota 11 vistas y 0 píxeles distintos |
| d1 clase repetida | Cerrado: `FieldTileTextures` y `FieldTileSlots`, en un `refactor` aparte |

- **Arreglos añadidos por la sesión, correctos:** el alcance del campo delante del extremo de una zanja ancha (con test antes) y la franja gris de las zanjas hondas.
- **Sin hallazgos nuevos.** Quitar la pasada previa afecta a todo el juego; ningún código de `src/Game` usa SSAO ni otro efecto que la necesite.
- **Queda apuntado, con destino:** el cruce con fondos distintos, en la historia 011 (ya en `main`); el coste en GPU, ahora también sin pasada previa, en la 007.

Lo que sigue es la revisión original, sobre `3e5aede64`, sin los arreglos que proponía (ya aplicados).

## Medio
**M1. Un tapón de 2 m en una zanja ancha se ve a rayas y deja ver lo de detrás** (`terrain_surface.gdshader`, `dug_step`; lo agrava `b1d16ac97`).
- **Causa:** sobre el fondo, el rayo avanza de una vez hasta el pie del talud. `dug_step` supone que el suelo no sube antes, pero sí sube donde la forma deja de valer. Si el paso es más largo que el tapón, el rayo cae al otro lado y la búsqueda de la pared ni empieza.
- **Visto:** zanja de 10 m de ancho y 7 de hondo con una fila de casillas rellena. La pared del tapón sale en franjas y entre ellas se ve la zanja de detrás. Sin sombras sigue igual. Con sombras aparecen además franjas de luz en el suelo de delante, que sin tapón no salen.
- **Calculado:** en zanjas de 6 a 10 m atravesaban el tapón entre el 3 y el 29 % de los rayos de 5 a 35°; con avance de 1 m y 32 pasos, ninguno.

## Menores
**m1. Redondear la profundidad reduce los píxeles sin dibujar, pero no los elimina** (`DUG_DEPTH_GRID_M`).
- Dos cálculos casi iguales pueden caer a lados distintos del redondeo, y entonces difieren 1 cm.
- **Medido** con fondo magenta y 25 vistas fijas de 1600×900: 6 vistas con entre 1 y 4 píxeles sueltos dentro de las zanjas. Al mover la cámara cambiarían de sitio. A 3,4 km del origen no empeora.
- Con `rendering/driver/depth_prepass/enable=false`: 0 en las 25.

**m2. La luz de la pared depende de dónde mira la cámara** (`dug_paint`, rama `wall`).
- La normal es la dirección del rayo al revés, así que la misma pared se aclara u oscurece al girar la vista. Sale de leer el código; no lo he capturado.

**m3. El cruce de la escena no es el que publica el juego, y la ficha y el README dan una causa equivocada** (`DugTrialShapes.cs`; ficha 006, «Pendiente»; README de evidencias).
- La escena da a cada encargo toda su banda. El juego no: `ResolvedPlan.Dig` descarta las casillas que ya están al fondo o por debajo.
- Con las casillas reales y fondos iguales, la muesca de la esquina desaparece. Lo que queda en las esquinas agudas es el resto normal entre dos taludes, y el campo coincide con el ideal.

**m4. Las formas de prueba van en el ensamblado del juego** (`DugTrialShapes.cs`). Es pública y sin guarda, así que entra en Release, aunque solo la usa `DugTrial`, que va con `#if TOOLS`.

**m5. Una tesela que no cabe no se vuelve a intentar** (`DugTileTextures.WriteTile`, `DugFieldUploadPump.UploadFrame`).
- La bomba la da por subida. Aunque después se libere una capa, esa zanja no se dibuja hasta que el campo cambie allí. En un camino falta pintura; aquí falta la zanja entera.
- Es difícil de alcanzar: 512 teselas son varios kilómetros de zanja.

**m6. La prueba de «sin teselas se dibuja igual» es anterior a los arreglos.** La ficha habla de cinco vistas y hoy hay siete. La he repetido: 25 vistas con `--dug-none`, 0 píxeles distintos entre el sombreador de `main` y el de la rama.

## Deuda solucionable
**d1.** `DugTileTextures` repite casi entero `RoadTileTextures` (capas, tabla de trozos, confirmación y liberación), y `RoadTileSlots` sirve ya a los dos con nombre y aviso de caminos.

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
