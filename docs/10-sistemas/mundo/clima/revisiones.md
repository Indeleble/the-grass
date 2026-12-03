---
titulo: Registro de revisiones — Clima
sistema: mundo/clima
estado: borrador
fecha: 2026-11-26
relacionados:
  - ./especificacion.md
  - ./pruebas.md
---

# Registro de revisiones — Clima

## Cambio admin (2026-12-03): ADR-0022, ADR-0023 y confirmaciones
Fuente: «Propagaciones» y «Decisión del usuario» de ADR-0023 (aprobado el 2026-12-03). Modo admin; `estado` sin cambios.
- Foto por celda de microclima de 8 m (el usuario quiere valorar más adelante 4 o 2 m); H media de la celda; agua visible del último paso diario diferido; discos y nivel de trozos con tolerancia de 0,5 m; viento a la altura de un rotor fuera hasta energía; foto guardada y en el hash.
- Tormentas: duración en minutos enteros, inicio sorteado dentro del día (propósito `clima.tormenta_inicio`), hietograma uniforme con pesos en `data/`, lluvia entregada por paso.
- Parámetros nuevos `lado_microclima_celdas` y `hietograma_pesos`. «Pendiente de arquitectura» actualizado.
- Pruebas: convención de celda; CA-28, CA-31, CA-45, CA-55, CA-56, CA-62, CA-63, CA-64 y CA-65 corregidos; nuevos CA-79 a CA-85.

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION (corregida en la misma sesión)
Modo: full · Tamaño: L · Especialistas: world-builder, systems-designer, qa-tester; síntesis del creative-director
Bloqueos: 5 · Recomendaciones: 14 · Veredicto anterior resuelto: primera
Resumen: las decisiones del usuario son coherentes con los pilares, pero había fallos de ejecución. La umbría casi no existía con pendientes naturales, la cota de referencia cambiaba al terraformar, la anomalía del día 1 no se recortaba, CA-10 usaba datos inválidos y varios criterios no eran deterministas. El usuario resolvió las 5 suposiciones provisionales y 7 decisiones más (todas las recomendadas), y la sesión clima-rev aplicó las correcciones. Las propagaciones a tiempo e hidrología ya estaban hechas en `main`.
Hallazgos:
- [BLOQUEO] F6/F7: sol = sin(pendiente) con pendientes naturales ≤ 20° da ±1 °C como mucho; la umbría (D24) casi no existe. → Normalizado con `pendiente_solana_ref_grados` y `a_sol_c` por estación.
- [BLOQUEO] Regla 1: la cota de referencia cambiaba si se terraformaba el rellano. → Fija al terminar la generación y guardada.
- [BLOQUEO] F4: A(1) sin recorte. → Se recorta; validación `anomalia_max_c` ≥ 2σ.
- [BLOQUEO] Regla 15 frente a la regla 12 de tiempo, y factor de lluvia frente a la regla 4 de hidrología. → Ya propagado en `main` (2026-11-26); queda la recalibración de hidrología en el spike R-04.
- [BLOQUEO] pruebas.md: CA-10 con D = 10 y 7 tormentas (los datos no validan); criterios estadísticos sin semilla; sorteos no inyectables. → Condiciones comunes y criterios reescritos.
- [RECOMENDADO] Las 5 suposiciones, resueltas por el usuario: cota de referencia fija; humedad de tormenta por estación; Helada y Calor como dos marcas; tormentas si y solo si hay lluvia; medias del borde (cobertura y agua solo en el mapa, cota media con reflejo impar).
- [RECOMENDADO] Hondonada a dos escalas (llanos de fondo de valle); día de tormenta sin inversión y con la máxima más baja; el suelo desnudo enfría la noche; tope del viento local; viento del rotor sin abrigo; cultivos en la cobertura según su fase; el tiempo del día como muestra por día de juego.
- [RECOMENDADO] Correcciones sin decisión: dirección mod 360; rangos de F3; F2 con N = 0; N ≤ ⌊D/2⌋; frase falsa de Estados; humedad de tormenta ≥ la de la estación.
- [RECOMENDADO] Pendiente: citar con enlace las fuentes de los valores (interior de Murcia y Almería).
- Nota: el usuario eligió el «espejo» para la cota media del borde. La sesión lo especificó como reflejo impar, porque un espejo simple dobla en V una ladera que baja al borde y crea la hondonada falsa que se quería evitar.
Huellas (git hash-object, tras las correcciones; tiempo e hidrología, de la rama sesion/clima-rev, anterior a su propagación en `main`):
- docs/10-sistemas/mundo/clima/especificacion.md: 933166aae8448ff8b8b5bfae7e353f92329787b6
- docs/10-sistemas/mundo/clima/pruebas.md: d09e14c0a91cb643b203e2afd7146dc5afabccce
- docs/10-sistemas/partida/tiempo/especificacion.md: 3fb1d64a5000bbc0dced6467b8265f3c2172e702
- docs/10-sistemas/agua/hidrologia/especificacion.md: be90f242adeb94baa1f7ed68ba9e7aea0ab3d0a4
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 84dc1536e01c93fd22e20ec650256147c35e4299
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION (segunda revisión, sesión clima-rev2, sin el usuario)
Modo: full · Tamaño: L · Especialistas: systems-designer, qa-tester, world-builder, ux-designer; síntesis del creative-director
Bloqueos: 4 · Recomendaciones: 24 · Veredicto anterior resuelto: sí (los 5 bloqueos de la primera revisión están corregidos)
Resumen: el diseño respeta los pilares y todas las decisiones del usuario. Las cuentas de F1 a F9 y de todos los ejemplos y criterios cuadran, la validación de amplitud de F7 es correcta y los valores compartidos con hidrología coinciden. Fallan tres criterios imposibles (CA-05, CA-38 con CA-48, y CA-50) y dos contratos que las otras especificaciones no recogen: el día cubierto (ciclo de luz) y la «muestra por día de juego» (tiempo, regla 4). La sesión corrigió solo lo que tenía una lectura única; lo que exige elegir queda para el usuario en la sesión principal.
Hallazgos:
- [BLOQUEO] pruebas, CA-05: falso con p = 0,5; un año no forzado con tope 1 puede forzarse con tope 4. → Corregido (años no forzados en ninguna de las dos secuencias).
- [BLOQUEO] pruebas, CA-38 y CA-48: aceptan p_s + p_h = 1 y p_s = 1, imposibles con los rangos 0–0,5 y 0–0,4; además «umbral_helada = umbral_calor» y «t_max = t_min» no violan una sola restricción. → CA-48 corregido (función pura); CA-38 pendiente de decisión (corregir el criterio o separar rango válido y rango seguro).
- [BLOQUEO] pruebas, CA-50: imposible (N tormentas de al menos una unidad no suman menos de N unidades). → Pendiente de decisión.
- [BLOQUEO] Requisitos visuales (día cubierto) y regla 6 (clase de proceso): ciclo de luz no recoge el día cubierto, y tiempo (aprobado) solo tiene tres clases de proceso. → Pendiente de decisión y propagación.
- [RECOMENDADO] Contradicción en F6 y CA-31 («cuándo» al ADR) frente al caso límite (la foto siguiente). → Corregido: la foto siguiente lo refleja; el ADR decide cómo.
- [RECOMENDADO] Regla 17: «ninguna capa lo deja intuir» choca con el caudal visible. → Corregido: no se muestra ni se deduce; sus efectos presentes sí se ven.
- [RECOMENDADO] CA-18 frágil (H sin fijar), CA-21 (cresta sin tpi_valle), CA-46 (agua sin aislar), CA-51 (D = 10 no valida), CA-32 y CA-33 («se ven» las tormentas futuras), CA-36 (se guarda entre pasos), CA-35 sin duración, CA-39 a 2,5σ, CA-07 sin el resto discreto, CA-15 con datos inválidos. → Corregidos.
- [RECOMENDADO] Pendientes de decisión: variación física de ±10 °C no escrita (los rangos permiten +12/−18); `b_desnudo_c` actúa el día de tormenta; validar `pendiente_solana_ref_grados` ≤ `pendiente_natural_max_grados`; loma bajo la media del valle con hond = 1; referencia del regional = suelo desnudo saturado (doble cuenta con los datos de estaciones); solana por celda (muros y bancales); saltos entre estaciones de `a_sol_c`, humedad y dirección; tormentas poco torrenciales y 35 % de días de tormenta; quién pone la cobertura a 0 con agua; definición de «agua visible»; coste de `radio_valle_m`; consulta de la helada a las 00:30; capa de microclima en el MVP; relámpagos y reducir movimiento; término «marca»; «templado»; umbral del polvo; huecos de cobertura de criterios.
- [RECOMENDADO] Interfaz: la consulta es una sección de «consultar un sitio» (herramientas de trazado, regla 16); lluvia, polvo y reverberación no tapan las marcas críticas; reverberación en el mundo; horas de escarcha y reverberación en hora del mundo y señal sin luz directa; captura de noche de tormenta; capturas en escala de grises.
- [MENOR] Corregidos: columnas de `v_mezcla_ms` invertidas; «días de juego» → «naturales» en el caso límite del mod; solana plena solo en las laderas más empinadas; regla 9 (el viento no tiene persistencia); u' en [0, 1); Dependencias citaba solo los Requisitos de interfaz; sin hielo sobre el agua visible (§9); colonos/necesidades entre los dependientes (mapa de sistemas); tolerancia por defecto y nota de numeración en pruebas.
Correcciones aplicadas por la sesión (lectura única, sin cambiar el diseño ni ningún número citado por hidrología): commits 32bcaa7 (especificación) y c12589b (pruebas).
Huellas (git hash-object, tras las correcciones):
- docs/10-sistemas/mundo/clima/especificacion.md: 3a435d7834f7a5dd9d060fdc8d76051267cc05cc
- docs/10-sistemas/mundo/clima/pruebas.md: eacd68548782e4e5638e9f1c829ea40cbf38a64c
- docs/10-sistemas/partida/tiempo/especificacion.md: e6010dc8060d3635a2945af981c94d0704425e78
- docs/10-sistemas/agua/hidrologia/especificacion.md: 6d2bfea51cd179422d5f857a02d6d0be64dc0665
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: a4b11fb64a5f82cac9de2ba4949aeb7719ab3ff4
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 2a802b586d2b0844dfd3af0a257001011d979815
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2e6fe4f6ff2c7dfc4bdc698bbea4238c04a2f4bb
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 9a1e18a5266f2b9c4c819bb069624e6fc337c6ae
- docs/10-sistemas/mapa-de-sistemas.md: 4f7baeb7b6e7659217eba218c867d81fcf25d577
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisiones del usuario aplicadas — 2026-11-26 (tras la segunda revisión)
Sesión aplicar-rev2, sin ventana. El usuario eligió la opción recomendada en las catorce decisiones, con los desempates del creative-director. No cambia ningún número de criterio que cita hidrología ni ningún valor que comparte con ella. El estado no cambia.
- **1(a) CA-38:** rango válido (0–1, suma ≤ 1) separado del rango seguro de la tabla en `prob_anio_seco` y `prob_anio_humedo` (F1, Parámetros). CA-38 queda como está; CA-53 prueba un valor fuera del seguro y dentro del válido.
- **2(a) CA-50:** validación de la tormenta mínima en el peor año (F2, Parámetros); CA-50 reescrito para probar el rechazo.
- **3(a) Día cubierto:** se ven nubes y lluvia, sin luz directa ni sombras y sin bajar la luz total, también con la luz fija (Requisitos visuales, caso del día de tormenta, Dependientes, Referencias cruzadas). Aplicado a la vez en `interfaz/ciclo-de-luz` (su regla 14). CA-41 lo captura.
- **4(a) Clase de proceso:** la muestra por día de juego como cuarta clase de la regla 4 de `partida/tiempo` (regla 6). La propagación a tiempo, aprobada, queda para modo admin.
- **5(a) Variación física de ± 10 °C** (`variacion_microclima_max_c`, nuevo): escrita en la regla 11 y en F7, con las cuatro sumas validadas; la altitud no cuenta dentro. CA-53.
- **6(a) Frío radiativo:** el término de `b_desnudo_c` × (1 − tormenta) (regla 11, F7, casos límite). CA-25 y CA-57.
- **7(a) Referencia de F7:** se mantiene; riesgo para el spike R-04 (Pendiente de arquitectura).
- **8(a) Solana:** sobre el relieve suavizado en `radio_ladera_m` (nuevo, 30 m provisional) y validación `pendiente_solana_ref_grados` ≤ `pendiente_natural_max_grados` (regla 11, F6, Parámetros). CA-53 y CA-56.
- **9(a) Interpolación** de `a_sol_c`, la humedad y la dirección dominante como F3 (reglas 7, 8 y 11; F3, F5, F7). CA-20 y CA-54. La dirección entre estaciones opuestas queda como pregunta 6.
- **10(a) Loma:** el valle solo cuenta con tpi_loc ≤ 0 (regla 11, F6, casos límite). CA-55.
- **11(a) Tormentas poco torrenciales:** riesgo para el spike R-04 (Pendiente de arquitectura).
- **12(a) Consulta:** la mínima y Helada desde el amanecer, la máxima y Calor desde las horas centrales; antes, «—» (Requisitos de interfaz, Parámetros, casos límite). CA-67. Las horas, ajustadas tras traer `main` (abajo).
- **13 Interfaz y nombres:** sin capa de microclima en el MVP; sin relámpagos, solo trueno, con la opción «reducir movimiento»; Helada y Calor son «condiciones»; «templado» pasa a «sin helada ni calor»; `viento_polvo_ms` en `data/`, que fija el art-director. CA-22, CA-29, CA-40 a CA-43 y CA-68.
- **14 Otros contratos:** clima pone a 0 la cobertura de un sitio con agua visible al leerla; agua visible es Con agua o Inundado de hidrología; núcleo equivalente y rejilla gruesa para `radio_valle_m` con tolerancia declarada en el ADR. CA-58.
- **Huecos de cobertura del qa-tester:** z_ref (CA-61), anomalía igual en la mínima y la máxima (CA-59), ET0 independiente (CA-60), radio interior (CA-62), cultivos por fase (CA-63), viento 0 (CA-64), exposición mínima (CA-65) y límite del bucle del bosque (CA-66). CA-24 cambia su caso de rechazo para que solo rompa la amplitud.
- **Pregunta nueva 6:** cómo se interpola la dirección dominante entre estaciones con direcciones opuestas (180°, como en la propuesta). No se decide aquí.
- **Tras traer `main` (modo admin admin8, 2026-11-26):**
  - Nueva decisión del usuario: las horas de la consulta son dos parámetros de clima en `data/`, `hora_muestra_minima` = 06:00 y `hora_muestra_maxima` = 14:00 (provisionales), horas fijas del reloj de la partida; sustituyen a `hora_consulta_minima` (06:45) y `hora_consulta_maxima` (12:00). Se añade la validación mínima < máxima. CA-43 pasa a las 15:00; CA-67 prueba las fronteras; CA-69 las validaciones.
  - Clima declara que valida **V22** de generación (`pendiente_solana_ref_grados` ≤ `pendiente_natural_max_grados`), su dueño. CA-69.
  - La consulta es la sección de clima de «consultar un sitio» de herramientas de trazado, regla 16, que ya la recoge; herramientas pasa a figurar en Dependientes como «Sí».
  - «Agua visible» = estado Con agua o Inundado de hidrología del día: ya estaba en la regla 11.
  - Viento de la consulta: el de a ras de suelo, porque la regla 13 lo asigna a la presentación. Si con molinos debe enseñar también el de la altura de un rotor queda como **pregunta 7**.

