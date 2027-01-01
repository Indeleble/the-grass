# Reglas: sesiones en paralelo

Se aplican siempre, en todas las sesiones y en sus subagentes. El hook `reclamos.ps1` las hace cumplir.

## Quién es quién
- **Sesión principal** (`tools\claude-grass.cmd`, en `C:\GameDev\The Grass`, rama `main`): reparte el trabajo y da al usuario los prompts de las demás sesiones (`/repartir`), integra sus ramas (`/integrar`) y es la única que escribe lo compartido. El modo admin solo existe en ella.
- **Sesión en paralelo** (`tools\claude-grass.cmd <nombre>`): trabaja en su worktree `.claude/worktrees/<nombre>`, en la rama `sesion/<nombre>` sacada de `main`. Hace una tarea acotada y termina con un informe para la principal.
- `preparar-sesion.ps1` se niega a reutilizar una carpeta de `.claude/worktrees/` que no sea un worktree válido (AI-05): git respondería desde `main`. Se mira qué contiene antes de retirarla.
- La sesión se identifica por la ruta de su worktree. Ver en qué sesión estás: `git branch --show-current`.

## Reclamos
- Antes de escribir, la sesión reclama las rutas que va a tocar. Normalmente la principal las ha reclamado ya en su nombre al repartir.
  `powershell -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\<nombre>\tools\reclamos.ps1" -Accion reclamar -Tarea "<tarea>" -Rutas '<patron>,<patron>'`, ejecutado desde el propio worktree: la sesión se deduce del directorio actual.
- Los patrones deben ser lo más concretos posible: la carpeta del subsistema (`docs/10-sistemas/mundo/terraformacion/*`), `data/<sistema>/*` y las rutas de `src/` y `tests/` de la historia. `*` abarca también `/`.
- Una sesión en paralelo no escribe nada que no haya reclamado. Nadie escribe lo que ha reclamado otra sesión, tampoco la principal.
- Si hace falta tocar algo reclamado por otra sesión o reservado a la principal, no se rodea: se para y se avisa al usuario, o se deja como propuesta en el informe final.
- `tools/reclamos.ps1 -Accion listar` muestra los reclamos y los worktrees. Los reclamos se liberan al integrar.

## Lo que solo hace la sesión principal
- Escribir los índices y agregados: los `README.md` de `docs/`, `mapa-de-sistemas.md`, `trazabilidad-borradores.md`, el registro TR (`requisitos-tecnicos.md`) y el manifiesto de control.
- Escribir `docs/00-vision/`, `CLAUDE.md`, `.claude/`, `tools/`, `.mcp.json` y `.gitignore`.
- Escribir la memoria compartida.
- Ejecutar `/indexar-docs`, `/propagate-design-change` (y su informe en `production/informes/cambios-de-diseno/`), `/desglosar-vision`, `/map-systems`, `/create-control-manifest` y `/review-all-gdds`.
- Editar documentos aprobados (modo admin).
- Fusionar en `main`.

## Git en una sesión en paralelo
- Commits solo en su rama, de sus rutas: `git commit -- <rutas>`. Nunca `git add .` ni `git add -A`.
- No fusiona en `main` ni hace push, rebase o reset. Solo trae `main` (`git merge main`) si la principal se lo pide.
- Termina con el árbol limpio: todo en commits o descartado con el usuario.

## Ahorro de tokens (decisión del usuario, 2026-11-28)
Se aplica a todas las sesiones en paralelo, sobre todo a las que van sin ventana:
- **Sin monitores ni sondeos.** Un proceso largo se lanza una vez y se espera su único aviso (o en primer plano con tiempo máximo). Nunca vigilar su salida, rearmar monitores ni hacer esperas cortas repetidas: cada despertar recarga todo el contexto.
- **Leer por secciones.** Las especificaciones y fichas se localizan con Grep de encabezados y se leen solo las secciones necesarias; enteras solo las que la tarea revisa o escribe.
- **Commit de cada avance** en cuanto existe, para no perder trabajo si la sesión se corta.
- **Sin subagentes por defecto.** Un especialista relee los mismos documentos; solo se lanza si el prompt lo pide.
- **Decisiones ya aplicadas.** Sin usuario delante, lo que no está decidido se escribe con la opción recomendada aplicada y marcado `[PREGUNTA: aplicada la recomendada …]`; el informe lista esas decisiones.
- **Informe corto.** El informe final no repite lo que ya está en los documentos: qué cambió, decisiones pendientes y lo que necesita la principal.

