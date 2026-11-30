---
titulo: Revisión cruzada de especificaciones (2026-11-30)
sistema: transversal
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/00-vision/pilares.md
  - docs/00-vision/descripcion-del-juego.md
---

# Revisión cruzada de especificaciones

Fecha: 2026-11-30 · Especificaciones revisadas: 36 de 36 (33 `especificacion.md` + `panel-del-colono.md`, `pantallas.md` y `extension.md`; todas `estado: aprobado`) · No leídas o vacías: ninguna (lectura por secciones, no íntegra; ver límites).
Modo: full. Agentes: systems-designer (fase 2), creative-director (fase 3), economy-designer (3d/3e). Fase 4 hecha por la sesión principal delegada.
Pilares y antipilares: leídos por el creative-director. `data/` aún no existe: la comprobación 2d se hizo solo entre secciones de Parámetros.

**Límites de la revisión.** El agente de consistencia no revisó a fondo clima, suelo, vegetación, hidrología ni la parte de interfaz; de los `pruebas.md` solo comprobó los criterios que tocan sus hallazgos. La fase 4 se apoya en las reglas citadas por los agentes y en lecturas puntuales; no es un recorrido exhaustivo.

## Avisos conocidos (indicados por el usuario)
1. `colonos/transporte` y `logistica/transporte` sin la propuesta 11 del panel (cadencia y textos traducibles).
2. PA-23 de `partida/inicio-y-fin/pruebas-pantallas.md` dice «sin definir», pero `camara-y-controles` fija `resolucion_min_soporte_px` = 1280×720.
3. IDs de criterio duplicados: tiempo (CA-18b/18c/23e) y terraformación (CA-29c/29d).
4. Ocho recomendadas aplicadas en admin el 2026-11-30 pendientes de confirmar (`[PREGUNTA: aplicada la recomendada`) en cámara, avisos, herramientas de trazado, necesidades y obras hidráulicas.

## Consistencia

### Bloqueos
**C-B1. ¿Quién lleva al almacén lo talado y lo extraído?**
- `logistica/transporte`, Visión general: «Los genéricos de cada dominio llevan lo suyo desde su zona de explotación a la pila local de su zona urbana. Es parte de su proceso (recolección, minería): este subsistema no lo reparte.»
- `colonos/trabajo`, regla 29: «los genéricos de cada dominio llevan lo suyo […] (es parte de su proceso: recolección regla 8, minería regla 9…)».
- `produccion/mineria`, regla 9: «El acarreo del montón a la pila es de `logistica/transporte`»; `produccion/recoleccion`, regla 8: «el acarreo hasta la pila es de `logistica/transporte`».
- Minería, paso 4: «Transporte lleva los montones a la pila de material de la zona urbana del minero»; logística, demanda 1: «el de mayor prioridad y, entre iguales, el de menor coste» (cualquier almacenamiento). Pruebas de minería: CA-33 «el minero no lleva nada» frente a CA-55 «cada uno llevando lo suyo a su pila».
- Opciones: (a) **recomendada** los montones son demandas de logística; los genéricos solo llevan la salida `carga` (frutos); corregir Visión general de logística, regla 29 de trabajo y CA-55; la demanda 1 prefiere la pila local de la zona productora. (b) Los genéricos llevan también los montones; cambian minería y recolección.

**C-B2. Riego cita un sistema que no existe y añade su propio freno por carga.**
- `agua/riego`, F2: «`colonos/movimiento` (con cántaro cargado, factor de velocidad en datos)»; Dependencias: «`colonos/movimiento` | Débil | Velocidad con carga (`factor_velocidad_con_carga`)». `colonos/movimiento` no existe ni está en el mapa.
- `colonos/transporte`, regla 4: «La fracción la declara `logistica/transporte` (es 0 para quien no lleva nada); este subsistema solo aplica el freno.»
- Opciones: (a) **recomendada** riego cita `colonos/transporte` y pasa el factor como `f_intencion` solo con carga. (b) `colonos/transporte` acepta la fracción de carga de cualquier emisor.

