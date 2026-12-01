---
titulo: Spike — generación del mapa con la técnica del esqueleto (SP-1, R-01 resto)
sistema: mundo/generacion-del-mapa
estado: borrador
fecha: 2026-12-01
relacionados: [docs/20-arquitectura/vision-general.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md, docs/30-investigacion/spike-terreno-agua-caminos.md, docs/30-investigacion/sintesis-agua.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md]
origen: SP-1 de vision-general.md (R-01 del paquete, lo que no midió spike-terreno-agua-caminos)
resultado: parcial
---

# Spike: generación del mapa con la técnica del esqueleto (SP-1)

Ficha transversal en `docs/30-investigacion/` por indicación de la sesión principal (ruta reclamada), aunque el sistema es `mundo/generacion-del-mapa`. Sesión en paralelo sin usuario: las decisiones no tomadas se aplican con la recomendada y se marcan `[PREGUNTA: aplicada la recomendada …]`.

## Pregunta
¿La técnica del esqueleto (cauce y piezas fijados primero, relieve enmascarado alrededor, remate determinista) da el valle de la especificación (casos de CA-05 y las garantías asociadas) y la generación de un mapa de 4 km, con el asentamiento del agua y la preparación de la vista, cabe en 60 s en la máquina de referencia, con un resultado que no dependa del orden en que se generan las partes?

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-mapa-002 | Generación ≤ 60 s por fases en un equipo de referencia, para 4 km (8 km sin requisito) | generación, Pendiente de arquitectura |
| TR-mapa-003 | Ruido en C# puro, hash de semilla, subsemillas por fase, independiente del orden de generación | generación, Pendiente «Determinismo» |
| TR-mapa-004 | Generación en segundo plano con progreso y cancelación | generación, Pendiente |
| TR-mapa-008 | Técnica del esqueleto: cauce con descenso impuesto, máscaras del ruido, terrazas con escarpes, apertura del meandro, curva del inicio, fundido y drenaje | generación, Pendiente |
| TR-mapa-009 | Sin trascendentes en las comparaciones (tangentes precalculadas) | generación, Pendiente «Determinismo» |

## Decisiones que alimenta
ADR-0009 «Generación determinista del mapa» (vision-general, fila 8; TR-mapa-002, 003, 004, 007, 008, 009, 010). Toca de paso: ADR-0008 D3/D9 (referencia de F3 por trozo bajo demanda) y ADR-0001 D12 (días de G en el asentamiento).

## Restricciones
- Premisas de CLAUDE.md: generación en `Simulation`, C# puro sin Godot; RNG con semilla inyectada, sin `Random` ni `DateTime`; valores en `data/` (en el spike, `params.json`).
- ADRs aprobados que aplican:
  - ADR-0004: `double` con funciones propias sin FMA (prohibidos `Math.Tan`, `Atan`, `Sin`…), cantidades en `long`; reducciones de `double` en orden fijo, sin acumuladores por hilo.
  - ADR-0005 (A-3): azar sin estado, H = xxHash64 sobre (propósito, a, b, c) con la semilla como semilla del hash; la generación tira por celda o por pieza con su clave. La semilla de 64 bits sale del texto con xxHash64 sobre UTF-8, sin normalización Unicode dentro de `Simulation`.
  - ADR-0008: celda de 2 m (2000 × 2000 a 4 km), altura `int32` en 0,1 mm, trozos de 16 × 16, orden canónico por filas, base de la columna (dos sustratos y techo del fondo) inmutable y regenerable desde la semilla; la referencia de F3 se reconstruye desde la semilla al cargar (o por trozo bajo demanda si 8 km no cabe).
  - ADR-0001 D12: asentamiento = método no explícito y, si cabe en los 60 s, unos días de G.
  - ADR-0007: parámetros en datos (aquí `params.json` con los valores propuestos de la especificación).
- Determinismo exigido: mismo hash con la misma semilla y datos en la misma máquina; además, mismo hash con otro orden de generación de las partes y otro número de hilos. El hash igual entre equipos (ADR-0004) no se puede medir con una sola máquina: se usa como sustituto ejecutar sin intrínsecos de hardware (`DOTNET_EnableHWIntrinsic=0`).
- Máquina de medición (una sola, x64): Windows 11 Home 10.0.26300, Intel Core i7-13700HX (16 núcleos, 24 hilos), 31,7 GB de RAM, RTX 4070 Laptop; .NET SDK 8.0.428. Es el portátil de ADR-0001. Equipo de referencia: `[PREGUNTA: aplicada la recomendada — este portátil (vision-general, recomendación 12); como sustituto de una CPU de gama media se repite la medida limitada a 8 hilos]`.
- Arranque: normal (especificación de generación aprobada; ADR-0004, 0005, 0007 y 0008 aprobados).

