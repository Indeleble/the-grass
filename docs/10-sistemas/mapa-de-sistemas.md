---
titulo: Mapa de sistemas
sistema: transversal
estado: borrador
fecha: 2026-11-21
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/trazabilidad-borradores.md
  - docs/30-investigacion/revision-arbol-sistemas-2026-11-21.md
---

# Mapa de sistemas

## Resumen

- 46 subsistemas en el árbol y uno pendiente de crear (`partida/opciones-y-mods`, aceptado por el usuario el 2026-11-21; lo crea `/desglosar-vision`).
- Capas: Base 3, Núcleo 16, Funcionalidad 21, Presentación 7.
- Prioridad: MVP 28, Vertical slice 14, Alpha 4, Visión completa 1. Algunas partes de subsistemas se aplazan dentro de ellos (ver "Partes aplazadas").
- Ninguna especificación escrita todavía.
- Prioridades decididas con el usuario el 2026-11-21, a partir del orden de protección de los pilares (1 > 3 > 2 > 5 > 4) y de la revisión del creative-director.

### Bloque fundacional

**Generación del mapa, hidrología, terraformación y caminos son la base sobre la que funciona el resto del juego** (decisión del usuario, 2026-11-21). Son lo primero que se diseña y, al llegar a la implementación, lo primero que se construye y se valida. Ningún otro subsistema se implementa antes de que este bloque esté validado.

Motivo: todo lo demás se asienta en el terreno y el agua que dejan estas cuatro partes. El suelo, la vegetación, los cultivos, las zonas, los edificios y el transporte leen el relieve, el agua y los caminos. Es además donde están los riesgos técnicos mayores (R-01, R-04, R-06).

Las dependencias del bloque hacia fuera se cubren con contratos para que pueda validarse solo (ver "Ciclos y cómo se rompen", punto 7).

## Sistemas y subsistemas

Estado de la especificación leído de las cabeceras: no existe ningún `especificacion.md`.

