# Impacto del cambio de diseño: partida/tiempo (segunda revisión del 2026-11-24)

Origen: `docs/10-sistemas/partida/tiempo/especificacion.md` y `pruebas.md` (cambios sin commit de la segunda revisión de hoy, ver `revisiones.md`) · Fecha: 2026-11-24 · Modo: especificación en borrador (`git diff HEAD` mezcla las dos revisiones del día; este informe cuenta solo lo de la segunda)

Se suma a `impacto-2026-11-24-partida-tiempo.md` y a `impacto-2026-11-24-partida-tiempo-revision.md`, que siguen siendo válidos como registro de sus momentos. Lo que ya propagó el segundo informe no se repite aquí.

## Resumen del cambio (segunda revisión)
- **Regla 4:** el pico de crecida pasa a ser un evento en cifras reales (volumen y duración propios), no un multiplicador del caudal escalado. El invariante es por proceso, con referencia en subpasos de un día natural y un piso absoluto; el valle entero no es invariante.
- **Reglas 3 y 12, F2:** el asentamiento usa `factor_calendario`; el primer día aplica (24 − `hora_inicio_h`) / 24 de las tasas lentas y su tormenta cae entera; el contador de días naturales avanza por paso. El anuncio de cambio de día lleva la fecha cerrada y los suscriptores la usan; sus comandos se aplican en el paso siguiente.
- **Regla 9 y Parámetros:** histéresis exigida a `interfaz/avisos`; `enfriamiento_pausa_auto_dias` (2); la pausa corta el lote de pasos del fotograma.
- **F2 y Parámetros:** `tormentas_por_estacion` ≤ `dias_por_estacion` / 2; `hora_inicio_h` de 6 a 10; el guardado registra `dias_por_estacion`, `duracion_dia_real_s` y las franjas.
- **Regla 7:** Espacio alterna pausar y reanudar; 1, 2 y 3 en pausa reanudan a esa velocidad.
- **Otros:** F1 con p(f, v) en el denominador; franjas [inicio, fin) con límites múltiplos de `paso_mundo_s`; `franja_min_real_s`; histéresis de la velocidad real; `luz_minima_noche` y tope de giro del sol; pregunta abierta 4 (contraste de noche).

## Alcance revisado
No existen `docs/20-arquitectura/` (0 requisitos TR), ADRs, `data/`, épicas ni historias; el único test (`ReferenciasProhibidasTests`) no depende de tiempo. No se consultó al technical-director porque no hay ADRs afectados. Revisados 10 documentos: 7 especificaciones, `pruebas.md` de hidrología, el mapa y la descripción. 5 afectados, todos por referencia explícita a tiempo, y 1 más solo por texto (`mundo/generacion-del-mapa`).

## Sin efecto
- `mundo/generacion-del-mapa`: no nombra a tiempo. Su contrato del rellano (F3, línea 223) depende del pico a través de CA-18c de hidrología; lo vigila el spike R-04.
- `mundo/terraformacion`: no referencia tiempo.
- `mapa-de-sistemas`: tiempo ya figura como L. Cuando exista `interfaz/avisos`, tendrá que fijar la histéresis de sus avisos críticos (regla 9 de tiempo).
- `docs/00-vision/descripcion-del-juego.md` (del usuario): el texto propuesto del informe anterior sigue valiendo.

## Resolución elegida (usuario, 2026-11-24)

| Caso | Estado | Opción | Hecho |
|---|---|---|---|
| `agua/hidrologia/especificacion.md` | 🔴 pico, tormentas, fecha del anuncio · ⚠️ asentamiento, invariante, lámina permanente | Mecánico + [PREGUNTA] | Regla 3 (pico en cifras reales); regla 16 (asentamiento con factor); regla 17 (invariante por proceso, valle entero no invariante); F0 (fecha del anuncio, primer día parcial); F1 (caudal base escalado + aporte del pico); F6; Parámetros (tormentas ≤ días/2, notas de `factor_pico_crecida` y `dias_pico_crecida`); dependencias. Preguntas abiertas 1 y 2 reformuladas; nuevas 4 y 5 |
| `agua/hidrologia/pruebas.md` | 🔴 CA-28 · ⚠️ CA-21 | Actualizar ahora | CA-28 por proceso (Lógica); CA-28b nuevo (Benchmark, mide el valle entero); CA-31 (asentamiento con factor y primer día); CA-32 (fecha del anuncio); CA-33 (tormentas ≤ días/2) |
| `logistica/caminos` | 🔴 referencia rota | Actualizar ahora | Línea 541: "pregunta abierta 1" → "pregunta abierta 3" de `agua/hidrologia` |
| `interfaz/herramientas-de-trazado` | ⚠️ | Actualizar ahora | Pendiente "Comandos en pausa" enlazado con las reglas 8 y 10 de tiempo; queda la cola única (→ ADR) |
| `interfaz/camara-y-controles` (aprobada) | ⚠️ | Redactar en el informe | Texto abajo; no se edita |

