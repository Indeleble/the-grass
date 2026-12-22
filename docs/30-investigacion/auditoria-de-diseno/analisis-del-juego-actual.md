---
titulo: Análisis del juego actual (auditoría de diseño, sesión A)
sistema: investigacion
estado: borrador
fecha: 2026-12-22
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/README.md
  - docs/30-investigacion/auditoria-de-diseno/encargo.md
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - production/estado.md
---

# Análisis del juego actual

Fase 1 del [encargo](encargo.md): qué se está construyendo según los documentos y qué existe de verdad en el código, mirado desde lo que el jugador puede hacer. Sesión A, sin investigación externa. Etiquetas: [FACT] comprobado en el repositorio con una orden o una lectura; [PROJECT] lo dice un documento del proyecto; [ANALYSIS] interpretación; [HYPOTHESIS] pendiente de validar; [PROPOSAL] propuesta; [UNKNOWN] no determinado.

Corte: rama `sesion/r651-auditoria-a`, commit `90a08267` (2026-12-22). No se ha compilado ni ejecutado el juego (prohibido en esta sesión): lo que «se ve en pantalla» sale de las capturas de `production/informes/capturas/` y del código de `src/Game`.

## 1. Resumen en cinco frases

1. [PROJECT] The Grass se ha diseñado como un colony builder de recuperación ecológica en un valle semiárido, sandbox sin victoria, con colonos individuales que nacen y mueren, y tecnología hasta la electricidad temprana (`docs/00-vision/descripcion-del-juego.md` §1, §4, §6, §7).
2. [FACT] El diseño escrito es muy extenso: 35 `especificacion.md` aprobadas y 1 en borrador, con 15 de 51 subsistemas sin especificación (recuento de cabeceras; `mapa-de-sistemas.md:23-24` da 37 porque suma pantallas y paneles [PROJECT]), 29 ADR aprobados y unas 140.000 líneas de Markdown en `docs/` y `production/` (recuento con `wc -l`).
3. [FACT] El código (unas 93.000 líneas en `src/` y 155.000 de tests) cubre sobre todo los cimientos técnicos (determinismo, bucle, guardado, mods, textos) y el bloque fundacional (mapa, agua, caminos, terraformación); no existe código de vegetación viva, suelo vivo, clima, cultivos, zonas, trabajo, edificios, recolección, procesos ni progresión.
4. [FACT] Lo que el jugador puede hacer hoy en Godot es mirar un valle generado con la cámara, pausar y cambiar la velocidad, y trazar caminos que se construyen al instante; no hay agua dibujada, ni plantas dibujadas, ni colonos visibles, ni herramienta de terreno que funcione (sección 4).
5. [ANALYSIS] Ningún bucle de juego se ha probado jugando: los cinco prototipos de diseño validaron el tiempo, la geometría de los caminos y la observación de un colono, no la pregunta central del encargo (qué decide el jugador durante 50 horas y por qué sigue).

## 2. Qué juego se describe

### 2.1. Premisa, fantasía y pilares
- [PROJECT] Refugiados que llegan a un antiguo valle fluvial casi erial, 2.000 años después del colapso; la regeneración nace de la necesidad, no de una misión (`descripcion-del-juego.md` §1; `lore.md` §1.1, §4.3).
- [PROJECT] Fantasía central: «ser el artífice de un sistema vivo. Decides dónde va el agua, qué se planta y cuánto se toma» (`descripcion-del-juego.md` §1, marcada (P); recogida en `pilares.md`).
- [PROJECT] Cinco pilares aprobados, con orden de protección 1 > 3 > 2 > 5 > 4 (`pilares.md`, «Cuando dos pilares chocan»):
  1. El ecosistema es la infraestructura.
  2. Condiciones, no órdenes.
  3. Nada desaparece.
  4. Conocimiento recuperado, no regalado.
  5. Una comunidad de generaciones.
  - Transversal: el estado del mundo se ve en el mundo; se avisa del estado, nunca de la predicción (`pilares.md`, principio transversal).
- [PROJECT] Anti-pilares relevantes para el diseño: sin combate, sin indicadores ecológicos globales, sin objetivo ni victoria (D4), sin árbol tecnológico lineal, sin que reforestar cambie la lluvia (D14), sin microgestión que crezca con la colonia (`pilares.md`, tabla de anti-pilares).

