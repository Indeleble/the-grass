---
titulo: Revisión previa de r1292-017f
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/stories/obras-hidraulicas/historia-017f-la-acequia-se-ve-en-el-valle.md
---
# Revisión previa: r1292-017f (obras 017f, la acequia se ve en el valle)

Revisión de la principal (solo dibujo: `src/Presentation/View` y `src/Game`).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

- Leído el diff de `src/`: teselas de la acequia al terreno y a la lámina; las cintas se rehacen cuando cambia el relieve al lado; la cinta no se dibuja todavía (017i).
- 3 archivos de producción.
- Build sin avisos. Rápidas, las de la ficha (4078 y 12341).
- Probado en el juego (MCP enganchado, valle, 1280×720): trazar, confirmar y poner el tiempo en marcha; la acequia sale excavada y sigue al pausar y acercar la cámara.
- No mirado: medida de GPU, cruces, sombras, acequia junto al río y carga de una partida.
