# Revisión previa: `sesion/r1093-forma-excavada` (suavizado 001 y 002)

Revisión independiente (`r1094-revision-forma`), 2026-12-28. Primera vuelta: `main...d437cb7a1` (1 medio y 4 menores). Segunda vuelta: solo `d437cb7a1..92ce11500` (3 menores). Tercera vuelta: solo `92ce11500..b5319b81b`. Todo sale de leer el código; no he compilado ni pasado pruebas.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Los ocho hallazgos están cerrados y la tercera vuelta no añade ninguno. La 003 tiene lo que necesita.

## Cerrados (segunda vuelta)
- **m5, cada corte volvía a copiar todo lo excavado:** las casillas de cada encargo se guardan en una columna (`WorkOrders._dugCells`) y un corte solo borra las de su encargo. Se borran en los dos sitios donde pueden cambiar: al terminar un tramo de corte (`WorkOrders.TryMove`) y al cargar (`Restore`). La columna sigue a las filas de la tabla y queda fuera del hash y del guardado. El test compara que el encargo que no excavó conserva el mismo array.
- **m6, verde tras los arreglos:** anotado en las dos fichas (rápidas, lentas de `World` y publicación, y hash con río sin cambio). Son las cifras de la sesión; no las he repetido.
- **m7, restos:** la decisión está en su lista, «Archivos» nombra los 6 y la línea larga de `ConfirmWorkOrder.cs` está partida.

## Cerrados (primera vuelta)
- **M1, dónde deja de valer una forma:** se publican por encargo sus formas y las casillas que excavó, y la regla está escrita en `PublishedEarthworks.Excavations` y en la ficha 002. Resuelve los escenarios A y B y conserva las dos formas en un cruce. Un encargo posterior sin forma (un camino) también anula. El orden por id sirve porque dos encargos sin terminar no pueden compartir casilla (`overlaps_work_order`), salvo los de un mismo camino, que no llevan forma. Hay test de cada caso.
- **m1, arco imposible:** `ArcSampling.FitsItsChord` en `IsWellFormed`, que comparten la orden y la carga. Test con los límites y con el tramo de longitud cero.
- **m2, talud de cierre:** `IsDug` exige `IsClosing: false`, con test.
- **m3, comentarios:** corregidos; el resumen de `Excavations` avisa de que también salen entradas de en medio.
- **m4, documentos:** la ficha 001 dice que las partidas anteriores no se cargan; el glosario ya cita la versión 9.

## Comprobado en lo cambiado
- `DugRevision` sube en el único camino que termina un tramo (`WorkOrders.TryMove`) y al cargar, así que no queda publicado nada viejo.
- Sin cambios sigue sin copiar ni reservar.
- El orden de los commits es correcto: refactor aparte, test con fallo por aserción e implementación después.

## Sin cambios desde la primera vuelta
- Determinismo, orden 9, sección 4, lotes, cancelación y publicación inmutable: correctos.
- Filtro sin modelo (pasado sobre `d437cb7a1`, no repetido): `comprobar-premisas` y `comprobar-historia` sin hallazgos; `comprobar-deuda` sin EXACTA y tres CARPETA ajenas (TD-365, TD-503, TD-511).

## Para la 003
- Las `Cells` de un encargo conservan el mismo array mientras ese encargo no excave: comparándolas se sabe cuál ha cambiado.
- `Excavations` conserva la misma referencia mientras no cambia: basta compararla para saber si hay que rehacer algo.
- Las formas de obras sin terminar también se publican, con las casillas excavadas hasta ese momento.
