# Revisión previa de `sesion/r906-147` (herramientas 147)

Fecha: 2026-12-27 · Sesión: r907-previa-r906 · Alcance: `git diff main...sesion/r906-147` (`1f6caeac4`..`33516b8d7`, 7 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-27): `23021ec90` (test) y `04a8a0846` cierran m1 y m2 en `ArchitectureTests.cs`, y con ellos TD-368; `ArchitectureTests` 54/54 según la sesión. Aprobada.

La historia en sí (función, textos y sus tests) está bien. Los dos hallazgos, menores, son del pago de TD-368. La deuda pendiente es la propia TD-368, que se cierra con ellos: no es un tercer trabajo.

## Filtro sin modelo
- `comprobar-premisas.ps1` y `comprobar-historia.ps1 -Rama`: sin hallazgos. `git merge-tree` con `main`: sin conflictos. Árbol de la rama limpio.
- `comprobar-deuda.ps1 -Rama`: EXACTA TD-368 (m1 y m2); CARPETA TD-479, cuyo disparador no se cumple (no hay lector nuevo con `Span<T>`).
- No he compilado ni pasado tests (lo pide el encargo): el verde es el que anota la ficha. Lo de abajo sale de leer el código y de pasar la expresión de la guarda por `grep`.

## Hallazgos

### m1 · menor · la guarda de los fuentes no ve la raíz `TheGrass.Simulation`, y la ficha da TD-368 por pagada
- `tests/Simulation.Tests/Architecture/ArchitectureTests.cs`, `SimulationName()` (final del archivo): `TheGrass\.Simulation(\.[A-Z]\w*)+` exige al menos un segmento detrás de `Simulation`.
- Escenario a: `global using Sim = TheGrass.Simulation;` en `src/Game` y, en otro archivo, `Sim.Loop.SimulationStep`. Ninguna de las dos líneas coincide y `Game_NamesNoWorkingStateOfTheSimulation` sigue en verde. Es el «`global using` con alias» que describe TD-368.
- Escenario b: los archivos de `Game` están en `namespace TheGrass.Game…`, así que C# resuelve `Simulation.Loop.SimulationStep` sin ningún `using`. Tampoco coincide.
- La ficha dice «Un `global using` escrito en un fuente ya lo veía la prueba de antes»: solo es cierto si nombra algo por debajo de la raíz. La prueba nueva del proyecto sí cubre la raíz (`InlineData("TheGrass.Simulation")`); la de los fuentes, no.
- Hoy no pasa: en `src/Game` no hay `global using`, ni la raíz sola, ni nombres que empiecen por `Simulation.`.
- Arreglo: que la guarda marque también la raíz sola y el nombre parcial `Simulation.X` no precedido de otro nombre, con esos casos en `WorkingStateNamespace_IsDetectedInASource` (test antes). Corregir la frase de la ficha.

### m2 · menor · la guarda del proyecto se salta dos formas válidas de `<Using>`
- Mismo archivo, `SimulationUsings`: compara el `Include` entero con `StartsWith("TheGrass.Simulation")`.
- Escenario: `<Using Include="System.Linq;TheGrass.Simulation.Loop" />` (MSBuild admite listas con `;`) o `Include="global::TheGrass.Simulation.Loop"`. Ninguna se detecta.
- Arreglo: partir por `;`, recortar espacios y quitar `global::` antes de comparar, con un caso para cada forma.

## Comprobado y correcto
- **CA-H147-1.** `EditRoadRejections` (1, 2, 3) y `BuildRoadRejections` (1, 2) comparten números: la función aparte hace falta. Los tres validadores de borrado (`DeleteSegmentsHandler.cs:18-23`, `EditRoadHandlers.cs:246-251` y `:272-277`) solo rechazan con `NoSuchTarget` o `NotEditable`; `NotBuildable` cae en el texto general, con test.
- **CA-H147-2.** Sin motivo, `ResultChanged` y código desconocido, con test. El refactor a `OfAnyOrder` no cambia `Of`: los códigos son distintos entre sí y el orden de las comparaciones no influye.
- **CA-H147-3.** Las dos claves están en `en` y `es`, en el mismo sitio, con el comentario para el traductor y en el test de claves.
- **Textos.** Siguen el patrón de los que hay («Turned down: …», «Rechazado: …»), no usan términos internos y valen para un tramo, varios o un camino entero. «Algo de lo que querías borrar» es exacto: basta un tramo para rechazar la orden entera. Inglés y español dicen lo mismo.
- **Lista permitida.** `EditRoadRejections` es una clase estática de `ReasonCode` sin estado, se nombra por su nombre y va junto a `BuildRoadRejections`. No abre ningún espacio de nombres.
- **`Directory.Build.props`.** Es el único `.props` o `.targets` fuera de `prototypes/`: la guarda del proyecto lee los dos archivos que tocan a `Game`.
- **El otro caso de TD-368** (un id nombrado con su `using` da un falso fallo) puede quedarse así: falla del lado seguro y se arregla con un alias.
- **TDD.** El test va antes, con firmas que compilan y fallo por aserción en los textos y en TD-368. `a103fc531` va después de la implementación, pero solo amplía la lista permitida.
- **Pruebas lentas.** Solo cambia `data/locale`: no hacen falta las de SimCli y Session ni el hash.

## Para la principal
- TD-368 pasa a pagada en `deuda-tecnica.md:374` solo tras m1 y m2. Entonces CA-H106-4 (prohibir todo `global using` en `Game`) deja de hacer falta para esa deuda: quitarlo de la 106, o mantenerlo como norma, y corregir su línea «Paga».
- Los textos llevan `[PREGUNTA: aplicada la recomendada]`: el usuario los verá en la 142 (CA-H142-4).
