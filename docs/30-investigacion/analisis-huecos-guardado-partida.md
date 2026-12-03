---
titulo: Análisis de los huecos TR-guardado-006 y TR-partida-002
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados:
  - docs/40-decisiones/adr-0012-guardado-y-carga.md
  - docs/40-decisiones/adr-0024-secuencia-de-creacion-de-la-partida.md
  - docs/10-sistemas/partida/guardado/especificacion.md
  - docs/10-sistemas/partida/inicio-y-fin/especificacion.md
  - docs/20-arquitectura/requisitos-tecnicos.md
---

# Análisis de los huecos TR-guardado-006 y TR-partida-002

Dos huecos bloqueaban historias de la Base. Este documento proponía; no decidía.

> **Cerrado (2026-12-03, decisión del usuario).** Formato del MVP: corte B (nota de ADR-0012), con archivos mayores sin comprimir aceptados y el presupuesto de tamaño desde el vertical slice; marco de cabecera (TR-guardado-010) y de `metadatos` (TR-guardado-008) como se recomendaba; **ADR-0024 aprobado** (TR-partida-002). Los TR están `resuelto` en el registro. El texto de las alternativas se conserva como análisis.

## Hueco A: TR-guardado-006, qué parte del formato entra en el MVP

### Lo que ya está decidido
- El MVP guarda, carga, borra y autoguarda (`partida/guardado`, P1).
- Guarda en modo congelado y se acepta la parada (nota de ADR-0012, 2026-12-03).
- La segunda copia en segundo plano (G-2), la parada ≤ 50 ms **y la compresión** son del vertical slice (nota de ADR-0012, orden de implementación; `partida/guardado`, «Partes aplazadas»). Por eso D8 no se vuelve a preguntar.
- Sin compatibilidad de formato hasta el vertical slice (P15).

### Lo que exigen las pruebas del MVP
| Prueba | Qué pide del formato |
|---|---|
| CA-25 | Cabecera y `metadatos` legibles sin cargar la partida |
| CA-30, CA-31 | Cabecera verificada; `metadatos` que se puede dañar sin impedir la carga |
| CA-35 | Distinguir versión anterior no admitida de dañado |
| CA-36 | Temporal y renombrado |
| CA-40 | Sección `presentacion` dañada que no impide cargar: secciones separadas y verificadas |
| ADR-0012, validación 1, 3 y 5 | Continuidad, hash del pie y rechazo nombrando la sección |

### Alternativas
| | Contenido | A favor | En contra |
|---|---|---|---|
| A. Formato completo ya | D3, D4, D7 y D8 enteros (Deflate, 4 hilos, filtro F) | Nada que rehacer; archivos 3 a 3,5 veces menores | Contradice lo ya aplazado (compresión) |
| **B. Esqueleto completo sin compresión (recomendada)** | D3, D4 y D7; D8 y el filtro F, en el vertical slice | El archivo del MVP tiene ya la forma final: comprimir será un identificador nuevo en el índice (D7) | Archivos grandes (ver abajo) |
| C. Sin bloques | D3, D4 y un solo xxHash64 por sección | La historia 008 casi desaparece | Se cambia el índice y el lector en el vertical slice; no se ahorra casi nada |
| D. Volcado simple | Cabecera mínima y estado seguido, con un hash al final | Lo más rápido | No cumple CA-25, CA-31 ni CA-40 y se tira entero |

### Corte propuesto (B) — decidido el 2026-12-03
| Parte de ADR-0012 | En el MVP | Vertical slice o después |
|---|---|---|
| D3 cabecera | Todos los campos, en el orden de la tabla, con su xxHash64. Los valores cuyo dueño aún no existe los entrega el anfitrión o el test. Por mod: ID, versión, orden y la huella de 32 bytes (ADR-0021 D9) | Cálculo de la huella (llega con el cargador); historial de versiones por las que pasó la partida; `terreno_autonomo` se escribe «no» y un «sí» se rechaza |
| D4 secciones | Cabecera, `metadatos`, secciones de estado en orden de `SystemId`, `registro-ordenes`, `presentacion`, pie con hash total y por sistema, índice y cola | `terreno-instantanea`; `mod:<id>` con contenido (gancho de ADR-0021) |
| D5 terreno | Semilla más trozos editados, sin filtro (lo escribe la épica del terreno) | Filtro F |
| D6 respaldo | Solo el rechazo «el valle no se puede reconstruir» | Instantánea y partida autónoma |
| D7 bloques | Bloques de 4 MB crudos con xxHash64; compresión y filtro declarados por sección, con el único identificador «ninguno»; temporal y renombrado | — |
| D8 compresión | Nada | Deflate `Fastest`, 4 hilos |
| D9 | Solo `Frozen`. El contrato conserva `CaptureForSave` (historia 002) | G-2 y el test «mismos bytes en los dos modos» |
| D10 | Solo comparar `version_formato`: igual se lee, mayor «más nueva», menor «anterior no admitida». `StateVersion` distinta puede rechazarse | Lectores de versiones anteriores y guardados de muestra |
| D11, D12, D13, D14 | Enteros (D12 sin mods de código) | Recarga de mods de código |

### Consecuencia que conviene aceptar a sabiendas
Sin compresión, el archivo ocupa 3 a 3,5 veces más. Con las medidas sintéticas de SP-9 a 4 km: unos 135 MB con 10⁶ plantas (medido, crudo) y unos 400–460 MB con 10⁷ (estimado). Con tres automáticos y un manual, entre 0,5 y 1,8 GB por partida. El presupuesto de archivo ≤ 150 MB (P8) no se puede exigir en el MVP con muchas plantas. La parada sin comprimir debería ser menor que los 0,49 s medidos con compresión, pero **no está medida**; la historia 015 la registra.

