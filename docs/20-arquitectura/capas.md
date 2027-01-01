---
titulo: Arquitectura — ensamblados, capas y dueños
sistema: arquitectura
estado: borrador
fecha: 2027-01-01
relacionados:
  - docs/40-decisiones/adr-0025-archivos-de-guardado.md
  - docs/40-decisiones/adr-0026-identificadores-en-ingles.md
  - docs/40-decisiones/adr-0027-traduccion.md
  - docs/40-decisiones/adr-0022-avisos.md
  - docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md
  - docs/40-decisiones/adr-0021-modapi-y-mods.md
  - docs/40-decisiones/adr-0024-secuencia-de-creacion-de-la-partida.md
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/40-decisiones/adr-0003-comandos.md
  - docs/40-decisiones/adr-0007-datos-y-convenciones.md
  - docs/40-decisiones/adr-0009-generacion-del-mapa.md
  - docs/40-decisiones/adr-0011-presentacion-sin-godot.md
  - docs/40-decisiones/adr-0012-guardado-y-carga.md
  - docs/40-decisiones/adr-0013-humedad-y-acuifero.md
  - docs/40-decisiones/adr-0016-geometria-compartida.md
  - docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md
  - docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md
  - docs/40-decisiones/adr-0017-render-del-terreno.md
  - docs/40-decisiones/adr-0018-render-de-instancias.md
  - docs/40-decisiones/adr-0019-luz-sombras-y-entorno.md
  - docs/40-decisiones/adr-0028-asignacion-con-rutas.md
  - docs/20-arquitectura/revision-arquitectura-2026-12-02.md
  - docs/00-vision/descripcion-del-juego.md
---

# Ensamblados, capas y dueños

> **Actualizado 2026-12-01 con SP-2..5 y ADR-0002..0007:** se añade el ensamblado `TheGrass.Content` (ADR-0007, aprobado) al diagrama y a la tabla de referencias; los dueños de bucle y comandos recogen ADR-0002 y ADR-0003 (borradores con decisiones del usuario confirmadas).

> **Actualizado 2026-12-02 con ADR-0009, 0012, 0013 y SP-1b/7b/9:** `TheGrass.Presentation` decidido (ADR-0011, aprobado); dueños del guardado (ADR-0012: sección `mod:<id>` y huella), de la humedad (ADR-0013) y de la normalización de la semilla (ADR-0009). ADR-0002 y 0003, aprobados.

> **Actualizado 2026-12-02 (2) con la revisión de arquitectura y ADR-0016 (aprobado):** módulo `TheGrass.Simulation.Geometry` y lectores de captura `TheGrass.Simulation.Preview` dentro de `Simulation` (sin ensamblado nuevo); hilo de trabajo de `Presentation` para la vista previa; `SimCli → Presentation` en el diagrama de ensamblados; dueño nuevo «geometría»; decisión 13 (mods en el MVP) cerrada.
> **Actualizado 2027-01-01 (nota de ADR-0016):** `Simulation.Preview` guarda solo lo común a los planos; lo que junta los lectores de los sistemas está en `Simulation.Preview.Captures`, por encima de ellos.

> **Actualizado 2026-12-03 con ADR-0022 (aprobado):** el núcleo de los avisos (identidad, F2, escalada, vivos e inundaciones) es un sistema de `Simulation`, con hash y guardado; la lista, el historial y F1 son de `Presentation`. Pregunta 3, resuelta.

> **Actualizado 2026-12-03 con ADR-0020, 0021 y 0024 (aprobados):** los tipos numéricos exactos viven en `ModApi` (`TheGrass.ModApi.Numerics`); el **cargador de mods sin Godot va en `Content`** y el anfitrión en `Simulation`; `Game` conserva `.pck`, rutas y gestor. Fila de canales (ADR-0020) y creación de la partida (ADR-0024).

