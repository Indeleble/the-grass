---
titulo: Arquitectura — rejilla del terreno y generación
sistema: arquitectura
estado: borrador
fecha: 2026-12-03
relacionados:
  - docs/40-decisiones/adr-0023-microclima.md
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/agua-nucleo.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/mundo/suelo/especificacion.md
  - docs/10-sistemas/produccion/zonas/especificacion.md
  - docs/10-sistemas/produccion/mineria/especificacion.md
  - docs/30-investigacion/spike-terreno-agua-caminos.md
  - docs/30-investigacion/spike-generacion.md
  - docs/30-investigacion/spike-generacion-b.md
  - docs/40-decisiones/adr-0008-rejilla-del-terreno.md
  - docs/40-decisiones/adr-0009-generacion-del-mapa.md
  - docs/40-decisiones/adr-0012-guardado-y-carga.md
  - docs/40-decisiones/adr-0013-humedad-y-acuifero.md
  - docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md
---

# Rejilla del terreno y generación

> **Actualizado 2026-12-01:** las preguntas 1, 2, 3 y 5 se decidieron en ADR-0008; donde este documento y el ADR difieran, manda el ADR.
>
> **Actualizado 2026-12-02 con ADR-0009, 0012, 0013 y SP-1b/7b/9:** sección «Generación» rehecha con SP-1, SP-1b y ADR-0009 (se quita el riesgo de `string.Normalize`); filas de humedad y guardado de la tabla de capas al día. ADR-0008, 0009, 0012 y 0013, aprobados.

> **Actualizado 2026-12-03 con ADR-0023 (aprobado):** fila del microclima de la tabla de capas (celda de 8 m).
>
> **Actualizado 2026-12-03 con ADR-0020 (aprobado):** fila del agua de la tabla de capas (formato de los canales).

Requisitos: TR-mapa-001 a 011, TR-terra-002, 005, 006, 008 a 011, TR-min-006, TR-veg-002, TR-suelo-001, TR-zonas-001 y 004, TR-cult-001, TR-cam-009. Deciden ADR-0008 (rejilla), ADR-0009 (generación, tras SP-1 y SP-1b), ADR-0012 (guardado) y ADR-0013 (humedad).

## Lo que ya está decidido
- **Una sola rejilla de 2 m** para terreno y agua, `A_celda` = 4 m² (ADR-0001 D1). El agua de una celda es un entero de 0,1 L; los canales de 0,5–1 m son canales en las caras (D4, D7). Trozos de agua de 16 × 16 celdas para la activación.
- Mapa del MVP de 4 km (mapa de sistemas); de 4 a 8 km en la versión completa, perdiendo tiempo real a 8 km (D9).
- Ríos y cauces son orografía; los edificios son obstáculos de cota elevada (D3; memoria «sin protecciones naturales»).

## Tamaños
| Lado | Celdas | 1 byte por celda | `int32` por celda |
|---|---|---|---|
| 4 km | 2.000 × 2.000 = 4 M | 4 MB | 16 MB |
| 8 km | 4.000 × 4.000 = 16 M | 16 MB | 64 MB |

