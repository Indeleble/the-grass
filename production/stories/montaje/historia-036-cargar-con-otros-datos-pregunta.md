# Historia 036: Cargar una partida con otro `data/` pregunta (o rechaza) en vez de entrar sin aviso

> **Épica**: montaje · **Estado**: Lista · **Capa**: Base · **Tipo**: Integración · **Estimación**: S
> **Origen**: hallazgo M1 (medio) de `2026-12-19-montaje-guardado-revision-independiente.md` (r396): `ModSetCheck.AcceptData` (`src/Simulation/Saving/ModSetCheck.cs:76-86`) y `ILoadDecisions.EnterWithChangedData` (`ILoadDecisions.cs:13`) solo los llaman los tests; `SessionLoad.ModsRefusal` (`:119-137`) compara solo los mods; `SaveHeader.DataHash` no se lee en `Session`. La 027 lo dejó fuera de alcance sin abrir deuda.
> **Especificación**: `partida/guardado` y `opciones-y-mods` (regla 20) (aprobadas) · **ADR**: ADR-0012 D12, ADR-0029

## Criterios de aceptación
- [ ] CA-H036-1: en `ModsRefusal`, tras aceptar los mods, se llama a `ModSetCheck.AcceptData(file.Header, request.Content, report, decisions)`; con un hash de datos distinto y sin decisor, la carga se rechaza con un estado propio (`LoadStatus.DataDiffers`, o `ModsDiffer` con un aviso nuevo) y no cambia nada.
- [ ] CA-H036-2: con un decisor que responde «sí» (`EnterWithChangedData`), la carga entra; con «no», se rechaza.
- [ ] CA-H036-3: test primero: guardado con `DataHash = "x"` y contenido con otro hash, sin decisor, da rechazo; con un «sí», carga; con el mismo hash de datos nada cambia (el hash del estado al cargar es el de siempre).
- [ ] CA-H036-4: el identificador del estado y del aviso, en inglés británico, y el texto de jugador en `data/locale/en` y `/es` (ADR-0027), no en el código.

## Archivos
Producción: 3 (`SessionLoad.cs`, `LoadResult.cs`, y el aviso en `data/locale` si hace falta); test en `SessionLoadModsTests.cs`. Recontar contra `main`.

## Dependencias
Depende de: 014 (guardado-y-carga, hecha), montaje 027 (hecha). Registro: `hallazgos-abiertos.md` (r396).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: la carga rechaza o acepta; el hash del estado no cambia)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
