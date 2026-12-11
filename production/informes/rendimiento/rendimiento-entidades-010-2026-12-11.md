---
titulo: Escala de las tablas con carga sintética (entidades 010)
sistema: entidades
estado: borrador
fecha: 2026-12-11
relacionados:
  - ../../stories/entidades/historia-010-escala-y-soak.md
  - ../../../docs/40-decisiones/adr-0006-entidades.md
---

# Escala de las tablas con carga sintética

## Equipo y forma de medir
- Intel Core i7-13700HX (16 núcleos, 24 hilos), 32 GB, Windows 11, .NET 8.0.34.
- Release, `DOTNET_TieredCompilation=0`:
  `tests/Simulation.Tests/bin/Release/net8.0/TheGrass.Simulation.Tests.exe -explicit only -class TheGrass.Simulation.Tests.Entities.ScaleSoakTests -showLiveOutput`
- Medianas de 9 rondas. Una sola ejecución completa.
- Carga **sintética**: la planta tiene especie, edad, crecimiento y agua (33 B por fila con el id y la marca de baja); el colono, dos columnas `long` e índice por id. No es la planta real (criterio 8 de ADR-0006, de vegetación).

## Tablas

| Filas | B por fila (con capacidad sobrante) | Alta (ns/fila, con crecimiento) | Baja y compactación (ns por fila borrada, 1 de cada 50) | Pasada de compactación (ns/fila) | Recorrido de una columna (ns/fila) |
|---|---|---|---|---|---|
| 1.000 colonos | 80,0 | 46,3 | 560 | 11,2 | 0,30 |
| 10⁵ plantas | 43,3 | 58,0 | 495 | 9,9 | 0,38 |
| 10⁶ plantas | 34,6 | 54,5 | 531 | 10,6 | 0,49 |

## Cierre del día y exportación

| Plantas | Hilos | Cierre (ms) | Exportación (ms) | Tamaño (MB) | MB/s |
|---|---|---|---|---|---|
| 10⁵ | 1 | 2,08 | 1,39 | 3,2 | 2.298 |
| 10⁵ | 24 | 1,53 | 1,38 | 3,2 | 2.312 |
| 10⁶ | 1 | 20,13 | 13,58 | 32,0 | 2.357 |
| 10⁶ | 24 | 13,57 | 14,01 | 32,0 | 2.284 |

- El cierre sintético con 10⁵ plantas queda muy por debajo de los 50 ms; hace mucho menos trabajo que la vegetación real.
- La exportación es de un solo hilo. Los ids escritos uno a uno y las consultas de las referencias a contenido (pendiente de la revisión de la 008) dan unos 2,3 GB/s: 14 ms con 10⁶ plantas. No hace falta cambiarlo con estas cifras.
- La compactación en orden es una pasada lineal por todas las columnas aunque haya una sola baja.

## Soak a escala de diseño
1.000 días, 10⁵ plantas, 1.000 colonos, 4 hilos, ejecutor en línea:
- Altas: id siguiente de planta 2.141.390 (unos 2,04 millones de altas y bajas) y de colono 11.317.
- Memoria gestionada: 17.359.280 B tras 20 días; **+8.008 B** al final.
- Cierre: mediana 1,536 ms en los 100 primeros días y 1,517 ms en los 100 últimos; máximo 3,701 ms. Sin deriva.
- Hash final `c2f4c98a90c8aba5`.

## No medido
- Paso normal p99 ≤ 4 ms con 1.000 colonos: el colono sintético solo suma una columna; la medida con sentido es la de los sistemas reales.
- 10⁷ plantas.
