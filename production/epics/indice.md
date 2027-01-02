# Índice de épicas

Manifiesto de control: **2026-12-12** (las historias sin empezar citan versiones anteriores y se actualizan al ejecutarse `/dev-story`). Capa Base bajo la **puerta parcial** del 2026-12-02 (`docs/20-arquitectura/revision-arquitectura-2026-12-02.md`, decisión 7). No es la puerta de arquitectura a producción.

| Épica | Capa | Subsistema | Historias | Hechas | Sin cerrar | Listas (de ellas, vertical slice) | Bloqueadas | Estado |
|---|---|---|---|---|---|---|---|---|
| [Números exactos y reglas de calidad](numeros-exactos.md) | Base | transversal | 22 | 22 | 0 | 0 | 0 | Hecha |
| [Azar determinista por clave](azar-determinista.md) | Base | transversal | 10 | 10 | 0 | 0 | 0 | Hecha |
| [Registro de contenido y validación](registro-de-contenido.md) | Base | transversal (`data/`) | 39 | 35 | 0 | 4 (2) | 0 | Lista |
| [Comandos](comandos.md) | Base | partida/tiempo (órdenes) | 23 | 20 | 0 | 3 | 0 | Lista |
| [Bucle de pasos, tiempo, hash y SimCli](bucle-y-hash.md) | Base | partida/tiempo | 30 | 27 | 0 | 3 (1) | 0 | Lista |
| [Publicación a la vista](publicacion-a-la-vista.md) | Base | transversal | 22 | 20 | 0 | 2 | 0 | Lista |
| [Guardado y carga](guardado-y-carga.md) | Base | partida/guardado | 36 | 16 | 0 | 3 | 17 | Lista |
| [Calidad del código](calidad-de-codigo.md) | Base | transversal | 59 | 0 | 4 | 20 | 35 | Abierta |
| [Tablas de entidades](entidades.md) | Base | transversal | 17 | 16 | 0 | 1 | 0 | Lista |
| [Geometría compartida del dominio](geometria-compartida.md) | Base | transversal (trazado, caminos, terraformación) | 32 | 25 | 0 | 6 | 1 | Lista |
| [Recursos y materiales](recursos-y-materiales.md) | Base | produccion/recursos-y-materiales | 22 | 13 | 0 | 7 | 2 | Lista |
| [Estado de la partida](estado-de-la-partida.md) | Base | partida/inicio-y-fin (estado) | 8 | 5 | 0 | 1 | 2 | Lista |
| [Ciclo de vida de los colonos](ciclo-de-vida.md) | Núcleo | colonos/ciclo-de-vida | 34 | 21 | 3 | 4 | 6 | Lista |
| [Textos traducibles](textos-traducibles.md) | Presentación | interfaz/idioma-y-textos | 31 | 26 | 0 | 2 | 2 | Lista |
| [Necesidades de los colonos](necesidades.md) | Núcleo | colonos/necesidades | 21 | 15 | 1 | 5 | 0 | Lista |
| [Rejilla del terreno](rejilla-del-terreno.md) | Núcleo | transversal (ADR-0008) | 14 | 14 | 0 | 0 | 0 | Hecha |
| [Generación del mapa](generacion-del-mapa.md) | Base | mundo/generacion-del-mapa | 42 | 29 | 0 | 6 | 6 | Lista |
| [Render del terreno y cámara](render-del-terreno-y-camara.md) | Presentación | interfaz/camara-y-controles | 74 | 62 | 0 | 3 | 1 | Lista |
| [Hidrología](hidrologia.md) | Núcleo | agua/hidrologia | 84 | 52 | 1 | 12 | 14 | Lista |
| [Caminos](caminos.md) | Funcionalidad | logistica/caminos | 74 | 48 | 3 | 10 | 6 | Congelada (recorte del 2026-12-16) |
| [Pasarelas](pasarelas.md) | Funcionalidad | logistica/caminos | 10 | 2 | 0 | 3 | 2 | Reactivada para el MVP (solo la cadena del 2026-12-28) |
| [Terraformación](terraformacion.md) | Funcionalidad | mundo/terraformacion | 95 | 65 | 0 | 20 | 5 | Congelada (recorte del 2026-12-16) |
| [Muros editables](muros-editables.md) | Funcionalidad | mundo/terraformacion | 10 | 0 | 0 | 10 | 0 | Aplazada (salen de terraformación, 2026-12-16) |
| [Obras hidráulicas](obras-hidraulicas.md) | Núcleo | agua/obras-hidraulicas | 91 | 64 | 5 | 11 | 7 | Abierta (acequias; el usuario pasa a ellas el 2026-12-24) |
| [Acequias que riegan](acequias-que-riegan.md) | Núcleo | agua/obras-hidraulicas | 43 | 0 | 0 | 9 | 34 | Abierta (MVP; detrás de la 016 de obras, 2026-12-31) |
| [Suavizado del terreno](suavizado-del-terreno.md) | Presentación | mundo/terraformacion (bordes dibujados) | 11 | 11 | 0 | 0 | 0 | Reactivada para el MVP (2026-12-28) |
| [Render de instancias](render-de-instancias.md) | Presentación | transversal (ADR-0018) | 0 | 0 | 0 | 0 | 0 | Aplazada (H6; recursos 017 y 018 la esperan) |
| [Luz y entorno](luz-y-entorno.md) | Presentación | interfaz/ciclo-de-luz | 0 | 0 | 0 | 0 | 0 | Aplazada (H6) |
| [Rutas y transporte de colonos](rutas-y-transporte-de-colonos.md) | Núcleo | colonos/transporte (ADR-0014, 0028) | 0 | 0 | 0 | 0 | 0 | Aplazada (H7; MVP sin colonos, D129) |
| [La comida se estropea y el nopal](comida-y-nopal.md) | Funcionalidad | varios (cambio de diseño del 2026-12-30) | 0 | 0 | 0 | 0 | 0 | Aplazada (llega con plantas y colonos) |
| [Montaje de la partida](montaje.md) | Base | transversal (raíz de composición, ADR-0029) | 66 | 46 | 0 | 4 | 9 | Lista |
| [Herramientas de trazado](herramientas-de-trazado.md) | Presentación | interfaz/herramientas-de-trazado | 261 | 194 | 0 | 23 | 12 | Lista |
| [Edición de caminos](edicion-de-caminos.md) | Presentación | interfaz/herramientas-de-trazado | 8 | 0 | 0 | 0 | 0 | Aplazada (después del MVP) |
| [Vegetación](vegetacion.md) | Núcleo | ecologia/vegetacion (MVP solo hierba) | 52 | 16 | 0 | 5 | 31 | Lista (20 en el MVP, 32 después) |
| **Total** | | | **1296** | **872** | **17** | **163** | **174** | |

