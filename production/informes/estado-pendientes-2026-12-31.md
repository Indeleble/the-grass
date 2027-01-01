# Pendientes a 2026-12-31 (sesión r1244, solo consulta, `main` `cbe7fc801`)

## Resumen
- **Ramas:** ninguna se puede integrar hoy tal cual. Dos se terminan y se integran (r748, r754), una se termina cuando decidas cómo (r1021), dos se rehacen (r1032, r323) y una se descarta (r487).
- **Historias sin cerrar: 35** (tope 20). Ninguna se puede cerrar aún: 33 esperan una batería al día y 2 no tienen la sección de revisión de código.
- **Obras hidráulicas: FAIL de alcance**, de 19 historias a 59. Quedan 15 por hacer.

## 1. Ramas sin integrar
No se ha compilado ni probado nada. Las cuatro con código o ficha se fusionan con `main` sin conflictos de texto (`git merge-tree`); eso no asegura que compilen.

| Rama | Qué tiene | Frente a `main` | Recomiendo |
|---|---|---|---|
| `r748-errores-ciclo` | Ciclo de vida 030-032: cadencia de publicación desde `data/`, especies funerarias validadas, carga coherente y gestación que acaba al morir la madre. 31 archivos, 12 commits | **Vale:** las tres fichas siguen `Lista`. 3510 commits por detrás. Su previa deja 2 menores de texto | **Integrar**, tras traer `main`, arreglar los 2 menores, probar y repasar la revisión |
| `r754-errores-necesidades` | Necesidades 018: necesidades de mods que no matan mal ni tumban la partida. 8 archivos, 2 commits y **1 test sin commit** (10 líneas) | **Vale:** la 018 sigue `Lista`. 3499 por detrás. Sin revisión previa | **Integrar**, tras commit del test, traer `main`, probar y revisión independiente |
| `r1021-056` | Herramientas 056: caché para calcular solo las piezas que cambian | **Vale:** `main` no ha tocado sus 4 archivos previos desde entonces. Pero deja **2 tests de coste en rojo** (CA-H056-1 y 5c) | **No integrar aún; terminar.** Falta tu decisión (abajo). La 076 la usa; la ficha 042d dice que espera su reclamo, que ya no sale en la lista |
| `r1032-degradado` | Solo la ficha vegetación 040b (hierba que ralea lejos del agua: un dato de 60 a 15) | El dato sigue en 60, pero tu comentario del 30 (la grava no debe quedar verde; el salto grava-tierra se ve mal) va más allá: la propia ficha dice que en grava apenas cambia | **Rehacer** la ficha; no integrar |
| `r323-montaje-019c-1a` | Ningún commit propio; **trabajo sin guardar** (uso y barro del suelo en la raíz: 5 archivos cambiados y 2 nuevos) | 5101 por detrás. El uso y el barro siguen sin montar y la 019c-1a sigue `Lista` | **Rehacer** desde la ficha. Antes de borrar el worktree, guardar lo suelto en un commit: si no, se pierde |
| `r487-diagnostico-caminos` | Un informe de 76 líneas sobre `caminosmal3.png` (DLL antigua) | Superado: la 018b-1b está `Hecha` y el panel ya se conecta | **Descartar.** Queda sin ver su idea de avisar si la DLL de Godot es vieja |

Decisión de r1021: **cómo cerrar CA-H056-1 y 5c**. Recomendada por la sesión: medir cuando .NET haya terminado de compilar en segundo plano y admitir `CurveBranches.cs` como sexto archivo.

Fuera del encargo: `r1219-caudal` y `r1238-031-032` tampoco están integradas y tienen reclamos vivos; no las he evaluado.

**Decisiones del usuario (2026-12-31):** seguir las recomendaciones de la tabla. r1021: **A**, terminar la 056 admitiendo `CurveBranches.cs` como sexto archivo y medir con el equipo en reposo. Hecho: trabajo sin guardar de r323 y r754 en commits en sus ramas; worktree de r487 retirado (la rama se conserva). En cola para cuando haya hueco de compilación: r748, r754, r1021.

**Río (usuario, 2026-12-31):** se acepta que, con el caudal nuevo, la crecida de primavera no salga del cauce (**A**); las inundaciones volverán con la lluvia y las tormentas. Falta llevarlo a la especificación de hidrología al integrar r1219. **Soak:** con OK para renovar las líneas base de 10 y 30 días tras integrar r1219, con el equipo en reposo.

**Obras 054 (usuario, 2026-12-31):** aprobados los 9 archivos de producción (límite 6), por ir a la vez en gemela y GPU (**A**). Falta anotarlo en la ficha al integrar.

**Obras 016a (usuario, 2026-12-31):** aprobado juntar las líneas repetidas con `TerrainToolFeed` en la misma rama, con 8 archivos de producción (**A**). Sin lanzar todavía: el usuario pidió algo sobre no compilar de nuevo, por aclarar.

**Nota `tramo_bajo_agua` (2027-01-01):** avisa desde 5 cm, pero la obra se para desde 7 (5 + 2 de histéresis, obras regla 14). Preguntar al usuario cuando haya historia que ponga el aviso en acequias (recomendado: avisar desde 7, para no anunciar una espera que no ocurre). Tests por revisar tras el cambio de umbrales: informe de r1274 (CA-08c, CA-19, CA-24d, CA-93f, `WaterProximityMoistureTests`).

