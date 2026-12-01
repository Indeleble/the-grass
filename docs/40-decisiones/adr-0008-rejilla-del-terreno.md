---
titulo: ADR-0008 — Rejilla del terreno
sistema: transversal
estado: borrador
fecha: 2026-12-01
relacionados:
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/rejilla-del-terreno.md
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/agua-nucleo.md
  - docs/20-arquitectura/rendimiento.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/mundo/suelo/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/agua/obras-hidraulicas/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/revisiones-extension.md
  - docs/30-investigacion/spike-terreno-agua-caminos.md
  - docs/30-investigacion/spike-agua-subrejilla-embalses.md
  - docs/30-investigacion/spike-agua-refinado-local.md
  - docs/30-investigacion/sintesis-agua.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md
  - docs/40-decisiones/adr-0003-comandos.md
  - docs/40-decisiones/adr-0004-numeros-exactos.md
  - docs/40-decisiones/adr-0005-azar-determinista.md
  - docs/40-decisiones/adr-0006-entidades.md
  - docs/40-decisiones/adr-0007-datos-y-convenciones.md
sustituye: nada
---

# ADR-0008 — Rejilla del terreno

## Resumen
El terreno, el agua y casi todos los sistemas del mundo leen y escriben datos por celda; hace falta fijar una sola rejilla con su celda, su altura, sus capas, sus trozos, sus caras, su dueño y cómo se edita, se invalida y se guarda. Se propone una rejilla de 2 m (la de ADR-0001), alturas enteras en `int32`, trozos de 16 × 16 celdas comunes a todas las capas, un único dueño (`TerrainGrid`, en `src/Simulation`) que aplica las ediciones en la etapa `Terrain` de la fase 1 y publica las celdas cambiadas, y un guardado por trozos editados sobre la semilla; la unidad de la altura, la forma de la columna de estratos, el suelo, el escalón vertical, la memoria y el guardado los confirmó el usuario el 2026-12-01.

## Fecha de la decisión
Pendiente (borrador del 2026-12-01).

## Última verificación
2026-12-01: frente a ADR-0001 a 0007 (aprobados) y a la documentación de Terrain3D (Context7). Sin código en `src/`.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-mapa-001 | Rejilla compartida agua/terreno; resolución vertical; mapa de 4 a 8 km | D1 (celda de 2 m, la de ADR-0001 D1; 2000² y 4000² celdas), D2 (altura entera) |
| TR-mapa-011 | Memoria de las capas por celda, densa o dispersa, con presupuesto | D9 (tabla de capas con dueño, forma y MB a 4 y 8 km) |
| TR-mapa-005 | Guardado del mapa: semilla más ediciones | D10 (contrato del estado exportable; formato en ADR-0012) |
| TR-terra-002 | Entidades sobre la rejilla con guardado e invalidación | D6 (entidades con huella de celdas y caras; índice por trozo) |
| TR-terra-003 | Volumen exacto de tierra | D2 (área × unidad de cota = entero de cm³, condición de ADR-0004 D1) |
| TR-terra-005 | Rango y precisión de la altura | D2 |
| TR-terra-006 | Invalidación al cambiar un tramo | D7 (conjunto de cambios del paso y versiones por trozo) |
| TR-terra-008 | Escalón vertical de tierra | D6 (`[PREGUNTA]`, recomendada: entidad de cara vertical) |
| TR-terra-009 | Referencia fija de F3 guardada o recalculada | D3 y D10 (recalculada desde la semilla; recomendada) |
| TR-terra-010 | Columna de estratos compartida con suelo y minería | D3 |
| TR-terra-011 (parte) | Orden fijo de las celdas de un tramo | D1 (orden canónico por índice de celda) y D5 |
| TR-agua-015 | Almacenamiento de los canales de cara | D4 (estado canónico disperso en CPU; el búfer de la GPU es del solver) |
| TR-ohid-001 | Canal por cara y orden estable de `ChannelEdits` | D4 y D7 |
| TR-ohid-002 | Ocupación de celdas entre simulación y terraformación | D4 (N1) y D9 (capa de ocupación) |
| TR-min-006 | `A_celda` y `lado_celda` | D1 |
| TR-veg-002 | Rasterizado de las copas sobre la rejilla | D9 (capa de copas a la resolución de la celda; el algoritmo es de vegetación) |
| TR-suelo-001 | `mo_pct` y `ph` por estrato o por columna | D3 (`[PREGUNTA]`, recomendada: superficie densa más estratos enterrados dispersos) |
| TR-zonas-001, 004 | Capas de zona por celda | D9 (dos capas densas `uint16`; consulta por zona, de su ADR) |
| TR-cam-009 | Registro del uso por sitio | D9 (capa dispersa por trozo; el decaimiento es de caminos) |
| TR-cult-001 | Estado disperso de las celdas con cultivo | D9 (capa dispersa por trozo) |
| Hallazgo 12 de `herramientas-de-trazado/revisiones-extension.md` | Fijar el tamaño de celda del que dependen CE-42 y las acequias | D1: 2 m confirmados; CE-42 (36 m²) no cambia |
| Premisa §15a | `src/Simulation` en C# puro; balance en `data/` | Todo el estado y la lógica en `src/Simulation`; parámetros en `data/mundo/` |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica a la rejilla (solo `src/Simulation`). La vista del terreno es de ADR-0017 |
| Ensamblado | Simulation |
| Capa | Base |
| APIs de Godot usadas | Ninguna |
| Verificación | Context7 (Terrain3D, `/tokisangames/terrain3d`): regiones de 64 a 2048 vértices de lado, 1 píxel = 1 vértice, `vertex_spacing` de 0,25 a 100, tope de 32 × 32 regiones. Solo se usa para que el trozo sea compatible con las regiones (D5); la integración es de ADR-0017 y sigue **sin verificar** en Godot 4.7.2 (actualización visual y colisión, spike del terreno) |
| Qué probar antes de dar por buena la decisión | Coste de aplicar un tramo de 10 000 celdas con su conjunto de cambios; xxHash64 de la rejilla de 4 km (objetivo ≤ 10 ms); memoria real de las capas densas a 4 y 8 km; SP-9 para el guardado por trozos |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0001, 0002, 0003, 0004, 0005 y 0007 (aprobados). ADR-0006 (tablas de entidades, aprobado): D2 llama a las rejillas «arrays por índice de celda (ADR-0008)» y D3 exige que todo índice sea derivado y se pruebe «reconstruido = incremental»; las entidades sobre la rejilla (D6) usan sus tablas y la rejilla solo guarda su huella |
| Permite | ADR-0009 (generación: entrega la rejilla inicial), ADR-0010 (publicación: versiones por trozo), ADR-0012 (guardado: estado exportable de D10), ADR-0013 (humedad y acuífero: misma rejilla y trozos), ADR-0014 (rutas: lectura de cotas y ocupación), ADR-0017 (render del terreno) |
| Bloquea | Toda historia de terreno, terraformación, generación, suelo, minería, zonas, cultivos y caminos que lea o escriba una capa por celda; la primera historia del agua (entrada de cotas) |
| Nota de orden | Bloque fundacional, tras ADR-0004. ADR-0013 condiciona las capas de humedad (vision-general, revisión del technical-director): aquí solo se reserva su sitio |

