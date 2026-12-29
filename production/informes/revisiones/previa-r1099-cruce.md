# Revisión previa: `sesion/r1099-cruce` (suavizado 011 y 012)

Revisión independiente (`r1100-revision-cruce`), 2026-12-29. Primera pasada sobre `main...854d89bef`; **repaso de `854d89bef..cc2860073`**, solo lo cambiado. Las sondas se hicieron en una copia temporal fuera del repositorio. No he repetido la batería ni el hash.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2 (R1 y R2)

## Abiertos tras el repaso
**R1 (medio). Surcos donde la zanja honda está a medias, nuevos con la 012** (`DugFieldTile.FlattenBeside`).
- **Causa:** la distancia solo se aplana en las muestras a las que llegan las dos formas. En el frente de la obra la honda deja de valer de una muestra a la siguiente: la muestra de al lado no recibe su oferta y conserva su distancia de muy adentro (−3500). Al mezclarla con el talud de la honda, el suelo dibujado baja más que las cuatro muestras.
- **Escenario:** zanja menos honda terminada; otra más honda la cruza y solo está cavada hasta la mitad del cruce. Dura mientras se cava, y para siempre si se cancela ahí.
- **Medido** en el centro de cada cuadro de 0,5 m, con la honda a 90° y 4 m de ancho: 3 m más honda, 6 cuadros y hasta 1,00 m por debajo de su muestra más baja; 1 m más honda, 1 cuadro y 0,25 m. Con la regla de unión anterior, 0 en los dos casos. Ejemplo, cuadro (34 500, 22 000): alturas 85 000, 90 000, 90 000 y 90 000; centro, 75 000.
- **Arreglo propuesto (sin probar):** aplanar según el fondo que manda en las muestras de alrededor, no según las ofertas de la propia muestra. En el borde del trozo hay que mirar una muestra más allá, o dos trozos vecinos dejarían de coincidir.
- **Test que falta:** `Update_BetweenTheSamplesOfACrossing_NeverGoesBelowThem` con la honda cavada a medias.

**R2 (menor). En cruces muy oblicuos con poca diferencia de fondo falta un pico de la menos honda** (`DugHistory.HoldsAtItsBottomBeside`, arreglo de M1).
- **Escenario:** honda cavada antes, 0,25 m más honda (un paso de altura de la herramienta), cruzada a 10° o 20°.
- **Medido:** a 10°, 8 muestras hasta 0,32 m demasiado altas con 4 m de ancho y 19 hasta 0,40 m con 8 m; a 20° y 4 m, 2 hasta 0,15 m. Con 1 y 3 m de diferencia, ninguna; tampoco desde 35°, ni con la honda cavada después.
- **Causa probable, por lectura:** en la punta del cruce, las ocho casillas vecinas son de la honda o quedan fuera de la banda, y ninguna está en el fondo de la menos honda.
- **Test que falta:** el cruce oblicuo con 0,25 m en `DeepAxes`.

## Cerrados en el repaso
- **M1** (la menos honda cambiaba la honda antes de llegar): cerrado. En 108 cruces (4 anchos, 3 diferencias de fondo, 9 ángulos), confirmar la menos honda sin cavar no cambia ninguna muestra. Los tests cubren también la cancelada antes del cruce y la llegada por el trozo vecino. Deja R2.
- **M2** (coste de `Take`): cerrado. Ya no hay índice por casilla y un test limita la memoria. Los tiempos son los de la ficha 011 (1,56 ms y 35 KB); no los he vuelto a medir.
- **M3** (escalón del cruce, historia 012): cerrado con las dos zanjas terminadas. En los mismos cruces, en los dos órdenes, el campo da el suelo más bajo salvo en R2, y no hay surcos. Con la honda a medias, R1.
- **m1** (relleno de la escena en `Filled`): cerrado, con test.
- **Sombreador, por lectura:** la normal suma talud y cambio de fondo en las mismas unidades, y con un solo fondo da lo mismo que antes. El avance del rayo sigue siendo válido.
- **Orden:** cada arreglo de comportamiento lleva su test antes y los refactors van aparte.

## Mirado y correcto en la primera pasada
- **Guardado y hash:** `_movedCells` es derivada. No entra en `CopyRows`, que alimenta el guardado y el hash, y se vacía al cargar. `StateVersion` sigue en 4.
- **Determinismo:** las casillas publicadas salen ordenadas y sin repetir. En la vista, los diccionarios y conjuntos solo se consultan por clave, y ningún resultado depende de su orden.
- **Escenario A** (rellenar y volver a cavar más estrecho, también más hondo): el relleno anula el corte y la ancha no vuelve.
- **Escenario B** sin honda anterior: la primera no vale donde no cavó. Con honda anterior, ver M1.
- **Rellenos de cierre:** se publican, con test, y anulan los cortes de su propio encargo y de los anteriores. Es prudente: como mucho se deja de dibujar una forma.
- **Tres fondos en la misma casilla** y cortes de caminos, que no tienen forma: correctos, por lectura.
- **`DugField.Covers`:** la regla nueva no añade casillas por la vía directa, porque exige que allí ya valga una forma más honda.
- **Coste de publicar en la simulación:** la lista de cada encargo se rehace solo si termina un corte o un relleno suyo. Un relleno terminado rehace ahora la publicación entera, como ya hacía un corte. Leído, no medido.
- **Filtro:** `comprobar-antes-de-revisar -SinCompilar` (incluye premisas, fichas y documentos), sin avisos; `comprobar-deuda`, solo CARPETA ajenas. El test va antes que la implementación. No he comprobado los `using` sin uso, que exigen compilar la solución.
- **7 archivos de producción**, más del límite de 6: el séptimo es solo un comentario y la ficha lo declara. No lo cuento como hallazgo.

## No se puede cerrar ahora (no son hallazgos)
- **m2:** las 9 capturas sobrantes de `suavizado-011/`. El borrado se denegó; lo decide el usuario.
- Capturas `bottoms` y `bottoms-reversed` de `suavizado-012/`: las revisa el usuario.
- `godot-shaders-specialist` sobre el cambio del sombreador: lo reparte la principal.
- El soak, que pasa la principal.