## Capas por celda (propuesta para ADR-0008; TR-mapa-011)
| Capa | Dueño | Forma propuesta | 4 km (aprox.) |
|---|---|---|---|
| Altura de la superficie | rejilla | Densa, entero (opciones abajo) | 16 MB |
| Referencia fija de F3 (superficie inicial) | rejilla | No se guarda: se regenera desde la semilla (TR-terra-009; ADR-0008 D10, ADR-0012 D5; salvo en la instantánea opcional de D6) | 0 en el guardado |
| Columna de estratos (sustrato, espesor, capa fértil) | rejilla | La de la generación como función de la semilla más una lista dispersa de columnas editadas | pequeño |
| Cota efectiva para el agua (con edificios y entidades) | rejilla (la calcula al aplicar comandos) | Densa, la sube a `ElevationEdits` | en el solver |
| Agua, caudales por cara, canales de cara | agua (ADR-0001) | En el solver; canales: estado canónico en tabla dispersa por cara en la CPU y, en la GPU, TF (marca por trozo y registro de 16 B por celda con canal, más 8 B de caudal de canal; TR-agua-015, ADR-0020 D1 y D3) | ~16 MB lámina + caudales; canales 0,7 / 1,3 / 6,7 MB con 0 / 200 / 2.000 acequias |
| Suelo (`mo_pct`, `ph` por estrato con suelo) | suelo | Densa por columna con capa fértil, o por estrato (TR-suelo-001) | 8–16 MB |
| Humedad del suelo, acuífero | agua | W y resto por celda en el solver (GPU o gemela); en la CPU, foto de H `uint16` y capa dispersa de aportes; acuífero (V por tramo) en la CPU (ADR-0013; nota de ADR-0008) | 8 MB en la CPU (foto de H) |
| Zona urbana, zona de explotación (dos capas) | zonas | Densas, `uint16` de ID de zona (TR-zonas-004) | 2 × 8 MB |
| Ocupación (obras hidráulicas, edificios, acopios) | rejilla | Densa, bits o `uint16` | 4–8 MB |
| Uso y barro de caminos | caminos | Dispersa con decaimiento perezoso (TR-cam-009) | pequeño |
| Cultivos anuales | cultivos | Dispersa: solo celdas con cultivo (TR-cult-001) | pequeño |
| Copas de vegetación | vegetación | Raster derivado de las plantas (TR-veg-002), recalculado por trozo sucio | 4 MB |
| Microclima | clima | Rejilla de **8 m** (`lado_microclima_celdas` = 4; 512 × 512): foto diaria de cuatro `double` por celda, en el hash y el guardado; entradas y capa de relieve derivadas (ADR-0023 D1 a D6). El usuario quiere valorar más adelante 4 m o 2 m | Foto 8,4 MB (33,6 MB a 8 km), con tres búferes; entradas y relieve ~8 MB (estimado) |
| Celdas de paseo (32 m) | ocio | Rejilla gruesa, ~15.600 celdas a 4 km | pequeño |

A 8 km todo lo denso se multiplica por 4. Presupuesto de ADR-0008 D9: ≤ 128 MB a 4 km y ≤ 512 MB a 8 km; el total denso en la CPU, con la foto de H, es de ~104 / ~416 MB. El tope es **solo de la rejilla del terreno**; el microclima tiene presupuesto propio de **40 MB** con celda de 8 m, que se mide en su primera historia y se revisa si se valora la celda de 4 o 2 m (decisión del usuario, 2026-12-03; nota de ADR-0008).

**Guardado del terreno (ADR-0012 D5 y D6):** semilla normalizada, versión del generador, hash del valle y los **trozos editados enteros** (T-B) con filtro F en la altura, más las capas dispersas; instantánea completa opcional solo ante un cambio del generador. SP-9: el terreno pesa 0–7 % del archivo (0,5 MB comprimidos a 4 km con 5 % editado).

## Altura (TR-terra-005, TR-mapa-001)
**Decidido (ADR-0008 D2): `int32` en 0,1 mm.** El análisis original queda debajo.
- Requisitos: la roca no tiene fondo (se puede excavar sin límite práctico); el paso mínimo representable bastante menor que `pendiente_cauce_min` × 2 m; terraformación con balance de tierra exacto (TR-terra-003); el solver de agua recibe la cota efectiva por celda.
- Opciones: (a) `int32` en milímetros (±2.147 km, paso 1 mm; exacto, fácil de convertir a volumen entero: 1 mm × 4 m² = 4 L); (b) `int32` en décimas de milímetro (±214 km); (c) `float`/`double` (descartable: el volumen no sería exacto). Recomendada: **(a) o (b)** según la pendiente mínima del cauce; el volumen de tierra sale entero de la altura por el área.

## Trozos y vista
- Trozo de simulación del agua: 16 × 16 celdas (ADR-0001). Trozo de la vista del terreno: el que fije ADR-0017 con Terrain3D (sus regiones) o el sistema propio.
- Cada edición marca trozos sucios con versión; la vista los actualiza con un tope por fotograma (TR-terra-001; Terrain3D: 64 ediciones en 6,8 ms sin colisión, colisión 22 ms por llamada, spike del terreno).
- Picking contra la rejilla de alturas, no contra la física (TR-camara-001).

## Entidades sobre la rejilla (TR-terra-002, 008)
Muros, paredes de roca, escalones abiertos y acopios son entidades con celdas o caras asociadas; cambian la cota efectiva (agua) y la transitabilidad (caminos). El escalón vertical de tierra es una entidad de cara vertical (TR-terra-008, ADR-0008 D6); el agua lo ve como diferencia de cota entre celdas vecinas en ambos casos.

