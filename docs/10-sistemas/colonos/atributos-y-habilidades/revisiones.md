---
titulo: Registro de revisiones — Atributos y habilidades
sistema: colonos/atributos-y-habilidades
estado: borrador
fecha: 2026-11-26
relacionados: [./especificacion.md, ./pruebas.md]
---

# Registro de revisiones — Atributos y habilidades

## Cambio admin (2026-11-30): propagación de procesos y subproductos
Fuente: `produccion/procesos-y-subproductos`, propuesta 5. `estado: aprobado` se mantiene. La lista de categorías está en la regla 8 (la propuesta decía «regla 3»): Artesanía existe en el MVP, con Fuerza en `trocear_madera` (Resistencia secundaria) y Resistencia en `compostar`. Prueba: CA-74. `[PREGUNTA: aplicada la recomendada — la habilidad de Artesanía crece por horas del proceso en curso, como Logística; confirmar con colonos/trabajo]`.

## Cambio admin (2026-11-30): propagación de cultivos/transporte
Fuentes: `logistica/transporte` (regla 2) y `agricultura/cultivos` (propuesta 6). `estado: aprobado` se mantiene. Logística (referencia Resistencia) y Agricultura ya estaban en la lista de categorías del MVP y en `categorias_habilidad`: se anota que ambas sistemas las confirman, sin categoría nueva.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Fuente: `partida/tiempo/propuesta-tiempo-observable.md`. Sin cambio de reglas ni de cifras: confirmado que la práctica ya escala por `factor_calendario` (F6) y que no se escala dos veces (las horas efectivas × k de trabajo no entran aquí; nota en F6). `estado: aprobado` se mantiene.

## Cambio aprobado por el usuario (2026-11-29): categoría Minería y orden de la fase 3
Regla 8: Minería pasa al MVP (atributos Fuerza y Resistencia; propuesta de `produccion/mineria`). Pregunta 3 y regla 12: orden trabajo → atributos → ciclo de vida → necesidades; innatos del recién nacido al aplicarse `nacer`; horas del día de quien muere, descartadas (propuestas de ciclo de vida y trabajo).

## Cambio aprobado por el usuario (2026-11-27): modelo de zonas urbanas, explotación y trabajadores
Aplicado por la sesión auxiliar de la principal (modo admin); `estado: aprobado` se mantiene. Con la pregunta 19 (a) de la propuesta (dominio y categoría separados), solo una nota en la regla 8: los dominios de `produccion/zonas` agrupan procesos y no son categorías. Sin cambios en fórmulas, parámetros ni `pruebas.md`.

