# Historia 055: Los bancos de prueba salen de src

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H9)
> **Estado**: Bloqueada (decisión del usuario: proyecto o carpeta nueva)
> **Capa**: Presentación
> **Tipo**: Lógica (refactor)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `src/Game/Terrain/Trial/` y `DugTrialShapes.cs` son 1.205 líneas de pruebas de aspecto dentro del juego, con buena parte de los números sueltos. Ya rompieron una vez el build en Release (K2 de `hallazgos-abiertos.md`, cerrado el 2026-12-30).
**Qué hace**: los saca de `src/`.
**Especificación**: N/A · **ADR**: ADR-0011 (aprobado) · **Ensamblado**: Game y Presentation · **APIs de Godot**: las que ya usan

`[PREGUNTA: opción recomendada, sin aplicar]` Llevarlos a `tests/visual/`, que ya existe, compilados solo en Debug desde `Game.csproj`. Las otras opciones son un proyecto de Godot propio (más limpio, pero duplica la configuración) o borrarlos si el aspecto que probaban ya está aprobado (lo más simple).

## Criterios de aceptación
- [ ] CA-H055-1: no queda ningún archivo de prueba en `src/Game/Terrain/Trial/` ni `DugTrialShapes.cs` en Presentation.
- [ ] CA-H055-2: el juego compila en Debug y en Release sin avisos.
- [ ] CA-H055-3: si se conservan, las dos escenas se abren y dan la misma imagen que antes; la ficha dice cómo.

## Archivos
Contados sobre el código (2027-01-01), 4 de C# y 2 escenas que se mueven (`src/`):
- Game/Terrain/Trial/DitchWaterTrial.cs y .tscn
- Game/Terrain/Trial/DugTrial.cs, DugTrial.Gpu.cs y .tscn
- Presentation/View/DugTrialShapes.cs

Más el `.csproj`, según lo que se decida. Son movimientos: la decisión del usuario autoriza también pasar de 5.

## Fuera de alcance
Escribir pruebas de aspecto nuevas.

## Dependencias
Depende de: la decisión del usuario. Mejor después de 033 y 035, que tocan dos de estos archivos; si se decide borrarlos, antes, y esas dos historias encogen.

## Evidencias
**Exigido**: build en Debug y Release.
**Fallo inicial**: N/A (movimiento de archivos)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
