# Historia 028b-2: Colores por sustrato, en el valle

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (019b-3 Hecha; 028b-1 Implementada e integrada el 2026-12-18). Debe verificar con el motor el camino de color que la 028b-1 dejó sin ejercer: propiedad `color_map`, tipo de mapa 2, opacidad 128 de una región en blanco; y comprobar si `terrain_surface.gdshader` usa el mapa de color. Recontar archivos antes de empezar
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-028b-2-colores-por-sustrato-en-el-valle
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
Parte 2 de 2 de la [028b](historia-028b-pintar-los-colores-por-sustrato.md): la paleta de la partida llega al adaptador de la [028b-1](historia-028b-1-color-en-el-puerto-la-rejilla-y-el-adaptador.md) y el sombreador de la [027](historia-027-media-celda-del-terreno.md) muestra el mapa de color. Va antes de la [020](historia-020-faldon-niebla-y-capturas.md), que la necesita.

**Permiso**: `src/Game/Valley/` (P-S), concedido por el usuario el 2026-12-17 (D128).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-render-001, TR-render-002, TR-terra-001
**ADR**: ADR-0017 (estado: aprobado), D2 con su nota del 2026-12-16 y D3
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: sombreador `spatial` de Terrain3D 1.1.0
**Reglas del manifiesto (esta capa)**:
- Obligatorio: colores de `data/game/terrain_view/`.
- Prohibido: colores en el código o en el sombreador.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99); terreno ≤ 2 ms de GPU.

## Criterios de aceptación
- [ ] CA-H028b-1: en el valle generado cada sustrato presente se ve con su color de `data/game/terrain_view/`: captura cenital y captura a `distancia_inicial_m`, con la semilla anotada y, en tres celdas de sustratos distintos, el ID que da la réplica.
- [ ] CA-H028b-2: al cambiar un color en `terrain_view.jsonc` y volver a arrancar, cambia ese sustrato y ningún otro, sin tocar código (dos capturas).
- [ ] CA-H028b-3: un cambio de sustrato sin cambio de relieve, subido por trozos, se ve en el fotograma en que se sube (captura antes y después).
- [ ] CA-H028b-4: el color sigue la misma media celda que la altura: la frontera entre dos sustratos cae en el borde de celda de la simulación, con error menor de 0,1 m (captura ortográfica con la medida anotada).
- [ ] CA-H028b-5: en el margen de 48 celdas fuera del mapa (D125) el color es el de la celda del borde, sin franja lisa ni negra (captura).
- [ ] CA-H028b-6: se anota el p99 de `UploadFrame` con 32 trozos de altura y color frente a los 2 ms. Si los supera, se abre historia de arreglo.
- [ ] CA-H028b-7: `Terrain3DIsolationTests` sigue en verde y capturas en `production/informes/capturas/` revisadas por el usuario.

## Notas de implementación
- `TerrainUploader` monta la bomba con su `TerrainColourFeed`; `ValleyView` le da la paleta con los IDs de `GameSession` y los colores de `BaseGameContent`.
- Si el sombreador derivado ya muestra el mapa de color sin cambios, `terrain_surface.gdshader` no se toca.
- El color liso `PlainGround` deja de verse; se retira con su comentario si Terrain3D no lo necesita como textura de base.
- **Revisión del especialista**, como en la 027 y la 026: `godot-shaders-specialist` (solo lectura) antes de pasar la historia a Implementada, si la historia toca el sombreador.

## Fuera de alcance
- Texturas, mezclas entre sustratos, herbácea, escarcha, caminos, faldón y niebla.

## Archivos
- src/Game/Terrain/TerrainUploader.cs
- src/Game/Terrain/terrain_surface.gdshader (de 027)
- src/Game/Valley/ValleyView.cs (de 019a)

3 archivos de producción, contados contra `main` el 2026-12-17. `Terrain3DView.cs` queda hecho en la 028b-1.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: presentación pura: capturas con godot-mcp-runtime, medida de CA-H028b-6 y revisión del usuario (excepción TDD de CLAUDE.md; la lógica con test es de la 028a y la 028b-1).
**Fallo inicial**: N/A (presentación pura)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [028b-1](historia-028b-1-color-en-el-puerto-la-rejilla-y-el-adaptador.md) y [019b-3](historia-019b-3-camara-en-pantalla.md) (valle y cámara en pantalla).
- Comparte el sombreador con 023b, y `ValleyView.cs` con 019c, 020, 023b, 023c y 026: en serie.
- Desbloquea: [020](historia-020-faldon-niebla-y-capturas.md) y [023b](historia-023b-sombreador-de-caminos.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
