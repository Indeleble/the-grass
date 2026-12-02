---
titulo: Arquitectura — ensamblados, capas y dueños
sistema: arquitectura
estado: borrador
fecha: 2026-11-30
relacionados:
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
  - docs/00-vision/descripcion-del-juego.md
---

# Ensamblados, capas y dueños

> **Actualizado 2026-12-01 con SP-2..5 y ADR-0002..0007:** se añade el ensamblado `TheGrass.Content` (ADR-0007, aprobado) al diagrama y a la tabla de referencias; los dueños de bucle y comandos recogen ADR-0002 y ADR-0003 (borradores con decisiones del usuario confirmadas).

> **Actualizado 2026-12-02 con ADR-0009, 0012, 0013 y SP-1b/7b/9:** `TheGrass.Presentation` decidido (ADR-0011, aprobado); dueños del guardado (ADR-0012: sección `mod:<id>` y huella), de la humedad (ADR-0013) y de la normalización de la semilla (ADR-0009). ADR-0002 y 0003, aprobados.

Fase 3 de `/create-architecture`. Los ensamblados están decididos por los ADR citados; los mods en el MVP siguen abiertos (decisión 13 de `vision-general.md`).

## Ensamblados (premisa)
| Ensamblado | Qué contiene | Puede referenciar | No debe nunca referenciar |
|---|---|---|---|
| `TheGrass.ModApi` (`src/ModApi`) | Contratos públicos con versión: lectura del estado publicado, comandos, anuncios, azar, gancho de guardado, registro de opciones y acciones | Solo la BCL de .NET | Godot, `Simulation`, `Game` |
| `TheGrass.Simulation` (`src/Simulation`) | Toda la regla de juego: Base, Núcleo y Funcionalidad; tipos del registro de contenido (`ContentSet`, `ResourceDef`…) y su hash; gemela del agua (`CpuWaterSolver`); `DetMath`; ejecutor del bucle | `ModApi` | Godot, `WaterGpu`, `Content`, `Game`, `Presentation` |
| `TheGrass.Content` (`src/Content`, ADR-0007; la crea la primera historia de datos, con permiso del usuario) | Lectura de `data/` y de los mods de datos (JSONC), migración por versión de esquema, validación con JsonSchema.Net 7.4.0 (única dependencia externa del proyecto), composición de capas y parches; construye el `ContentSet` tipado e inmutable | `Simulation` y `ModApi` (solo los tipos que construye), JsonSchema.Net | Godot, `Game`, `WaterGpu`, `Presentation` |
| `TheGrass.WaterGpu` (`src/WaterGpu`, ADR-0001 D13; se crea con la primera historia del agua) | Solo `GpuWaterSolver : IWaterSolver` y sus sombreadores | `Simulation` (el contrato), GodotSharp | `data/`, reglas, decisiones de subpasos |
| `TheGrass.Presentation` (`src/Presentation`, ADR-0011; la crea la primera historia que la use, con permiso del usuario) | Lógica de presentación probable sin Godot: estado de las herramientas, historial e imán; cámara, selección y gestos con tiempo inyectado; curva de luz y filtro; modelo de vista del panel y la lista; estado del menú de opciones; recorte y normalización NFC de la semilla (ADR-0009 D7, la usa también SimCli) | `Simulation` (lectura y comandos), `ModApi` | Godot, `Content`, `Game` |
| `TheGrass.Game` (`src/Game`) | Escenas, nodos, render, entrada, audio, archivo de ajustes, cargador de mods; enlaza `Content` con `Simulation` al arrancar | Todo lo anterior y GodotSharp | — |
| `tools/SimCli` (por crear) | Simulación sin ventana: semilla, días, hash (total y por sistema), coste por paso; ejecutor en línea con `CpuWaterSolver` | `Simulation`, `Content`, `Presentation` (solo para la normalización de la semilla) | Godot, `WaterGpu` |
| `tests/Simulation.Tests` (existe) y `tests/Presentation.Tests` (ADR-0011, por crear) | xUnit; el test de arquitectura impide referenciar Godot desde `Simulation`, `ModApi` y `Presentation` | Lo que prueban | — |

