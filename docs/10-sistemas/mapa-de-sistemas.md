---
titulo: Mapa de sistemas
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados:
  - docs/40-decisiones/adr-0022-avisos.md
  - docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md
  - docs/40-decisiones/adr-0021-modapi-y-mods.md
  - docs/40-decisiones/adr-0024-secuencia-de-creacion-de-la-partida.md
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/trazabilidad-borradores.md
  - docs/30-investigacion/revision-arbol-sistemas-2026-11-21.md
---

# Mapa de sistemas

## Resumen

- 50 subsistemas en el árbol (`partida/opciones-y-mods` añadido el 2026-11-21 tras aceptarlo el usuario; `interfaz/ciclo-de-luz`, el 2026-11-25, al sacar el sol y la luz de `partida/tiempo` por decisión del usuario; `colonos/transporte`, el 2026-11-26, y `produccion/mineria`, el 2026-11-27, por decisión del usuario).
- Capas: Base 3, Núcleo 17, Funcionalidad 22, Presentación 8.
- Prioridad: MVP 31, Vertical slice 14, Alpha 4, Visión completa 1. Algunas partes de subsistemas se aplazan dentro de ellos (ver "Partes aplazadas").
- Especificaciones escritas (2026-11-30): el diseño del MVP está completo y aprobado: 36 especificaciones (32 subsistemas más panel del colono, pantallas de creación y final, extensión de trazado y opciones y mods). Revisión cruzada del 2026-11-30 (`revision-cruzada-2026-11-30.md`) con sus bloqueos resueltos por el usuario y propagados en admin; el detalle, en la tabla.
- Desde el 2026-12-01: `partida/guardado` aprobada (2026-12-03), con parte en el MVP; con ella son 37 especificaciones aprobadas. Los ADR 0009, 0012, 0013, 0016, 0022 y 0023 se han propagado a las especificaciones ya aprobadas que dice cada fila.
- 2026-12-03: aprobados ADR-0020 (canales: obras hidráulicas, riego y extensión de trazado), ADR-0021 (ModApi y mods: opciones y mods, avisos) y ADR-0024 (secuencia de creación: inicio y fin). Sus propagaciones a las especificaciones no están hechas. `partida/guardado` tiene un cambio admin del 2026-12-03 (formato del MVP).
- «Primera versión» de la descripción (D30, ánimo en el núcleo) = Vertical slice: `colonos/animo` no entra en el MVP (decisión del usuario, 2026-11-30).
- Prioridades decididas con el usuario el 2026-11-21, a partir del orden de protección de los pilares (1 > 3 > 2 > 5 > 4) y de la revisión del creative-director.
- Revisión de alcance del producer y respuestas del usuario (2026-11-21): `docs/30-investigacion/revision-alcance-2026-11-21.md`. El mapa del MVP mide **4 km de lado** (el mínimo de D1).

### Bloque fundacional

**Generación del mapa, hidrología, terraformación y caminos son la base sobre la que funciona el resto del juego** (decisión del usuario, 2026-11-21). Son lo primero que se diseña y, al llegar a la implementación, lo primero que se construye y se valida. Ningún otro subsistema se implementa antes de que este bloque esté validado.

Motivo: todo lo demás se asienta en el terreno y el agua que dejan estas cuatro partes. El suelo, la vegetación, los cultivos, las zonas, los edificios y el transporte leen el relieve, el agua y los caminos. Es además donde están los riesgos técnicos mayores (R-01, R-04, R-06).

Las dependencias del bloque hacia fuera se cubren con contratos para que pueda validarse solo (ver "Ciclos y cómo se rompen", punto 7).

**Especificación y spike** (usuario, 2026-11-21): las especificaciones del bloque se escriben primero como intención y contratos. Después se hace un spike conjunto de R-01, R-04 y R-06 (mapa, agua y render del terreno), y las cifras que dependen de él se cierran con el ADR que proponga: resolución de celda, coste de cada edición del terreno y comportamiento de los canales sobre la rejilla. Las especificaciones se completan con esos resultados antes de aprobarse.

## Sistemas y subsistemas

Estado de la especificación leído de las cabeceras.