## Lanzar una sesión sin ventana y medir su coste
La sesión principal lanza las sesiones sin ventana con `powershell -NoProfile -File "C:\GameDev\The Grass\tools\lanzar-sesion.ps1" -Nombre <sesion> -Prompt <archivo del prompt> -Salida <archivo del informe> [-Modelo sonnet|fable|opus|haiku] [-Admin]` (en segundo plano), no con la orden `claude -p` escrita a mano. El script usa el worktree de la sesión (o la raíz con `-Admin`), guarda su informe y añade una fila (tokens, coste, turnos, subagentes) a `production/informes/metricas/uso-de-sesiones.csv`. Esas filas son la única medida de consumo del proyecto: sirven para decidir qué optimizar.
- **Tope de tiempo** (AI-16): a los 360 min se cierra la sesión con sus procesos; `-MinutosMaximo <n>` lo cambia. También deja fila si falla (columna `motivo`). Sus commits y su worktree se conservan.
- **Copia** (AI-25): el prompt y el informe quedan en `.git/grass-informes/`, que nunca se sube.
- `tools/validar-docs.ps1`: comprueba cabeceras, enlaces y referencias ADR y TR sin modelo. Se ejecuta antes de integrar una rama que toque `docs/` o `production/`.
- `tools/contexto-historia.ps1 <historia>`: dónde leer (rutas y líneas) para ejecutar una historia sin leer los documentos grandes enteros.
- `production/estado.md`: estado actual en una página; la principal lo actualiza al integrar.

## Pruebas rápidas y lentas (decisión del usuario, 2026-12-13)
Las pruebas lentas (más de unos 10 s entre todos sus casos) llevan `[Trait("Category", "Slow")]`.
- Una sesión en paralelo, también al cerrar una historia y aunque una skill pida la batería completa, pasa:
  1. las rápidas: `dotnet test TheGrass.sln --filter "Category!=Slow"`;
  2. las lentas de lo que haya tocado, en Release (decisión del usuario, 2026-12-26): `dotnet test tests/Simulation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~<Carpeta>"`, una vez por carpeta. Si ha cambiado `data/`, también las de `Content`, `Session` y `SimCli`.
- **Memoria (decisión del usuario, 2026-12-19, tras cuatro cortes por memoria con dos sesiones compilando):** mientras se itera, se pasa solo lo que se toca: `dotnet test tests/<Proyecto>.Tests --filter "FullyQualifiedName~<Clase o carpeta>" -m:1`, sin `TheGrass.sln`. La solución entera con el filtro de rápidas se pasa una sola vez, al final, antes del informe; y `dotnet build-server shutdown` en llamada propia tras cada tanda. Un solo `dotnet` a la vez por sesión.
- La batería completa (`tools/registrar-bateria.ps1`: rápidas en Debug y lentas en Release; las rápidas siguen en Debug porque solo ahí `StepPublication` comprueba que no se reutilice un búfer ya soltado) la pasa la principal al integrar, una sola vez para todo lo integrado junto. Si falla, la principal busca la rama responsable.
- **Al integrar código** (AI-03, decisión del usuario, 2027-01-01): si la rama toca `src/`, `tests/`, `data/` o `tools/*.cs`, `integrar.ps1` compila `main` tras fusionar y pasa las rápidas. Si falla, sale con código 2: la rama ya está fusionada, y se arregla antes de repartir o integrar nada más. Cuenta como tanda de compilación: se lanza sin otro `dotnet` a la vez. `-SinProbar` lo salta, solo para integrar varias seguidas; la última se integra sin él y tiene que ser una con código, porque una de solo documentos no prueba nada.
- Un test nuevo que tarde más de 10 s lleva la etiqueta desde que se escribe.

