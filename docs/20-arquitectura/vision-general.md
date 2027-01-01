---
titulo: Arquitectura — visión general
sistema: arquitectura
estado: borrador
fecha: 2026-12-04
relacionados:
  - docs/40-decisiones/adr-0022-avisos.md
  - docs/40-decisiones/adr-0023-microclima.md
  - docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md
  - docs/40-decisiones/adr-0021-modapi-y-mods.md
  - docs/40-decisiones/adr-0024-secuencia-de-creacion-de-la-partida.md
  - docs/30-investigacion/spike-acequias-libres.md
  - docs/30-investigacion/spike-mods.md
  - docs/20-arquitectura/manifiesto-de-control.md
  - docs/10-sistemas/partida/guardado/especificacion.md
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/revision-cruzada-2026-11-30b.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/partida/tiempo/propuesta-tiempo-observable.md
  - docs/10-sistemas/partida/opciones-y-mods/especificacion.md
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/agua-nucleo.md
  - docs/20-arquitectura/capas.md
  - docs/20-arquitectura/determinismo.md
  - docs/20-arquitectura/datos.md
  - docs/20-arquitectura/rejilla-del-terreno.md
  - docs/20-arquitectura/rendimiento.md
  - docs/20-arquitectura/mods.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/40-decisiones/adr-0009-generacion-del-mapa.md
  - docs/40-decisiones/adr-0012-guardado-y-carga.md
  - docs/40-decisiones/adr-0013-humedad-y-acuifero.md
  - docs/40-decisiones/adr-0016-geometria-compartida.md
  - docs/20-arquitectura/revision-arquitectura-2026-12-02.md
---

# Arquitectura — visión general

> **Actualizado 2026-12-01 con SP-2..5 y ADR-0002..0007.** El texto conserva el estado de la redacción del 2026-11-30 salvo donde se marca «CERRADA», «HECHO» o «Resuelto».
>
> **Actualizado 2026-12-02 con ADR-0009, 0012, 0013 y SP-1b/7b/9.** Aprobados los **ADR-0001 a 0013** (los doce 0002–0013 de este plan y el del agua). Hechos SP-1, SP-1b, SP-2/3, SP-4, SP-5, SP-7, SP-7b y SP-9; quedan SP-6, SP-8 y SP-10. R (retardo del agua) = **8** pasos.
>
> **Actualizado 2026-12-02 (2) con la revisión de arquitectura y ADR-0016.** [`revision-arquitectura-2026-12-02.md`](revision-arquitectura-2026-12-02.md) (veredicto FAIL de cobertura del MVP; la Base, sin huecos) y sus siete decisiones del usuario, recogidas en la sección nueva «Revisión de arquitectura del 2026-12-02». **ADR-0016 aprobado**: son **14 ADR aprobados** (0001 a 0013 y 0016; 13 de este plan más el del agua). Cuenta del registro: **179 resueltos, 26 parciales y 78 sin ADR** (42 `activo` y 36 `[PREGUNTA]`) de 283 vigentes. C3 verificado en `logistica/caminos`. Decisión pendiente 13 cerrada. Puerta parcial para la Base.

> **Actualizado 2026-12-03:** aprobados **ADR-0022** (avisos) y **ADR-0023** (microclima): son **16 ADR aprobados** (0001 a 0013, 0016, 0022 y 0023). **Manifiesto de control hecho** (versión 2026-12-03c) y **puerta parcial abierta** para las épicas de la Base. **`partida/guardado` aprobada** (guardado mínimo en el MVP). Cuenta del registro: **187 resueltos, 28 parciales y 75 sin ADR** (40 `activo` y 35 `[PREGUNTA]`) de 290 vigentes.
>
> **2026-12-03, spikes y épicas:** **SP-6** (rutas) PARCIAL; **S-7** (canales en la esquina) PARCIAL y **S-7b** (coste de los canales) SUFICIENTE, datos para ADR-0020; decidido el **trazado libre de acequias**; en curso **S-7c** (acequias en escalera con largo real) y **SP-10** (mods). **Creadas las 11 épicas de la Base** ([índice](../../production/epics/indice.md)). La cuenta del registro no cambia: **187 / 28 / 75** de 290 vigentes.
>
> **2026-12-03 (2):** aprobados **ADR-0020** (canales y obras hidráulicas), **ADR-0021** (ModApi y mods) y **ADR-0024** (creación de la partida): son **19 ADR aprobados** (0001 a 0013, 0016 y 0020 a 0024). **S-7c** y **SP-10** hechos; en curso **S-7d** (coste de los canales con 2.000 acequias) y **S-7e**. Formato del guardado del MVP decidido (nota de ADR-0012). Manifiesto de control, versión 2026-12-03d. Cuenta del registro: **211 resueltos, 19 parciales y 60 sin ADR** (32 `activo` y 28 `[PREGUNTA]`) de 290 vigentes.
>
> **2026-12-03 (3):** **S-7d** (SUFICIENTE) y **S-7e** (CONCLUYENTE) hechos y decididos: núcleo TFx y compuerta de fondo GR (notas posteriores de ADR-0020); la historia de acequias queda desbloqueada. **En curso S-7f** (Courant al reabrir y oscilación del depósito profundo), decidido por el usuario antes de las historias del agua. Cuenta del registro: **212 resueltos, 19 parciales y 60 sin ADR** de 291 vigentes (nuevo TR-ohid-003).
>
> **2026-12-04:** **S-7d**, **S-7e** y **S-7f** hechos (S-7f PARCIAL: el usuario adoptó el remedio `factor_cfl_2d` 0,8 y `theta_difusion` 0,9) y **S-7g** en curso, que lo valida. Hechas las historias **001, 002, 003, 012, 013 y 014 de `numeros-exactos`** (soak aplazado hasta SimCli). Manifiesto de control, versión 2026-12-04. Cuenta del registro: **212 resueltos, 20 parciales y 60 sin ADR** de 292 vigentes (nuevo TR-agua-024).
>
> **2026-12-04 (2):** **S-7g** hecho (PARCIAL). El usuario acepta el remedio de estabilidad del agua con su coste (notas posteriores de ADR-0001 y ADR-0020). Manifiesto de control, versión 2026-12-04b. Cuenta del registro: **213 resueltos, 19 parciales y 60 sin ADR** de 292 vigentes (TR-agua-024, `resuelto`).

Plano técnico del MVP de The Grass, sacado de la descripción del juego y de las **36 especificaciones aprobadas** (32 subsistemas, el panel del colono, las pantallas de creación y final, la extensión de trazado y opciones y mods). Lo escribió una ejecución delegada de `/create-architecture full` sin el usuario delante (2026-11-30): **nada de lo que tiene coste está decidido aquí**. Lo que no estaba decidido se escribe con la opción recomendada y queda en «Decisiones pendientes del usuario». Las decisiones vinculantes llegan con los ADR de la lista.

Entradas: el registro [`requisitos-tecnicos.md`](requisitos-tecnicos.md) (293 TR a 2026-12-03: 291 vigentes y 2 sustituidos; eran 283 y 281 al escribir este documento), [ADR-0001](../40-decisiones/adr-0001-metodo-del-agua.md) (aprobado) y su diseño [`agua-nucleo.md`](agua-nucleo.md) (borrador, se cita y no se reescribe), la revisión cruzada `revision-cruzada-2026-11-30b.md` (CONCERNS, sin bloqueos) y la investigación del paquete (R-01 a R-07, solo contexto). Sin especificación (fuera del MVP): ganadería, reforestación, estado ecológico, nutrición, cocina, salud, ánimo, herramientas, progresión, fauna, energía y ayuda. La arquitectura no les cierra el paso (punto 5 de los principios), pero no extrae requisitos de ellos. `partida/guardado` se especificó y aprobó después (2026-12-03); sus requisitos son TR-guardado-006 a 012.

Documentos temáticos de esta ejecución:

| Documento | Qué recoge |
|---|---|
| [`capas.md`](capas.md) | Ensamblados, capas lógicas y dueño de cada estado (fase 3) |
| [`determinismo.md`](determinismo.md) | Bucle de pasos, fases, comandos, azar, números exactos, hash e hilos (fases 4 y parte de 5) |
| [`datos.md`](datos.md) | `data/`, registro de contenido, validación, unidades (N-A1), dueño único (N-A3) y ajustes del jugador |
| [`rejilla-del-terreno.md`](rejilla-del-terreno.md) | Rejilla de 2 m, capas por celda, memoria, altura, trozos, entidades y generación |
| [`rendimiento.md`](rendimiento.md) | Escalas, presupuestos medidos y por medir, y spikes |
| [`mods.md`](mods.md) | `TheGrass.ModApi`, carga, aislamiento, versionado y puntos de extensión |