| # | Sistema/subsistema | Capa | Prioridad | Estado de la especificación | Depende de |
|---|---|---|---|---|---|
| 1 | partida/tiempo | Base | MVP | sin especificación | — |
| 2 | produccion/recursos-y-materiales | Base | MVP | sin especificación | — |
| 3 | mundo/generacion-del-mapa | Base | MVP (fundacional) | sin especificación | — (ciclo con hidrología, ver 1) |
| 4 | mundo/clima | Núcleo | MVP | sin especificación | tiempo |
| 5 | agua/hidrologia | Núcleo | MVP (fundacional) | sin especificación | generación, clima, tiempo |
| 6 | mundo/suelo | Núcleo | MVP | sin especificación | hidrología, clima, recursos |
| 7 | ecologia/vegetacion | Núcleo | MVP | sin especificación | suelo, hidrología, clima |
| 8 | produccion/zonas | Núcleo | MVP | sin especificación | generación, recursos |
| 9 | colonos/atributos-y-habilidades | Núcleo | MVP | sin especificación | tiempo |
| 10 | colonos/necesidades | Núcleo | MVP | sin especificación | tiempo, recursos |
| 11 | colonos/trabajo | Núcleo | MVP | sin especificación | zonas, atributos, necesidades |
| 12 | colonos/ciclo-de-vida | Núcleo | MVP | sin especificación | atributos, necesidades, tiempo |
| 13 | construccion/obras | Núcleo | MVP | sin especificación | recursos, trabajo, generación |
| 14 | construccion/edificios | Núcleo | MVP (rectangular) | sin especificación | obras, zonas |
| 15 | produccion/procesos-y-subproductos | Núcleo | MVP (mínimo) | sin especificación | recursos, zonas |
| 16 | produccion/recoleccion | Núcleo | MVP | sin especificación | generación, vegetación, zonas, trabajo |
| 17 | logistica/almacenamiento | Núcleo | MVP | sin especificación | recursos, zonas |
| 18 | logistica/caminos | Núcleo | MVP (fundacional) | sin especificación | generación, obras |
| 19 | logistica/transporte | Núcleo | MVP (a pie) | sin especificación | almacenamiento, caminos, trabajo |
| 20 | mundo/terraformacion | Funcionalidad | MVP (fundacional, completa) | sin especificación | obras, generación, hidrología |
| 21 | agua/obras-hidraulicas | Funcionalidad | MVP | sin especificación | hidrología, obras, terraformación |
| 22 | agua/riego | Funcionalidad | MVP | sin especificación | obras hidráulicas, suelo |
| 23 | agricultura/cultivos | Funcionalidad | MVP | sin especificación | suelo, hidrología, clima, zonas, trabajo (riego cuando exista) |
| 24 | partida/inicio-y-fin | Funcionalidad | MVP | sin especificación | generación, ciclo de vida, recursos |
| 25 | agricultura/ganaderia | Funcionalidad | Vertical slice | sin especificación | cultivos, vegetación, suelo |
| 26 | ecologia/reforestacion | Funcionalidad | Vertical slice | sin especificación | vegetación, obras, zonas |
| 27 | ecologia/estado-ecologico | Funcionalidad | Vertical slice | sin especificación | suelo, vegetación, fauna, clima, hidrología |
| 28 | colonos/nutricion | Funcionalidad | Vertical slice | sin especificación | recursos |
| 29 | produccion/cocina | Funcionalidad | Vertical slice | sin especificación | procesos, nutrición |
| 30 | colonos/salud | Funcionalidad | Vertical slice | sin especificación | necesidades, nutrición, edificios, clima (humo y polvo), procesos (residuos) |
| 31 | colonos/animo | Funcionalidad | Vertical slice | sin especificación | necesidades, edificios, estado ecológico |
| 32 | produccion/herramientas | Funcionalidad | Vertical slice | sin especificación | recursos, procesos, trabajo |
| 33 | progresion/investigacion | Funcionalidad | Vertical slice | sin especificación | trabajo, atributos, edificios |
| 34 | progresion/tecnologias | Funcionalidad | Vertical slice | sin especificación | investigación, recursos |
| 35 | progresion/ruinas | Funcionalidad | Vertical slice | sin especificación | generación, recolección, investigación |
| 36 | ecologia/fauna | Funcionalidad | Alpha | sin especificación | vegetación, hidrología |
| 37 | energia/mecanica | Funcionalidad | Alpha | sin especificación | hidrología (caudal), clima (viento), ganadería, procesos |
| 38 | energia/vapor-y-carbon | Funcionalidad | Alpha | sin especificación | recolección (leña), procesos, clima, salud |
| 39 | colonos/ocio | Funcionalidad | Alpha | sin especificación | necesidades, ánimo, edificios, cocina |
| 40 | energia/electricidad | Funcionalidad | Visión completa | sin especificación | mecánica, vapor |
| 41 | interfaz/camara-y-controles | Presentación | MVP | sin especificación | generación |
| 42 | interfaz/herramientas-de-trazado | Presentación | MVP | sin especificación | caminos, obras hidráulicas, terraformación, zonas, edificios |
| 43 | interfaz/capas-de-informacion | Presentación | MVP (agua y suelo) | sin especificación | hidrología, suelo, estado ecológico (cuando exista) |
| 44 | interfaz/avisos | Presentación | MVP (críticos) | sin especificación | salud, hidrología, ciclo de vida y otros |
| 45 | interfaz/ayuda | Presentación | Vertical slice | sin especificación | todos |
| 46 | partida/guardado | Presentación | Vertical slice | sin especificación | todos |
| 47 | partida/opciones-y-mods | Presentación | Vertical slice | carpeta pendiente de crear | guardado |

### Partes aplazadas dentro de un subsistema

| Subsistema | En su prioridad | Más adelante |
|---|---|---|
| construccion/edificios | Planta rectangular | Planta libre con muros y tejado generados (D8, R-03): trabajo futuro sin nivel asignado |
| logistica/transporte | A pie (MVP) | Animales de carga y carros (Alpha); ferrocarril de vapor (Visión completa) |
| colonos/salud | Prevención y herboristería (Vertical slice) | Enfermería (Alpha); hospital y quirófano (Visión completa) |
| produccion/cocina | Cocina básica (Vertical slice) | Taberna y fermentación (Visión completa) |
| colonos/ocio | Ocio básico y socializar (Alpha) | Variedad de formas de ocio (Visión completa) |
| progresion/tecnologias | Pocas tecnologías que muestren el pilar 4 (Vertical slice) | Catálogo completo hasta la electricidad temprana y la química básica |
| produccion/procesos-y-subproductos | Procesos mínimos (MVP) | Red completa de subproductos y residuos (D33) |
| colonos/necesidades | Comida genérica (MVP) | La variedad de la dieta llega con nutrición (Vertical slice); ver pregunta 5 |