## Tiempos (decisión del usuario, 2026-12-26)
Salen de `production/informes/revisiones/tiempos-2026-12-26.md`. Acortan la espera sin quitar ninguna garantía.
1. **SimCli siempre con `-c Release` y 8 hilos** (`DOTNET_PROCESSOR_COUNT=8`), también en el soak. En Debug tarda casi el triple.
2. **El hash con río solo si el cambio puede alterarlo** (`src/Simulation`, `src/ModApi`, `src/Content`, `data/` o SimCli), **una vez al final de cada ronda** de desarrollo o de arreglos. Mientras se itera, `--no-river`. En el resto de cambios no se pasa.
3. **Antes de pedir revisión,** `tools/comprobar-antes-de-revisar.ps1` desde el worktree, tras el último commit (using sin uso, premisas, deuda, fichas, documentos y evidencias atrasadas). Lo que avise se arregla o se explica en el informe. Compila: cuenta como la tanda de compilación de la sesión, sin otro `dotnet` a la vez.

### Cuándo no hacen falta las lentas de simulación (decisión del usuario, 2026-12-26)
Las lentas de `SimCli` y `Session` (unos 18 min) y el hash con río **no se pasan** si el cambio de `data/` es solo de presentación, que no entra en el hash del contenido: `data/locale/**`, `data/game/camera/**`, `data/game/controls/**`, `data/game/terrain_view/**`, `data/game/water_view/**`, `data/game/text/**` y `data/game/tools/drawing*`. Se pasan las rápidas, `Content` y las lentas de la carpeta de código tocada. Cualquier otro dato, o cambios en `src/Simulation`, `src/ModApi`, `src/Content` o SimCli, sí las necesitan. Ante la duda, se pasan. La batería completa de la principal las cubre igual. Esta regla sustituye al «Si ha cambiado `data/`» de «Pruebas rápidas y lentas».

### Vía corta para arreglos pequeños (decisión del usuario, 2026-12-26)
**Vale** para arreglar hallazgos de una revisión cuando el arreglo es un texto, un comentario, una ficha, un `using`, una tecla u otro dato de presentación, o una limpieza de tests; no más de unas 20 líneas. **No vale** para historias nuevas, para lógica de `src/Simulation` ni para datos que cambien el hash.
1. La sesión pasa solo las pruebas de lo tocado (test antes si cambia comportamiento). Sin la batería de rápidas, sin las lentas y sin `comprobar-antes-de-revisar.ps1`.
2. Las lentas las pasa la principal en la batería completa, antes de cerrar la historia.
3. El repaso lo hace la principal leyendo el diff (no ha escrito ese código): anota en `previa-<nombre>.md` «repaso corto de la principal» y el veredicto, y actualiza `Commit revisado: <hash>` al último commit repasado. La primera revisión sigue siendo de una sesión independiente.
4. Ante la duda de si un arreglo es pequeño, se sigue la vía normal.

## Cadenas de historias (decisión del usuario, 2026-12-13)
Una sesión sin ventana puede hacer varias historias seguidas en su rama:
- solo del mismo módulo y que no podrían ir en paralelo (comparten archivos o dependen una de otra);
- máximo 2, o 3 si son muy pequeñas; no se encadenan las grandes de núcleo ni las que esperan un permiso del usuario;
- cada historia con sus commits (test antes que implementación) y su revisión, antes de empezar la siguiente;
- si una queda incompleta o bloqueada, la sesión para y lo dice; lo ya terminado se integra;
- el prompt nombra las historias en orden y las rutas de todas se reclaman al empezar.

