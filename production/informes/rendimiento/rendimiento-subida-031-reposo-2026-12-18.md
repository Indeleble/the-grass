# Rendimiento: subida con miles de trozos sucios en reposo (historia 031), 2026-12-18

Remedida en reposo del CA-H031-4. Rama `sesion/r290-medidas-en-reposo`. Informes previos: `rendimiento-valle-019c-2026-12-18.md` y `rendimiento-subida-031-2026-12-18.md` (este con carga).

## Equipo y compilación
- Intel Core i7-13700HX, 32 GB, NVIDIA GeForce RTX 4070 Laptop (Vulkan 1.4, Forward+), Windows 11 Home.
- Godot 4.7.2 stable mono, binario `..._console.exe` del editor, `--path` al propio worktree, `--resolution 1920x1080 --windowed -- --valley-probe`.
- Ensamblados optimizados: `dotnet build src/Game/TheGrass.Game.csproj -c Debug -p:Optimize=true --no-incremental` (equivalente a Release; no es una exportación).
- Semilla `development`, partida creada y en pausa, sin vsync, región 0 con sus 4096 trozos sucios a la vez. Única sesión compilando; sin `dotnet` ni otro Godot abiertos durante las pasadas.

## Tres pasadas: `UploadFrame` (128 fotogramas)
| Pasada | Primer fotograma (ms) | p50 (ms) | p99 (ms) | máx (ms) |
|---|---|---|---|---|
| 1 | 5,595 | 1,138 | 3,915 | 5,595 |
| 2 | 4,222 | 1,203 | 3,674 | 4,222 |
| 3 | 5,776 | 1,301 | 4,601 | 5,776 |
| Mediana | 5,595 | 1,203 | 3,915 | 5,595 |

Fotograma entero (sonda, 600 fotogramas): p50 1,70 / 1,68 / 1,72 ms; p99 3,62 / 3,19 / 7,42 ms; 587 / 594 / 583 Hz; **292,0 B por fotograma** en el hilo principal (la 019c midió 183–240 B; sin subidas durante esa parte, no se ha investigado la diferencia).
La sonda no imprime los B por fotograma de `UploadFrame` por separado; el test unitario de la 031 ya comprueba 0 B con la región llena.

## Comparación con los topes
- **p50 ≤ 2 ms: cumple** (1,14–1,30 ms; con carga fue 0,70–0,80 ms: en reposo sale más alto, así que la carga no explicaba nada).
- **p99 ≤ 2 ms: no cumple** (3,67–4,60 ms).
- **Primer fotograma: 4,2–5,8 ms**, sobre 2 ms. El p99 de 128 fotogramas es el primero.
- Fotograma entero: 60 Hz y 25 ms de p99 cumplen con mucho margen.
- Nota: las cifras en reposo son algo peores que las de la medida con carga (3,8–4,0 ms primer fotograma). Variación entre pasadas del 30 %; con tres pasadas no se puede atribuir a la carga ni al reposo.

## Veredicto
**CA-H031-4 no cumplido; se deja abierto.** El límite no se toca y no se cambia código. Mejora frente a la 019c (primer fotograma ~100 ms → ~5 ms, p50 8,7 → 1,2 ms), pero el p99 sigue por encima de 2 ms por el primer fotograma.

## Propuestas (decide el usuario)
1. **Repartir el recorrido de los sucios entre fotogramas**: conservar el orden parcial entre fotogramas (o un contador de sucios por región) para que el primer fotograma no recorra los 4096 de golpe. Cambia `UploadScheduler`; historia pequeña con test de orden idéntico. Objetivo: primer fotograma ≈ p50 (~1,2 ms) y p99 ≤ 2 ms.
2. **Aceptar un primer fotograma de ~4–6 ms como único pico**: una obra de 4096 trozos sucios a la vez ocurre una vez, no es un p99 sostenido; reformular el criterio como «p50 ≤ 2 ms y, tras el primer fotograma, p99 ≤ 2 ms» (habría que medirlo, no se ha hecho).

Recomendada: la 1, porque el coste es el recorrido lineal y es lo que revisión de código ya señaló (tres recorridos por región en `NextBatch`); ahorra repetirlo luego con edificios y agua. `[PREGUNTA: aplicada la recomendada: criterio abierto, sin tocar límite ni código]`.

## Hash de la partida montada (parte 1 de la tarea)
`SimCli` Release, `--seed 1 --days 1`, dos ejecuciones seguidas con el árbol en `b75dbbdf`:
| Ejecución | día 1 12:00 | día 1 24:00 |
|---|---|---|
| 1 | `b8dd4e089ab7259d` | `85298827815ebb70` |
| 2 | `b8dd4e089ab7259d` | `85298827815ebb70` |

Iguales entre sí y a lo esperado: el hash **no ha cambiado** tras herramientas 026 y 025, montaje 019b y 035, y render 031 y 023a. Sin rechazos, sin violaciones de conservación. (La segunda ejecución tardó 430 s frente a 203 s; no medida en reposo, no se usa.)
