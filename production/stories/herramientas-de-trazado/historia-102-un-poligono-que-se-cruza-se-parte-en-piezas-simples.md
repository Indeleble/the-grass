# Historia 102: Un polígono que se cruza a sí mismo se parte en piezas simples

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista
> **Capa**: Base (función pura de geometría en Simulation)
> **Tipo**: Lógica
> **Estimación**: M (revisada en el segundo repaso de la previa r745, M6: la zona con hueco pide cortar, no solo partir por los cruces)
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r743: nace del hallazgo M5 de la previa r745 sobre la 089b; segundo repaso, M6: el lazo que deja un hueco, con su criterio y sus coordenadas)

## Contexto
**Origen**: hallazgo M5 de `production/informes/revisiones/previa-r743-fichas-rejilla.md`. El área de Rellenar (089b) se dibuja como el polígono trazado (D37), y el jugador puede trazarlo cruzado (cuatro clics en pajarita, o de paso, al cerrarse el área hasta el cursor). El evaluador lo acepta a propósito: `GridResolve.ShapeCells` rellena con la regla par-impar, «also for a polygon that crosses itself» (`src/Simulation/Geometry/GridResolve.cs:20-21`), y la 089a no lo rechaza. Pero `EarCutting` solo triangula anillos simples: sin esta función el área cruzada se dibujaría a medias. Se separa de la 089b porque es un archivo más (sería el sexto) y porque es geometría pura, probada sin la herramienta.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), «Requisitos visuales y sonoros»: «La rejilla nunca se ve» (D37) y «lo dibujado es lo validado»; regla 18 (modo área por polígono).
**Pruebas**: no hay CA propio en `pruebas.md`; los criterios son los de esta ficha (CA-H102-n).
**Requisitos**: TR-trazado-007 (dibujo del plano).
**ADR**: ADR-0016 (aprobado), D5 (de las formas a las celdas: la misma regla par-impar).
**Ensamblados**: Simulation (geometría pura) · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `9c472de5`)
- `Predicates.Locate(Mm2, ReadOnlySpan<Mm2>)` (`src/Simulation/Geometry/Predicates.cs:38`) dice si un punto está dentro de un polígono con la regla par-impar, también si se cruza. Es la referencia de «dentro» de esta historia.
- `GridResolve.ShapeCells` usa esa misma regla para las celdas (lo que se rellena de verdad).
- No hay ninguna función que parta un polígono en sus cruces.

## Criterios de aceptación
`SimplePieces.Of(polígono)` (nombre orientativo) devuelve anillos de `Mm2`.