### Dueños de condiciones transversales

- Humo y polvo locales (D32): `mundo/clima`, como parte del microclima local. Lo leen salud y ánimo.
- Residuos acumulados (D33): `produccion/procesos-y-subproductos`. Lo leen salud, suelo, fauna (plagas) y ánimo.
- Desplazamiento de colonos: `logistica/caminos` define el efecto del terreno y de los caminos; el algoritmo de rutas va a arquitectura.

## Dependencias (por capas)

- **Base:** tiempo, recursos y materiales, generación del mapa (relieve, manantial, yacimientos).
- **Núcleo:** la columna de la simulación: clima, hidrología, suelo, vegetación; zonas, obras, edificios, procesos, recolección, almacenamiento, caminos, transporte; atributos, necesidades, trabajo, ciclo de vida.
- **Funcionalidad:** lo que se apoya en el núcleo: terraformación, obras hidráulicas, riego, cultivos, ganadería, reforestación, fauna, estado ecológico; nutrición, cocina, salud, ánimo, ocio, herramientas; energía; progresión; inicio y fin.
- **Presentación:** cámara y controles, herramientas de trazado, capas de información, avisos, ayuda, guardado, opciones y mods.
- **Pulido:** ningún subsistema propio; cada especificación lo recoge en su sección de respuesta visual.

Acoplamientos confirmados por el usuario (2026-11-21): generación y agua comparten la rejilla del terreno (R-01, R-04); agua y suelo se diseñan acoplados (R-05).

## Ciclos y cómo se rompen

1. **Generación ↔ hidrología** (R-01, R-04). Los ríos y lagos generados son el estado inicial del agua. Se diseñan juntos y se fija qué entrega el generador a la hidrología.
2. **Hidrología ↔ suelo** (R-05). El agua da infiltración al suelo y la humedad del suelo frena la escorrentía. Diseño simultáneo; el contrato "infiltración y humedad" vive en hidrología.
3. **Vegetación ↔ suelo ↔ microclima.** La vegetación publica cobertura y materia orgánica; suelo y clima solo la leen.
4. **Salud ↔ ciclo de vida.** Ciclo de vida es dueño de la edad y de la muerte; salud le entrega un riesgo de muerte.
5. **Ánimo ↔ trabajo.** Ánimo publica un modificador de eficiencia; trabajo lo lee sin definir sus reglas.
6. **Tecnologías ↔ casi todo.** Cada subsistema declara qué contenido requiere qué tecnología (por ID de texto); `tecnologias` se diseña al final del grupo de progresión.
7. **Bloque fundacional ↔ obras, clima y tiempo.** Para que el bloque se valide primero (propuesta, ver pregunta 1):
   - Terraformación y caminos definen qué cambia en el terreno y piden la ejecución a `construccion/obras` mediante un contrato. Hasta que obras exista, el cambio se aplica directamente en un modo de validación.
   - Hidrología recibe lluvia y evaporación por estación mediante un contrato con clima y tiempo, con valores fijos en `data/` para validar.

## Cuellos de botella y riesgos

**Cuellos de botella** (muchos dependen de ellos): recursos y materiales, tiempo, generación del mapa, hidrología, suelo, zonas, trabajo, obras y herramientas de trazado.

**Hojas** (se pueden recortar o retrasar sin romper a otros): ocio, ayuda, avisos, electricidad, ruinas, guardado, fauna.