**C-B3. Ocio cita una regla de transporte que no existe.**
- `colonos/ocio`, regla 19 (O14): «lo absorbe transporte con una cola de rutas determinista (orden por identificador y un tope de rutas por paso en `data/`)». `colonos/transporte` no tiene cola ni ese tope.
- Opciones: (a) **recomendada** añadir a `colonos/transporte` la cola con `rutas_max_por_paso` o remitirla expresamente al ADR de rutas. (b) Ocio retira O14.

**C-B4. Intención de trabajo y de acarreo con la misma prioridad.**
- `colonos/transporte`, regla 2: «`acarreo` […] se trata como `trabajo` a efectos de prioridad»; no define dos motivos distintos con igual prioridad.
- `colonos/trabajo`, regla 20: trabajo emite «la intención de ir al sitio de su puesto»; `logistica/transporte`, regla 10: «vuelve a emitir la intención `acarreo` en cuanto el porteador queda libre». Un porteador con carga puede ser enviado al sitio del puesto en vez de a su destino (el «sitio» de un puesto de acarreo no está definido).
- Opciones: (a) **recomendada** trabajo no emite «ir al puesto» para puestos de acarreo. (b) Gana la intención más reciente. (c) Acarreo con prioridad estrictamente mayor.

**C-B5. Retirar un almacenamiento puede dejarlo sin vaciarse.**
- `logistica/transporte`, regla 5: «No se mueve […] ni nada de o hacia un almacenamiento con agua, En preparación o En retirada con hueco 0».
- `logistica/almacenamiento`, regla 12: En retirada tiene «hueco 0 para todo […] y todo lo libre es exceso». Leído literalmente, el exceso no puede salir.
- Opciones: (a) **recomendada** reescribir a «hacia uno con hueco 0; nada sale de uno con agua o En preparación». (b) Excepción explícita para el exceso de lo En retirada.

### Avisos
- **C-A1** (2e) `logistica/transporte`, F1: `kg_que_lleva` 0–`carga_max_kg` «Masa de su viaje actual (F2)», pero F2 da un fardo de k cargas; la regla 4 dice «ρ se calcula sobre una carga (el fardo dividido entre k)». Literal: ρ ≈ 6 y `f_carga` = 1 − 0,3 × 6,09 < 0, fuera de 0–1. Recomendada: F1 usa `kg_que_lleva / k`.
- **C-A2** (2d/2f) `carga_max_kg`: recolección lo da a `colonos/transporte` (provisional 20); logística F1 usa `carga_ref_kg` = 25 y depende de la Fuerza (12,75–37,5 kg). Minería CA-33: «⌈650 / 20⌉ = 33 viajes» (con F2 y fardo ×k, ~5). Recomendada: recolección y minería leen F1/F2 de logística; recalcular CA-33.
- **C-A3** Ocio desactualizado: F4 «provisional hasta transporte»; `v_paseo` sin `f_vel`; regla 19 «a 50x (300 pasos por segundo real con pasos de 60 s)» (con día de 600 s son 120). Recomendada: citar a `colonos/transporte`, actualizar cifras; lo de `f_vel` lo decide el usuario.
- **C-A4** (2a) Dependencias a un solo lado: `caminos` no cita a `colonos/transporte`; logística no lista a `procesos-y-subproductos` entre dependientes; `colonos/transporte` «Lo usan» sin recolección, minería ni riego; estados viejos («Borrador», «Sin especificación») en transporte, ciclo de vida y recolección.
- **C-A5** Colocación de colonos que nacen: `colonos/transporte` regla 1 dice que emiten ciclo de vida e inicio-y-fin; `ciclo-de-vida` punto 19: «Transporte crea y retira al colono […]» y el muerto «desaparece» (transporte tiene «Fallecido»); `inicio-y-fin` no menciona `colonos/transporte`. Recomendada: emiten el comando ciclo de vida e inicio; alinear el texto.
- **C-A6** `almacenamiento` regla 3 desactualizada («contrato provisional…»); la demanda 2 de logística y la `pila_de_material` ya admiten tierra y piedra.
- **C-A7** Minería: paso 3 «nace como montón en la celda» frente a regla 9 «en la celda libre más cercana fuera de las celdas elegibles».
- **C-A8** Orden de la fase 2: obras publica puestos antes de que trabajo asigne; logística corre después de trabajo (reglas 7 y 13): sus puestos llegan un paso tarde. Recomendada: publicar antes, asignar después.
- **C-A9** Logística regla 10 usa la F4 de `colonos/transporte` (sin carga) para el fin de jornada con carga. Recomendada: `T = C / (f_vel × f_carga)`.
- **C-A10** (2g) «Más cercano» por línea recta (almacenamiento 4 y 13; recolección) frente a coste de camino (logística, necesidades 12, riego); «porteador/portador/transportista» como sinónimos.
- **C-A11** `partida/tiempo` regla 12 sigue diciendo «lo declaran `logistica/caminos` y `colonos` (…acción pendiente)», ya resuelto por `colonos/transporte` regla 1.
- **Economía/consistencia (del agente de economía):** `generacion-del-mapa` regla 8 «`plantas_arranque_max` (40) cubre los 35 chopos (V21: 40 × 0,2 = 8 ≥ 7)» con parámetros ya 240 y 42,6; recolección F5 «las primeras 15 talas» frente a la cuenta (24,4 − 6,09)/0,2 = **92**; tablas de Dependencias obsoletas en cultivos («transporte Sin especificación», riego «Borrador») y necesidades; ejemplo F9 de cultivos («llegaría con hambre») ignora la nopalera de arranque (~día 191).

