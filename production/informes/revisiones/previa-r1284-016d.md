---
titulo: Revisión previa de r1284-016d
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/stories/obras-hidraulicas/historia-016d-botones-de-tamano-toma-y-pendiente.md
---
# Revisión previa: r1284-016d (obras 016d, botones de ancho, hondo, toma y pendiente)

Revisión de la principal (solo interfaz: `src/Presentation`, `src/Game` y textos).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

- Leído el diff de `src/` y `data/locale/`: la lógica de los botones es la de `DitchOptions`; el panel solo escribe cuando cambia la versión del plano; los botones no toman el foco.
- Build sin avisos. Rápidas, las de la ficha (4040 y 12341).
- `DitchFieldTimeTests` falló una vez con otra sesión compilando (4,23 ms frente a 2); la rama no toca ese código. Se mira en la batería completa, con la máquina libre.
- Probado en el juego (MCP enganchado, valle, 1280×720): cuatro filas; «+» sube ancho, toma y pendiente; la pendiente en 0 no deja bajar; junto al cursor sale «toma 0.60 m».
- Sin probar: cambio de idioma en vivo e Intro tras pulsar un botón.
