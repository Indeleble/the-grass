# Revisión previa: sesion/r437-epicas-aplazadas

> **Estado**: borrador · **Fecha**: 2026-12-20 · **Revisor**: r438-previa-r437 (Opus, solo lectura) · **Diff**: `main...sesion/r437-epicas-aplazadas` (`a2e3709d`): 4 épicas aplazadas nuevas, fila PA1 en `pasarelas.md`, veredicto y `## Destino` de `vida-de-un-colono`, `prototypes/indice.md` completo
> **Filtro sin modelo**: es una rama solo de documentos, así que no hay código para `comprobar-premisas.ps1` ni batería. En el worktree de la rama: `validar-docs.ps1`, 0 errores y 0 avisos (1059 archivos); `comprobar-spikes.ps1`, **10** hallazgos (43 en `main`). Desaparecen los 33 de «indice: sin fila» y **no aparece ninguno nuevo**. Los 10 que quedan existían antes: son fichas sin `## Destino` (S-7b/c/d/f/g, SP-7b, SP-10, duracion-del-dia, guarda-pausa-auto) y `spike-mapa-visto-desde-arriba` sin informe. Las épicas los declaran «sin `## Destino`».

## Comprobado contra las fuentes (ciertas)
1. **Filas «Pendiente»** (muestra de 30 filas o más, leídas en la fuente):
   - **Obras hidráulicas:** OH1 = ADR-0020 D1 (los seis campos de `ChannelEdits`, `:99`); OH2 = D2 `:111-113`; OH3 = D3 y la nota de S-7d `:418-424` (con «la medida se repite» en `:423`); OH5 = D5 `:149-151`; OH6 = la nota del 2026-12-12 `:452-453` y `hidrologia.md:135-136`; OH7 = las notas de S-7e y de la compuerta de conducto `:428-440`; OH11 = D1 `:98` y Riesgos `:331`.
   - **Rutas y transporte de colonos:** RT1-RT7 = ADR-0014 `:537-542`, preguntas resueltas 2 y 22, y notas SP-6c y SP-6d `:594-613` (topes 200/60/80/20 y los cuatro casos de RT10); RT12-RT13 = ADR-0028 `:289` y `:314`.
   - **Render de instancias:** RI1, RI2, RI10 y RI14-RI15 = ADR-0018 `:109`, `:423`, `:455`, `:457` y `:417-418`.
   - **Luz y entorno:** LE6 y LE9-LE13 = ADR-0019 `:412-413`, `:446-454` y `:85` (nueve escalones).
   - **PA1** = `herramientas-de-trazado/especificacion.md:239` y la fila L15a de `alineacion-trazado`.
   - Las citas `epics/indice.md:65`, `:114` y `:115` y `spike-acequias-libres.md:215` y `:219` existen y dicen lo que se les atribuye.
2. **Afirmaciones que difieren de la auditoría:**
   - Geometría 014 está `Hecha` y su cabecera dice «desbloqueada por S-7d»: cierto (ADR-0020 `:424`).
   - Las soleras son «un trazo» por la pregunta 8: cierto (D2 `:111`; `:399` confirma las preguntas 2-11).
   - La pregunta 9c queda sin efecto por R25: cierto (`:595`, «se quitan los campos de casa y con ellos la pregunta 9c»), aunque `:540` sigue abierta.
   - R7 en ADR-0019 dice: marcas tras el procesado, filmic o ACES en el mundo, y 1b o tonemap lineal (L6 PASS) como salida. Cierto (`:94`, `:318-319`, `:354`, `:422`, `:442`).
3. **Vida de un colono:** PROCEED con C el 2026-11-30 (`propuesta-tiempo-observable.md:18`, «ADOPTADA»). La regla 4 (`tiempo/especificacion.md:63`), la línea 39 y la regla 7 (`:88`) dan las velocidades 0,1x y 0,25x, y en los datos `presentation.jsonc` tiene `day_real_s` 600 y `speeds`. V1-V6 sin celdas vacías; V5 (D) lleva su motivo y V6 (B) apunta a RT14, que existe.
4. **`prototypes/indice.md`:**
   - Tiene las 38 carpetas (`git ls-tree`: 39 menos `base/`, excluida por regla).
   - Los veredictos coinciden con la cabecera `resultado:` o la conclusión de cada ficha: PARCIAL, CONCLUYENTE, SUFICIENTE, «negativo» en SP-6c, «respondida» en SP-9 y «sin decidir» en `spike-agua-cfl-local-acequias`. Las fechas de los ADR (`fecha:` de 0001, 0002, 0004, 0006-0009, 0012, 0013, 0017, 0021, 0025, 0027) son las citadas.
   - Las historias citadas existen (bucle-y-hash 002/003/007/014/018/021/022, geometría 010-012/016/019, herramientas 042/043/049/053/054, hidrología 006/024/024a/029b/039a-c).
   - Las filas sin palabra clave lo están por falta real de ella en la ficha.