### 2.2. Bucle descrito
[PROJECT] `descripcion-del-juego.md` §3 describe cinco escalas: día a día (zonas, caminos, canales, edificios, prioridades; asignación manual hasta tener organizador, D41), estacional (siembra, verano crítico, crecidas), largo plazo (agua → suelo → vegetación → comida → población → tecnología → más capacidad de transformar), generacional (herencia, envejecimiento, árbol del difunto) y tensión (industria contra ecosistema). La única condición de fin es la extinción (D4).

[ANALYSIS] El bucle de largo plazo está escrito como una cadena causal, no como una sucesión de decisiones. La parte «tecnología → más capacidad» depende de sistemas sin especificación (sección 3). Se analiza en [auditoria-de-jugabilidad.md](auditoria-de-jugabilidad.md).

### 2.3. Escala y tiempo
- [PROJECT] Mapa local de 4 a 8 km con celda de 2 m; el MVP fija 4 km (`mapa-de-sistemas.md`, Resumen; ADR-0008).
- [PROJECT] Un día dura 10 min a 1x; un año, 60 días; a 50x un año dura unos 12 minutos y una generación unas 5 horas (`descripcion-del-juego.md` §5).
- [PROJECT] Hasta 500 colonos vivos en el MVP, medidos con 1.000 (`docs/20-arquitectura/rendimiento.md`, tabla de escalas).

### 2.4. Qué se entiende hoy por «MVP»
[PROJECT] Conviven dos definiciones:
- La del mapa de sistemas: 31 subsistemas MVP, con colonos, zonas, cultivos, recolección, minería, obras y edificios; «el diseño del MVP está completo y aprobado» (`mapa-de-sistemas.md`, Resumen, 2026-11-30).
- La del primer hito visible (D129, 2026-12-17): «Valle con río, pausa y velocidades, caminos trazables que se construyen al instante. MVP sin colonos» (`production/estado.md`, «Siguiente»).

[ANALYSIS] La segunda es un hito técnico y visual, no un juego. No es un error tenerlo, pero el nombre «MVP» se usa para las dos cosas y oculta que el MVP jugable del mapa de sistemas no tiene fecha ni plan de construcción (ninguna épica de vegetación, suelo, clima, zonas, trabajo, cultivos o edificios existe en `production/epics/`).

## 3. Inventario de la documentación

| Clase | Dónde | Estado | Observación |
|---|---|---|---|
| Visión | `docs/00-vision/descripcion-del-juego.md`, `pilares.md`, `lore.md` | aprobados | Coherentes entre sí salvo lo que dice la sección 6 |
| Borradores del usuario | `docs/00-vision/borradores/*.md` (15, en inglés, sin cabecera) | material de entrada | Su destino por subsistema está en `docs/10-sistemas/trazabilidad-borradores.md` |
| Especificaciones | `docs/10-sistemas/<sistema>/<subsistema>/especificacion.md` | 35 aprobadas, 1 borrador (`colonos/salud`) [FACT]; el mapa cuenta 37 porque suma otros documentos [PROJECT] | 15 subsistemas sin especificación, de 51 carpetas (tabla de la sección 5) |
| Pruebas de diseño | `pruebas.md` de cada subsistema | mezcla de aprobadas y borradores | — |
| Revisiones de diseño | `revisiones.md` por subsistema; `revision-cruzada-2026-11-30.md` (veredicto FAIL, luego resuelto) | borrador | La revisión cruzada es la única evaluación de diseño de conjunto (economía, estrategias dominantes) |
| Mapa de sistemas | `docs/10-sistemas/mapa-de-sistemas.md` | borrador | Resumen fechado el 2026-12-03 |
| Arquitectura | `docs/20-arquitectura/*.md`, 29 ADR en `docs/40-decisiones/` | ADR aprobados | Muy detallados en agua, rutas, render y determinismo |
| Investigación y spikes | `docs/30-investigacion/` (37 fichas), `prototypes/indice.md` | — | 5 prototipos de diseño y 33 spikes técnicos |
| Producción | `production/epics/` (28 épicas), `production/stories/` (789 fichas), `production/informes/` | — | Ver sección 4.3 |
| Roadmap | `production/estado.md`, `production/informes/plan-correccion-2026-12-12.md` | — | `estado.md` dice «Última actualización: 2026-12-16» |
| Narrativa | `lore.md` | aprobado | Sin documento de narrativa jugable: no hay eventos, historias ni textos de mundo especificados |