## Cierre de pendientes — 2026-11-26
Sesión principal, modo admin, sin ventana. El usuario eligió la opción recomendada. El estado no cambia.
- **Pregunta 6 cerrada:** la dirección dominante se interpola por el arco más corto; con direcciones exactamente opuestas, en sentido horario (grados crecientes), determinista. Fórmula escrita junto a F3 (Δ llevado a (−180, 180]). CA-54 prueba las transiciones de la propuesta (6,0 y 186,0 el día 1 del verano y del invierno) y el arco corto entre 350 y 10.
- **Pregunta 7 cerrada (aplazada):** la decide `energia/mecanica` (Alpha); la consulta del MVP solo enseña el viento a ras de suelo (Requisitos de interfaz).
- **Validación confirmada:** `hora_muestra_minima` < `hora_muestra_maxima`, estricta; CA-69 añade el caso de las dos horas iguales.
- Preguntas abiertas en la especificación: 0.

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION (tercera revisión, sesión clima-rev3, sin el usuario)
Modo: full · Tamaño: L · Especialistas: systems-designer, qa-tester, world-builder, ux-designer; síntesis del creative-director
Bloqueos: 5 · Recomendaciones: 15 · Veredicto anterior resuelto: sí (los 4 bloqueos de la segunda revisión están resueltos y las catorce decisiones, aplicadas; tiempo y ciclo de luz ya recogen la cuarta clase de proceso y el día cubierto)
Resumen: el diseño encaja con los pilares 1 a 5 y con el principio transversal, y todas las cuentas de F1 a F9 y de los criterios cuadran (verificadas de nuevo). Falla en sitios concretos: una fórmula que contradice su propia regla (el agua cuenta como erial), un criterio que contradice su GIVEN, un desfase entre las horas del mundo y las de la consulta que dejó el cambio de 12:00 a 14:00, una afirmación de la solana que V22 no garantiza y una escarcha que depende del brillo. No hace falta una revisión mayor. La sesión corrigió lo que tenía una lectura única; lo que exige elegir queda para el usuario.
Hallazgos:
- [BLOQUEO] F7 `desnudo` (regla 11): con cob forzada a 0 en un sitio con agua visible y H bajo (charca sobre roca, muro con lámina), la lámina calienta como un erial (+2,4 °C) y enfría la noche (−1,2 °C); y un sitio seco junto a una charca cuenta su parte de agua como desnuda. Pendiente de decisión. [systems-designer, world-builder]
- [BLOQUEO] Requisitos visuales frente a Requisitos de interfaz; CA-40, CA-42: la escarcha no tiene hora de inicio (puede verse antes de `hora_muestra_minima`) y CA-42 captura la reverberación a las 13:00, antes de `hora_muestra_maxima` (14:00). El mundo enseña lo que la consulta oculta. Pendiente de decisión. [ux-designer, qa-tester, revisión]
- [BLOQUEO] CA-42: la loma es «desnuda» y se le pide que su vegetación se mueva más; «desnudo y seco» no tiene umbral para el polvo. Pendiente de decisión. [qa-tester]
- [BLOQUEO] F6 y V22: sol se mide sobre el relieve suavizado en `radio_ladera_m`, y V22 compara con la pendiente sin suavizar; la frase «las laderas naturales más empinadas ya tienen solana plena» no está garantizada. Pendiente de decisión. [systems-designer, world-builder]
- [BLOQUEO] Requisitos visuales (Helada): la escarcha se lee con «brillo y textura», pero a las 07:00 o con el día cubierto la luz directa es 0, y la Helada es un estado crítico para los cultivos. El creative-director lo sube a bloqueo. Pendiente de decisión. [ux-designer, creative-director]
- [RECOMENDADO] Ficha entre las dos horas: sin Helada y con Calor en «—», «sin helada ni calor» no vale. [ux-designer]
- [RECOMENDADO] Cota de un muro en z̄, tpi y solana (terraformación: entidad, no altura del terreno; hidrología: coronación). [world-builder]
- [RECOMENDADO] Tolerancia por defecto ± 1e-6 en °C frágil con float32. [qa-tester]
- [RECOMENDADO] Reducir movimiento sin versión fija de cada señal; vegetación sin decir. Formato de la ficha (unidades, sentido del viento) y «—» sin explicación. Noche sin especificar (lectura de lluvia, escarcha y polvo con `luz_minima_noche`). [ux-designer]
- [RECOMENDADO] La ET0 salta entre estaciones mientras todo lo demás se interpola. [world-builder]
- [RECOMENDADO] CA-44: la cobertura 0 en muro y roca es contrato de vegetación o la fuerza clima. [qa-tester]
- [RECOMENDADO] Desfase de un día entre H y agua visible: hidrología evalúa los estados (su F0, paso 7) con la foto del último paso, antes de la tormenta y del paso diario. [world-builder]
- [RECOMENDADO] CA-39: coste y memoria con una sola medida; usar medianas y el tamaño del estado serializado. [qa-tester]
- [RECOMENDADO] Restricciones redundantes con los rangos (`umbral_helada_c` < `umbral_calor_c`, `factor_lluvia_anio_seco` < 1 < `factor_lluvia_anio_humedo`, `exposicion_min` ≤ 1 ≤ `exposicion_max`): no se pueden violar solas. `variacion_microclima_max_c` sin rango. [revisión, systems-designer]
- [RECOMENDADO] CA-56 y CA-21: altura del muro y extensión del plano sin fijar. [qa-tester]
- [RECOMENDADO] Hidrología, su tabla de Interacción (l. 138), dice «lámina» donde clima lee el estado (propagación). [world-builder]
- [MENOR] «06:00, el amanecer»: el amanecer cambia con la estación; la hora es fija. Pregunta 16 de ciclo de luz (paso a día cubierto) sin citar. Con D par, ningún día cae exacto en el centro de la estación. [ux-designer, systems-designer]
Correcciones aplicadas por la sesión (lectura única, sin cambiar el diseño ni ningún número que cite hidrología): commits c98d677 (especificación) y 66d4dd8 (pruebas).
- Especificación: sol = 0 con el relieve suavizado llano (orientación indefinida; F6 y caso límite); F8 con la humedad del día interpolada (contradecía la regla 8); regla 6 y Dependientes: tiempo ya recoge la cuarta clase; F2: la validación N ≤ ⌊D/2⌋ es de clima, y (1 − v) es una cota conservadora; `orientacion_solana_grados` en [0, 360); D ≥ 14 con los valores propuestos (caso límite del mod); Interacción: estado (no lámina) de hidrología; clima deriva la pendiente y la orientación de la cota (Interacción, Dependencias); media de Weibull «antes del recorte»; ejemplos de F7 y F8 en el día 8 del verano.
- Pruebas: CA-17 (dominante 350 en las cuatro estaciones), CA-27 y CA-47 (día 8 del verano), CA-67 (foto inyectada: con 0 y 35 °C ningún sitio tiene las dos condiciones), CA-58 (Húmedo con H = 100; Seco con H = 100 es imposible en hidrología), CA-38 (N = 8 en otoño; radios a 500), CA-31 (proveedor de cobertura de prueba), CA-07, CA-37, CA-56 y CA-62 con «(ADR)», CA-30 y CA-46 con la tolerancia y el soporte del ADR, CA-25 (mezcla lineal a 2,5 m/s), CA-40 (agua sin hielo), CA-69 (dirección 360, orientación 360, polvo sobre el tope); nuevos CA-70 (la anomalía no se reinicia) y CA-71 (sol en llano).
Huellas (git hash-object, tras las correcciones):
- docs/10-sistemas/mundo/clima/especificacion.md: ba3159234f40496e093d2b8a019eb97161464bf7
- docs/10-sistemas/mundo/clima/pruebas.md: c0aef280ec254589f4cf164c6e92ffecee70b462
- docs/10-sistemas/partida/tiempo/especificacion.md: 8439c6ecb02b25e1537715617aa44e88e3e5d7b1
- docs/10-sistemas/agua/hidrologia/especificacion.md: 7ee1758ef66b1d11a3e8f835307364ec2a56d828
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 777090c27c0e03fde6acdcbb24688844594ead09
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 4e7e5bec3307a0323f6d979f057d00af74dab441
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 699013d2deb22e2b895a67afbc23516cf305773e
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: f522ec4049c02f2b4608e7ae7ab6f0f281724301
- docs/10-sistemas/mapa-de-sistemas.md: 923fd622f8048aa63f444b862154d79c38f43efa
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisiones del usuario aplicadas — 2026-11-26 (tras la tercera revisión)
Sesión aplicar-rev3. El usuario eligió la opción recomendada en las doce decisiones. El documento sigue en borrador. No cambia ningún número de criterio que cite hidrología.
1. **Suelo desnudo bajo el agua (1a).** F7: `desnudo = max(0, 1 − cob − agua) × (1 − H/100)`; regla 11, variable y ejemplos. CA-22 pasa a 3,28 °C y CA-47 a 26,53 °C; CA-72 nuevo.
2. **Horas del mundo (2a).** El art-director fija las franjas de escarcha y reverberación, nunca antes de `hora_muestra_minima` ni de `hora_muestra_maxima`. CA-42 captura la reverberación a las 15:00; CA-40 comprueba que la escarcha no sale antes de la hora de la consulta.
3. **Polvo (3a).** Parámetro de presentación `desnudo_polvo` en `data/` (lo fija el art-director con captura); CA-42 reescrito con coberturas, humedades y vientos dados.
4. **Solana plena y V22 (4a).** Quitada la afirmación en regla 11 y F6; medición añadida al spike R-04 (CA-76).
5. **Escarcha sin luz directa (5a).** Se lee por textura y blanqueado con luz ambiente; CA-40 añade un día cubierto y una captura en escala de grises.
6. **Ficha entre las 06:00 y las 14:00 (6a).** «Helada: no» y «Calor: —»; «sin helada ni calor» solo desde las 14:00 (CA-67, CA-73).
7. **Cota de un muro (7a).** La del terreno sin muros, como terraformación (regla 11, F7, casos límite, CA-44).
8. **Tolerancia (8a).** ± 1e-6 y `double` exigido al ADR (Pendiente de arquitectura; CA-75).
9. **Salto de la ET0 (9a).** Caso límite declarado, contrato aprobado de hidrología (CA-74).
10. **Cobertura 0 en muros y roca (10a).** Contrato de vegetación; CA-44 solo exige que no haya NaN.
11. **Interfaz (11a).** Versión fija de cada señal con «reducir movimiento» (vegetación incluida), «se sabrá a las 06:00» en el «—» y viento «del NO, 3 m/s» con flecha y texto (CA-68, CA-73).
12. **Restricciones redundantes (12a).** `variacion_microclima_max_c` con rango de 4 a 20; las restricciones se dejan como protección, sin casos frontera en CA-38. Nota: con el tope por debajo de 18 alguna suma sí puede incumplirlo; el texto lo recoge.
Propagación entre borradores: la lluvia y las nubes no tapan ninguna marca, las críticas van encima y la parte tapada de una marca crítica se dibuja con trazo distinto (Requisitos visuales, CA-77; misma decisión que la 9(a) de ciclo de luz y la de avisos).
Pendiente: en la tabla de Interacción de hidrología, «Lámina y humedad del suelo» debería decir «Estado (Con agua o Inundado) y humedad del suelo» (documento aprobado, lo hace la sesión admin). Los recomendados que no estaban entre las doce decisiones (CA-39, CA-56, CA-21, noche) no se han tocado.

