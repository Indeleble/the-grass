---
titulo: Spike — generación del mapa con la técnica del esqueleto (SP-1, R-01 resto)
sistema: mundo/generacion-del-mapa
estado: borrador
fecha: 2026-12-01
relacionados: [docs/20-arquitectura/vision-general.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md, docs/30-investigacion/spike-terreno-agua-caminos.md, docs/30-investigacion/sintesis-agua.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md]
origen: SP-1 de vision-general.md (R-01 del paquete, lo que no midió spike-terreno-agua-caminos)
resultado: pendiente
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

Cambios posteriores a los criterios: ninguno.

## Plan
- **Se construye** (consola .NET 8 sin Godot, base v1.1 `banco`): semilla y H (xxHash64 + SplitMix64), funciones propias (tangente por serie), eje del cauce, EDT con rasgo, perfil por bandas, piezas (curva del inicio, rellano, charca y conexión, afloramiento de inicio), ramblas, meandros abandonados, afloramientos, ruido enmascarado, recorte, remate (fundido, drenaje, roca) con registro, base de la columna, forma del valle, mapa estático, vegetación (arranque con leña, nopalera, ribera, dispersas), asentamiento S-ne, preparación de la vista en CPU, hash, función de garantías y medidas M1–M10.
- **Se corta:** tramo de cruce de las ramblas con orillas llanas (CA-12h, parcial), mods, guardado, interfaz, Godot y Terrain3D, días de G, vegetación con la lista real de especies (se usan tres especies sintéticas: chopo 0,4 m³ de madera y 0,2 de leña; nopal; xerófila), suelo.
- **Orden:** 1) esqueleto y perfil con CA-05 (lo que puede descartar la técnica); 2) remate y garantías; 3) tiempos; 4) determinismo y regeneración de trozo; 5) vista y 8 km.
- **Tiempo máximo:** `[PREGUNTA: aplicada la recomendada — esta sesión (un día de trabajo); si se agota, se cierra PARCIAL con lo medido]`.
- Código: `prototypes/spike-generacion/` (base v1.1, `BASE-VERSION.txt`) · Salidas: `prototypes/spike-generacion/resultados/`.

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|

## Resultados
(pendiente)

## Hipótesis del análisis propio
(pendiente)

## Conclusión
(pendiente)

## ADR propuesto
(pendiente)

## Preguntas nuevas
(pendiente)

## Revisión
(pendiente)

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — equipo de referencia: este portátil; 8 hilos como sustituto de gama media]
- [PREGUNTA: aplicada la recomendada — Manning n = 0,035 en el asentamiento no explícito]
- [PREGUNTA: aplicada la recomendada — cancelación ≤ 500 ms]
- [PREGUNTA: aplicada la recomendada — vecindad de 8 para F1]
- [PREGUNTA: aplicada la recomendada — tiempo máximo: esta sesión]
