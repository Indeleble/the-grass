---
titulo: Revisión previa de r1290-016f
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/stories/obras-hidraulicas/historia-016f-acequias-en-curva.md
---
# Revisión previa: r1290-016f (obras 016f, acequias en curva)

Revisión de la principal (solo presentación: `src/Presentation` y `src/Game`).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

- Leído el diff de `src/`. Cada herramienta ofrece sus modos; cambiar de herramienta ya suelta el gesto a medias, así que «volver» en Terreno no gasta el de Caminos. El radio mínimo lo aplica el evaluador.
- 6 archivos de producción, dentro del límite.
- Build sin avisos. Rápidas y `comprobar-antes-de-revisar`, los de la ficha.
- Probado en el juego (MCP enganchado, valle, 1280×720): recta, curva tangente y de tres puntos con su fantasma; Esc suelta solo la curva a medias; Intro confirma y queda «En cola: 1».
- No probado: arco cerrado por debajo del radio mínimo y la S vista a 40 m (capturas de la 016g).
- `RoadToolInput.cs` ya pasaba de 300 líneas y crece unas 40; los scripts no lo marcan.