## Contexto
### Problema
Todos los sistemas del mundo hablan de «celdas», pero nadie ha fijado qué es una celda, cómo se guarda su altura, cómo se representa su columna de estratos, cómo se agrupan para la vista y el guardado, quién puede cambiarlas y cómo se enteran los demás. Sin esto no se puede escribir la primera historia de terreno ni la entrada de cotas del agua.

### Restricciones (técnicas, de rendimiento, de las premisas)
- **ADR-0001 (aprobado):** una sola rejilla 2D de **2 m** para terreno y agua en todo el mapa (D1); sin celda de 8 m, sin refinado, sin red 1D. Acequias de 0,5–1 m como **canal en las caras** (D7). Edificios y muros son obstáculos de cota elevada (D3). El agua es un entero de 0,1 L (D4). El solver solo conoce la cota efectiva y recibe `ElevationEdits` y `ChannelEdits` en orden por índice (`agua-nucleo.md` §2, §8). Trozos de agua de 16 × 16 (`lado_trozo_celdas` en datos). Presupuesto a 4 km; 8 km perdiendo tiempo real (D9).
- **ADR-0002:** fases fijas; los comandos se aplican en la fase 1; publicación doble para la vista, sin copiar las rejillas grandes por paso (versión por trozo, contenido en ADR-0010); hash xxHash64 por sistema en orden fijo; lo derivable no entra en el hash, con test «reconstruido = incremental».
- **ADR-0003:** comandos de terreno (cambios de cota y de columna) en la etapa `Terrain`, antes que todos los demás; un comando valida sin mutar y luego aplica sin poder fallar (D6); un plano de acequias o de zonas es un solo comando; huella de confirmación (D7).
- **ADR-0004:** cantidades en `long` en unidad mínima; volumen de sólidos en **cm³**; la unidad de cota y el tamaño de celda los fija este ADR con la condición de que **área de celda × unidad de cota = número entero de cm³**.
- **ADR-0005:** azar por clave; la rejilla no usa azar propio (las piedras de borde de TR-cam-009 lo piden con su clave).
- **ADR-0007:** parámetros en `data/` (JSONC con esquema), IDs de texto estables.
- **Generación (aprobada):** `pendiente_cauce_min` = 0,0005 por defecto, rango 0,0002–0,005; el paso mínimo de altura debe ser «bastante menor» que `pendiente_cauce_min` × celda (0,4 mm por celda en el peor caso).
- **Terraformación (aprobada), regla 6:** cada punto tiene una columna de arriba abajo; al empezar, una capa con suelo de `espesor_capa_m` y un fondo sin suelo y sin límite; excavar quita desde arriba; rellenar añade estratos encima; afloramientos de roca con su base fija (referencia de F3).
- **Obras hidráulicas (aprobada), N1:** una cara con acequia ocupa solo su celda de menor cota (empate: menor índice) para sembrar y edificar; bloquea la columna de las dos.
- Mapa de 4 km en el MVP; 8 km en la versión completa.

### Spike
- `spike-terreno-agua-caminos.md` (parcial, 2026-11-27): A10, un entero de 32 bits en mm o un `float32` bastan con celda de 1,5 m; con 0,5 m hacen falta 0,1 mm; `int16`, `half` y cm no sirven. B: Terrain3D rinde (0,13–6,4 ms para 1–64 ediciones sin colisión; `Collision.Update` 22 ms por llamada). Los canales < 2 m no se tallan en la altura.
- `spike-agua-subrejilla-embalses.md`, `spike-agua-refinado-local.md` y `sintesis-agua.md`: estudiaron la subrejilla de 8 m y el refinado a 2 m; **ADR-0001 los descartó** (P1, celda única de 2 m). Este ADR no los reabre.
- Sin spike propio: las cifras de memoria son **E** (cuenta propia). El guardado por trozos lo mide SP-9.