**Riesgos**
- El agua es la investigación más crítica del proyecto (R-04): condiciona la estructura del terreno, el rendimiento y la agricultura.
- Terraformación completa en el MVP y canales sobre la rejilla del terreno (R-06): coste de enviar cada edición al render y calidad de los canales.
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
| 4 | logistica/caminos | MVP (fundacional) | Núcleo | economy-designer (+ world-builder) | M |
| 5 | interfaz/herramientas-de-trazado | MVP | Presentación | ux-designer | L |
| 6 | interfaz/camara-y-controles | MVP | Presentación | ux-designer | S |
| 7 | partida/tiempo | MVP | Base | systems-designer | S |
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
| 21 | logistica/almacenamiento | MVP | Núcleo | economy-designer | S |
| 22 | logistica/transporte | MVP | Núcleo | economy-designer | M |
| 23 | agua/obras-hidraulicas | MVP | Funcionalidad | world-builder | L |
| 24 | agua/riego | MVP | Funcionalidad | world-builder | M |
| 25 | agricultura/cultivos | MVP | Funcionalidad | economy-designer (+ world-builder) | M |
| 26 | partida/inicio-y-fin | MVP | Funcionalidad | systems-designer | S |
| 27 | interfaz/capas-de-informacion | MVP | Presentación | ux-designer | M |
| 28 | interfaz/avisos | MVP | Presentación | ux-designer | S |
| 29 | colonos/animo | Vertical slice | Funcionalidad | systems-designer | M |
| 30 | colonos/nutricion | Vertical slice | Funcionalidad | systems-designer | S |
| 31 | produccion/cocina | Vertical slice | Funcionalidad | economy-designer | M |
| 32 | colonos/salud | Vertical slice | Funcionalidad | systems-designer | L |
| 33 | agricultura/ganaderia | Vertical slice | Funcionalidad | economy-designer | M |
| 34 | produccion/herramientas | Vertical slice | Funcionalidad | economy-designer | M |
| 35 | ecologia/reforestacion | Vertical slice | Funcionalidad | world-builder | M |
| 36 | ecologia/estado-ecologico | Vertical slice | Funcionalidad | world-builder | M |
| 37 | progresion/investigacion | Vertical slice | Funcionalidad | systems-designer | M |
| 38 | progresion/ruinas | Vertical slice | Funcionalidad | world-builder | S |
| 39 | progresion/tecnologias | Vertical slice | Funcionalidad | economy-designer | L |
| 40 | partida/guardado | Vertical slice | Presentación | ux-designer | S |
| 41 | partida/opciones-y-mods | Vertical slice | Presentación | ux-designer | S |
| 42 | interfaz/ayuda | Vertical slice | Presentación | ux-designer | M |
| 43 | ecologia/fauna | Alpha | Funcionalidad | world-builder | M |
| 44 | energia/mecanica | Alpha | Funcionalidad | economy-designer | M |
| 45 | energia/vapor-y-carbon | Alpha | Funcionalidad | economy-designer | M |
| 46 | colonos/ocio | Alpha | Funcionalidad | systems-designer | M |
| 47 | energia/electricidad | Visión completa | Funcionalidad | economy-designer | M |

Notas del orden:
- 1 a 4 son el bloque fundacional. Las herramientas de trazado (5) van justo detrás porque terraformación y caminos se dibujan con ellas.
- Tiempo, recursos y clima (7 a 9) cumplen los contratos que el bloque fundacional usa para validarse.
- Al implementar, el bloque fundacional se construye y se valida antes que cualquier otro subsistema.

## Preguntas abiertas

1. **[PREGUNTA]** Contratos del bloque fundacional (ciclo 7): ¿se valida con terraformación y caminos aplicados directamente (sin colonos) y con lluvia y evaporación fijas en `data/` hasta que existan obras, clima y tiempo?
2. **[PREGUNTA]** Planta libre de edificios (D8, R-03): queda como trabajo futuro sin nivel. ¿Cuándo se decide su nivel?
3. **[PREGUNTA]** ¿Quién elige el lugar del árbol del difunto (D36)? Se decide en `colonos/ciclo-de-vida`.
4. **[PREGUNTA]** Duración del día y del año y velocidades (D18): se decide con un `/prototype`, y afecta a `partida/tiempo`.
5. **[PREGUNTA]** En el MVP, ¿la comida es genérica y la variedad de la dieta llega con `colonos/nutricion` en el vertical slice? (propuesta del mapa).
