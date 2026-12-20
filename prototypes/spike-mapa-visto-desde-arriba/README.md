# Mapa visto desde arriba (herramienta de diagnóstico)

PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Escrito el 2026-12-20 (sesión r439) leyendo la carpeta y su historial; no es un spike con hipótesis ni criterios fijados antes de medir.

## Qué pregunta respondía
- 2026-12-18: ¿cómo se ve desde arriba el valle de 4 km que genera el juego con la semilla 1? Genera el valle por el camino público del juego (`BaseGameContent.Load`, `SessionValley.Generate`) y lo pinta en PNG con los colores de sustrato de `data/game/terrain_view/terrain_view.jsonc` (x1 y x3). Informe: `production/informes/rendimiento/mapa-4km-cenital-2026-12-18.md`.
- 2026-12-19 (modo `diagnose`): ¿de dónde salen las líneas rectas del relieve? Saca alturas brutas, pendiente, laplaciano, formas y correcciones. Informe: `production/informes/rendimiento/diagnostico-relieve-2026-12-19.md` (las líneas son ramblas rectas y escarpes).

## Qué hay
- `Program.cs`: imagen cenital. Uso: `MapaCenital <raíz del repo> <prefijo de salida>`.
- `Diagnose.cs`: diagnóstico del relieve. Uso: `MapaCenital <raíz del repo> <prefijo> diagnose`.
- `Png.cs`: escritor PNG mínimo. `MapaCenital.csproj` y `Directory.Build.props`: consola .NET que referencia los ensamblados del juego.

## Resultado
Sin veredicto: es una herramienta de diagnóstico y no decide nada. Su propuesta va por `production/informes/decisiones/2026-12-19-formas-naturales-propuesta.md`; el relieve está aparcado por el usuario (2026-12-18) hasta tener color por sustrato y texturas. No necesita `## Destino` (`.claude/rules/spikes.md`: solo los veredictos adoptados).