## Cambio aprobado por el usuario (2026-11-28): jornada configurable por edificio
Aplicado por una sesión auxiliar de la principal (modo admin); `estado: aprobado` se mantiene. Solo notas de texto (caso 17 y tabla de dependencias con `colonos/necesidades`): la jornada de referencia sigue siendo la por defecto y la práctica cuenta horas trabajadas (F6), de modo que una jornada propia más corta o más larga da menos o más práctica. Sin cambios en fórmulas, parámetros ni `pruebas.md`.

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: M · Especialistas: systems-designer, qa-tester, ai-programmer, ux-designer; creative-director (síntesis)
Bloqueos: 9 · Recomendaciones: ~30 · Veredicto anterior resuelto: primera
Resumen: Estructura completa y coherente con `partida/tiempo`. Fallaban afirmaciones que las propias fórmulas desmienten (regla 9, freno de la herencia, estados), cinco criterios que no se podían comprobar, y una fantasía (oficio, relevo, visibilidad) que dependía de trabajo y de otros sistemas sin pedírselo. Revisada en la misma sesión con las decisiones del usuario (todas las recomendadas); queda pendiente una re-revisión.
Hallazgos:
- [BLOQUEO] Regla 9: «maestro solo desde joven» es falso con F4 (80/80 desde los 30 llega a 93,6). → Reescrita: camino normal, no exclusivo.
- [BLOQUEO] Estados: faltaba Sin trabajar → Fallecido; «el declive no le toca» era falso; el Fallecido no congelaba la edad. → Corregido; edad al morir en F1.
- [BLOQUEO] F1: tramo leve sin suelo (factor negativo y discontinuo con parámetros en rango). → Suelo `factor_edad_min` en los dos tramos.
- [BLOQUEO] F3: el freno no se cumplía en los extremos (innato medio 91). → Validación h × f ≤ 0,25, `heredabilidad` hasta 0,8 y freno con G(innato).
- [BLOQUEO] F4: calibración con el principal fijo, presentada como real. → Columnas «fijos» y «real».
- [BLOQUEO] pruebas.md: CA-09, CA-16, CA-24, CA-25 y CA-29 no se podían comprobar. → Reescritos con cifras; CA-29 aplazado con la [PREGUNTA 1].
- [BLOQUEO] Requisitos a `colonos/trabajo` (habilidad en la asignación, estabilidad, sin rotación degenerada, puesto y motivo; aprendices como [PREGUNTA 4]). → Nueva subsección «Requisitos para otros sistemas».
- [BLOQUEO] Efectos visibles solo descritos, sin dueño de la Velocidad efectiva. → Requisitos 6 a 8 y [PREGUNTA 5].
- [BLOQUEO] [PREGUNTA] 1–3 abiertas. → Aplazadas de forma explícita por el usuario.
- [RECOMENDADO] F3: herencia poco visible en una familia (correlación 0,25). → h 0,7, σ 13, f 0,3 (decisión del usuario).
- [RECOMENDADO] F7: oficio previo sin ganancia de atributo. → Ganancia de la vida previa en el atributo de referencia (decisión del usuario).
- [RECOMENDADO] Interfaz: tendencia ↑/↓ con ventana indefinida. → Texto «Practicando / Sin practicar desde hace N días» (decisión del usuario); desglose que suma lo mostrado; estados vacíos; accesibilidad.
- [RECOMENDADO] Paso diario: foto del día para todos los Δ; horas entregadas por trabajo por (categoría, principal, secundario). → Aplicado.
- [RECOMENDADO] Arquitectura: azar por clave, desuso en forma cerrada, valor efectivo constante en el día. → En «Pendiente de arquitectura».
- [RECOMENDADO] pruebas.md: 19 criterios nuevos (CA-38 a CA-56) y tolerancias.
- [RECOMENDADO] Interfaz: vista agregada por oficio y fallecidos consultables. → [PREGUNTA 6] para la especificación de interfaz.
Huellas (git hash-object, versiones revisadas):
- docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md: 9b4d76e757c4f73ab26927cfb0af4934f3cb3a28
- docs/10-sistemas/colonos/atributos-y-habilidades/pruebas.md: 6fa632327ffd9d14a33c0553aace8ef025a14802
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- docs/10-sistemas/partida/tiempo/especificacion.md: 3fb1d64a5000bbc0dced6467b8265f3c2172e702
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Cambios de la sesión principal — 2026-11-26
- [PREGUNTA 6]: cita a `interfaz/capas-de-informacion` como dueña del panel y de la lista de colonos (decisión del usuario).
- [PREGUNTA 5] resuelta por el usuario: el desplazamiento de colonos es de un subsistema nuevo, `colonos/transporte`, que lee la Velocidad efectiva (requisito 7). Actualizados Interacción, Requisitos para otros sistemas, Dependencias y la respuesta visual.

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: M · Especialistas: systems-designer, qa-tester, ai-programmer, ux-designer; creative-director (síntesis)
Bloqueos: 2 · Recomendaciones: 11 (con decisión) + ~35 correcciones de una sola lectura · Veredicto anterior resuelto: sí (los 9 bloqueos)
Resumen: Segunda revisión independiente, en una sesión en paralelo sin ventana. Las reglas y las fórmulas F1–F8 se sostienen: todas las cifras de la especificación y de los CA se recalcularon y cuadran, salvo cuatro redondeos de ejemplos. Los dos bloqueos están en lo que ve el jugador: el desglose del panel no suma lo que se muestra, y el oficio previo de los colonos iniciales no se ve. Las correcciones con una sola lectura se aplicaron (abajo); lo que exige elegir queda para el usuario en la sesión principal. Las PREGUNTAS 1–3 siguen aplazadas y no bloquean.
Hallazgos:
- [BLOQUEO] Requisitos de interfaz (desglose): «siempre suma el valor que se muestra» es falso con su propio ejemplo (55 + 15 − 15 = 55, se muestra 54; el efecto real es 15,4) y con innato y ganancia con decimales. Falta fijar el redondeo de cada término. [ux, ai, systems, qa] → decisión pendiente.
- [BLOQUEO] Colonos iniciales e interfaz: tienen habilidad de oficio previo (regla 13, F7) pero ningún último día de práctica; el panel solo muestra habilidades «practicadas alguna vez» y «Aún no ha trabajado» las ocultaría. Los doce paneles del primer minuto quedan sin definir (pilar 5). [ux, ai, systems; creative-director discrepa en la opción] → decisión pendiente.
- [RECOMENDADO] Interfaz: unidad de «N días» (de juego o naturales) y si el día siguiente a la práctica cuenta como 0 o 1. [ux, systems, ai] → decisión.
- [RECOMENDADO] Interfaz: «Practicando» solo mira el último día cerrado; un colono visto trabajando hoy puede leer «Sin practicar desde hace 1 día». [ux] → decisión.
- [RECOMENDADO] Pendiente de arquitectura 3: la propuesta de «valor efectivo constante durante el día» contradice la regla 12 y F1 («al leer») y cambia el hash: es diseño, no arquitectura. [ai] → decisión.
- [RECOMENDADO] Pendiente de arquitectura 4: el desuso en forma cerrada no ahorra nada que importe y trae dos versiones de F5. [ai, creative-director] → decisión (retirarlo).
- [RECOMENDADO] Requisito 2 a trabajo: «umbral o tiempo mínimo» con «o» permite cambiar por mejoras mínimas; «una vez al día» deja vacía la plaza de un maestro que muere. [ai] → decisión.
- [RECOMENDADO] Requisito 1 a trabajo: sin cifras comprobables. [ai] → decisión (usar el ejemplo de F1).
- [RECOMENDADO] Regla 13: «categorías del MVP» no funciona con mods; y no se dice cómo se reparten los oficios previos (cuántos y cuáles). [ai, creative-director] → decisión.
- [RECOMENDADO] Fantasía «una hija hereda de su madre»: depende de ver a los padres, también fallecidos. [ux; creative-director discrepa del dueño] → decisión.
- [RECOMENDADO] Bucle «el maestro conserva el puesto y mejora más»: no está nombrado; su freno es de trabajo y de la PREGUNTA 4. [systems] → decisión.
- [RECOMENDADO] PREGUNTA 3: faltan subcasos (quién escribe los innatos del recién nacido dentro de la fase 3; horas de quien muere antes del cierre; cuándo se ponen a cero las horas y orden con la asignación). [ai] → anotarlos sin decidir, en la sesión principal con el resto.
- [RECOMENDADO] Interfaz: el requisito 5 mezcla el dato (trabajo) con dónde se muestra; requisitos 6 y 7 sin umbral; CA-36 prueba un panel de zona sin dueño nombrado; CA-35 sin colonos de prueba fijos. [ux] → se cierran con las decisiones de interfaz.
- [MENOR] Caso 7: «orden estable de ID» es detalle de implementación. [ai] Sin tocar.
Correcciones aplicadas en esta revisión (una sola lectura, sin cambio de diseño; commit 07e0dad):
- Regla 10: «un día natural sin práctica» → cada día de juego sin práctica resta la tasa por cada día natural que suma (como ya calcula F5).
- Estados de la habilidad: «En desuso» y «En el suelo» definidos con `suelo_desuso`, sin círculo (lo que ya hace F5).
- Interacción y Dependencias: el guardado lista también la edad al morir y las listas de atributos y categorías (como en «Qué depende de él»); el panel y la lista son de `interfaz/capas-de-informacion` (decisión del usuario ya tomada); 📌 de interfaz reescrito, ya no contradice la PREGUNTA 6.
- F2: el innato 10 llega a 46,5 (no 46). F3: el peor caso de la validación es 77,8 con c → 1 (unos 70 con tasa 6 y el tramo de 16 a 30). F4: Δ máximo «con 15 días por estación»; columna «real» = «con jornada completa todos los días»; fila D (de 30 a 60: 76,7 y 81,3), que cita la regla 9; C pierde unos 0,2 (no 0,3); primer año unos 8,3 (no 8,7). F5 y F6: máximo 9,13125. F6: quitado «en el que la jornada cabe entera» (falso con inicio a las 10:00).
- F7: `factor_inteligencia` con el innato de Inteligencia, por la misma razón que ya da para el atributo de referencia.
- Casos 8 («con el valor propuesto, nunca es 0»), 17 («por ejemplo, 12 h frente a 8 h») y 19 (la clave incluye el ID del colono).
- Desglose: «tope» → «mínimo» (el clamp solo actúa por abajo); también con el foco del teclado.
- Pendiente de arquitectura 1: funciones de las normales y cifra de resolución (≤ 1e-7; `float` de 32 bits no basta).
- pruebas.md: convención del arnés y de las dependencias; CA-02 reformulado; CA-07 sin «estado» guardado; CA-13 con 10.000 individuos (con 1.000 fallaba con una semilla de cada cuatro); CA-23 y CA-39 con cifras; CA-31 por parámetro; CA-48 con arnés; CA-50 con el clamp por abajo; CA-51 con tolerancia; CA-54 ± 0,3; nuevos CA-57 (F2 y F4 con declive), CA-58 (Fallecido a su edad), CA-59 (caso 19 con Fallecido), CA-60 (F7 con dos oficios y con ninguno), CA-61 (fronteras aceptadas), CA-62 (clamp de F8) y CA-63 (vista de lista).
Huellas (git hash-object, versiones revisadas, antes de las correcciones):
- docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md: b5116e052b3d3100f03ad471f3e41d8190296dad
- docs/10-sistemas/colonos/atributos-y-habilidades/pruebas.md: 4997c5207c8a79175905a0eddb910659fb691de2
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- docs/10-sistemas/partida/tiempo/especificacion.md: e6010dc8060d3635a2945af981c94d0704425e78
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29
Huellas tras las correcciones:
- docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md: 82540471eb7a9c7c22f323195a20a64a9ff1ae6f
- docs/10-sistemas/colonos/atributos-y-habilidades/pruebas.md: 01e8e4d3eba0000518bdeb19c97bcf90cad2e4bf