Cifras contadas en las cabeceras de las historias el 2027-01-01 con `tools/contar-historias.ps1`. **Sin cerrar** son las `Implementada`. **Historias** incluye las partidas y las aplazadas o descartadas, que no salen en otra columna. Las fichas de muros-editables están en la carpeta de terraformación, las de pasarelas en la de caminos y las de edición de caminos en la de herramientas: esas tres filas no se suman otra vez en el total. Si la tabla de una épica no cuadra con sus fichas, pasa `tools/comprobar-epicas.ps1`.

Las épicas de la Base están creadas y divididas en historias.

## Orden y dependencias
El orden 1 a 8 es el de la cabecera de cada épica; las demás van detrás.

| Orden | Épica | Depende de | Bloqueos |
|---|---|---|---|
| 1 | numeros-exactos | — | — |
| 2 | azar-determinista | 1 | — |
| 3 | registro-de-contenido | 1 | — |
| 4 | comandos | 1, 3 | — |
| 5 | bucle-y-hash | 1–4 | — |
| 6 | publicacion-a-la-vista | 5 | 016: la 012; 017: la 007 |
| 7 | guardado-y-carga | 3–5 | — (la 009 se desbloqueó el 2026-12-06: ADR-0025) |
| 8 | entidades | 5, 7 | 017: la 009 |
| 9 | geometria-compartida | 1, 3, 4, 6, 8; rejilla (Núcleo, sin épica) para la captura | 015: rejilla |
| 10 | recursos-y-materiales | 1, 3, 4, 5, 7, 8; rejilla y agua (Núcleo, sin épica) para los montones | 013: rejilla, agua; 014: agua; 016: sus 007 y 008 y entidades 011; 017 y 018: épica de render de instancias |
| 11 | estado-de-la-partida | 2, 4, 5, 6, 7; generación y ciclo de vida para la creación completa | 008: ciclo de vida |
| 12 | ciclo-de-vida | 1–5, 8 (entidades); azar y bucle; vegetación y zonas para 018 a 021 | 018 a 021: épicas de vegetación y zonas; 022: épica de avisos |
| 13 | textos-traducibles | 3 (registro de contenido); ADR-0027 y especificación idioma-y-textos aprobados | 021 y 022: `pantallas.md` en borrador y épica de opciones-y-mods |
| 14 | necesidades | 1–5, 8, 10 (recursos), 12 (ciclo de vida); hidrología, almacenamiento, clima, edificios, trabajo y transporte de colonos (Núcleo, sin épica) | historias que lean agua, almacenamiento, clima, vivienda, jornada o desplazamiento: con dobles hasta que existan esas épicas |
| 15 | rejilla-del-terreno | 1, 3–5, 7, 8 | — |
| 16 | generacion-del-mapa | 2, 15; hidrología y vegetación (sin épica) | agua asentada y vegetación inicial: con dobles |
| 17 | render-del-terreno-y-camara | 6 (001 y 011), 15, 16 | Terrain3D concedido el 2026-12-11; carpetas nuevas con permiso |
| 18 | hidrologia | 1–7, 15, 16 | `src/Simulation/Water/` y `data/water/hydrology/` con permiso; `src/WaterGpu` concedido |
| 19 | caminos | 3–9, 15 | `src/Simulation/Roads/` con permiso; TD-204 antes de la 004 y TD-245 antes de la 005 |
| 20 | terraformacion | 3–5, 8, 9, 15; caminos (014), hidrologia (017 y 018) | 024 bloqueada: vegetación sin historias |
| 21 | montaje | 4, 5, 7, 8, 11, 12, 14; 18, 19 y 20 para conectar sus sistemas | 012: ADR del puente |
| 22 | herramientas-de-trazado | 17, 20 | 002 a 006 (muros): esperan la herramienta de terreno, sin historias |
| 23 | vegetacion | montaje (humedad provisional por cercanía al agua, historia 040) | carpetas `Vegetation` con permiso |
| 24 | obras-hidraulicas | 9, 18, 21 | — |
| 25 | acequias-que-riegan | 20, 22, 24 | parte visual: detrás de la 016 de obras; pared: prueba con agua (001) y decisión C7; piedra: cantidad por m² |

