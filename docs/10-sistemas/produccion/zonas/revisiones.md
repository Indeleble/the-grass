---
titulo: Revisiones — Zonas
sistema: produccion/zonas
estado: borrador
fecha: 2026-11-27
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Zonas

## Cambio admin (2026-11-30): propagación de obras hidráulicas, riego y capas
Fuente: `agua/obras-hidraulicas`, propuesta 6 (con N1 recomendada). Regla 14: la celda con pozo, shaduf o la de menor cota de una cara con acequia es celda ocupada y no cuenta; la alta se siembra. Caso límite añadido. `estado` sin cambio.

## Cambio admin (2026-11-30): propagación de procesos y subproductos
Fuente: `produccion/procesos-y-subproductos`, propuesta 3. `estado: aprobado` se mantiene. Regla 4: `compostera` es la subzona de proceso del MVP; el aserradero es un edificio; mesa de corte y secadero quedan para el catálogo futuro. Prueba: CA-78. `[PREGUNTA: aplicada la recomendada — «mesa_de_corte y secadero se rechazan en validación» en CA-78 es lectura de esta sesión; si se prefiere que un mod pueda declararlos, quitar esa cláusula]`.

## Cambio admin (2026-11-30): propagación de cultivos/transporte
Fuente: `agricultura/cultivos` (propuesta 2, pregunta 13; aprobada). `estado: aprobado` se mantiene. Dominio `agricultura` y tipo de explotación `cultivo` pasan a MVP (contenido = celdas con tarea pendiente; `m2_por_trabajador[cultivo]` y `superficie_minima_m2` de agricultura; motivos «sin semilla» y «fuera de ventana»). El botón del campamento ofrece `cultivo` junto a `tala` y `recoleccion`. `[PREGUNTA: aplicada la recomendada — no se toca lo que el botón ofrece para `extraccion`, que es de minería]`.

## Aprobación (2026-11-27)
Aprobada por el usuario el 2026-11-27 («recomendadas y aprueba las tres»), tras la segunda revisión ligera (APPROVED). `especificacion.md` y `pruebas.md` pasan a `estado: aprobado`. Sin `[PREGUNTA]` abiertas. Sesión auxiliar de la principal, en modo admin.

## Cambio aprobado por el usuario (2026-11-29): enlace a edificios
Interacción: la fila de `construccion/edificios` deja de decir «sin especificación» y lee «funcional». El dominio `mineria` y el tipo `extraccion` ya estaban (reglas 14 y 16).

## Cambio aprobado por el usuario (2026-11-27): modelo de zonas urbanas, explotación y trabajadores
El usuario aprobó `propuesta-modelo-de-trabajo.md` (sección «Decisiones del usuario»). Aplicado a `especificacion.md` y `pruebas.md` por la sesión auxiliar de la principal (modo admin); ambas siguen `estado: aprobado`. Cambios:
- **Resumen, Origen, Visión general, Fantasía:** tres clases de zona (urbana, de explotación, Bosque de difuntos); asignación automática y manual opcional.
- **Reglas:** 1 (una celda, una zona urbana y una de explotación); 2 (tipo y dominio con efecto); 3 (áreas de recolección y extracción pasan a zonas de explotación); 6 (edificios en zona urbana); 7 (*Sin aforo*, procesos de explotación sin ancla); 8 (aforo, puestos de proceso, genéricos, mínimo 1 genérico, ocio sin desasignar); 9 (explotación no cuenta para local); 10 (zona urbana del trabajador); 11 y 12 (comandos, guardado, panel); 13 (asignación automática y manual); **nuevas** 14 (zonas de explotación, sin solape), 15 (asignación a mano a edificios de trabajadores; «crear zona»), 16 (campamento), 17 (Bosque de difuntos).
- **Fórmulas:** F1 (aforo), F2 (+ `operativo_explotacion`); nuevas F3 (genéricos), F4 (capacidad de explotación), F5 (reparto, contrato con trabajo), F6 (aforo del campamento).
- **Parámetros, interfaz, dependencias, casos límite, economía y arquitectura** adaptados.
- **Pruebas:** reescritos CA-01, 03, 05, 07, 13–17, 26, 27, 29, 30, 33–35, 37–40, 47, 48; nuevos CA-49 a CA-72 y CI-08 a CI-12.
- **Por confirmar** (propuestas, no cubiertas por las decisiones): P-A (genéricos por edificio), P-B (campamento sin edificio), P-C (solape del Bosque de difuntos). Ver especificación, «Por confirmar».

