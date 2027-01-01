# Revisión previa de `sesion/r937-117` (herramientas 117: la zanja en cola se ve en el mundo)

Fecha: 2026-12-27 · Sesión: r939-previa-r937 (solo lectura) · Alcance: `git diff main...sesion/r937-117`, `8058cff8d`..`63e30dc95`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (2026-12-27): `6df159a87` añade la línea «en cola» a CA-H149-1 y cierra el hallazgo y la deuda; la rama no cambia. Aprobada.

**El código no tiene defectos.** El único hallazgo es una línea de la ficha 149, que está en `main`: la puede cerrar la principal por la vía corta, sin tocar la rama.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: 1 historia, sin problemas. `comprobar-deuda.ps1 -Rama`: nada abierto. `comprobar-premisas.ps1 -Ruta src/Presentation/Tools`: sin hallazgos.
- `git merge-tree` con `main` (`ceda9753d`): sin conflictos.
- No se ha compilado ni pasado ningún test (lo pide el encargo): fallo inicial y verde final son los que anota la ficha.

## Hallazgos

### m1 · menor · la línea «en cola» que se pierde de lejos no tiene destino escrito · ABIERTO
- **Qué pasa.** `QueuedPlanMarks.AddChord` da a la línea un ancho fijo de 0,5 m del mapa (`HalfWidthInTiles` 0,25 a cada lado × `pattern_tile_m` 1). Cuando un píxel cubre más que eso, se pierde. En la captura 05 el tramo vertical de la zanja no se ve y el otro sale a trozos; solo queda el texto.
- **¿De la 117 o de la 149?** De la **149**. El dibujo viene de la 018b-2b-3 (`Hecha`) y le pasa igual a los caminos. La 117 lo reutiliza sin cambiarlo, como pide su CA-H117-2. La especificación (línea 608, «Patrones a escala de pantalla») pide un mínimo en píxeles y, de lejos, contorno grueso e icono: es justo lo que recoge la 149.
- **Por qué sigue abierto.** La 149 no lo nombra: CA-H149-1 enumera «plano, borrado, parte ajustada», y su lista de archivos no incluye `QueuedPlanMarks.cs`. Se podría cerrar sin arreglar esta línea.
- **Arreglo.** En `historia-149-patrones-a-escala-de-pantalla.md`: añadir «y la línea «en cola» de caminos y zanjas (hoy 0,5 m de ancho fijo)» a CA-H149-1, `QueuedPlanMarks.cs` a los archivos, y la captura 05 como ejemplo. De paso: dice que espera a la 141, que ya está integrada.

## Comprobado y sin hallazgo
- **CA-0.** `QueuedAxes` convierte los puntos de cada trazo con `PlanCut.MetresOf`, como caminos. La versión solo sube al enviar y al salir una orden. Hay test de confirmar, aplicar, rechazar, retirar y herramienta cerrada.
- **CA-1 y CA-3.** `TerrainToolNode.Frame` compara la versión fuera de la condición de herramienta abierta y después de `Feed.Frame`, que ya ha sacado las órdenes resueltas: la marca se va en ese mismo fotograma. Con la cola quieta solo se compara un número.
- **CA-2.** Misma clase, material y textos que caminos; no se copia dibujo. La oclusión sale de la prueba de profundidad; ninguna captura la enseña.
- **Trazo de un punto.** Quitar el filtro (`43330eb79`) es seguro: `StrokeFinished` no guarda trazos de menos de dos puntos, y un plano sin trazos no se envía. `Draw` no puede leer una orden vacía.
- **Idioma.** `Retext` va en la suscripción que ya existía y se libera en `_ExitTree`.
- **TDD.** `8058cff8d` (tests y firmas) va antes de `00e5cdf75`.
- **Arquitectura.** Solo presentación, 2 archivos de producción, sin valores de diseño. Soak y hash: no aplica.

## Descartado, con motivo
- **El fallo inicial es `NotImplementedException`, no una aserción** (práctica 7). El código compilaba y los tests llegaron a ejecutarse; las aserciones comprueban valores concretos. Repetirlo no cambiaría nada del resultado. Para las próximas: firmas que devuelvan vacío.
- **`TerrainToolNode.cs` tiene 327 líneas** (umbral orientativo, 300). Ya pasaba de 300 y se añaden 13 de cableado; la ficha lo justifica.

## Capturas (las acepta el usuario)
Enseñar **01 y 04**: son el antes y el después que pide CA-H117-4, con el mismo encuadre.
- `01-en-pausa-con-caminos.png`: en pausa, zanja en quiebro y camino, los dos discontinuos y con «En cola». Coincide con la ficha.
- `04-tras-reanudar.png`: a 1x, 06:05, sin marcas; zanja excavada y camino hecho. Coincide.
- `02` y `03`: coinciden. Prueban CA-H117-1 (con la herramienta de terreno y sin ninguna); basta con citarlas.
- `05-vista-lejana-linea-fina.png`: es el problema de m1. No hace falta para aceptar la 117; guardarla para la 149.
- Que lo sepa el usuario: la marca de la zanja y la del camino son iguales, como pide CA-H117-2; en pausa no se distingue cuál es cuál.

## Para la principal
- Cerrar m1 en `main` y anotar aquí el repaso corto.
- Al integrar: J5 de `hallazgos-abiertos.md` queda cerrado también para zanjas.
- El worktree de r937 tiene sin seguimiento los `.uid` que genera Godot, un `.svg.import` y `src/Game/.gitignore` (del MCP). No están en los commits; hay que limpiarlos antes, porque `integrar.ps1` para si el worktree no está limpio (línea 53).