## Decisiones del usuario aplicadas — 2026-11-26 (tras la segunda revisión)
Sesión aplicar-rev2, sin ventana. El usuario eligió la opción recomendada en las once decisiones, con los desempates del creative-director en la 2, la 9 y la 10. El estado no cambia.
- **1 Desglose en partes enteras:** innato ⌊i⌋, práctica ⌊i + g⌋ − ⌊i⌋ y la edad por diferencia; el ejemplo queda en «−16» (Requisitos de interfaz). CA-35, CA-64.
- **2 Oficio previo en el panel:** «Oficio previo» hasta la primera práctica y «Oficio previo · sin practicar desde hace N días» si sigue sin practicar; el último día de práctica queda vacío hasta entonces. CA-66.
- **3 N en días de juego:** días cerrados sin horas desde el último día con práctica; desde un año, «desde ‹estación› del año A». CA-65.
- **4 «Practicando»** incluye las horas de hoy, que da trabajo (requisito 10, nuevo). CA-65.
- **5 Valor efectivo al leer:** se quita la propuesta de fijarlo durante el día (regla 12; Pendiente de arquitectura 3). CA-68.
- **6 Desuso en forma cerrada retirado:** F5 diaria es la única forma; el último día de práctica solo sirve para la vista (Pendiente de arquitectura 4; Datos que lee la vista).
- **7 Requisito 2:** umbral **y** tiempo mínimo, salvo los cambios forzados; una vez al día solo para los voluntarios; cubrir una plaza vacía es inmediato. CA-69 (pendiente de trabajo).
- **8 Requisito 1 con cifras:** el ejemplo de F1 (60 años, habilidad 80 y Fuerza 54,6 frente a 20 años, habilidad 0 y Fuerza 50). CA-69.
- **9 Oficio previo con mods:** marca `oficio_previo` por categoría en `data/` (las seis del MVP, sí); reparto uniforme en cuántos y en cuáles, sin repetir; la validación cuenta solo las marcadas (regla 13, F7, Parámetros). CA-48, CA-52, CA-67.
- **10 Ver a los padres:** requisito 9 para `colonos/ciclo-de-vida`, no de este panel.
- **11 Bucle del maestro:** nombrado como intencionado, con el freno en trabajo y la PREGUNTA 4 (caso 20 nuevo; los casos 20 y 21 pasan a 21 y 22).
- **PREGUNTA 3:** anotados sus tres subcasos sin decidirlos (regla 12 y Preguntas abiertas).
- Sin aplicar (no estaban entre las decisiones): la entrada [RECOMENDADO] de interfaz de la segunda revisión (requisito 5, umbrales de los requisitos 6 y 7, dueño del panel de zona y colonos de prueba fijos de CA-35).