## Principios
1. **La simulación es la verdad y es pura.** `src/Simulation` es C# sin Godot; dueña única de todo el estado de juego. La presentación lee y envía comandos; nunca escribe estado (CLAUDE.md; TR-render-002). La única excepción admitida es el solver de agua en GPU, que vive fuera de `Simulation` detrás de `IWaterSolver` y sin reglas de juego (ADR-0001 D13).
2. **El mundo avanza por pasos atómicos y ordenados.** Un paso de mundo fijo, seis fases, un orden total de comandos y un orden declarado de procesos. La velocidad, las franjas, el modo adaptativo y el reparto del agua en fotogramas cambian cuántos pasos se ven por segundo, nunca qué pasa en ellos (tiempo, reglas 10–12; TR-tiempo-012).
3. **Cantidades exactas y azar por clave.** Lo que se conserva (agua, tierra, recursos, horas) va en enteros de unidad mínima o racionales; el azar sale de claves sin estado, no de flujos que dependan del orden (TR-determinismo-002 a 004). Lo real que no puede ser exacto (clima, atributos) usa un tipo y unas funciones reproducibles.
4. **Contenido y balance en datos, un dueño por valor.** Todo vive en `data/` con esquema, ID estable y un solo dueño; el código define comportamientos (CLAUDE.md; TR-datos-001 a 007).
5. **Se baja el detalle, no el carácter, y no se cierra el futuro.** Si algo no cabe, se reduce su cadencia o su activación (el agua se activa por trozos sin bajar su resolución de 2 m, ADR-0001 D1 y D5; microclima en rejilla gruesa; cálculo al leer), nunca su efecto local y visible (mapa de sistemas, riesgos). Las interfaces del MVP dejan sitio a la planta libre (R-03), a los mods de código (R-07), a los modos de transporte y a los sistemas del vertical slice.

## Ensamblados y capas (resumen; detalle en `capas.md`)
```
             mods de código ──▶ TheGrass.ModApi  (contratos públicos con versión; sin Godot)
                                      ▲
                                      │
tools/SimCli ──▶ TheGrass.Simulation ─┘ (C# puro: Base · Núcleo · Funcionalidad; gemela del agua)
tests/*      ──▶        ▲   ▲
                        │   └──── TheGrass.WaterGpu (adaptador IWaterSolver; Godot RenderingDevice) [ADR-0001]
                        │                   ▲
                     TheGrass.Presentation ───┤ (lógica de presentación sin Godot: herramientas, cámara, luz, panel; ADR-0011)
                        ▲                   │
                        └──── TheGrass.Game (Godot 4.7.2 mono: escenas, render, entrada, audio)
```
- **Base** (Simulation): tiempo y bucle de pasos, cola de comandos, azar por clave, números exactos, registro de contenido y validación de `data/`, guardado y hash, estado de la partida.
- **Núcleo** (Simulation): rejilla del terreno, generación, agua (contrato, planificador, gemela), clima, suelo, vegetación, recursos, almacenamiento, colonos (atributos, necesidades, trabajo, ciclo de vida, transporte), zonas, obras, edificios, recolección, minería, logística.
- **Funcionalidad** (Simulation): terraformación, caminos (por encima de la terraformación; decisión del usuario, 2027-01-01), procesos, obras hidráulicas, riego, cultivos, ocio, inicio y fin.
- **Presentación** (Game y Presentation): cámara y controles, herramientas de trazado, capas de información y panel del colono, avisos (parte de presentación), ciclo de luz, opciones y mods.

`TheGrass.Presentation` (decidido por ADR-0011) y `tools/SimCli` (lo pide CLAUDE.md) no existen todavía; el primero lo crea la primera historia que lo use, con permiso del usuario. `TheGrass.Content` (ADR-0007) igual.

## Flujo de datos (resumen; detalle en `determinismo.md`)
1. **Paso k** (tiempo, regla 12): fase 1 comandos en orden total → fase 2 procesos por paso en orden declarado (incluye el agua: entradas, `BeginStep`/`Advance`, publicación) → fase 3 pasos diarios internos si el paso cierra el día (hidrología → suelo → vegetación → cultivos; trabajo → atributos → ciclo de vida → necesidades; caminos tras hidrología) → fase 4 suscriptores externos (mods), solo lectura → fase 5 reloj y clima → fase 6 avisos críticos. Todo comando emitido en k se aplica en la fase 1 de k + 1.
2. **Comandos:** jugador (Game, sellado con el próximo paso), sistemas (Simulation) y mods (ModApi) → cola única con (origen, secuencia) → validación al aplicar → aplicación por el sistema dueño o rechazo sin cambiar el estado. Solo las órdenes del jugador entran en el registro.
3. **Simulación → vista:** publicación inmutable por paso con número de paso y versión por trozo; listas de trozos sucios; el agua se dibuja desde las texturas del solver; la vista interpola entre pasos. Game lee en el hilo principal.
4. **Guardado (ADR-0012):** en frontera de paso, copia y escritura en segundo plano; cabecera (versiones, mods, hash de `data/`, semilla normalizada, `paso_mundo_s`, `subpasos_por_dia_natural`, R), secciones por sistema dueño (agua: lámina, caudales por cara, R resúmenes; terreno: trozos editados), cola de comandos; registro de órdenes y presentación fuera del hash.
5. **Arranque:** ajustes del jugador → mods (VS: ensamblado antes que `.pck`) → `data/` base y mods en orden → validación (esquema y cruzada) → registro de IDs a enteros → hash de datos → solver de GPU → menú. Partida nueva: semilla → generación en segundo plano → asentamiento → fundadores → En pausa.
6. **Hilos:** la simulación nunca toca nodos de Godot; Game solo lee publicaciones inmutables (ADR-0010). El paso corre en un hilo propio de simulación (ADR-0002 D7).

## Fronteras (resumen; detalle en `mods.md` y `capas.md`)
- **Públicas con versión** (`TheGrass.ModApi`): lectura del estado publicado, envío de comandos, suscripción a anuncios por identificador estable, azar derivado de la semilla, gancho de guardado del estado del mod, registro de opciones y acciones. Versionado semántico (F1 de opciones y mods).
- **Internas** (pueden cambiar sin versión): `IWaterSolver` (ADR-0001), el lector de la simulación para Game (`ISimulationView`), la cola de comandos, la consulta de vista previa y la geometría del fantasma (trazado), `ITerrainView` (Game, para Terrain3D o un sistema propio).

## Spikes propuestos (fase 2)
> **Actualizado 2026-12-02:** hechos SP-1, SP-1b, SP-2/3, SP-4, SP-5, SP-7, SP-7b y SP-9, con su ficha en `docs/30-investigacion/`. Quedan SP-6, SP-8 y SP-10.
>
> **Actualizado 2026-12-03:** SP-6 hecho (PARCIAL); S-7 (PARCIAL), S-7b (SUFICIENTE), S-7c y SP-10 (SUFICIENTE) hechos; en curso S-7d y S-7e; queda SP-8.
>
> **Actualizado 2026-12-03 (3):** S-7d (SUFICIENTE) y S-7e (CONCLUYENTE) hechos; en curso S-7f; queda SP-8.
>
> **Actualizado 2026-12-04:** S-7f hecho (PARCIAL); en curso S-7g; queda SP-8.
>
> **Actualizado 2026-12-04 (2):** S-7g hecho (PARCIAL); queda SP-8.
>
> **Actualizado 2026-12-07:** SP-6b ([`spike-rutas-b.md`](../30-investigacion/spike-rutas-b.md)) y SP-8 ([`spike-render.md`](../30-investigacion/spike-render.md)) hechos, los dos PARCIALES. ADR-0014, 0015, 0017 a 0019 y 0028 siguen **en borrador, con sus spikes hechos**, corregidos con las decisiones R1 a R9.
>
> **Actualizado 2026-12-07 (2):** el usuario **aprueba ADR-0014, 0015, 0017, 0018, 0019 y 0028** (decisiones R1 a R12). Manifiesto de control, versión 2026-12-07. Cuenta del registro: **274 resueltos, 18 parciales, 5 `activo` y 1 `[PREGUNTA]`** de 298 vigentes.
>
> **Actualizado 2026-12-07 (3):** revisión de arquitectura de los seis ADR (`revision-arquitectura-2026-12-07.md`, CONCERNS) aplicada con notas posteriores. Cuenta del registro: **271 resueltos, 22 parciales, 5 `activo` y 1 `[PREGUNTA]`** de 299 vigentes (alta de TR-ocio-009). Antes de la primera historia de rutas se hace SP-6c (campo local de la casa, R17).
>
> **Actualizado 2026-12-07 (4):** SP-6c hecho, **negativo**. R25 quita el campo local de la casa (el ocio se elige cerca de donde está el colono), TR-ocio-009 queda `obsoleto` y el reparto de los 4 ms se reabre hasta SP-6d (R26). Cuenta del registro: **271 resueltos, 21 parciales, 5 `activo` y 1 `[PREGUNTA]`** de 298 vigentes.
>
> **Actualizado 2026-12-07 (5):** SP-6d hecho, **parcial**: el pico del ocio queda resuelto (los 4 puntos de paseo más cercanos, sin desfase del ocio; R32 y R33). Las búsquedas largas que quedan son pasos de frontera con tope propio provisional (R31 y R34), así que el criterio 4 de ADR-0014 no se cumple en sentido estricto y el reparto de los 4 ms sigue sin cerrar. Manifiesto 2026-12-07e. Cuenta del registro: **272 resueltos, 20 parciales, 5 `activo` y 1 `[PREGUNTA]`** de 298 vigentes.