## Preguntas abiertas en hidrología tras esta revisión
1. **Reloj de los días del asentamiento** (reformulada). El factor y el primer día ya están fijados por tiempo; queda en qué reloj se cuentan `dias_max_asentamiento`, `dias_estables_asentamiento` y `umbral_asentamiento_frac_dia`.
2. **Composición del pico con el caudal base** (reformulada). Decidido: evento en cifras reales. Con el factor, el caudal base de primavera ya es 0,3 × 6,0875 = 1,83 m³/s en tiempo de mundo, mayor que los 1,2 m³/s del pico de un año normal (311.040 m³ en 3 días de juego), así que "el caudal pasa a ser el del pico" bajaría el río. Opciones: aporte extra, diferencia con el base, o recalibrar `factor_pico_crecida` o `dias_pico_crecida`. Va con el spike R-04.
3. **Reloj de `dias_franja_barro`**, junto con el de `decaimiento_uso_dia` y `dias_secado_barro` de caminos. Sin cambios.
4. **Piso absoluto del invariante** (nueva): en mm por celda o m³ por tramo, para evaporación, percolación, descarga del acuífero y humedad lateral. Va con el spike R-04.
5. **Clase de la lámina permanente y evaporación libre** (nueva): infiltración de charcas y cauce (¿tasa lenta?) y evaporación libre de 42,6 mm por paso frente a una lámina visible de 50 mm, que haría depender el estado Cortado de `dias_por_estacion`. Va con el spike R-04.

## Cambios propuestos en documentos que no edito

### `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (aprobada), línea 163 (Global, nivel 1)
- Texto antiguo: `Espacio: pausa · 1 2 3: velocidades (las define partida/tiempo)`
- Texto nuevo: `Espacio: pausar o reanudar (alterna; no hace nada mientras se genera el valle) · 1 2 3: velocidades (las define partida/tiempo; en pausa, reanudan a esa velocidad)`

### Misma especificación, línea 491 (pendiente de la propuesta anterior)
- Texto antiguo: "las teclas de velocidad (dependen de cuántas velocidades defina `partida/tiempo`)"
- Texto nuevo: quitar esa mención de la lista de lo provisional. `partida/tiempo` define exactamente 3 velocidades (1·5·50), una por tecla (1, 2 y 3).

### Nota para el usuario sobre la regla 9 de la cámara
La regla 9 de la cámara dice que la cámara y la interfaz funcionan igual en pausa. En tiempo, 1, 2 y 3 en pausa reanudan, y desde En pausa automática reanudan sin que el jugador haya visto el aviso. Ya estaba en la tabla de estados de la primera sesión; ux-designer lo señaló como recomendado. No se ha reabierto.

## Pendiente
- **Spike R-04:** preguntas 2, 4 y 5 de hidrología, la hipótesis del 2 % y cuánto cambia el valle entero con `dias_por_estacion` (CA-28b).
- **Hidrología, preguntas 1 y 3**, y la de caminos sobre `decaimiento_uso_dia` y `dias_secado_barro`, que depende de la 3.
- **Aplicar en modo admin** los dos cambios de `camara-y-controles`.
- **`interfaz/avisos`** (sin especificación): debe fijar la histéresis de sus avisos críticos.
- Regenerar los bloques de índice con `/indexar-docs`.
- Revisión independiente de `partida/tiempo` con `/design-review` en una sesión nueva.
- Los cambios de esta sesión (tiempo, hidrología, caminos, trazado, `revisiones.md` y este informe) no están en un commit.