**Qué se dibuja (la regla de esta historia).** Las piezas cubren exactamente lo que rellena la regla par-impar del evaluador (`Predicates.Locate`), ni más ni menos, **también cuando un lazo del trazo queda dentro de otro y deja un hueco**. Cada pieza es un anillo simple antihorario (sin lados que se corten ni vértices repetidos). Dos piezas no se solapan; pueden tocarse en un punto (un cruce) o compartir **lados enteros**, con los mismos dos vértices y recorridos en sentidos opuestos: así el corte de una zona con hueco no sale como borde al dibujar (`PieceSetBuilder.BorderOf`, `TrenchMarks.cs:137-143`). Un corte va siempre entre vértices que ya existen (los del trazo o los cruces), sin puntos nuevos. Partir solo por los cruces no basta: vale para la pajarita y la estrella, pero en el caso de CA-H102-3b da dos anillos, uno dentro del otro, y pintaría el hueco.
- [ ] CA-H102-1 (polígono simple): un cuadrado y una L, dados en cualquiera de los dos sentidos, dan un solo anillo con los mismos vértices, antihorario. Test antes que el cambio (firma que compile primero y devuelva vacío; aserción que falla: `Assert.Single(pieces)`).
- [ ] CA-H102-2 (pajarita): (0, 0), (20 m, 0), (0, 20 m), (20 m, 20 m) da dos triángulos que comparten solo el punto del cruce (10 m, 10 m), los dos antihorarios; la suma de sus áreas es 200 m².
- [ ] CA-H102-3 (par-impar, no la unión): una estrella de cinco puntas trazada de un tirón (cada lado cruza a otros dos) da cinco triángulos, las puntas; el pentágono central, que el trazo rodea dos veces, **no** es pieza ni queda dentro de ninguna (es lo que `ShapeCells` deja sin rellenar).
- [ ] CA-H102-3b (lazo que deja un hueco; previa r745, M6): seis clics, (0, 0), (30 m, 0), (15 m, 40 m), (10 m, 5 m), (20 m, 5 m), (20 m, 15 m). El trazo tiene un solo cruce, en (10,4 m, 7,8 m), entre el lado que cierra y el tercero; el lazo pequeño (el cruce, (10 m, 5 m), (20 m, 5 m), (20 m, 15 m), 62 m²) queda **dentro** del grande (450,5 m²) y es el hueco. Se exige: (16 m, 8 m), dentro del hueco, no está en ninguna pieza; (16 m, 3 m) está en exactamente una; la suma de las áreas de las piezas es 388,5 m² (450,5 − 62; el cruce cae en milímetros enteros, sin redondeo); hay más de una pieza, todas simples, y cada lado de una pieza que no está sobre un lado del trazo lo tiene también otra pieza, con los mismos dos vértices y en sentido opuesto. Las coordenadas van escritas en el test tal cual: es el caso que partir por los cruces no resuelve.
- [ ] CA-H102-4 (propiedad, sobre los casos de 1 a 3 y el de 3b): ningún par de lados no contiguos de una misma pieza se corta; los interiores de dos piezas no se solapan; y, para una malla de puntos de muestra cada 500 mm, un punto a más de 2 mm de todo lado está dentro de exactamente una pieza si `Predicates.Locate` lo da dentro del polígono original, y de ninguna si lo da fuera. Los cruces se redondean al milímetro: de ahí los 2 mm.
- [ ] CA-H102-5 (degenerados): menos de tres vértices, todos los vértices en línea, vértices repetidos y un lado que vuelve sobre el anterior no lanzan excepción y no dan piezas de área cero (dan las piezas con área que queden, o ninguna).
- [ ] CA-H102-6 (determinismo): la misma entrada da las mismas piezas en el mismo orden. El orden vale igual para las piezas que salen de un corte: cada pieza empieza en su vértice que aparece antes en el recorrido del trazo (los cruces cuentan donde el trazo pasa por ellos la primera vez), y las piezas se ordenan por ese vértice y, si empatan (dos piezas que empiezan en el mismo cruce o a los dos lados de un corte), por el segundo vértice con la misma regla; sin `Dictionary` ni `HashSet` iterados para decidir el orden.
- [ ] El coste puede ser cuadrático en los lados (un área tiene los vértices que el jugador pone con clics); un comentario lo dice. Sin números de diseño.

## Archivos
Producción: 1 (≤ 5).
- src/Simulation/Geometry/SimplePieces.cs (nuevo; pura, junto a `Predicates` y `StrokeBand`; no la usa ningún proceso de la simulación)
Tests: `tests/Simulation.Tests/Geometry/SimplePiecesTests.cs` (nuevo).

## Fuera de alcance
- Usarla: la consume la 089b en `TrenchMarks` (criterio «Dibujo»).
- Polígonos con agujeros dados como varios anillos (el hueco de CA-H102-3b sale de un solo trazo y sí entra), y la unión de varias áreas que se solapan (historia 101 para lo que se ve más oscuro).
- Cambiar `ShapeCells` o rechazar el área cruzada en el evaluador: lo que se rellena sigue igual.

## Dependencias
No depende de ninguna historia abierta; no comparte archivos con ninguna: puede ir en paralelo con todas.
Desbloquea: 089b.

## Deuda
Pasar `tools/comprobar-deuda.ps1 -Archivos src/Simulation/Geometry/SimplePieces.cs` al empezar: archivo nuevo, no se espera ninguna EXACTA; CARPETA en `src/Simulation/Geometry/`, si sale, se lee su disparador y se dice en el informe.

## Qué cambia en el hash, la huella y el soak
Nada: función pura que solo usará la presentación; ni el estado ni las celdas cambian. Basta el punto del día 1 12:00.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: función pura sin uso en procesos.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
