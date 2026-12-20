# Validación visual automática de caminos (historia 064)

El juego, lanzado con `--road-scenarios`, juega los escenarios de `escenarios.jsonc` uno tras otro con eventos de entrada reales, con la cámara fija y el reloj en pausa (06:00), y por cada escenario guarda la captura (`<id>.png`) y el estado del plano (`<id>.json`). Después compara y sale:

| Código | Significado |
|---|---|
| 0 | Todo coincide (o el escenario aún no tiene referencia). |
| 1 | Algún escenario difiere: imagen fuera de tolerancia o números distintos de `esperado/`. |
| 2 | No se puede ejecutar: `escenarios.jsonc` no es válido o la semilla no es la pedida. |

Solo existe en compilaciones de editor y Debug (`#if TOOLS`): el juego exportado no lo lleva.

## Archivos
- `escenarios.jsonc`: semilla, tolerancia de imagen (`channel_threshold`, `max_differing_percent`), fotogramas de espera, cámaras con nombre y escenarios. Lo valida `RoadScenarioSet` (todos los errores a la vez); `VisualScenarioFilesTests` lo lee en la batería rápida.
- `esperado/<id>.json`: aserciones numéricas sin imagen; solo se compara lo que nombra el archivo: `pieces`, `parts` (clases en orden), `reasons` (conjunto de claves `tools.reason.*`), `cut_failed`.
- `referencias/<id>.png`: capturas aprobadas. **Solo se fijan con el visto bueno del usuario** (CA-H064-6). Un escenario sin referencia no falla: su captura espera la revisión.

## Salida
`production/informes/capturas/auto/<fecha>/` (o la carpeta de `--road-scenarios-out`): `resumen.md` (una línea por escenario: OK o difiere, % de píxeles distintos y los números que no cuadran), las capturas, los JSON y, junto a cada captura que difiere, su referencia (`<id>.reference.png`).

## Lanzarlo a mano
```
Godot_v4.7.2-stable_mono_win64.exe --path src/Game --resolution 1280x720 -- --road-scenarios --seed development
```
La resolución debe ser siempre la misma: las referencias son de un tamaño fijo y una imagen de otro tamaño difiere entera.
`tools/captura-caminos.ps1` (pendiente, lo escribe la sesión principal) compila si hace falta, lo lanza, resume el resultado y promueve una captura a referencia con `-Aprobar <escenario>`.
