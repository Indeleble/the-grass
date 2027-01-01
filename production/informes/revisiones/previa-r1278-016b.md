---
titulo: Revisión previa de r1278-016b
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/stories/obras-hidraulicas/historia-016b-el-plano-de-acequias-dibujado.md
---
# Revisión previa: r1278-016b (obras 016b, el plano de acequias dibujado)

Revisión de la principal (solo dibujo: `src/Presentation` y `src/Game`).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

- Leído el diff de `src/` (`858fb02b5`). La respuesta que se dibuja se descarta al cambiar el plano (`DitchPlanController.View`), así que los índices de `DitchDrawing` no quedan atrasados.
- Build sin avisos. Rápidas, las de la ficha (4009 y 12321).
- Probado en el juego (MCP enganchado, valle): línea azul lisa al poder construirse; medidas junto al cursor; repetir el trazo sobre una acequia confirmada da el motivo en rojo y «1 problema».
- Sin probar: plano ajustado, plano atenuado con otra herramienta, cambio de idioma y los demás motivos.
- Fuera de la rama: el separador decimal del español es «.» (`data/locale/es/language.po`), igual que antes de ella.
