---
titulo: Revisiones — Obras
sistema: construccion/obras
estado: borrador
fecha: 2026-11-27
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Obras

## Cambio admin (2026-11-30): propagación de cultivos/transporte
Fuente: `logistica/transporte` (regla 8 y revisiones, aprobada). `estado: aprobado` se mantiene. Regla 5: contrato de pedidos de entrega, traslado y vaciado confirmado (llegada, fin del traslado, tramo Pendiente sin acarreo, cancelación); la tierra corte→relleno del mismo encargo la llevan los constructores del tramo (pregunta 9 de transporte). Dependencias: «provisional» pasa a «confirmado».

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Regla 4 y F2: `Δavance = k × Σ(horas_sitio × eficiencia)`, con k = `factor_calendario` (6,0875); las horas de los dueños siguen en cifras reales. Ejemplo de F2: 4 colonos suman 0,406 h por paso (antes 0,0667) y el tramo de 116 h tarda 4,76 h en sitio (antes 29 h). Pruebas CA-03 y CA-05 recalculadas. `estado` sin cambios. Fuente: `partida/tiempo/propuesta-tiempo-observable.md`.

## Aprobación (2026-11-27)
Aprobada por el usuario el 2026-11-27 («recomendadas y aprueba las tres»), tras la revisión APPROVED (con recomendaciones). `especificacion.md` y `pruebas.md` pasan a `estado: aprobado`. Sesión auxiliar de la principal, en modo admin.

## Cambio aprobado por el usuario (2026-11-29): tramos de edificio
Tabla de tipos de tramo: `cimientos_edificio`, `muros_edificio`, `tejado_edificio` y `demolicion_edificio` (atributos y material por la opción más simple coherente con muros y demolición existentes); Dependencias enlaza a `construccion/edificios`.

## Cambio aprobado por el usuario (2026-11-27): modelo de zonas urbanas, explotación y trabajadores
Aplicado por la sesión auxiliar de la principal (modo admin); `estado: aprobado` se mantiene.
- **Regla 4:** los puestos de obra los cubren constructores (genéricos de zonas de dominio construcción y del campamento mientras tenga aforo), por el orden y la prioridad de obras, sin asignar obras a zonas. «Qué no hay»: el jugador no asigna colonos a un tramo; puede fijar colonos a una zona de construcción (asignación manual opcional).
- **Regla 5:** el trabajo de transporte lo hacen los porteadores de logística y el campamento (acarreo mixto).
- **Caso límite 1:** o ninguna zona de construcción con aforo ni campamento con aforo.
- **Pruebas:** CA-36 reescrito; nuevos CA-56 (constructores) y CA-57 (acarreo).

## Revisión — 2026-11-27 — Verdict: APPROVED (con recomendaciones)
Modo: lean (sesión en paralelo `obras-rev1`, sin usuario delante) · Tamaño: M · Especialistas: ninguno (lentes aplicadas por la revisión)
Bloqueos: 0 (uno corregido en la revisión) · Recomendaciones: 3 · Veredicto anterior resuelto: primera

Resumen: la especificación está completa (10/10 obligatorias, más Requisitos visuales y Referencias cruzadas) y las 11 preguntas están resueltas por el usuario; no se reabren. La revisión corrigió un choque con `mundo/terraformacion` (aprobada) sobre los tramos de un encargo Bloqueado, varias omisiones de una sola lectura en la espera bajo el agua y referencias que ya no eran ciertas tras los cambios en `main`. Quedan dos decisiones de diseño menores y una propagación, que no piden otra revisión.

### Corregido en la revisión (errores de una sola lectura)
- [BLOQUEO, corregido] Estados: «En pausa» era un estado propio del tramo, y `mundo/terraformacion` («Tramos de un encargo Bloqueado») dice que los tramos se quedan en pausa **en el estado en que estaban** y siguen entrando y saliendo de Bajo agua. Ahora «en pausa» es lo que se ve, no un estado; regla 8 y CA-24 alineados.
- Regla 7: faltaba en la lista de quién espera bajo el agua el vaciado de un acopio o almacenamiento con agua, el traslado de un montón con agua (terraformación, reglas 5 y 13; almacenamiento, regla 14) y la pausa de la preparación con agua (almacenamiento, regla 11, pregunta 11). También la apertura (terraformación, reglas 3 y 14): tras ella, los cortes no cuentan.
- Regla 1: F2 y F3 suponen una sola unidad con material por tramo; ahora la regla lo dice.
- Regla 12: la preparación vale también para las celdas nuevas de una ampliación (almacenamiento, regla 12).
- Caso límite 3: citaba las franjas de `partida/tiempo` (regla 6) como horario de los colonos; tiempo dice que ninguna regla de la simulación las lee. Ahora cita el horario de necesidades y trabajo.
- Interacción, Dependencias y Referencias: faltaba `produccion/zonas` (borrador), que espera de obras las preparaciones de subzonas y le pide las celdas de las obras en curso.
- Frases que ya no eran ciertas: regla 7 y pregunta 6 («la cierra la principal en modo admin»: ya está en caminos, regla 11); Dependencias de almacenamiento («provisional» en el mapa: ya enlaza obras); avisos («emisor futuro»: ya la declara sin aviso propio, regla 6) y ciclo de luz («borrador»: aprobada). Las «Propuestas para documentos aprobados» ya aplicadas se quitan; quedan las tres que siguen pendientes.
- pruebas.md: CA-35 (el área 0 iba en el THEN), CA-36 (citaba la regla 11, que no trata de eso).