| # | Sistema/subsistema | Capa | Prioridad | Estado de la especificación | Depende de |
|---|---|---|---|---|---|
| 1 | partida/tiempo | Base | MVP | aprobado (2026-11-25; propagado ADR-0013 el 2026-12-01) | — |
| 2 | produccion/recursos-y-materiales | Base | MVP | aprobado (2026-11-26) | tiempo (débil); hidrología (débil: lámina por celda para los montones sueltos); generación (débil: catálogo de sustratos y su `tipo`); terraformación (débil: criterio de lámina para la celda libre y acopio automático). Lo leen vegetación, recolección, transporte, terraformación y caminos |
| 3 | mundo/generacion-del-mapa | Base | MVP (fundacional) | aprobado (2026-11-26; propagados SP-1b y ADR-0009 el 2026-12-01) | hidrología (ciclo 1), vegetación (viabilidad de especies; ciclo 8); recursos (débil: leña de arranque `lena_arranque_min_m3`) |
| 4 | mundo/clima | Núcleo | MVP | aprobado (2026-11-26; propagado ADR-0023 el 2026-12-03: microclima en celdas de 8 m y lluvia por paso) | tiempo; generación y terraformación (relieve); hidrología y vegetación (débil, microclima; ciclos 3 y 9) |
| 5 | agua/hidrologia | Núcleo | MVP (fundacional) | aprobado (2026-11-25; propagados ADR-0013 el 2026-12-01 y ADR-0022 y 0023 el 2026-12-03: publica los sitios que entran y salen de Inundado y pide la lluvia por paso) | generación, clima, tiempo; suelo y vegetación (borradores, contrato entre especificaciones; ciclos 2 y 3); ciclo de luz (débil, su vista) |
| 6 | mundo/suelo | Núcleo | MVP | aprobado (2026-11-27) | generación y terraformación (columna de estratos, capa fértil); hidrología (humedad del suelo, fase 3); vegetación (aporte y cobertura del día anterior; contrato entre borradores, ciclo 3); tiempo; recursos (débil: etiqueta `enmienda`, atributos `mo_pct` y `ph`); procesos (débil). Sin lectura de clima en el MVP. Lo leen hidrología (propiedades hidráulicas), vegetación, cultivos, ganadería, riego, estado ecológico y capas de información |
| 7 | ecologia/vegetacion | Núcleo | MVP | aprobado (2026-11-27; propagado ADR-0023 el 2026-12-03) | hidrología, clima, tiempo, generación (fuertes); suelo (salud como fertilidad; contrato entre borradores); terraformación, recursos, cultivos, caminos y edificios (débiles). Publica cobertura, consumo de agua y aporte de materia orgánica que leen hidrología, clima y suelo |
| 8 | produccion/zonas | Núcleo | MVP | aprobado (2026-11-27; modelo de zonas urbanas, explotación y trabajadores aplicado el 2026-11-27, con 3 propuestas por confirmar P-A a P-C) | generación, recursos; almacenamiento (contrato que zonas confirma); necesidades (comedor de la jornada); avisos (`edificio_sin_explotacion`); edificios, trabajo (aforo, genéricos y reparto), obras (constructores), recolección y minería (zonas de explotación), procesos, transporte, inicio y fin (campamento), ciclo de vida (Bosque de difuntos) y la extensión de trazado leen sus requisitos («Requisitos que deja a otros sistemas») |
| 9 | colonos/atributos-y-habilidades | Núcleo | MVP | aprobado (2026-11-26) | tiempo; ciclo de vida y trabajo por contrato provisional (ciclos 10 y 11); inicio y fin y necesidades (débil) |
| 10 | colonos/necesidades | Núcleo | MVP | aprobado (2026-11-27; propagado ADR-0023 el 2026-12-03) | tiempo (horario validado con sus franjas), recursos (comida y ceniza, que define), avisos (dos tipos nuevos), generación (`lena_arranque_min_m3` = 7), atributos (jornada), clima (el frío, para el calor mínimo; decisión del usuario, 2026-11-26); hidrología (agua visible como fuente); almacenamiento (comida); edificios (vivienda); ciclo de vida, trabajo y transporte (contratos provisionales) |
| 11 | colonos/trabajo | Núcleo | MVP | aprobado (2026-11-29) | zonas (fuerte: aforo, genéricos, zonas de explotación, campamento), obras (constructores), necesidades (comedor), inicio y fin (campamento), atributos, tiempo; atributos, necesidades, tiempo; ciclo de vida y transporte de colonos (contratos provisionales); recolección y procesos (débiles: reciben las horas); ánimo, herramientas y edificios (débiles: modificadores de eficiencia) |
| 12 | colonos/ciclo-de-vida | Núcleo | MVP | aprobado (2026-11-29) | tiempo, atributos, necesidades, vegetación (el árbol del difunto), zonas (zona Bosque de difuntos, propuesta), avisos; trabajo, salud e inicio y fin (débiles, contratos provisionales) |
| 13 | construccion/obras | Núcleo | MVP | aprobado (2026-11-27) | recursos; zonas (constructores del dominio construcción y del campamento); trabajo y transporte (contratos provisionales); generación e hidrología (débiles). Ejecuta los tramos de terraformación, caminos y almacenamiento (y luego edificios y obras hidráulicas) |
| 14 | construccion/edificios | Núcleo | MVP (rectangular) | aprobado (2026-11-29) | obras, zonas, recursos, terraformación, necesidades (vivienda), hidrología (fuerte: el edificio es obstáculo de cota elevada); generación, caminos, almacenamiento y herramientas de trazado (débiles); trabajo y transporte (indirectos) |
| 15 | produccion/procesos-y-subproductos | Funcionalidad (la especificación lo pasa de Núcleo a Funcionalidad) | MVP (parcial) | aprobado (2026-11-30) | recursos, zonas, trabajo, edificios, almacenamiento, logística/transporte, tiempo |
| 16 | produccion/recoleccion | Núcleo | MVP | aprobado (2026-11-29) (tipos de explotación `tala` y `recoleccion`; el campamento acorta el camino crítico del día 31) | generación, vegetación, zonas (fuerte: zonas de explotación, capacidad y destino por zona urbana), recursos, almacenamiento, trabajo, transporte, edificios; terraformación, atributos, necesidades y tiempo (débiles). Recolección es la superficie y lo suelto (plantas); el subsuelo es de `produccion/mineria`. Requisito de necesidades: en el MVP no hay otra fuente de comida; unos 18 kg/día para 12 colonos y la primera fuente antes del día 31; sin ella la colonia muere hacia el día 41 |
| 16b | produccion/mineria | Núcleo | MVP | aprobado (2026-11-29) | terraformación (`extraer_celda`), generación, suelo, zonas (tipo `extraccion`, dominio minería), recursos, almacenamiento (`pila_de_material`), hidrología, trabajo, edificios; atributos (categoría Minería). Canteras, arcilla y grava; el subsuelo es de minería y la superficie de recolección |
| 17 | logistica/almacenamiento | Núcleo | MVP | aprobado (2026-11-27) | recursos (fuerte); zonas (contrato confirmado por su borrador); obras (preparación y vaciados; borrador); comida admitida en la pila exterior (decisión del usuario, 2026-11-27); hidrología (débil: lámina); terraformación y tiempo (débiles). Frontera propuesta con transporte (`logistica/almacenamiento`, «Frontera propuesta») |
| 18 | logistica/caminos | Funcionalidad | MVP (fundacional) | aprobado (2026-11-26; propagado ADR-0016 el 2026-12-02) | generación, terraformación, hidrología, obras; ciclo de luz (débil: señal de Cortado) |
| 19 | logistica/transporte | Núcleo | MVP (a pie) | aprobado (2026-11-29) | almacenamiento, caminos, trabajo |
| 20 | mundo/terraformacion | Funcionalidad | MVP (fundacional, completa) | aprobado (2026-11-25; propagado ADR-0016 el 2026-12-02) | obras, generación (tipo tierra o roca del sustrato), hidrología; ciclo de luz (débil: marca de tramo bajo agua); comparte `horas_retirar_planta` con recolección |
| 21 | agua/obras-hidraulicas | Funcionalidad | MVP (acequia, compuerta, pozo y shaduf; N1) | aprobado (2026-11-30); ADR-0020 aprobado el 2026-12-03, sin propagar | hidrología, terraformación, obras, tiempo. Lo leen riego, necesidades, la extensión de herramientas de trazado y minería (desagüe, aplazado) |
| 22 | agua/riego | Funcionalidad | MVP | aprobado (2026-11-30; propagado ADR-0013 el 2026-12-01); ADR-0020, sin propagar | hidrología, obras hidráulicas, cultivos, vegetación, trabajo, tiempo. Sin estado propio: acequias, infiltración lateral y la tarea «regar a mano». Lo leen cultivos y capas de información |
| 23 | agricultura/cultivos | Funcionalidad | MVP | aprobado (2026-11-30; propagado ADR-0023 el 2026-12-03) | suelo, hidrología, clima, zonas, trabajo (riego cuando exista). Requisito de necesidades: en el MVP no hay otra fuente de comida; unos 18 kg/día para 12 colonos y la primera fuente antes del día 31; sin ella la colonia muere hacia el día 41 |
| 24 | partida/inicio-y-fin | Funcionalidad | MVP | aprobado (2026-11-29); pantallas de creación y de final en `pantallas.md`, aprobado (2026-11-30); secuencia de creación en ADR-0024 (2026-12-03) | generación, ciclo de vida, recursos, zonas (el campamento como zona urbana implícita con `aforo_inicial_campamento`, comedor y almacenamiento inicial). Requisito de necesidades (D3): pila de ~1 m³ de leña almacenada en el campamento (`lena_inicial_campamento_m3` = 1). Requisito de recolección (R24, 2026-11-29): límites por defecto de la pila del campamento, `limite_lena_campamento_m3` = 4,0 y `limite_madera_campamento_m3` = 6,0 (provisionales hasta el soak) |
| 25 | agricultura/ganaderia | Funcionalidad | Vertical slice | sin especificación | cultivos, vegetación, suelo |
| 26 | ecologia/reforestacion | Funcionalidad | Vertical slice | sin especificación | vegetación, obras, zonas |
| 27 | ecologia/estado-ecologico | Funcionalidad | Vertical slice | sin especificación | suelo, vegetación, fauna, clima, hidrología |
| 28 | colonos/nutricion | Funcionalidad | Vertical slice | sin especificación | recursos |
| 29 | produccion/cocina | Funcionalidad | Vertical slice | sin especificación | procesos, nutrición |
| 30 | colonos/salud | Funcionalidad | Vertical slice | borrador (2026-12-09; núcleo, prevención y herboristería; enfermería y hospital aplazados) | necesidades, nutrición, edificios, clima (humo y polvo), procesos (residuos), atributos (Salud efectiva) |
| 31 | colonos/animo | Funcionalidad | Vertical slice («primera versión» de D30 = vertical slice; decisión del usuario, 2026-11-30) | sin especificación | necesidades, edificios, estado ecológico |
| 32 | produccion/herramientas | Funcionalidad | Vertical slice | sin especificación | recursos, procesos, trabajo, atributos (Manos) |
| 33 | progresion/investigacion | Funcionalidad | Vertical slice | sin especificación | trabajo, atributos, edificios |
| 34 | progresion/tecnologias | Funcionalidad | Vertical slice | sin especificación | investigación, recursos |
| 35 | progresion/ruinas | Funcionalidad | Vertical slice | sin especificación | generación, recolección, investigación |
| 36 | ecologia/fauna | Funcionalidad | Alpha | sin especificación | vegetación, hidrología |
| 37 | energia/mecanica | Funcionalidad | Alpha | sin especificación | hidrología (caudal), clima (viento), ganadería, procesos |
| 38 | energia/vapor-y-carbon | Funcionalidad | Alpha | sin especificación | recolección (leña), procesos, clima, salud |
| 39 | colonos/ocio | Funcionalidad | MVP (paseo) y Alpha (ocio general y laboral) | aprobado (2026-11-29; MVP: pasear; escala de 500 colonos el 2026-12-03) | necesidades, trabajo, colonos/transporte, caminos, tiempo, zonas (MVP); ánimo, edificios y cocina en la visión completa |
| 40 | energia/electricidad | Funcionalidad | Visión completa | sin especificación | mecánica, vapor |
| 41 | interfaz/camara-y-controles | Presentación | MVP | aprobado | generación; ciclo de luz (débil: pulso, selección y resalte) |
| 42 | interfaz/herramientas-de-trazado | Presentación | MVP (base y extensión) | aprobado (base, 2026-11-25); extensión aprobada (2026-11-30, `extension.md`); propagado ADR-0016 el 2026-12-02; rangos de tolerancia confirmados el 2026-12-03 | base: caminos, terraformación; extensión: obras hidráulicas, zonas, edificios; ciclo de luz (débil: marcas) |
| 43 | interfaz/capas-de-informacion | Presentación | MVP | aprobado (2026-11-30; capas). Panel del colono y lista de colonos: `panel-del-colono.md`, aprobado (2026-11-30) | datos: hidrología, suelo, vegetación, cultivos, zonas, caminos; acciones: cámara y controles; débiles: herramientas de trazado, ciclo de luz, avisos, opciones y mods; estado ecológico cuando exista; atributos (es la dueña del panel del colono y de la lista de colonos; decisión del usuario, 2026-11-26) |
| 44 | interfaz/avisos | Presentación (su núcleo, en la simulación: ADR-0022) | MVP (críticos) | aprobado (2026-11-26; propagado ADR-0022 el 2026-12-03) | salud, hidrología (sitios que entran y salen de Inundado), caminos (huella de la isla), ciclo de vida y otros; ciclo de luz (débil: marcas críticas). Identidad, histéresis, escalada, vivos e inundaciones son estado de la simulación; lista, historial y sonido, de la presentación |
| 45 | interfaz/ayuda | Presentación | Vertical slice | sin especificación | todos |
| 46 | partida/guardado | Presentación | Vertical slice (en el MVP, el guardado mínimo: guardar, cargar, borrar y autoguardado) | aprobado (2026-12-03; cambio admin del 2026-12-03: formato del MVP) | tiempo, inicio y fin, opciones y mods, cámara y controles; débiles: capas de información, avisos, ciclo de luz. El estado que se guarda lo exporta cada sistema (ADR-0012) |
| 47 | partida/opciones-y-mods | Presentación | Vertical slice (en el MVP: menú de opciones, alto contraste, reducir movimiento y volúmenes general y de avisos) | aprobado (2026-11-30; propagado ADR-0012 el 2026-12-02) | guardado, tiempo, ciclo de luz, cámara y controles, capas de información, avisos; ModApi (ADR-0021, aprobado el 2026-12-03; sin propagar) |
| 48 | interfaz/ciclo-de-luz | Presentación | MVP | aprobado (2026-11-26) | tiempo; clima (débil: día cubierto) |
| 49 | colonos/transporte | Núcleo | MVP | aprobado (2026-11-29; subsistema nuevo, decisión del usuario, 2026-11-26) | caminos, atributos (Cuerpo), terraformación y generación (relieve) |
| 50 | interfaz/idioma-y-textos | Presentación | MVP | aprobado (2026-12-06; subsistema nuevo, decisión del usuario del 2026-12-05; revisión independiente y 6 decisiones del 2026-12-06; propagado a opciones y mods, avisos y tiempo el 2026-12-06) | opciones y mods, avisos, ciclo de vida (sexo y nombres), tiempo (débil: fecha y hora); ADR-0027 |