> **Actualizado 2026-12-06 con ADR-0025, 0026 y 0027 (aprobados):** `Content` escribe los guardados con `AtomicFileWrite` (carpeta nueva `src/Content/Saves/`, ADR-0025 D5) y lee los PO del juego y de los mods (carpeta nueva `src/Content/Locale/`, ADR-0027 N3 y N11); `Presentation` valida y compone los textos (carpeta nueva `src/Presentation/Text/`) y es el único que referencia la librería ICU, que añade la primera historia que la use (ADR-0027 N2 y N11); `Simulation` y `ModApi` no llevan textos, claves de idioma, rutas ni carpetas. Los identificadores técnicos que cite este documento van en inglés (ADR-0026); los que quedan en español en este documento se pasarán a inglés en la pasada de su sistema.

> **Actualizado 2026-12-07 con ADR-0014, 0015, 0017, 0018, 0019 y 0028 (aprobados):** ningún ensamblado nuevo. Una dependencia de terceros nueva, **Terrain3D 1.1.0** (complemento de Godot, solo en `Game`, detrás de `ITerrainView`; ADR-0017 D1). Rutas, índices y asignación van en `Simulation`; el render se reparte entre `Presentation` (qué se dibuja: listas, niveles, luz, degradación) y `Game` (dibujo). Estado nuevo de caminos y de colonos/transporte en la tabla de dueños.

> **Actualizado 2027-01-01 (decisión del usuario, opción B):** los **caminos pasan de Núcleo a Funcionalidad**, por encima de la terraformación (ver la nota de «Capas lógicas de la simulación»). Además, `tools/SimCli` y `tests/Presentation.Tests` ya existen, y se pone al día lo que comprueba el test de arquitectura. Detalle: `production/informes/revisiones/propuesta-manifiesto-2027-01-01.md`.

Fase 3 de `/create-architecture`. Los ensamblados están decididos por los ADR citados. Mods en el MVP (decisión 13 de `vision-general.md`, cerrada el 2026-12-02): solo el registro de contenido con parches y la frontera de `ModApi`, sin cargador.