## Opciones
### Técnica del esqueleto
- **A. Esqueleto analítico sobre un campo de distancia al eje (propuesta nueva, la que se construye).** El eje del cauce es una polilínea suave (curva C² con tramos rectos perpendiculares en los bordes y la curva del inicio como vértice de una oscilación en el punto del eje más cercano al centro). Una transformada de distancia euclídea exacta con rasgo (Felzenszwalb–Huttenlocher, por columnas y filas en paralelo) da a cada celda su punto más cercano del eje; se refina con la proyección exacta sobre los segmentos vecinos: distancia con signo `d` y abscisa `t`. Cota del cauce `z_c(t)` impuesta desde la salida (F2). Cada forma (cauce, lecho, llanura, escarpes, terrazas, ladera, meseta) es una banda de `d` con su perfil sobre `z_c(t)` (el «cauce más cercano» de la especificación). Piezas y ramblas, meandros, charca y afloramientos se tallan después, en orden fijo. El ruido del relieve (fBm de gradiente con H por nodo de retícula) se multiplica por una máscara que vale 0 en piezas, terrazas y escarpes. Remate global: fundido por máscara de las octavas gruesas, drenaje con priority-flood+ε (Barnes et al. 2014, https://arxiv.org/abs/1511.04463) sembrado en cauce, charca y meandros, y marcado de roca por pendiente con tangentes precalculadas. Ganaría si cumple las garantías por construcción y cabe en tiempo. Se descarta si el remate no puede cumplir CA-05 o si el campo de distancia rompe las terrazas (escalones entre meandros).
  - Variante A-g (radio de curvatura del eje grande): radio mínimo del eje ≥ semiancho del valle, para que la discontinuidad de `t` (eje medial interior) caiga fuera de las terrazas. A-p (radio pequeño, meandros más marcados) muestra el escalón. Se miden las dos.
- **B. Red de drenaje sobre malla irregular con erosión (mapgen4, Red Blob Games, https://www.redblobgames.com/maps/mapgen4/).** No se construye: no fija piezas antes del relieve ni da terrazas con altura exacta sobre el cauce, así que las garantías pedirían comprobación con reintento, que la regla «nunca falla» prohíbe. Se lleva al ADR como alternativa descartada por la especificación, no por medida.
- **C. Erosión hidráulica o «Procedural Riverscapes» (Peytavie et al. 2019, https://hal.science/hal-02097791).** No se construye: coste alto y sin garantía de forma; misma objeción que B.
- **Opción más simple que podría bastar:** A sin las variantes de curvatura, con el drenaje en un solo hilo. Es la que se mide primero.

### Orden de generación
- **O1. Fases por trozo puras más fases globales en orden fijo (la que se construye).** Lo que depende solo de la celda (perfil, ruido, máscaras, estratos, xerófilas dispersas) se calcula por trozo en cualquier orden y número de hilos; lo global (EDT por columnas y filas, drenaje, selección de afloramientos y plantas por rango de H) tiene un orden definido por los datos.
- **O2. Generador secuencial con estado.** Descartado por ADR-0005 (A-1); no se mide.

### Regeneración de un trozo (ADR-0008 D3 y D9)
- **R1. Regenerar el mapa entero al cargar.** Coste = generación sin asentamiento.
- **R2. Fases locales del trozo más el registro de correcciones.** El remate es global (drenaje), pero sus efectos se guardan como diferencias por celda en el registro; un trozo se regenera con sus fases locales y aplica sus correcciones. Se mide si da lo mismo que la generación completa y cuánto cuesta.
- **R3. Guardar la referencia de F3 en el guardado.** No se mide: coste de guardado (SP-9).

### Asentamiento (ADR-0001 D12)
- **S-ne. No explícito propio:** profundidad normal de Manning en la sección compuesta (cauce + lecho seco) con el caudal de primavera, y relleno por cota conectado desde el cauce (charca). Es la idea de `Settle.cs` de spike-agua-metodo-unico, reescrita para un cauce en polilínea (la de S2 usa secciones por columna). El coeficiente de Manning no está en hidrología: `[PREGUNTA: aplicada la recomendada — n = 0,035, grava]`.
- **S-G. Días de G (GPU):** no se mide aquí (necesita ventana); se estima con el dato de ADR-0001 (~1,4 s por día en estiaje, estimado).

### Vista
- **V-cpu.** Lo que hace la CPU para entregar a Terrain3D: imagen de alturas `float32` por región de 256 px, mapa de control (sustrato de la capa) e instancias de plantas por trozo (12 `float` cada una). Se mide en C#.
- **V-t3d.** Importar en Terrain3D y subir a la GPU: no se mide (sin ventana y sin instalar Terrain3D); se estima con spike-terreno-agua-caminos (1,0 s de regiones a 8 km, 1,5 s en total).

## Métricas y criterios (fijados el 2026-12-01, antes de medir)
Sin usuario: tabla aplicada con las recomendadas y marcadas. Lista cerrada; como mucho 5 pasadas por medida de tiempo (CA-24 pide la mediana de 5) y 1–2 por medida de garantías o determinismo.

| # | Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen del criterio |
|---|---|---|---|---|---|---|
| M1 | Tiempo por fase: esqueleto, relieve, remate, estratos y vegetación, asentamiento no explícito, vista (CPU) | s, mediana y máximo de 5 | `scripts/medir-generacion.ps1` → `Banco.dll tiempo` | 4 km; 24 y 8 hilos | Total con G y Terrain3D estimados ≤ 60 s | TR-mapa-002, CA-24 |
| M2 | Lo mismo a 8 km | s | Igual | 8 km, 24 hilos, 1 pasada | Dato | TR-mapa-002 (sin requisito a 8 km) |
| M3 | Determinismo: hash de todo lo expuesto (altura, base de columna, forma, mapa estático, afloramientos, plantas, inicio, registro) | igual / distinto | `det`: 2 ejecuciones; orden de trozos por filas, inverso y barajado; 1, 8 y 24 hilos; y otro proceso con `DOTNET_EnableHWIntrinsic=0` | 4 km, semilla «valle-1» | Idéntico en todas | TR-mapa-003, CA-01, ADR-0004 |
| M4 | Regeneración de un trozo con R2 | igual / distinto; ms por trozo | `trozo`: 64 trozos elegidos por H, frente a la generación completa | 4 km | Idéntico (coste: dato) | ADR-0008 D3, D9 |
| M5 | Garantías (función única) sobre las semillas de prueba: CA-03a–d, CA-04a, CA-04c, CA-05a–f, CA-07a–c, CA-08a, CA-09a–b, CA-10a, CA-11 (leña ≥ 42,6 m³, nopales ≥ 974), CA-12e, CA-12f, CA-19a–b (con S-ne); CA-02 (hashes distintos) | % de semillas que pasan cada criterio | `garantias` sobre «s-000» … «s-099» | 4 km, A-g | 100 % | pruebas.md; «nunca falla» |
| M6 | CA-05g (el ruido no llega a terrazas ni escarpes) | celdas que difieren fuera del registro | `ca05g`: dos ruidos de gran amplitud | 4 km, 3 semillas | 0 | CA-05g |
| M7 | Escalones de las terrazas entre meandros (pregunta abierta de la especificación) | pares de celdas de terraza con F1 > `pendiente_terraza_max_grados` fuera del registro | `garantias` con A-g y A-p | 4 km, 100 semillas | Dato (la decisión sobre la referencia es del usuario) | Preguntas abiertas de la especificación |
| M8 | Cancelación | ms máximos entre dos comprobaciones de cancelación | `tiempo` (contador interno) | 4 km | `[PREGUNTA: aplicada la recomendada — ≤ 500 ms]` | TR-mapa-004 |
| M9 | Memoria | MB del proceso al final de la generación (pico de trabajo) | `tiempo` (`Process.PeakWorkingSet64`) | 4 y 8 km | Dato (ADR-0008 D9 da 128 MB a la rejilla en partida, no a la generación) | ADR-0008 |
| M10 | Trascendentes | llamadas a `Math.Sin/Cos/Tan/Atan/Exp/Log/Pow` en el código del generador | `grep` del código del spike | — | 0 (TR-mapa-009) | ADR-0004 D6, D10 |

Notas de medición: build `Release`; una generación de calentamiento antes de las 5 medidas; se informa mediana y máximo. ε de altura = 1 × 10⁻⁴ m (pruebas.md, convenciones); con la altura en 0,1 mm se compara en unidades enteras (ε = 1 unidad). Vecindad de F1: 8 vecinos `[PREGUNTA: aplicada la recomendada — 8 vecinos, distancia 2 m o 2√2 m; se informa también con 4 donde cambie el resultado]`.

Cambios posteriores a los criterios: ninguno en métricas ni umbrales. Cambios de implementación antes de la tanda (no de criterio), con su porqué:
- El campo de distancia no es una EDT global: es la **proyección exacta sobre la polilínea por trozo**, con los segmentos candidatos de cada trozo (todos los que pueden ser el más cercano a alguno de sus puntos). Es exacta, local y no depende del orden, y permite medir R2.
- El drenaje no es el priority-flood+ε con cola FIFO de Barnes: con un ε finito (1 cm por celda) esa variante sube en cascada el lecho y las terrazas (hasta 11 m de media en la primera prueba). Se usa la variante con todas las celdas en la cola de prioridad por su **cota final** (hallazgo 4).
- Parámetros técnicos ajustados en las pruebas previas para no fallar por construcción: escarpe objetivo 14° (no 15°) y transición de la llanura en la curva del inicio de 900 m (no 300), porque la transición corta empinaba los escarpes por encima de 20°; los afloramientos se colocan sobre el terreno ya drenado y se drena otra vez.

## Plan
- **Se construye** (consola .NET 8 sin Godot, base v1.1 `banco`): semilla y H (xxHash64 + SplitMix64), funciones propias (tangente por serie), eje del cauce, EDT con rasgo, perfil por bandas, piezas (curva del inicio, rellano, charca y conexión, afloramiento de inicio), ramblas, meandros abandonados, afloramientos, ruido enmascarado, recorte, remate (fundido, drenaje, roca) con registro, base de la columna, forma del valle, mapa estático, vegetación (arranque con leña, nopalera, ribera, dispersas), asentamiento S-ne, preparación de la vista en CPU, hash, función de garantías y medidas M1–M10.
- **Se corta:** tramo de cruce de las ramblas con orillas llanas (CA-12h, parcial), mods, guardado, interfaz, Godot y Terrain3D, días de G, vegetación con la lista real de especies (se usan tres especies sintéticas: chopo 0,4 m³ de madera y 0,2 de leña; nopal; xerófila), suelo.
- **Orden:** 1) esqueleto y perfil con CA-05 (lo que puede descartar la técnica); 2) remate y garantías; 3) tiempos; 4) determinismo y regeneración de trozo; 5) vista y 8 km.
- **Tiempo máximo:** `[PREGUNTA: aplicada la recomendada — esta sesión (un día de trabajo); si se agota, se cierra PARCIAL con lo medido]`.
- Código: `prototypes/spike-generacion/` (base v1.1, `BASE-VERSION.txt`) · Salidas: `prototypes/spike-generacion/resultados/`.

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| 2026-12-01 | 95c159e | Copia de la base v1.1 (`banco`) con `nuevo-spike.ps1` | — | `BASE-VERSION.txt`: v1.1 |
| 2026-12-01 | 0dd35ae–93a58a0 | Pruebas previas con `Banco.dll gen --check` (valle-1, valle-2) | i7-13700HX | Ajustes de implementación anotados arriba |
| 2026-12-01 | 93a58a0 | `scripts/medir-generacion.ps1` (tanda única, M1–M10) | i7-13700HX, 24 hilos, .NET 8.0.34 | 11 ficheros en `resultados/2026-12-01-*` (commit d9a6c51) |

