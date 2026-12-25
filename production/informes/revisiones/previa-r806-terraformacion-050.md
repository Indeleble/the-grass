# Revisión previa: r806-terraformacion-050 (`main...sesion/r806-terraformacion-050`, `1d90e05a`)

> **Fecha**: 2026-12-25 · **Sesión**: r807 (solo lectura, sin `dotnet` ni subagentes) · **Pasada**: 3.ª (1.ª sobre `6649d712`, 2.ª sobre `8f4617ff`)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

El muro oblicuo se mide y se trabaja por la línea dibujada, como decidió el usuario. Los seis hallazgos de las dos pasadas anteriores están corregidos.

## Repaso de `8f4617ff..1d90e05a`
- **Códigos**: extracción pasa a 201–203; encargo 1–12 y demolición 101–104 siguen. No quedan choques entre los motivos que se leen juntos. Nada compara estos códigos por número.
- **Guardado y hash**: solo se guarda el resultado de las órdenes del jugador (`CommandQueue`, `OrderLog`) y los contadores de rechazo van por id de texto. La extracción la emite el sistema: renumerarla no cambia guardados ni estado.
- **Textos**: el comentario está al día; los tests recorren por reflexión los motivos del encargo y fijan el texto general de `malformed_order`.
- **Fichas**: 050 y 050c citan `FaultOfWall`; la 050d recoge los 2 archivos de producción, con fallo inicial de aserción y test antes que arreglo.

## Comprobado en las pasadas anteriores (código sin cambios desde entonces)
- **Octantes y sentidos**: el largo no depende de la orientación; tests en 16 direcciones y con las caras opuestas. Dibujar al revés invierte el reparto: 1 mm como mucho por celda.
- **Determinismo**: solo enteros, producto en 64 bits, sin orden de diccionario.
- **Guardado del comando**: códec simétrico, también en lotes; las versiones 1 a 6 se leen sin largo.
- **Forma del encargo**: consulta, envío y lotes comparten `ConfirmWorkOrder.FaultOf`; los caminos no ganan rechazos.

## Filtro
- `comprobar-historia -Rama`: 3 historias, sin problemas. `git merge-tree` con `main` (`86ca60fc`): sin conflictos. No he ejecutado tests; los verdes son los que declara la 050d.

## Apuntado, con destino
- **TD-482** (EXACTA, `Walls.cs`): demolición y piedra comprometida aún miden por orientación; lo recoge la 050b, `Lista`.
- **TD-418** (EXACTA, `ChannelResolve.cs`): medidas con SimCli, ajenas a este cambio.

## Para la principal
- Tabla de la épica: la 050 sigue `Lista` y falta la fila de la 050d.
- La especificación (aprobada, línea 612) se propaga con la 050b.
- La 050 deja una `[PREGUNTA]` al usuario sobre los motivos `wall_too_low` y `malformed_order`.