### Partes aplazadas dentro de un subsistema

| Subsistema | En su prioridad | Más adelante |
|---|---|---|
| construccion/edificios | Planta rectangular | Planta libre con muros y tejado generados (D8, R-03): trabajo futuro sin nivel asignado |
| partida/guardado | Guardar, cargar, borrar y guardado automático (MVP) | Guardado en segundo plano sin parada perceptible y compresión, miniatura, selector de intervalo y ranuras y «Continuar» (Vertical slice); renombrar, ordenar, exportar, nube y carga rápida (sin fecha) |
| logistica/transporte | A pie (MVP) | Animales de carga y carros (Alpha); ferrocarril de vapor (Visión completa) |
| colonos/salud | Prevención y herboristería (Vertical slice) | Enfermería (Alpha); hospital y quirófano (Visión completa) |
| produccion/cocina | Cocina básica (Vertical slice) | Taberna y fermentación (Visión completa) |
| colonos/ocio | Pasear hasta cubrir una necesidad o cumplir el trabajo (MVP); ocio general y laboral, y socializar (Alpha) | Variedad de formas de ocio (Visión completa) |
| progresion/tecnologias | Pocas tecnologías que muestren el pilar 4 (Vertical slice) | Catálogo completo hasta la electricidad temprana y la química básica |
| produccion/procesos-y-subproductos | Procesos del MVP con compost y ceniza, que la zona de cultivo aplica con la tarea `abonar` (especificación aprobada y decisión del usuario, 2026-11-30) | Red completa de subproductos y residuos (D33) |
| interfaz/herramientas-de-trazado | Base: caminos y terreno (MVP, junto al bloque fundacional) | Extensión: canales, zonas y edificios (MVP, cuando estén sus especificaciones) |
| logistica/almacenamiento | MVP: guarda también madera, leña y residuo vegetal, para que la leña llegue al calor mínimo (decisión del usuario, 2026-11-26, segunda revisión de recursos) | — |
| ecologia/vegetacion | MVP: solo la herbácea espontánea (decisión del usuario, 2026-12-24: «Para MVP solo hierba») | Árboles, arbustos y matas, con crecimiento o rebrote para que la leña no sea una reserva que se agota (decisión del 2026-11-26, antes en el MVP). [PREGUNTA] Origen de la leña en el MVP (vegetación, pregunta 32) |
| colonos/necesidades | Comida genérica y calor mínimo (MVP): el calor quema leña con el frío del clima y deja ceniza; es el sumidero de la leña en el MVP (decisión del usuario, 2026-11-26, en la revisión de `produccion/recursos-y-materiales`) | La variedad de la dieta llega con nutrición (Vertical slice; pregunta 4, cerrada el 2026-11-27) |

