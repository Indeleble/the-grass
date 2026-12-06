# Historia 021: Fila «Idioma» y Restablecer en Opciones

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: **Bloqueada** — `pantallas.md` de `interfaz/idioma-y-textos` está en `borrador` (el ux-designer trabaja en él) y la épica de `partida/opciones-y-mods` (pantalla de Opciones y archivo de ajustes del jugador) aún no existe
> **Capa**: Presentación (`Game`)
> **Tipo**: UI
> **Estimación**: M
> **Rama**: historia/textos-traducibles-021-fila-idioma-y-restablecer
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), regla 2, «Requisitos de interfaz»; `partida/opciones-y-mods`, reglas 5 y 27 (aprobada); `pantallas.md` §1 (**borrador, no aprobado**)
**Pruebas**: `pruebas.md`, CA-01 (captura), CA-30, CA-32 (pantalla)
**Requisitos**: TR-idioma-002, TR-idioma-003
**ADR**: ADR-0027 (aprobado), D3
**Resumen del ADR**: el idioma es un ajuste del jugador, por instalación; el cambio es inmediato y se guarda en el archivo de ajustes.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Game (`src/Game/UI/`)
**APIs de Godot**: `OptionButton` o el control que fije `pantallas.md`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la fila usa las claves de la especificación (`ui.options.game.language.label`, `.tooltip`, `ui.options.game.reset`); navegable por teclado y mando.
- Prohibido: literales de texto; guardar el idioma en la partida.
- Límite: el cambio de idioma de la fila no pasa por la simulación.

## Criterios de aceptación
- [ ] CA-01: GIVEN `en` y `es` instalados y un mod con un tercero WHEN se abre Opciones → Juego THEN el selector lista los tres, cada uno con el nombre de su archivo de idioma; captura revisada por el usuario.
- [ ] CA-30: GIVEN la fila «Idioma» WHEN se recorre con teclado y mando THEN se puede elegir sin ratón; captura/ejecución con `simulate_input`.
- [ ] CA-32 (pantalla): GIVEN un idioma distinto del por defecto WHEN se pulsa Restablecer en Opciones → Juego (con la confirmación de `opciones-y-mods` regla 5) THEN el idioma vuelve al de la regla 3 y el ajuste guardado se borra; el cambio es inmediato.
- [ ] Pseudoidioma: la pantalla pasa la comprobación y la captura de la historia 020.

## Condiciones de desbloqueo
- `pantallas.md` de `interfaz/idioma-y-textos` pasa a `aprobado` (el ux-designer lo cierra y el usuario lo aprueba).
- Existe la épica de `partida/opciones-y-mods` con la pantalla de Opciones y el archivo de ajustes del jugador (el puerto `ILanguageSettingStore` de la historia 014 se implementa allí).
- La lógica que necesita (lista de idiomas, elección y Restablecer) ya está en la historia 014, que no espera.

## Notas de implementación
- Esta historia no se puede estimar con precisión hasta que exista `pantallas.md` aprobado; M es provisional.

## Archivos
- src/Game/UI/Options/LanguageRow.cs
- src/Game/UI/Options/LanguageRow.tscn
- tests/Presentation.Tests/Text/LanguageRowBindingTests.cs

## Casos de prueba
N/A — historia bloqueada; se completa al desbloquearla.

## Evidencias
**Tipo**: UI · **Exigido**:
- UI: captura con godot-mcp-runtime revisada por el usuario; navegación por teclado y mando con `simulate_input`.
**Fallo inicial** (lo rellena /dev-story): —
**Verde final** (lo rellena /dev-story): —

## Dependencias
- Depende de: `historia-014-eleccion-de-idioma.md`, `historia-018-game-entrega-al-motor-y-refresco.md`, `historia-020-game-pseudoidioma-y-nombre-recortable.md`, y las dos condiciones de desbloqueo
- Desbloquea: —

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
