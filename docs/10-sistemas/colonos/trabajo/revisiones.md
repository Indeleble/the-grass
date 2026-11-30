---
titulo: Revisiones — Trabajo
sistema: colonos/trabajo
estado: borrador
fecha: 2026-11-28
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Trabajo

## Cambio admin (2026-11-30): avisos de la revisión cruzada b
Sesión adm-rc-avisos. **N-A3:** `jornada_max_h` tiene un solo dueño, necesidades (regla 5b y Parámetros). En trabajo se cita sin repetir el valor, el rango ni el defecto de 8 h: regla 35 y Parámetros (especificacion.md), CA-106 y CA-111 (pruebas.md). `estado` sin cambios.

## Cambio admin (2026-11-30): revisión cruzada
Sesión adm-rc-colonos. Hallazgos aplicados:
- **C-B1** (decisión del usuario, opción b): regla 29, los genéricos de recolección y minería llevan también sus montones; logística no los reparte; carga de F1 y F2 de logística. CA-123, CA-124.
- **C-B4** (decisión del usuario): regla 20, trabajo no emite «ir al puesto» a puestos de acarreo. CA-122.
- **D-B1** (decisión del usuario): jornada con tope `jornada_max_h` (10 h de puesto, defecto 8 h, provisionales) en reglas 15 y 35, F3 (ejemplo de 12 h → 10 h), caso 24 y 48, Parámetros y Requisitos de interfaz; sustituye a «sin límites» (J2). `[PREGUNTA: aplicada la recomendada]` (26): tope medido en horas de puesto. CA-106, CA-107, CA-111 y CA-114 corregidos; CA-125 nuevo.
- **C-A8**: regla 21, logística publica puestos antes y asigna después. CA-126.
- Desempate de necesidades y demás recomendadas confirmadas: sin efecto en este documento. `estado` sin cambio.

## Cambio admin (2026-11-30): propagación de obras hidráulicas, riego y capas
Fuentes: `agua/riego`, propuesta 3, y `agua/obras-hidraulicas` (shaduf). Regla 26: los genéricos de agricultura también riegan a mano (prioridad de la zona, `riego_a_mano_por_defecto`) y cubren los puestos de shaduf desde la zona de cultivo. Prueba CA-120. `estado` sin cambio. `[PREGUNTA: aplicada la recomendada — el shaduf no tiene puesto ni aforo propios; `agua/obras-hidraulicas` no fija quién lo cubre y queda por confirmar]`.

## Cambio admin (2026-11-30): propagación de cultivos/transporte
Fuentes: `logistica/transporte` (reglas 2 y 5, aprobada), `colonos/transporte` (regla 2) y `agricultura/cultivos` (propuesta 6). `estado: aprobado` se mantiene. Regla 15: en un puesto de acarreo «en el sitio» = «con viaje en curso». Regla 20 y tablas de dependencias: contrato con `colonos/transporte` y `logistica/transporte` confirmado (puestos de acarreo con nivel, `pedido_gen` T23, categoría Logística). Regla 35: acarreo hereda la jornada de la colonia. Regla 26: dominio `agricultura` (agricultores; `sembrar`, `cosechar`; categoría `agricultura`). Sin cambio de fórmulas.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Fuente: `partida/tiempo/propuesta-tiempo-observable.md`. F3: `horas_efectivas` = horas en puesto × eficiencia × k (k = `factor_calendario`); la práctica y la jornada visible siguen ×1 (atributos no escala dos veces). Ejemplos y CA-10, CA-54 recalculados (19,48 horas efectivas por jornada de 8 h a eficiencia 0,40). Produccion y obras reciben horas de trabajo naturales equivalentes: sus horas por unidad no cambian. `estado: aprobado` se mantiene.

## Cambio admin (2026-11-29): inicio-y-fin
Su dependencia de `partida/inicio-y-fin` pasa de «sin especificación» a enlazarla (borrador). Sin cambio de reglas. Informe: `production/informes/cambios-de-diseno/impacto-2026-11-29-inicio-y-fin.md`.

## Aprobación (2026-11-29)
Aprobada por el usuario tras la segunda revisión (APPROVED). La propuesta menor a `colonos/necesidades` (regla 5b, pregunta 19, tabla de franjas) ya está aplicada.