Las dos especificaciones de transporte no se solapan fuera de C-B4 y C-A1: la frontera (posición, coste de camino, inalcanzable → `colonos/transporte`; demandas, viajes, carga, puestos → `logistica/transporte`) es la misma en ambas.

## Diseño en conjunto

### Bloqueos
**D-B1. La jornada se contradice y alargarla es gratis (3c, 3h).**
- `colonos/necesidades`, regla 5b: «La jornada no tiene límites […] no hay mínimos ni máximos de inicio ni de duración» y solo se recortan `tarde` y `velada`. Regla 7: «Cómo se acorta para ganar tiempo libre (D31) queda aplazado: el MVP trae la jornada fija».
- Sin ánimo ni salud en el MVP, una jornada de ~13 h da más producción y práctica sin coste: choca con D31 y con el pilar 2 («Reducir las horas de trabajo necesarias mejorando la producción»).
- Opciones: (a) **recomendada** jornada configurable con tope en `data/` (p. ej. 8 h por defecto, 10 máx.) y corregir la regla 7. (b) Sin límite, con coste al superar la referencia. (c) Jornada fija en el MVP, aplazar 5b.

### Avisos
- **D-A1** El nopal domina en el MVP: cultivos F8 mijo «A = 73.050 m²», F10 nopal «7.613 m²», 275 h/año, sin semilla; la nopalera cubre hasta el día ~191. Recomendada: aceptar y anotar como riesgo para nutrición.
- **D-A2** La comida no se estropea (`necesidades` l.166): el acopio anula la tensión estacional («El verano es la estación crítica»). Recomendada: límite del MVP, medir en soak.
- **D-A3** En el MVP no se restaura a propósito (`vegetación` l.45; reforestación en Vertical slice) pese a la fantasía de hidrología («Después de reforestar…»). Recomendada: plantación mínima en el MVP con el comando `plantar`.
- **D-A4** Compost y ceniza sin destino (`procesos`: «Compost sin sumidero hasta que suelo lo aplique»; `suelo`: tasa pendiente). Recomendada: la zona de cultivo aplica enmiendas desde su pila local (o sacar `compostar` del MVP).
- **D-A5** Presupuesto de atención: ~7 sistemas activos el primer año (zonas, trazado, almacenamiento, edificios, jornada, rotación, procesos) y genéricos en ocio al agotarse una zona (`trabajo` 27; recolección 10). Recomendada: jornada fija/limitada, reasignación automática opcional, subir el límite por defecto de `residuos_vegetales`.
- **D-A6** Población sin freno de diseño (`ciclo-de-vida` caso 20) mientras crecen leña y radio de tala con transporte solo a pie. Recomendada: soak mide población, radio de tala y horas de viaje, con umbrales escritos.
- **D-A7** Ánimo: Desc D30 («en el núcleo de la primera versión») frente al mapa (Vertical slice, sin especificación). Hay que confirmar si «primera versión» es MVP.
- **D-A8** Tamaño del mapa: Desc §5/D19 «4 a 8 km» frente a `pantallas.md` l.12 «tamaño fijo»; falta anotar cuándo entra.
- **D-A9** Fantasía de herramientas de trazado (ingeniero CAD) frente al resto (planificador que observa). Recomendada: decir en ambas que trazar sin cifras es el camino por defecto.
- **D-A10** `mapa-de-sistemas.md` desfasado: «Procesos mínimos, sin subproductos (MVP)» y «Sin compost en el MVP» frente a procesos aprobado; «relieve, manantial…» (D37 lo eliminó); Resumen fechado 2026-11-27. Regenerar (principal).
- Sin hallazgos: 3f (ningún antipilar vulnerado), 3a (ninguna se declara «el núcleo»).