## Cierre de pendientes — 2026-11-26
Sesión principal, modo admin, sin ventana. El usuario eligió la opción recomendada. El estado no cambia.
- **Lecturas confirmadas:** el oficio previo cuenta su «desde ‹estación› del año A» desde el inicio de la partida; «Practicando» vale también con horas el último día cerrado aunque hoy aún no haya ninguna (Requisitos de interfaz, Preguntas abiertas).
- **[RECOMENDADO] de interfaz de la segunda revisión, aplicado:**
  - Requisito 5: separa el dato (trabajo expone puesto y motivo) de dónde se muestra (`interfaz/capas-de-informacion`).
  - Requisitos 6 y 7: el umbral perceptible lo fija en su `data/` el sistema dueño y se comprueba por captura con revisión del usuario.
  - CA-35: tres colonos de prueba fijos (A, B y C) con cifras, que cubren además las dos lecturas confirmadas.
  - Dueño del panel de zona: exige una elección nueva (`interfaz/capas-de-informacion` o `produccion/zonas`); queda como **[PREGUNTA 7]** y CA-36, pendiente de ese dueño.
- Preguntas abiertas en la especificación: 6 (1 a 3 aplazadas a otros sistemas; 4, 6 y 7 de otras especificaciones).

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: M · Especialistas: systems-designer, qa-tester, ai-programmer, ux-designer; creative-director (síntesis)
Bloqueos: 1 (con decisión) + 1 (corregido) · Recomendaciones: 2 decisiones que no bloquean + ~30 correcciones de una sola lectura · Veredicto anterior resuelto: sí (los dos bloqueos de la segunda; el del oficio previo, a medias)
Resumen: Tercera revisión independiente, en la sesión en paralelo atributos-rev3, sin ventana. Todas las cifras de F1–F8 y de los CA, incluidos CA-64 a CA-69, se recalcularon y cuadran; el desglose en partes enteras suma siempre lo mostrado y la edad sale siempre 0 o negativa. La dependencia aprobada `partida/tiempo` cambió (cuatro clases de procesos) sin chocar con este sistema. El bloqueo del oficio previo invisible volvía por el texto de los estados vacíos (corregido); queda una decisión que impide aprobar: cómo se reconoce un oficio previo con habilidad 0 (PREGUNTA 8). Según el creative-director, tras esa decisión puede pasar a APPROVED sin otra revisión completa.
Hallazgos:
- [BLOQUEO] Requisitos de interfaz: «Aún no ha trabajado» y «practicadas alguna vez» ocultaban el «Oficio previo» (colono B de CA-35). [ux, ai, systems] → corregido (ejecuta la decisión 2 de la segunda revisión).
- [BLOQUEO] Regla 13 e interfaz: un colono inicial de 16 años saca oficios previos con habilidad 0; el panel no puede distinguirlos y el guardado no lista los oficios previos. [systems, ai; el creative-director discrepa de la opción del ai-programmer] → decisión pendiente, PREGUNTA 8.
- [RECOMENDADO] Interfaz: estado de práctica de un Fallecido («Practicando» o un N que crece tras morir). [ux] → decisión pendiente, PREGUNTA 9 (no bloquea).
- [RECOMENDADO] Requisito 2: si una plaza vacía la pueden cubrir al momento colonos que ya tienen puesto (cascadas). [ai] → subcaso anotado en la PREGUNTA 2 (no bloquea; es de trabajo).
- [RECOMENDADO] Regla 13 «desde los 16 años» frente a F7 «desde `edad_aprendizaje_pleno_anios`». [systems recomendaba un parámetro nuevo; el creative-director, alinear la regla con la fórmula] → corregido como alineación (la fórmula manda); el parámetro nuevo queda como opción para el usuario.
- [MENOR] Desempate al ordenar la lista y si el filtro por rango usa el valor mostrado o el real. [ux; el creative-director propone valor real y después ID] → propuesta para `interfaz/capas-de-informacion`, sin tocar.
Correcciones aplicadas en esta revisión (una sola lectura, sin cambio de diseño; commit e0290c5):
- Requisitos de interfaz: habilidades «practicadas alguna vez o de oficio previo»; «Aún no ha trabajado» solo sin práctica ni oficio previo; textos de estado por clave de traducción con plurales; número, barra y desglose de una sola lectura; ejemplo de «mínimo» con edad negativa (3 / 0 / −2 / 1); efecto aceptado de las partes enteras cerca de un entero, anotado.
- Regla 12: edad de lectura por fase, citando tiempo (regla 5 y «Contador y fecha dentro del paso»); cuándo se escribe el último día de práctica (paso diario, categorías con horas > 0, fecha del anuncio).
- Regla 13: la vida previa cuenta desde `edad_aprendizaje_pleno_anios` (propuesta: 16), como ya calcula F7.
- Estados de la habilidad: «En el suelo» sin hueco (incluye el 0 de una categoría practicada, posible con `factor_aprendizaje_min` 0).
- Requisito 2: «inmediato» = sin esperar al recálculo diario; el paso lo fija trabajo dentro de la regla 12 de tiempo.
- F4: `tasa_habilidad_por_anio` definida con `factor_inteligencia` 1; rango general del factor de Inteligencia; «1,11 a los 10» con los valores propuestos. F7: `n_oficios` de mínimo a máximo; rango de I con los valores propuestos. Parámetros: `factor_edad_min` 1 anula las pendientes.
- Pendiente de arquitectura 2: sorteo de los oficios previos por clave y en orden fijo de ID. Pendiente de arquitectura 3: escala, Fallecidos que crecen sin límite y formato del último día de práctica.
- Preguntas abiertas: nuevas PREGUNTAS 8 y 9 y el subcaso de la PREGUNTA 2.
- pruebas.md: cabecera de pendientes completa (CA-29, 34, 35, 36, 56, 59); casos 20–21 y requisitos 3–9 en sus dueños; «justo por debajo» = ± 0,001 / ± 1; CA-16 con [30, 60) y con 80/80; CA-20 con la frontera 5; CA-35 con edad exacta, habilidades de A, color y claves; CA-48 inyecta el oficio; CA-54 con [30, 60); CA-61 con sus excepciones listadas; CA-63 sin empates y con atributo de mod; CA-64 con el caso 3 / 0 / −2 / 1; CA-65 y CA-66 con día y texto fijos y la escritura del último día; CA-68 con la edad al inicio del día; CA-69 sin «en el mismo paso» y con el cambio forzado; CA-70 nuevo (caso 22, soak de 100 años).
Huellas (git hash-object, versiones revisadas, antes de las correcciones):
- docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md: 6a57feed14710250970ae7f92bf7a5f700bbf682
- docs/10-sistemas/colonos/atributos-y-habilidades/pruebas.md: 5932c0f0522ce944eb6ec798474c2809c8a05ab9
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- docs/10-sistemas/partida/tiempo/especificacion.md: 8439c6ecb02b25e1537715617aa44e88e3e5d7b1
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29
Huellas tras las correcciones:
- docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md: 637432b0913d912036dd5fcc596266442ad4a21a
- docs/10-sistemas/colonos/atributos-y-habilidades/pruebas.md: 617dd9963495dfd97b6bd6514fba7a4e3429e904