## Decisión
Las decisiones con coste o con varias opciones razonables las confirmó el usuario el 2026-12-01 (ver «Decisión del usuario»); el resto es consecuencia de los ADR aprobados.

### D1. Celda, tamaño e índices (consecuencia de ADR-0001)
- **Celda cuadrada de 2 m**, `A_celda` = 4 m² = 40 000 cm². Mapa de 4 km: 2000 × 2000 celdas; 8 km: 4000 × 4000. El lado del mapa en celdas sale del tamaño elegido en la creación de la partida (`partida/inicio-y-fin`) y debe ser múltiplo de 16 (validación).
- El lado de la celda es una **constante técnica en el código** (`CellSizeMm = 2000`) con comentario que cite ADR-0001 D1: cambiarlo invalida la calibración del agua y no es un parámetro de balance. Las especificaciones que usan `A_celda` y `lado_celda` (minería, edificios, terraformación) lo leen de la rejilla. **Decisión del usuario, 2026-12-01:** constante en el código frente a valor en `data/` validado como 2.
- **Hallazgo 12 de trazado:** queda fijado en 2 m; CE-42 (36 m²) y los números de las acequias no cambian.
- **Índice de celda:** `int` en orden de filas, `i = y × ancho + x`. Es el **orden canónico** de la rejilla: el de las ediciones de un tramo (TR-terra-011), el de `ElevationEdits`, el del hash y el del guardado.
- **Coordenadas:** la simulación trabaja en celdas; las posiciones del mundo llegan en `double` en metros (TR-trazado-004) y la celda es `floor(pos / 2 m)`. El origen del mapa es la esquina (0, 0).

### D2. Altura de la superficie
- **Densa, `int32` por celda**, valor absoluto con signo (la roca no tiene fondo: se puede bajar por debajo de 0).
- **Unidad — decisión del usuario, 2026-12-01: (a) 0,1 mm.**
  - (a) **0,1 mm** (rango ±214 km): 0,1 mm × 4 m² = 400 cm³ y 0,4 L = 4 unidades de agua, todo entero. La pendiente mínima de 0,0002 en 2 m (0,4 mm) son 4 unidades: el cauce desciende en cada celda.
  - (b) 1 mm (rango ±2147 km): 4000 cm³ y 40 unidades de agua por mm, también entero; pero 0,4 mm por celda no se representa: el cauce bajaría a escalones de 1 mm cada 2–3 celdas (F2 por tramos), con riesgo de pequeños charcos que el spike ya vio en el lecho no monótono.
  - **Recomendada: (a) 0,1 mm.** Mismo coste de memoria; cumple «bastante menor» con margen ×4 en el peor caso; el rango sobra.
- **Volumen de tierra:** sale exacto de la diferencia de alturas por el área, en cm³ (`long`), como pide ADR-0004.
- **Cota para el solver:** la simulación entrega la cota efectiva como el mismo entero; el solver (y la gemela, con la misma aritmética) la convierte a su formato interno. Se propone que `bedElevation` de `agua-nucleo.md` (hoy `float32` en m, «a contrastar») pase a `int32` en la unidad de D2 (propagación para la principal).

### D3. Columna de estratos
- **Lo que fija la regla 6 de terraformación:** al empezar, dos estratos (capa con suelo de `espesor_capa_m` y fondo sin límite), más la roca de los afloramientos por encima de su base. Excavar quita desde arriba; rellenar apila estratos nuevos encima.
- **Representación — decisión del usuario, 2026-12-01: (a) base densa más pila dispersa.**
  - (a) **Base densa más pila dispersa** (recomendada). Base densa por celda: sustrato de la capa (`byte`), sustrato del fondo (`byte`) y **cota del techo del fondo** (`int32`, unidad de D2). Lo que queda de la capa original es `min(superficie, techo de la capa) − techo del fondo` y no necesita guardarse aparte. Los estratos añadidos por relleno van en una **pila dispersa por celda** (diccionario por índice de celda, agrupado por trozo): sustrato, espesor (`int32`) y si lleva suelo, de abajo arriba. Un afloramiento es un estrato de roca en la pila inicial de sus celdas, con su base en la base densa. 6 B por celda: 24 MB a 4 km, 96 MB a 8 km.
  - (b) Columna completa densa con un máximo de N estratos por celda: simple de leer, pero N fijo choca con «rellenar apila sin límite» y cuesta N × 6 B por celda.
  - (c) Columna derivada de la semilla en cada lectura más la pila dispersa: casi sin memoria, pero cada lectura de estrato ejecuta parte de la generación y ata la rejilla al generador.
- **Referencia fija de F3** (superficie inicial): no se guarda; se reconstruye desde la semilla al cargar (TR-terra-009, opción ya recomendada en `rejilla-del-terreno.md`). En memoria es densa (`int32`, 16 / 64 MB) o se recalcula por trozo bajo demanda si el presupuesto de 8 km no da (D9).
- **Suelo (TR-suelo-001) — decisión del usuario, 2026-12-01: (a).** (a) `mo_pct` y `ph` densos para la capa con suelo de la superficie (2 × `uint16` en la unidad que fije suelo con ADR-0004: 16 / 64 MB), y para cada estrato enterrado con suelo dentro de la pila dispersa; (b) solo por columna (media de F1 al leer): pierde el suelo enterrado al volver a excavarlo, contra la regla 6. Dueño del dato: `mundo/suelo`; la rejilla solo le da sitio.

