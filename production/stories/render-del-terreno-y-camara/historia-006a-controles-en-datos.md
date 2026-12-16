# Historia 006a: Asignación por defecto de acciones en datos

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-006a-controles-en-datos
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permiso del usuario para la carpeta `data/game/controls/`.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 15, 16 y 19
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-29 y CA-29b sobre los datos reales
**Requisitos**: TR-camara-003
**ADR**: ADR-0011 (estado: aprobado); ADR-0007 (estado: aprobado), punto 11; ADR-0026 (identificadores en inglés); ADR-0029 (estado: aprobado), D1
**Resumen del ADR**: los datos se validan al arrancar y se convierten a estructuras tipadas; la lista de bindings del juego base es única (`BaseGameContent`); los datos de presentación no entran en el hash.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Content (y `data/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esquema y IDs estables en inglés; los nombres visibles van en `data/locale/`.
- Prohibido: texto que ve el jugador dentro del archivo de controles.
- Límite: si la base falla, el juego no arranca.

## Criterios de aceptación
- [ ] GIVEN los datos del repositorio THEN cumplen su esquema y pasan `BindingValidator` sin distribuciones (las distribuciones son de la 006b).
- [ ] Están las acciones de Global (menos las de capas, lista de colonos y herramientas nuevas, que añade su sistema) y de Cámara de la regla 19, con las teclas de la tabla.
- [ ] GIVEN un dato con una tecla desconocida THEN la carga falla nombrando archivo y acción.
- [ ] La tabla se registra como datos de presentación (`TableBinding.Presentation`): el hash de `data/` es el mismo con ella y sin ella.

## Notas de implementación
- `Content` no referencia `Presentation`: el binding entrega registros propios y `Game` los convierte.
- El binding se registra en `src/Content/BaseGameContent.cs` (montaje 004), no en SimCli ni en una lista propia. `ContentLoader` no se toca: deduce las tablas de presentación de los bindings.
- `BaseGameContent.Load` devuelve solo el `ContentSet`; los datos de presentación salen de `LoadedContent.Presentation`. La primera de las historias 006a, 006b, 015a y 015b que se haga añade en `BaseGameContent` la forma de entregarlos.
- Los tests que cargan la carpeta real con lista propia (`DataFolderTests`, `WorldTimeDataTests`) se ajustan si fallan por el archivo sin binding (son tests: no cuentan).
- El test que junta `Content` y `BindingValidator` va en `tests/Presentation.Tests/`, que es donde se unen los dos lados.
- 006a, 006b, 015a y 015b tocan `BaseGameContent.cs`: van en serie.
- `[PREGUNTA: aplicada la recomendada: solo los contextos Global y Cámara en esta tanda; las herramientas declaran los suyos en su épica]`

## Fuera de alcance
- Distribuciones de teclado (006b). Reasignación, mods, ayuda de controles (F12).

## Archivos
- data/game/controls/controls.jsonc
- data/game/controls/controls.schema.json
- src/Content/ControlsBinding.cs
- src/Content/BaseGameContent.cs
- tests/Presentation.Tests/Input/ControlsDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que carga los datos reales, escrito antes y en verde.
**Fallo inicial**: el test no compilaba: `ControlsData` y `BaseGameContent.Controls` no existían (commit 2565fd7c).
**Verde final**: ControlsDataTests (5) y las rápidas de la solución en verde (7865 + 1399); `dotnet format` limpio. Decisiones aplicadas: `[PREGUNTA: aplicada la recomendada: entradas de ratón «mouse_left/right/middle/wheel»; lista de entradas conocidas en datos; perfil `no_tool` solo con Global y Cámara hasta que Selección lo amplíe]`.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `controls.jsonc` y su esquema, `ControlsBinding.cs`, `BaseGameContent.cs`, `ControlsDataTests.cs`
Revisión del módulo en una pasada (r203), tras el filtro sin modelo. Batería citada: `production/informes/baterias/2026-12-16-bateria.md` (b12ea44a). TDD: test 2565fd7c antes que 3ff0b8dd.
1. La carga solo comprueba que la entrada existe (`src/Content/ControlsBinding.cs:91`); acción, contexto y conflictos los comprueba `BindingValidator`, que hoy no llama nadie en `src/`. La descripción del esquema da por hecho que sí. — Consecuencia: un conflicto de teclas o una acción mal escrita en `data/` no impide arrancar, en contra de la regla 16, en cuanto se conecten los controles sin esa llamada. — Propuesta: deuda (disparador: la historia que conecte los controles en `Game`, render 019: llamar a `BindingValidator.ThrowIfInvalid` al arrancar).
2. La conversión de `modifiers` y `gesture` a los tipos de `Presentation` solo existe en los tests, y dos veces (`ControlsDataTests.cs:88`, `KeyboardLayoutDataTests.cs:65`). — Consecuencia: los tests validan una conversión que no será la del juego; un error en la de `Game` no lo verían. — Propuesta: deuda (mismo disparador: una sola conversión en código de producción y los dos tests la usan).

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-003-catalogo-de-acciones-y-validacion.md, production/stories/render-del-terreno-y-camara/historia-004-resolutor-de-acciones.md y production/stories/montaje/historia-004-lista-unica-del-juego-base.md
- Desbloquea: historias 006b y 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: datos y controles sin parte visible; decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED WITH SUGGESTIONS
