# Revisión previa: r1390-calidad-047 (calidad-de-codigo 047, barro y desgaste con el mismo almacén)

> Revisión independiente de solo lectura, sesión `r1392-revision-047`, 2027-01-02. Diff `main...sesion/r1390-calidad-047` (3 commits).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
Commit revisado: 7f002893779fa493ec263105d8e34df85cb1dca4

## Comprobaciones
- **Comportamiento**: sonda diferencial en una copia temporal, con las clases de `main` y las de la rama recibiendo las mismas operaciones al azar (50 semillas; 400 operaciones por semilla en el desgaste y 300 cierres en el barro). Tras cada una coinciden los bytes escritos, `SiteCount` y las consultas por celda. Cubre quitar en medio, cargas cortadas y un `CloseDay` que lanza por desbordamiento a mitad del barrido: misma excepción y mismo estado después.
- **Orden de recorrido**: el diccionario solo se consulta. El barrido conserva el orden de la lista, como antes, y lo escrito sale ordenado por celda, que es única. `comprobar-recorridos.ps1`: 0.
- **Guardado**: mismos campos, orden, `SystemId` y `StateVersion`. Los tests de bytes de la rama pasan también contra las clases de `main`. `ReplaceAll` sustituiría una celda repetida donde antes `Add` lanzaba, pero no puede ocurrir: `ReadSites` exige celdas estrictamente crecientes antes de llamar.
- **Memoria**: `CloseDay` y `AddTraversal` siguen sin asignar: 0 bytes en 20 cierres con 999 celdas.
- **Hash**: SimCli Release, `--seed 1 --days 1`, con río: 12:00 `535b9d6f9013378b` y 24:00 `4196cf8193ad2ac0`, los de referencia. **No prueba este cambio**: nadie construye `WearLayer` ni `MudState` fuera de los tests (falta montaje 019c-1a). La prueba son los bytes y la sonda.
- **Tests**: pasados por mí, las rápidas de `Roads` en Debug y las lentas de `Roads` en Release, sin fallos. La batería rápida entera no la he repetido: la ficha anota 12.881 y 4.292 en verde.
- **TDD**: el commit de test va antes, con aserciones que fallan sobre firmas vacías.
- **Filtro sin modelo**: premisas, ficha, manifiesto, documentos y tests aflojados sin avisos; ningún `using` sin uso en los archivos de la rama. Deuda: ninguna EXACTA; las 10 de CARPETA no cumplen su disparador con este cambio.

## CA-H047-3, sin marcar en la ficha
Pide comparar el hash de un guardado con barro y desgaste; la sesión compara los bytes de cada sección y lo dice. No es un defecto: hoy ninguna partida puede guardar esas secciones, y comparar sus bytes es más estricto que un hash. Se puede marcar al cerrar si la principal acepta esa equivalencia. El guardado de una partida completa lo exige ya CA-MON019c1a-1 (`production/stories/montaje/historia-019c-1a-uso-y-barro-en-la-raiz.md`).

## Notas, sin acción
- `AddTraversal` y `Restore` buscan la celda dos veces (`TryGet` y `Set`) donde antes buscaban una. No lo he medido; hoy no lo llama nadie en una partida. Si al montar los colonos pesa, se arregla dentro de `CellSites`.
- La tabla de `production/epics/calidad-de-codigo.md:87` sigue en `Lista`: la actualiza la principal al integrar.
