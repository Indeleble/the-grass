# Historia 101b: El relleno del plano sigue el relieve también por dentro

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista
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

## Fuera de alcance
La altura a la que flota el plano (`PlanDrawing`).

## Dependencias
Depende de: 101.

## Qué cambia en el hash, la huella y el soak
Nada: solo dibujo.

## Evidencias

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