## Resultados
Una sola máquina x64 (la de Restricciones): nada de esto prueba la igualdad entre equipos ni el rendimiento en una CPU de gama media (el límite a 8 hilos es un sustituto).

### Tiempo por fase (M1, M2, M8, M9)
Semilla «valle-1», mediana de 5 tras una generación de calentamiento; s.

| Fase | 4 km, 24 hilos (mediana / máx.) | 4 km, 8 hilos | 8 km, 24 hilos (1 pasada) |
|---|---|---|---|
| Esqueleto (eje, piezas, ramblas con su lecho, candidatos por trozo) | 0,039 / 0,058 | 0,036 / 0,064 | 0,256 |
| Relieve (perfil, ruido, tallado; por trozo) | 0,160 / 0,175 | 0,250 / 0,262 | 0,409 |
| Remate (drenaje ×2, afloramientos, registro, roca) | 0,926 / 0,961 | 0,929 / 0,934 | 4,369 |
| Estratos y vegetación | 0,057 / 0,259 | 0,058 / 0,095 | 0,190 |
| Asentamiento no explícito (S-ne) | 0,027 / 0,040 | 0,031 / 0,036 | 0,071 |
| Vista en CPU (regiones de 256 px y transformadas de plantas) | 0,002 / 0,003 | 0,003 / 0,003 | 0,010 |
| **Total medido** | **1,21 / 1,49** | **1,30 / 1,38** | **5,31** |
| Primera generación del proceso (con JIT) | 2,20 | 2,31 | 6,31 |
| Días de G del asentamiento | NO MEDIDO — necesita GPU con ventana; estimación de ADR-0001: ~1,4 s por día en estiaje (**E**) | | |
| Importar en Terrain3D y subir a la GPU | NO MEDIDO — sin ventana ni Terrain3D instalado; estimación de spike-terreno-agua-caminos: 1,0–1,5 s a 8 km (36 regiones de 1024 px) | | |
| Cancelación: intervalo máximo entre comprobaciones (M8) | 71 ms | 66 ms | 260 ms |
| Memoria: pico del proceso (M9) | 378 MB | 378 MB | 1254 MB |

