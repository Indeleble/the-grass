# Cambio de diseño: caudal de entrada a una quinta parte (2026-12-23)

Origen: `production/informes/decisiones-2026-12-23-caudal.md` (decisión del usuario). Sesión principal, modo admin. No se toca `data/` ni `src/` (r710).

## Aplicado
| Documento | Cambio |
|---|---|
| `agua/hidrologia/especificacion.md` | Parámetros: 0,06 / 0,006 / 0,02 / 0,03. Ejemplos de F1 recalculados (verano 518,4 m³ por día natural y ~3.156 por día de juego; pico 62.208 / 99.532,8 / 31.104 m³; base de primavera 0,365 m³/s, con pico 0,605 m³/s; la razón 1,66 no cambia). Pregunta 17: marcada superada. |
| `agua/hidrologia/pruebas.md` | CA-30: 3.155,76 m³ y 518,4 m³. |
| `agua/hidrologia/revisiones.md` | Entrada del cambio. |
| `production/stories/hidrologia/historia-051-...md` y `production/epics/hidrologia.md` | 051 de Bloqueada a Lista; depende de que r710 integre `data/` (CA-051-6 mide con él). |

## Sin cambio (comprobado)
- Generación del mapa: la cierre del hallazgo 7 (`especificacion.md:468`, `revisiones.md:14`) es histórica y remite a la pregunta 17 de hidrología, ya actualizada. CA-19a usa un doble con caudal fijo: no cita cifras.
- ADR: ninguno cita los valores de partida como decisión. ADR-0013 D6 («17 veces el caudal base», «+38 %») es histórica de un spike.

## Pendiente de medir / [PREGUNTA]
- [PREGUNTA] Calados y desborde de primavera con el caudal nuevo (el 0,48 m del spike-generacion hallazgo 7 era con 1,83 m³/s): por medir; `spike-generacion.md:170` queda como histórico.
- [PREGUNTA] CA-18c (nivel de crecida ordinaria junto al inicio ≤ `h_rellano_min`) y `factor_pico_crecida`: se vuelven a comprobar con el caudal nuevo.
- [PREGUNTA] ADR-0013 D6: la descarga del acuífero relativa al caudal base (ya no 17× / +38 %) sube con un caudal base cinco veces menor; por medir.
- Rango de `caudal_entrada_m3s` (0–2): sin cambio.
- Línea base del soak: cambia; renovarla necesita el OK del usuario. Hash de `water` cambia con los nuevos datos.
- Rango y estaciones: spikes de agua con 0,03 m³/s son de ingeniería de acequias (caudal fijo del spike), no se tocan.
