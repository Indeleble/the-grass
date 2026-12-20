# Validación visual automática de caminos (historia 064)

El juego, lanzado con `--road-scenarios`, juega los escenarios de `escenarios.jsonc` uno tras otro con eventos de entrada reales, con la cámara fija y el reloj en pausa (06:00), y por cada escenario guarda la captura (`<id>.png`; si tiene `second_camera`, también `<id>.<cámara>.png`) y el estado del plano (`<id>.json`). Después compara y sale:

| Código | Significado |
|---|---|
| 0 | Todos los escenarios se jugaron y coinciden con su referencia (o se aprobaron con `--road-scenarios-approve`). |
| 1 | Alguno difiere (imagen fuera de tolerancia o números distintos de `esperado/`), agotó `max_wait_frames` (TIMEOUT) o no tiene referencia (NO REFERENCE). |
| 2 | No se puede ejecutar: `escenarios.jsonc` no es válido, la semilla no es la pedida, el escenario pedido no existe, un escenario lanzó una excepción (se sigue con los demás) o alguno quedó sin jugar. |

El juego sale siempre, también si falla al escribir el resumen (entonces con 2).
Solo existe en compilaciones de editor y Debug (`#if TOOLS`): el juego exportado no lo lleva.

## Argumentos
- `--road-scenarios`: activa el modo. `--seed <semilla>`: la de `escenarios.jsonc`.
- `--road-scenario=<id>`: juega solo ese escenario (`tools/captura-caminos.ps1 -Escenario <id>`).
- `--road-scenarios-out <carpeta>`: dónde dejar la salida (por defecto `production/informes/capturas/auto/<fecha>/`).
- `--road-scenarios-approve`: una captura sin referencia pasa a ser su referencia (`referencias/`). No sustituye una referencia que ya existe: para renovarla, se borra antes. Solo con el visto bueno del usuario.

## Archivos
- `escenarios.jsonc`: semilla, tolerancia de imagen (`channel_threshold`, `max_differing_percent`), fotogramas de espera (`settle_frames`, `max_wait_frames`), cámaras con nombre y escenarios (`second_camera` opcional). Lo valida `RoadScenarioSet` (todos los errores a la vez); `VisualScenarioFilesTests` lo lee en la batería rápida. La familia `complex_*` dibuja trazos largos (9 a 14 puntos) y cruces, cenital y con la cámara inicial del juego (`game`).
- `esperado/<id>.json`: aserciones numéricas sin imagen; solo se compara lo que nombra el archivo: `pieces`, `parts` (clases en orden), `reasons` (conjunto de claves `tools.reason.*`), `cut_failed`. Solo lo cierto: mientras la vista previa no conteste en pausa (historia 018 de publicacion-a-la-vista), clases y motivos no se afirman.
- `referencias/<id>.png` y `referencias/<id>.<cámara>.png`: capturas aprobadas. **Solo se fijan con el visto bueno del usuario** (CA-H064-6). Sin referencia, el escenario sale NO REFERENCE, no OK.

## Salida
En la carpeta de salida: `resumen.md`, las capturas, los JSON y, junto a cada captura que difiere, su referencia (`<id>.reference.png`). El resumen cabe en 15 líneas mientras pocos difieran: una cabecera (`OK`, `FAILED` o `CANNOT RUN`), una línea propia por escenario con error o que difiere (con su detalle) y una línea por grupo para los demás:
```
# Road scenarios: FAILED (day 1 06:00, paused)
- bend_060: differs, 4.826 % of pixels differ; pieces: expected 1, got 2
- TIMEOUT, the preview or the cut still working (21): bend_030, …
- NO REFERENCE (2): too_short, discard
- OK (1): undo (0 % of pixels differ)
- NOT PLAYED (1): …
```

## Lanzarlo
`tools/captura-caminos.ps1` compila si hace falta, lo lanza, resume y aprueba (`-Aprobar <id>`, `-AprobarTodo`). A mano:
```
Godot_v4.7.2-stable_mono_win64_console.exe --path src/Game --resolution 1280x720 -- --road-scenarios --seed development
```
La resolución debe ser siempre la misma: las referencias son de un tamaño fijo y una imagen de otro ancho o alto difiere entera. Con los 23 escenarios tarda unos 100 s (cada escenario con trazo espera hoy los 600 fotogramas del tope).
