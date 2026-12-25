# Revisión previa: r804-herramientas-098 (`main...sesion/r804-herramientas-098`, `d05ad6f0`)

> **Fecha**: 2026-12-25 · **Sesión**: r805 (solo lectura, sin `dotnet` ni subagentes) · **Pasada**: 2.ª (la 1.ª, sobre `9393409f`, dio 4 hallazgos y 2 deudas)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

El código está bien: los dos hallazgos son menores, de comentarios y fichas, y no cambian ningún comportamiento. Caben en un commit `docs(...)`; el repaso es leer ese diff.

## Hallazgos abiertos
1. **Menor. La ficha geometria-compartida 030 repite trabajo que ya tiene historia.** Pide medir y dar veredicto de TD-214, pero en `sesion/r691-079b` (sin integrar) la 028 y la 029 ya la pagan entera sin medir: `CheckAngles` deja de muestrear y `Merge` construye los ejes una vez. Tal cual, la 030 mide código que esas dos quitan.
   Arreglo: dejarla solo para TD-244 (título, contexto, criterios 1 y 3, cabecera), decir que TD-214 va en 028 y 029, y que depende de ellas. En la ficha 098, «Deuda», el mismo destino para TD-214.
2. **Menor. Textos desfasados o sin arreglar de la 1.ª pasada.**
   - `StrokeBand.cs:37` mide 133 caracteres (era el «de paso» del hallazgo 4) y `TrenchMarks.cs:18`, nueva, 131. Repartir las dos líneas.
   - Ficha 098, «Archivos»: dice 6 de producción y son 5. `ValleyView.cs` ya no cambia frente a `main` y de `TrenchSight.cs` solo cambia un comentario. En `TrenchMarks.cs` aún dice que `shape` se quita, y sigue la nota del «quinto archivo».
   - Ficha 098, «Deuda» (las dos secciones): TD-534 ya no sale, porque no se toca `ValleyView.cs`; `JunctionLimits.cs` no «solo cambia de visibilidad», pierde `JunctionOverlap`.
   - Ficha 098, CA-H098-1: «antihorario» es horario en el mapa (producto vectorial positivo), como ya dice el código.

## Cerrado de la 1.ª pasada
- **1 (casi recto)**: margen de 2 mm en `Fits`. **2 (piezas finas)**: filtro `Drawable`, que crece con el ancho. **3 (borde del mapa)**: recorte del anillo, y por piezas si al recortarlo deja de ser simple. **4 (sentido de giro)**: comentarios coherentes con el signo, salvo lo del hallazgo 2.
- **Deuda**: `JunctionOverlap` en su archivo, sin cambiar el código; el paso de un quiebro, en `Sides.TryBend`.
- Cada arreglo tiene su test en un commit anterior, con la aserción que falla anotada; el refactor va aparte.

## Cómo se ha comprobado
Port a Python (temporal, fuera del repo) de `Outline`, el recorte, el filtro, el troceo de lados y el corte en triángulos. Mide el algoritmo portado, no el binario. Unos 6.300 trazos de 2 a 20 m de ancho: al azar junto a los cuatro bordes y en las esquinas, con el borde de la banda a ± 40 mm del límite del mapa, casi rectos con y sin lazo, y quiebros de 0,002° a 0,6°.
- Todos los anillos simples y triangulados enteros; los 956 quiebros casi rectos, un solo anillo.
- En 1.229 trazos, lo dibujado cubre lo mismo que `Polygons` dentro del mapa (150 puntos por trazo, sin contar los que caen a menos de 30 mm de un borde).
- `Cells` y `Polygons` no cambian: comando, huella y hash iguales. `comprobar-premisas` y `comprobar-historia`, limpios. `git merge-tree`, sin conflictos con `main` ni con `r691-079b`. El verde es el que declara la ficha.

## Queda apuntado (no se puede ahora)
- Piezas solapadas más oscuras: historia 101. TD-244: historia 030, pide medir en reposo. TD-214 y el resto de TD-213 (`BranchAxis`): `r691-079b`, sin integrar, y sus 028 y 029.
- Para la principal: al integrar, TD-244 pasa a `JunctionOverlap.cs` en el registro, y la 030 entra en la tabla de su épica.