## Revisión — 2026-11-29 — Verdict: APPROVED
Modo: lean (sesión en paralelo `rev2-trabajo`, sin usuario delante, sin especialistas; segunda revisión) · Tamaño: L · Bloqueos: 0 · Recomendaciones: 0 abiertas · Veredicto anterior resuelto: sí (NEEDS REVISION del 2026-11-28)

Resumen: los tres bloqueos abiertos (19 a 21) y las dos recomendaciones (22 y 23) de la revisión anterior, y J1, J2, J3 y T19–T23 de `production/informes/decisiones/2026-11-29-revisiones-y-prototipos.md`, están aplicados y son coherentes entre reglas, fórmulas, casos y pruebas:
- T19 (identidad *u*, *x*, proceso, *k*): regla 6, F5a, CA-115. T20 (recalcular `G(u)` al cubrir): regla 10, F7 (rango), caso 30, CA-116. T21 (candidatos en campamento y construcción): regla 29, F5a, CA-117. T22 (marca con el colono; *n* = `concedidos_proceso`): regla 13, CA-118. T23 (`pedido_gen` con `cap_rest`, rondas, obra y acarreo): F7, CA-119.
- J1 (jornada por zona urbana): reglas 35 y caso 42. J2 (sin límites; 09:00–18:30 por defecto, 8 h de trabajo con la comida de 1,5 h): reglas 15 y 35, casos 46 a 48, Parámetros, CA-111 y CA-113. J3 (estrena la jornada nueva el mismo día): regla 21 (paso 5b), regla 35, caso 42, CA-109 y CA-112. Era el desacuerdo de la revisión anterior; queda resuelto como pedía el systems-designer.
- Coherencia con lo aprobado: `necesidades` ya tiene la jornada por defecto 09:00–18:30 (`jornada_defecto_inicio/fin`) y J2/J3 en la regla 5b.

Arreglado de una sola lectura: formato de las decisiones 19 a 23 (negrita sin cerrar) y encabezado «Decisiones pendientes…» → «Decisiones de la primera revisión…».

Menores (no bloquean):
- [MENOR, propuesta a `colonos/necesidades`, modo admin] Su regla 5b (línea del «Qué puesto manda») y su pregunta 19 aún describen la opción (c) (jornada del edificio asignado a la explotación) frente a J1; su tabla de franjas por defecto sigue en 07:30–12:00 y 13:30–17:00 (horario de colonos sin puesto: trabajo lo declara «cambia a la jornada por defecto» en la regla 35). Pasar por `/propagate-design-change`.
- [MENOR, heredado] Los puntos de la revisión anterior sobre pruebas.md sin criterio (caso 7, caso 44, regla 5, regla 29, razones `excluido` y `capacidad_cero`, regla 23) y los arneses de CA-37 y CA-31 siguen para `/qa-plan`; no cambian el diseño.
- [PROPUESTA a otros, heredada] Recolección y minería citan «zonas, FM5» y «borrador §Fórmulas…» donde corresponde F5a y F2 de trabajo.

Propuesta: aprobar `colonos/trabajo` (el usuario es quien pasa el estado a `aprobado`).

Huellas (git hash-object, tras los arreglos):
- docs/10-sistemas/colonos/trabajo/especificacion.md: 91721815dbf8002967c32a30a20aa59806cd58f8
- docs/10-sistemas/colonos/trabajo/pruebas.md: 4b669f5224d0e74522f7da59a189ed0dd80d798f
- docs/10-sistemas/colonos/necesidades/especificacion.md: 774ab732b0c8c31a27ebb2161eb12c4c88c6208d
- docs/10-sistemas/construccion/edificios/especificacion.md: 8583bb4e9af708b338f194e5668e06bd86543e9a

## Revisión — 2026-11-28 — Verdict: NEEDS REVISION
Modo: full ligera (sesión en paralelo `rev-trabajo`, sin usuario delante) · Tamaño: L · Especialistas: systems-designer, qa-tester
Bloqueos: 3 abiertos (preguntas 19 a 21) + 9 arreglados de una sola lectura · Recomendaciones: 2 abiertas (preguntas 22 y 23) + 7 aplicadas · Veredicto anterior resuelto: primera