[FACT] No hay documento de progresión global, de ritmo de partida ni de objetivos intermedios. La palabra «progresión» solo tiene carpetas vacías: `docs/10-sistemas/progresion/{investigacion,ruinas,tecnologias}/` contienen solo su `README.md`.

## 4. Qué existe de verdad

### 4.1. Lo que el jugador puede hacer hoy
Comprobado en `src/Game/Valley/ValleyView.cs`, `src/Game/Tools/ToolSelectorBar.cs`, `src/Game/Tools/ToolPanel.cs` y la captura `production/informes/capturas/2026-12-19-herramientas-017b-panel-caminos.png`:

- [FACT] Arranca una partida con un valle generado por semilla y lo recorre con la cámara (render del terreno con Terrain3D, color por sustrato).
- [FACT] Ve un reloj («Día 1, Primavera · 06:00») y puede pausar y cambiar la velocidad con el teclado (herramientas 026 `Hecha`; 027b `Implementada`).
- [FACT] Elige la herramienta Caminos, traza un plano (trazar, editar, sendero, pasarela), lo confirma y la obra se construye al instante en el modo de validación (`production/estado.md`, nota del 2026-12-17; montaje 019b `Hecha`).
- [FACT] El botón Terreno muestra subherramientas (nivelar, excavar, rellenar, plano inclinado, terraza, muro) en `ToolPanel.cs:66-71`, pero no hay sesión de herramienta de terreno en `src/Game/Tools/` y la épica de herramientas dice que la herramienta de terreno está «sin historias todavía» (`production/epics/herramientas-de-trazado.md:191`).
- [FACT] El agua se simula (CPU y GPU), pero su superficie no se dibuja: render 026 sigue `Bloqueada` (`production/stories/render-del-terreno-y-camara/historia-026-superficie-del-agua.md`).
- [FACT] Las plantas de arranque se colocan al generar el mapa (`src/Simulation/MapGeneration/StarterVegetation.cs`, `RiparianVegetation.cs`, `PricklyPearStand.cs`) pero no crecen ni se dibujan: la épica de render de instancias está aplazada con 0 historias (`production/epics/indice.md`).
- [FACT] En una partida no hay ningún colono: el paso de creación de los fundadores es neutro (`src/Simulation/Session/SessionCreation.cs:75-76`, `AbsentCampsiteStep` y `AbsentFoundersStep`). Los procesos de ciclo de vida y necesidades están montados (`src/Simulation/Session/SessionProcesses.cs`), pero corren sobre una población vacía, con fuentes de agua, comida, vivienda y movimiento neutras (`src/Simulation/Session/AbsentPorts.cs`). Es coherente con D129 («MVP sin colonos»).
- [FACT] No llueve: el puerto de lluvia es `AbsentRain` y el tipo de año siempre es `Normal` (`AbsentPorts.cs:66-90`; `SessionPorts.cs:40-42`). El agua de la partida es la del río que entra por el borde y su asentamiento.

[ANALYSIS] Hoy no hay ninguna decisión con consecuencia: un camino no lo usa nadie, el agua no se ve y no se puede desviar, y nada crece. El juego es un visor del valle con una herramienta de caminos muy trabajada.

### 4.2. Lo que está programado pero no conectado al jugador
- [FACT] Hidrología completa en su núcleo: solver por caras, infiltración, cubo de suelo, acuífero, humedad lateral, evaporación de lámina, crecidas y estados de celda (`src/Simulation/Water/`, 54 archivos; `src/WaterGpu/`, 11). Sin lluvia ni clima, solo trabaja con el río.
- [FACT] Terraformación montada en la raíz (`SessionTerraforming.cs`), con lotes, terrazas, taludes, muros, demoler y cancelar (`src/Simulation/World/Terraforming/`, 67 archivos). Se ordena desde comandos o pruebas, no desde la interfaz.
- [FACT] Ciclo de vida y necesidades de los colonos (`src/Simulation/Settlers/`, 77 archivos), montados en la raíz pero sin población (fundadores neutros) y con fuentes vacías; solo se ejercitan en las pruebas.
- [FACT] Guardado y carga, mods (ModApi, carga de ensamblados), textos traducibles inglés y español: hechos en la simulación; menú de guardar y cargar retrasado hasta después del hito (`production/estado.md`, punto b).

