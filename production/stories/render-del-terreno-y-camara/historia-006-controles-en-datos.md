# Historia 006: Asignación por defecto y distribuciones de teclado en datos

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (pide permiso)
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-006-controles-en-datos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permiso del usuario para la carpeta `data/game/controls/`.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 15, 16, 19 y 20
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-29, CA-29b, CA-34c sobre los datos reales
**Requisitos**: TR-camara-003
**ADR**: ADR-0011 (estado: aprobado); ADR-0026 (identificadores en inglés)
**Resumen del ADR**: los datos se validan al arrancar y se convierten a estructuras tipadas que `Game` entrega a `Presentation`.
**Versión del ADR**: ADR-0011 (ver cabecera del ADR)
**Ensamblado**: Content (y `data/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esquema y IDs estables en inglés; los nombres visibles van en `data/locale/`.
- Prohibido: texto que ve el jugador dentro del archivo de controles.
- Límite: si la base falla, el juego no arranca.

## Criterios de aceptación
- [ ] GIVEN los datos del repositorio THEN cumplen su esquema y pasan `BindingValidator` en las tres distribuciones.
- [ ] Están las acciones de Global (menos las de capas, lista de colonos y herramientas nuevas, que añade su sistema) y de Cámara de la regla 19, con las teclas de la tabla.
- [ ] Las tablas tecla física → letra de QWERTY, AZERTY y QWERTZ están en datos.
- [ ] GIVEN un dato con una tecla desconocida THEN la carga falla nombrando archivo y acción.

## Notas de implementación
- `Content` no referencia `Presentation`: el binding entrega registros propios y `Game` los convierte.
- `[PREGUNTA: aplicada la recomendada: solo los contextos Global y Cámara en esta tanda; las herramientas declaran los suyos en su épica]`

## Fuera de alcance
- Reasignación, mods, ayuda de controles (F12).

## Archivos
- data/game/controls/controls.jsonc
- data/game/controls/controls.schema.json
- data/game/controls/keyboard_layouts.jsonc
- data/game/controls/keyboard_layouts.schema.json
- src/Content/ControlsBinding.cs
- tests/Simulation.Tests/Content/ControlsDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que carga los datos reales, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-003-catalogo-de-acciones-y-validacion.md y production/stories/render-del-terreno-y-camara/historia-004-resolutor-de-acciones.md
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
