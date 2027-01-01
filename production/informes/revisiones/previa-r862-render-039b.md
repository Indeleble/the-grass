# Revisión previa: r862-render-039b (`main...sesion/r862-render-039b`, `b758533f`)

> **Fecha**: 2026-12-26 · **Sesión**: r866 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 3.ª y última, lo cambiado desde `bebb2142`
> **Historias**: render 039b (línea de visión en el borde) y 043 (reservas por fotograma en reposo)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo
- `comprobar-premisas.ps1` sin hallazgos; `comprobar-historia.ps1 -Rama`, 2 historias sin problemas; `validar-docs.ps1`, 0 errores y 0 avisos; `comprobar-deuda.ps1`, solo TD-485 y TD-490 por carpeta, sin relación. Árbol de la rama limpio.
- Tests y build: **no los he ejecutado**. La ficha 039b registra las rápidas en verde tras H4 (2560 y 10077).

## Hallazgos cerrados
- **H1 (serio), H2 y H3 (menores):** cerrados en la segunda pasada.
- **H4 (medio), cerrado.** `MinAlongM = 0.01` como `from` en las dos llamadas a `NextLine`: ninguna muestra cae a menos de 1 cm del pivote (la primera de media celda está a 1 m). Test con el escenario del informe, en commit anterior al arreglo; fallo inicial con aserción (72,04°).
  - La cota superior del test pasó de la tolerancia estrecha a pendiente + 1° (`ff5f3ffb`, antes del arreglo): es correcto, la cámara queda además sobre el suelo, y sigue lejos de los 72° del defecto.

## Refactor `bb162018`, visto y correcto
- `ClearsOver` descarta una muestra solo cuando no puede subir la inclinación: con `|lagM| < distancia`, la pendiente que corta a una inclinación dada crece con la inclinación, así que quedar bajo la línea equivale a pedir como mucho esa inclinación. Fuera de esa condición se calcula como antes.
- La línea se rehace cada vez que sube la inclinación y el bucle acaba en el mismo sitio. `PitchOverRad` es la fórmula de antes. Sin reservas de memoria (estructura de solo lectura).

## Queda apuntado (no se puede cerrar ahora)
- **Coste por fotograma del recorrido:** pide la máquina en reposo. La ficha 039b lo tiene como «Pendiente de medir en reposo», con receta, peor caso (unas 9640 muestras, antes 5650; el doble tras una loma) y referencia propuesta de 0,5 ms.

## Para la principal
- Anotar esa medida en la próxima tanda de medidas en reposo.
- Cerrar el menor 4 de r363 en `hallazgos-abiertos.md`.
- Sigue en pie lo del hook `tests-al-terminar` de la primera pasada: no debería lanzar tests si ya hay un `dotnet test` en el worktree.