## Economía (3d/3e)

### Bloqueos
**E-B1. El puente de comida depende de datos sin dueño aprobado.**
- `produccion/recoleccion`, Parámetros: «Propuestos a vegetación: `comida_kg_adulta` del `nopal` 6…» y «Propuestos a generación: `nopalera_plantas_min` = 974». En `vegetacion` no existe ningún dato de fruta; `generacion-del-mapa` regla 8 solo dice «pasa de 160 a 974», sin regla de colocación, validación ni parámetro (su `revisiones.md`: «`nopalera_plantas_min` no existe en esta especificación»). `plantas_arranque_max` = 240 no admite 213 chopos + 974 nopales si cuentan en el tope.
- Afecta a inicio-y-fin (regla 7, caso 7), recolección (F4/F4b) y cultivos (F10).
- Opciones: (a) **recomendada** propagar: fruta a vegetación; a generación, la regla de la nopalera con su validación y un tope propio. (b) Quitar la nopalera y dejar el mijo.

**E-B2. Unidades con o sin k (`factor_calendario` = 6,0875).**
- `necesidades`: `lena_inicial_campamento_m3` = 1; `inicio-y-fin` lo cita como «(6,09; antes 1; necesidades)». `generacion`: `lena_arranque_min_m3` = 42,6 mientras necesidades regla 12 dice «7 m³…». `inicio-y-fin` F1: `consumo_comida_kg_dia` «necesidades F6 (1,5)» pero el ejemplo usa 9,13.
- Riesgo de aplicar k dos veces o ninguna.
- Opciones: (a) **recomendada** `data/` en unidades naturales; k solo al retirar o avanzar; corregir generación (7) y citas de inicio-y-fin. (b) Todo ya multiplicado, con sufijo `_mundo`.

### Avisos
- **E-A1** Sin recuperación del hambre: la comida solo llega en primavera (mijo) y verano (fruta); de comida 0 a la muerte ~10 días; hueco de ~45 días (31–76). Opciones: aceptar; **recomendada** segunda ventana de siembra solo con datos tras el soak; alargar `horas_agotado_letal`.
- **E-A2** Las 7,3 ha con margen ~10 % (cosecha 7.309 kg frente a ~6.616 kg + semilla); una helada en floración (`p` = 0,5) quita ~3.650 kg. `R̄` = 0,667 no verificado. Recomendada: soak del año 1 con heladas y citar el margen en F8.
- **E-A3** Leña de años siguientes sin balance (recolección regla 13 «al soak»): los 213 chopos dan ~9 m³ (hasta ~28 m³ troceando) frente a 17,8–43,2 m³/año de 12 colonos. Recomendada: calcular año 2 y estado estable.
- **E-A4** Madera sobra (≈74 m³ de 186 talas frente a 0,96 m³ de un edificio): casi desaparece la tensión madera/leña (D35).
- **E-A5** Mano de obra sobra (~135 de 720 jornadas), tensa solo en ventanas (siembra 5 días, cosecha 4 de 4,93). Informativo.
- **E-A6** La comida no se estropea y comer es su único sumidero (`recursos` regla 11). Recomendada: aceptar en MVP.
- **E-A7** Enmiendas sin aplicador (`cultivos` «su aplicación no es de este sistema todavía»; `suelo` regla 8); mijo en monocultivo ≈ +0,7 kg netos/año por celda: fertilidad casi fija y salud 60 de F8 inalcanzable. Recomendada: tarea «abonar» en zona `cultivo` o sacar `compostar` del MVP.
- **E-A8** Masa de la quema: 1 m³ de leña (600 kg) deja 12 kg de ceniza y 588 kg no aparecen (pilar 3; `recursos` F4); propuesta 7 de procesos (`atmosfera`) sin aplicar.
- **E-A9** `carga_max_kg` = 20 en cultivos y recolección frente a 25 kg con Fuerza 50 en logística F1 (ver C-A2).
- **E-A10** Población: único freno es la carencia, indicador tardío (`ciclo-de-vida` 15.3). Recomendada: exigir plaza libre también en el campamento.

