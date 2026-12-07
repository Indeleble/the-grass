---
titulo: Impacto — salidas al pico de rutas (R1) y tolerancia de la ruta (R2)
sistema: colonos
estado: borrador
fecha: 2026-12-07
relacionados:
  - production/informes/decisiones-2026-12-07.md
  - docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md
  - docs/10-sistemas/colonos/trabajo/especificacion.md
  - docs/10-sistemas/colonos/ocio/especificacion.md
  - docs/10-sistemas/colonos/transporte/especificacion.md
---

# Impacto del cambio de diseño: R1 y R2 (2026-12-07)

## Resumen del cambio
Origen: decisiones del usuario del 2026-12-07 tras SP-6b ([`decisiones-2026-12-07.md`](../decisiones-2026-12-07.md)), ADR-0014 D6 y D8 (borrador). Aplicado en modo admin con autorización del usuario del 2026-12-07 (sesión `admin-propagar-r1`).

- **R1:** el inicio del turno y del ocio se desfasan por colono; el paseo elige su tramo sobre un campo local de la casa en vez de pedir una ruta. D8 sin búsquedas reanudables y sin tope por trabajo. Las peticiones de coste de logística no se tocan.
- **R2:** la ruta es casi óptima, con un exceso máximo del 25 %.

## Alcance revisado
Especificaciones buscadas por texto (`menor tiempo`, `más rápida`, `menor coste de camino`, `O8`, `O14`, `rutas_max_por_paso`) en `docs/10-sistemas/`; requisitos por prefijo (`TR-trab`, `TR-ocio`, `TR-ctrans`); `data/` y `production/` (épicas e historias). Lo que no coincide queda fuera de esta comprobación.

## Afectados

### Probablemente obsoleto (aplicado)
| Documento | Suponía | Ahora |
|---|---|---|
| `colonos/trabajo`, reglas 20 y 21 | Todos reciben «ir al puesto» al empezar la franja | Paso de salida por colono |
| `colonos/ocio`, reglas 8, 10, 18, 19, F3, estados, caso 12, CA-66 | O8: todos eligen en el paso en que entran; el tramo pide ruta | Salida desfasada; tramo sobre el campo local de la casa |
| `colonos/transporte`, reglas 3 y 15, F4, CA-10 | «El camino de menor tiempo» | Casi óptima (≤ 25 %); un solo tope |
| `logistica/transporte`, regla 7 (nota pendiente desde la revisión de arquitectura del 2026-12-06) | «Menor coste de camino» exacto | Compara costes publicados |

### Sigue valiendo
- `colonos/necesidades`, regla 12 («menor coste de camino»), y `logistica/almacenamiento`, F de destinos: leen el coste que publica transporte; la definición del coste cambia en transporte F4.
- `colonos/necesidades`, regla 28 (horario y destinos por actividad): las franjas no se mueven.

### Revisar (sin cambiar aquí)
- **Picos de servicio:** `colonos/necesidades` sigue mandando a todos a la vez al empezar las franjas de servicio (comidas). R1 no lo trata; se verá al medir el criterio 4 de ADR-0014.
- **Porteadores:** sus viajes no se desfasan (`colonos/trabajo`, pregunta 30).
- **ADR-0014** (borrador, no se toca): sus textos «propuesta pendiente de `/propagate-design-change`» (D8, «Propagaciones», pregunta 9) ya están cumplidos; D6 cita «mediana ≤ 5 %» y el registro de R2 «mediana ≤ 1,4 %» (`colonos/transporte`, pregunta 10). ADR-0015 y ADR-0028 (borradores) suponen que el desfase llega «si trabajo y ocio lo adoptan»: ya lo adoptan.
- **Requisitos técnicos:** TR-ctrans-001, TR-ctrans-002 y TR-ocio-002 se anotan como propuestos por ADR-0014 (borrador); no cambian de estado.
- **`data/`:** dos claves nuevas, `shift_stagger_steps` y `leisure_stagger_steps` (valor propuesto 15, sin medir). No hay todavía ficheros de trabajo ni de ocio: entran con sus historias.
- **Historias y tests:** no se encontraron historias de `production/` que enlacen estas especificaciones; no hay código ni tests que reescribir.

