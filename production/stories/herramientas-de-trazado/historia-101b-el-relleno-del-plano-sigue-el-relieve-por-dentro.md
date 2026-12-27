# Historia 101b: El relleno del plano sigue el relieve también por dentro

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada (2026-12-27; captura pendiente de la revisión del usuario)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r976)

## Contexto
**Origen**: H1 de la revisión previa de la 101 (`production/informes/revisiones/previa-r976-101.md`): donde el terreno es convexo, el suelo tapa trozos del relleno, porque `PlanPieceMesh` solo partía los lados del contorno y los triángulos cruzaban la banda entera. Es el m6 de `previa-r464-caminos-040.md`.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), «Plano sobre el terreno».
**Requisitos**: TR-trazado-007.
**ADR**: ADR-0017 (aprobado), D9.
**Ensamblados**: Presentation.

## Criterios de aceptación
- [ ] Ningún lado de un triángulo de la malla del plano es mayor que el paso de partición (más el redondeo al milímetro).
- [ ] La malla sigue sin solapes ni vértices colgados, también entre piezas vecinas, y el borde no cambia.
- [ ] Una superficie grande (100 × 100 m) tiene entre 2 y 6 triángulos por m²: el coste crece con el área.
- [ ] Captura `03` de la 101 repetida (la revisa el usuario): el relleno llega entero junto a la orilla.

## Archivos
- src/Presentation/Tools/PlanPieceMesh.cs
- src/Presentation/Tools/PlanRefinement.cs (nuevo)

## Fuera de alcance
La altura a la que flota el plano (`PlanDrawing`).

## Dependencias
Depende de: 101.

## Qué cambia en el hash, la huella y el soak
Nada: solo dibujo.

## Evidencias

**Fallo inicial** (r976): `NoSideOfATriangle_IsLongerThanACell("square")`: `Side (...) is longer than a cell`. `APieceThatIsNotSimple_IsLeftAsItsEars` y `ARingThatIsNotSimple_GivesAFailure_WithoutTheCache`: `OutOfMemoryException` (con `DOTNET_GCHeapHardLimit`; sin límite, el proceso de tests llegó a 78 GB).

**Verde final** (r976, `c3169cc91`): build sin warnings, `dotnet format --verify-no-changes` limpio, rápidas 3101 + 10804 superadas, 0 fallos, 1 omitida. Lentas de `Tools` en Release en verde.

**Coste** (Release, hilo de la vista previa): clic de 600 m, 48 ms (objetivo 100); clic sobre el plano de 600 m, 17 ms; área de 100 × 100 m, unos 220 ms la prueba entera. El refinado no se guarda en `PlanMeshCache`: se repite en cada trabajo para todas las piezas.

**Captura**: `production/informes/evidencias/herramientas-de-trazado-101/03-despues-zanjas.png`, repetida. Pendiente de la revisión del usuario: el relleno llega entero en todas las bandas, también junto a la orilla.

## Revisión de código
Pendiente de la revisión previa independiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