Orden del paquete: R-01 y R-04 primero (R-04 ya cerrado por ADR-0001); R-02 y R-03 después, sin bloquearlos. Los spikes los redacta Opus (memoria: Opus en spikes).

| Spike | Pregunta | TR que lo motivan | Qué se mide | Acaba en |
|---|---|---|---|---|
| SP-1 Generación (R-01, resto) | ¿La técnica del esqueleto da el valle de la especificación y la generación de 4 km (con asentamiento y vista) cabe en 60 s? | TR-mapa-002, 003, 004, 008, 009 | Segundos por fase en la máquina de referencia; determinismo con otro orden de generación; casos de CA-05 | **HECHO (PARCIAL)**: [`spike-generacion.md`](../30-investigacion/spike-generacion.md). 4 km en 1,2 s (2,3 s la primera vez), mismo hash con cualquier orden e hilos (una máquina); la técnica da el valle salvo lo que chocaba con la rejilla y la forma del río. → ADR-0009 (aprobado) |
| SP-1b Generación, continuación | Forma del río, tolerancias de rejilla, nopalera y drenaje | TR-mapa-008, 009 | Sinuosidad, CA-05 y CA-09a, V24, drenaje alternativo | **HECHO (concluyente en lo medido, una máquina)**: [`spike-generacion-b.md`](../30-investigacion/spike-generacion-b.md). Eje del valle separado del cauce (sinuosidad 1,19–1,28); tolerancias T4 + F-c + C-c; drenaje por relleno (la rotura sin protección no sirve). Falta la lectura visual. → ADR-0009 |
| SP-2 Bucle y coste por paso | ¿Qué `paso_mundo_s` (12, 15, 30, 60 s) y qué modelo de hilos sostienen 50x con la colonia objetivo, y cuánto pesa el paso diario (suelo, vegetación con cientos de miles de plantas, foto del clima)? | TR-tiempo-001, 004, 010; TR-nec-001; TR-veg-003; TR-clima-004; TR-colonos-001 | ms por paso y por día con N colonos sintéticos; pico del cierre del día; fotogramas perdidos; latencia a 0,1x | **HECHO (2026-11-30)**: ficha [`spike-bucle-entidades.md`](../30-investigacion/spike-bucle-entidades.md); paso normal ≤ 0,4 ms p99 a 50x; cierre del día 50–55 ms con 10⁵ plantas en un hilo. → ADR-0002 |
| SP-3 Almacenamiento de entidades (ECS) | ¿Arch, Friflo o tablas propias (SoA) para colonos, plantas, edificios y puestos, con iteración en orden estable y serialización? | TR-veg-001, TR-trab-004, TR-atrib-003, TR-ciclo-003, TR-determinismo-005 | Coste de los sistemas de SP-2 con cada opción, orden de iteración, guardado y carga, ergonomía con TDD | **HECHO (2026-11-30)**: misma ficha que SP-2 ([`spike-bucle-entidades.md`](../30-investigacion/spike-bucle-entidades.md)); decisión del usuario: tablas propias. → ADR-0006 |
| SP-4 Números deterministas (mini) | ¿Qué tipo y qué funciones trascendentes dan el mismo resultado en la misma máquina con 1 y con N hilos, con la resolución que piden atributos y clima, y a qué coste? Entre equipos solo se exige la generación (C6; TR-mapa-009); ocio pide «exacto en todas las máquinas» y ADR-0004 decide si se mantiene `[PREGUNTA]` | TR-determinismo-003, TR-atrib-001, TR-ocio-006, TR-clima-*, TR-cam-010 | Comparar `double` con funciones propias, tablas y coma fija; resolución y coste; de paso, si dos CPU (con y sin FMA) coinciden | **HECHO (2026-11-30)**: ficha [`spike-numeros-deterministas.md`](../30-investigacion/spike-numeros-deterministas.md); opción B (`double` + `DetMath` propio) elegida; hash igual en todos los equipos. → ADR-0004 (aprobado) |
| SP-5 Formato de datos (mini, pedido por el paquete) | ¿TOML o JSON con esquema? | TR-datos-002, 006 | Un archivo real (recursos o edificios) en los dos, validación con error de archivo y clave, migración de versión, parche por mod | **HECHO (2026-11-30)**: ficha [`spike-formato-datos.md`](../30-investigacion/spike-formato-datos.md); JSONC + JSON Schema (JsonSchema.Net 7.4.0) elegido; la BCL no valida esquemas. → ADR-0007 (aprobado) |
| SP-6 Rutas a escala | ¿Qué algoritmo, vecindad y caché, con conectividad incremental por sectores, sostienen la colonia objetivo en una rejilla de 4 M celdas (16 M a 8 km)? | TR-cam-001 a 003, 007; TR-ctrans-001 a 003; TR-ocio-002 | ms por paso con la cola de rutas; coste de partir la tierra firme; memoria | **HECHO (PARCIAL)**: [`spike-rutas.md`](../30-investigacion/spike-rutas.md). A* en pasillo de sectores, sectores de 16×16, caché y campos de flujo; determinismo, conectividad y memoria cumplen; el ms por paso falla en los picos; JPS descartada. → ADR-0014 y ADR-0015 |
| SP-6b Rutas, segunda iteración | Reglas de determinismo de ADR-0014 con la carga de la asignación, presupuesto por paso, campos y tolerancia del pasillo | TR-cam-001 a 003, 007; TR-ctrans-001 a 003; TR-ocio-002; TR-nec-003; TR-ltrans-002; TR-trab-005 | Hash, ms por paso, esperas, exceso de ruta | **HECHO (PARCIAL)**: [`spike-rutas-b.md`](../30-investigacion/spike-rutas-b.md). Determinismo y campos cumplen; el p99 de rutas falla en los picos (salidas de R1, sin medir). → ADR-0014, 0015 y 0028 (aprobados el 2026-12-07) |
| S-7 Canales en la esquina (prototipo) | Canal en diagonal, conducto bajo muro, compuertas, pozos, shadufs y contrato de extracciones | TR-agua-015, 016, 018, 019, 020; TR-ohid-001; TR-riego-003 | Llegada y almacenado, balance, GPU = gemela, coste | **HECHO (PARCIAL)**: [`spike-esquina-canales.md`](../30-investigacion/spike-esquina-canales.md). Escalera con largo corregido (SC), conducto C3KF y contrato BT; el coste no cumple ≤ 5 %. → ADR-0020 |
| S-7b Coste de los canales | Formato del búfer de canales en la GPU y planificador de la cara corta | TR-agua-015, 016 | ms en GPU y gemela, memoria, hash | **HECHO (SUFICIENTE)**: [`spike-coste-canales.md`](../30-investigacion/spike-coste-canales.md). Marca por trozo y registro empaquetado cumplen ≤ 5 % sin acequias y con 200; con 2.000 ninguna cumple ≤ 10 %. → ADR-0020 |
| S-7c Acequias con trazado libre | Acequias en escalera con largo real a cualquier ángulo y en curvas (trazado libre decidido el 2026-12-03) | TR-agua-016 | Caudal, llegada, almacenado, Courant | **HECHO**: [`spike-acequias-libres.md`](../30-investigacion/spike-acequias-libres.md). Largo uniforme `T/n` por trazo. → ADR-0020 (aprobado) |
| S-7d Coste con 2.000 acequias | ¿Se cumple ≤ 10 % optimizando el núcleo TF (activación por trozos, empaquetado, lectura agrupada)? Exigido por el usuario | TR-agua-015 | Sobrecoste del paso a 4 km, en la GPU y en la gemela | **HECHO (SUFICIENTE)**: [`spike-nucleo-canales.md`](../30-investigacion/spike-nucleo-canales.md). TFx (bit «extendida» en la marca por trozo): +2,9 % con 2.000 acequias en la GPU. → nota de ADR-0020 D3; historia de acequias desbloqueada |
| S-7e Pérdida local de la compuerta | ¿Qué pérdida local según la apertura hace que la compuerta regule? (con F2 tal cual, la apertura media deja pasar todo el caudal) | TR-ohid-001, 003 | Caudal según la apertura | **HECHO (CONCLUYENTE)**: [`spike-compuerta.md`](../30-investigacion/spike-compuerta.md). Compuerta de fondo GR, `perdida_compuerta` 2,7. → nota de ADR-0020 D6 |
| S-7f Reapertura y depósito profundo | Courant al reabrir una compuerta (1,02–1,21) y oscilación de un depósito profundo con aporte o aliviadero (salieron en S-7e) | — | Courant, oscilación, balance | **HECHO (PARCIAL)**: [`spike-estabilidad-agua.md`](../30-investigacion/spike-estabilidad-agua.md). Remedio adoptado por el usuario (`factor_cfl_2d` 0,8 y `theta_difusion` 0,9). → TR-agua-024 |
| S-7g Validación del remedio | ¿El remedio de S-7f mantiene la escorrentía y la crecida, y qué cuesta a 8 km y en la tormenta? | TR-agua-024 | Hidrograma, coste | **HECHO (PARCIAL)**: [`spike-remedio-agua.md`](../30-investigacion/spike-remedio-agua.md). C3KF, compuerta, hash y balance cumplen; +17 a +28 % por paso a 8 km; la tormenta se valida frente a la 2D de 0,5 m e IoU 0,86 aceptada en la meseta. → notas de ADR-0001 y ADR-0020 |
| SP-7 Humedad y acuífero | ¿En la GPU junto al agua (dirección del usuario) o en CPU dispersa, y cómo lo leen suelo y vegetación en la fase 3? | TR-agua-017, TR-agua-009, TR-suelo-007 | ms por día de juego, lectura de vuelta, equivalencia con la gemela | **HECHO (PARCIAL)**: [`spike-humedad-acuifero.md`](../30-investigacion/spike-humedad-acuifero.md). La GPU junto al agua separa de la CPU densa (450 ms/día) y dispersa (sin ahorro); a 50x no cabía con R = 3. → ADR-0013 (aprobado) |
| SP-7b Humedad, tanda de medición | Cubo exponencial entero, calendario en el dispositivo principal, tormenta | TR-agua-009, 017; TR-tiempo-005 | Error, hash, ms con render, esperas | **HECHO (PARCIAL)**: [`spike-humedad-acuifero-b.md`](../30-investigacion/spike-humedad-acuifero-b.md). Subpasos repartidos (A1) sin esperas en un año a 50x con **R = 8**; 0,9–1,5 ms por subpaso, ≤ 5,6 ms agua + humedad por fotograma; con R = 3 el agua sola pierde un 25 %; pendientes la evaporación libre y la recarga sobre grava. → ADR-0013 |
| SP-8 Render (R-06 y R-02, resto) | ¿Terrain3D con actualización visual, colisión y LOD a 8 km; vegetación con MultiMesh y rangos de visibilidad; sombras con sol móvil? | TR-render-001, 003; TR-terra-001; TR-veg-007; TR-luz-003; TR-cam-004 | Captura, ms de GPU, coste de colisión (hoy 22 ms por `Collision.Update`), plantas a distancia | **HECHO (PARCIAL)**: [`spike-render.md`](../30-investigacion/spike-render.md). El render greybox cuesta ≈ 1,2 ms de GPU y el agua decide la GPU mínima; capturas sin revisar. → ADR-0017, 0018, 0019 (aprobados el 2026-12-07) |
| SP-9 Guardado (mini) | ¿Cuánto ocupa y tarda una partida de 4 y 8 km y qué parte del terreno conviene guardar como diferencias? | TR-guardado-002, 004; TR-mapa-005 | MB y s con estado sintético; diferencias por trozo frente a instantánea | **HECHO (respondido)**: [`spike-guardado.md`](../30-investigacion/spike-guardado.md). 39–134 MB a 4 km y 115–226 MB a 8 km; guardar 0,35–1,85 s, cargar 1,3–1,4 s y 5,3–5,8 s; mismo hash (estado sintético). Solo trozos editados; diferencias frente al generado ahorran < 1 %. → ADR-0012 (aprobado) |
| SP-10 Mods (R-07) | ¿Carga un ensamblado y su `.pck` desde el juego exportado con 4.7.2; qué pasa con un mod que falla o tarda? | TR-mods-003 a 005 | Flujo del modder con un mod de datos, uno de recursos y uno de código | **HECHO (SUFICIENTE)**: [`spike-mods.md`](../30-investigacion/spike-mods.md). Contexto coleccionable por mod que comparte `ModApi`; corte por presupuesto de operaciones; editor .NET 10, exportado .NET 8. → ADR-0021 (aprobado) |

