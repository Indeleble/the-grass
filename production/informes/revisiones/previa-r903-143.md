# Revisión previa de `sesion/r903-143` (herramientas 143)

Fecha: 2026-12-27 · Primera ronda: r909-previa-r903 (`ba76439ce`..`7efddce04`) · Segunda: r911-repaso-r903 (`c7de14a19`..`cbcb1ffa1`) · Tercera: r916-repaso-r903 (`28259843e`..`8f8b8343b`, 3 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-27): `58a7ceef3` cierra m6 (solo texto de la ficha). Aprobada.

El código está bien: cumple la regla simple y no deja código muerto. Queda un hallazgo menor, solo de texto de la ficha (m6), que cabe en la vía corta.

## Cómo se ha comprobado
- Leyendo el código, los tests y la ficha en `8f8b8343b`. Sin compilar ni ejecutar tests (lo pide el encargo): el verde es el que anota la ficha (`Roads` rápidas 1.463, lentas 30; rápidas de la solución, 0 fallan).
- `comprobar-historia.ps1 -Rama`: sin problemas. `git merge-tree` con `main` (`40a3f77f7`): sin conflictos. El test (`28259843e`) va antes que el arreglo (`ae3caa378`).
- La cifra del barrido (36 nodos de más en 4.950, 24 con la regla anterior) es de un test desechable: no se ha podido comprobar.

## La regla simple en el código
- **Solo se miran los nodos del comando.** `MergeAt` (`NodeMerge.cs:32-42`) trabaja con la lista que recibe, sin añadir nada; `SectionRemoval.EndAll` (`DeleteSegmentsHandler.cs:64`) le pasa solo los extremos de lo que acaba. Los extremos del tramo unido ya no entran.
- **Orden y final.** Por id ascendente y sin repetidos; `RemoveAll` evalúa cada nodo una vez por vuelta, en orden, y cada vuelta que sigue quita al menos uno. Ahora una vuelta acaba antes de volver al primero (antes se reiniciaba tras cada unión): sigue siendo determinista.
- **Sin código muerto.** No quedan `asked`, `isOnlyAsAnArc`, `ends`, `MergeOne`, `HoldsToOneSide` ni `HoldsToThoseBetween`. `Circle.Off` vuelve a ser una distancia sin signo y `KeepTo` pierde el margen por fuera: equivale a `Holds` de antes.
- **Tests.** Los de M4 se quedan como guardas de la regla. `TwoTeesOneChordApart_MayLeaveTheNodeOfTheFirst` fija la excepción en los dos órdenes, y el caso de un solo comando sigue uniendo.

## Hallazgos cerrados
- **M1 · medio · cerrado como excepción** de CA-7, por decisión de la principal (2026-12-27): puede quedar un nodo de más. Escrita en CA-7 y en Preguntas abiertas, caso 4, con sus tests.
- **M2 · medio · cerrado** en la segunda ronda (`HasChord` limita la flecha de cada cuerda). No cambia en esta.
- **m3 · menor · cerrado** en la segunda ronda.
- **M4 · medio · cerrado.** El nodo entre un recto corto y una curva que nadie tocó ya no se mira. CA-4, paso 5, dice bien lo que queda: solo pasa si la T borrada estaba en ese nodo.
- **m5 · menor · cerrado.** Los tres casos están en CA-4 (paso 4) y en Preguntas abiertas (1 a 3).

## Hallazgo abierto

### m6 · menor · la ficha limita M1 a curvas «muy abiertas», y pasa desde unos 50 m de radio
- Dónde: CA-H143-7 («en una curva muy abierta puede sobrar un nodo») y Preguntas abiertas, caso 4 («Curva muy abierta»).
- Causa: basta que cada lado de N sea una sola cuerda. Entonces N dista c²/2R de la recta entre sus vecinos, unos 40 mm con cuerdas de 10 mm de flecha, más que los 10 de `GoesStraightOn`, y N se queda. Solo hace falta que la cuerda llegue a los 2 m que separan dos nodos: R de unos 50 m.
- Escenario (calculado, no ejecutado): la curva de 55 m de radio y 16 cuerdas de 2,08 m de los propios tests (`Tight`, `TightChord`), con una T en `axis[^2]` y otra en `axis[^3]`. Si se borra primero la de `axis[^2]`, N queda a 39 mm de la recta y se queda; al borrar después la otra, no se vuelve a mirar. En mitad de la curva pasa igual con una T a cada lado de N.
- Arreglo, solo texto:
  1. En los dos sitios, cambiar «muy abierta» por «de unos 50 m de radio o más», y decir en el caso 4 que cerca del final bastan dos T y en mitad hacen falta tres.
  2. En Evidencias, «Barrido de M4», añadir que las cifras de recto y curva (102 y 18 de 180) son de la regla sustituida. Hoy se leen como el estado actual, y con la regla simple ese nodo no se pierde.
- No cambia la decisión de la principal: el efecto es el mismo, un nodo de más y el mismo trazado.

## Determinismo, guardado y hash
- Sin azar, reloj ni colecciones sin orden; la raíz sigue en `DetMath`. Sin columnas nuevas.
- Según la ficha, SimCli sigue en `1622e6deff71784a` (día 1, 12:00) y `1ba03d3a9faf04ae` (24:00). No hace falta renovar la línea base.

## Deuda
- TD-465 (EXACTA, filas muertas): no se puede pagar aquí; su destino es caminos 035, bloqueada por la 032. Esta historia añade dos filas de tramo muertas por unión.
- TD-495 (CARPETA, cuerdas en vez de arcos): causa de fondo de M1, m5 y la S. La rama no la introduce; la principal debe añadir esta consecuencia a su entrada.

## Para la principal
- m6 vale para la vía corta: texto de la ficha y repaso corto de la principal, sin batería.
- La 138 depende de esta: que espere a que quede integrada.