## Cierre de historias (decisión del usuario, 2026-12-16)
Una historia no está hecha hasta que `/story-done` la pasa a `Hecha`; las sesiones sin ventana la dejan `Implementada`. Para que no se acumulen:
- **La sesión deja la ficha completa:** `Estado: Implementada`, `## Evidencias` con **Fallo inicial** y **Verde final** (salvo Datos y Visual) y la sección `## Revisión de código` escrita (ver `dev-story` y `revisar-codigo`). `tools/comprobar-historia.ps1` lo comprueba.
- **`integrar.ps1` no integra** una rama con una historia `Implementada` sin eso, ni con una implementación sin un commit `test(...)` antes. Solo se salta con `-SinEvidencias`, tras preguntar al usuario.
- **Registro de baterías y soaks:** cada vez que la principal pasa la batería completa o el soak, anota un archivo en `production/informes/baterias/` (formato en su README) con el commit, la fecha y el resultado. Es lo que citan los cierres: no se repite la batería por historia.
- **Cierre en lote:** `/story-done lote <épica>` cierra de una vez todas las `Implementada` de una épica; el usuario responde solo capturas, decisiones propias y criterios sin test, en una tabla.
- **Tope:** con **20 o más historias sin cerrar**, la principal propone un lote de cierre antes de repartir trabajo nuevo. `tools/contar-historias.ps1 -Tope 20` da el recuento y avisa; lo pega en `production/estado.md` al integrar y al cerrar.
- **Scripts antes que modelos** (decisión del usuario, 2026-12-16): lo mecánico no gasta tokens. `tools/registrar-bateria.ps1` pasa la batería y escribe su registro; `tools/comprobar-premisas.ps1` busca Godot en Simulation, `DateTime.Now`, `Random` sin semilla y `GetHashCode`; `tools/comprobar-historia.ps1` y `tools/cerrar-lote.ps1` hacen la parte mecánica del cierre; `tools/validar-docs.ps1` los enlaces y cabeceras. Un modelo solo entra donde hace falta criterio: revisar el código, decidir con el usuario. Si una tarea se repite y es mecánica, se convierte en script.
- **Revisión de código, siempre en dos pasos** (decisión del usuario, 2026-12-16): (1) **filtro sin modelo**: antes de pedir una revisión se pasan `tools/comprobar-premisas.ps1` sobre el código a revisar y la batería rápida (o el último registro de `production/informes/baterias/` si el código no ha cambiado); lo que ya encuentran no lo busca el revisor; (2) **una sola pasada por épica o por módulo**, leyendo el código una vez y escribiendo después la sección `## Revisión de código` de cada historia afectada, no una revisión completa por historia. La revisión retroactiva de historias antiguas y las revisiones de varias historias del mismo módulo siguen siempre esta forma. Una historia suelta recién escrita sigue con su `/revisar-codigo` de siempre, pero también tras el filtro.

## Soak más rápido (decisión del usuario, 2026-12-17)
El soak de 30 días tarda unos 40 min con la máquina libre y mucho más con carga:
- **Las dos ejecuciones van a la vez**, no seguidas: el determinismo solo necesita dos ejecuciones con el mismo resultado, no su coste. Solo cuando ninguna sesión compila (si no, se ensucian y se arriesga la memoria). Sin medir coste ni memoria: eso es un dato aparte.
- **Soak corto por tanda: 10 días** (`--seed 1 --days 10`, unos 15 min), comparado con `tests/Simulation.Tests/soak/baseline-s1-d10.json` (se crea la primera vez que se renueve la línea base de 30 días, con OK del usuario, sacando de la ejecución larga sus diez primeros días). **Los 30 días solo al renovar la línea base** o cuando el soak corto diverge.
- **Un soak por tanda de varias historias**, y solo si alguna toca el hash o la composición de la partida; si solo hay historias sin montar en la raíz (hash igual), basta el punto del día 1 12:00 (`535b9d6f9013378b` desde el caudal nuevo del río, 2026-12-31) que ya comprueba cada sesión.

