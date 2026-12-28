# Historia 044: Los controles se validan al arrancar

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista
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
- [ ] CA-H044-1 (CA-30): con dos acciones del mismo nivel y perfil en la misma tecla en `controls.jsonc`, `HostedGame.Create` falla antes de generar el valle y el mensaje nombra las dos acciones y la tecla.
- [ ] CA-H044-2 (CA-30b): lo mismo con una acción sin asignación ni botón o con una tecla desconocida; el mensaje nombra la acción.
- [ ] CA-H044-3 (CA-34c): las tablas de `data/` pasan la comprobación del arranque con QWERTY, AZERTY y QWERTZ.
- [ ] CA-H044-4: una distribución con una tecla física desconocida o con una letra en dos teclas impide arrancar y el error nombra `keyboard_layouts.jsonc` y la distribución.

## Archivos
- src/Game/ControlsBootstrap.cs (nuevo)
- src/Game/HostedGame.cs
- src/Presentation/Input/BindingValidator.cs
- Tests: tests/Presentation.Tests/Input/ControlsBootstrapTests.cs (nuevo), BindingValidatorTests.cs, Hosting/HostedGameTests.cs y Presentation.Tests.csproj (enlaza el archivo nuevo)

## Fuera de alcance
- Las acciones de mods en conflicto (CA-30c y CA-30d: aviso y sin tecla, no fallo de arranque). El juego todavía no carga mods; quien los cargue en `HostedGame` tiene que quitar esas asignaciones antes de esta comprobación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test antes que implementación.
**Fallo inicial**: (pendiente)
**Verde final**: (pendiente)

## Revisión de código
(pendiente)

## Dependencias
- Depende de: 003, 006a, 006b (Hechas) y 088d3b4 (en esta rama).
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