### D4. Caras: canales y acequias
- Cada celda tiene sus caras **este y sur**; las caras oeste y norte son las de sus vecinas (`agua-nucleo.md` §2). **Índice de cara:** `2 × i + d`, con `d` = 0 este y 1 sur. Orden canónico de `ChannelEdits`: por índice de cara.
- **Estado canónico del canal en la CPU: disperso** (diccionario cara → `channelWidth` en cm, `channelBed` en la unidad de D2 bajo la cota de la cara). Las acequias del MVP tocan una fracción mínima de las 8 M de caras. El búfer denso o disperso **de la GPU** es decisión del solver (TR-agua-015) y no cambia este contrato.
- **N1:** la celda ocupada de una cara con acequia es la de menor cota (empate: menor índice); la rejilla lo marca en la capa de ocupación. El **bloqueo de la columna** de las dos celdas no se guarda: se deriva de que alguna de sus cuatro caras tenga canal.
- El dueño del significado de la acequia (compuertas, estado de la obra) es `agua/obras-hidraulicas`; la geometría por cara vive en la rejilla y solo se escribe por su interfaz de edición (D8).

### D5. Trozos
- **Trozo de 16 × 16 celdas (32 m), común a todas las capas** y alineado con los trozos del agua (`lado_trozo_celdas` de `data/agua/`, que este ADR lee; la validación exige que el lado del mapa sea múltiplo). 4 km: 125 × 125 = 15 625 trozos; 8 km: 62 500.
- El trozo es la unidad de: versión para la vista (D7), índice espacial de entidades (D6), capas dispersas (D9) y guardado por diferencias (D10). El almacenamiento de las capas densas es **por filas** (D1); copiar un trozo son 16 tramos de 16 valores.
- **Compatibilidad con la vista (ADR-0017):** una región de Terrain3D de 256 vértices con `vertex_spacing` = 2 m son 16 × 16 trozos; 2000 celdas no son múltiplo de 256, así que la vista usa 8 × 8 regiones y deja 48 celdas de relleno en el borde. Sin verificar en Godot (Context7 solo confirma tamaños y límites).

### D6. Entidades sobre la rejilla
- Muros, paredes de roca, escalones abiertos, acopios, edificios y obras hidráulicas son **entidades** (tablas de ADR-0006) con una **huella** de celdas o caras. La rejilla guarda, por trozo, la lista ordenada de entidades que lo tocan (índice derivable: no entra en el hash ni en el guardado; test «reconstruido = incremental»).
- **Cota efectiva** = superficie + subida del obstáculo de la celda. Las subidas van en un diccionario disperso celda → subida (`int32`, unidad de D2), escrito solo por los manejadores de las entidades que suben cota (edificios, muros, pretiles). Es lo que la rejilla entrega al agua.
- **Escalón vertical de tierra (TR-terra-008) — decisión del usuario, 2026-12-01: (a).** (a) entidad de **cara vertical** (borde, causa) sin cambiar la altura de las celdas; el agua lo ve como diferencia de cota entre vecinas, sin nada nuevo en el solver; (b) rampa de una celda: sin entidad, pero cambia la geometría que el jugador pidió y el volumen movido.

### D7. Edición atómica, versiones e invalidación
- Solo cambian la rejilla los **comandos**, en la **fase 1**: los de la etapa `Terrain` (cota y columna: `editar_tramo`, `extraer_celda`…) antes que todos; después, en la etapa `General`, los que suben cota u ocupan (edificios, muros, acequias) a través de la interfaz estrecha de edición (D8).
- Cada comando **valida sin mutar** (`CanApply`) y luego aplica sin poder fallar, recorriendo sus celdas en **orden canónico**. Un tramo con celdas bloqueadas (N1, obra ajena) se rechaza entero.
- Al aplicar, la rejilla anota: celdas con cota efectiva cambiada, caras con canal cambiado y, por trozo y por grupo de capas (relieve, columna, ocupación, caras), la **versión** = número del paso.
- **Al cerrar la fase 1**, la rejilla publica el **conjunto de cambios del paso** (`TerrainChangeSet`): celdas cambiadas en orden canónico (una vez cada una, con su valor final), caras cambiadas y trozos tocados. De él salen `ElevationEdits` y `ChannelEdits` para `agua.entradas` (2a), y lo leen en la fase 2 vegetación (plantas afectadas), caminos (conectividad por sectores, TR-cam-007), rutas (replanificar o en la siguiente planificación, según caminos) y suelo. Quien tenga que cambiar estado propio por ello lo hace en su proceso; si toca a otro dueño, con un comando del paso siguiente (ADR-0003 D6).
- La vista (ADR-0010) compara versiones por trozo con las que tiene y copia solo los trozos sucios; el tope de ediciones por fotograma es de la vista (TR-terra-001).

### D8. Dueño único y lectura
- **`TerrainGrid` (`src/Simulation`, módulo `World/Terrain`) es el único dueño** de: altura, base y pila de la columna, subidas de cota, canales por cara, ocupación y el índice de entidades por trozo. Las capas de otros sistemas (suelo, zonas, copas, uso de caminos, cultivos, humedad) **las poseen sus sistemas**, con la forma y el trozo de este ADR.
- **Lectura:** `ITerrainReader`, solo lectura, inyectado a cualquier proceso. Fuera de la fase 1 la rejilla no cambia, así que los procesos de las fases 2 y 3 la leen en paralelo sin copias.
- **Escritura:** `ITerrainEditor` (par `CanApply…`/`Apply…`), inyectado **solo** en manejadores de comandos (ADR-0003 D6; test de arquitectura).
- **Mods:** no ven la rejilla interna. Actúan con comandos y leerán una vista de solo lectura por la ModApi cuando exista (ADR-0021).

