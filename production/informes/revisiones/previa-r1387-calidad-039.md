# Revisión previa: r1387-calidad-039 (calidad-de-codigo 039, partir `Walls.cs`)

> Revisión independiente de solo lectura, sesión `r1391-revision-039`, 2027-01-02. Diff `main...sesion/r1387-calidad-039` (4 commits).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
Commit revisado: ad055796a

El código no tiene defectos. El único hallazgo es de dos fichas, se arregla sin tocar código y es la misma deuda que cuenta la línea de arriba.

## Hallazgos
**M-1 (menor): dos fichas `Lista` tienen el recuento de archivos desfasado por esta división.** Las dos citan `Walls.cs` para cambiar tipos que ahora están en otro archivo.
- `production/stories/terraformacion/historia-034-apilar-muros.md`: el apilado se pide en `WallLine` (`:29`), que ahora está en `src/Simulation/World/Terraforming/Wall.cs:58`. La ficha lista 5 archivos de producción; con `Wall.cs` son 6, más del tope de 5 para una historia `Lista`.
- `production/stories/terraformacion/historia-038-ampliar-torciendo.md`: la orientación pasa a cada sección, es decir, a `WallSection` (`Wall.cs:110`). De 4 archivos pasa al menos a 5. Su «Situación del código» dice que el coste del segmento lee la orientación en `Walls.cs`; ahora lo hace `WallPlan.cs:69`.
- Escenario: al repartir se reclaman las rutas de la ficha, sin `Wall.cs`. El hook corta la sesión al escribir `WallLine`, y la 034 supera el tope sin que nadie lo haya visto.
- Arreglo: corregir las dos listas y el texto de la 038, recontar y partir la 034 si sigue en 6. De paso, mirar las otras fichas `Lista` que citan `Walls.cs` (030-2, 031, 032-2, 033 y 037): no he comprobado si necesitan los archivos nuevos.

## Comprobaciones
- **Traslado literal**: desde `namespace`, el contenido de `Wall.cs`, `Walls.cs` y `WallPlan.cs` en ese orden es idéntico, línea a línea y con las líneas en blanco, al `Walls.cs` de la base. Solo cambian los `using`; no sobra ninguno (IDE0005).
- **Comportamiento y orden de recorrido**: los cuerpos no cambian, y nada en `src/` ni en SimCli recorre los tipos por reflexión ni usa la ruta del archivo de origen. `comprobar-recorridos.ps1`: 0.
- **Guardado**: `WriteOptional`, `ReadOptional` y la lectura y escritura de `Walls` son las mismas; no cambia ninguna versión. Superficie de `ModApi` sin cambios.
- **Hash**: SimCli Release, `--seed 1 --days 1`, con río: 12:00 `535b9d6f9013378b` (el de referencia) y 24:00 `4196cf8193ad2ac0` (el que la ficha anota para antes y después).
- **Tests**: pasados por mí en una copia temporal: rápidas de `Terraforming` y `Architecture`, 1.889 de 1.889; lentas en Release de las carpetas `World` y `Architecture`, 5 de 5 (la ficha da 15 con un filtro propio, que no he repetido). SimCli compila en Release sin avisos. La batería rápida entera no la he repetido: la ficha anota 12.871 en verde.
- **Filtro sin modelo**: premisas, manifiesto, ficha y documentos sin avisos. Deuda: ninguna EXACTA; TD-479, TD-503 y TD-511 son de carpeta y esta rama no cumple su disparador.

## Tests aflojados (1 aviso, explicado)
`folder-cycles-baseline.txt`, tres cifras de `World/Terraforming`: `Entities` 11 a 12, `Geometry` 16 a 18, `World/Terrain` 56 a 58. El test cuenta archivos, no usos (`FolderGraph.cs`), y un archivo que usaba las tres carpetas pasa a ser tres: los tres usan `Geometry` y `World/Terrain` (+2), y solo `Wall.cs` y `Walls.cs` usan `Entities` (+1). No hay dependencias nuevas entre carpetas. Es correcto aceptar la decisión marcada `[PREGUNTA]` en la ficha.

## Notas, sin acción
- En los commits `73b120917` y `a0d7b6b0e` la línea base aún no cuadra; queda bien en `3c3fd616b`. Solo afecta a quien haga `git bisect`.
- La tabla de `production/epics/calidad-de-codigo.md:79` sigue en `Lista`: la actualiza la principal al integrar.

## Repaso corto de la principal (2027-01-02)
M-1 corregido en `ad055796a` (solo `production/`): 030-2, 034 y 038 partidas en fichas de 5 archivos como mucho. El código de la rama no ha cambiado desde `f6e9438e0`.