## Revisión — 2026-11-26 — Verdict: APPROVED (comprobación ligera, sesión clima-rev4, sin el usuario)
Modo: lean (re-revisión por decisión del usuario del 2026-11-26) · Tamaño: L · Especialistas: ninguno (la sesión hizo sola la comprobación, sin subagentes) · Bloqueos: 0 · Veredicto anterior resuelto: sí
Alcance: solo los bloqueos de la tercera revisión, la coherencia de las doce decisiones aplicadas después y las cifras tocadas. El `estado:` no cambia (lo decide el usuario).
Resumen: los cinco bloqueos de la tercera revisión están resueltos. Las doce decisiones son coherentes entre sí y con las especificaciones aprobadas (tiempo, generación, herramientas de trazado, hidrología) y con ciclo de luz. Las cifras tocadas se recalcularon y cuadran.
Bloqueos de la tercera revisión:
- [RESUELTO] `desnudo` descuenta el agua visible (F7, regla 11); CA-22 (3,28 °C), CA-47 (26,53 °C) y CA-72 recalculados a mano.
- [RESUELTO] Escarcha y reverberación nunca antes de las horas de la consulta (Requisitos visuales); CA-40 a 07:00 y CA-42 a 15:00 son posteriores a 06:00 y 14:00.
- [RESUELTO] Umbral `desnudo_polvo` en `data/` (Parámetros, Requisitos visuales). Quedaba una contradicción residual en CA-42 (la vegetación de una loma sin cobertura): corregida.
- [RESUELTO] Afirmación de la solana plena quitada (regla 11, F6) y medida en R-04 (CA-76). Quedaba la misma afirmación en la tabla de variables de F6 (`pendiente_solana_ref_grados`): corregida.
- [RESUELTO] Escarcha por textura y blanqueado con luz ambiente (CA-40, con día cubierto y escala de grises).
Cifras verificadas: F2 (6,37 y 4,43 mm; 2,16 mm), F3 (6,2; 18,73; 18,85 °C; máxima pendiente 0,733 °C/día), F6 (0,757; 0,75; 1,5), F7 (−1,1; 3,28; 33,91; 26,53 °C; amplitud 12 > 11,5; las cuatro sumas de la variación física, la de bajada de la máxima justo en 10), F8 (58, 88 y 100 %), F9 (9,52; 1,77; 3,40 m/s), F5 (3,99 m/s; 6,83 m/s), CA-54 (2,467; 52,0; 79,67; 6,0; 186,0; 12°/día), CA-39 (0,085 y 0,076 son 3σ con 200 años), CA-53 (cada violación rompe solo la suma que dice), CA-57, CA-61, CA-65, CA-66, CA-72.
Correcciones de lectura única aplicadas por la sesión:
- pruebas, CA-69: faltaban las columnas «Cubre» y «Tipo» (la fila tenía solo dos celdas).
- pruebas, CA-42: la vegetación se compara en una loma con cobertura inyectada y el polvo se mide en la loma desnuda y seca.
- especificación, F6 (variables): `pendiente_solana_ref_grados` ya no afirma que alguna ladera natural cuente entera.
Recomendaciones menores (no bloquean; las aplica la historia correspondiente o la próxima edición del documento):
- [MENOR] CA-39: dos medidas en un criterio (coste y memoria); usar medianas y el tamaño del estado serializado (sin tocar desde la tercera revisión).
- [MENOR] CA-56 y CA-21: fijar la altura del muro y la extensión del plano.
- [MENOR] Noche sin especificar: lectura de lluvia, escarcha y polvo con `luz_minima_noche`.
- [MENOR] Desfase de un día entre H y agua visible: confirmar con hidrología (su F0, paso 7) con qué foto evalúa los estados.
- [MENOR] «06:00, el amanecer» (Parámetros y Requisitos de interfaz): el amanecer cambia con la estación y la hora es fija; decir «hora fija provisional».
- [MENOR] Formato de la ficha (unidades) y fuentes con enlace de Murcia y Almería (pendiente, sin bloquear).
Decisiones pendientes para el usuario: ninguna.
Huellas (git hash-object, tras las correcciones):
- docs/10-sistemas/mundo/clima/especificacion.md: 3724cd8e86cb2a4992b0940d9c62d09fa49cfbd8
- docs/10-sistemas/mundo/clima/pruebas.md: 66c796f885d0d0ca0e1ac8c48f884066f7fa10da

