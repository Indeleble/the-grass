---
titulo: Revisión independiente previa de r408-montaje-036
sistema: partida/guardado
estado: borrador
fecha: 2026-12-19
relacionados:
  - production/stories/montaje/historia-036-cargar-con-otros-datos-pregunta.md
  - production/informes/revisiones/2026-12-19-montaje-guardado-revision-independiente.md
---

# Revisión previa de `sesion/r408-montaje-036` (montaje 036)

Revisor: sesión r410-previa-r408 (Opus, solo lectura); repaso: r412-repaso-r408. Diff `main...sesion/r408-montaje-036`: 5 commits (88082ded..edb0239f); producción 2 archivos (`SessionLoad.cs`, `LoadResult.cs`), tests 2, ficha 1. Origen: M1 de `2026-12-19-montaje-guardado-revision-independiente.md`.

## Filtro sin modelo
- `comprobar-premisas.ps1 -Ruta src/Simulation/Session` y `-Ruta src/Simulation/Saving`: sin hallazgos. Se pasó sobre `main` (el worktree del revisor); las 20 líneas nuevas de la rama se leyeron con `git show` y no traen Godot, reloj, azar ni `GetHashCode`.
- Batería: se toma el verde de la ficha (rápida 8752/0 tras el arreglo; lentas `Session` 30/30). Sin compilar ni pasar tests.

## Lo comprobado
1. **Orden y seguridad.** `ModsRefusal` (`SessionLoad.cs:134-139`) llama a `AcceptData` solo tras aceptar los mods y antes de filtrar `request.Mods`; sin decisor usa `RefusesEverything` (`:146-153`). La negativa sale del callback `refusal` de `WorldLoader.Load` (`WorldLoader.cs:32`), que corre **antes** de `newWorld`: no se construye `GameSession`, no se inician mods y no se toca la partida en curso. Con el mismo hash, `AcceptData` devuelve `true` sin preguntar y `request` queda como antes: el estado cargado y su hash no cambian (lo vigila `WorldLoader.Import`, que daría `Damaged` si difiriera). Un mod con `VersionChanged`/`ContentChanged` ya aceptado no vuelve a preguntar por los datos (`ModSetCheck.cs:80-85`), como pide la regla 20.
2. **Llamadores.** Grep de `SessionLoad.Load(`: solo tests (13 llamadas en `tests/Simulation.Tests/Session`). Ni `tools/SimCli` ni `src/Game` cargan partidas hoy, así que ningún anfitrión real encuentra un rechazo mudo. Todas las llamadas de test usan `SessionContinuityTests.SaveFile`, que escribe `DataHash = SessionFixture.Content.Hash`; las únicas que cargan con otro `data/` a propósito son las de `SessionLoadTimeTests` (arregladas). Batería en verde según la ficha.
3. **`LoadStatus.DataDiffers`.** Inglés británico correcto y paralelo a `ModsDiffer`. El glosario de identificadores recoge IDs de texto de `data/` y de especificaciones, no miembros de enums de C# (no lista `ModsDiffer`, `Damaged` ni `MissingContent`): no hace falta proponerlo. Si la interfaz le da clave de idioma, esa clave sí irá al glosario.
4. **CA-H036-4.** Cierto: `data/locale/{en,es}` solo tiene `language`, `lifecycle`, `needs`, `time` y `tools`; ningún estado de carga tiene texto allí. Aceptable que el texto lo ponga la interfaz (CA-57 de `opciones-y-mods` es de captura y VS). Pero no queda anotado fuera de la ficha (ver m2).
5. **Tests.** Los tres nuevos son reales: sin decisor → `DataDiffers`, `Session` y `World` nulos; «sí» → `Loaded`; «no» → `DataDiffers`; mismo hash → `Loaded` y `DataAsked == 0`. El commit `test` (88082ded) lleva solo la firma (`LoadStatus.DataDiffers`) y el fallo inicial es de aserción (`Expected: DataDiffers, Actual: Loaded`). El de «mismo hash» no tuvo fallo inicial (guarda de regresión; la ficha no lo dice fallido, correcto). El arreglo de `SessionLoadTimeTests.cs` (b43ca01a, `test(...)` aparte) solo pasa un decisor que dice «sí» a los datos y «no» a los mods: los mods no difieren en esas pruebas, CA-MON028-1/2/3 siguen probando lo mismo y las de reloj dañado rechazan antes de llegar a los datos.
6. **Forma y ficha.** 2 archivos de producción; nombres claros; comentario del porqué en `RefusesEverything` y en el helper de test. Un solo **Verde final**, honesto sobre los 3 fallos intermedios. Las lentas `Session` 30/30 se pasaron después del `feat` (único cambio de producción); lo posterior solo toca un test rápido: aceptable. Soak N/A bien razonado (la carga con el mismo hash no cambia el estado).