Las compuertas, el conducto, la pared y la acequia de piedra tienen sus historias en [acequias-que-riegan](acequias-que-riegan.md) (S-7e hecho: compuerta de fondo GR). El spike que iba antes de las historias del agua (S-7f, validado con S-7g) está hecho.

Entre historias hay cruces que no siguen el orden de las épicas:
- numeros-exactos: 001 → 013 → 012 → 002 a 010 → 011 (la 003 depende de la 012).
- comandos 012 y 013 esperan a bucle-y-hash 001; bucle-y-hash 006, 008, 010 y 011 esperan a comandos.
- entidades 011 desbloquea geometria-compartida 017 y recursos-y-materiales 016 y, con la 009, entidades 017.
- comandos 014 y entidades 009 esperan a `guardado-y-carga/historia-002-contrato-isavablestate.md`.
- guardado-y-carga 001 endurece el lector canónico que crea comandos 013.
- Mods en el MVP: numeros-exactos 011 → azar 008 y comandos 015 → bucle-y-hash 023 → 024; entidades 012 tras la 023.
- Mods en el vertical slice (ADR-0021 D12): bucle-y-hash 025, guardado-y-carga 016 y registro-de-contenido 014 a 017 (la 015 espera a 025 y 016).
- estado-de-la-partida 004 espera a comandos 004 y bucle-y-hash 006 y 011.

Los números de «Depende de» son los de la columna «Orden». `[PREGUNTA: aplicada la recomendada: las dependencias se deducen de los módulos y los ADR de cada épica; /create-stories las confirma]`

## Permisos del usuario pendientes
Carpetas y proyectos nuevos que piden las historias, además de los que anota cada épica: `src/ModApi/Numerics/` (numeros-exactos 013), `src/Simulation/Mods/` (azar 008, comandos 015), `tests/TestMods/` (bucle-y-hash 024), `src/Content/Mods/` (registro-de-contenido 014) y `src/Game/Mods/` (017). Por las historias del 2026-12-07: `src/Simulation/Indexing/` (entidades 011), `src/Simulation/Routing/` (geometria-compartida 016), `src/Presentation/Instances/` (recursos 017) y `src/Game/Instances/` (recursos 018), con sus carpetas de tests. Por la épica de necesidades (2026-12-09): `src/Simulation/Settlers/Needs/` y `tests/Simulation.Tests/Settlers/Needs/`, y `data/settlers/needs/` (se pide al crear las historias).