## ADRs existentes y cobertura (fase 6)
| ADR | Tema | Estado |
|---|---|---|
| [0001](../40-decisiones/adr-0001-metodo-del-agua.md) | Método del agua (notas: C1, R = 8, exención `float32` del caudal, hash por solver, verificación del adaptador con M1 a M3, remedio de estabilidad de S-7f y S-7g) | aprobado |
| [0002](../40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) | Bucle, fases, orden y hash (notas: R = 8, hash por solver, cierre 50 + 10 ms, cuenta de publicaciones de ADR-0010) | aprobado |
| [0003](../40-decisiones/adr-0003-comandos.md) | Comandos | aprobado |
| [0004](../40-decisiones/adr-0004-numeros-exactos.md) | Cantidades exactas y números deterministas (notas: resto de 65 536 del agua del suelo, exención nominal y cerrada del caudal `float32`, hash por solver) | aprobado |
| [0005](../40-decisiones/adr-0005-azar-determinista.md) | Azar determinista por clave | aprobado |
| [0006](../40-decisiones/adr-0006-entidades.md) | Almacenamiento de entidades (tablas propias) | aprobado |
| [0007](../40-decisiones/adr-0007-datos-y-convenciones.md) | Datos, registro de contenido y convenciones | aprobado |
| [0008](../40-decisiones/adr-0008-rejilla-del-terreno.md) | Rejilla del terreno (notas: capa de humedad; posiciones en enteros de milímetro por ADR-0016) | aprobado |
| [0009](../40-decisiones/adr-0009-generacion-del-mapa.md) | Generación determinista del mapa (nota: caudal de primavera cerrado en hidrología) | aprobado |
| [0010](../40-decisiones/adr-0010-publicacion-a-la-vista.md) | Publicación de la simulación a la vista (notas: `PathVertex` en enteros de milímetro, 10 ms propios de la publicación en el cierre, red de caminos y caras con canal publicadas para ADR-0016) | aprobado |
| [0011](../40-decisiones/adr-0011-presentacion-sin-godot.md) | Presentación sin Godot (notas: SimCli referencia `Presentation`; hilo de trabajo de la vista previa) | aprobado |
| [0012](../40-decisiones/adr-0012-guardado-y-carga.md) | Guardado y carga | aprobado |
| [0013](../40-decisiones/adr-0013-humedad-y-acuifero.md) | Humedad del suelo y acuífero (nota: hash por solver) | aprobado |
| [0014](../40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md) | Rutas, conectividad y desplazamiento de colonos (SP-6 y SP-6b hechos) | aprobado |
| [0015](../40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md) | Índices espaciales, reservas y asignación a escala (SP-6b hecho) | aprobado |
| [0017](../40-decisiones/adr-0017-render-del-terreno.md) | Render del terreno y de sus ediciones (SP-8 hecho) | aprobado |
| [0018](../40-decisiones/adr-0018-render-de-instancias.md) | Render de instancias (SP-8 hecho) | aprobado |
| [0019](../40-decisiones/adr-0019-luz-sombras-y-entorno.md) | Luz, sombras y entorno (SP-8 hecho) | aprobado |
| [0028](../40-decisiones/adr-0028-asignacion-con-rutas.md) | Asignación con rutas: coste de camino y llegada del colono (SP-6b hecho) | aprobado |
| [0016](../40-decisiones/adr-0016-geometria-compartida.md) | Geometría compartida entre simulación y herramientas (aprobado el 2026-12-02, D1–D10) | aprobado |
| [0020](../40-decisiones/adr-0020-canales-y-obras-hidraulicas.md) | Canales y obras hidráulicas en el solver del agua (notas posteriores: núcleo TFx de S-7d, compuerta de fondo GR de S-7e y estabilidad de S-7f y S-7g) | aprobado |
| [0021](../40-decisiones/adr-0021-modapi-y-mods.md) | `TheGrass.ModApi`, carga y aislamiento de mods | aprobado |
| [0022](../40-decisiones/adr-0022-avisos.md) | Avisos: núcleo en la simulación, lista en la presentación (D4 y D5 esperan a ADR-0014) | aprobado |
| [0023](../40-decisiones/adr-0023-microclima.md) | Microclima: celda de 8 m en el MVP, foto diaria guardada, hietograma y entrega de la lluvia | aprobado |
| [0024](../40-decisiones/adr-0024-secuencia-de-creacion-de-la-partida.md) | Secuencia de creación de la partida | aprobado |

- **Roces de ADR-0001**, ya resueltos: los nombres de fases (conflicto C1) y el `RenderingDevice` principal (conflicto C5, ADR-0002 D7).
- **Cobertura (cuenta sobre la columna «Estado» del registro, 2026-12-04):** de 292 TR vigentes, **213 resueltos**, **19 parciales** y **60 sin ADR** (32 `activo` y 28 `[PREGUNTA]`), que reparten los ADR-0014, 0015 y 0017 a 0019 y las historias. Antes de las notas de S-7g eran 212 / 20 / 60 de 292; antes de TR-agua-024, 212 / 19 / 60 de 291; antes de TR-ohid-003, 211 / 19 / 60 de 290; antes de ADR-0020, 0021 y 0024 y del formato del guardado eran 187 / 28 / 75; el 2026-12-02 (2), 179 / 26 / 78 sobre 283. La recalcula `/architecture-review`.

## ADRs necesarios (fase 7)
Numeración propuesta (la fija `/architecture-decision`). Modelo según la política del usuario: **Fable 5.2** para los de mucho alcance (ECS, bucle de pasos y determinismo, agua/acuífero en GPU, guardado, ModApi y mods); **Opus** para los de alcance medio; **Sonnet** para convenciones y formatos menores.