### Dueños de condiciones transversales

- Humo y polvo locales (D32): `mundo/clima`, como parte del microclima local. Lo leen salud y ánimo.
- Residuos acumulados (D33): `produccion/procesos-y-subproductos`. Lo leen salud, suelo, fauna (plagas) y ánimo.
- Panel del colono y lista de colonos: `interfaz/capas-de-informacion` (decisión del usuario, 2026-11-26, a petición de `colonos/atributos-y-habilidades`). Atributos y los demás subsistemas de colonos le entregan lo que se muestra; no definen esas pantallas.
- Orden de la fase 3 del paso diario (decisión del usuario, 2026-11-27; lo declara `partida/tiempo`, regla 12): hidrología → suelo → vegetación → cultivos. Suelo lee de vegetación el aporte y la cobertura del día anterior (un día de retraso); vegetación lee la salud del suelo de hoy. Dueños de lo que se publica: cobertura, consumo de agua y aporte de materia orgánica, `ecologia/vegetacion`; `mo_pct`, `ph`, salud y capa fértil, `mundo/suelo`; hueco, exceso y prioridad de los almacenamientos, `logistica/almacenamiento` (la frontera con `logistica/transporte` es propuesta y la confirmará transporte).
- Coeficientes de cobertura sobre el agua (`mejora_veg`, `sombra_veg`, `sombra_orilla`) y `cobertura_orilla`: `ecologia/vegetacion` (antes de hidrología); propiedades hidráulicas por sustrato: `mundo/suelo` (antes provisionales de hidrología).
- Desplazamiento de colonos: `colonos/transporte` (decisión del usuario, 2026-11-26, a petición de `colonos/atributos-y-habilidades`). Lee la Velocidad efectiva de atributos; `logistica/caminos` define el efecto del terreno y de los caminos; el algoritmo de rutas va a arquitectura. Frontera con `logistica/transporte` (mercancías), por fijar.