### D9. Capas por celda y memoria
Cuenta propia (**E**) con D2 (a) y D3 (a). Denso = un valor por celda; disperso = diccionario por índice, agrupado por trozo.

| Capa | Dueño | Forma | Tipo por celda | 4 km | 8 km |
|---|---|---|---|---|---|
| Altura de la superficie | rejilla | Densa | `int32` | 16 MB | 64 MB |
| Base de la columna (2 sustratos y techo del fondo) | rejilla | Densa | 6 B | 24 MB | 96 MB |
| Referencia fija de F3 | rejilla (derivada) | Densa en memoria, no se guarda | `int32` | 16 MB | 64 MB |
| Pila de rellenos | rejilla | Dispersa | — | pequeño | pequeño |
| Subidas de cota (obstáculos) | rejilla | Dispersa | — | pequeño | pequeño |
| Canales por cara | rejilla | Dispersa | — | pequeño | pequeño |
| Ocupación (bits: no sembrar, no edificar, celda de acequia…) | rejilla | Densa | `byte` | 4 MB | 16 MB |
| Suelo de la superficie (`mo_pct`, `ph`) | suelo | Densa | 2 × `uint16` | 16 MB | 64 MB |
| Zona urbana y zona de explotación | zonas | Densas | 2 × `uint16` | 16 MB | 64 MB |
| Copas de vegetación | vegetación | Densa, recalculada por trozo sucio | `byte` | 4 MB | 16 MB |
| Uso de caminos, cultivos | caminos, cultivos | Dispersas | — | pequeño | pequeño |
| Humedad del suelo y acuífero | agua | ADR-0013 (GPU o CPU) | — | — | — |
| **Total denso en la CPU** | | | 24 B | **~96 MB** | **~384 MB** |

Más el agua en la GPU (~144 MB a 4 km, ~0,6 GB a 8 km; ADR-0001) y la lámina publicada en la CPU (16 / 64 MB).
- **Presupuesto — decisión del usuario, 2026-12-01:** rejilla en la CPU **≤ 128 MB a 4 km** y **≤ 512 MB a 8 km**; si 8 km no cabe en el equipo de referencia, la referencia de F3 pasa a calcularse por trozo bajo demanda (−64 MB). Una capa densa nueva exige actualizar esta tabla.

### D10. Guardado (contrato para ADR-0012)
- **Lo que la rejilla exporta:** semilla y versión del generador (con los mods de datos que lo afectan), y el estado que no se puede regenerar.
- **Forma — decisión del usuario, 2026-12-01: (a) semilla + trozos editados; el respaldo con estado completo lo decide ADR-0012.**
  - (a) **Semilla + trozos editados**: cada trozo lleva una marca «editado desde la generación»; se guardan completos (altura, base de la columna) solo esos trozos, más las capas dispersas enteras. Al cargar: se regenera el valle y se sobrescriben los trozos guardados. Una partida típica toca pocos trozos (SP-9 lo mide).
  - (b) Estado completo: 40 MB sin comprimir a 4 km (altura y base); no depende del generador, pero ocupa y tarda más.
  - (c) Semilla + registro de comandos: descartada; cargar exigiría repetir toda la partida.
  - Con (a), una versión distinta del generador hace inservible el guardado, y al cargar ya es tarde para remediarlo: ADR-0012 debe decidir si guarda también el estado completo (b) como respaldo (por ejemplo, solo al cambiar de versión del juego).
- El índice de entidades, el bloqueo de columna, la referencia de F3 y la ocupación derivada de entidades **no se guardan**: se reconstruyen.

### D11. Hash
`TerrainGrid` implementa `IHashableState` (ADR-0002 D11): altura y base densas en orden canónico, después pila, subidas y canales en orden de índice. No entran los derivables de D10. Objetivo: ≤ 10 ms a 4 km (a medir; el hash solo se pide a demanda en el juego, P12 de ADR-0002).

### D12. Parámetros
En `data/mundo/rejilla` (ADR-0007): ninguno de balance. La rejilla lee `lado_trozo_celdas` de `data/agua/` y el tamaño del mapa de la partida. El lado de la celda y la unidad de la altura son constantes técnicas con comentario (D1, D2).

### Diagrama
```
generación (ADR-0009) ──rejilla inicial inmutable──▶ TerrainGrid (dueño único)
                                                        ▲  │
fase 1: etapa Terrain (editar_tramo, extraer_celda) ────┘  │ ITerrainEditor solo en manejadores
        etapa General (edificios, muros, acequias) ────────┘
                                                           │ al cerrar la fase 1
                                         TerrainChangeSet (celdas, caras, trozos; orden canónico)
                           ┌───────────────────┬───────────┴─────────┬────────────────────┐
                 2a agua.entradas      vegetación, suelo       caminos y rutas     versiones por trozo
             (ElevationEdits,            (fase 2)              (conectividad)      → vista (ADR-0010)
              ChannelEdits)
fases 2-3: ITerrainReader (solo lectura, en paralelo)
guardado: semilla + trozos editados + capas dispersas (ADR-0012)
```

### Interfaces
Internas de `src/Simulation` (no son ModApi). Nombres propuestos.

