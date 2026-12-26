# Revisión previa: r862-render-039b (`main...sesion/r862-render-039b`, `bebb2142`)

> **Fecha**: 2026-12-26 · **Sesión**: r866 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 2.ª, lo cambiado desde `452ab991`
> **Historias**: render 039b (línea de visión en el borde) y 043 (reservas por fotograma en reposo)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1 (H4)

## Filtro sin modelo
- `comprobar-premisas.ps1` sin hallazgos; `comprobar-historia.ps1 -Rama`, 2 historias sin problemas; `validar-docs.ps1`, 0 errores y 0 avisos; `comprobar-deuda.ps1`, solo TD-485 y TD-490 por carpeta, sin relación. Árbol de la rama limpio.
- Tests y build: **no los he ejecutado**. La ficha 039b registra las rápidas en verde tras los arreglos (2559 y 10077).

## Primera pasada: cerrados
- **H1 (serio), cerrado.** `DistanceToStillGroundM` toma el mayor de los dos cruces, ignora el eje casi paralelo y `ClipToSide` vuelve a ser privado. Tests con el escenario de la tabla y con pivotes junto a los cuatro bordes. Ficha y comentario corregidos, sin `[PREGUNTA]`.
- **H2 (menor), cerrado.** `Samples` añade las líneas de centros de celda a las muestras de media celda. Avanza siempre (cada corriente con su paso) y no reserva memoria. Test con el resalte en 8 posiciones. Trae H4.
- **H3 (menor), cerrado.** El fotograma de 18 640 B queda localizado y explicado: la primera `ParseInputEvent` es de la sonda (ya no se cuenta) y lo demás es del motor o de la primera vez, nada en reposo.

## Hallazgo nuevo

### H4 · medio · abierto: una muestra pegada al pivote convierte el redondeo en pendiente
- **Dónde**: `src/Presentation/Camera/LineOfSight.cs`, constructor de `Samples` (`NextLine(..., 0, ...)`) y `ClearPitchDeg`. Lo introduce el arreglo de H2: antes la primera muestra estaba a 1 m.
- **Por qué**: con el pivote a micras de una línea de centros, la muestra cae a esa distancia. `LevelAt` pasa los puntos a `float` (paso de 0,12 mm a 2 km), así que la diferencia de alturas es la de un paso de `float` entero, no la de esas micras, y `Atan2` la divide por `along`.
- **Escenario**: celdas de 2 m, plano que baja 0,3 hacia +x, rumbo 30°, pivote en x = 2000,5 + 2⁻¹⁴ + 0,000002 y z = 2001 − 0,00001. La primera muestra está a 11,5 µm y pide **72,7°**; la pendiente real en esa dirección es de 8,5°. Cifras de una réplica en Python de `HeightAt` en `float`, no del juego.
- **Consecuencia**: la cámara salta a mirar casi desde arriba y vuelve suavizada (`_behindHill` y `_pitch.Restart` la retienen). Es raro: unas 3 de cada 100 000 posiciones al azar, del orden de una vez cada 9 min de desplazamiento continuo a 60 fps. Solo pasa fuera de los ejes.
- **Arreglo** (mismo archivo): no muestrear a menos de un mínimo técnico del pivote, p. ej. `MinAlongM = 0.01` pasado como `from` a las dos llamadas a `NextLine`, con su comentario. A 1 cm el error de `float` es de un pocos por ciento y no se pierde ninguna cresta.
- **Test antes**: el escenario de arriba, que la inclinación no pase de la pendiente real más una tolerancia.

## Coste del recorrido (no es hallazgo: medirlo pide la máquina en reposo)
- Recuento de muestras, sin medir tiempo. Con 4 km la distancia máxima es de unos 6,5 km y a 30° se recorren hasta 5,6 km.

| Vista a distancia máxima, 30° | `main` | Rama |
|---|---|---|
| Pivote en el centro, rumbo de eje | 5650 | 3070 |
| Pivote en el centro, en diagonal | 5650 | 4940 |
| Pivote en una esquina, cruzando el mapa | 5650 | 9640 |

- Con el pivote tras una loma hay dos recorridos por fotograma (`StayBehindHill`): hasta unas 19 000 muestras. A 100-200 ns por muestra (suposición: cada una mira 4 celdas y 9 trozos de agua) serían **2 a 4 ms**. A 200 m son unas 260 muestras, sin importancia.
- **Cómo medirlo**, en Release y en reposo: 1000 llamadas a `ClearPitchDeg` con `Stopwatch`, relieve de 2048² celdas y `WaterCeilingMirror` real, pivote en (0, 0), rumbo 315°, `MaxDistanceM` y 30°; repetirlo en `main` y con el pivote en el centro. En el juego, el mismo encuadre con el perfilador.
- No hay cifra aprobada para la cámara (ADR-0011 la deja por fijar). Referencia propuesta: ≤ 0,5 ms, lo mismo que la simulación en el hilo principal. Si se pasa: quitar las muestras de media celda y calcular el máximo del tramo entre dos líneas, que es una parábola.
- **Destino**: la principal debe anotarlo en la próxima tanda de medidas en reposo; en la ficha 039b solo consta como «no se ha medido».

## Visto y correcto
- La sonda suma a `_lastAllocated` solo lo reservado dentro de `ParseInputEvent`; el informe de fase sigue fuera del fotograma siguiente.
- `LineOfSight` toma el tamaño de `ground.Layout`; `NextLine` se comparte sin duplicar y da lo mismo que antes en `TerrainPicker`.
- Cambiar la equivalencia al recorrido fino es legítimo: exige no bajar del de 1 m.
- Los tests (`16ba01fa`, `2bd0cc0c`, `f2963844`) van antes que sus arreglos, y el refactor va aparte.

## Para la principal
- El menor 4 de r363 en `hallazgos-abiertos.md` se cierra al arreglar H4.
- Sigue en pie lo del hook `tests-al-terminar` de la primera pasada: no debería lanzar tests si ya hay un `dotnet test` en el worktree.
