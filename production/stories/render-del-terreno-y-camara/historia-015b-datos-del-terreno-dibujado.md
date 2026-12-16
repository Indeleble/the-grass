# Historia 015b: Parámetros del terreno dibujado en datos

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-015b-datos-del-terreno-dibujado
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permiso del usuario para la carpeta `data/game/terrain_view/`.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (envío al render)
**Pruebas**: parte de datos del criterio de validación 2 de ADR-0017
**Requisitos**: TR-terra-001
**ADR**: ADR-0017 (estado: aprobado), D3, color por sustrato y «Propagaciones»; ADR-0007 (estado: aprobado), punto 11; ADR-0029 (estado: aprobado), D1
**Resumen del ADR**: topes de subida y colores por sustrato como datos de presentación.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Content (y `data/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esquema e IDs en inglés.
- Prohibido: parámetros de presentación en el código.
- Límite: ninguno.

## Criterios de aceptación
- [ ] `terrain_upload_regions_per_frame_max` = 2 y `terrain_uploads_per_frame_max` = 32, y un color por cada sustrato de `data/world/substrates/`.
- [ ] GIVEN un sustrato sin color, un color de un sustrato que no existe o un tope ≤ 0 THEN la carga falla nombrándolo.
- [ ] El archivo se registra con `TableBinding.Presentation` y no cambia el hash de `data/`.

## Notas de implementación
- Estos son los datos que dejó pendientes publicacion-a-la-vista 016 (`UploadLimits` llega por constructor).
- La cobertura de todos los sustratos es una validación cruzada (`ICrossValidator`) que lee la tabla de sustratos; un dato de presentación puede leer los de simulación, nunca al revés.
- Registro y tests de carga como en la 006a. 006a, 006b, 015a y 015b tocan `BaseGameContent.cs`: van en serie.
- `[PREGUNTA: aplicada la recomendada: los colores van en datos de presentación aparte, no dentro de cada sustrato]`

## Fuera de alcance
- Parámetros de cámara (015a) y la subida real (016, 017).

## Archivos
- data/game/terrain_view/terrain_view.jsonc
- data/game/terrain_view/terrain_view.schema.json
- src/Content/TerrainViewBinding.cs
- src/Content/TerrainViewRules.cs
- src/Content/BaseGameContent.cs
- tests/Simulation.Tests/Content/TerrainViewDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que carga los datos reales, escrito antes y en verde.
**Fallo inicial**: el test no compilaba: `TerrainViewBinding` y `BaseGameContent.TerrainView` no existían (commit 1fc1e2cc).
**Verde final**: 1986 rápidas de Content, Architecture y Time en verde; `dotnet format` limpio. Nota: la cobertura de sustratos la valida `TerrainViewRules`; el sustrato inexistente lo rechaza `x-ref`. La carpeta y los dos archivos de tests (WorldTimeDataTests) ya llevan la tabla.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `terrain_view.jsonc` y su esquema, `TerrainViewBinding.cs`, `TerrainViewRules.cs`, `BaseGameContent.cs`, `TerrainViewDataTests.cs`
Revisión del módulo en una pasada (r203), tras el filtro sin modelo. Batería citada: `production/informes/baterias/2026-12-16-bateria.md` (b12ea44a). TDD: test 1fc1e2cc antes que c0791274.
1. Un sustrato con dos colores carga sin error: `TerrainViewRules` reduce a conjunto y `src/Content/TerrainViewBinding.cs:43` se queda con el último. — Consecuencia: quien duplique una línea al editar los datos ve un color que no es el que acaba de escribir arriba, sin ningún aviso. — Propuesta: deuda (disparador: la historia que pinte los colores por sustrato).

## Dependencias
- Depende de: production/stories/montaje/historia-004-lista-unica-del-juego-base.md y production/stories/publicacion-a-la-vista/historia-016-tope-de-subidas-al-render.md
- Desbloquea: historias 016 y 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: datos y controles sin parte visible; decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED WITH SUGGESTIONS