### Dos huecos pequeños del mismo grupo
Bloquean las historias 011 y 012 aunque se responda TR-guardado-006.

**TR-guardado-010 (reconocer una versión anterior).** Decidido: marco fijo para todas las versiones: marca del archivo · `version_formato` · longitud de la cabecera · cabecera · xxHash64 de todo lo anterior. Así cualquier versión del juego verifica la cabecera de cualquier otra antes de interpretarla: hash correcto y número menor es «versión anterior»; hash incorrecto es «dañado». Alternativas: mirar solo el número sin verificar (un byte dañado se anuncia como versión antigua); un lector por cada versión antigua (trabajo sin uso antes del vertical slice).

**TR-guardado-008 (`metadatos`).** Decidido: el mismo marco, `version_metadatos` · longitud · contenido canónico · xxHash64. Hash incorrecto o versión desconocida: «sin datos» y la partida carga. El índice guarda la posición absoluta de cada sección, de modo que un `metadatos` dañado (longitud incluida) no impide encontrarlas. Alternativa: `metadatos` como una sección más del índice (la lista de partidas tendría que leer el final de cada archivo).

### Historias que desbloquea
| Historia | Con TR-guardado-006 | Además necesita | Cambio de criterios propuesto |
|---|---|---|---|
| 006 cabecera | Sí | — | Huella por mod presente (32 bytes) |
| 007 secciones, índice y pie | Sí | — | Índice con posiciones absolutas |
| 008 bloques | Sí | — | Pasa a «bloques verificados»: fuera Deflate, 4 hilos y filtro F (CA-GUA008-3 y 4) |
| 010 corrupción | Sí | — | — |
| 011 `metadatos` | Parcial | TR-guardado-008 | Fijar los rechazos con el marco |
| 012 versiones | Parcial | TR-guardado-010 | — |
| 013 partida Terminada | Sí | historia 006 de estado-de-la-partida | — |
| 014 mods y datos | Sí | ADR-0021 ya está aprobado; la épica y la historia aún lo dan por no escrito | Quitar el bloqueo y fijar CA-GUA014-2 con ADR-0021 D4 y D9 |
| 015 SimCli | Sí | 007, 008, 010 | — |

La historia 009 **sigue bloqueada**: depende de TR-guardado-007 (carpeta, nombre de archivo, limpieza y ensamblado), que no es de este análisis.

## Hueco B: TR-partida-002, la secuencia de creación

### El requisito
Secuencia de creación como operación determinista en `Simulation`; el sorteo de la semilla propuesta, solo en `Game` y con azar inyectable. Origen: `partida/inicio-y-fin`, regla 4 y «Pendiente de arquitectura».

### Qué está decidido y qué falta
| Asunto | Estado |
|---|---|
| Orden de los pasos | `partida/inicio-y-fin`, regla 4 |
| Estado y fase publicados a `Game` | ADR-0010 D11 |
| Generación, cancelación y reparto de los 60 s | ADR-0009 D12, D13 |
| Azar de los fundadores | ADR-0005 |
| **Cómo se escribe el estado inicial sin pasos** | **Sin decidir.** ADR-0003 aplica los comandos en la fase 1 del paso siguiente; la regla 4.6 entrega la partida En pausa y sin pasos. Con los fundadores colocados por comando (C-A5), no existirían en el valle hasta reanudar |
| En qué hilo corre y quién atiende al solver durante el asentamiento | Sin decidir (ADR-0002 D7 habla del hilo de simulación) |
| Qué pasa con la partida anterior y con un fallo a mitad | La especificación fija el resultado; no el mecanismo |

### Alternativas
| | Descripción | Valoración |
|---|---|---|
| A. Nota en ADR-0010 | D11 ya publica la fase | Es un ADR de publicación: no puede fijar cómo se escribe el estado |
| B. Nota en ADR-0003 o ADR-0002 | Añadir un punto de aplicación de comandos | Una nota no debe cambiar cuándo se aplica un comando; sería una decisión escondida |
| **C. ADR corto (recomendada)** | ADR-0024 | Decide en un sitio la escritura inicial, el hilo, el fallo, las fases y la semilla propuesta |
| D. Sin ADR, en la historia | La interfaz de paso la fija la historia 004 | La forma de la interfaz depende justo de lo que falta, y la heredan generación, almacenamiento, ciclo de vida y transporte |

Decidida **C**: `docs/40-decisiones/adr-0024-secuencia-de-creacion-de-la-partida.md`, aprobado el 2026-12-03.

### Historias que desbloquea (ADR-0024 aprobado)
- estado-de-la-partida 004 (orquestador). Añadir a sus criterios la aplicación de comandos sin avanzar el contador (ADR-0024 D2); conviene revisar su lista de archivos.
- estado-de-la-partida 005 (fase, progreso y fallo).
- La 008 sigue bloqueada por ciclo de vida.

## Preguntas abiertas
Ninguna. Cerradas el 2026-12-03 (decisión del usuario):
1. Cerrada. Corte del formato en el MVP: B (esqueleto completo sin compresión).
2. Cerrada. Aceptados los archivos 3 a 3,5 veces mayores en el MVP; el presupuesto de tamaño se exige desde el vertical slice.
3. Cerrada. TR-guardado-010: marco fijo de cabecera.
4. Cerrada. TR-guardado-008: mismo marco para `metadatos` y posiciones absolutas en el índice.
5. Cerrada. TR-partida-002: ADR corto (ADR-0024, aprobado).
6. Cerradas las de ADR-0024.
