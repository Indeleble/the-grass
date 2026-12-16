# Historia 006b: Distribuciones de teclado en datos

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-006b-distribuciones-de-teclado
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permiso de la carpeta `data/game/controls/` (historia 006a).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), regla 20
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-34c sobre los datos reales
**Requisitos**: TR-camara-003
**ADR**: ADR-0011 (estado: aprobado); ADR-0007 (estado: aprobado), punto 11; ADR-0026; ADR-0029 (estado: aprobado), D1
**Resumen del ADR**: datos de presentación validados al arrancar, registrados en la lista única y fuera del hash.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Content (y `data/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esquema y IDs estables en inglés.
- Prohibido: tablas de distribución en el código.
- Límite: si la base falla, el juego no arranca.

## Criterios de aceptación
- [x] Las tablas tecla física → letra de QWERTY, AZERTY y QWERTZ están en datos y cumplen su esquema.
- [x] CA-34c: la asignación de la 006a pasa `BindingValidator` con las tres distribuciones.
- [x] La tabla se registra como datos de presentación y no cambia el hash de `data/`.

## Notas de implementación
- Como en la 006a: binding en `BaseGameContent.cs`, `Content` sin referencia a `Presentation`.
- La parte de CA-34c sobre la tecla física 1 en AZERTY ya la cubre el resolutor (historia 004); aquí se comprueba que la asignación real la declara por posición.

## Fuera de alcance
- Detectar la distribución del sistema (historia 018) y la ayuda de controles.

## Archivos
- data/game/controls/keyboard_layouts.jsonc
- data/game/controls/keyboard_layouts.schema.json
- src/Content/KeyboardLayoutBinding.cs
- src/Content/BaseGameContent.cs
- tests/Presentation.Tests/Input/KeyboardLayoutDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que carga los datos reales, escrito antes y en verde.
**Fallo inicial**: commit `6caf1d03` (test con esqueleto): `KeyboardLayoutDataTests` en rojo porque `BaseGameContent.KeyboardLayouts` y los datos no existían aún.
**Verde final**: commit `2fefa70a`. Rápidas: Presentation 1422 y Simulation 7971 en verde. Lentas: Content 371 y Session 14 en verde; SimCli 27 (20 min 47 s) en verde. Desviación: sin `/soak-test` (no cambia la simulación). Sin cambios en `SingleCompositionRootTests`: no hizo falta. Los criterios quedan cumplidos; CA-34c pasa con las tres distribuciones.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `keyboard_layouts.jsonc` y su esquema, `KeyboardLayoutBinding.cs`, `BaseGameContent.cs`, `KeyboardLayoutDataTests.cs`
Revisión del módulo en una pasada (r203), tras el filtro sin modelo. Batería citada: `production/informes/baterias/2026-12-16-bateria.md` (b12ea44a). TDD: test 6caf1d03 antes que 2fefa70a.
1. Las teclas físicas de una distribución no se cruzan con `inputs` de `controls.jsonc` (el esquema admite cualquier `^[A-Za-z0-9]+$`, `keyboard_layouts.schema.json:27`), y que cada letra salga en una sola tecla solo lo comprueba el test sobre los datos base; `BindingValidator.cs:92` se queda con la primera sin avisar. — Consecuencia: en una distribución nueva o de un mod, una errata (`KyeW`) o una letra repetida carga sin error y la acción por letra cae en otra tecla. — Propuesta: deuda (disparador: la primera asignación por letra o la primera distribución de un mod).

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-006a-controles-en-datos.md
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no cambia la simulación)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: solo datos)
- [x] /revisar-codigo aprobado (revisión propia: sin hallazgos; `dotnet format` limpio).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: datos y controles sin parte visible; decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED WITH SUGGESTIONS
