# Revisión previa: `sesion/r970-101` (historia 101)

Revisor: r972, solo lectura, 2026-12-27. Diff `main...sesion/r970-101`, punta `d07ee6074`: la ficha y dos capturas, sin código. Sin compilar ni pasar tests. `comprobar-deuda.ps1` sobre `PlanMaterials.cs` y `PlanDrawing.cs`: nada abierto.

Veredicto: APROBADA
Repaso corto de la principal (vía corta, 2026-12-27): leído `ea935eddb`; los cuatro hallazgos de la ficha quedan cerrados.
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0 (aparte de los hallazgos, que se arreglan en la rama)

**El bloqueo es correcto** y parar era lo que mandaba el criterio 1. Los cuatro hallazgos son menores y de texto en la ficha: valen por la vía corta.

## El bloqueo, comprobado en el código de Godot (`4.7-stable`)
- `scene/resources/material.cpp:3237-3240`: si se piden leer y escribir a la vez, `set_stencil_flags` deja solo leer. Las líneas 3227-3235 impiden también añadir uno después del otro.
- Cuadra con la prueba de la sesión: solo se lee, nadie escribe el 1, `NotEqual` se cumple siempre y todo se dibuja igual que antes.
- **La opción A es viable por lectura, sin probar**: el sombreador espacial acepta `read` y `write` como modos separados (`shader_types.cpp:261-264`) y Forward+ aplica las dos máscaras (`scene_shader_forward_clustered.cpp:387-394`). El proyecto no fija otro renderizador.

## Hallazgos
1. **Menor. La ficha cita mal la especificación y deja el contorno sin criterio** («Para quien la retome», puntos 1 y 2).
   - Dice que la especificación pide «un solo borde». El texto es «un solo borde **por polígono**» y habla de los caminos (`herramientas-de-trazado/especificacion.md:597`). No prohíbe el borde interior entre dos zanjas; eso solo lo pide el criterio de captura de esta ficha.
   - El contorno tapado por el relleno es un defecto que ya se ve hoy (confirmado: en la fila y=200 hay un solo píxel oscuro, x=262). Está anotado, pero ningún criterio lo recoge.
   - **Arreglo**: corregir la cita, añadir el criterio «el contorno del plano de terreno se ve entero» y unir a la `[PREGUNTA]` si se admite el borde interior en los cruces.
2. **Menor. A la `[PREGUNTA]` le falta cuánto se nota el defecto**, y sin eso no se puede valorar la opción C.
   - En la captura el cruce no sale más oscuro, sino algo más claro y azul: (91,157,226) pasa a (89,165,240). Se nota poco.
   - Se notará más con el plano pendiente de otra herramienta. Calculado con `drawing.jsonc:67` y `:79`: la opacidad en el cruce pasa de 0,38 a 0,62, frente a 0,85 a 0,98 con la herramienta abierta. Ninguna captura lo enseña.
   - Tampoco se ha capturado el cruce con una zanja no construible, donde se mezclan los patrones y la especificación (`:607`) pide que gane la clase más grave. Con C, ese requisito quedaría sin cumplir.
   - **Arreglo**: escribir estos tres puntos junto a las opciones.
3. **Menor. `00-antes-caminos.png` no sirve como referencia de caminos.** Está tomada con la evaluación a medias: un tramo dice «Calculando...» y los dos salen con la trama gris de clase desconocida, también el que dice «Se puede construir». No enseña ni el relleno azul ni el fantasma, que es lo que compara el criterio 3. **Arreglo**: repetirla con el plano resuelto, o quitarla y escribir que quien retome la historia la tome antes de cambiar nada.
4. **Menor. La ficha conserva texto que ya no vale.**
   - «El texto de esa función se leyó resumido, no literal»: sustituir por la cita de arriba.
   - «APIs de Godot» y el criterio 1 siguen pidiendo la técnica en `StandardMaterial3D`, y «Archivos» no incluye el `.gdshader`. Basta añadir al bloqueo que se reescriben al elegir la opción.
   - «Última actualización» sigue en 2026-12-24 (r743).

## Sobre la recomendación
Coincido con la A. Dos avisos para quien la haga:
- La plantilla la comparten el plano y el fantasma, que son dos `PlanDrawing`: el orden entre ellos hay que fijarlo a propósito.
- Las áreas solapadas de relleno dependen también de esta historia (`historia-089b3-*.md:39`): el criterio debe cubrirlas, no solo las zanjas.

## Capturas para el usuario
- **Enseñar solo `00-antes-zanjas.png`.** Qué mirar: el tono en los cruces y en las esquinas de las dos figuras azules, y la trama gris del trazo en curso montada sobre el plano. Pregunta: si le molesta lo bastante para hacer la A.
- **No enseñar `00-antes-caminos.png`** (hallazgo 3).

## Para la principal
- La fila de la épica sigue en `Lista` (`production/epics/herramientas-de-trazado.md:172`): pasarla a `Bloqueada`.
- El worktree `r970-101` tiene archivos sin seguir que genera Godot (`*.uid`, `src/Game/.gitignore`, un `.import`). `integrar.ps1:53` consulta el estado del worktree con ellos incluidos: puede que haya que borrarlos antes.