## Ensamblados (premisa)
| Ensamblado | Qué contiene | Puede referenciar | No debe nunca referenciar |
|---|---|---|---|
| `TheGrass.ModApi` (`src/ModApi`) | Contratos públicos con versión: lectura del estado publicado, comandos, anuncios, azar (`IModRandom`), avisos, gancho de guardado; y los **tipos numéricos exactos** (`TheGrass.ModApi.Numerics`: cantidades, `Ratio`, acumulador, `DetMath`, distribuciones), una sola implementación que usa también `Simulation` (ADR-0021 D1) | Solo la BCL de .NET | Godot, `Simulation`, `Game` |
| `TheGrass.Simulation` (`src/Simulation`) | Toda la regla de juego: Base, Núcleo y Funcionalidad; tipos del registro de contenido (`ContentSet`, `ResourceDef`…) y su hash; gemela del agua (`CpuWaterSolver`); `Apportion`, `StableHash`, `KeyedRandom`; el **anfitrión de mods** (`TheGrass.Simulation.Mods`: fase 4, comandos y avisos retenidos, `fallo_de_mod`; sin reflexión, archivos ni reloj; ADR-0021 D2); el orquestador de creación de la partida (ADR-0024); ejecutor del bucle; la biblioteca de geometría del dominio `TheGrass.Simulation.Geometry` (enteros de milímetro; la usan los manejadores de comandos y, por la referencia `Presentation → Simulation`, las herramientas), los evaluadores puros de cada dueño de un plano y los lectores de captura `TheGrass.Simulation.Preview` (ADR-0016 D1 y D8). Sin `float`, salvo el caudal por cara del agua como almacén (lista nominal y cerrada en el test de arquitectura) | `ModApi` | Godot, `WaterGpu`, `Content`, `Game`, `Presentation` |
| `TheGrass.Content` (`src/Content`, ADR-0007; la crea la primera historia de datos, con permiso del usuario) | Lectura de `data/` y de los mods de datos (JSONC), migración por versión de esquema, validación con JsonSchema.Net 7.4.0 (única dependencia externa del proyecto), composición de capas y parches; construye el `ContentSet` tipado e inmutable; **cargador de mods sin Godot** (`TheGrass.Content.Mods`: carpetas, manifiesto, versiones y orden, huella, inspección y carga del ensamblado en su contexto; ADR-0021 D2 a D5; llega en el vertical slice); **escritura atómica de los guardados** (`src/Content/Saves/`: `AtomicFileWrite`, temporales, barrido y saneado de nombres; todo guardado a disco, del juego o de SimCli, pasa por ella; `Game` decide la carpeta, cuándo se barre y qué mensaje se enseña; ADR-0025 D5); **lector de los PO** del juego y de los mods (`src/Content/Locale/`: lector propio del subconjunto de ADR-0027 D3, valida la forma, funde las capas por clave y entrega por idioma una lista de entradas en tipos de la BCL; no interpreta patrones ICU ni compone; ADR-0027) | `Simulation` y `ModApi` (solo los tipos que construye), JsonSchema.Net | Godot, `Game`, `WaterGpu`, `Presentation` |
| `TheGrass.WaterGpu` (`src/WaterGpu`, ADR-0001 D13; se crea con la primera historia del agua) | Solo `GpuWaterSolver : IWaterSolver` y sus sombreadores | `Simulation` (el contrato), GodotSharp | `data/`, reglas, decisiones de subpasos |
| `TheGrass.Presentation` (`src/Presentation`, ADR-0011; la crea la primera historia que la use, con permiso del usuario) | Lógica de presentación probable sin Godot: estado de las herramientas, historial e imán; cámara, selección y gestos con tiempo inyectado; curva de luz y filtro; modelo de vista del panel y la lista; estado del menú de opciones; recorte y normalización NFC de la semilla (ADR-0009 D7, la usa también SimCli); punto bajo el cursor, guías de alineación, cola de consultas de vista previa y su **hilo de trabajo** (`IPreviewExecutor`, con versión en línea para tests; ADR-0016 D7): es el único hilo propio de `Presentation`, solo toca capturas inmutables de lo publicado y ejecuta evaluadores puros de `Simulation`; el resto sigue en el hilo principal; **textos** (`src/Presentation/Text/`: recibe las entradas de `Content`, valida patrones, plurales, géneros y metadatos y compone con `ITextCatalogue`; es el único ensamblado que referencia la librería ICU, que añade la primera historia que la use; no lee archivos; ADR-0027) | `Simulation` (lectura, comandos, `Simulation.Geometry` y evaluadores), `ModApi`, la librería ICU | Godot, `Content`, `Game` |
| `TheGrass.Game` (`src/Game`) | Escenas, nodos, render, entrada, audio, archivo de ajustes, ruta `user://mods`, validación y montaje de los `.pck`, gestor de mods, confirmación de código y diagnósticos (no carga ensamblados por su cuenta); enlaza `Content` con `Simulation` al arrancar; enlaza también `Content` (PO) con `Presentation` (textos) y pinta (ADR-0027); adaptador de terreno con Terrain3D 1.1.0, único que lo nombra (ADR-0017 D1) | Todo lo anterior, GodotSharp y el complemento Terrain3D | — |
| `tools/SimCli` | Simulación sin ventana: semilla, días, hash (total y por sistema), coste por paso; ejecutor en línea con `CpuWaterSolver` | `Simulation`, `ModApi`, `Content`, `Presentation` (solo para la normalización de la semilla) | Godot, `WaterGpu` |
| `tests/Simulation.Tests` (existe) y `tests/Presentation.Tests` (ADR-0011) | xUnit; el test de arquitectura impide referenciar Godot desde `Simulation`, `ModApi` y `Presentation` | Lo que prueban | — |

**Carpetas de código autorizadas el 2026-12-07** (permiso del usuario, R15; `production/informes/decisiones-2026-12-07.md`): `src/Simulation/Indexing/`, `src/Simulation/Routing/`, `src/Presentation/Instances/` y `src/Game/Instances/`, cada una con su carpeta de tests. Las crea la historia que las use, no antes.

Fronteras de prueba (revisión del lead-programmer): `ISimulationView` (lo que lee la presentación) y la fuente de tiempo real inyectable se definen en `Simulation` o en `Presentation`, nunca en `Game`. El test de arquitectura (`tests/Simulation.Tests`) impide Godot en `Simulation`, `ModApi` y `Presentation`, y `Presentation` y `Simulation` en `ModApi`. `Directory.Build.props` activa `TreatWarningsAsErrors` y `Nullable` (`.claude/rules/codigo.md`). Reglas que el test de arquitectura suma desde el 2026-12-02: sin `float` ni `MathF` en `Simulation` y `ModApi`, salvo la lista nominal y cerrada de tipos de estado del agua que guardan el caudal por cara (ADR-0004, nota posterior); sin `float` ni trascendentes en `Simulation.Geometry`; y un evaluador de plano solo recibe interfaces de lectura (ADR-0016, criterio 6 y D8).

