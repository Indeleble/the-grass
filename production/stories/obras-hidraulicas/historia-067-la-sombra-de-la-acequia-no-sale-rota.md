# Historia 067: La sombra de la acequia no sale dentada ni a trozos

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`)
> **Arreglo de**: PJ-10
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `production/informes/evidencias/obras-hidraulicas-017f/02-…dentado.png` y `03-…a-trozos-en-la-fina.png`.
**Especificación**: `agua/obras-hidraulicas` (aprobada), «Requisitos visuales y sonoros» · **ADR**: ADR-0017 (aprobado), D5 y D7; ADR-0019 (aprobado); ADR-0020 (aprobado), D2 «Vista».
**Ensamblado**: Game (sombreador).

### Qué hay hoy (leído en el código, `ac6301e9f`)
- `terrain_surface.gdshader`, `ditch_shadow_walk` (arreglo 5 de la 017e, por coste): avanza hasta 0,25 m por el mapa, no afina el cruce y vale cualquier punto bajo tierra.
- **Hipótesis, sin probar:** ese final variable da el borde dentado, y un paso mayor que el ancho (0,2 m) salta la pared y deja la sombra a trozos. La sesión la comprueba antes de arreglar; si no es eso, para e informa.

## Criterios de aceptación
- [ ] CA-H067-1: en `DugTrial` con sol bajo (`--dug-ditches --dug-low-sun --dug-shots`) se reproducen los dos defectos (captura «antes»), con una acequia de 0,2 m.
- [ ] CA-H067-2 (captura): después, el borde de sombra es continuo en 0,2, 0,5 y 1 m, de cerca y a 40 m, sin que la luz pase a una acequia vecina ni la acequia se sombree a sí misma.
- [ ] CA-H067-3: sin acequias, las vistas no cambian (0 píxeles).
- [ ] CA-H067-4: GPU del terreno ≤ 2,5 ms en la peor vista (hoy 2,26).
- [ ] CA-H067-5: revisión de `godot-shaders-specialist` antes de `Implementada`.

## Preguntas
- `[PREGUNTA: aplicada la recomendada]` Si no cabe en 2,5 ms, **se afina solo en las acequias estrechas**; si tampoco cabe, se para y decide el usuario.

## Archivos
Producción: 1 (≤ 5).
- src/Game/Terrain/terrain_surface.gdshader

Sin test: presentación pura; se verifica con capturas y medida.

## Fuera de alcance
- La sombra de las zanjas y las rayas de lejos (017j).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con el sombreador.

## Qué cambia en el hash, la huella y el soak
Nada.

## Evidencias
**Exigido**: capturas de antes y después, medida de GPU y revisión de sombreadores.
**Capturas** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. (Sin test: presentación pura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
