# Historia 013: Mover `Ratio` a `ModApi`

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-numeros-013
> **Versión del manifiesto**: 2026-12-03d
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09
**Requisitos**: TR-determinismo-004
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D1; ADR-0004 (estado: aprobado)
**Resumen del ADR**: los tipos numéricos exactos viven en `TheGrass.ModApi`, espacio de nombres `TheGrass.ModApi.Numerics`; `Simulation` los usa desde ahí y hay una sola implementación.
**Versión del ADR**: ADR-0021 2026-12-03; ADR-0004 2026-11-30
**Ensamblado**: ModApi (y Simulation, que pierde el tipo)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ModApi` solo la BCL; aloja `TheGrass.ModApi.Numerics`, una sola implementación, la que usa `Simulation`; mismas prohibiciones numéricas y de azar que `Simulation`. Versión semántica en `ModApiInfo.Version` y lista dorada de la superficie pública (la lista es de la historia 011).
- Prohibido: duplicar el tipo en `Simulation`; referenciar desde `ModApi` Godot, `Simulation`, `Content`, `Presentation` o `Game`; `float`; paquetes externos.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-N013-1: GIVEN la solución después del cambio THEN `Ratio` existe solo en `TheGrass.ModApi.Numerics`, en `src/ModApi/Numerics/`, y no queda ningún tipo `Ratio` en `Simulation`. — build sin warnings; búsqueda de `Ratio` en `src/Simulation/**/*.cs` sin resultados.
- [x] CA-N013-2 (sin cambio de comportamiento): los tests de la historia 001 pasan sin cambiar ningún caso ni valor esperado; solo cambia el `using`. — `RatioTests`; el diff del commit `1b9d040` en ese archivo es solo el `using`.
- [x] CA-N013-3: `ModApi` compila sin referencias a otros ensamblados del juego y el test de arquitectura sigue en verde. — `ModApi.csproj` sin referencias; `ReferenciasProhibidasTests`.
- [x] Rendimiento: sin impacto esperado — mismo tipo en otro ensamblado.

## Notas de implementación
- Commit propio de refactor (`CLAUDE.md`), sin ningún otro cambio. La clase y sus miembros quedan igual.
- Al ser un refactor no hay test nuevo en rojo: la evidencia es la suite en verde antes y después.
- Los tests se quedan en `tests/Simulation.Tests/Numerics/` (ADR-0021 «Migración»).
- `default(Ratio)` es de la historia 012, que va después.

## Fuera de alcance
- Cualquier cambio de la API de `Ratio`. La lista dorada de la superficie (historia 011).

## Archivos
- src/Simulation/Numerics/Ratio.cs (se borra)
- src/ModApi/Numerics/Ratio.cs (el mismo contenido, namespace nuevo)
- tests/Simulation.Tests/Numerics/RatioTests.cs (`using`)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica (refactor) · **Exigido**: tests de la historia 001 en verde antes y después del movimiento.
**Fallo inicial**: no aplica (refactor sin cambio de comportamiento; no hay fase roja, decisión del usuario del 2026-12-04).
**Verde antes del movimiento** (sobre `f2f3871`): `dotnet build` 0 advertencias, 0 errores · `dotnet test tests/Simulation.Tests` 22 superados, 0 con error, 0 omitidos · `dotnet format --verify-no-changes` sin cambios.
**Verde final** (commit `1b9d040`): `dotnet build --no-incremental` 0 advertencias, 0 errores · `dotnet test tests/Simulation.Tests` 22 superados, 0 con error, 0 omitidos · `dotnet format --verify-no-changes` sin cambios.
**Soak**: no ejecutado; el comportamiento no cambia y `tools/SimCli` todavía no existe.

## Desviaciones
- `/story-readiness` no consta como ejecutado antes de implementar.
- Implementada por la propia sesión, sin `godot-csharp-specialist` (`.claude/rules/sesiones.md`, «Sin subagentes por defecto»).
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-03d, con sus reglas (decisión del usuario, 2026-12-04).
- La regla de `ModApiInfo.Version` y lista dorada de la superficie pública no se aplica aquí: la lista es de la historia 011 (fuera de alcance).
- `Simulation` no usa todavía `Ratio` fuera del propio tipo, así que no se añade referencia de `Simulation` a `ModApi`; la necesitará la primera historia que lo use desde `Simulation`.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md (Hecha e integrada en main el 2026-12-04)
- Condición previa: permiso del usuario para la carpeta nueva `src/ModApi/Numerics/`. `/dev-story` lo pide antes de escribir.
- Va antes que: production/stories/numeros-exactos/historia-012-ratio-default-cero.md
- Desbloquea: historias 012, 002 y 007 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 3 de 3, más el de rendimiento (aplazados: ninguno) · **Desviaciones**: soak no ejecutado porque `tools/SimCli` todavía no existe (aceptada por el usuario, 2026-12-04: hasta que exista, las historias que cambian `Simulation` se cierran sin soak); sin fase roja ni commit `test(…)` previo por ser un refactor (decisión del usuario, 2026-12-04); las anotadas en «Desviaciones» · **Evidencias**: sobre `6376200`, `dotnet build --no-incremental` 0 advertencias y 0 errores, `dotnet test tests/Simulation.Tests` 22 de 22, `dotnet format --verify-no-changes` sin cambios; refactor en commit propio (`1b9d040`); sin soak ni capturas.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (2026-12-04), sin cambios obligatorios · **Captura revisada por**: N/A
**Sugerencias de la revisión**:
- Automatizar el test de que `ModApi` no referencia `Simulation`, `Content`, `Presentation` ni `Game`: pasa a la historia numeros-exactos 011 (la anota allí la sesión principal). Hoy `ReferenciasProhibidasTests` solo automatiza la prohibición de Godot; el resto de CA-N013-3 se comprueba en `ModApi.csproj`, que no tiene referencias.
- La primera historia que use `Ratio` desde `Simulation` añade la `ProjectReference` de `Simulation` a `ModApi`.

## Decisiones fuera del diseño
- ninguna