Presupuesto de 60 s a 4 km: 2,3 s (primera generación) + 1,5 s (Terrain3D, cota alta) ≈ 4 s; quedan **~56 s para los días de G**, unos **40 días** a 1,4 s por día (estimado, no medido). Las 100 semillas de M5 tardaron 1,15 s de mediana y 2,23 s de máximo (sin vista).

### Determinismo (M3) y regeneración de un trozo (M4)
| Medida | Resultado |
|---|---|
| Hash de todo lo expuesto, «valle-1», 4 km: 2 ejecuciones; orden de trozos por filas, inverso, barajado (dos sales); 1, 8 y 24 hilos | **Idéntico en las 7** (`af5d9a5dbbbf014d`; también cada parte: altura, capa, fondo, techo, forma, nivel, marcas, agua estática, afloramientos, plantas, inicio, registro) |
| Otro proceso con `DOTNET_EnableHWIntrinsic=0` | Idéntico (`af5d9a5dbbbf014d`) |
| CA-15a / CA-15b | «  valle-1 » = «valle-1»; «Valle-1» y «valle 1» distintos |
| CA-02: 100 semillas | 100 hashes distintos (en las tres variantes) |
| R2: 67 trozos (64 por clave más el del inicio, el de la charca y uno de afloramiento) regenerados solo con el esqueleto y el registro | **67 idénticos** en altura, forma, nivel, marcas, capa, fondo y techo; 0,33 ms de mediana por trozo (3,3 ms máx.) |
| Tamaño del registro de correcciones (celda, delta, tipo: 9 B) | 4 km: 0,88–1,45 M celdas (mediana 1,18 M, ~11 MB); 8 km: 10,0 M celdas (~90 MB) |

