---
titulo: Spike — terreno, agua y caminos juntos (R-01, R-04, R-06)
sistema: transversal
estado: borrador
fecha: 2026-11-27
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/mundo/terraformacion/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/90-referencias/godot/version.md]
origen: R-01, R-04 y R-06 del paquete
resultado: pendiente
---

# Spike: ¿pueden el terreno, el agua y los caminos del diseño aprobado funcionar juntos?

## Pregunta
¿Pueden el terreno, el agua y los caminos del diseño aprobado funcionar juntos dentro de un presupuesto razonable de coste, memoria y determinismo, y con qué decisiones técnicas? Tres partes, en este orden, porque la primera puede descartar opciones de las demás:
- **A. Rejilla y agua** (R-01 + R-04).
- **B. Terraformación y render** (R-06).
- **C. Caminos sobre agua y terreno** (versión mínima).

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-agua-001 a 010 | Agua en todo el mapa: método, resolución, CPU/GPU, activación dispersa, publicación, vista, determinismo, guardado, presupuesto, asentamiento en 60 s | hidrología, Pendiente de arquitectura |
| TR-mapa-001 a 003 | Rejilla compartida, 4 a 8 km, generación ≤ 60 s (4 km), determinismo | generación, Pendiente de arquitectura |
| TR-render-001 | Terrain3D o sistema propio; LOD por trozos | generación, cámara |
| TR-terra-001, 005, 006 | Coste de enviar ediciones al render; rango y precisión de la altura; invalidación de plantas, colisión y rutas | terraformación |
| TR-agua-005 | Cadencia y forma de lo que lee caminos | hidrología |
| TR-determinismo-001 | Mundo determinista por semilla | CLAUDE.md |

## Decisiones que alimenta
ADR de rejilla del terreno y resolución de celda; de agua en CPU o GPU; de activación dispersa; de determinismo del agua; de render del terreno (Terrain3D o propio); de unidades de la altura.

## Restricciones
- Premisas de CLAUDE.md: `Simulation` en C# puro sin Godot, RNG con semilla inyectada, sin `DateTime` ni `Random` globales, valores fuera del código (aquí: argumentos y `config.json` del spike).
- ADRs vigentes: ninguno aprobado en este dominio (solo existe el registro TR).
- Determinismo exigido: misma semilla y mismos datos dan el mismo hash en la misma máquina (R-04 D2). No se exige igualdad entre equipos; la GPU se compara con la CPU por tolerancia.
- Hardware objetivo: [PREGUNTA] (abierto en R-04). FPS objetivo: [PREGUNTA]. Máquina de medición: Windows 11 (10.0.26300), Intel i7-13700HX (16 núcleos, 24 hilos), 31,7 GB RAM, NVIDIA RTX 4070 Laptop (4 GB reportados por WMI; la cifra real se mide en el spike) más Intel UHD, .NET SDK 8.0.428, Godot 4.7.2 mono.
- Arranque: normal (descripción y especificaciones de hidrología, generación, terraformación y caminos en `aprobado`).

## Hallazgo previo de la documentación
V14 de generación exige `ancho_cauce_m` (3 m) ≥ 2 celdas, así que la celda es ≤ 1,5 m. Eso son 7,1 M celdas a 4 km y 28 M a 8 km con celda de 1,5 m (16 M y 64 M a 1 m). La escala de la rejilla es la primera pregunta de A.

## Opciones
### A1. Rejilla única de agua 2D, a la misma resolución que el terreno
Tuberías virtuales o forma inercial local (LISFLOOD-FP), sobre todo el mapa, con activación dispersa por zonas. Origen: paquete R-04 (hallazgos y análisis propio). Es la opción más simple que podría bastar.
### A2. Red hidrológica 1D global más agua 2D local bajo demanda
Origen: análisis propio del paquete R-04 (niveles 1 a 3). Ganaría si A1 no cabe en coste o memoria a 8 km. Se descarta si la fidelidad de la red 1D frente a la rejilla es mala o si el acoplamiento desborda de forma inestable.
### A3. Agua en GPU (compute, `RenderingDevice`) con referencia en CPU
Ganaría si el coste por tick de A1 en CPU no cabe y la subida/bajada de datos es asumible. Se descarta si la lectura de vuelta (humedad, caminos, estados) cuesta más que lo que ahorra.
### B1. Terrain3D detrás de `ITerrainView`
Origen: paquete R-06. Dependencia de terceros: licencia, versión y compatibilidad con Godot 4.7.2 mono se anotan en la sección Dependencias.
### B2. Sistema propio detrás de la misma interfaz (malla por trozos con colisión)
Ganaría si Terrain3D no actualiza lo bastante rápido o no admite el canal como geometría aparte.
### B3. Canal fino como geometría aparte frente a canal tallado en la heightmap
Origen: paquete R-04 y R-06.
### C1. Reevaluación diaria de Cortado/Inundado con conectividad por componentes, completa o incremental
Origen: caminos, Pendiente de arquitectura (octava revisión).

## Dependencias de terceros
Pendiente de anotar (Terrain3D: licencia, versión, último mantenimiento, compatibilidad con Godot 4.7.2 mono).

