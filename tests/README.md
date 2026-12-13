# Tests

## Cómo se ejecutan

- Todo (lo que se exige antes de dar algo por hecho): `dotnet test TheGrass.sln`
- Solo simulación: `dotnet test tests/Simulation.Tests`
- Solo presentación: `dotnet test tests/Presentation.Tests`
- Sin las lentas: `dotnet test TheGrass.sln --filter "Category!=Slow"`. Las que tardan más de unos 10 s llevan `[Trait("Category", "Slow")]`; quién pasa qué está en `.claude/rules/sesiones.md`.

Antes de dar algo por hecho: build sin warnings, `dotnet format --verify-no-changes` y tests en verde. "0 tests ejecutados" no es un verde.

## Dónde va cada test

Los tipos son los de la plantilla de historia de `/create-stories`.

| Tipo | Evidencia | Dónde |
|---|---|---|
| Lógica | test unitario xUnit, en verde | `tests/Simulation.Tests/<Sistema>/` |
| Integración | test de integración o soak | `tests/Simulation.Tests/<Sistema>/`, `/soak-test` |
| Datos | validación de `data/` al arrancar y `/smoke-check` | `tests/Simulation.Tests/Content/` |
| Visual / UI | captura con godot-mcp-runtime revisada por el usuario | anotada en la historia |

`tests/Simulation.Tests/Architecture/` vigila las reglas de `CLAUDE.md` (por ejemplo, que `Simulation` y `ModApi` no referencian Godot). No pertenece a ninguna historia.

## Convenciones

- Clase `<Clase>Tests`, método `<Escenario>_<ResultadoEsperado>`.
- Un test falla por una sola razón.
- Semilla fija en todo test de simulación. Sin tiempo real ni red.
- Un bug confirmado se reproduce primero con un test que falla.
- Un test intermitente no se borra: se pone en cuarentena y se anota en `tests/suite-de-regresion.md`.

## Pendiente

- Tests de `src/Game` con gdUnit4: se montan con la primera historia que tenga lógica no visual en `src/Game` (`/test-setup force`).
- CI: no hay remoto git.
- Rutas críticas para `/smoke-check`: `tests/smoke/rutas-criticas.md`.