5. **Formato:** el de `muros-editables` y `pasarelas` (cabecera de 4 líneas, Visión, Decisiones), con la tabla «Pendiente» en lugar de «Historias». No hay historias inventadas. Las decisiones no tomadas (capa, disparador, recursos 017 y 018) van como `[PREGUNTA: aplicada la recomendada]` y se repiten en «Preguntas abiertas».

## Hallazgos
1. **Menor · ruta y claves de `data/` en español.** Afecta a `production/epics/obras-hidraulicas.md:31`, `:33`, `:34` y `:45` (OH5, OH7, OH8 y la pregunta de la carpeta).
   - **Problema:** proponen la carpeta nueva `data/agua/obras-hidraulicas/` y las claves `perdida_local_conducto`, `altura_conducto_m` y `perdida_compuerta`, copiadas de ADR-0020 D5, D10 y S-7e, que son anteriores a ADR-0026. Eso contradice CLAUDE.md («Idioma»: carpetas, archivos y claves de `data/` en inglés). Además los datos del agua ya viven en `data/water/` (`core`, `hydrology`), y el glosario (`glosario-de-identificadores.md:272`) solo traduce `radio_curva_min_acequia_m` → `min_ditch_curve_radius_m`.
   - **Escenario:** `/create-stories` toma OH8 como entrada y pregunta al usuario por una carpeta `data/agua/...` que no puede existir, o escribe historias con claves en español que la validación de esquema rechazaría.
   - **Arreglo:** decir que la carpeta irá bajo `data/water/` con su nombre en inglés y que las tres claves sin identificador inglés quedan `[PREGUNTA]` hasta que el glosario les dé nombre (eso lo escribe la principal). Basta con anotarlo en OH8 y en «Preguntas abiertas»; en OH5 y OH7, citarlas como nombres del ADR.
2. **Menor · caminos 019 mal atribuida y conectividad duplicada en el alcance.** Afecta a `production/epics/rutas-y-transporte-de-colonos.md:7` y `:9`.
   - **Problema:** la línea 9 dice que «el coste del paso» está en «geometría compartida 016 y caminos 019». Pero caminos 019 es «Conectividad por sectores y zonas» (ADR-0014 D5, `Hecha` el 2026-12-16; su resumen dice «conectividad incremental por sectores»), y el coste del paso va en geometría 016 (`epics/indice.md:113`). A la vez, la línea 7 pone «conectividad incremental» en el alcance de esta épica.
   - **Escenario:** al escribir las historias se planifica de nuevo la conectividad incremental, que ya está hecha, porque «Lo que ya existe» no la nombra.
   - **Arreglo:** en «Lo que ya existe», separar «primitivas y coste del paso: geometría 016» y «conectividad incremental por sectores y zonas: caminos 019 (Hecha)», y quitar la conectividad de la visión o dejar solo lo que falta de ella.

## Repaso (r441-repaso-r437, 2026-12-20, sobre `8f7211be`)
- **Hallazgo 1: corregido.** OH8 propone `data/water/hydraulic_works/` (no creada; `data/water/` tiene solo `core` y `hydrology`) con `[PREGUNTA]` de permiso. OH5 y OH7 usan `conduit_local_loss`, `conduit_height_m` y `gate_loss`, que quedan como `[PREGUNTA]` para el glosario. `ditch_depth_m` y `half_opening_fraction` ya están en el glosario (`:323`, `:356`). En el archivo no queda `data/agua`. `perdida_`, `altura_conducto` y `apertura_media` aparecen solo como cita «(ADR-0020: …)», como pedía el arreglo.
- **Hallazgo 2: corregido.** Comprobé la tabla «Lo que ya existe» contra las fuentes:
  - Geometría 016 está `Hecha` (`Routing/StepCost.cs` existe).
  - Caminos 012 (F1) y 016 (rejilla de rutas) están `Hecha (2026-12-16)`.
  - Caminos 019 está `Hecha (2026-12-16)`: es la conectividad incremental por sectores y zonas y «no hay ruta» sin buscar (ADR-0014 D5, `Roads/ConnectivitySectors.cs` y `ConnectivityZones.cs`).
  - La conectividad ya no figura en el alcance: la visión dice que «usa la conectividad ya hecha». Tampoco está en ninguna fila RT.
- **Defectos nuevos:** ninguno. En el worktree de la rama, `validar-docs.ps1` da 0 errores y 0 avisos (1061 archivos). `comprobar-spikes.ps1` da los mismos 10 hallazgos previos y ninguno nuevo.

## Para la principal (fuera de la rama; no son hallazgos de esta rama)
- Fijar en el glosario `conduit_local_loss`, `conduit_height_m` y `gate_loss` (pregunta abierta de obras hidráulicas).
- `adr-0014…md:540` sigue listando la 9c como abierta, y `spike-acequias-libres.md:215` sigue con la `[PREGUNTA]` de las soleras. Los dos están cerrados (R25; pregunta 8). Las épicas lo señalan (RT5, OH9). Hay que corregirlos en modo admin.
- Quedan 10 avisos de `comprobar-spikes.ps1` que ya existían (fichas sin `## Destino`). Las épicas nuevas ya preparan la fila de destino de cada spike.

Veredicto: APROBADA
Hallazgos abiertos: 0