## Prácticas de épica (decisión del usuario, 2026-12-16, tras la retrospectiva de terraformación)
Salen de `production/informes/retrospectivas/retro-terraformacion-2026-12-16.md`; valen para toda épica nueva y para lo que queda de las abiertas.
1. **Historia Lista = archivos contados.** Antes de dar una historia por `Lista`, se listan los archivos de producción que tocará mirando el código actual; si salen más de 5, se parte ahí, no en la sesión de desarrollo (`/create-stories`, `/story-readiness`).
2. **Alcance congelado.** Al llegar a +25 % de historias sobre el plan de la épica se pasa `/scope-check`; el diseño nuevo va por defecto a otra épica aplazada (como `muros-editables`), no a la abierta. Solo la principal admite excepciones, con el usuario.
3. **Revisión por módulo cada 8-10 historias `Implementada`**, sin esperar al tope global de 20, y ninguna historia se construye sobre otra con un defecto de revisión abierto. Sigue la forma de «Revisión de código, siempre en dos pasos».
4. **Cableado pronto.** En el primer tercio de cada épica de simulación hay una historia de cableado mínimo (registro en la raíz de composición, SimCli y soak corto con semilla fija). Una épica de simulación no se da por terminada sin haber pasado soak.
5. **Tests de cruce.** Cada módulo con estado compartido (reservas, muros, cierres, lotes) lleva una historia de tests de cruce: cancelar con agua, lote con muro, vaciado con reserva.
6. **Puerto primero.** Cuando dos épicas se necesitan mutuamente, la primera historia es el puerto entre ambas (interfaz y dobles), separado de quien lo consume.
7. **Fallo inicial con aserción.** En TDD se dejan primero firmas que compilen y el **Fallo inicial** anota la aserción que falla; «no compila» no cuenta por sí solo. `tools/comprobar-historia.ps1` lo comprueba.
8. **Índices de épica por script.** `tools/comprobar-epicas.ps1` compara la tabla y la cabecera de cada épica con las cabeceras de sus fichas y avisa de lo desfasado. La principal lo pasa al integrar y al cerrar un lote (todavía no lo llama `integrar.ps1`).

## Revisión independiente y agentes especialistas (decisión del usuario, 2026-12-18)
Salen de comparar las autorrevisiones con las revisiones independientes del 2026-12-18 (`r294`, `r295`), que encontraron defectos serios que las primeras no vieron. «Sin subagentes por defecto» sigue valiendo para **implementar**; para **revisar**, lo siguiente es obligatorio:
1. **Revisión independiente por módulo.** Cada 8-10 historias `Implementada` de un módulo (práctica 3 de épica), la principal reparte una sesión **de solo lectura**, distinta de las que escribieron el código, que sigue «Revisión de código, siempre en dos pasos» (filtro sin modelo primero) y entrega hallazgos verificados con archivo:línea. De sus hallazgos salen historias de arreglo (fichas `Lista`, ≤ 5 archivos) y ninguna historia se construye sobre un módulo con un hallazgo serio abierto. Las historias del módulo no pasan a `Hecha` sin esa revisión o sin un registro de por qué no hacía falta.
2. **Agente especialista solo donde el riesgo lo pide**, siempre en solo lectura y con contexto limpio:
   - **Sombreadores y materiales** (`.gdshader`, `Terrain3DView`, 028b-2, 023b): `godot-shaders-specialist` revisa antes de pasar la historia a `Implementada`. Si la historia lo exige por escrito (como la 028b-2), no se salta.
   - **Código con Godot de los hallazgos de la réplica y la subida** (herramientas 028-033, render 032-036): una pasada de `godot-csharp-specialist` tras la última del grupo.
   - **Criterios de aceptación de historias de núcleo antes de `Lista`**: `qa-tester` (¿cada criterio es comprobable y tiene su test?). Solo núcleo, no todas.
   - El resto (implementar, UI, datos) sigue en la propia sesión: delegar relee los mismos documentos y pierde contexto.