## Dependencias (por capas)

- **Base:** tiempo, recursos y materiales, generación del mapa (relieve, río y yacimientos; sin manantial desde D37).
- **Núcleo:** la columna de la simulación: clima, hidrología, suelo, vegetación; zonas, obras, edificios, recolección, minería, almacenamiento, transporte; atributos, necesidades, trabajo, ciclo de vida, transporte de colonos.
- **Funcionalidad:** lo que se apoya en el núcleo: terraformación, caminos (por encima de la terraformación; decisión del usuario, 2027-01-01), procesos (desde su especificación, 2026-11-30), obras hidráulicas, riego, cultivos, ganadería, reforestación, fauna, estado ecológico; nutrición, cocina, salud, ánimo, ocio, herramientas; energía; progresión; inicio y fin.
- **Presentación:** cámara y controles, herramientas de trazado, capas de información, avisos, ayuda, guardado, opciones y mods.
- **Pulido:** ningún subsistema propio; cada especificación lo recoge en su sección de respuesta visual.

Acoplamientos confirmados por el usuario (2026-11-21): generación y agua comparten la rejilla del terreno (R-01, R-04); agua y suelo están acoplados (R-05). Tras la revisión de alcance, el acoplamiento agua-suelo se resuelve con un contrato y no con diseño simultáneo: la humedad del suelo es un parámetro que fija hidrología y que suelo lee (ver ciclo 2).