## Métricas y criterios (fijados el 2026-11-27, antes de medir; aprobados por el usuario)
| # | Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen del criterio |
|---|---|---|---|---|---|---|
| A1 | Memoria de rejilla (terreno, agua, estado) | MB | `GC.GetTotalMemory`, working set | 4 y 8 km; celda 2, 1,5, 1 y 0,5 m | Dato | [PREGUNTA] presupuesto |
| A2 | Coste por tick de agua 2D en rejilla única (CPU 1 hilo y N hilos) | ms/tick, celdas/s | Consola Release, calentamiento, 5 repeticiones, mediana y máximo | igual | Dato | [PREGUNTA] FPS y presupuesto |
| A3 | Red 1D más 2D local: coste y fidelidad frente a la referencia 2D | ms/tick, error de nivel | Misma carga y semilla | 4 y 8 km | Dato | — |
| A4 | Activación dispersa: fracción activa, coste de activar y dormir | %, ms | Escenarios estiaje, pico de primavera, tormenta | 4 y 8 km | Dato | — |
| A5 | GPU frente a CPU: ms/tick y transferencias | ms | Godot, `RenderingDevice` | 4 y 8 km | Tolerancia con la CPU: [PREGUNTA] (propuesta: masa ≤ 1e-6 relativa) | R-04 D2 |
| A6 | Conservación de masa | error relativo | Σ entradas − salidas − Δvolumen | todas | ≤ 1e-9 relativo en CPU | Comprobación de implementación |
| A7 | Estabilidad tras compuerta o pico | amplitud | Serie de niveles | 1 km² | Sin niveles negativos ni oscilación creciente | R-04 spike parte 2 |
| A8 | Determinismo CPU: dos ejecuciones, misma semilla, 1 hilo y N hilos | hash | FNV-1a del estado tras N ticks | todas | Hash idéntico | TR-agua-007, TR-determinismo-001 |
| A9 | Generar el valle y asentar el agua | s por fase | Cronómetro por fase | 4 km; 8 km solo dato | ≤ 60 s en 4 km | TR-mapa-002, TR-agua-010 |
| A10 | Resolución vertical de la altura | m | Análisis y prueba de flujo en cauce | float, half, int16 en mm y cm | Paso < `pendiente_cauce_min` × celda | generación, Pendiente |
| B1 | Edición de terreno hasta datos, malla y colisión por trozos sucios | ms | Godot headless y con ventana | 8 km; 1 a 64 trozos | Dato | [PREGUNTA] FPS |
| B2 | Ediciones por fotograma dentro del presupuesto | nº | Barrido del tope | 8 km | Dato | TR-terra-001 |
| B3 | Terrain3D frente a sistema propio | ms, FPS | Misma edición y escena | 8 km | Dato | — |
| B4 | Calidad del canal de 0,5 a 3 m: tallado frente a geometría aparte | varianza de la cota de orilla, captura | Captura y métrica | 0,5, 1, 2 y 3 m | Sin sierra visible; lo juzga el usuario | paquete R-04 |
| C1 | Reevaluar Cortado/Inundado, conectividad e islas tras una edición | ms | Red sintética sobre el agua de A | 4 y 8 km; 1 000 a 20 000 tramos | Dato | [PREGUNTA] presupuesto por paso |
| C2 | Rutas invalidadas por tramo cambiado | nº, ms | Rutas sintéticas | igual | Solo las afectadas | TR-terra-006 |
| C3 | Partición de tierra firme, peor caso | ms | Corte que parte el mapa | 8 km | Dato | caminos, octava revisión |

Reglas: Release, calentamiento, 5 repeticiones, mediana y máximo, misma semilla en todas las opciones.
Cambios posteriores a los criterios: ninguno.

## Plan
- Se construye: (A) consola .NET sin Godot con generador mínimo de valle, agua 2D, variante 1D+2D, activación dispersa y hash; (A-GPU) compute en proyecto Godot propio; (B) terreno propio por trozos sucios y Terrain3D, con tope por fotograma y escena del canal; (C) red de caminos sintética sobre el agua de A.
- Se corta: UI, arte, guardado, robustez, erosión, acuífero detallado.
- Orden: A, A-GPU, B, C, cierre.
- Tiempo máximo (fijado por el usuario, 2026-11-27): 1 día de trabajo. Si se agota, se cierra con lo medido (resultado parcial).
- Código: `prototypes/spike-terreno-agua-caminos/` · Salidas: `prototypes/spike-terreno-agua-caminos/resultados/`

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|

## Resultados
Pendiente.

## Hipótesis del análisis propio
| Hipótesis | Estado | Dato |
|---|---|---|
| Los canales finos no deben tallarse en la heightmap | NO PROBADA | — |
| Red 1D más 2D local es más barata que la rejilla única y suficientemente fiel | NO PROBADA | — |
| Terrain3D es una vista suficiente y su coste de edición cabe | NO PROBADA | — |
| La GPU solo compensa si la lectura de vuelta es rara | NO PROBADA | — |

## Conclusión
Pendiente.

## ADR propuesto
Pendiente.

## Preguntas nuevas
Pendiente.

## Revisión
Pendiente.
