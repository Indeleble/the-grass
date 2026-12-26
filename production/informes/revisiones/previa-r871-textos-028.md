# Revisión previa: sesion/r871-textos-028 (historias textos-traducibles 028, 028b y 028c)

Fecha: 2026-12-26 · Revisor: r872-previa-r871 (solo lectura) · Primera pasada: `3b608a1b..beef25ba`. Segunda: `beef25ba..ef6073e7` (8 commits).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

## Filtro sin modelo (segunda pasada)
- `comprobar-premisas.ps1` (en el worktree del revisor): sin hallazgos. `comprobar-deuda.ps1 -Rama`: solo deudas CARPETA, ninguna EXACTA. `comprobar-historia.ps1` sobre las fichas 028b y 028c: sin problemas.
- No se ha compilado ni pasado tests (encargo). Lo verde es lo que anotan las fichas: rápidas Presentation 2534 y Simulation 10152, `Content` 2180 y lentas de `Session` y `SimCli`.

## Primera pasada: cerrados
- **H1** (menor, bajas del idioma): cerrado. `LanguageSubscription` con dos tests; las tres herramientas la sueltan en `_ExitTree` (`RoadToolNode` en `Unsubscribe`). Test antes del arreglo.
- **H2** (medio, rótulos del plano ilegibles): cerrado en código. `FixedSize` y `label_pixel_size_ratio` 0,0005, como el aviso de la zanja; test de datos antes. CA-H028c-3 y 4 esperan la captura del usuario (apuntado, no es hallazgo).
- **H3** (menor, errata): cerrado.

## Cambio de `data/`
`label_pixel_size_m` desaparece de `plan_view` y `magnet_view` sin migración ni subida de `schema_version`. No es hallazgo: es dato de presentación sin archivos publicados, con el mismo precedente (107, caminos 026 y 027, decisión del usuario en ciclo-de-vida 027), y la ficha 028c lo anota. No quedan usos del nombre antiguo en `src/`, `data/`, `tests/`, `tools/` ni `docs/`.

## Hallazgo abierto

### H4 (medio, lo introduce la rama) — De cerca, el texto del imán pisa su icono
`src/Game/Tools/MagnetMarker.cs:45-46` y `:59-62`: el rótulo pasa a tamaño fijo en pantalla, y con él su separación (`Offset` = `label_offset_px` 60), pero el icono sigue en metros (`Line`, `icon_side_m` 1,6).
Cuenta: el texto empieza ahora a 60 × 0,0005 = 0,03 × profundidad metros del punto; el icono llega a 0,8 m. Se solapan siempre que la cámara esté a menos de unos 27 m. Antes el texto empezaba a 1,2 m a cualquier distancia (0,4 m libres).
Escenario: el jugador traza un camino con la cámara a 10 m (el mínimo es 5) y el imán anuncia una unión: el texto arranca a 0,3 m del centro, encima de la mitad derecha del icono (en «prolongar», encima de la punta de la flecha). El icono es lo que distingue el tipo de unión sin depender del color (regla 11).
No depende de la captura: sale de las unidades. El comentario nuevo de `:45` solo habla de la separación, no del icono.
Arreglo propuesto, con los mismos archivos de la 028c y test de datos primero: el icono también a tamaño de pantalla (`FixedSize` en `_iconMaterial` y `icon_side_m` sustituido por una proporción cuya mitad quede por debajo de 0,03, por ejemplo lado 0,04), con su esquema y `MagnetViewParameters`. El anillo sigue en metros (es el radio real). Añadir a la captura pendiente: imán de cerca (5-10 m) y de lejos.
Alternativa: dejar el imán como estaba (metros); se pierde la lectura de lejos.

## Apuntado, no es hallazgo
- CA-H028-3 (cambio en caliente a `en`) y CA-H028c-3 y 4 (rótulos de cerca y de lejos, sin solaparse): capturas pendientes del usuario; las historias siguen `Implementada`.
- La tabla e índice de la épica (028b y 028c) son de la principal al integrar.