## Invalidación (TR-terra-006)
Al aplicar un tramo: trozos sucios de la vista, cota efectiva al agua (`ElevationEdits`), plantas afectadas (comando a vegetación), colisión, conectividad de caminos (incremental por sectores, TR-cam-007) y rutas que pasan por ahí (replanificar o en la siguiente planificación según caminos).

## Generación (ADR-0009, SP-1 y SP-1b)
- **Técnica: esqueleto analítico** en C# puro, en fases: esqueleto global (eje del valle, cauce, piezas) → relieve por trozo (puro y paralelo, proyección exacta sobre la polilínea del eje) → remate global en un hilo y en enteros (drenaje por relleno con cola por cota final, afloramientos, registro de correcciones, marcado de roca) → estratos y vegetación → entrega inmutable. Mismo resultado con cualquier orden de trozos y número de hilos.
- **Eje del valle y cauce separados:** el eje (curva suave, radio ≥ semiancho del valle) es la referencia de bandas y terrazas; el cauce es otra curva con meandros dentro del lecho seco (sinuosidad medida 1,24–1,28, SP-1b). La pendiente del valle sale del paso más oblicuo del cauce (caída de 4,6–4,9 m en 4 km).
- **Tolerancias de rejilla:** T4 (CA-05d y CA-09a), F-c (CA-05f) y C-c (CA-05c); F1 con 8 vecinos.
- **Semilla:** `Game` (y SimCli) recorta y normaliza a NFC con una función que vive en el ensamblado de presentación sin Godot; `Simulation` calcula la semilla de 64 bits sobre los bytes UTF-8 del texto ya normalizado, y ese texto es el que guarda la partida.
- **Azar:** un propósito por fase y uso (`mapgen.<fase>`, ADR-0005). Ninguna trascendente en una comparación (tangentes precalculadas; ADR-0004).
- **Parámetros:** los de diseño y los técnicos de forma (`tec_*`) en `data/mundo/`; cambiarlos sube la versión del generador.
- **Regeneración:** al cargar se regenera el mapa entero (R1); un trozo suelto se puede regenerar con el registro de correcciones (R2; 0,33 ms de mediana).
- **Segundo plano** con progreso y cancelación (hueco ≤ 500 ms; TR-mapa-004).
- **60 s a 4 km:** ≤ 5 s generación y remate (1,2 s medidos, 2,3 s la primera vez; 8 km sin requisito, 4,9–5,4 s), ≤ 5 s vista (Terrain3D **estimado**) y el resto asentamiento (el no explícito y los días de G que quepan, a fijar midiendo con ventana).
- **Memoria de pico al generar:** 378–404 MB a 4 km (criterio ≤ 512 MB); 1,25–1,37 GB a 8 km.
- El agua asentada no entra en el hash del valle (TR-mapa-010).
- Por encima de ~8 km, Godot con doble precisión (motor y ensamblados recompilados; documentación 4.7 verificada).
- **Pendiente:** garantías al 100 % (el prototipo dejó CA-12e, CA-12f y «pieza en depresión» en 92–97 de 100 semillas), igualdad entre equipos, y captura de la forma. El caudal de primavera que desborda el cauce, que ADR-0009 dejaba a hidrología, se aceptó el 2026-12-01 (decisión del usuario; hidrología, pregunta 17), y el coeficiente de Manning del asentamiento es `n_manning_asentamiento` = 0,035 (pregunta 18).

## Preguntas abiertas
1. Unidad de la altura: decidida en ADR-0008 D2 (`int32`, 0,1 mm; usuario, 2026-12-01).
2. Suelo por columna o por estrato (TR-suelo-001): decidido en ADR-0008 D3 (superficie densa más estratos enterrados en la pila dispersa).
3. Escalón vertical (TR-terra-008): decidido en ADR-0008 D6 (entidad de cara vertical).
4. Normalización de la semilla: decidida en ADR-0009 D7 (NFC en la capa de entrada; la partida guarda y compara el texto ya normalizado).
5. Presupuesto de memoria: decidido en ADR-0008 D9 (≤ 128 MB a 4 km, ≤ 512 MB a 8 km).
6. Cerrada (decisión del usuario, 2026-12-03): la memoria del microclima (~33 MB a 4 km, estimado en ADR-0023) no cuenta contra los ≤ 128 MB de ADR-0008 D9; tiene presupuesto propio de 40 MB con celda de 8 m. Se mide en su primera historia y se revisa si se valora la celda de 4 m o 2 m, que la multiplicaría por 4 o por 16.