## Ciclos y cómo se rompen

1. **Generación ↔ hidrología** (R-01, R-04). Los ríos y lagos generados son el estado inicial del agua. Se diseñan juntos y se fija qué entrega el generador a la hidrología.
2. **Hidrología ↔ suelo** (R-05). El agua da infiltración al suelo y la humedad del suelo frena la escorrentía. No se diseñan a la vez (usuario, 2026-11-21): hidrología define la humedad del suelo como parámetro del contrato "infiltración y humedad", y suelo, que se diseña después, la lee. Estado (2026-11-27): suelo tiene especificación en borrador y adopta con los mismos valores las propiedades hidráulicas por sustrato que hidrología tenía como provisionales (`humedad_campo_pct` por sustrato, 50 en todos); lo que antes era provisional pasa a ser de suelo cuando se apruebe. Suelo lee la humedad cerrada en la fase 3 por hidrología; no hay ciclo dentro del paso.
3. **Vegetación ↔ suelo ↔ microclima.** La vegetación publica cobertura y aporte de materia orgánica (en kg por celda y paso, el total); suelo y clima solo la leen, y suelo publica a vegetación la salud 0–100 que esta lee como fertilidad. Estado (2026-11-27): suelo y vegetación tienen especificación en borrador, con el contrato S1–S6 (regla 15 de suelo) alineado entre las dos. El microclima (`mundo/clima`, aprobado) lee la cobertura que vegetación cerró en la fase 3 del día y publica su foto en la fase 5; vegetación la lee en los pasos siguientes. Suelo lee el aporte y la cobertura del día anterior (un día de retraso). No hay ciclo dentro del paso.
4. **Salud ↔ ciclo de vida.** Ciclo de vida es dueño de la edad y de la muerte; salud le entrega un riesgo de muerte.
5. **Ánimo ↔ trabajo.** Ánimo publica un modificador de eficiencia; trabajo lo lee sin definir sus reglas.
6. **Tecnologías ↔ casi todo.** Cada subsistema declara qué contenido requiere qué tecnología (por ID de texto); `tecnologias` se diseña al final del grupo de progresión.
7. **Bloque fundacional ↔ obras, clima y tiempo.** Para que el bloque se valide primero (decisión del usuario, 2026-11-21):
   - Terraformación y caminos definen qué cambia en el terreno y piden la ejecución a `construccion/obras` mediante un contrato. Hasta que obras exista, el cambio se aplica directamente en un modo de validación.
   - Hidrología recibe lluvia y evaporación por estación mediante un contrato con clima y tiempo, con valores fijos en `data/` para validar. Desde el 2026-11-26 clima tiene especificación (borrador): el clima regional es fijo en `data/` y no depende del valle, así que el bloque se sigue validando con él tal cual (tipo de año, tormentas y ET0 de clima).
8. **Generación ↔ vegetación.** Generación coloca la vegetación inicial usando la viabilidad de cada especie, que es de vegetación; vegetación lee el terreno generado. Contrato provisional (usuario, 2026-11-21): una lista en `data/` de especies de arranque y dispersas, con condiciones simples de sustrato y distancia al cauce. Estado (2026-11-27): vegetación tiene especificación en borrador, con la condición de colocación (F4) y el rango de edades de colocación adulto de las especies de arranque; el contrato sigue vigente hasta que vegetación se apruebe.
9. **Hidrología ↔ clima (microclima)** (2026-11-26). Hidrología lee de clima el tipo de año, la tormenta del día y la ET0; el microclima de clima lee la lámina y la humedad del suelo que hidrología cerró en la fase 3. Se rompe por el orden del paso (`partida/tiempo`, regla 12): clima cambia en la fase 5 con lo cerrado en la fase 3, e hidrología lo lee en los pasos siguientes. El clima regional no depende del valle.
10. **Atributos ↔ ciclo de vida** (2026-11-26). Ciclo de vida es dueño de la edad, el nacimiento y la muerte; atributos, de los valores (innatos, ganancia y declive) y de la Salud efectiva que ciclo de vida lee para el riesgo de muerte. Contrato provisional en `colonos/atributos-y-habilidades` hasta que ciclo de vida tenga especificación.
11. **Atributos ↔ trabajo** (2026-11-26). Trabajo es dueño de las horas y los puestos, y entrega a atributos las horas por puesto y día; atributos es dueño de los valores y la habilidad base, que trabajo lee para la eficiencia. Contrato provisional en `colonos/atributos-y-habilidades` hasta que trabajo tenga especificación.

