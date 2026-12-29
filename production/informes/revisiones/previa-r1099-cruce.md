# Revisión previa: `sesion/r1099-cruce` (suavizado 011 y 012)

Revisión independiente (`r1100-revision-cruce`), 2026-12-29. Primera pasada sobre `main...854d89bef`; repaso de `854d89bef..cc2860073`; **segundo repaso de `cc2860073..45bbc0d1d`**, solo lo cambiado. Las sondas se hicieron en una copia temporal fuera del repositorio. No he repetido la batería ni el hash.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Segundo repaso: R1, R2 y sombreador
**R1 (medio), surcos en el frente de la honda: cerrado.** La distancia se aplana en toda muestra con otro fondo entre sus ocho vecinas (`DugRuling.HasAnotherBottomBeside`). Con eso, en un cuadro con dos fondos el suelo dibujado es la media de sus muestras y no puede bajar de la más baja. Cada trozo calcula un anillo de una muestra más, y `MarkAround` rehace también al vecino.

**R2 (menor), picos en cruces muy oblicuos: cerrado.** Deciden las casillas más cercanas que la menos honda sí tenía que cavar, hasta 6 (`DugHistory.HasComeUpTo`). El cuadro de 13 casillas cabe en el trozo de 16, así que `IsInOrNear` no se salta ninguno.

**Sonda** en la copia temporal: 720 cruces (4 fondos, 4 anchos de la menos honda, 3 de la honda, 15 ángulos de 3° a 170°), con la honda antes, después y a medias, y la menos honda confirmada o avanzando en 9 pasos:
- Ningún surco; los trozos vecinos coinciden en su borde; rehacer solo lo cambiado da lo mismo que empezar de cero.
- M1 sigue cerrado: confirmar la menos honda no cambia nada.
- El campo da el suelo más bajo en todos salvo 2, a 3°. En otros 3 (a 3° y 13°), la menos honda aparece unos 8 m por delante de su obra. En los ejemplos que he mirado de los 5, el talud queda por encima del terreno y no se dibuja: no es un hallazgo.
- Los 77 tests `DugField*` pasan en la copia (incluida la sonda).

**Sombreador, por lectura:** correcto. El fondo cuenta siempre en la normal y la distancia solo sobre el pie; con un solo fondo da lo mismo que antes. `dug_is_wall` depende solo del punto, y su umbral (2 veces el talud) queda por encima de lo que sube un talud en diagonal (1,41). El rayo que se pasa vuelve al suelo con la bisección, como dice el comentario.

**Orden y filtro:** los tests de R1 y R2 van antes que su arreglo. `comprobar-antes-de-revisar -SinCompilar`, sin avisos; `comprobar-deuda`, solo CARPETA ajenas. No he vuelto a medir el tiempo de rehacer un trozo.

## Cerrados en el primer repaso
- **M1** (la menos honda cambiaba la honda antes de llegar): cerrado. En 108 cruces (4 anchos, 3 diferencias de fondo, 9 ángulos), confirmar la menos honda sin cavar no cambia ninguna muestra. Los tests cubren también la cancelada antes del cruce y la llegada por el trozo vecino. Dejó R2, ya cerrado.
- **M2** (coste de `Take`): cerrado. Ya no hay índice por casilla y un test limita la memoria. Los tiempos son los de la ficha 011 (1,56 ms y 35 KB); no los he vuelto a medir.
- **M3** (escalón del cruce, historia 012): cerrado con las dos zanjas terminadas. En los mismos cruces, en los dos órdenes, el campo da el suelo más bajo salvo en R2, y no hay surcos. Con la honda a medias quedaba R1. Los dos, ya cerrados.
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
- Repaso de `godot-shaders-specialist` sobre los arreglos que pidió (`8890b165d`): lo reparte la principal.
- El soak, que pasa la principal.
