# Revisión previa de `sesion/r942-142c` (herramientas 142c: el diálogo de descartar de Terreno se cierra si vuelve un plano)

Fecha: 2026-12-27 · Sesión: r943-previa-r942 (solo lectura) · Alcance: `git diff main...sesion/r942-142c`, `5c4f43fa5` y `6e4592c23`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-27): `bc34e71ba` sustituye las cuatro copias por `Unconditioned`; 1446 pruebas de lo tocado según la sesión; sin jugar. Aprobada.

El comportamiento es correcto y cumple los dos criterios. Lo único abierto es una limpieza menor, anterior a la rama, en el archivo que toca. Hallazgo y deuda son lo mismo.

## Filtro sin modelo
- `comprobar-deuda.ps1 -Rama`: nada abierto. `git merge-tree` con `main`: sin conflictos.
- `comprobar-historia.ps1 -Rama`: solo avisa de que falta un commit `test(...)` antes del `feat`. No se exige (`Game` no tiene proyecto de tests), pero `integrar.ps1` necesitará `-SinEvidencias`.
- No se ha compilado, probado ni jugado (lo pide el encargo): el verde final y la partida son los que anota la ficha.

## Hallazgo

### m1 · menor · `TerrainToolNode` conserva su copia de «siempre se cumple» · ABIERTO
- **Dónde.** `src/Game/Tools/TerrainToolNode.cs:343` (`AlwaysMet`), usada en `:28` y `:242`.
- **Qué pasa.** La 150, ya en `main`, creó `src/Presentation/Input/Unconditioned.cs`, que hace lo mismo. No falla nada en el juego: es duplicación en un archivo tocado, y la regla «todo lo solucionable» la pide en la rama.
- **Arreglo.** La rama salió antes de la 150: la principal autoriza `git merge main`. Después, `Unconditioned` pasa a `public` (hoy es `internal`) y sustituye a `AlwaysMet`. Commit `refactor(...)`; cabe en la vía corta. Hay que reclamar `Unconditioned.cs`. Las otras tres copias (`RoadEditNode.cs:231`, `CameraActions.cs:129`, `CameraNode.cs:232`) no son de esta rama; cambiarlas a la vez serían 5 archivos en total.

## Comprobado y sin hallazgo
- **CA-1.** El plano rechazado vuelve en `Feed.Frame` (`PollConfirmation` → `Plan.Return`, que sube `Version`), y `DropStaleDiscard` va después, en el mismo fotograma. No queda un fotograma en el que aceptar descarte lo que acaba de volver. `CloseDiscard` cierra sin emitir `DiscardConfirmed`.
- **CA-2.** `ToolPlan.Version` solo sube con cambios del plano; una respuesta de la vista previa no la toca.
- **Diálogo compartido.** Solo cierra con Terreno abierto, y `CloseDiscard` no toca el de borrar. La versión se apunta también con Terreno cerrado, así que abrirlo después no cierra nada. Que el diálogo de Caminos siga abierto no se ha jugado, pero se sigue del código.
- **Arranque.** `_planVersion` y `ToolPlan.Version` empiezan en 0: no hay cierre falso.
- **Coherencia y coste.** Misma regla que `RoadToolSession.DropStaleDiscard`; una comparación de enteros por fotograma, sin reservas.

## Capturas
- `01` y `03` muestran el diálogo abierto; `02`, el plano con los dos trazos, el aviso «Rechazado» y ningún diálogo. Concuerdan con la ficha, que ya explica que el diálogo de `01` no es el mismo que se cierra antes de `02`.
- **Ninguna merece enseñarse al usuario por su aspecto**: no hay nada visual nuevo, y un cierre automático no se aprecia en una imagen fija. Si hace falta una para el visto bueno de la ficha, la `02`.

## Para la principal
- El worktree `r942-142c` tiene archivos sin seguimiento generados por Godot (`*.cs.uid`, `src/Game/.gitignore`, un `.import`). `integrar.ps1` parará hasta que se retiren.
- En la épica, la 142c sigue como `Lista`.
