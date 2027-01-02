# Historia 026: Los parámetros del guardado, en `data/`

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (permiso del usuario para la carpeta nueva `data/game/saves/`; archivos contados el 2027-01-02)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), «Parámetros»
**Pruebas**: `pruebas.md` de la misma carpeta: CA-37 (segunda parte)
**ADR**: ADR-0007 (aprobado), decisión 11 (datos de presentación, fuera del hash) · **Ensamblado**: Content · **APIs de Godot**: ninguna
**Modelo a seguir**: `data/game/recording/` y `src/Content/RecordingBinding.cs`.

## Criterios de aceptación
- [ ] CA-H026g-1: los seis parámetros de la especificación están en `data/` con sus valores iniciales y su rango en el esquema, con claves en inglés.
- [ ] CA-H026g-2: un valor fuera de rango impide arrancar y el error nombra el parámetro.
- [ ] CA-H026g-3: son datos de presentación: el hash de `data/` no cambia.
- [ ] CA-H026g-4: `BaseGameContent` los entrega al juego ya tipados.

## Archivos
Contados sobre el código (2027-01-02), 4 de producción:
- data/game/saves/saves.jsonc (nuevo)
- data/game/saves/saves.schema.json (nuevo)
- src/Content/SavesBinding.cs (nuevo)
- src/Content/BaseGameContent.cs

Tests: `tests/Simulation.Tests/Content/SavesBindingTests.cs` (nuevo).

## Dependencias
- Depende de: el permiso. Comparte `BaseGameContent.cs` con la 023: en serie.
- Desbloquea: 027.

## Evidencias
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no entra en el hash)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