## Cuellos de botella y riesgos

**Cuellos de botella** (muchos dependen de ellos): recursos y materiales, tiempo, generación del mapa, hidrología, suelo, zonas, trabajo, obras y herramientas de trazado.

**Hojas** (se pueden recortar o retrasar sin romper a otros): ocio, ayuda, avisos, electricidad, ruinas, guardado, fauna.

**Riesgos**
- El agua es la investigación más crítica del proyecto (R-04): condiciona la estructura del terreno, el rendimiento y la agricultura.
- Terraformación completa en el MVP y canales sobre la rejilla del terreno (R-06): coste de enviar cada edición al render y calidad de los canales. La cadena R-04 → R-06 → terraformación es el mayor riesgo de bloqueo; por eso el spike conjunto va antes de aprobar las especificaciones fundacionales.
- El ciclo agrícola del MVP se cierra con compost y ceniza aplicados por la tarea `abonar` (2026-11-30); su tasa y `horas_abonar_m2` son provisionales hasta el soak.
- Comida del primer año (revisión cruzada E-A1/E-A2): margen del mijo ~10 % y hueco de hambre de los días 31–76; se mide en el soak del año 1 con heladas antes de decidir una segunda ventana de siembra.
- Rendimiento con cientos de colonos individuales (D2) y su desplazamiento.
- Planta libre aplazada: hay que diseñar los edificios rectangulares sin cerrar el camino a la planta libre (D8).
- La decoración autónoma y el ocio pueden derivar en un simulador de vida de colonos (límite de D31).
- `estado-ecologico` no debe convertirse en una puntuación (D4, pilar 1).
- Si se simplifica la simulación por rendimiento, se baja el detalle, no el carácter local y visible del efecto (pilar 1).

## Orden de diseño recomendado

Esfuerzo relativo de diseño: S, M, L.

| Orden | Subsistema | Prioridad | Capa | Agente responsable | Esfuerzo estimado |
|---|---|---|---|---|---|
| 1 | mundo/generacion-del-mapa | MVP (fundacional) | Base | world-builder (+ technical-director, R-01) | L |
| 2 | agua/hidrologia (junto con 1) | MVP (fundacional) | Núcleo | world-builder (+ technical-director, R-04) | L |
| 3 | mundo/terraformacion | MVP (fundacional) | Funcionalidad | world-builder | L |
| 4 | logistica/caminos | MVP (fundacional) | Funcionalidad | economy-designer (+ world-builder) | M |
| 5 | interfaz/herramientas-de-trazado (base: caminos y terreno) | MVP | Presentación | ux-designer | M |
| 6 | interfaz/camara-y-controles | MVP | Presentación | ux-designer | S |
| 7 | partida/tiempo (tras el `/prototype` de D18) | MVP | Base | systems-designer | L (revisión del 2026-11-24; era S) |
| 8 | produccion/recursos-y-materiales | MVP | Base | economy-designer | M |
| 9 | mundo/clima | MVP | Núcleo | world-builder | M |
| 10 | mundo/suelo | MVP | Núcleo | world-builder | L |
| 11 | ecologia/vegetacion | MVP | Núcleo | world-builder | L |
| 12 | produccion/zonas | MVP | Núcleo | economy-designer | M |
| 13 | construccion/obras | MVP | Núcleo | economy-designer | M |
| 14 | colonos/necesidades | MVP | Núcleo | systems-designer | M |
| 15 | colonos/atributos-y-habilidades | MVP | Núcleo | systems-designer | M |
| 16 | colonos/trabajo | MVP | Núcleo | systems-designer (+ ai-programmer) | M |
| 17 | colonos/ciclo-de-vida | MVP | Núcleo | systems-designer | M |
| 18 | construccion/edificios | MVP | Núcleo | systems-designer | M |
| 19 | produccion/procesos-y-subproductos | MVP | Núcleo | economy-designer | M |
| 20 | produccion/recoleccion | MVP | Núcleo | economy-designer | M |
| 20b | produccion/mineria (junto con 20, para fijar la frontera) | MVP (provisional) | Núcleo | economy-designer (+ world-builder) | M |
| 21 | logistica/almacenamiento | MVP | Núcleo | economy-designer | S |
| 22 | logistica/transporte | MVP | Núcleo | economy-designer | M |
| 22b | colonos/transporte (junto con 22, para fijar la frontera) | MVP | Núcleo | systems-designer (+ ai-programmer) | M |
| 23 | agua/obras-hidraulicas | MVP | Funcionalidad | world-builder | L |
| 24 | agua/riego | MVP | Funcionalidad | world-builder | M |
| 25 | interfaz/herramientas-de-trazado (extensión: canales, zonas y edificios) | MVP | Presentación | ux-designer | M |
| 26 | agricultura/cultivos | MVP | Funcionalidad | economy-designer (+ world-builder) | M |
| 27 | partida/inicio-y-fin | MVP | Funcionalidad | systems-designer | S |
| 28 | interfaz/capas-de-informacion | MVP | Presentación | ux-designer | M |
| 29 | interfaz/avisos | MVP | Presentación | ux-designer | S |
| 30 | colonos/animo | Vertical slice | Funcionalidad | systems-designer | M |
| 31 | colonos/nutricion | Vertical slice | Funcionalidad | systems-designer | S |
| 32 | produccion/cocina | Vertical slice | Funcionalidad | economy-designer | M |
| 33 | colonos/salud | Vertical slice | Funcionalidad | systems-designer | L |
| 34 | agricultura/ganaderia | Vertical slice | Funcionalidad | economy-designer | M |
| 35 | produccion/herramientas | Vertical slice | Funcionalidad | economy-designer | M |
| 36 | ecologia/reforestacion | Vertical slice | Funcionalidad | world-builder | M |
| 37 | ecologia/estado-ecologico | Vertical slice | Funcionalidad | world-builder | M |
| 38 | progresion/investigacion | Vertical slice | Funcionalidad | systems-designer | M |
| 39 | progresion/ruinas | Vertical slice | Funcionalidad | world-builder | S |
| 40 | progresion/tecnologias | Vertical slice | Funcionalidad | economy-designer | L |
| 41 | partida/guardado | Vertical slice (parte MVP) | Presentación | ux-designer | S |
| 42 | partida/opciones-y-mods | Vertical slice | Presentación | ux-designer | S |
| 43 | interfaz/ayuda | Vertical slice | Presentación | ux-designer | M |
| 44 | ecologia/fauna | Alpha | Funcionalidad | world-builder | M |
| 45 | energia/mecanica | Alpha | Funcionalidad | economy-designer | M |
| 46 | energia/vapor-y-carbon | Alpha | Funcionalidad | economy-designer | M |
| 47 | colonos/ocio | MVP (mínimo) y Alpha | Funcionalidad | systems-designer | M |
| 48 | energia/electricidad | Visión completa | Funcionalidad | economy-designer | M |
| 49 | interfaz/idioma-y-textos | MVP | Presentación | ux-designer | S |