Fronteras de prueba (revisión del lead-programmer): `ISimulationView` (lo que lee la presentación) y la fuente de tiempo real inyectable se definen en `Simulation` o en `Presentation`, nunca en `Game`. El test de arquitectura (`tests/Simulation.Tests`, hoy solo `Simulation` y `ModApi` sin Godot) se amplía a `Presentation` sin Godot y a `ModApi` sin `Simulation`. Los `.csproj` actuales no tienen `TreatWarningsAsErrors` ni `Nullable` (`.claude/rules/codigo.md`): lo arregla la primera historia.

Mods de código: solo `ModApi` (CLAUDE.md). Se ejecutan dentro de la simulación (paquete R-07: los tests sin ventana también los cargan), invocados por ella con aislamiento (`mods.md`).

## Capas lógicas de la simulación
Las capas fijan el sentido de las dependencias en tiempo de compilación: una capa solo conoce las de abajo. Dentro del paso las lecturas cruzadas se resuelven por el orden de fases y por lo publicado el paso o el día anterior (mapa de sistemas, «Ciclos y cómo se rompen»), no por referencias hacia arriba: un sistema de abajo que necesita algo de uno de arriba lo recibe como dato publicado detrás de una interfaz definida abajo.

- **Base:** bucle y calendario (`partida/tiempo`), cola de comandos, azar por clave, números exactos, registro de contenido y validación de `data/`, publicación, guardado y hash, estado de la partida (`partida/inicio-y-fin`, parte de estado), recursos y materiales (catálogo y traspasos).
- **Núcleo — mundo:** rejilla del terreno, generación del mapa, agua (contrato, planificador, gemela, publicación), clima, suelo, vegetación, caminos.
- **Núcleo — economía y colonia:** almacenamiento, zonas, obras, edificios, recolección, minería, logística/transporte; atributos, necesidades, trabajo, ciclo de vida, colonos/transporte.
- **Funcionalidad:** terraformación (sus reglas de plano y tramo; la altura es de la rejilla), procesos, obras hidráulicas, riego, cultivos, ocio, inicio y fin (secuencia de creación y final).
- **Presentación** (`Presentation` y `Game`): cámara y controles, herramientas de trazado (base y extensión), capas de información y panel del colono, avisos (presentación: F1, sonido, historial visible), ciclo de luz, opciones y mods, pantallas de creación y final.

Nota: el mapa de sistemas pone terraformación en Funcionalidad y obras en Núcleo; obras ejecuta tramos de terraformación a través de un contrato (`ITramoEmitter`, interno), no al revés. La altura y la columna de estratos son estado de la rejilla (Núcleo), que terraformación y minería cambian por comando.

## Dueños: qué posee, expone y consume cada módulo
«Posee» es dueño único (nadie más lo escribe; los demás envían comandos). «Expone» es lectura publicada y comandos que acepta. Godot solo aparece en Presentación y `WaterGpu`.

