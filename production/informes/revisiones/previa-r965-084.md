# Revisión previa: `sesion/r965-084` (historia 084)

Revisor: r969, solo lectura, 2026-12-27. Diff `main...sesion/r965-084`, punta `c932b031c`. Sin compilar ni pasar tests: build, formato, baterías y hash son los que declara la ficha. Pasados sin modelo: `comprobar-historia.ps1` (sin problemas) y `comprobar-deuda.ps1`. No se ha pasado `comprobar-premisas.ps1`; en el diff no hay Godot, reloj ni azar en `src/`.

Veredicto: APROBADA
Repaso corto de la principal (vía corta, 2026-12-27): leídos `09bbe02a4` (mueve `JointWay` sin cambios y parte el comentario) y `853146534` (ficha). Los dos hallazgos quedan cerrados.
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0 (aparte de los dos hallazgos, que se arreglan en la rama)

Los dos son menores, de texto y limpieza. No he encontrado ningún error de comportamiento.

## Hallazgos
1. **Menor. La ficha no dice hasta dónde llega la tolerancia ni dónde queda el modo libre** (`historia-084-*.md`, cuarta `[PREGUNTA]` y «Visto y fuera de esta historia»).
   - **Tolerancia**: solo cita el quiebro de 90° («1° son unos 18 mm»). La desviación es el giro por un cuarto de la cuerda del arco, así que en un quiebro pequeño cabe más giro. Con una recta de 20 m y radio de 3 m, el clic en el arranque del arco se sigue aceptando hasta estos giros (calculado con la fórmula, no ejecutado):

     | Quiebro | 5° | 10° | 15° | 30° | 90° |
     |---|---|---|---|---|---|
     | Giro admitido | 2,6° | 1,3° | 0,9° | 0,45° | 0,17° |

     Es decir, el clic de 1° de TD-529 sigue pasando si el quiebro es de unos 13° o menos. No es un defecto (ver decisión 2), pero la ficha y el cierre de TD-529 deben decirlo.
   - **Modo libre**: la ficha propone «un criterio en la historia que monte el modo libre», y esa historia no existe. Tiene que citar el destino de abajo.
2. **Menor. Limpieza en `src/Simulation/Geometry/StraightStroke.cs`.**
   - `:184`: el `refactor` dejó una línea de comentario de 166 columnas, sin partir.
   - El archivo pasa de 259 a 314 líneas y supera las 300 orientativas de `codigo.md` sin justificarlo. **Arreglo**: llevar `JointWay` a su archivo (`Geometry/JointWay.cs`; serían 5 de producción, el tope), en un commit `refactor`.

Valen por la vía corta: no cambian el comportamiento.

## Las decisiones aplicadas
1. **El salto de 1 mm: correcta, y también corregir el criterio.** La ficha original decía que a 1 mm «más lejos» ya se rechazaba. El código da lo contrario: se rechaza 1 mm más **cerca**, porque el arco no cabe.
   - Más lejos, el clic queda a menos de 1 mm de la línea entre sus vecinos y pasa por `Aligned`, regla anterior a esta rama (con 1°, hasta unos 57 mm).
   - Queda una rareza: en el arranque exacto se rechaza y 1 mm más allá se acepta casi el mismo trazo. Quitarla pide cambiar `Aligned`, que usan todos los trazos rectos y `StrokeNodes`. El efecto es de décimas de milímetro y basta mover el clic. No la cuento como deuda.
2. **La tolerancia (1 mm + 2 mm): correcta.** Con 1 mm se rechazarían trazos de las propias herramientas (peor caso declarado, 1,94 mm). Con 2 mm en total el margen sería de 0,06 mm; con 3 es de 1,06 mm.
   - `JointRoundingMm` es un valor técnico de la rejilla y lleva su comentario; la parte de diseño sale de `data/`.
   - En arcos cortos no se puede afinar más: la flecha es de 1 a 3 mm enteros y el redondeo pesa tanto como el giro.
3. **No aplicarla al mover un nodo: correcta y ya respaldada.** La especificación aprobada (`herramientas-de-trazado/especificacion.md:289`) dice que mover el nodo de una curva no la rehace y que solo se rechaza si el arco baja del radio mínimo.
   - `Groups` es `internal` y solo lo rellena `RoadSectionsAgain`: un mod no puede usarlo para saltarse la regla al construir.
   - Se lee del plano pedido, no del ajustado, que lo pierde en `Clamped`. Tiene test.

La `[PREGUNTA]` sobre uniones entre dos tramos ya venía en la ficha y el código la cumple.

## Dónde debe quedar el pendiente del modo libre
**En `production/epics/herramientas-de-trazado.md:305`**, la fila pendiente «Modo libre en la herramienta de caminos». Es el destino vivo: de ahí saldrá la historia. La escribe la principal. Texto propuesto:

> Criterio obligatorio (previa r965-084): lo que devuelve `StrokeFitting.Fit` nunca da `min_radius` en el evaluador. Hoy puede dejar dos rectas que rechaza la regla de la 039: `(97465,93209) → (97535,93180) → (99500,92369)`, 1,5° con un lado de 75 mm donde hacen falta 77. Test con los trazos de `FreehandStrokes_AreTangentWholeAndSplit`, sin su excepción `IsBetweenTwoLines`.

No es deuda solucionable ahora: nada de `src/` llama a `StrokeFitting.Fit`, el modo no existe y la ficha manda parar si hay que tocar ese archivo. No va en la 051 (modo curva) ni en la 068c (arcos).

## Comprobado al leer
- La unión se mide igual en los dos sentidos (`WayOf` invierte la flecha) y da el motivo en los dos tramos. Con dos tipos de camino manda el radio mayor, como en `SmoothJoin`.
- Aritmética entera, sin `double`, y sin recorrer colecciones de orden inestable. `TurnReach` conserva las dos fórmulas que sustituye (TD-528).
- Commits en orden: test, implementación, refactor. El fallo inicial es de aserción.
- **Límite aceptado**: entre dos tramos se exige el mismo punto exacto. Dos cabos a 1 mm que el plano une después no se miran; lo decide la regla de uniones. El criterio 2b pide justo eso.

## Para la principal
- Escribir el texto de arriba en la fila `:305` de la épica.
- Al integrar, cerrar TD-528 y TD-529 (esta, con el límite del hallazgo 1).
- Ajustar la **068c**: por lectura, sus dos ejemplos de recta y arco ya darían `min_radius`. Le quedan arco con arco y la cuerda de 1 mm; conviene repetir su barrido antes de pasarla a `Lista`.
- La 068b ya prevé la excepción a esta regla (CA-H068b-4).
