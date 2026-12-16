# Historia 028b: Colores por sustrato: pintar el terreno

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Bloqueada (espera a 027, 019b y 028a)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-028b-pintar-los-colores-por-sustrato
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
El material del terreno es hoy un color liso (`PlainGround` en `Terrain3DView`). Con la paleta y el puerto de la [028a](historia-028a-paleta-y-puerto-de-colores-por-sustrato.md), esta historia escribe el mapa de color de cada región y lo hace ver con el sombreador de la [027](historia-027-media-celda-del-terreno.md). Va antes de la [020](historia-020-faldon-niebla-y-capturas.md), que la necesita.

**Condición previa**: `[PREGUNTA]` permiso para `src/Game/Valley/`, **pendiente de confirmar por el usuario**.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-render-001, TR-render-002, TR-terra-001
**ADR**: ADR-0017 (estado: aprobado), D2 con su nota del 2026-12-16 y D3 (pintura del terreno, P6)
**Resumen del ADR**: el trozo de color se escribe en la imagen de color de su región, igual que el de alturas, con una actualización por mapa y fotograma.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: `Image.BlitRect`, mapa de color de Terrain3D 1.1.0 (nombres por comprobar en el complemento instalado), sombreador `spatial`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo el adaptador nombra tipos de Terrain3D; escritura directa en la imagen de la región; colores de `data/game/terrain_view/`.
- Prohibido: `SetColor` píxel a píxel; colores en el código o en el sombreador.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99); terreno ≤ 2 ms de GPU.

## Criterios de aceptación
- [ ] CA-H028b-1: en el valle generado cada sustrato presente se ve con su color de `data/game/terrain_view/`: captura cenital y captura a `distancia_inicial_m`, con la semilla anotada y, en tres celdas de sustratos distintos, el ID que da la réplica.
- [ ] CA-H028b-2: al cambiar un color en `terrain_view.jsonc` y volver a arrancar, cambia ese sustrato y ningún otro, sin tocar código (dos capturas).
- [ ] CA-H028b-3: un cambio de sustrato sin cambio de relieve, subido por trozos, se ve en el fotograma en que se sube (captura antes y después). `CommitUploads` pide también el mapa de color solo en los fotogramas que han escrito color (punto 1 de la revisión inicial de la 017).
- [ ] CA-H028b-4: el color sigue la misma media celda que la altura: la frontera entre dos sustratos cae en el borde de celda de la simulación, con error menor de 0,1 m (captura ortográfica con la medida anotada).
- [ ] CA-H028b-5: en el margen de 48 celdas fuera del mapa (D125) el color es el de la celda del borde, sin franja lisa ni negra (captura).
- [ ] CA-H028b-6: se anota el p99 de `UploadFrame` con 32 trozos de altura y color frente a los 2 ms. Si los supera, se abre historia de arreglo.
- [ ] CA-H028b-7: `Terrain3DIsolationTests` sigue en verde y capturas en `production/informes/capturas/` revisadas por el usuario.

## Notas de implementación
- Parte del sombreador de la 027. Si el sombreador derivado ya muestra el mapa de color sin cambios, `terrain_surface.gdshader` no se toca.
- El color liso `PlainGround` deja de verse; se retira con su comentario si Terrain3D no lo necesita como textura de base.
- **Revisión del especialista**, como en la 027 y la 026: el sombreador, el material y el coste de GPU los revisa `godot-shaders-specialist` (solo lectura) antes de pasar la historia a Implementada, si la historia toca el sombreador.

## Fuera de alcance
- Texturas, mezclas entre sustratos, herbácea, escarcha, caminos, faldón y niebla.

## Archivos
- src/Game/Terrain/Terrain3DView.cs
- src/Game/Terrain/TerrainUploader.cs
- src/Game/Terrain/TerrainBuildSource.cs
- src/Game/Terrain/terrain_surface.gdshader (de 027)
- src/Game/Valley/ValleyView.cs (de 019a)

5 archivos de producción.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: presentación pura: capturas con godot-mcp-runtime, medida de CA-H028b-6 y revisión del usuario (excepción TDD de CLAUDE.md; la lógica con test es de la 028a).
**Fallo inicial**: N/A (presentación pura)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [027](historia-027-media-celda-del-terreno.md) (mismo material y sombreador), [019b](historia-019b-camara-en-el-valle.md) (valle y cámara en pantalla) y [028a](historia-028a-paleta-y-puerto-de-colores-por-sustrato.md).
- Comparte `Terrain3DView.cs` y el sombreador con 023b, y `ValleyView.cs` con 019c, 020, 023c y 026: en serie.
- Desbloquea: [020](historia-020-faldon-niebla-y-capturas.md) y [023b](historia-023b-sombreador-de-caminos.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