Resumen: la especificación está completa (10/10 secciones obligatorias), su aritmética cuadra (F1, F2, F3, F6, F5a ejemplos 1 a 4, tabla de F7, F8) y respeta todas las decisiones del usuario. Le falta lo que hace falta para programarla sin adivinar: identidad estable de los puestos genéricos entre pasos, el orden entre F7 y la cobertura dentro de un paso y el reparto del campamento entre explotación y obras. La jornada se ha alineado con `colonos/necesidades` (regla 5b, aprobada). No se reabre ninguna decisión del usuario.

Hallazgos:
- [BLOQUEO] F5a, F5b; reglas 6, 13, 14; caso 16: los puestos genéricos no tienen identidad entre pasos (quién sigue en qué puesto al cambiar los recuentos, quién pasa a ocio, qué es el «mayor número de orden», qué se guarda). → Pregunta 19. [systems-designer]
- [BLOQUEO] Regla 21 (pasos 4 y 5), F7, caso 30: `G(u)` se calcula antes de que la regla 10 cubra puestos de proceso en el mismo paso; los ocupados pueden superar el aforo y el caso 30 no se cumple. → Pregunta 20. [systems-designer]
- [BLOQUEO] Regla 29 frente a F5a: el campamento gasta sus genéricos en explotación antes de que la cobertura vea las obras, contra «sin orden fijo». → Pregunta 21. [systems-designer]
- [BLOQUEO, arreglado] Regla 35, Parámetros, Interfaz: el modelo de jornada («jornadas permitidas» como listas de franjas) no era el de necesidades 5b aprobada (inicio + duración, `jornada_inicio_min/max`, `jornada_duracion_min/max_h`, franjas derivadas). Alineado; la convención de pruebas, CA-35, CA-106 y CA-107 también. [systems-designer, revisión]
- [BLOQUEO, arreglado] Caso 42 contradecía las reglas 11, 21 y 35 (el cambio voluntario de las 00:00 estrenaba la jornada nueva ese mismo día). Corregido a «al día siguiente», con el CA-109 nuevo. **Desacuerdo:** el systems-designer prefería mover el paso (0) detrás del (5) para que la estrene ese día; el qa-tester y la revisión, corregir el caso 42 (tres reglas frente a una). Se aplicó lo segundo; el usuario puede pedir lo contrario.
- [BLOQUEO, arreglado] F5b, ejemplo «el segundo con demanda 1»: decía «1 y 5»; es «5 y 1». [revisión, systems-designer]
- [BLOQUEO, arreglado] pruebas: CA-28 (con 5 puestos, `cortar` 3 y `talar` 2), CA-99 (`G(u)` = 9, no 8), CA-69 (variante de nivel alto: *x1* = A 4 + B 6), CA-33 (faltaban Destreza y los factores de atributos), CA-05 (con un solo puesto, la razón del segundo es `sin_vacantes`: dos puestos), CA-10 y CA-45 (valores redondeados frente a ± 1e-9: 1/60 y 4/60), CA-78 (fijados como genéricos). [qa-tester]
- [RECOMENDADO] Regla 13, F6: aprendices con un *n* que cambia cada paso; qué *n* en un edificio; si exige `idoneidad_minima`. → Pregunta 22. [systems-designer]
- [RECOMENDADO] F7: `pedido_gen` cuenta entera la capacidad compartida, no usa `cap_rest` y vale 0 en construcción y logística. → Pregunta 23. [systems-designer]
- [RECOMENDADO, aplicado] Regla 11 y F4: el cambio voluntario exige `idoneidad_minima` en el destino (regla 9); CA-110 nuevo. [systems-designer]
- [RECOMENDADO, aplicado] F5a, ejemplo 3: el cupo saca de las rondas el par (*u*, *x*), no la zona *x* entera (regla 33). [systems-designer]
- [RECOMENDADO, aplicado] Fantasía, «La primera caseta»: la zona de tala no pasa sola a la caseta (las zonas de explotación se asignan siempre a mano, decisión 12). [systems-designer]
- [RECOMENDADO, aplicado] Regla 7, F2, Dependencias: el contrato con ciclo de vida usa su `capacidad_laboral` (0 en la infancia, 0,7 de 14 a 17 años); el provisional decía «16 años o más». [revisión]
- [RECOMENDADO, aplicado] F7: se dice que `G(u)` no depende de `pedido_gen` (plazas sin destino sin explotaciones). [systems-designer]
- [RECOMENDADO, aplicado] Dependencias: `partida/inicio-y-fin` no tiene especificación (decía «borrador»). [revisión]
- [RECOMENDADO, aplicado] CA-36 y CA-91 con cifras. [qa-tester]
- [RECOMENDADO] pruebas: CA-37 necesita un arnés de transporte con retraso configurable; CA-31 necesita desuso real (arnés de atributos) y un puesto vacante concreto; CA-54 debe decir a quién está asignada la zona de tala; CA-23 y CA-73 con cifras; CA-02 con `peso_principal` < `peso_secundario` y `modificador_max` < 1. Sin criterio: caso 7, caso 44, regla 5 (genéricos de construcción), regla 29 (plaza de constructor por menor ID), aprendiz fuera del cambio voluntario (F4), razones `excluido` y `capacidad_cero`, rechazo de la jornada de un colono suelto (regla 23). [qa-tester]
- [DIVERGENCIA CONOCIDA, no bloqueo] Jornada de los genéricos: pregunta 18 de trabajo (recomendada: la de la zona urbana) frente a la 19 de necesidades (escribe la del edificio asignado a la explotación). Máximo de jornada: 8 h aquí frente a 10 h en necesidades.
- [PROPUESTA a otros] Recolección (regla 2) y minería (regla 11) atribuyen el reparto de genéricos entre zonas de explotación a «zonas, FM5»: es F5a de trabajo. Recolección (regla 7) cita «borrador §Fórmulas de eficiencia» y minería (regla 8) «trabajo, F3» para `f_herramienta`: es F2. Edificios aún no declara la jornada configurable por edificio que trabajo lee (O12; ocio, requisito 14).