Notas del orden:
- Un subsistema nuevo, `produccion/mineria` (20b), por decisión del usuario del 2026-11-27: las canteras y la arcilla no son de terraformación ni de recolección.
- Una fila de más que de subsistemas: `interfaz/herramientas-de-trazado` se diseña en dos partes (base en el 5, extensión en el 25) dentro de la misma carpeta y especificación.
- 1 a 4 son el bloque fundacional. Se escriben como intención y contratos; después va el spike conjunto de R-01, R-04 y R-06, y sus resultados cierran las cifras antes de aprobar las especificaciones.
- La base de las herramientas de trazado (5) va justo detrás porque terraformación y caminos se dibujan con ella. La extensión (25) espera a obras hidráulicas, zonas y edificios.
- El `/prototype` de la duración del día y del año (D18) se hace pronto, en paralelo con el bloque fundacional, para que `partida/tiempo` (7) no bloquee a clima, suelo y cultivos.
- Tiempo, recursos y clima (7 a 9) cumplen los contratos que el bloque fundacional usa para validarse.
- Suelo (10) se diseña después de hidrología y lee de ella la humedad del suelo como parámetro.
- Al implementar, el bloque fundacional se construye y se valida antes que cualquier otro subsistema.

## Preguntas abiertas

1. **[PREGUNTA]** Planta libre de edificios (D8, R-03): queda como trabajo futuro sin nivel. ¿Cuándo se decide su nivel?
2. **[PREGUNTA]** ¿Quién elige el lugar del árbol del difunto (D36)? Se decide en `colonos/ciclo-de-vida`.
3. Cerrada el 2026-11-24 (duración del día y del año, D18): ver "Cerradas" abajo. El número se conserva para no romper las referencias.
4. Cerrada el 2026-11-27 (usuario, confirmado con las decisiones recomendadas sobre `colonos/necesidades`): en el MVP la comida es genérica y la variedad de la dieta llega con `colonos/nutricion` (vertical slice). El número se conserva para no romper las referencias.

Cerradas: duración del día y del año y velocidades (D18), con el prototipo `prototypes/duracion-del-dia` (PROCEED, 2026-11-24) y la especificación `partida/tiempo`. Validación del bloque fundacional con terraformación y caminos aplicados directamente, sin colonos, y con lluvia y evaporación fijas en `data/` hasta que existan obras, clima y tiempo (usuario, 2026-11-21; ver ciclo 7).