Estado a 2026-12-02: las filas 1 a 12 (ADR-0002 a 0013) están **escritas y aprobadas**; el reparto de TR de sus tablas es el previsto al planificar y, donde difiera, manda el «Requisitos que cubre» de cada ADR. **2026-12-02 (2):** también la fila 15 (ADR-0016), aprobada. **2026-12-03:** aprobadas las filas 19 a 22 (ADR-0020 a 0023) y ADR-0024 (fuera de la numeración prevista; secuencia de creación, TR-partida-002). Pendientes: ADR-0014, 0015 y 0017 a 0019, **ya escritos y en borrador** (revisión del 2026-12-06: CONCERNS); SP-6 hecho (PARCIAL) para 0014 y 0015; SP-8 pendiente. 2026-12-06: aprobados ADR-0025 (archivos de guardado), ADR-0026 (identificadores en inglés) y ADR-0027 (traducción). SP-8 debe incluir los 22 puntos de medida que piden ADR-0017 (7), ADR-0018 (7) y ADR-0019 (8). **2026-12-07:** SP-6b y SP-8 hechos (PARCIALES); ADR-0014, 0015, 0017 a 0019 y 0028 (parte de la asignación que depende de rutas, separada de 0015) siguen en borrador, sin aprobar. Ese mismo día el usuario los aprobó: no queda ningún ADR de la lista pendiente.

### Antes de programar nada (Base y Núcleo; el bloque fundacional primero)
| # | ADR | TR que cubre | Spike previo | Modelo |
|---|---|---|---|---|
| 1 | ADR-0002 Bucle de pasos, fases y orden de procesos (`paso_mundo_s`, contador, fases, orden parcial declarado, suscriptores, paso diario pesado, hilos, latencia, adaptativo) y contrato de estado exportable para el hash (`IHashableState` y escritor canónico) | TR-determinismo-006; TR-recur-003 (cadencia); TR-tiempo-001, 004, 005, 006, 008, 010, 011, 012, 013, 015, 016; TR-suelo-002, 003; TR-veg-003, 005; TR-zonas-007; TR-trab-003; TR-ciclo-005; TR-ocio-004; TR-ltrans-006; TR-obras-005; TR-edif-004 (orden); TR-clima-004; TR-agua-021; TR-camara-005; TR-nec-001 | SP-2 | Fable |
| 2 | ADR-0003 Comandos: cola única, orden total, origen y secuencia, validación al aplicar, registro, huella de confirmación y registro de dueños de entradas y salidas de recursos | TR-obras-004; TR-edif-003; TR-recur-003 (llegada como comando); TR-recur-005; TR-tiempo-003; TR-trazado-002, 005, 006, 011; TR-terra-004; TR-suelo-006; TR-veg-008; TR-min-001; TR-ciclo-007; TR-cult-002; TR-proc-002; TR-recur-001; TR-nec-005; TR-ltrans-003; TR-panel-004; TR-ctrans-004; TR-ohid-002 | — | Fable |
| 3 | ADR-0004 Cantidades exactas y números deterministas (unidades mínimas, racionales, acumulador de k, tipo real y funciones) | TR-tiempo-002, 009; TR-determinismo-003, 004; TR-terra-003; TR-alm-002; TR-nec-002; TR-obras-001; TR-edif-001; TR-trab-002; TR-suelo-005; TR-proc-003, 004; TR-recur-002; TR-atrib-001; TR-clima-002; TR-ocio-006; TR-cult-004; TR-cam-010; TR-ciclo-002; TR-mapa-009 | SP-4 | Fable |
| 4 | ADR-0005 Azar determinista por clave | TR-determinismo-001, 002; TR-atrib-002; TR-ciclo-001; TR-veg-004; TR-clima-001; TR-partida-003; TR-mods-006 (azar) | — | Fable |
| 5 | ADR-0006 Almacenamiento de entidades (ECS u otro) | TR-veg-001; TR-trab-004; TR-atrib-003; TR-ciclo-003; TR-colonos-001; TR-alm-001; TR-cult-001; TR-proc-001; TR-rec-001; TR-determinismo-005 | SP-3 (con SP-2) | Fable |
| 6 | ADR-0007 Formato de datos, registro de contenido, validación y convenciones (unidades `_mundo`, dueño único) | TR-datos-001 a 007; TR-recur-004; TR-alm-004; TR-edif-002; TR-rec-005; TR-min-005; TR-zonas-008; TR-cult-003; TR-proc-005; TR-suelo-004; TR-mapa-006; TR-camara-003; TR-luz-007; TR-nec-004; TR-atrib-004 | SP-5 | Sonnet (formato) |
| 7 | ADR-0008 Rejilla del terreno: altura, capas por celda, trozos y entidades sobre la rejilla | TR-mapa-001, 011; TR-terra-002, 005, 006, 008, 009, 010; TR-cam-009; TR-min-006; TR-veg-002; TR-suelo-001; TR-zonas-001, 004 | — (cifras de ADR-0001 y del spike del terreno) | Opus |
| 8 | ADR-0009 Generación determinista del mapa | TR-mapa-002, 003, 004, 007, 008, 009, 010 | SP-1 | Opus |
| 9 | ADR-0010 Publicación del estado y contrato con la vista | TR-agua-005, 006; TR-render-002; TR-capas-001, 005; TR-panel-001, 005; TR-zonas-010; TR-camara-004; TR-ctrans-005; TR-tiempo-016; TR-partida-001, 004 | — | Opus |
| 10 | ADR-0011 Ensamblados y lógica de presentación sin Godot (dónde vive y cómo se prueba) | TR-trazado-008; TR-luz-006; TR-camara-001, 002, 007; TR-opciones-001 | — | Sonnet |
| 11 | ADR-0012 Guardado y carga (contrato de estado exportable desde el principio; formato del archivo puede esperar al vertical slice) | TR-guardado-001 a 005; TR-mapa-005; TR-terra-009; TR-agua-008; TR-tiempo-014; TR-veg-006; TR-alm-006; TR-zonas-003, 006; TR-edif-007; TR-ciclo-006; TR-cult-005; TR-ocio-005; TR-ltrans-004; TR-nec-006; TR-trab-007; TR-obras-006; TR-cam-011; TR-clima-005; TR-avisos-004; TR-riego-002; TR-rec-001 (guardado) | SP-9 | Fable |

### Antes de construir el sistema correspondiente
| # | ADR | TR que cubre | Spike previo | Modelo |
|---|---|---|---|---|
| 12 | ADR-0013 Humedad del suelo y acuífero (GPU o CPU). **Sube al bloque fundacional** (revisión del technical-director): condiciona las capas de ADR-0008 y el paso diario de ADR-0002; SP-7 va justo después de SP-2 | TR-agua-017; TR-agua-009 (resto); TR-suelo-007 | SP-7 | Fable |
| 13 | ADR-0014 Rutas, conectividad y desplazamiento de colonos | TR-cam-001, 002, 003, 005, 007; TR-ctrans-001, 002, 003; TR-ocio-002, 003; TR-nec-003; TR-terra-006 (rutas); TR-cam-008 (resto: uso de la geometría del paso en el coste de ruta) | SP-6 | Opus |
| 14 | ADR-0015 Índices espaciales, reservas y asignación a escala | TR-alm-003; TR-ltrans-001, 002; TR-rec-002, 003, 004, 007; TR-min-002, 003, 004; TR-proc-006; TR-cam-006; TR-trab-001, 005, 006; TR-obras-002; TR-ciclo-004, 008; TR-zonas-002, 005; TR-edif-004 (coste); TR-riego-001; TR-ocio-001, 008 | con SP-2 y SP-6 | Opus |
| 15 | ADR-0016 Geometría compartida entre simulación y herramientas (fantasma, uniones, caras, consulta de vista previa). **Aprobado el 2026-12-02** | TR-trazado-001, 003, 004, 009, 010, 012; TR-cam-008 (parcial); TR-terra-011 (resto) | prototipo `geometria-uniones` existente | Opus |
| 16 | ADR-0017 Render del terreno y de sus ediciones (Terrain3D detrás de `ITerrainView` o propio; caminos; dibujo del fantasma a partir de los polígonos de ADR-0016) | TR-render-001, 003; TR-terra-001; TR-cam-004; TR-min-007; TR-trazado-007; TR-camara-006 | SP-8 | Opus |
| 17 | ADR-0018 Render de instancias (vegetación, frutos, montones, edificios, contornos, iconos) | TR-veg-007; TR-rec-006; TR-alm-005; TR-recur-007; TR-edif-006; TR-zonas-009; TR-avisos-008; TR-capas-002 | SP-8 | Opus |
| 18 | ADR-0019 Luz, sombras y entorno | TR-luz-001 a 005; TR-clima-006 | SP-8 | Sonnet |
| 19 | ADR-0020 Canales de cara y obras hidráulicas en el solver. **Aprobado el 2026-12-03** | TR-agua-015, 016, 018, 019, 020; TR-ohid-001; TR-riego-003; la esquina en diagonal de E2 (apagada en ADR-0016 D5) | prototipo S-7 (esquina en diagonal) | Opus |
| 20 | ADR-0021 `TheGrass.ModApi`, carga y aislamiento de mods. **Aprobado el 2026-12-03** | TR-mods-001 a 008; TR-obras-003; TR-edif-008; TR-avisos-005; TR-capas-004; TR-panel-003; TR-ocio-007; TR-mapa-006; TR-opciones-002 | SP-10 | Fable |
| 21 | ADR-0022 Avisos: dónde viven, identidad y registro. **Aprobado el 2026-12-03** | TR-avisos-001, 002, 003, 004 (resto), 006 | — | Sonnet |
| 22 | ADR-0023 Microclima: resolución, radios grandes y foto diaria. **Aprobado el 2026-12-03** | TR-clima-003, 005 (resto), 007 (con ADR-0002 para TR-clima-004) | — | Sonnet |
| 23 | ADR-0024 Secuencia de creación de la partida. **Aprobado el 2026-12-03** | TR-partida-002 (y TR-partida-001) | — | — |