## Escenarios entre sistemas
Escenarios recorridos: 5 (primeros 41 días; tormenta; muerte de un colono; extinción y pantalla de final; cargar con mods distintos).

**1. Primeros 41 días (comida, campamento, cultivos, riego).** Disparador: inicio de partida. Orden: inicio-y-fin crea fundadores y existencias; necesidades consume comida; recolección tala (leña); cultivos siembra en primavera; riego acarrea agua (cántaro); transporte lleva montones.
- BLOQUEO: E-B1 (la nopalera y su fruta no tienen dueño; sin ella el puente hasta la primera cosecha no está definido) y E-B2 (la comida y la leña iniciales pueden tener k aplicado 0 o 2 veces).
- BLOQUEO: C-B1 y C-B2 (quién acarrea la tala y cómo frena el cántaro): sin definir ni el tiempo de viaje ni el cumplimiento de la jornada.
- AVISO: E-A1/E-A2 (margen del 10 % y sin recuperación tras el día 31; helada = hambre); C-A8 (puestos de acarreo con un paso de retraso).
- INFO: D-B1 (jornada sin tope) altera la producción de estos 41 días.

**2. Tormenta (clima → hidrología → obras hidráulicas → caminos → avisos).** Disparador: evento de clima. Orden: `partida/tiempo` regla 12 fija las fases del paso (órdenes → procesos por paso con orden fijo declarado por cada sistema → pasos diarios → suscriptores externos); el rescate por paso de caminos es el último de la fase 2 y ve los cambios del agua de ese paso. Flujo de datos coherente en lo revisado (clima regional + microclima diario → agua superficial → rescate).
- AVISO: C-A8 (acarreo un paso tarde ante una crecida: un porteador puede quedar en un camino inundado hasta el rescate).
- INFO: el agente de consistencia no revisó a fondo clima, hidrología ni avisos; la cadena aviso ↔ pausa automática (`tiempo` regla 9, enfriamiento) no se verificó con las condiciones de la tormenta. Hay que verlo en `/design-review` de avisos o en el ADR de orden de procesos.

**3. Muerte de un colono (ciclo de vida → panel → avisos).** Disparador: muerte por carencia o vejez. Orden: ciclo de vida marca Fallecido y planta el árbol (regla 19); `colonos/transporte` retira al colono («Fallecido, no se mueve»); trabajo libera su puesto; panel del colono y avisos reaccionan.
- AVISO: C-A5 (ciclo-de-vida dice que el muerto «desaparece» y que transporte lo retira; transporte lo mantiene como Fallecido y espera el comando del emisor): mensajes contradictorios sobre el estado visible.
- AVISO: aviso conocido 1 (sin cadencia ni textos traducibles del panel en transporte/logística).
- INFO: no se recorrió el panel del colono frente a Fallecido (`panel-del-colono.md`); queda para `/design-review` de interfaz.

**4. Extinción y pantalla de final.** Disparador: muere el último colono. Orden: ciclo de vida publica Colonia extinta tras aplicar la muerte (caso 9; dos últimos en el mismo día, orden por identificador, se declara al aplicarse el segundo) → inicio-y-fin marca Terminada con causa `extincion` (regla 10) → pantalla de final. Coincide en ambos lados (ciclo-de-vida regla 23, caso 9; inicio-y-fin regla 10).
- INFO: C-A5 (inicio-y-fin no cita a `colonos/transporte`); el árbol del último difunto se planta igualmente: confirmar que la pantalla de final lo muestra.
- Sin bloqueos.

