# Revisión previa: r1354-calidad-015 (calidad-de-codigo 015 y 016)

> Revisión independiente: `r1356-revision-015`, `main...14c59b606` · 2027-01-01

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
Commit revisado: 14c59b606d864eb0821e09142263d1a6861c20fd

Son movimientos sin cambio de comportamiento en el funcionamiento normal. No se ha abierto el juego: las capturas y la prueba de volver a entrar siguen pendientes (al final).

## Filtro
- `comprobar-antes-de-revisar` en la punta: sin avisos (0 `using` sin uso en archivos de la rama, premisas y tests aflojados limpios). `comprobar-deuda` y `comprobar-historia`: sin avisos.
- `dotnet build TheGrass.sln`: 0 avisos. `dotnet format` de las tres carpetas `Valley` tocadas: limpio.
- `Presentation.Tests`, rápidas: 4226 en verde. `Simulation.Tests`, solo `Architecture`: 512 en verde. El resto de `Simulation` no se repite y no hay hash con río: la rama no toca `src/Simulation`, `src/ModApi`, `src/Content` ni `data/`.
- Fallos iniciales repetidos: en `19ed014b6` falla 1 de 2 y en `20ac6252f` fallan 2 de 3, por aserción, como dicen las fichas. Ningún test existente cambia.
- La rama se fusiona con `main` sin conflictos (`git merge-tree`).

## Inicialización
- **Nodos.** `ValleyStructures` entra en el árbol en el hueco que tenían muros y pasarelas, tras `TerrainToolNode` y antes de la barra. Es un `Node3D` sin transformación, así que nada se desplaza. Nadie busca esos nodos por ruta.
- **Montaje.** El techo de agua se crea en el mismo punto de `Start`, antes de `ValleyConsumers` y de la cámara. `ValleyStructures.Mount` va justo tras `tools.Mount`, como antes.
- **`Water`** se busca en `Start` y no en `_Ready`. Está en `Valley.tscn` y no se usaba antes. Los parámetros del agua se leen al montar y no al conectar; son los mismos.
- **Fotograma.** Publicaciones, borde del mapa, agua, muros, pasarelas y herramientas: mismo orden. La lámina se conecta en el primer fotograma con el suelo montado, y la textura se pide en todos.

## Suscripciones y liberación
- **Alta.** Una sola, en `ValleyStructures.cs:53`, y en el mismo lugar de la lista de `ChunkApplied`. Dentro se conserva el orden: muros, pasarelas y plano. `ReliefListener` compara con `ReliefLayer`, que es el identificador de `relief.Id` (`ValleyTerrainFeed.cs:112`).
- **Baja.** `ValleyStructures._ExitTree` quita el mismo método. Godot avisa a los hijos antes que al padre, así que la baja ocurre antes de que `ValleyView` suelte `_uploader` y el hilo de la vista previa. Entre medias no se publica nada.
- **Salir sin partida creada.** `_sources` es nulo y no se toca nada.
- **Volver a entrar.** Cada `Start` crea su propia réplica (`NewMirror`), así que una escena nueva no hereda suscripciones. No se ha añadido ninguna a objetos que vivan más que la escena (`SessionHost`, partida).
- **Textura del agua.** La sigue soltando `WaterSurfaceView._ExitTree`, sin cambios; `ValleyWater` no tiene nada que liberar.

## `src/Game` fino
- Las dos clases nuevas solo componen (95 y 38 líneas). Las dos decisiones que salieron, «solo el relieve vuelve a asentar» y «una vez, con el suelo montado», están en `Presentation` con test.
- `Start` baja de 136 a 119 líneas con la 015 y a 113 con la 016. `ValleyView` queda en 343; la 018 lo lleva por debajo de 300.
- Tres archivos de producción por historia, uno más de lo previsto, justificado en las fichas. Los refactors van en commits aparte.

## Mirado y descartado
- `Mount` guarda `_sources` al principio (`ValleyStructures.cs:38`). Si una línea posterior lanzara una excepción, `Frame` fallaría en cada fotograma, cuando antes se saltaba las pasarelas. Se descarta: exige que falle el montaje con contenido ya validado al arrancar, y entonces el valle queda a medias también en `main`.

## Pendiente, no es hallazgo
- **Capturas** de CA-H015-4 y CA-H016-4, antes y después, con la lista de las fichas.
- **CA-H015-2, volver a entrar.** El juego no tiene hoy forma de salir de la partida y volver: `Valley.tscn` es la escena principal y nada en `src/Game` cambia de escena. Hay que recargar la escena con el MCP (`reload_current_scene`), hacer una obra bajo un muro y mirar la salida; y después cerrar el juego. Cubre la escena, no `SessionHost`, que es global y no se recarga.

## Para la principal
- Tabla de la épica: 015 y 016 a `Implementada`, con 3 archivos cada una; la 017 deja de estar bloqueada al integrar.
- `hallazgos-abiertos.md`, Q-H3: 015 y 016 hechas; quedan 017 y 018.