2b. **Ningún hallazgo se pierde** (decisión del usuario, 2026-12-19: «habría que arreglar lo que dice el especialista y lo que diga en el futuro»). Cada hallazgo de una revisión independiente o de un agente especialista entra en `production/informes/revisiones/hallazgos-abiertos.md` al integrar el informe, con su gravedad y la historia que lo cierra. Los serios y medios tienen historia `Lista` (≤ 5 archivos) o un criterio dentro de una historia ya prevista, escrita por la principal en el mismo turno en que integra el informe; los menores se agrupan o se descartan con el motivo escrito. La principal actualiza el estado al integrar cada historia de arreglo. `/repartir` lee ese registro antes de proponer trabajo: lo abierto de un módulo va delante del trabajo nuevo de ese módulo, y no se cierra un lote ni la épica con hallazgos serios o medios abiertos de ella.
3. **Historias visuales: ningún cierre en lote sin captura revisada.** la principal cierra con `cerrar-lote.ps1 -Cerrar <ids>` solo las historias con criterio de captura que el usuario ha aceptado explícitamente (nunca con «cierra todo» sin listarlas); las demás quedan `Implementada` con la lista de «qué debe mirar». Las sesiones sin ventana que no puedan tomar capturas lo anotan en la ficha, nunca las dan por hechas.
4. **Scripts que lo vigilan:** `integrar.ps1` pasa `comprobar-epicas.ps1` al integrar ramas con `production/` (avisa, no bloquea: la tabla la actualiza la principal justo después) y `comprobar-historia.ps1` falla si se llama sin `-Ruta`, `-Rama` o `-Epica`, o con `-Ruta`/`-Epica` que no encuentran historias.

## Revisión independiente antes de integrar (decisión del usuario, 2026-12-19)
«Antes de integrar siempre revisión independiente, y se arregla también antes de integrar. No integramos hasta que esté todo listo.» Sustituye a lo de integrar primero y revisar después; la revisión por módulo (regla 1 de arriba) sigue valiendo como segunda red.
1. **Ninguna rama se integra sin su revisión.** Cuando una sesión termina, la principal reparte una sesión **de solo lectura**, distinta de la que escribió el código (Opus), que revisa el diff `main...sesion/<nombre>` siguiendo «Revisión de código, siempre en dos pasos» (filtro sin modelo primero) y escribe `production/informes/revisiones/previa-<nombre>.md` (≤ 80 líneas): hallazgos con archivo:línea, gravedad (serio / medio / menor), escenario concreto y una línea `Veredicto: APROBADA` o `Veredicto: CON DEFECTOS`, y otra `Hallazgos abiertos: <n>`.
   **Todo revisor escribe además `Commit revisado: <hash>`** (AI-02, decisión del usuario, 2027-01-01), en línea propia: el último commit de `sesion/<nombre>` que ha leído. Vale para la sesión independiente, la revisión de la principal y el repaso corto; cada repaso actualiza el hash. La aprobación solo cubre hasta ese commit. Los prompts de revisión piden la línea.