## Cambio aprobado por el usuario (2026-11-28): segunda ronda del modelo de trabajo
Segunda ronda de decisiones del usuario (`propuesta-modelo-de-trabajo.md`, «Segunda ronda»), aplicada por una sesión auxiliar de la principal en modo admin; ambas siguen `estado: aprobado`. Cambios:
- **Regla 8:** los genéricos solo hacen la tarea genérica de su dominio en las zonas de explotación asignadas; no se reparten entre edificios ni los llenan; los edificios de proceso solo tienen sus específicos (Q1). Ocio lo gestiona `colonos/ocio` (en el MVP pasean) y un genérico en ocio no cambia de puesto (Q5, Q6). Aviso `edificio_sin_explotacion` con dos motivos (Q4).
- **Regla 14:** tipos del MVP `tala`, `recoleccion` y `extraccion` con dominio y `m2_por_trabajador`; `extraccion` con casillas por material (Q11); colocar un edificio nunca se rechaza por una zona de explotación.
- **Regla 16:** el campamento cuenta como edificio de trabajadores con asignación manual y «crear zona» (Q2; resuelve P-B). **Regla 17:** el Bosque de difuntos no solapa ninguna zona (Q3; resuelve P-C). F3: P-A resuelta (Q1).
- **Por confirmar:** vacío. Pruebas: CA-55, CA-65 y CA-72 ajustados; nuevos CA-73 a CA-76.

## Cambio aprobado por el usuario (2026-11-28): genéricos de la zona urbana, sin reparto por edificio
Tercera ronda del modelo de trabajo (Q1, opción a), aplicada por una sesión auxiliar de la principal en modo admin; sigue `estado: aprobado`. Corrige el reparto proporcional de genéricos por edificio que había dejado la segunda ronda al resolver P-A. Cambios:
- **Regla 8, 13, 15 y F3:** los genéricos son de la zona urbana y trabajan en todas las zonas de explotación asignadas a cualquiera de sus edificios de trabajadores; los edificios solo suman aforo; se elimina `G(e)`. Los cupos de genéricos son por zona urbana.
- **F5:** el reparto por rondas es por zona urbana (*u*) y zona de explotación (*x*); una zona urbana cuenta una vez por *x*. Alineado con `colonos/trabajo`, F5a.
- **Casos límite y P-A** ajustados. **Pruebas:** CA-55, CA-56, CA-60 y CA-72 ajustados.

## Revisión — 2026-11-27 — Verdict: NEEDS REVISION
Modo: lean (primera revisión, ligera por encargo) · Tamaño: M · Especialistas: systems-designer, qa-tester; síntesis: revisión (sesión `zonas-rev1`)
Bloqueos: 4 · Recomendaciones: 8 · Veredicto anterior resuelto: primera

Resumen: la especificación está completa (10/10 secciones obligatorias, más visuales, interfaz y referencias cruzadas) y sus nueve preguntas están resueltas por el usuario; no se reabren. Encaja con los pilares 2 y 3 y con el contrato de almacenamiento, que ya la da por confirmada. Lo que impide implementarla sin adivinar son cuatro huecos pequeños de reglas: el estado de un proceso cuando le faltan varias cosas, si un ancla en obra cuenta, qué pasa al colocar un edificio sobre una subzona y qué vecindad es «contigua». Ninguno cambia el diseño.

### Completitud
10/10 obligatorias (Resumen, Origen, Visión general, Diseño detallado, Fórmulas, Casos límite, Dependencias, Parámetros, Preguntas abiertas, `pruebas.md`); también las que se exigen según el caso (visuales y sonoros, interfaz, referencias cruzadas) y la recomendada (Fantasía).

### Dependencias
- ✓ mundo/generacion-del-mapa (aprobada) · ✓ produccion/recursos-y-materiales (aprobada) · ✓ logistica/almacenamiento (aprobada) · ✓ partida/tiempo (aprobada) · ✓ colonos/atributos-y-habilidades (aprobada) · ✓ construccion/obras (borrador)
- Sin especificación (contratos provisionales declarados como tales): construccion/edificios, produccion/recoleccion, produccion/procesos-y-subproductos, colonos/trabajo, logistica/transporte, extensión de interfaz/herramientas-de-trazado.

