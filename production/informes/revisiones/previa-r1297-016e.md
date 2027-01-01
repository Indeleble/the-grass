---
titulo: Revisión previa de r1297-016e
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/stories/obras-hidraulicas/historia-016e-boton-a-nivel.md
---
# Revisión previa: r1297-016e (obras 016e, botón «A nivel»)

Revisión de la principal (solo interfaz y textos).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

- Leído el diff de `src/` y `data/locale/`. El botón no toma el foco; se desactiva sin trazo en curso y dice por qué; mientras calcula conserva lo que enseñaba.
- 6 archivos de producción, dentro del límite.
- Build sin avisos. Rápidas y `comprobar-antes-de-revisar`, los de la ficha.
- Probado en el juego (MCP enganchado, valle, 1280×720): desactivado o sin marcar según el trazo, se marca al pulsar, Intro confirma después de pulsarlo; la barra dice «Acequias».
- No probado: texto emergente, trazo partido por un hueco y cambio de idioma en vivo.