## Decisiones del usuario aplicadas — 2026-11-26 (tras la tercera revisión)
Sesión aplicar-rev3. El usuario eligió la opción recomendada en todas las decisiones. El documento sigue en borrador y no cambia de estado.
- **Decisión 1 (PREGUNTA 8), opción (a).** Con `edad_aprendizaje_pleno_anios` (16) años o menos, un colono inicial no tiene oficio previo. Se valida `fraccion_jornada_vida_previa` > 0 y `suelo_desuso` > 0. «Oficio previo» es «habilidad mayor que 0 sin ningún día de práctica» y no se guarda ninguna lista. Aplicado en la regla 13, F7 (rango de I y de salida), Parámetros (validación y rangos), Requisitos de interfaz y pregunta 8, que pasa a «Resuelta (usuario, 2026-11-26)». CA-27 y CA-67 ajustados; CA-61 con las nuevas fronteras; CA-71 y CA-72 nuevos.
- **Decisión 2 (PREGUNTA 9), opción (a).** Un Fallecido no muestra estado de práctica, todo congelado a la muerte. Pregunta 9 «Resuelta»; CA-73 nuevo.
- **Decisión 3 (plaza vacía).** Solo colonos sin puesto la cubren al momento. Anotado en el requisito 2 para `colonos/trabajo` y en CA-69.
- **Decisión 4.** Aplicada ya: la vida previa cuenta desde `edad_aprendizaje_pleno_anios`; se deja constancia en la regla 13 y se cierra el subcaso en Preguntas abiertas.
- Preguntas abiertas en la especificación: 6 (1 a 4, 6 y 7, aplazadas o de otros sistemas); la 5, la 8 y la 9 están resueltas.
- No hay propagaciones a otros borradores. Propuestas para `interfaz/capas-de-informacion` (desempate de la lista y filtro por rango) siguen sin tocar.

