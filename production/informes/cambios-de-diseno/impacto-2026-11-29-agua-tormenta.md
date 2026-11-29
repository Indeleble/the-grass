# Impacto 2026-11-29: tormenta con duración variable y agua en fotogramas

Origen: decisiones del usuario recogidas en `docs/40-decisiones/adr-0001-metodo-del-agua.md` (D6, D8, D14) y `docs/30-investigacion/sintesis-agua.md`. Aplicado en modo admin, sin /design-review.

## Qué cambió
| Documento | Antes | Ahora |
|---|---|---|
| `mundo/clima` regla 4, parámetros, casos límite, preguntas | «Cada tormenta dura un día de juego» | Cae en un día con `duracion_tormenta_h` (1–3 h por ahora) y reparte la lluvia (hietograma); suma exacta intacta; evolución con partida/clima regional = [PREGUNTA] futura |
| `mundo/clima/pruebas.md` | — | CA-10b |
| `agua/hidrologia` regla 4, F0, F2 | «Tormentas de un día de juego» | La lluvia entra repartida en la duración que da clima, no en un paso ni en todo el día |
| `agua/hidrologia` Pendiente de arquitectura | — | Humedad y acuífero: opción más optimizada, previsiblemente GPU junto al agua (ADR futuro) |
| `agua/hidrologia/pruebas.md` | — | CA-07b |
| `partida/tiempo` regla 4 | Tormenta = un día | Tormenta repartida en su duración; excepción a S1 solo para el agua: subpasos en varios fotogramas, paso atómico e idéntico, 10 ms por fotograma |

## Para la principal
- Nuevo parámetro `duracion_tormenta_h` en `data/` (aún no existe el fichero; se crea con la historia).
- Otros dependientes (caminos/barro, ciclo-de-luz) no cambian: leen la lámina del día.
- [PREGUNTA] abierta: evolución de la duración y franja de inicio de la tormenta.