| Módulo | Posee | Expone | Consume |
|---|---|---|---|
| tiempo (bucle) | Contador de pasos, calendario, cola de órdenes en pausa, registro de órdenes | Fecha, hora, días naturales, anuncios de día/estación/año, k | Comandos (para sellar), datos de calendario |
| comandos | Cola única con `CommandKey` (paso, etapa, instante, origen, emisor, secuencia), contadores de secuencia, registro de dueños de entradas y salidas | `Emit` por emisor, `Submit` del jugador (buzón sellado por paso), resultado (aplicado/rechazado con motivo, un paso) | Manejadores de cada dueño (`Validate`/`Apply`) |
| azar | Nada (derivación sin estado) | `H(semilla, entidad, día, propósito, índice)` | Semilla |
| guardado (ADR-0012) | El formato del archivo y su coordinación (copia en la frontera, escritura en otro hilo); no posee estado de juego | Guardar y cargar sobre un `Stream` que da el anfitrión | `ISavableState` de cada dueño (exporta, importa y reconstruye lo suyo), sección `mod:<id>` por el gancho de ADR-0021, cabecera con mods, versiones, orden y la huella de contenido por mod que fije ADR-0021; bytes opacos `presentacion` fuera del hash |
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
| caminos | Red (nodos, tramos), uso, barro, estados, φ por paso y sentido, componentes | Coste por sitio y sentido, zona conectada en O(1), avisos de corte | Rejilla, agua (bandas), obras |
| colonos/transporte | Posición (celda + fracción), rutas, cola de rutas | Posición, estado «anda», comando de colocación | Caminos, atributos (velocidad) |
| atributos | Valores innatos, ganancia, declive, último día de práctica | Valor efectivo al leer, habilidad base | Horas por puesto (trabajo), edad (ciclo de vida) |
| necesidades | Niveles, horas de agotamiento, plazas, servicio en curso, jornada del día | Estado de cada necesidad, demanda de servicio | Recursos, clima (frío), agua visible |
| trabajo | Puestos, asignaciones, fijaciones, cupos, horas de hoy | Puesto y motivo por colono (texto traducible) | Zonas, obras, atributos, necesidades, colonos/transporte |
| ciclo de vida | Fichas (vivos y fallecidos), parejas, gestaciones, árboles pendientes | Edad (al leer), padres, pareja, nombre, comandos `nacer`/`morir` | Atributos (salud efectiva), zonas, vegetación |
| procesos | Ciclos en curso, lotes en maduración, acumuladores por puesto | Puestos, reservas | Recursos, trabajo |
| obras hidráulicas | Acequias, compuertas, pozos, shadufs; canales por cara | `ChannelEdits` al agua, extracciones | Rejilla, obras |
| riego | Nada propio salvo el agua llevada por un colono (saldo) | Tareas de riego | Agua, obras hidráulicas, cultivos |
| cultivos | Celdas con cultivo (disperso), rotación por zona | Cobertura y consumo de cultivo, cosecha | Suelo, agua, clima, zonas, trabajo |
| ocio | Rejilla de paseo, intenciones | Destinos de paseo | Necesidades, trabajo, caminos, colonos/transporte |
| avisos (simulación) | Sucesos y estados emitidos, registro de vivos, registro de inundaciones de la estación | Sucesos con clave e identidad | Todos los emisores |
| inicio y fin | Estado de la partida (Sin partida, Creando, En curso, Terminada), resumen | Estado y fases de creación | Generación, ciclo de vida |
| Presentación | Estado de herramientas, cámara, selección, filtro de luz, preferencias de sesión, ajustes del jugador | — | Publicación de la simulación; comandos hacia ella |

APIs de Godot por módulo de Presentación (estado de verificación en `vision-general.md`): `Camera3D` y rayo contra la rejilla de alturas (no contra la física; TR-camara-001), `InputMap` y eventos de entrada, `Control` para la interfaz, `DirectionalLight3D` y `Environment`, `MultiMeshInstance3D` y rangos de visibilidad, Terrain3D detrás de `ITerrainView`, `ProjectSettings.LoadResourcePack` para mods.

## Diagrama de dependencias (compilación)
```
                 ┌───────────────────────── Presentación (Game, Presentation) ──────────────────────────┐
                 │ cámara · trazado · capas/panel · avisos(vista) · ciclo de luz · opciones/mods · pantallas │
                 └───────────────▲─────────────── lee publicación · envía comandos ──────────────────────┘
Funcionalidad:  terraformación · procesos · obras hidráulicas · riego · cultivos · ocio · inicio y fin
                 ▲
Núcleo/colonia: almacenamiento · zonas · obras · edificios · recolección · minería · logística
                atributos · necesidades · trabajo · ciclo de vida · colonos/transporte
                 ▲
Núcleo/mundo:   rejilla del terreno · generación · agua ◀─ IWaterSolver (gemela | WaterGpu) · clima · suelo · vegetación · caminos
                 ▲
Base:           tiempo/bucle · comandos · azar · números exactos · registro de contenido · publicación · guardado/hash · recursos

Ensamblados (compilación):
  ModApi ◀── Simulation ◀── Content (JsonSchema.Net)      Simulation ↛ Content
  Game y SimCli enlazan Content con Simulation al arrancar; WaterGpu ──▶ Simulation (contrato)
```

## Preguntas abiertas
1. Cerrada (ADR-0011): `TheGrass.Presentation` y `tests/Presentation.Tests`.
2. [PREGUNTA] Recursos en Base (el mapa de sistemas lo pone en Base; aquí también, porque casi todo traspasa recursos).
3. [PREGUNTA] Dónde viven la identidad y la histéresis de los avisos (TR-avisos-001): propuesta, en la simulación (usan tiempo de mundo y entran en el guardado); F1 y el sonido, en Presentación.