### Garantías sobre las 100 semillas (M5, M7) y CA-05g (M6)
A-g = radio mínimo del eje 1200 m y caída de las terrazas literal (0,3°); A-g·1,09 = la misma con la caída multiplicada por 1,09 (variante segura para la rejilla); A-p = radio 400 m. Celdas: semillas que pasan de 100.

| Criterio | A-g | A-g·1,09 | A-p |
|---|---|---|---|
| CA-03a–d, CA-04a, CA-04c, CA-05b, CA-05e, CA-07a–c, CA-08a–b, CA-09b, CA-10a, CA-11 (leña 42,8 ≥ 42,6 m³; 974 nopales), CA-12h (número de ramblas), CA-19a–b, V14 (lecho descendente) | 100 en todos | 100 en todos | 100 en todos |
| CA-05a (secuencia de formas) | 100 | 100 | 99 |
| CA-05c literal (altura del borde del escarpe, ε = 0,1 mm) | 0 (desvío mediano 15,9 mm, máx. 20,7) | 0 | 0 (máx. 1279 mm) |
| CA-05c en la posición de la celda | 100 (0 mm) | 100 | 100 |
| CA-05d (terrazas) | 0: sin escalones, pero el 40,5 % (mediana; máx. 54 %) de las celdas no tiene vecino más bajo con ≥ 0,3° | 43: queda un 0,001 % (máx. 0,071 %) | 0: además 1237 celdas de escalón (mediana) en el eje medial |
| CA-05f (caída neta de 250 × tan 0,3° = 1,309 m) | 95 con tolerancia de rejilla de 14,8 mm (desvío máx. 11,9 mm de mediana, 18,6 el peor) | 0 (desvío 118 mm) | 0 (desvío 984 mm de mediana) |
| CA-09a (rellano) | 0: ~29 % de sus celdas sin vecino de ≥ 0,3°; además 1 celda del disco con fundido fuera de la terraza 1 en ~40 semillas | 55 | 0 |
| CA-12e (sin depresiones fuera de las previstas) | 87 (las otras 13: 1–2 celdas) | 94 | 87 |
| CA-12f (pendiente de la tierra ≤ 20°) | 97 (3 semillas con 14–20 celdas) | 97 | 93 |
| Remate sin tocar piezas: celdas de pieza que quedan en una depresión | 87 (13 semillas con 1 celda) | 94 | 87 |
| Sinuosidad del cauce (mín. / mediana / máx.) | 1,005 / 1,007 / 1,020 | igual | 1,039 / 1,060 / 1,310 |
| CA-05g (3 semillas, dos ruidos de amplitud ×8) | Antes del remate: 0 celdas de terraza o escarpe distintas de ~1,05 M; después: 6327–7787 distintas, **todas en el registro** | — | — |