## Hallazgos

### m1 · menor · `src/Simulation/Session/SessionLoad.cs:32`
El `<param name="decisions">` sigue diciendo «What the player chooses if the mods differ; without it any difference refuses». Ahora el decisor también decide si se entra con otro `data/`.
- **Escenario:** quien escriba el anfitrión de carga lee la firma, cree que el decisor solo hace falta con mods y llama sin él: cada actualización de `data/` rechaza sus partidas con `DataDiffers`.
- **Arreglo:** documentación: «…if the mods or the hash of `data/` differ; without it any difference refuses.» Sin test (solo comentario).

### m2 · menor · `production/stories/montaje/historia-036-cargar-con-otros-datos-pregunta.md` (Decisiones aplicadas)
El texto de jugador de `DataDiffers` (CA-H036-4, y en general el aviso de la regla 20 y CA-56/57) se deja «para la historia de interfaz de la carga», pero esa historia no existe: no hay ficha, épica, deuda ni fila en `hallazgos-abiertos.md` que lo recoja. Tampoco que el anfitrión debe pasar un decisor (sin él, rechaza).
- **Escenario:** se monta la carga en `Game` o en SimCli sin decisor ni texto; el jugador con un `data/` actualizado ve un rechazo sin frase o con el detalle técnico.
- **Arreglo:** en la ficha, un `**Pendiente (para la principal)**` que nombre ambas cosas (texto en `data/locale/en|es` con su clave en el glosario, y decisor obligatorio en el anfitrión) y pida a la principal registrarlo en `deuda-tecnica.md` con disparador «la historia que ponga la carga en un anfitrión».

## Fuera de alcance (sin hallazgo)
- CA-56 pide que el guardado siguiente anote el hash nuevo: hoy ninguna cabecera se construye en producción (solo en tests), así que no aplica a esta rama.

## Repaso (sesión r412-repaso-r408, Opus, solo lectura)
Commit `73507fc8` (`docs(montaje)`, uno solo para los dos menores: aceptable, ninguno es funcional). `git show --stat`: solo `SessionLoad.cs` (1 línea, dentro del `<param>`) y la ficha (1 línea). Sin compilar ni pasar tests: no cambia código ejecutable.
- **m1 · cerrado.** `SessionLoad.cs:32` dice ahora que el decisor elige ante mods distintos y si se entra con otro `data/`, y que sin él cualquier diferencia de mods o de datos rechaza la carga. Exacto: con `decisions` nulo, `ModsRefusal` solo sigue si no hay avisos ni bloqueo (`:123-125`) y los datos pasan por `RefusesEverything`, que responde «no» (`:134`, `:146-153`).
- **m2 · cerrado.** La decisión aplicada de la ficha (línea 18) remite a TD-525 de `production/informes/deuda-tecnica.md` (en `main`, línea 531), que recoge (a) el texto de jugador de `DataDiffers` (y `ModsDiffer`) en `data/locale/en|es` y (b) el decisor obligatorio del anfitrión, con disparador «la historia que ponga la carga en el juego o en SimCli». Ficha y TD-525 dicen lo mismo; ya no se cita la historia de interfaz inexistente.
- Un solo **Verde final** en la ficha (línea 23). Sin defectos nuevos.

Veredicto: APROBADA
Hallazgos abiertos: 0