**5. Cargar una partida con mods distintos.** Disparador: cargar guardado. Orden: opciones-y-mods regla 20 (falta o mayor distinto bloquea; menor distinta avisa y deja; extras se ignoran) usa el conjunto y orden del guardado; registro en el guardado (regla 19) lo define `partida/guardado` (sin especificación); `partida/tiempo` regla 12 pide que el ADR decida qué pasa con otra lista o versión de mods.
- AVISO: comportamiento sin especificar en el formato y la huella del contenido de mods (`partida/guardado` no existe aún; opciones-y-mods «Registro de mods y versiones en el guardado, huella de contenido» queda para arquitectura). Es una decisión de arquitectura, no de diseño.
- AVISO: el orden de los suscriptores externos y de los mods de código en un paso es «del ADR» (`tiempo` reglas 10 y 12); la repetición determinista con mods distintos depende de él.
- INFO: «extras se ignoran para esa partida» frente al registro de comandos de mods: si un mod ignorado emitió órdenes antes, la repetición diverge; hay que aclararlo en el ADR.

## Especificaciones que hay que revisar

Todas están aprobadas: el camino es `/propagate-design-change <ruta>` (rutas bajo `docs/10-sistemas/`).

| Especificación | Estado | Motivo | Tipo | Prioridad | Camino |
|---|---|---|---|---|---|
| `colonos/trabajo/especificacion.md` | aprobado | C-B1, C-B4 (reglas 20, 29) | Bloqueo | Alta | /propagate-design-change |
| `logistica/transporte/especificacion.md` | aprobado | C-B1, C-B4, C-B5, C-A1, C-A8, C-A9 | Bloqueo | Alta | /propagate-design-change |
| `colonos/transporte/especificacion.md` | aprobado | C-B2, C-B3, C-B4, C-A5, propuesta 11 | Bloqueo | Alta | /propagate-design-change |
| `logistica/almacenamiento/especificacion.md` | aprobado | C-B5, C-A6 | Bloqueo | Alta | /propagate-design-change |
| `produccion/mineria/especificacion.md` y `pruebas.md` | aprobado | C-B1 (CA-33/CA-55), C-A2, C-A7 | Bloqueo | Alta | /propagate-design-change |
| `produccion/recoleccion/especificacion.md` | aprobado | C-B1, E-B1, C-A2, F5 (15 talas → 92) | Bloqueo | Alta | /propagate-design-change |
| `agua/riego/especificacion.md` | aprobado | C-B2 (`colonos/movimiento`) | Bloqueo | Alta | /propagate-design-change |
| `colonos/ocio/especificacion.md` | aprobado | C-B3, C-A3 | Bloqueo | Alta | /propagate-design-change |
| `colonos/necesidades/especificacion.md` | aprobado | D-B1 (reglas 5b y 7), E-B2, dependencias obsoletas | Bloqueo | Alta | /propagate-design-change |
| `mundo/generacion-del-mapa/especificacion.md` | aprobado | E-B1, E-B2, regla 8 obsoleta | Bloqueo | Alta | /propagate-design-change |
| `ecologia/vegetacion/especificacion.md` | aprobado | E-B1 (fruta del nopal), D-A3 | Bloqueo | Alta | /propagate-design-change |
| `partida/inicio-y-fin/especificacion.md` y `pantallas.md` | aprobado | E-B2 (citas con k), C-A5, PA-23, D-A8 | Aviso | Media | /propagate-design-change |
| `colonos/ciclo-de-vida/especificacion.md` | aprobado | C-A5, E-A10 | Aviso | Media | /propagate-design-change |
| `agricultura/cultivos/especificacion.md` | aprobado | F9 (nopalera), E-A2, E-A7, D-A1 | Aviso | Media | /propagate-design-change |
| `produccion/procesos-y-subproductos/especificacion.md` | aprobado | D-A4, E-A8 | Aviso | Media | /propagate-design-change |
| `mundo/suelo/especificacion.md` | aprobado | D-A4, E-A7 | Aviso | Media | /propagate-design-change |
| `logistica/caminos/especificacion.md` | aprobado | C-A4 | Aviso | Baja | /propagate-design-change |
| `partida/tiempo/especificacion.md` | aprobado | C-A11, IDs duplicados CA-18b/18c/23e | Aviso | Baja | /propagate-design-change |
| `mundo/terraformacion/especificacion.md` | aprobado | IDs duplicados CA-29c/29d | Aviso | Baja | /propagate-design-change |
| `interfaz/herramientas-de-trazado/*` | aprobado | D-A9, recomendada pendiente | Aviso | Baja | /propagate-design-change |
| `interfaz/camara-y-controles`, `avisos`, `agua/obras-hidraulicas` | aprobado | recomendadas pendientes de confirmar | Aviso | Baja | /propagate-design-change |
| `mapa-de-sistemas.md` | índice | D-A10 desfasado | Aviso | Media | regenerar en la principal |

