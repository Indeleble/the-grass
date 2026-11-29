# Impacto del cambio de diseño, 2026-11-29: revisiones y prototipos

Origen: `production/informes/decisiones/2026-11-29-revisiones-y-prototipos.md` (decisiones del usuario). Aplicado por una sesión auxiliar en modo admin; todos los documentos siguen en `estado: aprobado`. Cada uno tiene su entrada «Cambio aprobado por el usuario (2026-11-29)» en `revisiones.md`.

## Aplicado
| Documento | Cambio | Pruebas |
|---|---|---|
| `colonos/necesidades` | J2 (jornada sin límites; por defecto de edificio 09:00–18:00; retirados los rangos), J3 (cambio de puesto a las 00:00 rige ese día), C18 (prioridad del recién nacido), `edad_adulta_anios` → etapa Infancia, orden de la fase 3, muerte por privación determinista | CA-04, CA-86 |
| `interfaz/avisos` | `colono_fallecido` (suceso, informativo, sin pausa, agrupado por día) | CA-109 |
| `ecologia/vegetacion` | etiqueta de origen (`difunto`) en plantar, estado por identificador, árboles `difunto` no talables | CA-62, CA-63 |
| `produccion/zonas`, `logistica/almacenamiento` | M30: pila marcable como local del campamento | CA-77, CA-65 |
| `mundo/terraformacion` | M28 (consulta de solo lectura de `extraer_celda`), U1 (plataforma de unión en ladera) | CA-95, CA-96 |
| `logistica/caminos` | límites de uniones (enfoque C), U1, U2; parámetros `union_*` | CA-94, CA-95 |
| `interfaz/herramientas-de-trazado`, `interfaz/camara-y-controles` | guías de alineación A1–A4; teclas Z, Y, K, J, Mayús | CA-93, CA-94 / CA-52 |

## Decisiones aplicadas sin usuario
- **J2:** la jornada por defecto de edificio (09:00–18:00 con la comida dentro) da 7,5 h de trabajo y `jornada_referencia_h` de atributos vale 8 h. Aplicada: 7,5 h (pregunta 22 de necesidades). El horario por defecto de los colonos sin puesto no cambia, para no tocar `partida/tiempo`.
- **J2, jornadas que pisan sueño o comida:** el sueño sigue a la jornada; si no cabe en 24 h se recorta el trabajo por el final, nunca el sueño ni las comidas.
- **U1 y `ajuste_terreno_max_m`:** no choca si el corte y el relleno se miden contra el plano inclinado.

## Ajustes del usuario, 2026-11-29 (jornada y leña del año 1)
- **Jornada por defecto 09:00–18:30** (8 h de trabajo con la comida de 1,5 h dentro; `jornada_referencia_h` de atributos no cambia). Sustituye la decisión aplicada sin usuario de 7,5 h: la pregunta 22 de necesidades queda resuelta y la revisión de `jornada_referencia_h` ya no hace falta. Cambiado en `colonos/necesidades` (aprobada), `colonos/trabajo`, `colonos/ocio` y `construccion/edificios` (borradores), con sus `pruebas.md` (CA-111, CA-113, CA-114, CA-69…).
- **Jornada que no cabe en el día:** manda necesidades; se recorta el trabajo por el final, nunca el sueño ni las comidas. Corregidos casos 46–48 y regla 35 de trabajo (CA-106, CA-114) y la regla 27 de ocio (CA-68).
- **R21, leña del año 1:** `colonos/necesidades` (F4: 2,93 / 4,39 m³ con la mínima media; 4,73 / 7,10 con −2 °C; regla 12 sin fijar 5 m³) y `mundo/generacion-del-mapa` (`lena_arranque_min_m3` 5 → 7 m³; `plantas_arranque_max` 40 y `madera_arranque_min_m3` 6 sin cambio, coherentes con 35 chopos). Límites de la pila del campamento (leña 4,0, madera 6,0; 1 m³ de leña inicial) como requisito de `partida/inicio-y-fin` en `mapa-de-sistemas.md`.
- Entradas «Cambio aprobado por el usuario (2026-11-29)» en `revisiones.md` de necesidades y generación del mapa. Nota: CA de necesidades con Tmin constante de 3 °C (3,024 m³) prueban la fórmula F4, no la calibración, y se mantienen.

## Pendiente para otras sesiones o la principal
- Propagar a `colonos/trabajo`, `colonos/ocio`, `construccion/edificios` (borradores): J2, J3, jornada por defecto.
- Índices y trazabilidad: `/indexar-docs`; manifiesto de control si procede.
- Prototipos: valoración estética del usuario de las uniones (K8) y prueba de las guías (tiempo, comprensión, ruido).
