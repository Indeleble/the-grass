# Revisión previa: `sesion/r1093-forma-excavada` (suavizado 001 y 002)

Revisión independiente (`r1094-revision-forma`), 2026-12-28. Primera vuelta: `main...d437cb7a1` (1 medio y 4 menores). Segunda vuelta: solo `d437cb7a1..92ce11500`. Todo sale de leer el código; no he compilado ni pasado pruebas.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 3

Los cinco hallazgos de la primera vuelta están cerrados y la 003 ya tiene lo que necesita. Quedan tres menores nuevos: uno de coste, uno de evidencias y uno de documentos.

## Abiertos (segunda vuelta)

### m5 (menor): cada corte terminado vuelve a copiar todo lo excavado en la partida
`src/Simulation/World/Terraforming/WorkOrders.Excavations.cs:17`, `:88`

Al subir `DugRevision`, `ExcavationsToPublish` rehace las casillas de **todos** los encargos, con un `SortedSet` por encargo, también las de los terminados, que ya no cambian. El coste de cada corte crece con todo lo excavado desde el principio. Lo introduce el arreglo de M1: antes solo se copiaban las formas. No lo he medido; hoy puede no notarse.

**Arreglo:** reutilizar la entrada publicada de cada encargo que no haya excavado desde la última vez y rehacer solo la del que cambió. Test: tras terminar un corte de un encargo, las `Cells` de otro ya terminado son el mismo array. De paso, la 003 sabría por referencia qué encargos han cambiado.

### m6 (menor): no consta el verde tras los arreglos
Ficha 001, línea 30, y ficha 002, «Verde final»

Los arreglos tocan `src/Simulation`, pero el «Verde final» es el de antes, sin cambios. Falta anotar las rápidas, las lentas de lo tocado y el hash con río de esta ronda (`sesiones.md`, «Tiempos», punto 2). Si ya se pasaron, basta escribirlo; si se arregla m5, se pasan una vez después. Por lectura no espero que cambie el hash: `DugRevision` no entra en él ni en el guardado.

### m7 (menor): restos en la ficha 002 y una línea larga
- «Un trazo que no excava ninguna casilla no da forma» ha quedado dentro de «Regla para la 003». Es una decisión propia: va en la lista de arriba.
- «Archivos (4)» nombra `WorkOrders.Roads.cs`, que ya no cambia respecto a `main`, y las decisiones dicen «5 en total». Son 6: `TerraformingPlanEvaluator.cs`, `PublishedEarthworks.cs`, `EarthworksPublisher.cs`, `WorkOrders.Excavations.cs`, `WorkOrders.cs` y `WorkOrders.Saving.cs`.
- `ConfirmWorkOrder.cs:94` mide 136 caracteres; el resto del archivo no pasa de 120.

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
- `Excavations` conserva la misma referencia mientras no cambia: basta compararla para saber si hay que rehacer algo.
- Las formas de obras sin terminar también se publican, con las casillas excavadas hasta ese momento.
