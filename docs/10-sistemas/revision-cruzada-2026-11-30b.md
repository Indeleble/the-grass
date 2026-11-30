---
titulo: Revisión cruzada de especificaciones (2026-11-30, segunda pasada)
sistema: transversal
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/10-sistemas/revision-cruzada-2026-11-30.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/00-vision/pilares.md
---

# Revisión cruzada, segunda pasada (modo desde-la-ultima)

Fecha: 2026-11-30 · Modo: desde-la-ultima, sobre la propagación de las «Decisiones del usuario (2026-11-30)» de `revision-cruzada-2026-11-30.md` (sesiones adm-rc-interfaz, adm-rc-colonos, adm-rc-mundo, adm-rc-restos). Hecha por la sesión principal delegada, sin agentes, por búsquedas dirigidas y lectura de secciones; no es un recorrido íntegro. Revisadas: trabajo, necesidades, ocio, ciclo-de-vida, `colonos/transporte`, `logistica/transporte`, almacenamiento, minería, recolección, riego, cultivos, generación del mapa, vegetación, inicio-y-fin, y las pruebas de minería y necesidades. No leídas a fondo: suelo, procesos, obras hidráulicas, terraformación, interfaz (avisos, cámara, herramientas de trazado).

## Estado de los 8 bloqueos

| Bloqueo | Estado | Comprobación |
|---|---|---|
| C-B1 (genéricos llevan sus montones) | Resuelto | Coherente en logística (Visión general, regla 5 demanda 1, Dependencias), trabajo (regla 29), minería (pasos 3 y 4, regla 9, CA-33 = 5 viajes con fardo ×k, CA-55) y recolección (regla 8 `monton`/`carga`, F1/F2 de logística). Cada montón sin genéricos con puesto pasa a ser montón suelto de la demanda 1 (pregunta 14 de logística). |
| C-B2 (cántaro) | Resuelto | Riego cita `colonos/transporte` y pasa `f_intencion` solo con carga; `colonos/transporte` regla 4 lo recoge; no queda `colonos/movimiento` en especificaciones ni en `pruebas.md`. |
| C-B3 (cola de rutas) | Resuelto | `colonos/transporte` regla 15 y `rutas_max_por_paso` (con validación, CA-43 y CA-45); ocio O14 lo cita con el nombre nuevo. |
| C-B4 (trabajo vs acarreo) | Resuelto | Trabajo regla 20 y `colonos/transporte` regla 2 coinciden: trabajo no emite «ir al puesto» para el acarreo. |
| C-B5 (retirada) | Resuelto | Logística regla 5 («nada entra con hueco 0; nada sale con agua o En preparación») y almacenamiento regla 12 («hueco 0 = nada entra; el exceso sí sale»). |
| D-B1 (jornada) | Resuelto | `jornada_max_h` = 10 y defecto de 8 h en necesidades (regla 5b, regla 7 corregida, parámetros, validación, CA-94/95), trabajo (regla 35) y ocio (regla 25). |
| E-B1 (fruta y nopalera) | Resuelto | Vegetación regla 28 y F13 (`comida_kg_adulta`, ventana de fruta); generación regla 8 «Nopalera de arranque», V23, V24 y parámetros propios (tope fuera de `plantas_arranque_max`). V23: 974 × 6 = 5.844 ≥ 828 × 6,0875 = 5.040, correcto. |
| E-B2 (k) | Resuelto | `lena_arranque_min_m3` = 7 y V21 aplica k (48 ≥ 42,6); inicio-y-fin cita 1 natural → 6,09 y 1,5 natural → 9,13 «resultado de k, no el dato»; necesidades lo confirma (regla 12 y parámetros). |

## Bloqueos nuevos

Ninguno.

## Avisos nuevos (6)

- **N-A1 (el más importante). Convención de unidades a medias.** E-B2 fija «`data/` en unidades naturales», pero siguen en cuenta de mundo (ya × k): `limite_lena_campamento_m3` = 24,4 y `limite_madera_campamento_m3` = 36,5 (inicio-y-fin regla 6; recolección, «Límites de la pila del campamento… 4,0 × k»), `plantas_arranque_max` = 240 y `nopalera_plantas_min` = 974 (generación, «cuenta de mundo»). Es defendible (son capacidades y recuentos, no flujos), pero con `lena_inicial_campamento_m3` = 1 natural en la misma tabla de inicio-y-fin se puede aplicar k de más o de menos. Opciones: **(a, recomendada)** una frase en inicio-y-fin, generación y necesidades que declare que capacidades y recuentos de mundo se guardan ya en cuenta de mundo, con el sufijo `_mundo` en `data/`, y flujos y existencias iniciales en natural. (b) Todo en natural y k al crear.
- **N-A2. IDs duplicados nuevos en necesidades.** `colonos/necesidades/pruebas.md`: CA-94 y CA-95 aparecen dos veces (líneas 98–99, «necesidad más baja» y «colonos sin plaza»; líneas 121–122, jornada y tope). Recomendada: renumerar los de jornada (CA-96/97 o siguientes libres) y los citados en la cobertura. Los duplicados de tiempo y terraformación del informe anterior ya no aparecen.
- **N-A3. `jornada_max_h` con dos copias.** Necesidades (parámetros, rango 8–12) y trabajo (regla 35 y «Validación de la jornada», 10 h «provisional») dan el valor. Trabajo dice enlazar y no duplicar. Recomendada: trabajo cita solo a necesidades, sin repetir la cifra. Además el defecto de 8 h es el mínimo del rango 8–12: con 8 se rechazaría `jornada_max_h` por debajo de la jornada por defecto; confirmar que la validación lo cubre (ya existe en necesidades, validación línea 467).
- **N-A4. `plazas_campamento` = 12 con 12 fundadores.** Ciclo de vida (regla 15.3, pregunta 20) y inicio-y-fin: mientras nadie salga del campamento ni se construya vivienda con plaza, nadie concibe en el primer año. Es la decisión del usuario; solo conviene que el soak del año 1 mida la natalidad sin vivienda (junto a D-A6).
- **N-A5. Texto residual «provisional».** Recolección, casos límite («la carga se deja donde decida el portador (`colonos/transporte`, provisional)») y los ejemplos con `carga_max_kg` = 20 (declarados como cifra anterior). Recomendada: cambiar «provisional» por la cita a `logistica/transporte`, regla 9, y recalcular los ejemplos con 25 kg en la próxima revisión de recolección.
- **N-A6. Dependencias con estado viejo.** Atributos (líneas 403 y 411: «Sin especificación» para inicio-y-fin y `colonos/transporte`) y cultivos (tabla: ganadería, cocina y fauna siguen sin especificación, correcto). Recomendada: actualizar las dos filas de atributos en una próxima propagación.

Los avisos aplicados en la propagación (C-A1…C-A11, D-A*, E-A*) no han abierto bloqueos en lo leído. E-A1/E-A2 (medir con el soak) y D-A5, D-A7 no se reabren; D-A7 ya consta en el mapa de sistemas.

## Verdict: CONCERNS

Los 8 bloqueos están resueltos de forma coherente en los documentos leídos y no hay bloqueos nuevos. Los 6 avisos son de unidades, numeración y textos residuales; pueden ir como riesgos a los ADR. Se puede pasar a `/create-architecture`. Límites: suelo, procesos, obras hidráulicas, terraformación e interfaz no se han releído a fondo.
