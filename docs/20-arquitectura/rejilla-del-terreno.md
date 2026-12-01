---
titulo: Arquitectura — rejilla del terreno y generación
sistema: arquitectura
estado: borrador
fecha: 2026-11-30
relacionados:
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
---

# Rejilla del terreno y generación

> **Actualizado 2026-12-01:** las preguntas 1, 2, 3 y 5 se decidieron en ADR-0008 (borrador con decisiones del usuario confirmadas); donde este documento y el ADR difieran, manda el ADR.

Requisitos: TR-mapa-001 a 011, TR-terra-002, 005, 006, 008 a 011, TR-min-006, TR-veg-002, TR-suelo-001, TR-zonas-001 y 004, TR-cult-001, TR-cam-009. Deciden ADR-0008 (rejilla, Opus) y ADR-0009 (generación, Opus, tras SP-1).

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
| Referencia fija de F3 (superficie inicial) | rejilla | No se guarda: se regenera desde la semilla (TR-terra-009, opción recomendada) | 0 en el guardado |
| Columna de estratos (sustrato, espesor, capa fértil) | rejilla | La de la generación como función de la semilla más una lista dispersa de columnas editadas | pequeño |
| Cota efectiva para el agua (con edificios y entidades) | rejilla (la calcula al aplicar comandos) | Densa, la sube a `ElevationEdits` | en el solver |
| Agua, caudales por cara, canales de cara | agua (ADR-0001) | En el solver; canales denso o disperso (TR-agua-015) | ~16 MB lámina + caudales |
| Suelo (`mo_pct`, `ph` por estrato con suelo) | suelo | Densa por columna con capa fértil, o por estrato (TR-suelo-001) | 8–16 MB |
| Humedad del suelo, acuífero | agua | ADR-0013 (GPU o CPU) | — |
| Zona urbana, zona de explotación (dos capas) | zonas | Densas, `uint16` de ID de zona (TR-zonas-004) | 2 × 8 MB |
| Ocupación (obras hidráulicas, edificios, acopios) | rejilla | Densa, bits o `uint16` | 4–8 MB |
| Uso y barro de caminos | caminos | Dispersa con decaimiento perezoso (TR-cam-009) | pequeño |
| Cultivos anuales | cultivos | Dispersa: solo celdas con cultivo (TR-cult-001) | pequeño |
| Copas de vegetación | vegetación | Raster derivado de las plantas (TR-veg-002), recalculado por trozo sucio | 4 MB |
| Microclima | clima | Rejilla gruesa (TR-clima-003) | pequeño |
| Celdas de paseo (32 m) | ocio | Rejilla gruesa, ~15.600 celdas a 4 km | pequeño |

A 8 km todo lo denso se multiplica por 4: el presupuesto de memoria lo fija ADR-0008 con estas cifras y las de SP-9.

## Altura (TR-terra-005, TR-mapa-001)
- Requisitos: la roca no tiene fondo (se puede excavar sin límite práctico); el paso mínimo representable bastante menor que `pendiente_cauce_min` × 2 m; terraformación con balance de tierra exacto (TR-terra-003); el solver de agua recibe la cota efectiva por celda.
- Opciones: (a) `int32` en milímetros (±2.147 km, paso 1 mm; exacto, fácil de convertir a volumen entero: 1 mm × 4 m² = 4 L); (b) `int32` en décimas de milímetro (±214 km); (c) `float`/`double` (descartable: el volumen no sería exacto). Recomendada: **(a) o (b)** según la pendiente mínima del cauce; el volumen de tierra sale entero de la altura por el área.

## Trozos y vista
- Trozo de simulación del agua: 16 × 16 celdas (ADR-0001). Trozo de la vista del terreno: el que fije ADR-0017 con Terrain3D (sus regiones) o el sistema propio.
- Cada edición marca trozos sucios con versión; la vista los actualiza con un tope por fotograma (TR-terra-001; Terrain3D: 64 ediciones en 6,8 ms sin colisión, colisión 22 ms por llamada, spike del terreno).
- Picking contra la rejilla de alturas, no contra la física (TR-camara-001).

## Entidades sobre la rejilla (TR-terra-002, 008)
Muros, paredes de roca, escalones abiertos y acopios son entidades con celdas o caras asociadas; cambian la cota efectiva (agua) y la transitabilidad (caminos). El escalón vertical de tierra: entidad de cara vertical o rampa de una celda (TR-terra-008, `[PREGUNTA]`); el agua lo ve como diferencia de cota entre celdas vecinas en ambos casos.

## Invalidación (TR-terra-006)
Al aplicar un tramo: trozos sucios de la vista, cota efectiva al agua (`ElevationEdits`), plantas afectadas (comando a vegetación), colisión, conectividad de caminos (incremental por sectores, TR-cam-007) y rutas que pasan por ahí (replanificar o en la siguiente planificación según caminos).

## Generación (ADR-0009, SP-1)
- Ruido en C# puro (sin Godot), con ganchos de prueba para sustituirlo (CA-05g).
- Hash estable de la semilla de texto con normalización Unicode. Riesgo **sin verificar**: `string.Normalize` de .NET usa ICU o NLS según la plataforma; el ADR debe fijar una normalización que dé lo mismo en todas (modo invariante o tabla propia) con vectores de prueba.
- Subsemillas por fase con el azar por clave (`determinismo.md` §4); el resultado no depende del orden en que se generen las partes.
- En segundo plano con progreso y cancelación (TR-mapa-004); entrega inmutable al hilo principal.
- Objetivo de 60 s a 4 km por fases (generación, remate, asentamiento, vista); asentamiento: el no explícito (0,61 s medido) y unos días de G si caben (ADR-0001 D12).
- El agua asentada no entra en el hash del valle (TR-mapa-010).
- Por encima de ~8 km, Godot con doble precisión (motor y ensamblados recompilados; documentación 4.7 verificada).

## Preguntas abiertas
1. Unidad de la altura: decidida en ADR-0008 D2 (`int32`, 0,1 mm; usuario, 2026-12-01).
2. Suelo por columna o por estrato (TR-suelo-001): decidido en ADR-0008 D3 (superficie densa más estratos enterrados en la pila dispersa).
3. Escalón vertical (TR-terra-008): decidido en ADR-0008 D6 (entidad de cara vertical).
4. [PREGUNTA] Normalización Unicode estable entre plataformas para la semilla.
5. Presupuesto de memoria: decidido en ADR-0008 D9 (≤ 128 MB a 4 km, ≤ 512 MB a 8 km).