### 4.3. Dónde ha ido el trabajo
[FACT] Fichas de historia por épica (`ls production/stories/<épica> | wc -l`, 2026-12-22):

| Épica | Fichas |
|---|---|
| herramientas-de-trazado | 125 |
| terraformacion | 81 |
| hidrologia | 67 |
| render-del-terreno-y-camara | 65 |
| montaje | 52 |
| caminos | 50 |
| registro-de-contenido, generacion-del-mapa | 38 cada una |
| ciclo-de-vida | 32 |
| bucle-y-hash | 30 |
| resto (12 épicas técnicas) | 211 |
| vegetación, suelo, clima, cultivos, zonas, trabajo, edificios, recolección, procesos, progresión | **0** (no hay épica) |

[FACT] `tools/contar-historias.ps1` (2026-12-22): 789 historias, 536 hechas, 46 implementadas sin cerrar, 74 listas, 56 bloqueadas, 43 partidas. El repositorio empieza el 2026-11-19 y tiene 6.317 commits.

[ANALYSIS] En cinco semanas el proyecto ha construido unos cimientos técnicos muy sólidos y documentados, y casi todo el esfuerzo de juego ha ido a la herramienta de trazado de caminos (imán, curvas, guías, uniones, rampas: fichas 038 a 081). Los caminos solo tienen valor jugable cuando hay colonos que andan y cargan, y esa épica (`rutas-y-transporte-de-colonos`) está aplazada con 0 historias. Sus spikes no la descartan, pero no la cierran: SP-6c fue negativo para el campo local de la casa (`docs/30-investigacion/spike-rutas-c.md:163`) y SP-6d, posterior, es parcial: el ocio cercano cabe, pero la jornada entera no cumple el criterio 4 de ADR-0014 (`spike-rutas-d.md:8`).

## 5. Tabla de estado por sistema

Estados del encargo: No investigado, Conceptualizado, Diseñado, En desarrollo, Prototipado, Implementado, Validado, Necesita revisión. «Implementado» aquí quiere decir que el jugador lo usa en el juego; «En desarrollo», que hay código montado que el jugador no usa o usa a medias. Fuentes: cabeceras de las especificaciones, `mapa-de-sistemas.md`, `production/epics/indice.md` y las carpetas de `src/`.

