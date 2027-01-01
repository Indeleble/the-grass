# Historia 044: Los controles se validan al arrancar

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1047-088d3b3
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-28

## Contexto
La 003 hizo `BindingValidator`, pero el juego no lo llama: solo lo pasan los tests (deuda 1 de `production/informes/revisiones/previa-r1047-088d3b3.md`). Con dos acciones del mismo nivel en la misma tecla, el juego arranca y una no responde, sin aviso. La 088d3b4 trae además las primeras asignaciones por letra, así que una distribución mal escrita ya tiene consecuencia.

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md`, reglas 16 y 20 y casos límite
**Requisitos**: TR-camara-003
**ADR**: ADR-0011 (estado: aprobado), ADR-0007 (estado: aprobado)
**Ensamblado**: Game y Presentation

## Criterios de aceptación
- [x] CA-H044-1 (CA-30): con dos acciones del mismo nivel y perfil en la misma tecla en `controls.jsonc`, `HostedGame.Create` falla antes de generar el valle y el mensaje nombra las dos acciones y la tecla.
- [x] CA-H044-2 (CA-30b): lo mismo con una acción sin asignación ni botón o con una tecla desconocida; el mensaje nombra la acción.
- [x] CA-H044-3 (CA-34c): las tablas de `data/` pasan la comprobación del arranque con QWERTY, AZERTY y QWERTZ.
- [x] CA-H044-4: una distribución con una tecla física desconocida o con una letra en dos teclas impide arrancar y el error nombra `keyboard_layouts.jsonc` y la distribución.

## Archivos
- src/Game/ControlsBootstrap.cs (nuevo)
- src/Game/HostedGame.cs
- src/Presentation/Input/BindingValidator.cs
- src/Content/ControlsBinding.cs
- Tests: tests/Presentation.Tests/Input/ControlsBootstrapTests.cs (nuevo), BindingValidatorTests.cs, ControlsDataTests.cs y Presentation.Tests.csproj (enlaza el archivo nuevo)

## Fuera de alcance
- Las acciones de mods en conflicto (CA-30c y CA-30d: aviso y sin tecla, no fallo de arranque). El juego todavía no carga mods; quien los cargue en `HostedGame` tiene que quitar esas asignaciones antes de esta comprobación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test antes que implementación.
**Fallo inicial** (con `ControlsBootstrap.Validate` vacío, commit `006fc4cfa`): 6 tests en rojo. Por ejemplo, `Create_TwoActionsOfALevelOnOneKey_FailsNamingBothActionsAndTheKey`: `Assert.Throws() Failure: No exception was thrown · Expected: ContentLoadException`; y `Validate_ALetterOnTwoPhysicalKeys_NamesTheLayoutAndBothKeys`: `Assert.Single() Failure: The collection was empty`. El caso de la tecla desconocida de `controls.jsonc` ya pasaba: lo rechaza la carga.
**Verde final** (sobre `cc95a6845`): rápidas, Presentation 3373 de 3373 y Simulation 11052 con 1 omitida. Lentas en Release: `Content` 381, `Presentation.Tests/Hosting` 9, `Session` 36 y `SimCli` 27. SimCli con río, semilla 1: día 1 12:00 `d0dd847bbbbb5eac`, el esperado.

`Validate_APhysicalKeyThatIsNotAnInput_NamesTheLayoutAndTheKey` se corrigió en el commit de la implementación: su distribución de prueba no tenía la «z» de `undo` y daba un segundo fallo correcto.

## Revisión de código
Fecha: 2026-12-28 · Autorrevisión; la independiente es el repaso de `previa-r1047-088d3b3.md` · Archivos: ControlsBootstrap, HostedGame, BindingValidator
La regla sigue en `Presentation` (`BindingValidator`); `Game` solo convierte los datos y reparte cada fallo a su archivo. TDD: `006fc4cfa` (test) antes de `dbbfed5de`. `CameraNode` y `ValleyTools` siguen convirtiendo los controles por su cuenta, como antes.

## Dependencias
- Depende de: 003, 006a, 006b (Hechas) y 088d3b4 (en esta rama).
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: capturas dadas por buenas sin verlas; decisiones menores sin recopilar
