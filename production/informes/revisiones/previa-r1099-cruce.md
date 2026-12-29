# Revisión previa: `sesion/r1099-cruce` (suavizado 011)

Revisión independiente (`r1100-revision-cruce`), 2026-12-29, sobre `main...854d89bef`. Leídos el código y los tests cambiados. Las sondas se hicieron en una copia temporal fuera del repositorio. No he repetido la batería ni el hash.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5
Deuda solucionable pendiente: 3 (M3, m1 y m2)

## Medios
**M1. Una zanja que aún no ha llegado al cruce ya cambia el dibujo de la honda** (`DugHistory.Holds` y `WasCutDownTo`, `src/Presentation/View/DugHistory.cs`).
- **Causa:** basta con que un encargo anterior cavara la casilla. No se mira si la zanja menos honda ha llegado allí. Un encargo se publica con su forma desde que se confirma, sin haber cavado nada (`WorkOrders.ShowsShapes`).
- **Escenario:** zanja honda terminada; se confirma otra menos honda que la cruza. Antes de la primera palada, el talud de la honda pasa a dibujarse como suelo de la otra, en trozos con borde de casilla.
- **Medido** con las zanjas de `DugFieldCrossingTests` (honda primero), mirando x de 28 a 40 m: cambian 52 muestras. Por ejemplo, en (34 000, 22 000) la distancia pasa de 828 a −4000 mm y el fondo de 80 000 a 90 000.
- **También al cancelar:** con solo la mitad oeste de la menos honda cavada salen las mismas 52. Si se cancela así, el dibujo se queda mal para siempre. Es el escenario B con una honda anterior, que los tests no cubren.
- **En `main` no pasa** con fondos distintos: esa forma no vale donde el suelo está por debajo de su fondo.
- **Arreglo propuesto (sin probar):** que la forma valga en una casilla más honda solo si ya vale por su propio fondo en una casilla vecina de su banda. Al cambiar el relieve de un trozo habría que volver a juzgar también las casillas vecinas de otros trozos.
- **Tests que faltan:** menos honda confirmada sin empezar, y cancelada antes del cruce, las dos sobre una honda ya cavada.

**M2. `DugField.Take` cuesta unas 8 veces más y reserva 12,5 MB cada vez** (`DugHistory.Take`).
- **Causa:** rehace el historial entero, con un `HashSet` por encargo y una `List` por casilla. Ocurre al terminar cada tramo de corte y, desde esta rama, también cada relleno.
- **Medido** en Release, mapa de 512×512, sin cambios en lo excavado; mediana de 60 llamadas:

| Encargos (casillas cavadas) | `main` | Rama |
|---|---|---|
| 20 (8 480) | 0,50 ms, 3 KB | 0,53 ms, 1,2 MB |
| 200 (84 800) | 1,22 ms, 34 KB | 9,45 ms, 12,5 MB |

- Hoy no se nota, porque el juego no usa el campo hasta la 007. Entonces caería en un fotograma.
- **Arreglo propuesto:** conservar lo calculado de los encargos cuyos `Cells`, `Filled` y `Shapes` no cambian (la simulación ya reutiliza esas listas) y guardar los cortes por casilla sin una lista para cada una.

**M3. El escalón del cruce sigue ahí y se deja para una 012 sin ficha** (`DugFieldTile.Offer`; ficha 011, «Pendiente»).
- La sesión lo midió: hasta 0,76 m de más en la escena de prueba. El código lo confirma: justo fuera del borde de la honda gana el suelo plano de la menos honda, no el talud, que ahí está más bajo.
- Con esto la historia no consigue lo que dice su título en la propia escena de prueba.
- El defecto viene de la 003, pero la regla «Antes de integrar, todo lo solucionable» (punto 3) no admite el tamaño como motivo: la 012 se hace en esta rama o la rama espera. Lo contrario lo decide el usuario.
- `AssertBothWhole` fija el comportamiento actual (fuera de la honda manda el fondo de la otra): la 012 tendrá que cambiar ese test.

## Menores
**m1. `DugTrialShapes` da su relleno como casillas cortadas** (`DugTrialShapes.Excavations`, última entrada). Con `Filled` ya publicado, la escena no prueba el relleno como lo publica el juego. Lo apunta la propia ficha; es un cambio de una línea.

**m2. Sobran 9 capturas** en `production/informes/evidencias/suavizado-011/`. Su README dice que son redundantes y se pueden borrar. Bastan `bottoms` y `bottoms-reversed`.

## Mirado y correcto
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

## No se puede cerrar ahora
- El soak, que pasa la principal.
