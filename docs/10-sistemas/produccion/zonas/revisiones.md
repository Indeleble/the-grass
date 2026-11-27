---
titulo: Revisiones — Zonas
sistema: produccion/zonas
estado: borrador
fecha: 2026-11-27
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Zonas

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