```csharp
namespace TheGrass.Simulation.World.Terrain;

public readonly record struct CellIndex(int Value);          // row-major: y * width + x
public readonly record struct FaceIndex(int Value);          // 2 * cell + (0 east, 1 south)
public readonly record struct ChunkIndex(int Value);         // row-major over chunks
public readonly record struct Elevation(int Units);          // unit fixed by ADR-0008 D2

public sealed record GridShape(int WidthCells, int HeightCells, int ChunkSideCells);

public enum TerrainLayerGroup : byte { Relief, Column, Occupancy, Faces }

public interface ITerrainReader
{
    GridShape Shape { get; }
    Elevation Surface(CellIndex cell);
    Elevation Effective(CellIndex cell);                     // surface + obstacle rise
    StrataColumnView Column(CellIndex cell);                 // top to bottom, read-only
    CellOccupancy Occupancy(CellIndex cell);
    FaceChannel Channel(FaceIndex face);                     // width 0 = no channel
    bool IsColumnLocked(CellIndex cell);                     // derived (N1)
    long ChunkVersion(ChunkIndex chunk, TerrainLayerGroup group);
    void CopyChunk(ChunkIndex chunk, TerrainLayerGroup group, Span<int> destination);
}

// Injected only into command handlers (ADR-0003 D6).
public interface ITerrainEditor
{
    bool CanApply(in TerrainEdit edit, out ReasonCode reason);
    void Apply(in TerrainEdit edit);                         // cannot fail after CanApply
}

public sealed class TerrainChangeSet
{
    public long Step { get; }
    public ReadOnlySpan<CellIndex> ChangedCells { get; }     // canonical order, unique
    public ReadOnlySpan<FaceIndex> ChangedFaces { get; }
    public ReadOnlySpan<ChunkIndex> TouchedChunks { get; }
}
```

### Pautas de implementación
- `TerrainGrid` **debe** ser el único que escribe altura, columna, subidas de cota, canales por cara y ocupación. **No debe nunca** exponer sus arreglos con escritura.
- `ITerrainEditor` **debe** inyectarse solo en manejadores de comandos; un test de arquitectura lo comprueba.
- La rejilla **solo debe** cambiar en la fase 1. Los comandos de cota y columna **deben** ir en la etapa `Terrain`.
- Toda iteración que cambie estado o produzca una lista para otro sistema **debe** recorrer las celdas por índice canónico creciente (filas).
- Toda altura, espesor y cota **debe** ser un entero en la unidad de D2. **No debe nunca** guardarse una altura en `float` o `double` en la simulación.
- El volumen de tierra **debe** calcularse como diferencia de alturas × área en cm³ (`long`).
- `ElevationEdits` y `ChannelEdits` **deben** salir del `TerrainChangeSet` del paso, con una entrada por celda o cara y su valor final.
- Una capa por celda nueva **debe** declarar dueño, forma (densa o dispersa), tipo y MB a 4 y 8 km en la tabla de D9 (o en su ADR) y usar el trozo de D5.
- Los índices derivables (entidades por trozo, bloqueo de columna, referencia de F3) **no deben** entrar en el hash ni en el guardado y **deben** tener un test «reconstruido = incremental».
- La vista **no debe nunca** leer la rejilla de trabajo: solo lo que publica ADR-0010 con versión por trozo.

## Alternativas consideradas
### Alternativa 1: celda de 8 m con refinado a 2 m, o terreno a 1–1,5 m y agua a 2 m
- Descripción: rejillas distintas para el terreno y el agua (spikes de subrejilla y refinado; spike del terreno).
- Pros: menos memoria del agua o más detalle del terreno.
- Contras: dos rejillas que conciliar en cada edición; ADR-0001 eligió P1.
- Por qué no se eligió: lo decide ADR-0001 D1 (aprobado).

### Alternativa 2: altura en `float32` o `double`
- Pros: directa para la GPU y la vista.
- Contras: el volumen de tierra no es exacto y el resultado depende del orden; contra ADR-0004.
- Por qué no se eligió: ADR-0004.

### Alternativa 3: almacenamiento por trozos (cada trozo, su arreglo)
- Pros: copia y guardado por trozo directos; trozos vacíos sin memoria.
- Contras: el índice de celda y de cara se complica, y la subida al solver y los recorridos por filas también; el mapa entero existe siempre.
- Por qué no se eligió: el trozo es una unidad lógica (versión, índice, guardado); el coste de copiar 16 tramos por trozo es despreciable.

### Alternativas de D2, D3, D6, D9 y D10
Están en cada decisión, con su recomendada.

## Consecuencias
### Positivas
- Una sola rejilla, un solo trozo y un solo orden canónico para todos los sistemas: las listas para el agua, el hash y el guardado salen igual.
- Balance de tierra exacto y conversión entera entre altura, volumen de tierra y agua.
- La vista y el guardado trabajan por trozos sucios; las fases 2 y 3 leen sin copias ni bloqueos.

### Negativas (costes aceptados)
- ~96 MB de CPU a 4 km y ~384 MB a 8 km solo en capas densas.
- El guardado por diferencias ata la partida a la versión del generador.
- La pila dispersa de rellenos complica la lectura de la columna frente a un arreglo fijo.