### Se pueden decidir al implementar (Sonnet, o en la historia)
Textos traducibles con parámetros (TR-avisos-007), estado de la partida y su publicación (TR-partida-001 a 004), archivo de ajustes y rutas (TR-opciones-001, 002), cuenta de F4 para tests (TR-recur-006), validación de daltonismo en CI (TR-capas-003), virtualización de la lista (TR-panel-002), planta libre (TR-edif-005, aplazada con D8), modos de transporte posteriores (TR-ltrans-005), datos del panel (TR-panel-003, 005). Desde el 2026-12-02 (2): el resto de TR-suelo-002, 004 y 007 (historia de suelo) y TR-agua-022 (ajustes de render del adaptador de GPU, con la primera historia del agua; el TR-agua-023, tipo del caudal, ya está decidido).

### Orden de trabajo (tras la revisión del lead-programmer)
- **Aprobación de ADR: orden cumplido** (0004, 0005, 0007, 0003, 0002, 0008, 0010, 0011, 0009, 0006, 0013 y 0012, el último el 2026-12-02); después, ADR-0016 (2026-12-02).
- **Puerta parcial para la Base (decisión del usuario, 2026-12-02):** las épicas de la Base empiezan en cuanto el conflicto 1 esté aplicado (hecho: notas del 2026-12-02 en ADR-0001, 0004 y 0010) y el manifiesto de control exista (hecho el 2026-12-03). **La puerta parcial está abierta.** No es la puerta de arquitectura a producción: los ADR de Núcleo siguen en paralelo.
- **La Base no depende del almacenamiento de entidades:** reloj, comandos, azar, números, registro de contenido y hash no lo usan en sus tests. ADR-0006 gobierna solo colonos, plantas, edificios y puestos.
- **Guardado desde la primera historia (ADR-0012 D1):** cada sistema con estado exporta, importa y reconstruye lo derivado, con su test de ida y vuelta; el formato de archivo y el segundo plano, en el vertical slice.
- **Historias 1 y 2:** reglas de calidad en los `.csproj` (hoy sin `TreatWarningsAsErrors` ni `Nullable`, que pide `.claude/rules/codigo.md`), test de arquitectura ampliado (`Presentation` sin Godot; `ModApi` sin `Simulation`) y `tools/SimCli` con hash de estado, hash de `data/` y mods, forzando `CpuWaterSolver`.
- **Piezas que no caben en una historia y se parten:** el bucle (reloj entero o racional · ordenador topológico con desempate y test de ciclo · ejecutor de fases con procesos falsos), el registro de contenido (esquema y carga · validación cruzada · IDs a enteros · capas de carga para parches) y la publicación con versión por trozo; el guardado, en varias.
- **Contratos estrechos:** cada dueño expone su interfaz de comandos (`ICommand<TOwner>`), sin un estado global que toda historia amplíe (`determinismo.md` §3); `ISimulationView` y la fuente de tiempo se definen en `Simulation`, no en `Game` (`capas.md`).

## Conflictos detectados

> **Decisión del usuario (2026-11-30):** se aceptan las recomendadas de C1, C2, C3 y C7, y en C4 se dimensiona el MVP para 500 colonos vivos con margen ×2 (medido en SP-2). Aplicados el 2026-11-30 en las especificaciones aprobadas y en ADR-0001 (sesión admin `adm-arq-conflictos`): **C1, C2, C3, C4 y C7 resueltos**. La excepción de C2 no hizo falta (ADR-0002 D10). C5, C6 y C8 los resuelven los ADR. Quedaba por propagar a `logistica/caminos` el paso diario diferido de C3 (sus pasos diarios leen los estados del día anterior); sin comprobar en esta actualización. **Verificado el 2026-12-02 (revisión de arquitectura):** C3 está propagado a `logistica/caminos` (tabla de cadencias y párrafo «Paso diario diferido (C3, admin 2026-11-30)»). Además, por la decisión 4 del usuario del 2026-12-02, el **barro** lee la H del mismo día (foto de ADR-0013 D2) y solo los estados de hidrología (tramos cortados, días sin lámina) siguen siendo los del día anterior; propagado a `logistica/caminos` el 2026-12-02.
- **C1. Nombres de fases (ADR-0001 frente a `partida/tiempo`).** ADR-0001 y `agua-nucleo.md` §8 llaman «fase 4» al agua y «fase 5» a la instantánea; en la regla 12 de tiempo la fase 4 son los suscriptores externos y la 5 el reloj y el clima, y el agua es un proceso por paso de la fase 2. Recomendada: ADR-0002 define las subfases de la fase 2 (entradas, agua, publicación) y ADR-0001 recibe una nota por `/propagate-design-change` sin cambiar su decisión.
- **C2. Viajes cortos (TR-ltrans-003).** Logística propone cargar y descargar indivisibles dentro de su fase 2; tiempo dice que todo comando del paso k se aplica en k + 1 y recursos aplica los traspasos en la fase 1. Recomendada: los traspasos siguen siendo comandos de la fase 1 y el paso más corto lo resuelve SP-2/ADR-0002; si no basta, una excepción declarada para operaciones de un único dueño. **Resuelto por ADR-0002 D10 (2026-12-01): crédito de tiempo más viaje encadenado (P13 b)**: el colono emite en k los traspasos siguientes con su instante dentro de k + 1 y la fase 1 los aplica en orden de instante (ADR-0003 D4: clave con instante); sin excepción de aplicación en el mismo paso. Pérdida 0 % esperada en tramos encadenados, por medir con logística real (CA-52) y SimCli.
- **C3. Foto del día (TR-agua-021).** El paso diario de hidrología, en la fase 3 del paso que cierra el día, no puede usar una lámina que llega R pasos después. Recomendada (`agua-nucleo`, pregunta 3): los estados diarios del día d se evalúan en el paso R del día d + 1, como paso diario diferido declarado; requiere aceptarlo en `partida/tiempo` (propagación).
- **C4. Escala de colonos (TR-ctrans-003).** colonos/transporte habla de miles; la descripción (D2), de unos cientos. Recomendada: dimensionar para 500 vivos en el MVP con margen ×2 y medir en SP-2; confirmar con el usuario.
- **C5. Hilo de la simulación frente al `RenderingDevice` principal.** El solver de GPU usa el dispositivo principal (ADR-0001 D2) y Godot desaconseja tocar la GPU desde otros hilos (documentación 4.7, «Thread-safe APIs», verificado con Context7). Si la simulación corre en un hilo propio (decisión 3), las llamadas a `IWaterSolver` deben ir al hilo principal por una cola. **Resuelto por ADR-0002 D7 (2026-12-01):** hilo propio de simulación, cola del agua al hilo principal y simulación hasta R pasos por delante del agua.
- **C6. Determinismo entre máquinas.** ADR-0001 D11 da el mismo hash solo en la misma máquina; como todo lee el agua, una semilla con el mismo registro de órdenes reproduce la partida en la misma máquina y no bit a bit en otra. El valle generado sí es igual en todas (el agua asentada no entra en su hash, TR-mapa-010). TR-determinismo-006 lo recoge. **Cerrado (decisión del usuario, 2026-11-30, ADR-0004):** el hash de partida es igual en todos los equipos salvo el solver del agua, que vale en la misma máquina con el mismo solver (ADR-0001 D11). Que la gemela del agua coincida entre equipos se mide (ADR-0002 P11). **Precisado (decisión del usuario, 2026-12-02; redacción por solver, notas en ADR-0001, 0002, 0004 y 0013):** «salvo el solver del agua» se lee así: (1) con `CpuWaterSolver` (SimCli, tests, soak, CI), el objetivo es el mismo hash en todos los equipos para toda la partida, pendiente de P11; (2) con el solver de GPU, el mismo hash solo en la misma máquina y con el mismo solver durante toda la partida; (3) el hash por sistema solo aísla a los sistemas que no leen el agua (suelo, vegetación y caminos la leen); (4) cargar un guardado es exacto en cualquier equipo (ADR-0012).
- **C8. Presupuesto del fotograma con el paso en el hilo principal.** ADR-0001 D14 reserva 10 ms de agua por fotograma durante una tormenta; si el paso corre en el hilo principal (decisión 3 a), el resto del paso y el render comparten los 16,7 ms restantes. SP-2 lo midió; **resuelto por ADR-0002 (Rendimiento, 2026-12-01)** junto con C5: la simulación no compite en el hilo principal (objetivo ≤ 0,5 ms por fotograma) y el agua conserva sus 10 ms en tormenta.