### Cruces
- Almacenamiento: reglas 1, 4, 6, 8, 12 y 14 y el contrato; cuadran (restricciones de la regla 8, prioridades por defecto, contigüidad solo al delimitar o ampliar, «colocado» cuenta). Almacenamiento dice ya «contrato confirmado» en su sección de contrato, pero **sus líneas 54 y 86 siguen diciendo «contrato provisional con `produccion/zonas`»**: residuo para la principal (documento aprobado).
- Obras (borrador): regla 10 (lo que se demuele sigue funcionando hasta terminar), regla 12 (preparación) y regla 14 (modo de validación). Corregido en zonas: ver abajo.
- Atributos: la pregunta 7 (panel de zona) ya está recogida en atributos.
- Recursos, regla 9 y 13; tiempo, regla 12 (comandos en la fase 1 del paso k + 1): coherentes.
- `data/`: no hay aún datos de zonas. Sin conflictos de valor.
- Frases desactualizadas sobre documentos que ya cambiaron: se buscaron «sin especificación», «propuesta», «provisional» y «la principal aplica». Cuatro corregidas (abajo). `mapa-de-sistemas.md`, línea 47, sigue con «9 preguntas»: para la principal.

### Correcciones de una sola lectura aplicadas en esta revisión
- Especificación, Interacción y Dependencias: `construccion/obras` pasa de «sin especificación» a «borrador», con sus reglas 10, 12 y 14.
- Especificación, Contrato, tabla «Dependen de zonas» y Preguntas abiertas: el contrato con almacenamiento ya está confirmado allí (ya no es «propuesta, para la principal»); la pregunta 7 de atributos ya está aplicada (ya no es «la principal aplica el otro lado»).
- F1, ejemplo de partir edificios: 14 m² estaba por debajo del mínimo de 16 m² de la tabla; pasa a 2 × 18 m² (8 plazas) frente a 36 m² (9). Igual en CA-13.
- Estados y Casos límite: las plazas bajan al **terminar** el desmantelamiento (obras, regla 10). Igual en CA-14.
- CA-16: valor esperado concreto (Falta una capacidad, con cuál). CA-01: se añade el tipo de zona duplicado, que la validación ya pide. CA-08: frontera de 4 celdas exactas.

### Hallazgos
- [BLOQUEO] Regla 7 (estado de un proceso), F2: no hay precedencia cuando faltan varias cosas a la vez (CA-17 no tiene valor esperado al desmantelar el único edificio, que es ancla y da las plazas). Además «Sin plazas» se define como «no hay edificio de trabajo terminado» y F2 usa `plazas_zona ≥ 1`: un edificio terminado de menos de `m2_por_plaza` da 0 plazas y no encaja en ninguno. [systems-designer, qa-tester] → Decisión D1.
- [BLOQUEO] F2, `ancla(p) ∈ contenido(z)`: no dice si un edificio ancla en obra cuenta (las capacidades solo cuentan edificios terminados) ni que la comparación es por tipo. [revisión] → Decisión D2.
- [BLOQUEO] Reglas 3 y 6: una subzona no se pone sobre un edificio, pero no se dice qué pasa al colocar un edificio sobre una subzona existente (la regla 14 de almacenamiento solo cubre terraformación y caminos). [systems-designer] → Decisión D3.
- [BLOQUEO] Reglas 1 y 3, contigüidad: no se dice si cuentan los vecinos en diagonal; almacenamiento tampoco. Hace falta para CA-04, CA-08, CA-10 y CA-29. [systems-designer, qa-tester] → Decisión D4.
- [RECOMENDADO] F1, «superficie interior»: sin definir (plantas, muros). Y `floor(A / m)` en coma flotante falla en la frontera (15,999… → 3). [systems-designer] → D5.
- [RECOMENDADO] F2, subzona En retirada: no se dice si sus capacidades siguen contando. [systems-designer] → D6.
- [RECOMENDADO] Regla 4: reducir una zona hasta 0 celdas no está definido. [qa-tester] → D7.
- [RECOMENDADO] Regla 3: la superficie mínima, ¿solo al delimitar? Una reducción o el vaciado de una obra pueden dejarla por debajo. [systems-designer] → D8.
- [RECOMENDADO] Validación: un tipo de edificio de trabajo cuyo tamaño mínimo es menor que `m2_por_plaza` da edificios inertes. [systems-designer] → D9.
- [RECOMENDADO] Regla 9 y Casos límite, «en el mismo paso … como un evento» frente a la regla 11 («se calculan al consultarlos») y a tiempo, regla 12 (lo ajeno va como comando a k + 1). [systems-designer] → D10.
- [RECOMENDADO] `pruebas.md`, reescrituras sin decisión de diseño [qa-tester] → D11: CA-19 (separar la regla de flujo a CI-01), CA-21 (datos concretos de prioridad, distancia e identificador), CA-26 (lo de «confirmar» es de interfaz: a CI-07), CA-28 (fixture concreto: la zona final de CA-16 con la pila Activa), CA-29 (invariante «local/general publicado = recalculado desde cero»; los recursos solo cambian con «producir»), CA-31 (contorno visible mientras hay una obra de su contenido), CA-35 (tabla propia de 4 pasos, sin remitir al borrador), CA-22 y CA-30 (medibles: «0 eventos de aviso», «el conjunto de comandos no contiene…»); casos nuevos de F2: dos pilas dan `almacenar` una vez, edificio no de trabajo con capacidad y 0 plazas, edificio en obra sin capacidades, proceso sin requisitos.
- [RECOMENDADO] Términos: «plaza» se usa también en obras (F1, plazas de un tramo) y en necesidades (plazas de vivienda); obras habla de «puestos de zonas». Precisar «plaza de trabajo» en zonas. [revisión] → D12.
- [MENOR] Regla 4: los trozos vacíos que deja una reducción se quitan reduciendo; basta mencionarlo. [systems-designer]