## Aprobación del usuario — 2026-11-26 (tras la comprobación ligera)
- La comprobación ligera dio APPROVED (sin bloqueos). El usuario aprueba la especificación (estado: aprobado). Su `pruebas.md` sigue en borrador, como en caminos y generación.
- Quedan para la historia: CA-39 mezcla coste y memoria; CA-56 y CA-21 no fijan la altura del muro ni la extensión del plano; confirmar con hidrología con qué foto evalúa los estados; fuentes con enlace de Murcia y Almería.
- Desde aquí, cualquier cambio pasa por `/propagate-design-change` y se aplica en modo admin.

## Cambios en modo admin — 2026-11-27 (decisiones de suelo, vegetación y almacenamiento)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-27 (suelo, pregunta 8, opción a; vegetación). Sin /design-review; el estado no cambia. Ningún número ni regla cambia.
- Interacción, Dependencias y Referencias cruzadas: la tabla de dependientes recoge a suelo (lee la temperatura local solo en el futuro; en el MVP no la usa) y a vegetación (lee el microclima y publica la cobertura, que es la misma que usan hidrología y suelo); ambos figuran como borrador.
- pruebas.md: sin cambios; que suelo no lea clima en el MVP lo prueba suelo.

## Cambios en modo admin — 2026-11-27 (decisiones de las primeras revisiones)
Sesión principal en modo admin (admin15), con la primera revisión de `ecologia/vegetacion` y la decisión del usuario del 2026-11-27. Sin /design-review; el estado no cambia. Ningún número ni regla cambia.
- Interacción (tabla de dependientes) y Dependencias: vegetación lee solo las temperaturas mínima y máxima locales a ras de suelo, no la humedad ambiental ni el viento (decía que leía las tres). La fila se separa de la de cultivos y estado ecológico, que siguen leyendo las tres.
- pruebas.md: sin cambios; ningún criterio exige que vegetación lea humedad ni viento.