Mods de código: solo `ModApi` (CLAUDE.md). Se ejecutan dentro de la simulación: el punto de entrada (`Game`, SimCli o un test) los carga con `Content` y entrega las instancias al anfitrión, que los llama con aislamiento (`mods.md`, ADR-0021 D2). Un `AssemblyLoadContext` coleccionable por mod comparte solo `ModApi`.

## Capas lógicas de la simulación
Las capas fijan el sentido de las dependencias en tiempo de compilación: una capa solo conoce las de abajo. Dentro del paso las lecturas cruzadas se resuelven por el orden de fases y por lo publicado el paso o el día anterior (mapa de sistemas, «Ciclos y cómo se rompen»), no por referencias hacia arriba: un sistema de abajo que necesita algo de uno de arriba lo recibe como dato publicado detrás de una interfaz definida abajo.

- **Base:** bucle y calendario (`partida/tiempo`), cola de comandos, azar por clave, números exactos, geometría del dominio (`Simulation.Geometry`: primitivas en enteros de milímetro, sin estado; ADR-0016 la sitúa en «Núcleo y Presentación» y aquí va abajo porque la usan caminos, terraformación, obras hidráulicas, zonas y edificios), registro de contenido y validación de `data/`, publicación, guardado y hash, estado de la partida (`partida/inicio-y-fin`, parte de estado), recursos y materiales (catálogo y traspasos).
- **Núcleo — mundo:** rejilla del terreno, generación del mapa, agua (contrato, planificador, gemela, publicación), clima, suelo, vegetación, avisos (núcleo: registro en la simulación; los emisores publican por `IAlertSink`, definido abajo; ADR-0022).
- **Núcleo — economía y colonia:** almacenamiento, zonas, obras, edificios, recolección, minería, logística/transporte; atributos, necesidades, trabajo, ciclo de vida, colonos/transporte.
- **Funcionalidad:** terraformación (sus reglas de plano y tramo; la altura es de la rejilla), caminos (por encima de terraformación: le encargan sus obras), procesos, obras hidráulicas, riego, cultivos, ocio, inicio y fin (secuencia de creación y final).
- **Presentación** (`Presentation` y `Game`): cámara y controles, herramientas de trazado (base y extensión), capas de información y panel del colono, avisos (en `Presentation`: lista, orden, agrupación, nuevo/visitado/descartado, historial, F1; el planificador decide la pausa; en `Game`: panel y sonido), ciclo de luz, opciones y mods, pantallas de creación y final.

**Decisión del usuario, 2027-01-01 (opción B): los caminos van por encima de la terraformación.** Caminos conoce la terraformación y le encarga sus obras; la terraformación no conoce los caminos. Lo que está en Núcleo y necesita algo de los caminos (vegetación, avisos, colonos/transporte, logística) lo recibe por una interfaz definida abajo, nunca por una referencia a `Simulation.Roads`. Hoy solo lo incumple la vegetación, por `IRoadSurfaceReader`: lo arregla calidad-de-codigo 058. El campo «Capa: Núcleo» de ADR-0014, que cubre también la rejilla de rutas de caminos, es anterior a esta decisión y no se ha cambiado.

Nota: el mapa de sistemas pone terraformación en Funcionalidad y obras en Núcleo; obras ejecuta tramos de terraformación a través de un contrato (`ITramoEmitter`, interno), no al revés. La altura y la columna de estratos son estado de la rejilla (Núcleo), que terraformación y minería cambian por comando.

## Dueños: qué posee, expone y consume cada módulo
«Posee» es dueño único (nadie más lo escribe; los demás envían comandos). «Expone» es lectura publicada y comandos que acepta. Godot solo aparece en Presentación y `WaterGpu`.