### Decisiones pendientes para el usuario
1. **D1. Estado de un proceso cuando faltan varias cosas** (regla 7). Recomendada: orden fijo Falta el elemento ancla → Falta una capacidad → Sin plazas → Detenido por el productor; el estado es el primero que falla y el panel lista todo lo que falta. «Sin plazas» = `plazas_zona(z) = 0`.
2. **D2. Ancla en obra** (F2). Recomendada: el ancla cuenta con la misma regla que las capacidades (un edificio cuando está terminado; una subzona desde que se delimita salvo lo que diga su dueño), y se compara por tipo: «hay en *z* algún elemento del tipo `ancla(p)` que cuenta».
3. **D3. Edificio sobre una subzona existente** (reglas 3 y 6). Recomendada: se rechaza nombrando la subzona, simétrico a la regla 3; el jugador reduce o retira antes la subzona.
4. **D4. Contigüidad** (reglas 1 y 3). Recomendada: 4 vecinos (celdas que comparten lado). Propuesta a almacenamiento (aprobada) por `/propagate-design-change`, para que diga lo mismo.
5. **D5. Superficie interior** (F1). Recomendada: el área de la planta interior a ras de suelo, contada en celdas enteras por el área de la celda; lo demás (plantas altas) queda como requisito a `construccion/edificios`. La aritmética exacta (enteros) la fija el ADR.
6. **D6. Capacidades de una subzona En retirada** (F2). Recomendada: dejan de contar desde que empieza la retirada (su dueño la declara no funcional); para local o general sigue contando hasta desaparecer, como ya dicen los Casos límite.
7. **D7. Reducir una zona a 0 celdas** (regla 4). Recomendada: se rechaza; para quitarla entera se usa «borrar».
8. **D8. Superficie mínima tras reducir o vaciar** (regla 3). Recomendada: se exige solo al delimitar, como la contigüidad.
9. **D9. Edificio de trabajo que no llega a una plaza** (Parámetros). Recomendada: aviso del validador (no error) si el tamaño mínimo del tipo es menor que su `m2_por_plaza`.
10. **D10. Local o general y plazas: ¿estado o cálculo?** (reglas 9 y 11). Recomendada: son estado derivado que se calcula al leerse, sin guardarse, así que no hay paso de retraso; «publicar como evento» se queda como notificación a almacenamiento y lo concreta el ADR.
11. **D11. Reescribir los criterios de `pruebas.md`** de la lista de arriba. Recomendada: aplicarlos tal cual en la revisión, junto con D1 a D10.
12. **D12. Término «plaza»**. Recomendada: «plaza de trabajo» en zonas, y que `colonos/trabajo` unifique al especificarse las plazas de obras y las de zonas como puestos.

Observación (no se reabre, decisión 7 del usuario): en una zona etiquetada «vivienda», cualquier casa hace local a su pila (prioridad baja por defecto), también para la comida. Se anota por si el playtest lo muestra.

### Síntesis (revisión)
Buen documento: delimita bien qué es de zonas y qué deja a cada sistema, respeta los pilares 2 y 3 y el principio transversal, y no tiene `[PREGUNTA]` abiertas. Los cuatro bloqueos son huecos de una regla cada uno, no problemas de diseño; con D1 a D4 resueltos y los criterios reescritos (D11), la segunda revisión puede ser ligera y aprobar.