## Cambio admin (2026-11-29): duración variable de la tormenta
Sesión principal en modo admin, decisión del usuario (origen: ADR-0001 D6 y D8). Sin /design-review; el estado no cambia.
- Regla 4: «cada tormenta dura un día de juego» pasa a «cae en un día y lleva su duración (1–3 h por ahora, `duracion_tormenta_h` en `data/`); la lluvia se reparte en esa duración». La suma exacta por estación no cambia. La evolución de la duración con la partida y el clima regional queda como [PREGUNTA] de diseño futuro.
- Parámetros, casos límite y preguntas abiertas: añadidos. pruebas.md: CA-10b.

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones

Aplicadas la propuesta 10 del panel del colono y la 5 de `opciones-y-mods`:
1. Requisitos de interfaz: la «Mínima de hoy» del panel es el valor del día ya publicado (el que pesa hoy en el frío), no una previsión; sigue `hora_muestra_minima` (antes, «—»). Criterio nuevo CA-78.
2. Pausa automática, volumen y «reducir movimiento» enlazados a `partida/opciones-y-mods`; clima no define ninguna.

## Cambio admin (2026-11-30): propagación de ADR-0002/0005 y C3
Sesión admin sin ventana, ADR-0005 aprobado (A-3) y decisión del usuario del 2026-11-30. Regla 18, tabla de guardado, «Si se guarda y se carga», variables y Pendiente de arquitectura: «flujos aleatorios» con estado pasan a tiradas por clave (propósito `<sistema>.<propósito>`) sin estado que guardar; CA-11 con propósitos. El comportamiento no cambia, solo el texto. Sin criterios nuevos. Sin cambio de `estado`.