| Sistema | Diseño documentado | Implementación | Estado real | Observaciones |
|---|---|---|---|---|
| partida/tiempo | Sí (aprobado) | Sí | Implementado | Pausa y velocidades en el juego; reloj en pantalla `Implementada` sin cerrar |
| produccion/recursos-y-materiales | Sí | Parcial | En desarrollo | Catálogo y sitios con auditoría de conservación (`ConservationCheck`); montones sin dibujar (épica de instancias aplazada) |
| mundo/generacion-del-mapa | Sí | Sí | Implementado, necesita revisión | Valle, río, meandros, nopalera; el usuario ve el valle «plano» y aparcó el relieve (memoria `project_relieve_aparcado`; `production/informes/rendimiento/diagnostico-relieve-2026-12-19.md`) |
| mundo/clima | Sí | No | Diseñado | `AbsentRain`, `AbsentYearType`: sin lluvia, sin estaciones de lluvia, sin microclima |
| agua/hidrologia | Sí | Parcial | En desarrollo | Núcleo completo y probado; sin lluvia y sin superficie dibujada; 16 historias listas detrás del hito |
| mundo/suelo | Sí | Parcial | Diseñado | Solo la parte hidráulica por sustrato (`SoilLayers`, `SoilBucket`); materia orgánica, pH y salud sin código |
| ecologia/vegetacion | Sí (753 líneas) | Parcial mínima | Diseñado | Solo la colocación inicial; `data/ecology/vegetation/species.jsonc` solo tiene parámetros de colocación (8 especies), ninguno de crecimiento |
| mundo/terraformacion | Sí | Parcial | En desarrollo | Simulación montada; sin herramienta en el juego; épica congelada |
| logistica/caminos | Sí | Sí | Implementado (sin uso) | Se trazan y construyen al instante; nadie los recorre |
| interfaz/herramientas-de-trazado | Sí | Parcial | En desarrollo | Solo caminos; terreno sin herramienta; canales, zonas y edificios sin historias |
| interfaz/camara-y-controles | Sí | Sí | Implementado | — |
| interfaz/idioma-y-textos | Sí | Sí | Implementado | Inglés y español |
| partida/guardado | Sí | Parcial | En desarrollo | Simulación lista; sin menú en el juego |
| partida/opciones-y-mods | Sí | Parcial | En desarrollo | Carga de mods en la simulación; sin menú |
| partida/inicio-y-fin | Sí | Parcial | En desarrollo | Máquina de estados; sin pantalla de creación ni final; sin colonos iniciales en el juego |
| colonos/ciclo-de-vida | Sí | Parcial | En desarrollo | Proceso montado sobre una población vacía (fundadores neutros, `SessionCreation.cs:76`) |
| colonos/necesidades | Sí | Parcial | En desarrollo | Proceso montado sin colonos y con fuentes vacías (`AbsentNeedSources`, `AbsentWaterSource`) |
| colonos/atributos-y-habilidades | Sí | No | Diseñado | Neutro `AbsentAttributesDaily` |
| colonos/trabajo | Sí (con parche del 2026-12-17) | No | Diseñado, necesita revisión | Neutro `AbsentWorkAssign`; la sección G manda sobre el resto del texto (ver sección 6) |
| colonos/transporte | Sí | No | Diseñado, necesita revisión | Épica aplazada; SP-6c negativo (campo de la casa) y SP-6d parcial (criterio 4 de ADR-0014 sin cumplir en la jornada entera) |
| colonos/ocio | Sí | No | Diseñado | — |
| colonos/salud | Borrador | No | Conceptualizado | — |
| colonos/animo, colonos/nutricion | No | No | Conceptualizado | Solo borradores (`colonist-mood.md`, `cooking.md`) |
| produccion/zonas | Sí | No | Diseñado | Pieza central del bucle diario; sin épica |
| construccion/obras | Sí | Parcial | En desarrollo | Obra de caminos hasta «construido»; modo de validación al instante |
| construccion/edificios | Sí (rectangular) | No | Diseñado | Planta libre (D8) aplazada sin nivel |
| produccion/procesos-y-subproductos | Sí | No | Diseñado | — |
| produccion/recoleccion, produccion/mineria | Sí | No | Diseñado | — |
| logistica/almacenamiento | Sí | Parcial | En desarrollo | Acopios de obra; sin almacenes |
| logistica/transporte | Sí | No | Diseñado | A pie en el MVP |
| agua/obras-hidraulicas | Sí | No | Diseñado | Épica aplazada, 0 historias; 6 spikes hechos (S-7 a S-7e) |
| agua/riego | Sí | No | Diseñado | Sin épica |
| agricultura/cultivos | Sí | No | Diseñado | Sin épica |
| agricultura/ganaderia | No | No | Conceptualizado | Borrador `agriculture.md` |
| ecologia/reforestacion | No | No | Conceptualizado | Solo la regla 29 de vegetación (plantación mínima) |
| ecologia/estado-ecologico | No | No | Conceptualizado | — |
| ecologia/fauna | No | No | Conceptualizado | Alpha |
| produccion/cocina, produccion/herramientas | No | No | Conceptualizado | — |
| progresion/investigacion, tecnologias, ruinas | No | No | Conceptualizado | Borradores `tech-tree.md`, `tech-catalog.md` |
| energia/mecanica, vapor-y-carbon, electricidad | No | No | Conceptualizado | Alpha y visión completa |
| interfaz/capas-de-informacion | Sí | No | Diseñado | Ficha del sitio retrasada tras el hito |
| interfaz/avisos | Sí | No | Diseñado | `alerts` figura siempre entre los sistemas ausentes (`SessionProcesses.cs`) |
| interfaz/ciclo-de-luz | Sí | No | Diseñado | Épica `luz-y-entorno` aplazada |
| interfaz/ayuda | No | No | Conceptualizado | — |
| Exploración | Borrador | No | Conceptualizado (aplazado, D22) | — |