## Cambios aplicados (texto antiguo → texto nuevo)

### `colonos/trabajo`
| Dónde | Antes | Después |
|---|---|---|
| Regla 20 | «Al empezar cada franja `trabajo` … trabajo emite a transporte la intención de ir al sitio» | Se añade: paso de salida `inicio de la franja + (id mod shift_stagger_steps)`; trabajo no emite antes; mientras, el colono cuenta como yendo a su puesto |
| Regla 21, paso 7 | «emitir las intenciones de ir (regla 20)» | «… (regla 20, con la salida desfasada al empezar el turno)» |
| Parámetros | — | `shift_stagger_steps`: 15 (propuesta), 1–60; validación ≥ 1 |
| Preguntas abiertas | — | 29 (forma y valor) y 30 (porteadores) |
| `pruebas.md` | — | Convención `shift_stagger_steps` = 1; CA-127 a CA-129 |

### `colonos/ocio`
| Dónde | Antes | Después |
|---|---|---|
| Regla 8 (O8) | «pasa a elegir su primer destino en ese mismo paso» | «… salvo la salida desfasada del principio de la franja» (paso de salida con `leisure_stagger_steps`) |
| Regla 10 | 4 puntos | Punto 5: campo local de la casa, sin pedir ruta (ancla = hogar) |
| Regla 18 | «los colonos que entran en ocio en el mismo paso (todos a las 17:00) no se reparten…» | «los colonos que eligen en el mismo paso…»; con el desfase coinciden menos |
| Regla 19 (pico) | «el ocio no cambia (O8 intacta)» | R1: salida desfasada y campo local |
| Estados | Fuera de ocio → Decidiendo | Estado nuevo «Por salir», sin guardar |
| F3 | Candidatos y sorteo | Sin cambios en ellos; se añaden el campo local y la fórmula del paso de salida |
| Caso 12 | «si entran en ocio en el mismo paso» | «si eligen en el mismo paso» |
| Parámetros, Pendiente 3, Preguntas abiertas | — | `leisure_stagger_steps`; forma del campo a arquitectura; preguntas 17 y 18 |
| `pruebas.md`, CA-66 | «todos deciden en ese paso (O8 intacta)» | El colono *i* elige en k + (*i* mod 15) |
| `pruebas.md` | — | Convención `leisure_stagger_steps` = 1; CA-73 a CA-76 |

### `colonos/transporte`
| Dónde | Antes | Después |
|---|---|---|
| Resumen y Visión general | «la ruta más rápida», «el camino de menor tiempo» | «(o casi: regla 3)» |
| Regla 3 | «el camino de menor tiempo de viaje (F2)» | «un camino casi óptimo … como mucho un 25 % más que el de menor tiempo» |
| Regla 15 | Tope `rutas_max_por_paso` | Además: es el único tope, sin búsquedas a medias; el tramo de paseo del campo local no entra en la cola |
| F4 | «por la ruta de menor valor entre a y b» | Se añade la tolerancia del coste publicado |
| Preguntas abiertas | 9 | 9 anotada (único tope); 10 (mediana) |
| `pruebas.md`, CA-10 | «gana la de menor T» | «… cuyos T difieren en más de un 25 % … gana la de menor T» |
| `pruebas.md` | — | CA-52 (exceso ≤ 25 %) y CA-53 (un solo tope) |

### `logistica/transporte`
Regla 7: nota «Coste de camino» (compara los costes publicados). Sin cambios en `pruebas.md`: sus criterios usan costes dados.

## Resolución
Todo lo «probablemente obsoleto» está aplicado. Ningún documento cambia de `estado`. Revisión de `technical-director`: **no pedida** (sesión sin subagentes): no cuenta como aprobación.

Verdict: **COMPLETE**.