### Cruces
- Dependencias: todas las especificaciones citadas existen, salvo `colonos/trabajo`, `logistica/transporte`, `construccion/edificios` y `agua/obras-hidraulicas`, que la especificación ya declara sin especificación (contratos provisionales).
- Se buscaron en terraformación, caminos, almacenamiento, tiempo, zonas, avisos, recursos, herramientas y el mapa las menciones de `construccion/obras`, «sin especificación» y «provisional»: 3 siguen desfasadas fuera de las rutas de esta sesión (recursos, herramientas, zonas: ver Propuestas en la especificación).
- Valores: `m2_por_colono_en_obra` = 4 coincide con la decisión del usuario; los ejemplos de F1, F2 y F3 y CA-01, CA-03, CA-04, CA-06 y CA-31 dan lo que dicen.

### Hallazgos que siguen abiertos
- [RECOMENDADO] Requisitos visuales: la marca «sin colonos» por tramo se pondría en todos los tramos ejecutables de una obra grande que esperan turno (caso 2), con mucho ruido. Ver decisión 1.
- [RECOMENDADO] Estados: Pendiente → En ejecución es «al primer colono en el sitio» aquí y «obras le asigna colonos» en terraformación (aprobada). Ver decisión 2.
- [RECOMENDADO] pruebas.md: no hay criterio para la pausa de la preparación con agua (regla 7, almacenamiento regla 11) ni para la apertura. Ampliar CA-31 y CA-20 al escribir las historias.

### Decisiones pendientes para el usuario
1. **Marca «sin colonos»**: (a) por tramo, como ahora; (b) por encargo, solo cuando ningún tramo ejecutable del encargo tiene colonos, y los tramos que esperan turno no llevan marca (la ficha da el detalle). **Recomendada: (b)**: dice lo mismo sin llenar el valle de marcas en una obra grande.
2. **Cuándo un tramo pasa a En ejecución**: (a) al primer colono en el sitio (obras); (b) al asignarle colonos (terraformación). **Recomendada: (a)**, coherente con «Empezado» y con «sin colonos»; propagar a terraformación (Estados, fila Pendiente → En ejecución) en modo admin.
3. **Propagaciones pendientes** (no cambian su sentido): enlace a obras en `produccion/recursos-y-materiales` (Dependencias), `interfaz/herramientas-de-trazado` (Referencias cruzadas) y `produccion/zonas` (Interacción). **Recomendada: aplicarlas** en la próxima pasada de la principal.

## Decisiones del usuario (2026-11-27)
El usuario eligió la recomendación en las tres decisiones. Aplicado por la sesión `aplicar-zon-obr`:
1. **Marca «sin colonos» por encargo (OB1):** solo cuando ningún tramo ejecutable tiene colonos; los tramos que esperan turno no llevan marca y la ficha da el detalle. Especificación: Estados (nota), caso límite 1 y 2, Requisitos visuales, pregunta 12. Pruebas: CA-36 y CA-49 reescritos, CA-54 nuevo.
2. **En ejecución al llegar el primer colono al sitio (OB2):** cuadro de estados (Pendiente → En ejecución y En ejecución → Pendiente), pregunta 13. Pruebas: CA-55 nuevo.
3. **Propagaciones:** el enlace a obras en recursos, herramientas y zonas; la de zonas ya está aplicada. Quedan para la principal (documentos aprobados): recursos (Dependencias), herramientas (Referencias cruzadas) y terraformación (Estados, fila Pendiente → En ejecución: «llega el primer colono al sitio»).
4. **Pruebas ampliadas:** CA-31 con la pausa de la preparación con agua; CA-20 con la apertura (los cortes no cuentan tras ella).

Estado: borrador.

Huellas (git hash-object, tras las correcciones):
- docs/10-sistemas/construccion/obras/especificacion.md: d9f0ceee1afbf03e69effe440de24f12968e85d2
- docs/10-sistemas/construccion/obras/pruebas.md: a1371c95c3d053c4f5e92218cf81b99ee1c5be77
- docs/10-sistemas/mundo/terraformacion/especificacion.md: ae755f61951589341abe7b03df9d1606e36895d8
- docs/10-sistemas/logistica/caminos/especificacion.md: 5203d23a6c090f46b975cce7eb457535647946d9
- docs/10-sistemas/logistica/almacenamiento/especificacion.md: 51d63339229639612b8ddb4dfc0a759dae1d1dfa
- docs/10-sistemas/partida/tiempo/especificacion.md: d15888237932bea0693d35711d90470507e92349
- docs/10-sistemas/produccion/zonas/especificacion.md: 3b8285d4aa33cf0c15c564c4d150120f75228bbf
- docs/10-sistemas/interfaz/avisos/especificacion.md: 82e73474de3d315e0d75a896325df62d4efd8601
- docs/10-sistemas/mapa-de-sistemas.md: 00a25b03acdf38178de4ae8e30907553a49d85a6
- .claude/skills/design-review/SKILL.md: 39db36cb7a28ef2f2ba97db7f7cdae5c9bfd93ca