- **C7. Orden de la fase 2 entre colonos.** colonos/transporte declara «necesidades → transporte de colonos → trabajo»; logística/transporte, «trabajo → necesidades → colonos/transporte» (C-A8: publicar antes, asignar después). Recomendada: la de logística, por ser la que aplica la revisión cruzada; corrección a colonos/transporte por `/propagate-design-change` (detalle en `determinismo.md` §2.1).

## Riesgos
- **N-A1 (revisión cruzada 30b): unidades a medias.** Capacidades y recuentos en cuenta de mundo junto a flujos en natural en la misma tabla: un k de más o de menos. Requisito TR-datos-004; mitigación en `datos.md` (sufijo `_mundo` y validación).
- **N-A3: parámetros con dos copias** (`jornada_max_h` en necesidades y trabajo). Requisito TR-datos-005; prueba automática de claves duplicadas.
- Coste del paso diario a 50x con carga real (el de suelo, sin medir; reparto de los 50 ms del cierre entre sistemas, ADR-0013).
- Humedad (ADR-0013, sin bloquear): evaporación libre de la charca fuera de tolerancia con 10 y 15 días por estación y recarga sobre grava un 8–9 % baja; todo medido en una sola máquina.
- Guardado (ADR-0012): la memoria se duplica durante un guardado en segundo plano (2,2 GB a 4 km con 10⁶ plantas; 10,3 GB a 8 km con 10⁷, medido); un cambio del generador sin versión de transición deja guardados sin cargar.
- Generación (ADR-0009): días de G del asentamiento e importación en Terrain3D sin medir; garantías del valle sin demostrar al 100 %. (El desborde del cauce en primavera se aceptó el 2026-12-01: hidrología, pregunta 17.)
- 16 M de celdas a 8 km: memoria de cada capa por celda (TR-mapa-011); el MVP es de 4 km.
- Por encima de ~8 km hace falta un Godot compilado con `precision=double` y ensamblados C# con `--precision=double` (documentación 4.7, verificado): coste de mantener plantillas propias.
- Colisión de Terrain3D: 22 ms por `Collision.Update` (spike del terreno); visual sin verificar con captura.
- Mods de código: medido en SP-10 (solo sirve un `AssemblyLoadContext` coleccionable por mod; `LoadFile` falla en Godot). Quedan sin verificar desmontar un `.pck`, leer su tabla sin montarlo y Linux y macOS (ADR-0021). Un mod puede colgar o tumbar el juego (opción de confianza).
- Canales: el criterio de ≤ 10 % con 2.000 acequias se cumple con TFx (+2,9 %, S-7d, una sola máquina). El Courant al reabrir una compuerta y la oscilación de un depósito profundo están corregidos (S-7f y S-7g, TR-agua-024) a cambio de +17 a +28 % por paso donde manda el agua de superficie (aceptado); medido en una sola máquina, sin la tormenta repartida en horas ni a 4 km en la GPU.
- GPU mínima solo estimada (ADR-0001); AMD/Intel sin probar.

## APIs de Godot que asume esta arquitectura
| API | Dónde | Estado |
|---|---|---|
| `RenderingServer.GetRenderingDevice()`, listas de cómputo, `BufferGetDataAsync` | WaterGpu | Verificada con Context7 (4.7); comportamiento medido en los spikes del agua |
| `ProjectSettings.LoadResourcePack` tras cargar el ensamblado del mod | Game (mods) | Verificada con Context7 (4.7, «Exporting packs») y medida en SP-10 |
| `AssemblyLoadContext` coleccionable para mods de código | Content (cargador, ADR-0021) | Medida en SP-10 (consola, editor y exportado) |
| `GeometryInstance3D` rangos de visibilidad y `visibility_parent` (HLOD) | Game (vegetación, edificios) | Verificada con Context7 (4.7) |
| `MultiMeshInstance3D` por trozos | Game | Sin verificar (SP-8) |
| Árbol de escena no seguro entre hilos; servidores sí; `CallDeferred` | Game | Verificada con Context7 (4.7) |
| `InputMap` modificable en ejecución, sin persistencia | Game | Comprobada por la especificación de cámara (4.7) |
| `DirectionalLight3D`, cascadas de sombra, `Environment` | Game | Sin verificar (SP-8) |
| Terrain3D (complemento) | Game | Medido en el spike del terreno (4.7.2); visual sin verificar |
| Coordenadas de doble precisión | Motor | Verificada con Context7 (requiere compilar el motor) |

## Decisiones pendientes del usuario
Se aplicaron aquí con la recomendada para poder escribir. **Estado a 2026-12-02 (2): cerradas las decisiones 1 a 11 y la 13** (cada una dice dónde); queda la 12 en parte.

1. **Almacenamiento de entidades (ECS).** Opciones: Arch (rápido, arquetipos, mucha comunidad), Friflo (rápido, consultas y serialización integradas), tablas propias SoA (control total del orden y del guardado, más código). Recomendada: **decidir tras SP-3 con el banco de SP-2**; hipótesis de partida, rejillas siempre en arrays propios y el ECS solo para entidades. **CERRADA (2026-11-30/12-01):** el usuario eligió **tablas propias** (SP-3, ficha `spike-bucle-entidades.md`); el bucle y el hash no dependen del orden de recorrido de ninguna librería y recorren las entidades en orden de id (ADR-0002 D11). Formalizada en ADR-0006 (aprobado).
2. **Paso de mundo y velocidades lentas (TR-tiempo-010).** (a) `paso_mundo_s` = 12 s (cumple la latencia a 0,1x; ×5 pasos por día); (b) paso de 60 s y exceptuar las velocidades lentas de la latencia, porque la pausa se ve al instante congelando la interpolación; (c) subir `paso_real_max_s` a ≥ 4,167. Recomendada: **(b), confirmada con SP-2**. **CERRADA por ADR-0002 D1 y D9 (decisión del usuario, 2026-11-30; confirmada 2026-12-01):** paso de 60 s con excepción de latencia a 0,1x y 0,25x y pausa visible al instante.
3. **Dónde corre el paso (TR-tiempo-004, conflicto C5).** (a) hilo principal con presupuesto por fotograma; (b) hilo propio con publicación doble y el agua despachada al hilo principal; (c) repartir el paso diario en varios pasos con estado doble. Recomendada: **(b) si SP-2 muestra que el cierre del día no cabe en un fotograma a 50x; si cabe, (a)**. **CERRADA por ADR-0002 D6 y D7:** SP-2 midió 50–55 ms de cierre con 10⁵ plantas en un hilo, que no cabe en un fotograma; se elige (b), hilo propio con publicación doble y el cierre paralelizado con particiones fijas.
4. **Formato de `data/` y convención de unidades (TR-datos-002, 004).** Formato: TOML (legible, comentarios; dependencia externa) o JSON con esquema (System.Text.Json admite comentarios; JSON Schema maduro). Unidades: N-A1 (a) sufijo `_mundo` para capacidades y recuentos de mundo, o (b) todo natural y k al crear. Recomendadas: **SP-5 para el formato** y **N-A1 (a)**. **CERRADA por ADR-0007 (aprobado):** JSONC + JSON Schema 2020-12 validado con JsonSchema.Net 7.4.0 desde el ensamblado `TheGrass.Content`; el sufijo `_mundo` va al final, tras la unidad. La premisa «JSON con esquema, sin dependencia nueva» era falsa: la BCL no valida esquemas (SP-5).
5. **Lógica de presentación sin Godot (TR-trazado-008).** (a) ensamblado nuevo `src/Presentation` (`TheGrass.Presentation`) con `tests/Presentation.Tests`; (b) carpetas dentro de `src/Game` sin Godot, probadas desde un proyecto de tests que referencia solo esas fuentes; (c) dentro de `Simulation` (descartable: mezcla presentación y simulación). Recomendada: **(a)**; es una carpeta nueva y la decide el usuario (CLAUDE.md). **CERRADA: (a), aceptada el 2026-11-30 y desarrollada en ADR-0011 (aprobado).**