2. **Se arregla en la propia rama, antes de integrar.** Todo hallazgo serio, medio o menor se corrige (o se descarta con el motivo escrito en el informe) en la misma rama: la sesión original se retoma, o una de arreglo sobre su worktree. Los arreglos llevan su test antes (TDD) y commits aparte de los refactors. Tras los arreglos, el revisor repasa solo lo cambiado, actualiza `previa-<nombre>.md` y pone `APROBADA` y `Hallazgos abiertos: 0`. Se repite hasta que quede limpia.
3. **Lo que no se puede cerrar antes** (capturas que solo puede ver el usuario, medidas en reposo, decisiones suyas) no es un hallazgo: queda anotado en la ficha como pendiente y la historia sigue `Implementada`, pero el código de la rama no se integra con un defecto abierto.
4. **`integrar.ps1` lo exige:** para sin cambios si falta `previa-<nombre>.md` (en la rama o en `main`), si no dice `Veredicto: APROBADA`, `Hallazgos abiertos: 0` y `Commit revisado: <hash>`, o si después de ese commit la rama cambia algo fuera de `production/` y `docs/` (traer `main` a la rama no cuenta). Solo se salta con `-SinRevision`, tras preguntar al usuario. Una rama que solo contiene informes de `production/informes/revisiones/` (la del propio revisor) está exenta: se integra primero para que su informe quede en `main`.
5. **Orden de cada rama:** sesión termina → revisión independiente → arreglos en la rama → repaso del revisor → integrar la rama del revisor (el informe) → integrar la rama. Los informes de revisión y `hallazgos-abiertos.md` siguen las reglas 2b de arriba para lo que quede fuera de la rama.
6. **Una historia no se construye sobre una rama sin integrar:** las dependientes esperan a que la rama anterior esté integrada y limpia.
7. **La principal solo revisa lo pequeño** (decisión del usuario, 2027-01-01; sustituye a la del 2026-12-28): documentos, o un cambio de unas 100 líneas de producción como mucho. En esos casos lee el diff y escribe ella `previa-<nombre>.md` con las mismas líneas de veredicto, marcada «revisión de la principal». Todo lo mayor, aunque sea solo dibujo o interfaz, y **todo lo del agua y la simulación** (`src/Simulation`, `src/ModApi`, `src/Content`, SimCli, datos que cambian el hash), sea cual sea su tamaño, lleva revisión independiente. Ante la duda, revisión independiente.

## Copia en GitHub (decisión del usuario, 2027-01-01)
`tools/registrar-bateria.ps1` sube `main` (`git push origin main`) cada vez que la batería pasa en verde. Es el único `push` permitido sin preguntar. El repositorio es público: no se escriben en él datos personales ni claves.

## Bloqueos al integrar (decisión del usuario, 2027-01-01, tras la auditoría de calidad)
`integrar.ps1` para sin cambios, y solo se salta preguntando antes al usuario:
1. **Trabajo nuevo** (historias que la rama pasa a `Implementada`) con 20 o más sin cerrar, o con la revisión de módulo atrasada (10 o más `Implementada` de esa épica sin revisar). Un arreglo no cuenta: su ficha lleva `> **Arreglo de**: <id o informe>` en la cabecera. Salto: `-SinTope`.
2. La revisión de módulo se anota en `production/informes/revisiones/modulo-<épica>-<fecha>.md` con una línea `Historias revisadas: 001, 002, …`.
3. **Revisión solo de la principal** en una rama que toca la simulación o añade más de 100 líneas de producción. Salto: `-SinRevision`.
4. **Fallo inicial** que solo muestra `NotImplementedException` o «no compila» (`comprobar-historia.ps1`). Salto: `-SinEvidencias`.
5. **Superficie de `ModApi`** cambiada sin la versión que exige ADR-0021 D6 (AI-22), o cambiada también en `main`. Sin salto: se sube la versión en la rama.

**Tests aflojados** (AI-09): `tools/comprobar-tests-aflojados.ps1` (lo llama `comprobar-antes-de-revisar.ps1`) avisa de aserciones o casos de menos, tests que se saltan, tolerancias, hashes y líneas base cambiados. No bloquea: el revisor lo pasa y explica cada línea en `previa-<nombre>.md`.