Cifras (filas de la tabla): Implementado 5 (uno sin uso); En desarrollo 11; Diseñado 18; Conceptualizado 11 filas, algunas con varios subsistemas. Ningún sistema está **Validado** en el sentido de jugado y aceptado como divertido. [ANALYSIS]

### 5.1. Funcionalidades sin documentación
[FACT] No he encontrado sistemas de juego en `src/` sin especificación. Hay piezas de diagnóstico propias del proceso (`src/Game/Valley/RoadScenarioRunner.cs`, `ValleyFrameProbe.cs`, `prototypes/spike-mapa-visto-desde-arriba/`), documentadas en sus historias. [UNKNOWN] No he revisado `tests/` ni `tools/` uno a uno.

### 5.2. Prototipos
[PROJECT] `prototypes/indice.md`: cinco prototipos de diseño (duración del día, pausa automática, geometría de uniones de caminos, alineación del trazado, vida de un colono observable) y 33 spikes técnicos (agua, rutas, render, guardado, mods, datos, números, traducción). [ANALYSIS] Ninguno pregunta si cuidar un valle, regarlo y verlo recuperarse es divertido, ni cuánta atención pide el primer año.

## 6. Contradicciones

### 6.1. Entre documentos y código o estado real
| # | Contradicción | Dónde | Etiqueta |
|---|---|---|---|
| C1 | El bloque fundacional debía validarse «antes que cualquier otro subsistema», pero ciclo de vida (21 hechas) y necesidades (15) se programaron antes de tener agua dibujada o herramienta de terreno | `mapa-de-sistemas.md`, «Bloque fundacional»; `production/epics/indice.md` | [FACT] |
| C2 | Retirada tras la revisión previa: no es una contradicción. El primer hito es «MVP sin colonos» (D129) y la partida no crea ninguno (fundadores neutros); los procesos de colonos están montados sobre una población vacía, lo que es coherente con D129. Lo que sí queda es C1: se programaron antes que el bloque fundacional | `production/estado.md`; `SessionCreation.cs:75-76` | [FACT] |
| C3 | `production/estado.md` dice «Última actualización: 2026-12-16» y 621 historias; el recuento del 2026-12-22 da 789. El índice de épicas suma 582 | `production/estado.md:3,8`; `production/epics/indice.md:35` | [FACT] |
| C4 | La herramienta Terreno tiene botones en el panel, pero no hay herramienta detrás | `src/Game/Tools/ToolPanel.cs:66-71`; `production/epics/herramientas-de-trazado.md:191` | [FACT] |
| C5 | `species.jsonc` solo tiene parámetros de colocación; el esquema de especie de la especificación tiene decenas (rangos de humedad, `kc`, rebrote, dispersión, heladas) | `data/ecology/vegetation/species.jsonc`; `ecologia/vegetacion/especificacion.md`, «Parámetros» | [FACT] |
| C6 | La hidrología aprobada depende de la lluvia y el tipo de año de clima; en la partida ambos son neutros: el ciclo del agua solo tiene río | `agua/hidrologia/especificacion.md`; `AbsentPorts.cs` | [FACT] |
| C7 | El principio «el estado del mundo se ve en el mundo» no se cumple todavía en nada ecológico: ni el agua ni las plantas se dibujan | `pilares.md`; render 026; épica `render-de-instancias` | [FACT] |

