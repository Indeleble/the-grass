# Revisión previa: `sesion/r976-101` (historia 101)

Revisor: r984, solo lectura, 2026-12-27. Diff `main...sesion/r976-101`, punta `68553df14`. Sin compilar ni pasar tests: build y batería rápida son los que declara la ficha. Pasados: `comprobar-deuda.ps1` (nada) y `comprobar-historia.ps1` (solo avisa de que no hay commit `test(...)`; es dibujo puro). Abiertas todas las capturas menos `01`, `02` y `06`: `01`/`06` y `02`/`07` son el mismo blob de git.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

La técnica de la 101 es correcta y cumple lo que promete. El hallazgo no lo introduce la rama: está en la malla que dibuja, se ve en sus propias capturas y la ficha no lo dice.

## Hallazgo
**H1 · medio · al relleno de una zanja le faltan trozos donde el terreno es convexo.**
- **Dónde se ve**: `03` y `04`, junto a la orilla. A la zanja ensanchada le falta un trozo grande del relleno (x 583-615, y 490-548) y a la de arriba, casi todo el final (x 578-597, y 117-133). También le pasa al fantasma. El contorno sí se dibuja en casi todo el hueco.
- **Causa (leída en el código, sin probar en el juego)**: `PlanMeshBuilder.AddEdge` (`src/Presentation/Tools/PlanPieceMesh.cs`) solo parte los lados del contorno. Dentro de la pieza no hay vértices, así que los triángulos cruzan la banda de lado a lado. El plano flota 0,08 m (`PlanDrawing.cs:34`): si el suelo del centro sobresale más, lo tapa por la prueba de profundidad. No es la plantilla: esta solo descarta donde ya hay otro relleno, y ahí se ve el suelo.
- **Consecuencia**: el jugador lee que ese trozo no se excava. En `03` está además junto al aviso «Tramo sin excavar (4 m²)». Cuanto más ancha la banda, peor; las áreas de relleno (089b3) usan la misma malla.
- **Por qué cuenta aquí**: es anterior a la rama, pero lo encuentra su revisión y se puede arreglar («Antes de integrar, todo lo solucionable», 1 y 3).
- **Ya se conocía en caminos**: es el m6 de `previa-r464-caminos-040.md` (`hallazgos-abiertos.md:255`), descartado porque «pide otro algoritmo» y quedaba en «qué debe mirar», un cruce en ladera. Con zanjas anchas ya se ve en el juego: toca reabrirlo.
- **Arreglo propuesto**: partir también el interior de las piezas al paso `maxEdgeMm`, con test antes en `PlanPieceMeshTests` (ningún lado de triángulo mayor que el paso; misma área; sin solapes ni vértices colgados entre piezas). Vigilar el coste en áreas grandes. Es lógica de `src/Presentation`, no cabe en la vía corta: historia de arreglo en la misma rama, y repetir `03`. Subir la altura fija solo lo disimula.
- **En la ficha**: la fila de `03` debe decir que falta relleno junto a la orilla, y por qué.

## Comprobado y sin hallazgo
- **Un solo tono**: en `03`, los píxeles de cruce y de banda medidos dan el mismo RGB 91,157,226 (en `00` el cruce daba 89,165,240). `09`, con el código final, se ve igual de uniforme.
- **Sombreador**: reproduce el material anterior: sin luz, dos caras, color por trama, filtro al más cercano y repetición. `source_color` está en el color y en la trama, y la blanca por defecto cubre la clase sin trama.
- **Ensanchado y atenuado**: `Widen` y `Fade` llegan a los rellenos nuevos; el atenuado parte siempre del color original, no se acumula. Visto en `08`.
- **Prioridades**: rellenos de -10 a -7, por encima del agua (-128) y por debajo de las marcas de Editar (-6 a -3) y de los contornos (-3). Nadie más usa la plantilla en `src/Game`.
- **Gravedad**: gana no construible, luego ajustado, como pide la especificación («gana el de la clase más grave»). Visto en `05`, con la clase forzada, y así lo declara la ficha.
- **Fantasma**: comparte plantilla con el plano, a propósito. Se ve sobre lo construible (`04`); sobre lo ajustado o no construible queda solo su contorno. Decisión propia, bien anotada.
- **Caminos**: `FillsBlendOnce` es falso por defecto y conservan su material. Capturas idénticas.
- **Malla**: `Redraw` y `AskForTheMesh` no cambian; no se reconstruye más veces.
- **Capturas anteriores a `b024db47b`** (`03`, `04`, `05`, `08`): valen; ese commit baja los rellenos sin cambiar su orden.

## Capturas para el usuario (móvil, 2 como mucho)
1. `09-despues-cruce-en-x-final.png`: el cruce tiene el mismo azul que el resto; las líneas de dentro están admitidas.
2. `05-despues-cruce-con-no-construible-forzada.png`: en el cruce manda el rayado rojo. Decirle que la clase está forzada.

`03` no se le enseña hasta arreglar H1; repetida, cubre lo que falta: el trazo que se cruza a sí mismo, el ensanchado y el fantasma en el quiebro.

## Para la principal
- Escribir la historia de arreglo de H1 (o decidir con el usuario integrar antes) y registrarlo en `hallazgos-abiertos.md`.
- Al integrar: la 101 a `Implementada` en la tabla de la épica (`herramientas-de-trazado.md:172`, hoy `Lista`).