## Decisiones del usuario (2026-11-27)
El usuario eligió la recomendación en las doce decisiones. Aplicado por la sesión `aplicar-zon-obr` (estado: borrador):
- **D1** orden fijo ancla → capacidad → plazas → detenido; «Sin plazas» = `plazas_zona = 0`: regla 7, F2. Pruebas: CA-17 con valor esperado, CA-40.
- **D2** el ancla cuenta terminada (edificio) o desde que se delimita (subzona) y se compara por tipo: regla 7, F2. CA-38, CA-41.
- **D3** edificio sobre subzona se rechaza nombrándola: reglas 3 y 6, casos límite. CA-42.
- **D4** contigüidad de 4 vecinos: regla 1 y casos límite. CA-43 y CA-08. **Para la principal:** `logistica/almacenamiento` (aprobada, regla 1) debe decir lo mismo por `/propagate-design-change`.
- **D5** superficie interior = planta a ras de suelo en celdas enteras: regla 6, F1.
- **D6** subzona En retirada: sin capacidades desde que empieza, cuenta para local/general hasta desaparecer: reglas 7 y 9, casos límite. CA-41, CA-44.
- **D7** reducir a 0 celdas se rechaza: regla 4. CA-45.
- **D8** superficie mínima solo al delimitar: regla 3. CA-46.
- **D9** aviso del validador si el edificio mínimo es menor que `m2_por_plaza`: Parámetros, casos límite. CA-47.
- **D10** local/general y plazas se calculan al leer, sin guardar: reglas 9 y 11. CA-48; «publicar» queda como notificación (lo concreta el ADR).
- **D11** `pruebas.md`: reescritos CA-19, CA-21, CA-22, CA-26, CA-28, CA-29, CA-30, CA-31 y CA-35 (tabla de 4 pasos); la regla de flujo pasa a CI-01 y lo de «confirmar» a CI-07; casos nuevos de F2: CA-36 (dos pilas), CA-37 (edificio no de trabajo con capacidad), CA-38 (edificio en obra), CA-39 (proceso sin requisitos).
- **D12** «plaza de trabajo» en zonas; `colonos/trabajo` unificará con los puestos de obras: regla 8.

Con esto quedan resueltos los 4 bloqueos y las 8 recomendaciones; la segunda revisión puede ser ligera.

### Huellas (git hash-object, tras las correcciones de esta revisión)
- docs/10-sistemas/produccion/zonas/especificacion.md: cfc56bd384f38894d89b7919bc6543ea5dd0471a
- docs/10-sistemas/produccion/zonas/pruebas.md: 39dc2d78cb3d3fa3041ef97382aa152a3617face
- docs/10-sistemas/logistica/almacenamiento/especificacion.md: 51d63339229639612b8ddb4dfc0a759dae1d1dfa
- docs/10-sistemas/construccion/obras/especificacion.md: f53a5bf28e0b76a75a321d824716e51f46e1b3e3
- docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md: 420c66af44af834ca79610ad6714f8e05139e424
- docs/10-sistemas/partida/tiempo/especificacion.md: d15888237932bea0693d35711d90470507e92349
- docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md: 8a868d75f92681623036a70a9aaf96cb7920ffde
- docs/10-sistemas/colonos/necesidades/especificacion.md: d39b4ff977b8b80dba750ecacfe99574511a23e9
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 39db36cb7a28ef2f2ba97db7f7cdae5c9bfd93ca

## Revisión — 2026-11-27 — Verdict: APPROVED
Modo: lean (re-revisión ligera, por encargo) · Tamaño: M · Especialistas: ninguno; síntesis: revisión (sesión `zonas-rev2`)
Bloqueos: 0 · Recomendaciones: 2 (menores) · Veredicto anterior resuelto: sí
Resumen: los cuatro bloqueos (D1–D4) y las ocho recomendaciones (D5–D12) de la primera revisión están aplicados de forma coherente en reglas, F1, F2, casos límite, parámetros y `pruebas.md`. CA-21 usa el mismo orden que la regla 4 de almacenamiento (aprobada): prioridad → distancia en línea recta a la celda donde se produce → menor identificador; se hace explícito en la regla 10 y CA-21 prueba ahora también el paso de la distancia. Solo quedan correcciones de una lectura (aplicadas) y dos recomendaciones menores. Se propone para aprobación.