### 6.2. Entre documentos
| # | Contradicción | Dónde | Etiqueta |
|---|---|---|---|
| D1 | El ejemplo del pilar 1 «talar la ladera … aumenta la erosión justo debajo» no tiene soporte: no hay erosión en el MVP y nadie la ha planificado después | `pilares.md:52`; `mundo/suelo/especificacion.md:96` (lo reconoce) | [PROJECT] |
| D2 | El lore pide «reducir la erosión», «crear humedales», «introducir microorganismos» y «recuperar corredores ecológicos» como intervenciones del jugador; ninguna tiene especificación | `lore.md` §6.5 | [PROJECT] |
| D3 | El lore dice que «la diversidad de hábitats es un indicador más importante que la cobertura vegetal total»; no hay medida de diversidad ni de hábitat (estado ecológico y fauna sin especificación) | `lore.md` §6.3 | [PROJECT] |
| D4 | La nota final de `pilares.md` dice que la asignación es automática y lo manual opcional (2026-11-27); D41 (2026-12-17) la hace manual hasta tener organizador. La tabla de anti-pilares sí está actualizada | `pilares.md:228` frente a `pilares.md:278` | [PROJECT] |
| D5 | `colonos/trabajo` describe la asignación automática en sus secciones A a F y la manual en la G, que «manda sobre cualquier otra parte». El texto aprobado se contradice a sí mismo y depende de una regla de precedencia | `colonos/trabajo/especificacion.md:24,27,87` | [PROJECT] |
| D6 | El organizador de D41 cambia todo el bucle diario, pero no tiene especificación propia; aparece como reglas 36 a 43 de trabajo | `descripcion-del-juego.md` D41; `colonos/trabajo/especificacion.md:24` | [ANALYSIS] |
| D7 | `descripcion-del-juego.md` §5 y D19: el jugador elige el tamaño (4 a 8 km); `pantallas.md` dice «tamaño fijo» y la arquitectura limita las rutas a 4 km hasta medir | `revision-cruzada-2026-11-30.md` D-A8; `rendimiento.md:67` | [PROJECT] |
| D8 | «El verano es la estación crítica» y «la comida no se estropea»: el acopio anula la tensión estacional | `descripcion-del-juego.md` §3; `revision-cruzada-2026-11-30.md` D-A2 | [PROJECT] |
| D9 | «Las especies de clima húmedo … el ecosistema tiene que merecerlas» (D24); en el MVP no hay semillas de ellas en el valle hasta que las traigan la reforestación o la exploración, ambas sin especificación | `descripcion-del-juego.md` §4; `ecologia/vegetacion/especificacion.md` regla 2 | [PROJECT] |
| D10 | Vegetación sigue nombrando «mundo/suelo (borrador)» en su tabla de dependencias, con suelo aprobado | `ecologia/vegetacion/especificacion.md:520` | [FACT] |
| D11 | `mapa-de-sistemas.md` sigue diciendo que ADR-0020 y 0021 están «sin propagar» y fecha su resumen el 2026-12-03 | `mapa-de-sistemas.md:26,68-69` | [FACT] |

### 6.3. Entre el encargo y la visión aprobada
[PROJECT] El texto del encargo no coincide del todo con los documentos aprobados. No se elige versión; se deja anotado para la sesión C:

| Encargo | Visión aprobada |
|---|---|
| Seis pilares, con «Exploración» como pilar 6 (`encargo.md:57-64`) | Cinco pilares; la exploración se aplaza (D22) y es «fuera de alcance» (`pilares.md`) |
| Influencias estéticas de ciencia ficción y steampunk (`encargo.md:53`) | Anti-pilar «sin estética steampunk decorativa: solarpunk, reparable y modular» (`pilares.md`) |
| «No se contempla … vehículos como elementos jugables convencionales» (`encargo.md:55`) | Carros con animales (Alpha) y ferrocarril de vapor (visión completa) en `logistica/transporte`; el lore solo prohíbe vehículos modernos funcionales |
| La recuperación «debe influir profundamente en la economía, la supervivencia, la progresión, las posibilidades de construcción» | La progresión no tiene diseño; la ecología llega a la economía por la leña, la madera, la fruta y el rendimiento de los cultivos ([interacciones-entre-sistemas.md](interacciones-entre-sistemas.md)) |

## 7. Lo que no se ha podido mirar
- [UNKNOWN] El juego en marcha: no se ha ejecutado (orden de la sesión). Lo visible sale de capturas de hace tres días.
- [UNKNOWN] Las 789 fichas una a una; se han leído por estados y recuentos.
- [UNKNOWN] El PDF de referencias visuales (`borradores/The_Grass_Referencias_Visuales.pdf`), que la propia descripción dice no haber leído.
- [UNKNOWN] Si los parámetros propuestos de vegetación, suelo y cultivos dan las curvas que prometen: ningún soak los ha corrido porque no hay código.
