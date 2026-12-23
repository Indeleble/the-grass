# Propuesta para la épica obras-hidraulicas (sesión r685, 2026-12-23; corregida tras la revisión previa r687)

No es una ficha: es lo que la principal copia en `production/epics/obras-hidraulicas.md` (esta sesión no edita la épica ni los índices).

## Cabecera propuesta
> **Estado**: Abierta (lo jugable mínimo de la acequia) · **Historias**: 19 + 1 prototipo (001-017 más 012a y 015a, partidas por pasar de 5 archivos; plan inicial de la auditoría: unas 8, que cubrían también compuertas y conductos)

## Tabla de historias propuesta
El usuario autorizó el 2026-12-23 las carpetas nuevas (`data/water/hydraulic_works/`, `src/Simulation/HydraulicWorks/`): r688 quitó el bloqueo. Convención: una dependencia sin integrar no bloquea si la ficha la declara («Lista (tras X)»); la 006 sigue bloqueada por r323 (`GameSession.cs`) y la 017 por el prototipo.

| Orden | Historia | Tipo | Est. | Archivos | Depende de | Estado |
|---|---|---|---|---|---|---|
| P | [Prototipo del aspecto](../../../prototypes/aspecto-acequia/README.md) | Prototipo | 1 día | — | — | Sin construir |
| 1 | [001 Datos de los tipos de acequia](historia-001-datos-de-los-tipos-de-acequia.md) | Datos | S | 5 | — (carpetas autorizadas) | Lista |
| 2 | [002 Puerto: los canales llegan al agua](historia-002-puerto-los-canales-llegan-al-agua.md) | Lógica | M | 5 | — | Lista |
| 3 | [003 Solera F1](historia-003-solera-de-la-acequia-f1.md) | Lógica | S | 2 | 001 | Lista |
| 4 | [004 La acequia como entidad](historia-004-la-acequia-como-entidad.md) | Lógica | M | 3 | 001 | Lista |
| 5 | [005 Construir acequia al instante](historia-005-trazar-una-acequia-al-instante.md) | Lógica | M | 4 | 003, 004 | Lista |
| 6 | [006 Cableado en la partida](historia-006-cableado-de-la-acequia-en-la-partida.md) | Integración | S | 3 | 002, 005 | Bloqueada (r323) |
| 7 | [007 Zanja de una celda y su nivel](historia-007-zanja-de-una-celda-y-su-nivel.md) | Lógica | S | 3 | 002 | Lista |
| 8 | [008 Caudal de canal como estado](historia-008-caudal-de-canal-como-estado.md) | Lógica | S | 3 | 002 | Lista |
| 9 | [009 El agua corre (gemela)](historia-009-el-agua-entra-y-corre-por-la-acequia-gemela.md) | Lógica | L | 3 | 006, 007, 008 | Lista |
| 10 | [010 Subpasos SCp](historia-010-subpasos-con-acequias-scp.md) | Lógica | S | 4 | 007, 009 | Lista |
| 11 | [011 Canales en la GPU (TFx)](historia-011-canales-en-la-gpu-formato-tfx.md) | Integración | M | 4 | 002, 007 | Lista |
| 12 | [012 El agua corre en la GPU](historia-012-el-agua-corre-por-la-acequia-en-la-gpu.md) | Integración | L | 2 | 009, 011 | Lista |
| 12a | [012a Subpasos con acequias en la GPU](historia-012a-subpasos-con-acequias-en-la-gpu.md) | Integración | S | 3 | 010, 011, 012 | Lista |
| 13 | [013 Publicar las acequias](historia-013-publicar-las-acequias-a-la-vista.md) | Lógica | S | 4 | 006 | Lista |
| 14 | [014 Evaluador del plano](historia-014-evaluador-del-plano-de-acequias.md) | Lógica | M | 4 | 003, 005 | Lista |
| 15a | [015a Paso de pendiente](historia-015a-paso-de-pendiente-de-la-acequia.md) | Datos | S | 3 | — | Lista |
| 15 | [015 Controlador de la herramienta](historia-015-controlador-de-la-herramienta-de-acequias.md) | Lógica | M | 5 | 014, 015a, 088b/088c | Lista |
| 16 | [016 Trazar en el valle](historia-016-trazar-una-acequia-en-el-valle.md) | Visual | M | 5 | 012, 012a, 015, 088c | Lista |
| 17 | [017 Ver la acequia y su agua](historia-017-ver-la-acequia-y-su-agua.md) | Visual | L | >5, se parte | prototipo, 012, 013, 016 | Bloqueada |

En paralelo (sin compartir archivos): {001, 002, 015a} → {003, 004, 007, 008} → {005, 011} → … La cadena crítica es 002 → 007/008 → 009 → 010 → 012/012a → 016 → 017. Núcleo (Opus y `qa-tester` antes de Lista): 002, 007–012a.

## Filas de «Pendiente» que cambian
| Id | Cambio propuesto |
|---|---|
| OH1 | Hecho en la rejilla (tabla, hash, guardado); lo que queda: 002, 008 |
| OH2 | 003, 004, 005, 013, 014 |
| OH3 | 007 (marca de la gemela), 011, 012 |
| OH4 | 010, 012a |
| OH8 | 001 (la carpeta, pregunta al usuario) |
| OH9 | 003 y 004 (un solo trazo; soleras fijadas sin herramienta todavía) |
| OH10 | 002 y 007 (ancho nominal) |
| OH12 | 009 (se anota) |
| OH5, OH6, OH7, OH11, OH13 | Sin historia: **fuera de lo jugable mínimo** (compuerta, conducto, uniones con agua, otras geometrías) |
| AA (aspecto) | Fila nueva citando el spike `prototypes/aspecto-acequia/` (regla 5 de `spikes.md`): historia 017 y la 013 si el veredicto pide la cadena de celdas |

## Para la principal al integrar
- `prototypes/indice.md`: añadir la fila de `aspecto-acequia` (veredicto pendiente, Destino pendiente) (regla 4 de `spikes.md`).
- Glosario: el choque de `ditch` con la zanja de terreno (088a/088b) se resolvió en r688: `trench` (`max_trench_depth_m`, `default_trench_*`).
- CA-05 de `pruebas.md` y carpeta `data/agua/…` de la especificación: ver la `[PREGUNTA]` de la 005 y la nota de la 001.

## Fuera de lo jugable mínimo (para una tanda posterior)
Compuerta, conducto bajo muro, pozo, shaduf, uniones con agua (OH11), montón de tierra de la acequia (regla 4), espera bajo agua y obra con colonos, demoler, imán, guías, trazo libre, invertir sentido, fijar solera, perfil dibujado, qué ven los demás sistemas de una celda con agua solo en la zanja.