### Comprobación de la primera revisión
- D1 (orden fijo y «Sin plazas» = `plazas_zona = 0`): regla 7, F2 (`plazas_zona ≥ 1`), casos límite, CA-17, CA-40. ✓
- D2 (ancla que cuenta, por tipo): regla 7, F2, CA-37, CA-38, CA-41. ✓
- D3 (edificio sobre subzona, rechazo): reglas 3 y 6, casos límite, CA-42. ✓
- D4 (4 vecinos): regla 1, casos límite, CA-08, CA-43; almacenamiento, regla 1, ya dice lo mismo (línea 54). ✓
- D5–D12: aplicadas donde dice la entrada «Decisiones del usuario». ✓
- Cruce con almacenamiento (aprobada): reglas 1, 4, 6, 8, 12, 14 y contrato, sin conflictos. El residuo de la primera revisión (líneas 54 y 86 con «contrato provisional») ya está corregido allí.
- Sin `[PREGUNTA]` abiertas.

### Correcciones de una sola lectura aplicadas en esta revisión
- Regla 1 y Preguntas abiertas (13): D4 ya no es «propuesta a almacenamiento por `/propagate-design-change`»: almacenamiento ya lo recoge.
- Regla 8 (D12): obras no «llama puestos» a sus plazas; las publica a trabajo como «puestos de obra» (obras, regla 4).
- Regla 10: se escribe el orden de elección entre locales de la regla 4 de almacenamiento (prioridad → distancia → identificador) para que CA-21 tenga regla que lo cubra.
- F1, variables: `A(e)` y `m2_por_plaza` decían «float», en contra de D5 (aritmética exacta): pasan a «decimal (aritmética exacta: ADR)».
- Pendiente de arquitectura: «cálculo de local o general como evento» se ajusta a D10 (se calcula al leer; el ADR fija el coste y la notificación).
- Referencias cruzadas: faltaba `construccion/obras` (borrador), que Dependencias nombra.
- `pruebas.md`: CA-21 añade el caso en que la distancia desempata (L3 a 5 m); CA-40 dice de qué tipo es el edificio de 3 m² (el de CA-47).

### Hallazgos
- [RECOMENDADO] `pruebas.md`, CA-17 y CA-40 se solapan (desmantelar el único edificio → Falta el elemento ancla). Puede quedarse CA-17 solo con «Detenido por el productor» al implementarse. [revisión]
- [RECOMENDADO] `construccion/obras` (borrador), Dependencias (línea 262): dice que zonas la cita «aún como "sin especificación"»; ya no es así. Lo corrige obras o la principal. [revisión]

### Decisiones pendientes para el usuario
1. **Aprobar la especificación** (cambiar `estado:` a `aprobado` en `especificacion.md` y `pruebas.md`). Recomendada: sí; las dos recomendaciones son menores y las aplica la historia o la siguiente pasada de obras.

### Síntesis (revisión)
El documento ya se puede implementar sin adivinar: precedencia de estados, ancla, solapes con edificios y vecindad están fijados y probados, y el contrato con almacenamiento cuadra en todo, incluido el orden de colocación de lo producido. No se reabrió ninguna decisión del usuario.

### Huellas (git hash-object, tras las correcciones de esta revisión)
- docs/10-sistemas/produccion/zonas/especificacion.md: febc807131222c5fbd59a5b70716062c8b3d06a2
- docs/10-sistemas/produccion/zonas/pruebas.md: 34693e91bfceaeb020eafc0d32255ee9f6a1d519
- docs/10-sistemas/logistica/almacenamiento/especificacion.md: 53c65749519cd39bf7473651a234b6bab0f0a1e4
- docs/10-sistemas/construccion/obras/especificacion.md: a8354d54cc467baa47219eca9f8c8f6f5655c182
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 39db36cb7a28ef2f2ba97db7f7cdae5c9bfd93ca

## Cambio aprobado por el usuario (2026-11-29): pilas marcables como locales del campamento
Sesión auxiliar de la principal en modo admin (M30 de minería). El estado sigue siendo aprobado.
- **Regla 16:** el almacenamiento local del campamento incluye las pilas que el jugador marque como locales del campamento.
- pruebas.md: CA-77.

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones

Aplicada la propuesta 5 de la extensión de trazado: el aviso del validador (tamaño mínimo menor que `m2_por_plaza`) es de zonas, no de la herramienta. Criterio nuevo CA-80.