Otros datos de las mismas ejecuciones («valle-1»):
- **Remate:** sube 1,27–1,31 M celdas (un 32 %): mesetas (970 000, media 3,9 m, máx. 15 m: cubetas del ruido), llanura (245 000, 0,38 m), laderas (53 000, 0,47 m); piezas tocadas: 0. ε = 105 unidades (10,5 mm) en 2 m y 149 en diagonal.
- **Vegetación:** 214 chopos (85,6 m³ de madera, 42,8 m³ de leña) en 38,9 ha; 974 nopales en un radio de **71,5 m**, el **71 %** dentro del rellano; 50 de ribera; ~1700 xerófilas.
- **Asentamiento S-ne:** con el caudal de primavera × k (1,83 m³/s) la profundidad normal es **0,58 m**, mayor que `profundidad_cauce_m` (0,5): una lámina de 8 cm cubre todo el lecho seco de 120 m. CA-19a y CA-19b pasan.
- **M10:** 0 llamadas a `Math.Sin/Cos/Tan/Atan/Exp/Log/Pow/Cbrt` en el generador; las 4 coincidencias son de `DetMath` propio (geometría del eje y de los arcos, Manning y giro visual de las plantas), nunca en una comparación. Las pendientes se comparan con tangentes precalculadas.

NO MEDIDO: días de G y Terrain3D (arriba); CA-12d (orillas llanas), CA-12g (rutas a pie), CA-12h salvo el número de ramblas (el tramo de cruce no se construyó), CA-06, CA-07d–e, CA-11a–d con la lista real de especies, CA-13, CA-16 a CA-18, CA-20 a CA-23, CA-25 a CA-28; 8 km con garantías; igualdad entre equipos.

### Hallazgos que contradicen o dejan en el aire a documentos aprobados
1. **CA-05d y CA-09a contra CA-05f y V20 (rejilla).** Con la caída neta exacta de `pendiente_drenaje_min_grados` (CA-05f), el mínimo punto a punto con el mismo valor (CA-05d, CA-09a) no se puede cumplir en una rejilla: con 8 vecinos, si el escarpe no va a 0° o 45°, el mejor vecino da tan(0,3°) × cos(hasta 22,5°) = 0,277°. Medido: el 40,5 % de las celdas de terraza falla. Si la caída se sube un 9 % (0,327°), CA-05d pasa casi entero (0,001 %) y CA-05f se desvía 118 mm. Una de las dos tiene que llevar tolerancia de rejilla, o el mínimo punto a punto tiene que ser menor que la caída neta. Pide decisión del usuario y `/propagate-design-change` (pruebas aprobadas).
2. **CA-05c con ε.** El borde superior del escarpe en celdas está hasta una celda dentro de la terraza, así que su altura supera la del borde exacto en hasta 2 m × tan 0,3° = 10,5 mm (más el redondeo): con ε = 0,1 mm falla siempre. Medido en la posición de la celda, el desvío es 0. ADR-0009 debe fijar que CA-05c compara con el perfil en la posición de la celda (o una tolerancia de una celda por la caída).
3. **Escalones entre meandros (pregunta abierta de la especificación): CONFIRMADOS con meandros marcados.** Con la referencia «cauce más cercano», la abscisa salta en el eje medial del lado interior de cada curva; con radio 400 m caen dentro de las terrazas (1237 celdas de escalón de mediana, CA-05f desviado ~1 m). Con radio ≥ semiancho del valle (1200 m) no hay escalones, pero el cauce sale **casi recto** en 4 km (sinuosidad 1,005–1,020). La forma del río y las garantías de las terrazas compiten: es decisión del usuario (ADR propuesto, D2).
4. **Drenaje con ε finito.** El priority-flood+ε de Barnes (cola FIFO de pozos) supone un ε infinitesimal; con 0,3° en 2 m (10,5 mm por celda) sube en cascada todo lo que tiene menos pendiente que ε (el lecho, 0,03°, y las terrazas, justo 0,3°). La variante que funciona procesa las celdas por cota final: un solo barrido, sin depresiones fuera de las previstas y sin tocar laderas con desagüe propio. Coste: ~0,45 s por barrido a 4 km y ~2,2 s a 8 km, en un hilo.
5. **El remate toca un tercio del mapa.** El ruido de las mesetas (±15 m, 512 m) deja cubetas que el drenaje rellena (media 3,9 m, máx. 15 m) y la llanura (±0,25 m) queda casi entera en rampas de 0,3°. Es correcto según la regla 5, pero el registro de correcciones pesa ~11 MB a 4 km y ~90 MB a 8 km, y las mesetas rellenas pueden leerse como planos inclinados artificiales (sin captura: no se ha visto). Opciones: aceptarlo, dar forma al ruido (crestas o erosión) para que drene solo, o exceptuar las mesetas del drenaje (cambia la regla 5).
6. **La nopalera tapa el rellano.** Ordenada por distancia al inicio (regla 8), con 3 m entre nopales, los 974 ocupan un radio de 71 m y el 71 % cae dentro del rellano de 60 m, donde va el campamento. Propuesta para la especificación: excluir el rellano, ordenar por clave dentro del radio o espaciar más.
7. **El caudal de primavera desborda el cauce.** 0,3 m³/s × k = 1,83 m³/s da 0,58 m de calado normal en un cauce de 3 × 0,5 m con la pendiente impuesta (n = 0,035): el agua asentada es una lámina de 8 cm en todo el lecho seco. Es de hidrología (caudal, k o sección), no de la técnica. CA-19a–b pasan igual.
8. **Normalización de la semilla.** La regla 1 pide NFC «en la generación»; ADR-0005 prohíbe normalizar dentro de `Simulation` (depende de la plataforma). Encaja si la normaliza `Game` antes de llamar; TR-mapa-003 dice «con normalización Unicode» y conviene precisarlo.
9. **El fundido no tiene trabajo con máscaras.** Como el ruido vale 0 en piezas, terrazas y escarpes y entra con una rampa de 15 m, un fundido explícito no corrige ninguna celda: la rampa de la máscara hace de fundido. ADR-0009 puede definirlo así (CA-26 sigue pidiendo captura).
10. **Defectos residuales del prototipo, no de la técnica** (lista cerrada, no perseguidos): 13 semillas con una celda de pieza en depresión (y CA-12e con 1–2 celdas), 3 con 14–20 celdas de tierra sobre 20°, ~40 con una celda del disco del rellano fuera de la terraza 1 (el inicio se ajusta al centro de una celda) y 5 con CA-05f a 15–19 mm. Son ajustes de bordes que no cambian tiempos ni orden.

