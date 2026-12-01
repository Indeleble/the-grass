---
titulo: Revisiones — Transporte de colonos
sistema: colonos/transporte
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/10-sistemas/colonos/transporte/especificacion.md
  - docs/10-sistemas/colonos/transporte/pruebas.md
---

# Revisiones — Transporte de colonos

## Aprobación (2026-11-30)
El usuario aprueba la especificación y sus pruebas junto con `logistica/transporte`; la pregunta 3 quedó cerrada con el día de 600 s, las velocidades lentas y el modo adaptativo.

## Cambio admin (2026-11-30): revisión cruzada
Sesión adm-rc-colonos. Hallazgos aplicados:
- **C-B3** (decisión del usuario): regla 15, cola de rutas determinista con `rutas_max_por_paso` en `data/` (valor sin fijar, `[PREGUNTA: aplicada la recomendada]` en la política de espera); detalle técnico al ADR de rutas. CA-43 a CA-45.
- **C-B4** (decisión del usuario): regla 2, trabajo no emite «ir al puesto» a puestos de acarreo; CA-18 queda como caso defensivo.
- **C-B2** (consecuencia de la decisión del usuario): regla 4, quien carga fuera del acarreo (cántaro) pasa el freno como `f_intencion`; CA-46.
- **C-A4**: «Lo usan» y dependencias (recolección, minería, riego, caminos), estados de logística y emisores actualizados a aprobados.
- **C-A5**: regla 1, este subsistema no crea ni retira colonos; ciclo de vida y inicio emiten el comando de colocación.
- **C-A10**: «portador» → «porteador».
- **Propuesta 11 del panel**: cadencia en `data/` y textos como cadenas traducibles (Requisitos de interfaz, Parámetros); CA-47.
- Decisión de la revisión cruzada sobre el desempate de necesidades: confirmada por el usuario (no afecta a este documento).

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Pregunta 3 cerrada con la decisión del usuario: día de 600 s, andar visible ≈ 216 m/s a 1x (21,6 m/s a 0,1x), velocidades lentas y modo adaptativo de presentación (N = 4 por defecto); la regla del andar sigue siendo la física. Caso límite de 1x, requisitos visuales y CA-39 actualizados. La nota de la revisión de abajo sobre «pendiente de la pregunta 3» queda resuelta: la regla 5 no cambia (el andar no escala por k).

## Cambio admin (2026-11-30): conflictos de arquitectura
C7 (aceptada la recomendada): el orden de la fase 2 pasa a «trabajo → necesidades → colonos/transporte» (regla 13 y Pendiente), como logística. C4 (el usuario aceptó dimensionar para 500 colonos vivos con margen ×2): la escala del MVP deja de ser «miles»; se mide en SP-2 (alineada con la descripción, D2). Pruebas nuevas CA-48 y CA-49. Sin cambio de `estado`.

## Revisión — 2026-11-30 — Verdict: APPROVED WITH CHANGES (pendiente de la pregunta 3)
Modo: lean · Revisión en línea (sin especialistas, por ahorro de tokens) · Primera revisión · Tamaño: M
Bloqueos: 0 · Recomendaciones: 6 (5 aplicadas, 1 trasladada a la sesión principal)
Resumen: La especificación es coherente y las cifras cuadran (F1–F4, ejemplos y `pruebas.md`: 0,804/0,88/1,12/1,2; 200 s y 285,7 s; 540 m/s a 1x; 144 m/s con día de 900 s). Las ocho preguntas pasan a decisión del usuario del 2026-11-30, salvo la 3 (andar visible a 1x), que sigue abierta y va a un prototipo y al análisis de «tiempo observable». Con ella abierta no se recomienda aprobar todavía: puede mover la regla 11, los casos límite de 1x y `partida/tiempo`.

### Decisiones registradas
- Preguntas 1, 2, 4, 5, 6, 7 y 8: recomendadas aceptadas por el usuario, 2026-11-30.
- Pregunta 3: abierta. Intención del usuario: poder observar a 1x un día completo de la vida de un colono de forma creíble, pero que lo que hace cuente más para la simulación (un día observado de tala rinde lo de N días de simulación) para que la partida no se estanque; equivalencias en `partida/tiempo/propuesta-tiempo-observable.md` (otra sesión).

### Hallazgos aplicados (sin decisión)
- [MENOR] `radio_llegada_m` figuraba en Parámetros sin que ninguna regla lo usara y la regla 6 dice «la misma celda». Recomendada aplicada: se quita el parámetro (llegada = misma celda o punto de entrada).
- [MENOR] La regla 1 no decía qué pasa con la intención al colocar a un colono, aunque CA-30 lo exigía. Añadido: se conserva y se replanifica desde el sitio nuevo.
- [MENOR] Regla 3: no estaba claro si cada tramo de una secuencia de destinos cuenta como «viaje nuevo» para replanificar. Aclarado que sí (CA-41).
- [MENOR] Estados obsoletos en la tabla de interacción: ocio, ciclo-de-vida e inicio-y-fin ya están aprobadas.
- [MENOR] `pruebas.md`: CA-39 apunta ahora al prototipo y al análisis; añadidos CA-40 (paso diagonal, F2), CA-41 (replanificación por tramo) y CA-42 (llegado = quieto).

### Pendiente para la sesión principal
- [RECOMENDACIÓN] Propagar a aprobadas (`/propagate-design-change`): `logistica/caminos` (pasa a este subsistema el dueño de `velocidad_base_m_s`; caminos publica φ = v / v_base; posición para el rescate y travesías); confirmar el contrato de intenciones en `colonos/necesidades` (reglas 12 y 28), `colonos/trabajo` (20 y 21) y `colonos/ocio` (13 y 14).
- Si la pregunta 3 se resuelve con un factor de «tiempo observable», puede tocar `partida/tiempo` (aprobada) y la regla 5 de este subsistema.

Cobertura de criterios: reglas 1–14 con al menos un criterio; F1–F4 en automático; lo visible en captura (CA-36 a CA-39).

## Cambio admin (2026-12-01): propagación de ADR-0002 y ADR-0003
Sesión admin sin ventana, decisiones del usuario del 2026-12-01. El crédito de tiempo es estado del colono (tope de un paso; se pierde si en k + 1 no se mueve; se conserva si el comando se rechaza) y se recoge el viaje encadenado (ADR-0002 D10). Orden de la fase 2 «trabajo → necesidades → colonos/transporte» (C7) confirmado. Sin cambio de `estado`.