| Módulo | Posee | Expone | Consume |
|---|---|---|---|
| tiempo (bucle) | Contador de pasos, calendario, cola de órdenes en pausa, registro de órdenes | Fecha, hora, días naturales, anuncios de día/estación/año, k | Comandos (para sellar), datos de calendario |
| comandos | Cola única con `CommandKey` (paso, etapa, instante, origen, emisor, secuencia), contadores de secuencia, registro de dueños de entradas y salidas | `Emit` por emisor, `Submit` del jugador (buzón sellado por paso), resultado (aplicado/rechazado con motivo, un paso) | Manejadores de cada dueño (`Validate`/`Apply`) |
| azar | Nada (derivación sin estado) | `H(semilla, entidad, día, propósito, índice)` | Semilla |
| guardado (ADR-0012) | El formato del archivo y su coordinación (copia en la frontera, escritura en otro hilo); no posee estado de juego | Guardar y cargar sobre un `Stream` que da el anfitrión | `ISavableState` de cada dueño (exporta, importa y reconstruye lo suyo), sección `mod:<id>` por el gancho de ADR-0021 D9, cabecera con mods, versiones, orden y la huella de contenido por mod (ADR-0021 D9); bytes opacos `presentacion` fuera del hash |
| geometría (`Simulation.Geometry`, ADR-0016) | Nada (funciones puras sin estado) | Forma canónica de un trazo (rectas y arcos), ajuste del trazo libre, muestreo, polígonos y partición de tramos y uniones con cota e identificador, huella en celdas y caras (E1, E2), `ClosestPointOnAxis`, primitivas del paso, `GeoRound` | Puntos en `Mm2`, parámetros de `data/` ya convertidos a enteros |
| vista previa (`Simulation.Preview` y evaluadores, ADR-0016 D8) | Nada: no escribe estado ni entra en el hash | Un evaluador puro por dueño de plano (caminos, terraformación, obras hidráulicas, zonas, edificios), el mismo que llama su manejador en `CanApply`; huella de la parte estructural | Interfaces de lectura (`ITerrainReader` y equivalentes), sobre el estado real o sobre la captura de lo publicado |
| registro de contenido | Tablas tipadas de `data/` con IDs enteros (los tipos viven en `Simulation`; `TheGrass.Content` las construye) | Consultas por ID, hash de datos (SHA-256) | `data/` base y mods, vía `Content` |
| rejilla del terreno | Altura, columna de estratos, ocupación, referencia de F3, entidades sobre la rejilla (muros, paredes, escalones, acopios) | Altura y estratos por celda, trozos sucios, comandos `editar_tramo`, `extraer_celda` | Generación (estado inicial) |
| generación | Nada tras crear (estado inicial entregado) | Mapa estático del agua, forma del valle, registro de correcciones | Semilla, `data/` |
| agua | `WaterState` y agua del suelo (`W_f`, resto, lluvia pendiente) en el solver; en la CPU, acuífero por tramo, capa dispersa de aportes, saldos de agua retirada por sistema, estados diarios (días sin lámina) | Resumen por trozo (k − R, R = 8), lámina completa con su paso, bandas para caminos, foto diaria de humedad y vista de humedad para riego (ADR-0013), acuífero | Cotas efectivas, canales de cara, lluvia y ET0 (clima), extracciones y aportes |
| clima | Tipo de año, tormentas, tiempo del día, foto del microclima | Lluvia por paso, ET0, temperatura, viento, microclima por celda | Relieve, cobertura (vegetación), lámina y humedad (agua) del día cerrado |
| suelo | `mo_pct`, `ph`, salud, capa fértil | Salud 0–100, propiedades hidráulicas por sustrato | Humedad (agua), aporte y cobertura de ayer (vegetación), enmiendas (comando) |
| vegetación | Plantas (especie, edad, posición, fruta), herbácea | Cobertura, consumo de agua, aporte de materia orgánica, índice de plantas | Suelo, agua, clima, comandos talar/retirar/plantar |
| recursos | Cantidades de cada sitio por recurso (Σ q, Σ q·a) y traspasos | Existencias por sitio, comandos de traspaso indivisible | Catálogo |
| almacenamiento | Celdas, límites, prioridad, estado y sitio apartado de cada almacén | Índice de huecos por recurso y prioridad | Recursos, zonas |
| zonas | Capas de zona urbana y de explotación por celda, Bosque de difuntos, asignaciones | Celdas de una zona, aforo y capacidad al leerse | Edificios, almacenamiento |
| obras | Encargos, tramos, avance | Puestos de obra publicados, eventos de tramo terminado | Recursos, trabajo (horas) |
| edificios | Edificios, etapas, huellas | Capacidades, cota elevada por celda (al agua), Anegado | Obras, zonas, agua |
| recolección, minería | Áreas, reservas de planta o celda, hueco pendiente | Puestos, kilos o volumen producidos (comandos a recursos y a la rejilla) | Vegetación, rejilla, zonas, trabajo |
| logística/transporte | Demandas, viajes, cargas en la mano | Puestos de acarreo | Almacenamiento, recursos, colonos/transporte |
| caminos | Red (nodos y tramos con sus primitivas enteras: solo eso es estado; polilínea, polígonos, celdas e índice por trozo son derivados, ADR-0016 D3), uso, barro, estados, φ por paso y sentido, componentes; rejilla de rutas (derivada) y los números `RouteGridStep` y `DailyChangeStep` (estado, ADR-0014 D3) | Coste por sitio y sentido, zona conectada en O(1), avisos de corte, red con sus piezas como objeto inmutable publicado (nota de ADR-0010) | Rejilla, agua (bandas; H del mismo día para el barro), obras, geometría |
| colonos/transporte | Posición (celda + fracción y bit `OnDeck`), rutas, cola de rutas, caché y campos (derivados), llegada y respuestas de coste (ADR-0014) | Posición, estado «anda», llegada, respuestas de coste, comando de colocación y `settler_transport.request_path_cost` | Caminos, atributos (velocidad) |
| atributos | Valores innatos, ganancia, declive, último día de práctica | Valor efectivo al leer, habilidad base | Horas por puesto (trabajo), edad (ciclo de vida) |
| necesidades | Niveles, horas de agotamiento, plazas, servicio en curso, jornada del día | Estado de cada necesidad, demanda de servicio | Recursos, clima (frío), agua visible |
| trabajo | Puestos, asignaciones, fijaciones, cupos, horas de hoy | Puesto y motivo por colono (texto traducible) | Zonas, obras, atributos, necesidades, colonos/transporte |
| ciclo de vida | Fichas (vivos y fallecidos), parejas, gestaciones, árboles pendientes | Edad (al leer), padres, pareja, nombre, comandos `nacer`/`morir` | Atributos (salud efectiva), zonas, vegetación |
| procesos | Ciclos en curso, lotes en maduración, acumuladores por puesto | Puestos, reservas | Recursos, trabajo |
| obras hidráulicas | Acequias (trazo canónico, tipo, pendiente, soleras fijadas; la cadena de caras es derivada, ADR-0020 D2), compuertas, pozos, shadufs; la tabla de caras con canal es de la rejilla | `ChannelEdits` al agua; extracciones, traslados y depósitos por entrada (D7) | Rejilla, obras |
| riego | Nada propio salvo el agua llevada por un colono (saldo) | Tareas de riego | Agua, obras hidráulicas, cultivos |
| cultivos | Celdas con cultivo (disperso), rotación por zona | Cobertura y consumo de cultivo, cosecha | Suelo, agua, clima, zonas, trabajo |
| ocio | Rejilla de paseo, intenciones | Destinos de paseo | Necesidades, trabajo, caminos, colonos/transporte |
| avisos (simulación, ADR-0022) | Búfer de publicaciones del paso, identidad, F2 y escalada, registro de vivos, huellas de islas en espera, registro de inundaciones de la estación (con hash y guardado) | `IAlertSink` para los emisores; sucesos y tabla de vivos publicados; críticas y escaladas en el resultado del paso | Todos los emisores; sitios que entran y salen de Inundado (hidrología); vecindad y huellas (caminos, ADR-0014) |
| avisos (`Presentation`) | Lista, historial y su tope, nuevo/visitado/descartado, F1 (se guardan en la sección `presentacion`, fuera del hash) | Lista ordenada y agrupada para `Game`; visitar y descartar no son comandos | Sucesos y tabla de vivos publicados; respuesta del planificador sobre la pausa |
| inicio y fin | Estado de la partida (Sin partida, Creando, En curso, Terminada), resumen; orquestador de creación con pasos en orden fijo (ADR-0024) | Estado y fases de creación | Generación, ciclo de vida |
| Presentación | Estado de herramientas (plano en curso, historial, imán, guías), cola de consultas de vista previa y sus capturas (`WorldCapture`), cámara, selección, filtro de luz, preferencias de sesión, ajustes del jugador | `ViewInterest` con la región de la herramienta abierta (no es comando ni estado) | Publicación de la simulación; `Simulation.Geometry` y evaluadores; comandos hacia ella |

