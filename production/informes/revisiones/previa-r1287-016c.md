---
titulo: Revisión previa de r1287-016c
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/stories/obras-hidraulicas/historia-016c-fantasma-de-la-acequia-recortado.md
---
# Revisión previa: r1287-016c (obras 016c, fantasma de la acequia)

Revisión de la principal (solo presentación: `src/Presentation` y `src/Game`).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

- Leído el diff de `src/`. El fantasma usa los mismos rechazos y cortes que el clic (`ToolPlan.StrokesAfter`) sin tocar el plano; una consulta a la vez y después la del último sitio del cursor.
- 6 archivos de producción (el sexto, `ToolPlan.cs`): dentro del límite de 6.
- Build sin avisos. Rápidas, las de la ficha.
- Probado en el juego (MCP enganchado, valle, 1280×720): sigue al cursor; en el río se parte en dos y el agua queda sin dibujar; el clic da los mismos trozos y clases que el fantasma.
- No mirado: parpadeo al mover el cursor (las capturas son fijas) y medida en el valle (016g).
- Apuntado, fuera de la rama: el texto junto al cursor queda tapado por el panel o cortado en el borde derecho (`TrenchOverlay`, que la rama no toca). Destino: 016g.