## Hipótesis del análisis propio
| Hipótesis | Estado | Dato |
|---|---|---|
| (Paquete R-01) Un mapa global grueso y detalle por trozo hacen el resultado independiente del orden de los trozos | CONFIRMADA con matiz | El relieve por trozo es puro y el hash no cambia con orden ni hilos; pero el drenaje es global, así que un trozo solo se regenera aislado con el registro (R2, 67/67 idénticos) |
| (Paquete R-01) Hace falta ruido propio en C# puro | CONFIRMADA | Ruido de gradiente con H por nodo; mismo hash sin intrínsecos; 0 trascendentes |
| (Paquete R-01) Guardar semilla y modificaciones | CONFIRMADA en lo que toca a este spike | R1: regenerar 4 km cuesta 1,2–2,3 s; R2: 0,33 ms por trozo con el registro |
| (Especificación) La referencia «cauce más cercano» puede dar escalones entre meandros | CONFIRMADA con radio 400 m; REFUTADA con radio ≥ 1200 m a cambio de un cauce casi recto | M7 |
| (spike-terreno-agua-caminos) Sus tiempos de generación eran una cota inferior | CONFIRMADA | 0,04–0,31 s allí; 1,2 s aquí con la técnica completa (4 km, celda de 2 m) |
| (ADR-0001 D12) Caben el no explícito y unos días de G en 60 s | NO PROBADA (G no medido); el resto deja ~56 s | M1 |
| (ADR-0008 D9) La referencia de F3 se puede recalcular por trozo bajo demanda | CONFIRMADA solo con el registro en memoria (~11 MB a 4 km, ~90 MB a 8 km) | M4 |

## Conclusión
Resultado: **PARCIAL**.
- **Tiempo: concluyente para la CPU.** Toda la generación de 4 km en C# puro cuesta 1,2 s (2,3 s la primera vez) con 24 hilos y casi lo mismo con 8, porque el remate (un solo hilo) es el 75 % del tiempo. Con Terrain3D estimado, quedan ~56 s de los 60 para los días de G, que este spike no mide.
- **Determinismo: concluyente en una máquina.** Mismo hash con cualquier orden de trozos, con 1, 8 o 24 hilos y sin intrínsecos; la igualdad entre equipos sigue sin probar.
- **Forma del valle: la técnica la da**, con todas las garantías de la lista cerrada salvo las que chocan con la rejilla (hallazgos 1 y 2) y con la forma del río (hallazgo 3), que no son de la técnica sino de cómo están escritos los criterios o de una elección de diseño. Lo que separa las opciones de ADR-0009 (radio y referencia de las terrazas, tolerancias de los CA) lo decide el usuario.

**Recomendación (la decisión es del usuario):**
1. Técnica A (esqueleto analítico con proyección exacta por trozo, relieve por trozo puro, remate global con drenaje por cota final). Riesgo: el remate va en serie y crece con el área (4,4 s a 8 km).
2. Para las terrazas, por orden de los datos: (a) mantener «cauce más cercano» con radio mínimo ≥ semiancho del valle: cumple todo hoy, con ríos casi rectos; (b) separar el eje del valle (suave, referencia de las terrazas) del cauce (meandros dentro del lecho seco): previsiblemente cumple y da meandros, pero cambia la regla 3 y no está medido; (c) meandros marcados con la referencia actual: incumple CA-05c, d y f.
3. Fijar en el ADR la tolerancia de rejilla de CA-05c, d, f y CA-09a, y llevar el hallazgo 1 a `/propagate-design-change`.
4. Regeneración: R1 (regenerar todo, 1–2 s a 4 km) al cargar, y R2 (registro en memoria) si ADR-0008 necesita la referencia de F3 por trozo a 8 km.