Huellas (git hash-object, tras los arreglos):
- docs/10-sistemas/colonos/trabajo/especificacion.md: 2d1cc88c46fc74cb5362616973ba0d4dec19a09d
- docs/10-sistemas/colonos/trabajo/pruebas.md: b04d1b8168c9420b66bd276bdf5f5fd389731874
- docs/10-sistemas/colonos/necesidades/especificacion.md: d65bbd0cb65884617d43061c2f4f9576e14dc42a
- docs/10-sistemas/produccion/zonas/especificacion.md: a2c3651f7872f74ca5f416f969569bc353374b06
- docs/10-sistemas/produccion/zonas/propuesta-modelo-de-trabajo.md: 6c3dfb3aa8d25130c9b1014b7c3a187404838588
- docs/10-sistemas/construccion/obras/especificacion.md: 460d9e5f24c7ce2480f5e81bef0ddca3962494e3
- docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md: 8a2d2857482d4bc4633567cff7c3b807811e9595
- docs/10-sistemas/partida/tiempo/especificacion.md: a682ad0526be14e33560767e484e01950135d8e8
- docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md: 795e5ce30a632aaa030e03e0134f6643ecfa44c7
- docs/10-sistemas/colonos/ocio/especificacion.md: dc833fd6bea039fafa3d7ab2fea88bada6ef5a57
- docs/10-sistemas/produccion/recoleccion/especificacion.md: 1428c690e2733b8b249a3b37fd58178d17abc577
- docs/10-sistemas/produccion/mineria/especificacion.md: c7e9d1b3fe1ac1ca8c70e4e3004107d78f335653
- docs/10-sistemas/construccion/edificios/especificacion.md: 0f5b226b80904c69396908f9b7828b225a7c1a96
- docs/00-vision/pilares.md: 63d7fb265adb3a3a60249ef0ec4602b4b7f34861
- docs/00-vision/descripcion-del-juego.md: 8f4f9faeebf6072be14a9f89ae3b1ea5ba06faad
- .claude/skills/design-review/SKILL.md: 39db36cb7a28ef2f2ba97db7f7cdae5c9bfd93ca

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones

Aplicadas las propuestas 3 y 11 del panel del colono:
1. Requisitos de interfaz: «fijar aquí» pasa a «Fijar a…» con selector de destinos (sin modo nuevo de clic en el mapa).
2. Regla 17: motivo de asignación, razón sin puesto y validez de destinos (con causa) publicados como cadenas traducibles; cadencia (`diaria`/`paso`) de cada dato que lee el panel declarada en `data/` (sin valores propuestos). Criterio nuevo CA-121.