## Revisión — 2026-11-26 — Verdict: APPROVED
Modo: lean (comprobación ligera por decisión del usuario) · Tamaño: M · Sesión atributos-rev4, sin ventana. Un solo revisor leyó especificación y pruebas completas; no se lanzaron especialistas, porque no quedaba nada que exigiera dominio o síntesis. El estado del documento no cambia: lo decide el usuario.
Bloqueos: 0 · Veredicto anterior resuelto: sí (los dos bloqueos de la tercera revisión)
Comprobado:
- **Bloqueo «oficio previo invisible» (colono B de CA-35):** resuelto. Los estados vacíos, «practicadas alguna vez o de oficio previo», «Aún no ha trabajado» (solo sin práctica ni oficio previo), CA-35, CA-66 y CA-72 dicen lo mismo.
- **Bloqueo «oficio previo con habilidad 0» (PREGUNTA 8, opción a):** resuelto y coherente en regla 13, F7 (I > 0 siempre que se evalúa; rango de salida), Parámetros (validación y rangos de `fraccion_jornada_vida_previa` y `suelo_desuso`), interfaz y CA-27, CA-61, CA-67, CA-71, CA-72. No queda ninguna lista de oficios previos guardada: la tabla de guardado no la pide.
- **Decisiones posteriores entre sí:** PREGUNTA 9 (Fallecido sin estado de práctica; CA-73), plaza vacía solo con colonos sin puesto (requisito 2; CA-69; subcaso de la PREGUNTA 2) y vida previa desde `edad_aprendizaje_pleno_anios` (regla 13 = F7) no se contradicen. Preguntas abiertas: 1 a 4, 6 y 7 aplazadas o de otros sistemas; 5, 8 y 9 resueltas.
- **Dependencia aprobada `partida/tiempo`:** las referencias (reglas 3, 4, 5 y 12, «Contador y fecha dentro del paso», `factor_calendario`, rango de `dias_por_estacion` 10–90) siguen existiendo y dicen lo mismo. Desde la tercera revisión solo cambió en tiempo una línea sobre avisos (cd20e08), que no afecta.
- **Cifras recalculadas, todas cuadran:** F1 (0,78; 54,6; −16; el «mínimo» 3 / 0 / −2 / 1), factor de edad de F2, calibración de F2 (70,3; 61,5; 46,5), día de F2 (0,0167) y de F4 (0,146), tabla de F4 (89,7; 61,2; 38,5; 76,7; 98,6; 93,6), F3 (58,47; D ≈ 15; d ≈ 7,5; 77,8 y ≈ 70), F5, F6, F7 (I = 18,67 y 21,2 máximo; 69,2; 44,5; 8,03; 4,2), F8, y CA-03, 05, 08, 14, 22, 24, 25, 28, 29, 35, 59, 65, 66, 67 y 70.
Hallazgos:
- [CORREGIDO, una lectura] CA-48 decía que cada colono inicial tiene 1 o 2 oficios previos, lo que contradice la regla 13 y CA-67/CA-72 (los de 16 años o menos no tienen ninguno). Ahora dice «cada uno de más de 16 años».
- [MENOR] El rango de `oficios_previos_min` admite 0: entonces un colono de más de 16 años puede salir sin oficio previo con la distribución uniforme (una probabilidad que CA-67 no prueba porque fija el mínimo en 1). Es coherente con la regla 13; solo conviene que la historia de generación de colonos lo trate como caso propio.
- [MENOR] La calibración «real» de F4 y CA-09 usan 70,3 y 61,4–61,5 («unos 61» en F2): diferencia de redondeo dentro de la tolerancia ± 0,5. Sin cambio.
- Para la historia correspondiente: ningún pendiente nuevo. Siguen abiertos, sin bloquear, los de otras especificaciones (trabajo, ciclo de vida, transporte, `interfaz/capas-de-informacion`).
Huellas (git hash-object, versiones revisadas, antes de la corrección de CA-48):
- docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md: 421d54d45bd512b3985397690b9bddce4186350a
- docs/10-sistemas/colonos/atributos-y-habilidades/pruebas.md: 651d60b826a2f08dc15f665bc36551c466ee045c
- docs/10-sistemas/partida/tiempo/especificacion.md: e659bacf6a0b0924a43d53bccce063f1c02e0de4

