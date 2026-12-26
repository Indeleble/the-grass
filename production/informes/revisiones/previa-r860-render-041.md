# Revisión previa: r860-render-041 (`main...sesion/r860-render-041`, `60ccfaa7`)

> **Fecha**: 2026-12-26 · **Sesión**: r861 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasadas**: 1.ª completa (`9cc6f748`) y 2.ª sobre `9cc6f748..60ccfaa7`
> **Historias**: render 041 (el faldón sigue al borde) y 023c-2 (medida de las teselas de camino), con la cadencia real de los mips (T1 del triaje del 2026-12-26)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo (2.ª pasada, worktree de la rama)
- `comprobar-premisas.ps1` sin hallazgos; `comprobar-historia.ps1 -Rama`, 4 historias sin problemas; `validar-docs.ps1`, 0 errores y 0 avisos.
- Tests y build: **no los he ejecutado**. La ficha da rápidas 2527 y 10077, 0 fallan, y `src/Game` sin avisos.

## Hallazgos de la 1.ª pasada, todos cerrados

### H1 · medio · cerrado (`5431b8ea`): basura y malla sin liberar en cada reconstrucción del faldón
- `MapSkirt` conserva nodo, malla, material, índices y normales; `Rebuild` solo reescribe alturas y colores, libera los dos `Variant` y rehace la superficie. `ValleyView` lo libera en `_ExitTree` y nunca hay dos.
- Leído: la geometría es la de antes (mismas posiciones, puntos de muestreo, triángulos y rebaje bajo el margen); el material se vuelve a poner tras `ClearSurfaces`; las matrices tienen el tamaño exacto.
- Según la ficha: 3,7 MB a 440 B gestionados por reconstrucción y máximo de 5,8 a 3,1 ms (Debug, carga no controlada); malla con el mismo SHA-256. No lo he repetido.

### H2 · medio · cerrado (`c1f4de97`, `cbe620ec`): el p99 de las teselas era el primer fotograma en frío
- La vuelta en frío se imprime aparte y la serie reúne al menos 300 fotogramas de vueltas en caliente; al acabar no quedan teselas. El test va antes que la implementación.

### H3 · menor · cerrado (`1fd07453`): los 432 B por fotograma sin destino
- Ficha render 043 (`Lista`) con criterios comprobables, enlazada desde la 023c-2.

### H4 · menor · cerrado: comentario de `OwnsTheTerrainUploads`
- Dice que solo se retienen los trozos del terreno y que se mide sin caminos.

### H5 · menor · cerrado: fichas desfasadas
- Nota en la 037-2 y fechas al día en 037-2, 041 y 023c-2.

## Visto y descartado
- La 041 aún dice en «Archivos» que son 2 de producción y que `ValleyView` «sustituye el nodo», y su autorrevisión «`MapSkirt.cs` (solo comentario)». **Motivo:** son el plan previo y la revisión de la primera entrega; la viñeta siguiente y las Evidencias ya cuentan el cambio (3 archivos, dentro del límite).

## Apuntado, no solucionable en esta rama
- **432 B por fotograma en reposo:** no los trae la rama, el origen no se conoce y los sospechosos están fuera de estas historias. Destino: render 043.

## Para la principal
- **CA-H037-2-6 puede no cumplirse:** con la cadencia real, 19 de 147 fotogramas son de mips (p50 2,76 ms, máximo 3,82; Debug y con carga). Lo decide la medida en reposo; hasta entonces la fila de CA-H028b-6 de `hallazgos-abiertos.md` no debería decir «cumple».
- Al integrar: cerrar TD-534 y la fila «Cadencia real de los mips en la sonda»; añadir a la tabla de la épica la 041, la 023c-2 y la 043.
- Pendientes que no son hallazgos: captura de la 041, su coste en reposo y CA-H023c2-3.