## Riesgos
- El generador cambia entre versiones y un guardado (a) deja de cargar → versión del generador en el guardado; ADR-0012 decide el respaldo con estado completo.
- Un tramo muy grande hace un `TerrainChangeSet` enorme y una fase 1 lenta → el tope de celdas por tramo es de terraformación (`tamano_tramo_m`); medir con 10 000 celdas (S-5 P3 midió ≤ 0,1 ms en el solver).
- La pila dispersa crece sin límite en zonas de relleno repetido → fusionar estratos contiguos del mismo sustrato y suelo al apilar (misma tierra, mismo estado).
- `bedElevation` en `float32` en el solver pierde precisión a cotas altas (~0,06 mm a 1000 m) → D2 propone pasar el entero al solver.
- **Generación V14** pide `ancho_cauce_m` ≥ 2 celdas (4 m) y el valor por defecto es 3 m → con la celda de 2 m, V14 falla; el spike del método único vio que 1,5 celdas basta con lecho monótono. **Decisión del usuario, 2026-12-01:** cauce mínimo de V14 = 1,5 celdas (3 m) con lecho siempre descendente; lo propaga otra sesión a generación.

## Rendimiento
- CPU: aplicar un tramo es lineal en sus celdas; publicar el conjunto de cambios, lineal en lo cambiado; ninguna operación recorre el mapa en un paso normal.
- Memoria: D9.
- Carga: regenerar el valle (≤ 60 s a 4 km, TR-mapa-002) más sobrescribir los trozos guardados.
- Guardado: (a) pocos MB en una partida típica (**E**); (b) ~40 MB sin comprimir a 4 km, más el agua (~48 MB, ADR-0001).

## Determinismo y mods
- Sin azar ni coma flotante en el estado; orden canónico por índice; mismo hash en cualquier equipo para la rejilla (la salvedad del agua es de ADR-0001 D11).
- Mods: solo comandos; un mod de datos que cambie la generación entra en la versión del generador del guardado.

## Migración
No hay código en `src/`. Los prototipos de los spikes son desechables.

## Criterios de validación
- Excavar y rellenar el mismo hueco deja la altura, la columna y el volumen acopiado como estaban, con igualdad.
- Un cauce con `pendiente_cauce_min` = 0,0002 baja en cada celda (con D2 a).
- Aplicar los mismos comandos en otro orden de llegada dentro del paso da el mismo `TerrainChangeSet` y el mismo hash.
- Guardar con (a) y cargar da el mismo hash que no guardar.
- «Reconstruido = incremental» para el índice de entidades, el bloqueo de columna y la ocupación.
- Memoria medida de las capas densas dentro del presupuesto de D9 a 4 y 8 km.

## Revisión de esta sesión
Sesión sin ventana; revisión propia (regla de ahorro), con estas lentes:
- **Godot y C#:** sin APIs de Godot; la interfaz no expone tipos del motor. Terrain3D solo condiciona el tamaño del trozo (Context7).
- **Arquitectura:** respeta ADR-0001 (rejilla, caras), 0002 (fase 1, hash, sin copiar rejillas por paso), 0003 (etapa `Terrain`, atomicidad) y 0004 (cm³ y condición de D1). Propone un módulo nuevo `World/Terrain` dentro de `src/Simulation` (sin ensamblado nuevo).
- **Sincronía con las especificaciones:** `channelWidth`/`channelBed`, `ElevationEdits`/`ChannelEdits`, `A_celda`, `lado_celda`, `espesor_capa_m` coinciden con `agua-nucleo.md`, obras hidráulicas, minería y terraformación. Diferencias: `bedElevation` (`float32` en `agua-nucleo.md`, entero aquí) y V14 de generación (riesgos). No se compararon los nombres de suelo, zonas, cultivos y caminos más allá de sus filas TR.
- Conviene pasarlo por `technical-director` y `godot-csharp-specialist` antes de aprobarlo, y `/architecture-review` en otra sesión.

## Revisión previa a la escritura
Hecha el 2026-12-01 por la sesión `rev-rejilla`, con dos especialistas en paralelo (solo lectura). **Ninguno bloquea de forma terminante, pero el `technical-director` marca cuatro bloqueos de aprobación que no se han corregido porque tocan el diseño y los decide la principal con el usuario.**

### `technical-director`: CONCERNS
Bloqueos (sin corregir salvo el 1):
1. ADR-0006 figuraba «sin escribir»: **corregido** en `relacionados`, «Depende de» y «Última verificación».
2. Las capas dispersas (pila de rellenos, subidas de cota, canales) como diccionario chocan con el orden canónico: ADR-0006 D3 dice que un índice basado en `Dictionary` solo se consulta, nunca se recorre, y D4 fijó para cultivos una tabla de clave natural. Propuesta: tabla de clave natural ordenada por celda o por cara (patrón ADR-0006 D4); D9 debe citar ADR-0006 en la fila de cultivos. **Pendiente.**
3. El sustrato se guarda como `byte` (el entero de contenido de ADR-0007 punto 9 «nunca se guarda»). Propuesta: exportar y hashear por ordinal con la lista de IDs delante (ADR-0006 D8) y validar el máximo de 256 sustratos con mods (TR-mapa-006). **Pendiente.**
4. La fórmula de la capa restante de D3 (a) (`min(superficie, techo de la capa) − techo del fondo`) falla tras excavar y rellenar, y D3 no dice quién rebaja el techo del fondo al excavar por debajo; con ello falla el primer criterio de validación. Opciones: (A, recomendada) derivar: capa restante = `max(0, min(fondo de la pila, techo inicial de la capa) − techo del fondo)`, con el fondo de la pila = `superficie − Σ espesores de la pila` y `techo del fondo = min(techo del fondo, superficie)` al excavar, sin memoria extra; (B) guardar el techo actual de la capa (+4 B por celda, +16 MB a 4 km y +64 MB a 8 km). Hay que decir también dónde está el techo inicial de la capa en los afloramientos. **Pendiente de decisión del usuario.**

