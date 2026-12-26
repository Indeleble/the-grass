# Revisión previa: r832-veg-028 (`main...sesion/r832-veg-028`, `3f1e9d10`)

> **Fecha**: 2026-12-26 · **Sesión**: r833 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 3.ª, repaso del arreglo de H8 (`41354c9a..3f1e9d10`)
> **Historia**: vegetación 028, la hierba sigue al agua cada día

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

H8 está arreglado y los siete hallazgos de la 1.ª pasada siguen cerrados. No he encontrado ningún resultado erróneo en la simulación.

## Repaso de H8 (menor, el `using` que sobraba)
- `3f1e9d10` solo borra `using System.Linq;` de `HerbaceousDayStep.cs`. No cambia nada más en la rama desde `41354c9a`.
- Leído el archivo entero: no hay ninguna llamada de LINQ (los `Max` y `Min` son de `Math` y `Resize` de `Array`), así que quitarlo no puede romper la compilación. **No he compilado**: lo confirma la batería de integración.

## Filtro sin modelo
- Sobre `3f1e9d10`: `comprobar-premisas.ps1`, sin hallazgos. Árbol de la rama limpio.
- De la 2.ª pasada, sobre `41354c9a` (el código no ha cambiado salvo esa línea): `comprobar-historia.ps1 -Rama` sin problemas; `validar-docs.ps1` 0 errores; `comprobar-deuda.ps1 -Rama` ninguna EXACTA (las 12 de CARPETA son de `Roads`, donde la rama solo añade una lectura); 5 archivos de producción; sin conflictos con `main` (`42ab3704`, que no ha avanzado).
- Tests: **no los he ejecutado**. Según la ficha: rápidas 2492 y 9831 con 1 omitido, 0 fallan; 16 lentas de `Vegetation` pasan.

## Hallazgos anteriores (comprobados leyendo el código en la 2.ª pasada)
| Hallazgo | Qué hay ahora |
|---|---|
| H1 (medio), un solo trozo en el test | Test de 4 × 3 trozos con cada dueño en un trozo distinto y valor exacto (787 y 98) |
| H2 (medio), sobrante sin orden de celda | Por filas de celdas y en rondas de 16; test con 40 filas de trozos, 1 y 4 hilos |
| H3 (medio), memoria sin medir | `WholeMap_FitsItsMemory`: 6,0 MB en el peor caso; la 029 tiene su criterio, con tope de 20 MB |
| H4 (menor), seca llena | Búferes reutilizados: hasta 4,2 MB y 2 KB nuevos al día |
| H5 (menor), entradas sin comprobar | Días, fertilidades y forma de la capa, cada uno con su test |
| H6 (menor), contrato de hilos | Escrito en `FreeCellSources.Buildings` y en el parámetro `moisture` |
| H7 (menor), datos de la ficha | Nombre del test y 0,72 MB corregidos |

## Lo que se pidió mirar en especial
- **Determinismo con hilos:** las rondas salen del mapa, no de los hilos. Cada partición escribe solo sus celdas, su búfer y su contador. El puerto se llama siempre desde el hilo que ejecuta el paso.
- **Puerto de materia orgánica:** enteros, sin pérdida; lo sobrante de un día anterior no se entrega, porque se corta por el contador del día. `OrganicMatterTally` suma en `long`.
- **Memoria derivada:** la única capa densa nueva es de 1 bit por celda. Si cuenta contra los 128 MB de D9 es la pregunta 11 del ADR-0008, del usuario.
- **Bucle por celda:** sin fórmulas ni reservas, salvo el crecimiento del búfer la primera vez.

## Lo que queda apuntado (no se puede cerrar en la rama)
| Qué | Por qué | Destino |
|---|---|---|
| CA-18 al 6,5 %, puerto en unidades enteras, topes de 15 ms (también con un cuarto del mapa) y de 20 MB en la 029 | `[PREGUNTA: aplicada la recomendada]`: decide el usuario | Cierre de la 028 y de la 029 |
| Si la memoria derivada cuenta contra D9 | Decide el usuario | ADR-0008, pregunta 11, y la medida de la 029 |
| `OrganicMatterTally` ni se guarda ni entra en el hash | Sin sistema de suelo nadie lo lee | 029, al montarlo |
| Sombra del tablero y cultivos en curso | Faltan esos sistemas | Caminos 010d-1 y cultivos |

Aviso para la batería de integración: el banco de la 028 mide tiempo real y, con otra sesión compilando, dio 23 ms (tope 15) en una ronda. Hay que pasarlo con la máquina libre antes de tomar un fallo por regresión.
