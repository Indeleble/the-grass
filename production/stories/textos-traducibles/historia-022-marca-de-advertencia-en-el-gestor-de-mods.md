# Historia 022: Marca de advertencia de textos en el gestor de mods

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: **Bloqueada** — `pantallas.md` de `interfaz/idioma-y-textos` (§2) está en `borrador` y la épica de `partida/opciones-y-mods` (gestor de mods y su lista) aún no existe
> **Capa**: Presentación (`Game`)
> **Tipo**: UI
> **Estimación**: S
> **Rama**: historia/textos-traducibles-022-marca-de-advertencia-en-el-gestor-de-mods
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), regla 14 y «Requisitos de interfaz»; `partida/opciones-y-mods`, regla 22 (aprobada); `pantallas.md` §2 (**borrador, no aprobado**)
**Pruebas**: `pruebas.md`, CA-09 (parte de captura), CA-10 y CA-33 (lo que ve el jugador)
**Requisitos**: TR-idioma-003, TR-idioma-004
**ADR**: ADR-0027 (aprobado), D8, D9; ADR-0021 (aprobado), D4 y D9
**Resumen del ADR**: los fallos de textos de un mod se muestran en el gestor de mods con una marca de advertencia y el detalle al pasar el cursor; en la partida se usa el texto de respaldo, sin diálogos.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Game (`src/Game/UI/`)
**APIs de Godot**: `Control`, descripción emergente
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el detalle sale de `ModTextReport` (historia 016); el texto de la marca y del título son claves.
- Prohibido: diálogos que interrumpan; traducir los mensajes técnicos del detalle (van en inglés fijo, CA-25).
- Límite: sin impacto en la simulación.

## Criterios de aceptación
- [ ] CA-09 (captura): GIVEN un mod que cambia el nombre de un recurso sin repetir su género WHEN se abre el gestor de mods THEN la fila del mod muestra una marca de advertencia y el detalle (género heredado) al pasar el cursor; captura revisada por el usuario.
- [ ] CA-10 / CA-33 (pantalla): GIVEN un mod con una entrada descartada, un archivo mal formado o un ciclo de respaldo WHEN se abre el gestor THEN la fila muestra advertencia (descartada) o error (archivo mal formado, ciclo) con el detalle por entrada; en la partida no sale ningún diálogo.
- [ ] Navegación: la marca y su detalle son accesibles con teclado y mando (foco muestra el detalle).
- [ ] Pseudoidioma: la fila pasa la comprobación y la captura de la historia 020.

## Condiciones de desbloqueo
- `pantallas.md` de `interfaz/idioma-y-textos` pasa a `aprobado`.
- Existe la épica de `partida/opciones-y-mods` con el gestor de mods y su lista de filas.
- La lógica ya está en la historia 016, que no espera.

## Archivos
- src/Game/UI/Mods/ModTextWarningMark.cs
- src/Game/UI/Mods/ModTextWarningMark.tscn
- tests/Presentation.Tests/Text/ModTextWarningBindingTests.cs

## Casos de prueba
N/A — historia bloqueada; se completa al desbloquearla.

## Evidencias
**Tipo**: UI · **Exigido**:
- UI: captura con godot-mcp-runtime revisada por el usuario; navegación con teclado y mando.
**Fallo inicial** (lo rellena /dev-story): —
**Verde final** (lo rellena /dev-story): —

## Dependencias
- Depende de: `historia-016-advertencias-de-textos-por-mod.md`, `historia-020-game-pseudoidioma-y-nombre-recortable.md`, y las dos condiciones de desbloqueo
- Desbloquea: —

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