## Decisiones aplicadas sin el usuario (2026-12-03)
Confirmadas por el usuario el 2026-12-04 (incluida la tanda de las tres últimas).

- `[PREGUNTA: aplicada la recomendada: la puerta parcial del 2026-12-02 sirve como puerta; no hay informe en production/informes/puertas/]`
- `[PREGUNTA: aplicada la recomendada: orden de las épicas según el orden de implementación de la revisión de arquitectura (0004, 0005 y 0007, 0003, 0002, 0010 y 0012 D1, 0006), no el del mapa de sistemas, cuyas capas no coinciden con los módulos]`
- `[PREGUNTA: aplicada la recomendada: crear las ocho épicas]`
- `[PREGUNTA: aplicada la recomendada: las reglas de calidad de los .csproj y el test de arquitectura van en la épica de números; SimCli, en la del bucle]`
- `[PREGUNTA: aplicada la recomendada: los TR propios de un sistema que cubre un ADR de la Base no se listan como filas aquí; se cierran en la épica de su sistema]`
- Revisión del producer: **NOT ASSESSED** (sesión sin subagentes), también para las tres épicas siguientes.

### Tanda de las tres últimas (2026-12-03)
- `[PREGUNTA: aplicada la recomendada: crear las tres épicas y escribirlas, órdenes 9 a 11]`
- `[PREGUNTA: aplicada la recomendada: las primitivas del paso nacen bloqueadas hasta aprobar ADR-0014]`
- `[PREGUNTA: aplicada la recomendada: el contrato de lectura y los lectores de captura quedan en geometría y esperan a la rejilla]`
- `[PREGUNTA: aplicada la recomendada: recursos va en la Base]`
- `[PREGUNTA: aplicada la recomendada: aceptar el hueco de TR-recur-006 y resolverlo en su historia, sin ADR nuevo]`
- `[PREGUNTA: aplicada la recomendada: estado-de-la-partida cubre la máquina de estados y el orquestador con pasos falsos; los pasos reales, en las épicas de su sistema]`

### Ajuste a lo aprobado el 2026-12-03 (ADR-0020, 0021, 0024 y formato del guardado)
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: la suma por particiones (numeros-exactos 010) se queda en Simulation, como Apportion; ADR-0021 D1 no la nombra]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: comandos 015 entrega ticket y resultado sin fachadas de edificios u obras; el caso de extremo a extremo con un mod que emite se completa con la primera fachada]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: fallo_de_mod sale del anfitrión por una interfaz interna; la fila del aviso es de la épica de avisos]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: IModRandom rechaza «/» y «:» en el nombre del propósito]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: entidades 012 queda en el test de reglas de los lectores]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: anadir_a o quitar_de sobre un ID ausente es error]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: la validación del .pck en Game se verifica por la ruta crítica del exportado]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: guardado-y-carga 015 no espera a la 009 (temporal y renombrado)]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: ID o versión de mod mal formados en la cabecera lanzan InvalidDataException]`

## Historias tras aprobar ADR-0014, 0015, 0017, 0018, 0019 y 0028 (2026-12-07)
- `[PREGUNTA: aplicada la recomendada: las reservas se separan de entidades 011 en la 017]`
- `[decisión del usuario, 2026-12-07: el coste del paso va en geometria-compartida 016 junto a sus primitivas, no en la épica de rutas]`
- `[PREGUNTA: aplicada la recomendada: el dibujo de montones tiene historias en recursos-y-materiales (017 y 018) hasta que exista la épica de render de instancias]`
- Lo que piden ADR-0019 y ADR-0028 no tiene historia: su épica de luz y entorno existe desde 2026-12-20 como aplazada ([luz-y-entorno](luz-y-entorno.md)); la de trabajo, logística y necesidades sigue sin existir.
- Revisión del qa-tester: **NOT ASSESSED** (sesión sin subagentes).

## Siguiente paso
Plan de corrección del 2026-12-12 (`production/informes/plan-correccion-2026-12-12.md`): códecs, geometría y agua; montar la partida (épica montaje); cerrar las 174 historias sin cerrar y seguir por la base del juego (terreno, hidrología y caminos). Los criterios 2, 3 y 5 de ADR-0004 siguen sin verificar.
