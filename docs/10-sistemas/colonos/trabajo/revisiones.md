---
titulo: Revisiones — Trabajo
sistema: colonos/trabajo
estado: borrador
fecha: 2026-11-28
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Trabajo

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