## Verdict: FAIL

8 bloqueos: 5 de consistencia (C-B1…B5), 1 de diseño (D-B1) y 2 de economía (E-B1, E-B2); el escenario 1 los hereda. Ninguno exige rediseñar un pilar; son contradicciones de reglas y datos sin dueño, resolubles por propagación.

### Si FAIL: qué tiene que cambiar y dónde
- Transporte, trabajo, minería, recolección, riego, ocio, almacenamiento: acordar quién acarrea, el freno por carga, la cola de rutas y la prioridad (C-B1…B5).
- Necesidades, generación, vegetación e inicio-y-fin: la jornada (D-B1), las unidades con k (E-B2) y el dueño de la nopalera y su fruta (E-B1).
- Antes de `/create-architecture`: resolver al menos los bloqueos; los avisos pueden ir como riesgos en los ADR.

## Decisiones del usuario (2026-11-30)
**Bloqueos** (vistos uno a uno):
- **C-B1:** opción (b), **lo llevan los genéricos**: cada genérico de recolección y de minería lleva también sus montones (tala, extracción) a la pila local de su zona urbana, como parte de su proceso. `logistica/transporte` no los reparte. Cambian minería (regla 9, paso 4, CA-33 frente a CA-55) y recolección (regla 8); logística (Visión general) y trabajo (regla 29) ya lo dicen. Recolección y minería leen F1/F2 de logística para la carga (C-A2) y se recalcula CA-33.
- **C-B2:** (a) riego cita `colonos/transporte` y pasa la carga del cántaro como `f_intencion` solo con carga; se retira `colonos/movimiento` y `factor_velocidad_con_carga`.
- **C-B3:** (a) `colonos/transporte` gana la cola de rutas determinista (orden por identificador) con `rutas_max_por_paso` en `data/`; el detalle técnico, al ADR de rutas.
- **C-B4:** (a) trabajo no emite «ir al puesto» para los puestos de acarreo.
- **C-B5:** (a) `logistica/transporte` regla 5: «nada entra en uno con hueco 0; nada sale de uno con agua o En preparación».
- **D-B1:** (a) jornada configurable por edificio con tope en `data/` (8 h por defecto, 10 máx., provisionales); se corrige necesidades regla 7.
- **E-B1:** (a) la fruta del nopal pasa a `ecologia/vegetacion`; `mundo/generacion-del-mapa` gana la regla de la nopalera de arranque con su validación y un tope propio (fuera de `plantas_arranque_max`).
- **E-B2:** (a) `data/` en unidades naturales; k solo al retirar o avanzar en la simulación; se corrigen generación (`lena_arranque_min_m3` a 7) y las citas de inicio-y-fin.

**Avisos de diseño:**
- **E-A1/E-A2:** medir con el soak y decidir: se acepta por ahora, cultivos cita el margen (~10 %) en F8 y el soak del año 1 incluye heladas en floración y el hueco de los días 31–76; una segunda ventana de siembra solo si el soak lo pide.
- **D-A7:** «primera versión» (D30) = Vertical slice; el ánimo no entra en el MVP. Se anota en el mapa.
- **Resto de avisos (C-A1…C-A11, D-A1…D-A10, E-A3…E-A10 y los conocidos):** se aplica la recomendada en la propagación (ahorro de tokens), marcada para confirmar cuando sea una decisión de diseño nueva.

**Recomendadas de las sesiones admin del 2026-11-30 confirmadas:** resolución mínima 1280×720; teclas por defecto en `data/`; un panel con foco a la vez; identidad de `fallo_de_mod` = mod y día; columna bajo acequia «No construible»; desempate agua > comida > descanso > calor; obras hidráulicas N2 y N3.