## Aprobación del usuario — 2026-11-26 (tras la comprobación ligera)
- La comprobación ligera dio APPROVED (sin bloqueos). El usuario aprueba la especificación (estado: aprobado). Su `pruebas.md` sigue en borrador, como en caminos y generación.
- Siguen abiertas, sin bloquear, las preguntas 1 a 4, 6 y 7: son de `colonos/ciclo-de-vida`, `colonos/trabajo` e `interfaz/capas-de-informacion`.
- Para la historia de generación de colonos: con `oficios_previos_min` en 0, un colono de más de 16 años puede salir sin oficio previo; CA-67 no lo prueba.
- Desde aquí, cualquier cambio pasa por `/propagate-design-change` y se aplica en modo admin.

## Cambio aprobado por el usuario (2026-11-27)
Sesión principal en modo admin, consecuencia de las decisiones del usuario («recomendadas en todas») sobre los borradores de `produccion/zonas` y `colonos/necesidades`. Sin /design-review; el estado sigue siendo aprobado.
- Pregunta 7 resuelta: el panel de zona es de `produccion/zonas`; `interfaz/capas-de-informacion` solo lo presenta. CA-36 depende ahora de zonas.
- Dependencia con `colonos/necesidades` confirmada: la jornada vigente (8 h) es igual a `jornada_referencia_h`.
- Por qué: zonas y necesidades lo definen así en sus borradores y el usuario aprobó las opciones recomendadas.

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones

Aplicadas las propuestas 5 y 11 del panel del colono: pregunta 6 cerrada (vista por oficio aplazada a Alpha; fallecidos consultables en la lista con habilidades congeladas); textos traducibles y cadencia en `data/`. Criterio nuevo CA-75.