**Obras 015h (usuario, 2027-01-01):** aprobados los 7 archivos de producción (**A**). Sus `[PREGUNTA]` con la recomendada aplicada se confirman al cerrar.

## 2. Historias `Implementada`: qué hacer antes de cerrar
Recuento (`contar-historias.ps1`): 1146 historias, 816 hechas, 35 implementadas, 106 listas, 123 bloqueadas, 50 partidas (16 con otro estado).

**Principal, antes de enseñarte nada**
- Pasar la batería: `src`, `tests` o `data` han cambiado desde `dfb1ca3f1`.
- Escribir `## Revisión de código` en obras 017a y 040. En 017a sigue además sin marcar la revisión de `godot-shaders-specialist`.

**Lo que puedes mirar jugando (11)**
| Qué | Historias | Mira |
|---|---|---|
| Rampa de pasarela | caminos 042, 042b, 042c | Desde los dos extremos, trazar un camino al suelo, en llano y en ladera: rampa sin escalón. Con camino corto, el motivo en español e inglés. 042b: falta también el soak |
| Demoler muro | herramientas 157, 157-2, 157-3, 157-4 | Editar, Supr sobre un muro, Intro: el diálogo dice cuántos; el muro se marca en rojo, desaparece y el agua retenida baja. Si se rechaza, sale el motivo. Sin capturas |
| Río | hidrología 059 | Zanjas sin conexión con el río no se llenan |
| Hierba | vegetación 032b | Verde, agostada y suelo desnudo se distinguen (`production/informes/evidencias/vegetacion-032b/`) |
| Acequia dibujada | obras 017g, 017h | Aceptaste las capturas «por ahora»; quedan las marcas de la diagonal fina y la ladera que parece vacía (se ven en la 017i) |

**Acequias que no se pueden probar hasta la 016 (21):** 012a, 012a2, 012b, 014, 015, 015a, 015b, 015c, 015d, 015f, 035, 036, 037, 038, 039, 040, 041, 044, 046, 051, 052. No tienes nada que mirar hoy. Si las cierras antes, es sin verlas.

**Sin nada visible (3):** obras 017a (hueco de GPU para la acequia), comandos 021, geometría 025.

**No se cumplen a la letra o falta medir** (conviene que lo sepas antes de dar el sí)
- 041: un hueco sigue siendo hueco hasta que se rellena, aunque no quede más bajo (tu regla del 31). Falta cambiar el texto del criterio.
- 036: el coste con 200 acequias está sin medir en reposo, y propone una nota para el ADR-0020.
- 015d: «sin empezar más alta» no está hecho; lo recoge la 015e.
- 042b: CA-H042b-3 no puede cumplirse al pie de la letra por el talud.
- 042: con el extremo a 1 m de altura y otro camino cerca, la rampa cabe desde 7 m, no desde 6.

## 3. Scope check: `obras-hidraulicas`
- **Original** (`551d1c0be`, 2026-12-23): 19 historias (001-017, 012a, 015a) y 1 prototipo.
- **Actual:** 59 historias y 2 prototipos, sin contar la 017 partida. 20 hechas, 24 implementadas, 15 sin hacer. La cabecera de la épica aún dice 46.

| Añadido (41) | Origen | ¿Justificado? | Esfuerzo |
|---|---|---|---|
| 017a-017j (10, sustituyen a la 017) | Partición del dibujo, 29-12 | Sí, ya se preveía partirla | L |
| 034-041, 043-045 (11) | Tamaño libre y toma, usuario 29-12 | Decisión tuya | L |
| 015e-015i (5) | Sentido del agua y revisiones, 31-12 | Decisión tuya y hallazgos | M |
| 047-052 (6) | Medidas y revisiones, 30-12 | Sí: estabilidad y coste | M |
| 015b-015d, 012a2, 012b (5) | Límite de archivos y revisiones | Sí | S-M |
| 031-033 (3) | Uniones e infiltración, 29-12 | Sí | M |
| 046 (1) | Desagüe de extremos, usuario 29-12 | Decisión tuya | M |

- **Cifras:** originales 19 · actuales 59 · añadidas 41 · retirada 1 (la 017) · **cambio neto +40 (+211 %)**. Sin las 13 netas que son solo partición (017a-j, 015b-d, 012b) sigue en +142 %. Sobre las 32 del 29-12, +84 % (límite de la práctica 2: +25 %).
- **Archivos:** la 041 tocó 8 de producción y la 016 pide 7 o más (límite 6).
- **Riesgos:** lo jugable depende de una cadena en serie (015g → 015h → 015i → 015e → 016, más 031 y 032) y hay 24 historias sin ver en el juego, así que los defectos saldrán tarde y juntos.

**Scope Verdict: FAIL**

**Recomendaciones**
1. Mantener tu decisión del 30 de terminar lo previsto sin recortar, y priorizar la cadena hasta la 016.
2. Congelar desde hoy: el diseño nuevo va a `acequias-que-riegan` u otra épica.
3. Solo si quieres acortar (decides tú): aplazar 017j (vista de lejos), 049 y 050 (precisión) y 042, 043 y 045 (dibujo de 0,2 m).

La principal debería actualizar la cabecera de la épica. Repetir `/scope-check obras-hidraulicas` tras cualquier recorte.