APIs de Godot por módulo de Presentación (estado de verificación en `vision-general.md`): `Camera3D` y rayo contra la rejilla de alturas (no contra la física; TR-camara-001), `InputMap` y eventos de entrada, `Control` para la interfaz, `DirectionalLight3D` y `Environment`, `MultiMeshInstance3D` y rangos de visibilidad, Terrain3D detrás de `ITerrainView`, `ProjectSettings.LoadResourcePack` para mods.
Espacios de nombres compartidos dentro de `Simulation` (ADR-0014 D1, ADR-0015, ADR-0028): `Simulation.Routing` (lo usan caminos y colonos/transporte), `Simulation.Indexing` y `Simulation.Assignment`.

## Diagrama de dependencias (compilación)
```
                 ┌───────────────────────── Presentación (Game, Presentation) ──────────────────────────┐
                 │ cámara · trazado · capas/panel · avisos(vista) · ciclo de luz · opciones/mods · pantallas │
                 └───────────────▲─────────────── lee publicación · envía comandos ──────────────────────┘
Funcionalidad:  terraformación ◀─ caminos · procesos · obras hidráulicas · riego · cultivos · ocio · inicio y fin
                 ▲
Núcleo/colonia: almacenamiento · zonas · obras · edificios · recolección · minería · logística
                atributos · necesidades · trabajo · ciclo de vida · colonos/transporte
                 ▲
Núcleo/mundo:   rejilla del terreno · generación · agua ◀─ IWaterSolver (gemela | WaterGpu) · clima · suelo · vegetación · avisos (registro)
                 ▲
Base:           tiempo/bucle · comandos · azar · números exactos · geometría · registro de contenido · publicación · guardado/hash · recursos

Ensamblados (compilación; A ──▶ B = «A referencia a B»):
  ModApi ◀── Simulation ◀── Content (JsonSchema.Net; cargador de mods)      Simulation ↛ Content
  mods de código ──▶ ModApi (y nada más del juego)
  Presentation ──▶ Simulation (lectura, comandos, Simulation.Geometry, evaluadores), ModApi, librería ICU/MessageFormat (solo Presentation; ADR-0027)
  WaterGpu     ──▶ Simulation (contrato IWaterSolver), GodotSharp
  Game         ──▶ Presentation, Content, WaterGpu, Simulation, ModApi, GodotSharp, Terrain3D 1.1.0 (complemento; ADR-0017)
  SimCli       ──▶ Simulation, ModApi, Content, Presentation (solo la normalización de la semilla, ADR-0009 D7)
  Game y SimCli enlazan Content con Simulation al arrancar

Hilos (ejecución):
  hilo de simulación (ADR-0002 D7)  ──publicación inmutable──▶  hilo principal (Game, Presentation: fantasma en el fotograma)
  hilo principal ──captura inmutable + plano──▶ hilo de trabajo de Presentation (vista previa, ADR-0016 D7) ──resultado en una casilla──▶ OnFrame
```

## Preguntas abiertas
1. Cerrada (ADR-0011): `TheGrass.Presentation` y `tests/Presentation.Tests`.
2. [PREGUNTA] Recursos en Base (el mapa de sistemas lo pone en Base; aquí también, porque casi todo traspasa recursos).
3. Cerrada (ADR-0022 D1, aprobado el 2026-12-03; TR-avisos-001): identidad, F2, escalada y registros en `Simulation`; lista, historial y F1 en `Presentation`; sonido en `Game`.
