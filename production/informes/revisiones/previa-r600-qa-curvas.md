# Revisión previa: sesion/r600-qa-curvas (fichas 077 y 078)

> Revisor: r602-previa-qa (Opus, solo lectura) · 2026-12-22 · diff `main...sesion/r600-qa-curvas` (`48841ec6`, 2 fichas)
> Contrastado con la regla 11 de `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` de `main` (`3e238576`), `data/logistics/roads/*.jsonc` y `src/Simulation/Geometry/CompoundJunction.cs`.

Filtro sin modelo: no aplica (solo fichas; sin código ni `data/`).

## Comprobado y correcto
- 3b («cuenta el recto, no los candidatos») coincide con la regla 11: «Entre dos curvas seguidas separadas por menos de `separacion_nodos_min_m` hay un único nodo, en un extremo del recto». La excepción de CA-H077-4c (un clic a cada lado) está en la regla 11 con esas mismas palabras («mandan los clics… se borran juntas»). 3d y P6b confirmados, sin `[PREGUNTA]` pendiente.
- CA-H078-4: con r = 3 m (`types.jsonc:12`) y quiebros de 90°, tangente = r, cuerda = r·√2 ≈ 4,24 m ≥ `s` = 2 m (`limits.jsonc:7`): dos nodos por quiebro. Nodos: 2 extremos + X + 8 = **11**; tramos: inicio–X, X–(17,0), arco, recto, arco, recto, arco, (0,17)–X, X–(0,−3), arco, (−3,−6)–(−8,−6) = **11**. Las ocho posiciones son las del texto. «No se fusiona» lo garantiza el código: solo se agrupan nodos de ≥ 3 ramas (`CompoundJunction.cs:246-260`), y 3 m < 8-10 m (`junctions.jsonc:28-31`); la precondición del test está bien planteada.
- CA-H078-5: `a` = 30° / 20° (`junctions.jsonc:8-9`); ±1° bien. El caso tangente/cuerda es coherente: la primera cuerda forma δ/2 con la tangente hacia el interior, así que `a + δ/4` de la tangente es `a − δ/4` de la cuerda.
- CA-H078-3 (unión de `Split` y del plano sin partir, `d² < 1 mm²`, exclusiones anotadas) es comprobable.

## Hallazgos
- **M1 (medio)** — `historia-077-…md`, CA-H077-4, tercer subcaso («recta de `s` mm exactos… salvo que disten menos de `s`, y entonces 3d los deja en uno… fija los dos con sendos trazos»). La segunda rama es **imposible**: una curva de cuerda corta con r ≥ 3 m gira menos de 2·asin(s/2r) ≈ 38,9° < 90°, así que la proyección de cada arco sobre la dirección del recto es monótona y la distancia entre los dos puntos medios es mayor que la longitud del recto (≥ `s`). El test no puede construir el segundo trazo y la sesión de desarrollo se encontrará un criterio imposible. Arreglo: dejar solo «los dos puntos medios son nodos (distan > `s`), sin frontera» y quitar la rama de 3d (3d ya la cubre CA-H077-4b). El mismo razonamiento hace trivial el «elegidas de modo que» del segundo subcaso: inofensivo, se puede simplificar.
- **m1 (menor)** — `historia-078-…md`, CA-H078-4: no fija el ancho. Con el ancho máximo (4 m, `types.jsonc:14`) el núcleo de la X (≈ ancho/2 + radio de esquina de 2 m) llega a unos 4 m y puede invadir el arco que empieza en (0, −3), a 3 m; el resultado dependería del ancho que use el test. Arreglo: fijar el ancho mínimo del camino de tierra (1,5 m) leído de `data/`, o añadir a la precondición que el núcleo de X no llegue a 3 m.

## Observación (no cuenta como hallazgo)
- CA-H077-4c (recto de unos 0,5 m entre giros de 20°, clic a menos de `s` de un extremo) da vértices a ≈ 1,56 m y un clic a menos de `s` de un vértice, lo que `ToolPlan.cs:24-27` impide: no se puede dibujar con la herramienta. Viene de la previa r589 (m5) y sirve igual como entrada directa de `Split`; si la principal quiere que sea alcanzable, basta un recto de ≥ 1 m con giros de 20°.

Repaso (2026-12-22, commit `bf2bebb3`): M1 cerrado (CA-H077-4 sin la rama imposible; razonamiento de la proyección monótona añadido) y m1 cerrado (CA-H078-4 con el ancho mínimo 1,5 m leído de `data/logistics/roads/types.jsonc`, `min_width_m`). Solo cambian dos fichas.

Veredicto: APROBADA
Hallazgos abiertos: 0
