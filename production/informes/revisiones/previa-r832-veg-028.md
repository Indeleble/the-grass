# Revisión previa: r832-veg-028 (`main...sesion/r832-veg-028`, `41354c9a`)

> **Fecha**: 2026-12-26 · **Sesión**: r833 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 2.ª, repaso de los arreglos (`2c3666ff..41354c9a`)
> **Historia**: vegetación 028, la hierba sigue al agua cada día

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

Los siete hallazgos de la 1.ª pasada están arreglados. Queda uno nuevo, H8: borrar una línea que no cambia el comportamiento. No he encontrado ningún resultado erróneo en la simulación.

## Abierto

**H8 (menor). Sobra un `using`.** `src/Simulation/Vegetation/HerbaceousDayStep.cs:3`: `using System.Linq;` no se usa; los `Max` y `Min` del archivo son de `Math`.
- El analizador no lo avisa: IDE0005 no está activado en `.editorconfig` ni en `Directory.Build.props`. Ya sobraba en la 1.ª pasada y se me escapó.
- Consecuencia: ninguna al ejecutar; es deuda solucionable, y la norma del 2026-12-24 no la deja pasar.
- Arreglo: borrar la línea y compilar. Para el repaso basta con mirar ese commit.

## Filtro sin modelo (sobre `41354c9a`)
- `comprobar-premisas.ps1` en `Vegetation` y `Roads`: sin hallazgos. `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas. `validar-docs.ps1`: 0 errores.
- `comprobar-deuda.ps1 -Rama`: ninguna EXACTA; las 12 de CARPETA son de `Roads`, donde la rama solo añade una lectura.
- Árbol limpio, `git diff --check` limpio, 5 archivos de producción, sin conflictos con `main` (`42ab3704`).
- Tests: **no los he ejecutado**. Según la ficha: rápidas 2492 y 9831 con 1 omitido, 0 fallan; 16 lentas de `Vegetation` pasan.

## Arreglos comprobados leyendo el código
| Hallazgo | Estado | Qué hay ahora |
|---|---|---|
| H1 (medio), un solo trozo en el test | Arreglado | `Run_WithEveryOwnerOnTheMap_…` usa 4 × 3 trozos, sustratos mezclados y cada dueño en un trozo distinto, y compara el valor exacto (787 y 98, recalculados a mano). La ficha dice que falla con un error puesto a propósito |
| H2 (medio), sobrante sin orden de celda | Arreglado | Se recorre por filas de celdas dentro de cada fila de trozos y se entrega por rondas de 16. `…GivesItToTheSoilByCell` exige celdas crecientes con 40 filas de trozos (3 rondas) y 1 y 4 hilos |
| H3 (medio), memoria sin medir | Arreglado | `WholeMap_FitsItsMemory`: 6,0 MB en el peor caso, que coincide con mi cuenta. La 029 tiene su criterio, con tope de 20 MB |
| H4 (menor), seca llena | Arreglado | Sin copia y con búferes reutilizados: hasta 4,2 MB, y 2 KB nuevos al día en vez de 134 MB. El banco mide un cuarto del mapa (10 ms) y el mapa entero (16 ms, solo anotado) |
| H5 (menor), entradas sin comprobar | Arreglado | Días transcurridos, fertilidades y forma de la capa, cada uno con su test. La comprobación de los días va antes de mover nada |
| H6 (menor), contrato de hilos | Arreglado | Escrito en `FreeCellSources.Buildings` y en el parámetro `moisture` |
| H7 (menor), datos de la ficha | Arreglado | Nombre del test y 0,72 MB corregidos |

## Lo que se pidió mirar en especial
- **Determinismo con hilos:** el reparto en rondas sale del mapa, no de los hilos. Cada partición escribe solo sus celdas, su búfer y su contador, y las rondas no se solapan. El puerto se llama siempre desde el hilo que ejecuta el paso.
- **Puerto de materia orgánica:** enteros, sin pérdida; el búfer sobrante de un día anterior no se entrega, porque se corta por el contador del día. `OrganicMatterTally` suma en `long`.
- **Memoria derivada:** no hay capa densa nueva aparte de 1 bit por celda. Si cuenta contra los 128 MB de D9 es la pregunta 11 del ADR-0008, del usuario.
- **Bucle por celda:** sigue sin fórmulas ni reservas, salvo el crecimiento del búfer la primera vez.

## Lo que queda apuntado (no se puede cerrar en la rama)
| Qué | Por qué | Destino |
|---|---|---|
| CA-18 al 6,5 %, puerto en unidades enteras, topes de 15 ms (también con un cuarto del mapa) y de 20 MB en la 029 | `[PREGUNTA: aplicada la recomendada]`: decide el usuario | Cierre de la 028 y de la 029 |
| Si la memoria derivada cuenta contra D9 | Decide el usuario | ADR-0008, pregunta 11, y la medida de la 029 |
| `OrganicMatterTally` ni se guarda ni entra en el hash | Sin sistema de suelo nadie lo lee | 029, al montarlo |
| Sombra del tablero y cultivos en curso | Faltan esos sistemas | Caminos 010d-1 y cultivos |

Aviso para la batería de integración: el banco de la 028 mide tiempo real y, con otra sesión compilando, dio 23 ms (tope 15) en una de las dos últimas rondas. Hay que pasarlo con la máquina libre antes de tomar un fallo por regresión.