## Antes de integrar, todo lo solucionable (decisión del usuario, 2026-12-24)
«También quiero que no vuelva a pasar esto de los errores y la deuda. A partir de ahora, antes de integrar se soluciona todo lo que sea solucionable.»
1. **Se arregla en la rama, antes de integrar,** todo error y toda deuda que la rama introduce, que sus sesiones o revisores encuentran o que está en los archivos que toca, sea cual sea su gravedad. «Aceptada», «sugerencia» o «menor» no son motivo para dejarla.
2. **Solo queda apuntado lo que no se puede solucionar ahora** (falta un sistema, una decisión o medida del usuario, o una rama sin integrar) y con **destino seguro**: historia o épica viva que lo recoge en sus criterios, o un disparador concreto que un script o una historia prevista hará visible. Se escribe cuál.
3. **Si no cabe en la historia** (más de 5 archivos), se hace una historia de arreglo en la misma rama o la rama espera; el tamaño no lo convierte en deuda.
4. **El revisor lo comprueba** y añade a `previa-<nombre>.md` la línea `Deuda solucionable pendiente: <n>`, con la lista de lo que queda apuntado y por qué no se puede. `integrar.ps1` para si no es 0 (salvo `-SinRevision`, tras preguntar).
5. Los prompts de desarrollo y de revisión citan esta sección.

## Herramientas en un worktree
- `dotnet build`, `dotnet test` y SimCli se ejecutan en el propio worktree. Cada uno tiene su `bin/`, `obj/` y `.godot/`, y la primera vez Godot reimporta.
- El MCP de Godot recibe la ruta del propio worktree, nunca la de `C:\GameDev\The Grass`.

## Informe final de una sesión en paralelo
Al terminar, la sesión responde con este bloque, que el usuario pega en la principal:
```
## Informe de sesión: <nombre>
Rama: sesion/<nombre> · Commits: <n> (<primero>..<último>) · Árbol limpio: sí/no
Hecho: <2-4 líneas>
Para la principal:
- Índices o agregados: <qué hay que regenerar o cambiar>
- Propagaciones: <qué documentos dependientes hay que pasar por /propagate-design-change>
- Memoria: <qué conviene recordar>
- Pendiente: <lo que queda para otra tarea>
```

## Deuda técnica: nada se escapa (decisión del usuario, 2026-12-20, tras la retro de núcleo r435)
La revisión retroactiva encontró un defecto serio (TD-390, el bit `NoWalking` fuera del hash y del guardado) que llevaba una semana con su aviso cumplido y en «Espera»: nadie compara lo que toca cada historia con lo que espera en el registro. Desde ahora:
1. **Se comprueba al empezar y al integrar, sin modelo.** `tools/comprobar-deuda.ps1 -Rama sesion/<nombre>` (o `-Archivos a,b`) lista las deudas abiertas cuyo archivo (EXACTA) o carpeta (CARPETA) toca la rama. La sesión lo pasa en la fase 2 de `/dev-story` con los archivos de la ficha, y de nuevo antes de su informe; `integrar.ps1` lo pasa al integrar y avisa. `-Vencidas` barre el registro entero (Alta y Media por defecto).
2. **Se arregla al detectarla.** Una deuda EXACTA de esfuerzo S que cabe en el presupuesto de archivos de la historia se paga en la propia rama, en un commit `refactor(...)` aparte con su test si cambia comportamiento. Si no cabe (más de 5 archivos) o es M o mayor, se convierte en historia `Lista` en el mismo turno en que se detecta, no se deja en «Espera». Una CARPETA no obliga: la sesión lee su disparador y dice en el informe si se cumplió.
3. **Disparador cumplido = deja de ser «Espera».** Quien detecte que el disparador de una deuda se ha cumplido (la sesión en su informe, el revisor o la principal) la pasa a `Lista (historia X)` y escribe la historia en ese turno. La principal revisa el aviso de `integrar.ps1` en cada integración y no la da por cerrada con una deuda EXACTA sin destino.
4. **Anotar sigue exigiendo consecuencia, disparador y archivos concretos** (sin carpetas ni `tests/`): una deuda sin archivos exactos no se puede vigilar y se rechaza al anotarla o se escribe con el archivo donde se manifestará. En el cierre de cada épica, la principal pasa `-Vencidas` y resuelve lo que salga.