## ADR propuesto
- **Título:** ADR-0009 «Generación determinista del mapa: técnica del esqueleto, orden y remate». **Ubicación:** `docs/40-decisiones/`. **TR:** TR-mapa-002, 003, 004, 008, 009 (y 007, 010 de la fila de vision-general, que este spike no tocó).
- **Decisiones y alternativas que llevar:**
  - D1 técnica: A (medida) frente a B (mapgen4) y C (erosión), descartadas por «nunca falla» sin reintento.
  - D2 referencia y forma: (a), (b) o (c) de la recomendación 2; parámetro técnico `radio_curva_min` y definición de «en una curva» (aquí: radio ≤ 3000 m en el punto más cercano al centro, que es el vértice del eje).
  - D3 drenaje: priority-flood con ε finito por cota final (medido) frente a una versión paralela por bloques (no medida; solo si 8 km lo pide).
  - D4 orden: fases por trozo puras más fases globales en orden fijo; afloramientos y plantas por rango de clave; xerófilas con `Chance` por celda.
  - D5 regeneración: R1, R2 o R3, junto con ADR-0008 D9 y ADR-0012.
  - D6 tolerancias de rejilla de los CA y vecindad de 8 para F1.
  - D7 asentamiento: S-ne más N días de G, con N en datos y comprobado contra los 60 s al implementarlo (ADR-0001 D12).
  - D8 cancelación y progreso: comprobación por trozo y cada 65 536 celdas del drenaje (71 ms a 4 km; 260 ms a 8 km).
  - D9 parámetros técnicos de forma, en datos o en código: transición de la curva del inicio (900 m), escarpe objetivo (14°), ruido por banda, apertura de los meandros (200°) y de la charca (150°), posición de la charca (100 m del vértice, centro a 6 m del eje).

## Preguntas nuevas
- [PREGUNTA] Referencia de las terrazas y forma del río (hallazgo 3): ¿ríos casi rectos con la referencia actual o eje del valle separado del cauce (cambio de la regla 3)?
- [PREGUNTA] Tolerancias de rejilla en CA-05c, CA-05d, CA-05f y CA-09a (hallazgos 1 y 2): ¿cuál cede?
- [PREGUNTA] Mesetas rellenas por el drenaje (hallazgo 5): ¿se acepta, se cambia el ruido o se exceptúan?
- [PREGUNTA] Nopalera sobre el rellano (hallazgo 6).
- [PREGUNTA] Caudal de primavera que desborda el cauce de 3 m (hallazgo 7), para hidrología.
- [PREGUNTA] Cuántos días de G caben y cuánto cuesta Terrain3D: medir con ventana (SP-8 o al implementar).

## Revisión
No se lanzó ningún agente (sesión sin subagentes por defecto). Autorrevisión:
- **¿La medición es justa?** El generador es de spike: tiempos de un código sin perfilar, en una sola máquina; el remate en un hilo domina, y una CPU más lenta por núcleo lo notará más que el límite de 8 hilos. La vegetación usa especies sintéticas. Los ajustes técnicos se hicieron antes de la tanda, no para aprobar criterios; los criterios no se movieron. A-g y A-p usan las mismas 100 semillas.
- **¿La conclusión se sigue de los datos?** Sí para el tiempo de CPU, el orden y la regeneración de trozo. Para «da el valle de la especificación», solo en la lista cerrada y con los hallazgos 1–3 abiertos. El total de 60 s depende de dos estimaciones (G y Terrain3D).

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — equipo de referencia: este portátil; 8 hilos como sustituto de gama media]
- [PREGUNTA: aplicada la recomendada — Manning n = 0,035 en el asentamiento no explícito]
- [PREGUNTA: aplicada la recomendada — cancelación ≤ 500 ms]
- [PREGUNTA: aplicada la recomendada — vecindad de 8 para F1]
- [PREGUNTA: aplicada la recomendada — tiempo máximo: esta sesión]
- [PREGUNTA: aplicada la recomendada — `separacion_nodos_min_m` = 10 m para la orilla llana; `espesor_capa_m` = 0,3 m]
- [PREGUNTA: aplicada la recomendada — «en una curva» = radio ≤ 3000 m (definición de este spike para CA-05e)]
- Las seis de «Preguntas nuevas».