Otras:
6. **Orden entre orígenes de comandos.** Recomendada: jugador → sistemas → mods, cada uno por secuencia (lo que confirmó el jugador se valida contra lo que vio antes de que reaccionen los sistemas). **CERRADA por ADR-0003 D4 (aprobado).**
7. **Cantidades exactas (ADR-0004).** Recomendada: enteros de 64 bits en unidad mínima por magnitud (cm³, g, ms de trabajo; agua ya en 0,1 L) y racional solo para el acumulador de k (1461/240) y las fracciones de los procesos. **CERRADA por ADR-0004 (aprobado):** el volumen va en **cm³**, no en mm³ (mm³ desborda al sumar un mapa de 8 km, SP-4 M8); reales en `double` con `DetMath` propio (opción B) y hash igual en todos los equipos salvo el solver del agua (alcance precisado por solver el 2026-12-02: ver C6). Única exención a la prohibición de `float` en `Simulation`: el caudal por cara del agua en `float32`, solo como almacén (decisión del usuario, 2026-12-02; TR-agua-023).
8. **Humedad y acuífero (TR-agua-017).** Dirección del usuario: GPU junto al agua. Recomendada: medir con SP-7 antes de cerrar, por la lectura que necesitan suelo y vegetación cada día. **CERRADA por ADR-0013 (aprobado, tras SP-7 y SP-7b):** núcleo entero en la GPU junto al agua con gemela idéntica, subpasos repartidos en el día (A1), acuífero exacto en la CPU.
9. **Modelo de guardado del terreno (TR-mapa-005).** (a) instantánea completa; (b) semilla + ediciones; (c) semilla + diferencias por trozo frente al terreno generado. Recomendada: **(c)**, medida en SP-9. **CERRADA por ADR-0012 (aprobado):** la medida cambió la recomendada: **semilla + trozos editados enteros (T-B) con filtro F** en la altura; las diferencias frente al generado (c) ahorran menos del 1 %. Instantánea completa opcional solo ante un cambio del generador.
10. **Escala objetivo de colonos (C4).** Recomendada: 500 vivos en el MVP, medir con ×2. **CERRADA (decisión del usuario, 2026-11-30).**
11. **Conflictos C1 a C3 y C7.** Recomendadas las de la sección «Conflictos»; C2, C3 y C7 piden `/propagate-design-change` en especificaciones aprobadas. **CERRADA (2026-11-30; C2 resuelta por ADR-0002 D10).**
12. **Equipo de referencia y fps (TR-render-003).** Recomendada: el portátil de ADR-0001 a 60 fps y una GPU de gama media de hace unos 4 años como mínima. **CERRADA en parte:** el portátil de ADR-0001 es la referencia para los presupuestos de simulación (ADR-0002 P9), generación (ADR-0009 D13), humedad (ADR-0013) y guardado (ADR-0012, provisionales). [PREGUNTA] GPU mínima, reparto del fotograma del render y hardware objetivo (R-04).
13. **Mods en el MVP.** Opciones y mods los deja en el vertical slice. Recomendada: en el MVP solo el registro de contenido por ID que admite parches (TR-datos-006) y la frontera de `ModApi` sin cargador; ADR-0021 tras SP-10. **CERRADA (decisión del usuario, 2026-12-02): la recomendada.** En el MVP, solo el registro de contenido con parches y la frontera de ModApi, sin cargador. ADR-0021 D12 lo precisa: además, tipos numéricos en `ModApi` y anfitrión mínimo.

## Revisión de arquitectura del 2026-12-02
[`revision-arquitectura-2026-12-02.md`](revision-arquitectura-2026-12-02.md), modo `full`, sobre los 13 ADR aprobados entonces. **Veredicto: FAIL**, de cobertura del MVP (faltan los ADR de Núcleo), no de los ADR aprobados: la Base queda cubierta sin huecos; sin ciclos, dependencias sin aprobar ni premisas violadas. Por tramos: Base y Núcleo de mundo ya decidido, CONCERNS; Núcleo de colonia, Funcionalidad y Presentación, FAIL hasta sus ADR. No hizo el barrido de requisitos nuevos en las especificaciones (NOT ASSESSED).

Decisiones del usuario (2026-12-02) y dónde están aplicadas:

| # | Decisión | Aplicada en |
|---|---|---|
| 1 | Conflicto 1 (`float` en `Simulation`): excepción acotada. `PathVertex` pasa a enteros de milímetro; el caudal por cara queda en `float32` solo como almacén del estado del agua, con exención nominal y cerrada en el test de arquitectura | Notas posteriores en ADR-0001, 0004 y 0010; `agua-nucleo.md` §2; TR-agua-023 |
| 2 | Conflicto 2 (hash): redacción por solver. CPU, objetivo de mismo hash en todos los equipos, pendiente de P11; GPU, misma máquina y mismo solver toda la partida; SimCli y los tests usan CPU | Notas en ADR-0001, 0002, 0004 y 0013; TR-determinismo-006; `determinismo.md` §6; C6 de este documento |
| 3 | Cierre del día: 50 ms de simulación más 10 ms de publicación, separados | Notas en ADR-0002 y 0010; `rendimiento.md` |
| 4 | Barro de caminos con la H del mismo día (foto de ADR-0013) | `logistica/caminos` (propagado el 2026-12-02); `determinismo.md` §2.2 |
| 5 | TR-terra-011: su resto pasa a ADR-0016 | ADR-0016 D9 (aprobado); registro TR (`resuelto`); `mundo/terraformacion` |
| 6 | Mods en el MVP: solo el registro de contenido con parches y la frontera de ModApi, sin cargador | Decisión pendiente 13 de este documento, cerrada |
| 7 | Puerta parcial: se empiezan las épicas de la Base en cuanto el conflicto 1 esté aplicado y el manifiesto de control hecho. Los ADR de Núcleo siguen en paralelo: 0022, 0023 y 0016 sin spike; después SP-6, 0014 y 0015; también 0020 en parte | Conflicto 1, aplicado; ADR-0016 y 0020 a 0024, aprobados; manifiesto hecho (2026-12-03). **Puerta parcial abierta**; SP-6 hecho; ADR-0014 y 0015 aprobados (2026-12-07) |

Lo que la revisión deja abierto y no es decisión del usuario:
- **Motor (M1 a M3):** modelo de hilos de render, driver y tamaño del búfer de transferencia del adaptador de GPU, sin verificar en 4.7.2; registrado como TR-agua-022.
- **M7:** la licencia de JsonSchema.Net hay que comprobarla antes de la primera historia de datos (nota en ADR-0007).
- **M8:** cerrada por ADR-0021 D1 y D7: los tipos numéricos viven en `ModApi` y el azar llega por `IModRandom`.
- **Presupuesto del fotograma completo y de memoria total y de GPU:** TR-render-003 queda `parcial` (medido en parte por SP-8; ADR-0017, aprobado, y las decisiones R6 y R10 fijan los fotogramas; falta la memoria total y de GPU).
- **`partida/guardado`:** aprobada el 2026-12-03, con el guardado mínimo (guardar, cargar, borrar y autoguardado) en el MVP. Formato del MVP decidido el 2026-12-03 (nota de ADR-0012; TR-guardado-006, 008 y 010).
- **Puerta de arquitectura a producción (`/gate-check`): todavía no.** Los ADR de Núcleo ya están aprobados; faltan `tools/SimCli` y pasar `/architecture-review` a ADR-0014, 0015, 0017 a 0019 y 0028.

## Revisión (fase 9, 2026-11-30)
Lanzados a la vez, sin editar archivos.

- **technical-director: CONCERNS.** Premisas respetadas (Simulation sin Godot salvo WaterGpu por ADR-0001; datos en `data/`; mods por ModApi y comandos; agua en todo el mapa; ECS sin elegir). C1–C7 correctos; orden de ADR y spikes razonable. Hallazgos, **todos aplicados** en esta versión: 9 TR sin ADR (TR-obras-004, TR-edif-003, TR-recur-003, TR-recur-005 → ADR-0002/0003; TR-cam-009 → ADR-0008; TR-determinismo-006 → ADR-0002; TR-ocio-001, 008 → ADR-0015; TR-zonas-010 → ADR-0010); SP-4 reformulado (misma máquina; entre equipos solo la generación); C6 pasa a `[PREGUNTA]`; `determinismo.md` cita la especificación aprobada de tiempo y no la propuesta en borrador; principio 5 sin sugerir bajar la resolución del agua; ADR-0013 y SP-7 suben al bloque fundacional; conflicto nuevo C8.
- **lead-programmer: CONCERNS.** Implementable con TDD en historias de ≤ 6 archivos si se cierran cuatro huecos antes de las épicas; los cuatro quedan **recogidos** aquí y en los temáticos: contratos de comando estrechos por dueño (no un `ISimulationState` global); contrato de estado exportable para el hash en ADR-0002, no al final con el guardado; orden de aprobación de ADR y Base sin ECS; fronteras de prueba (`ISimulationView` y reloj en `Simulation`, test de arquitectura ampliado, `.csproj` sin reglas de calidad). Confirma la opción (a) de `TheGrass.Presentation`. Riesgos de prueba anotados: test de ciclo del orden, `IWaterSolver` no bloqueante si la simulación va en su hilo, el hash solo con la gemela, SimCli como historia 1 o 2.

Ninguno es REJECT ni INFEASIBLE. Lo que queda son decisiones del usuario (sección anterior) y los ADR de la lista.

## Preguntas abiertas
1. [PREGUNTA] Decisión pendiente 12 (en parte). La 13 quedó cerrada el 2026-12-02.
2. Cerrados los conflictos C1 a C8; la propagación de C3 a `logistica/caminos` está verificada (2026-12-02).
3. [PREGUNTA] Las `[PREGUNTA]` que siguen en el registro TR.
4. [PREGUNTA] `tools/SimCli` no existe todavía y CLAUDE.md lo cita; entra con la primera historia de simulación o con `/setup-engine`.
5. [PREGUNTA] TR-agua-022: ajustes de render del adaptador de GPU sin verificar en Godot 4.7.2 (M1 a M3 de la revisión del 2026-12-02).
6. [PREGUNTA] Barrido de requisitos nuevos en las 36 especificaciones, que la revisión del 2026-12-02 no hizo.
