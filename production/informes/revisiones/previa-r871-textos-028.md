# Revisión previa: sesion/r871-textos-028 (historias textos-traducibles 028, 028b y 028c)

Fecha: 2026-12-26 · Revisor: r872-previa-r871 (solo lectura) · Primera pasada: `3b608a1b..beef25ba`. Segunda: `beef25ba..ef6073e7`. Tercera: `ef6073e7..db856c3f` (3 commits).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo (tercera pasada)
- `comprobar-deuda.ps1 -Rama`: solo deudas CARPETA, ninguna EXACTA. `comprobar-historia.ps1 -Rama`: 3 historias, sin problemas.
- `comprobar-premisas.ps1` no se ha repetido: los 3 commits no tocan `src/Simulation`.
- No se ha compilado ni pasado tests (encargo). Lo verde es lo que anota la ficha 028c: rápidas Presentation 2534 y Simulation 10153, `Content` 2181.

## Cerrados
- **H1** (menor, bajas del idioma), **H2** (medio, rótulos del plano ilegibles) y **H3** (menor, errata): cerrados en la segunda pasada.
- **H4** (medio, de cerca el texto del imán pisaba su icono): cerrado. El icono pasa a tamaño de pantalla y `icon_side_m` se sustituye por `icon_size_ratio` 0,04. El icono llega a 0,020 de la profundidad y el contorno del texto empieza en (60 − 12) × 0,0005 = 0,024, a cualquier distancia; todas las formas caben en ±0,5 del lado. El anillo sigue en metros. Test antes del arreglo (`cab19e35`, rojo con 0,8) y no quedan usos del nombre antiguo en `src/`, `data/`, `tests/`, `tools/` ni `docs/`. El margen de recorte del icono es un valor técnico, con su porqué.

## Cambio de `data/`
Los dos campos renombrados (`label_pixel_size_ratio`, `icon_size_ratio`) van sin migración ni subida de `schema_version`. No es hallazgo: dato de presentación sin archivos publicados, con precedente (107, caminos 026 y 027), y la ficha 028c lo anota.

## Solapes entre rótulos en tramos cortos vistos de lejos
El destino anotado en la ficha 028c **basta**: CA-H028c-4 («los rótulos vecinos no se solapan en la captura») sigue sin marcar en una historia viva, así que no puede pasar a `Hecha` sin la captura o la decisión del usuario; la `[PREGUNTA]` y la tabla de distancias dejan el caso concreto. Dos condiciones, de la principal:
- al integrar, llevar la `[PREGUNTA]` a los pendientes del usuario (hoy solo está en la ficha);
- no cerrar la 028c con `-SinCaptura` ni dar CA-H028c-4 por cumplido con una captura sin tramos cortos vistos de lejos.

## Apuntado, no es hallazgo (no se puede cerrar sin el usuario)
- Captura de CA-H028-3 (cambio en caliente a `en`) y de CA-H028c-3 y 4: pendientes; las historias siguen `Implementada`.
- Captura del imán: CA-H028c-5 está marcado por su test de proporción; que el icono mantenga el tamaño en pantalla no se ha visto y debe mirarse de cerca y de lejos antes del cierre. Mirar de paso que ni el icono ni los rótulos desaparezcan de golpe en el borde de la pantalla (no comprobado: el juego no se ha lanzado).
- Regla para ocultar o apartar rótulos: sin especificar, decisión del usuario.
- La tabla e índice de la épica (028b y 028c) son de la principal al integrar.