Menores pendientes (se aplican con las correcciones de arriba o en la aprobación):
- D6 y D8: las subidas las escriben los manejadores a través de `ITerrainEditor` inyectado (ADR-0003 D6); y si las subidas se derivan de las huellas, son derivadas (ni guardado ni hash, con su test).
- D10: «capas dispersas enteras» no incluye las de cultivos ni caminos (cada sistema exporta lo suyo, ADR-0006 D2); la lista de trozos editados se guarda pero no entra en el hash.
- D5 y D12: `lado_trozo_celdas` en `data/agua/` es unidad de guardado y de alineación con Terrain3D: constante técnica de la rejilla que el agua lee, o validación igual a 16 y registro en el guardado; no crear `data/mundo/rejilla` si no tiene parámetros.
- «Requisitos que cubre»: marcar «(parte)» TR-cam-009, TR-veg-002, TR-zonas-001/004 (el Bosque de difuntos de TR-zonas-004 no está en D9: `[PREGUNTA]` o remitir a su ADR); añadir TR-edif-001 (parte: tamaño de celda) y TR-min-001 (parte: columna por sustrato).
- D1: la conversión `floor(pos / 2 m)` se hace al emitir el comando y el comando lleva índices de celda, no `double`.
- D5: pendiente para ADR-0017 si la altura es de centro de celda o de vértice (2000 celdas, 2001 vértices); sin verificar.

### `godot-csharp-specialist`: CONCERNS (sin bloqueos de diseño)
Limitación: Context7 no estuvo disponible para el agente; nada de Terrain3D (tamaños de región, `vertex_spacing`, tope de regiones) está verificado y sigue marcado «sin verificar».
Mayores, a corregir antes de aprobar (no aplicados: tocan la interfaz y el diseño de D3/D4):
1. `CopyChunk(..., Span<int>)` no sirve para `Column` (`byte`, `byte`, `int32`), `Occupancy` (`byte`) ni `Faces` (disperso): copia por capa (`CopyRelief`, `CopyOccupancy`, `CopyColumn`) o genérico `CopyChunk<T> where T : unmanaged`, más una enumeración aparte para las dispersas.
2. Los «6 B por celda» de la base de la columna en un `struct { byte, byte, int }` son 8 B por el relleno; guardarla como tres arreglos paralelos (`byte[]`, `byte[]`, `int[]`) mantiene los 6 B (24 MB a 4 km) y mejora hash y copia por filas.
3. El orden de iteración de `Dictionary<int,T>` no está garantizado tras borrados: ordenar claves o usar contenedor ordenado; test «mismo estado por caminos distintos, mismo hash»; no usar `GetHashCode` de `record struct` en caminos que afecten al resultado (se solapa con el bloqueo 2 del director).
Menores: validar `lado_trozo_celdas` como potencia de 2 que divide 256 y el lado del mapa múltiplo de él; restar y multiplicar en `long` el volumen (`checked` en Debug); definir `TerrainEdit` (`readonly struct`, `in`), `ReasonCode`, `StrataColumnView` (`readonly ref struct`, sin captura), `CellOccupancy`, `FaceChannel`, y decir que los spans del `TerrainChangeSet` solo valen durante el paso; fijar little-endian al hashear `int[]` como bytes (ADR-0002) y separar el objetivo de hash a 8 km (~15–20 ms); guardar `ChunkVersion` en arreglos planos (`long[]` por grupo).

### Resultado
Con dos CONCERNS y cuatro bloqueos de aprobación del director (el 1 ya corregido), el ADR no está listo para aprobarse: faltan los bloqueos 2–4 y los mayores del especialista, que se resuelven con un `/architecture-decision` de revisión de la principal.

## Decisión del usuario
El 2026-12-01 el usuario confirmó las nueve recomendadas (abajo). El documento sigue en `borrador` hasta que la principal lo apruebe.

## Preguntas abiertas
Ninguna de las nueve preguntas sigue abierta; quedan como registro.
1. **Decidido (usuario, 2026-12-01)** Unidad de la altura (D2): `int32` en 0,1 mm.
2. **Decidido (usuario, 2026-12-01)** Columna de estratos (D3): base densa (dos sustratos y techo del fondo) más pila dispersa.
3. **Decidido (usuario, 2026-12-01)** Suelo (D3, TR-suelo-001): `mo_pct` y `ph` densos en la superficie, más estratos enterrados en la pila.
4. **Decidido (usuario, 2026-12-01)** Escalón vertical (D6, TR-terra-008): entidad de cara vertical.
5. **Decidido (usuario, 2026-12-01)** Presupuesto de memoria (D9): ≤ 128 MB a 4 km y ≤ 512 MB a 8 km, con la referencia de F3 bajo demanda si 8 km no cabe.
6. **Decidido (usuario, 2026-12-01)** Guardado (D10): semilla + trozos editados; el respaldo con estado completo lo decide ADR-0012.
7. **Decidido (usuario, 2026-12-01)** Lado de la celda como constante técnica en el código, no en `data/` (D1).
8. **Decidido (usuario, 2026-12-01)** Canales por cara dispersos en la CPU; el búfer de la GPU lo decide el solver (D4, TR-agua-015).
9. **Decidido (usuario, 2026-12-01)** Bloqueo de columna de N1 deducido de las caras, sin capa propia (D4).
10. Para la principal (no se decide aquí): `bedElevation` entero en `agua-nucleo.md` (D2; aplicado en esta sesión, 2026-12-01) y V14 de generación con cauce mínimo de 1,5 celdas y lecho descendente (decidido por el usuario, lo propaga otra sesión).
