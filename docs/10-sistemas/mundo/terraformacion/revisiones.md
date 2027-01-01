---
titulo: Revisiones — Terraformación
sistema: mundo/terraformacion
estado: borrador
fecha: 2026-11-26
relacionados:
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/pruebas.md
---

# Revisiones — Terraformación

## Cambio admin (2026-12-24): muro oblicuo y coronación de la presa
Decisiones del usuario, 2026-12-24. Regla 9: la cara, el material y el trabajo de un muro siguen la línea dibujada (TD-482). Regla 9a: la coronación marcada al empezar es «plana por arriba», con C = suelo del primer punto + altura, y el muro llega al suelo en todo su recorrido. Regla 9b y M7 ajustadas; `pruebas.md`: CA-100, CA-117, CA-118 y CA-129. Informe: `production/informes/cambios-de-diseno/2026-12-24-muro-y-union-en-curva.md`. Sin cambio de `estado`.

## Cambio admin (2026-12-14): D105 a D108
Aprobado por el usuario. D106 (esquinas en L y en T) y D107 (ampliar torciendo en el extremo) cambian lo aplicado el mismo día; D105 y D108 lo confirman. Aceptadas M11, M12 y que la orden de la 036 envía la cota. Especificación: reglas 9 y 9b, casos límite, pendiente de arquitectura y preguntas; queda M10 (altura de los segmentos nuevos; torcer solo desde un extremo). `pruebas.md`: CA-109 y CA-125 reescritos; CA-129 nuevo. Herramientas de trazado: regla 23, preguntas 17 y 18 cerradas, CA-108 reescrito y CA-109 nuevo. Historias: 032-1, 033, 034, 036 y 037 ajustadas; 038 nueva (la orientación pasa a cada sección). Sin cambio de `estado`.

## Cambio admin (2026-12-14): D94 a D102 y correcciones de la revisión de muros
Aprobado por el usuario. D94 (apoyo: solo descalzar; sustituye a D65), D95 (los dos lados; sustituye a D88 y cierra M3), D96 a D98 (P3 a P5) y D99 a D102 (pipeta de cota en muros y relleno). Corregidos B1 a B4, I1 a I8 y los menores. Especificación: reglas 1, 9, 9a, 9b, 9c y 12, F5, casos límite, interfaz, pendiente de arquitectura y preguntas M8 a M12 (recomendadas aplicadas). `pruebas.md`: CA-48, CA-94a, CA-94b, CA-100, CA-102, CA-103, CA-106, CA-107, CA-109, CA-111, CA-112 y CA-116 reescritos; CA-120 a CA-128 nuevos. Herramientas de trazado: reglas 3, 19 y 23, casos límite y preguntas 17 y 18; CA-104 reescrito y CA-105 a CA-108 nuevos. Historias 022 y 027 a 036 revisadas contra el código; la 028 se reescribe (cambia lo implementado en 012-2, 012b-2 y 012b-3); 037 nueva. Motivo nuevo `wall_too_low` en el glosario. Sin cambio de `estado`.

## Revisión — 2026-12-14 (muros: edición, apilado, muro libre y coronación) — Verdict: NEEDS REVISION (parcial)
Lean, sin especialistas, sesión `r148-revision`, solo documentos (sin build ni tests). Alcance: lo añadido el 2026-12-14 por D82–D89, D92 y D93 en la especificación (reglas 9, 9a, 9b, 9c y 12, F5, estados, casos límite, interfaz, M1–M7) y en `pruebas.md` (CA-62, CA-73, CA-100–CA-119); en `interfaz/herramientas-de-trazado` (regla 6, regla 23, tablas, fichas, pregunta 16, CA-100–CA-104), y las historias 027–036. Comprobado contra `Walls.cs`, `WallDemolition.cs`, `DemolishWall.cs`, `CommittedEarth.cs`, `ReserveEarth.cs`, `ApplySegmentHandler.cs`, `CancelWorkOrderHandler.cs` y `data/world/terraforming/terraforming.jsonc`.

**Veredicto por partes.** Pueden seguir sin esperar: 027, 029, 034 y 036, con las correcciones menores de abajo. Necesitan antes una decisión: 028, 030-1, 030-2, 032-1, 032-2 y 035 (B1 y B2). Los números de CA-100, CA-104, CA-106, CA-113, CA-117 y CA-118 cuadran con `data/` (piedra 0,5 m³/m², 4 h/m² al levantar, 2 h/m² al demoler, máximo 3 m; madera, máximo 1,5 m).

### Lo que bloquea
- **B1. El apoyo del lado alto no encaja con el muro libre, la subida ni la pila (física y bloqueo).** La regla 9 (D65) dice que cortar junto al lado alto dejando la cota por debajo de la coronación le quita el apoyo. Eso supone que el terreno del lado alto llega a la coronación, que era cierto cuando todo muro medía su desnivel. Ya no:
  - un muro libre se tiene en pie solo (D87), pero en cuanto se rellena un poco el lado A, quitar ese relleno, que lo devuelve al estado que el juego acepta, da `muro_sin_apoyo` (CA-102);
  - con un relleno parcial, o tras **subir** un muro de contención por encima de la tierra que sujeta, o con un muro **apilado** encima (CA-116), el terreno del lado alto ya está por debajo de la coronación: cualquier corte en las celdas vecinas de ese lado, aunque sea de 1 cm, queda prohibido. El jugador no puede tocar nada junto a un muro que ha subido.
  - Corrección recomendada (pregunta P1): que solo descalzar (cortar por debajo de la base) quite el apoyo, para todos los muros. Así el muro libre, la subida y la pila son coherentes, y el lado alto deja de influir en el apoyo; solo sirve para saber qué talud corta una bajada o una demolición, y se puede deducir del terreno en el momento (sin guardar historia en el estado ni en el hash).
- **B2. La regla del lado alto de 9a se contradice consigo misma.** Con rellenos sucesivos gana el primero («lo sigue siendo mientras lo esté»), aunque luego el otro lado quede más alto; con rellenos a la vez gana el más alto (y CA-103 lo da por bueno). Físicamente, el lado que empuja es el más alto. Corrección recomendada: el lado alto es siempre el que tiene el terreno más alto sobre la base, y ninguno si están iguales o ninguno pasa de la base (pregunta P2). Con P1 (recomendada) esto solo afecta al talud de bajar y demoler. CA-103 debe decir cómo se observa (qué corte se admite en cada lado), porque «A es el alto» no se ve desde fuera.
- **B3. «Subir» y «bajar» a «la nueva altura» no está definido para un muro de alturas distintas.** En una ladera, un muro de contención mide 1 m en un extremo y 2 m en el otro (CA-72). La especificación (9b) dice «más altura» y la herramienta «piden la nueva altura»; solo para el muro plano dice que todos se mueven por igual. CA-104 y CA-106 solo prueban muros de altura uniforme. Tampoco está dicho qué pasa al bajar un muro plano más de lo que mide su segmento más corto (ese segmento llegaría a 0). Corrección recomendada (pregunta P3): subir y bajar mueven todos los segmentos elegidos la misma cantidad; si un segmento llega a 0 o pasa del máximo, la edición no es construible con su motivo. Añadir un CA con un muro de alturas distintas y otro con el segmento más corto de un muro plano.
- **B4. Las historias no cubren dos archivos que hay que tocar (comprobado en el código).**
  - El lado alto que deduce la 028 no llega a la demolición: `WallDemolition` corta el talud hacia `wall.HighSide`, el que se fijó al dibujar. La 033 dice que recortar «ya lo cubre» `terraforming.demolish_wall` (CA-108, con muro libre), pero ninguna historia antes de la 032-1 toca `WallDemolition.cs`. Corrección: que la 028 incluya `WallDemolition.cs` (le cabe: 4 de 6), o que la 033 pase a depender de la 032-1.
  - Una edición es otro encargo, y `CommittedEarth.WallNeeds(orders, …, segment.Order)` busca los muros del encargo: un encargo de subir no tiene muros propios. `ReserveEarth.cs` (líneas 137 y 152) lo llama también; la 030-2 no lo lista. Con él son 6 archivos de `src/`: cabe justo, pero hay que añadirlo.

### Importantes (no bloquean, corregir antes de implementar la historia afectada)
- **I1. Referencia rota del material al demoler.** La regla 9 (Demoler, Material) dice «va al acopio, como el del muro sin lados (regla 12)», y la regla 12 ya no tiene muro sin lados (D92). Bajar y recortar heredan esa regla (D86), así que el destino del material recuperado queda sin definir por escrito. Corrección: escribir la regla directamente (por ejemplo, «al acopio más cercano a la sección, regla 5») y aplicarla a bajar y recortar.
- **I2. «Vuelve al acopio» contra la regla 12.** D89, la regla 9b, la regla 12 (Muros) y CA-111 dicen que el material reservado sin usar «vuelve al acopio»; la regla general de cancelar dice que lo reservado que no ha salido vuelve a su origen sin moverse (que puede ser las existencias de la colonia), y lo que va en camino, al acopio más cercano. Corrección: decir «vuelve como en cualquier cancelación (regla 12)» y que CA-111 compruebe el origen.
- **I3. Ediciones simultáneas sobre el mismo muro.** CA-110 solo rechaza la edición cuando el encargo **original** del muro está sin terminar. No se dice qué pasa con dos encargos a la vez sobre los mismos segmentos (subir y bajar, subir y demoler). Probablemente los cubre el solape de huellas de la regla 11 si la huella de una edición incluye las celdas del muro, pero no está escrito. Ojo con el código: `WallDemolition.TryFindStanding` encuentra la sección por su celda y su coronación, que una subida cambia. Corrección: escribir que la huella de cualquier edición incluye las celdas de sus segmentos (y así el solape las rechaza), y añadir un CA.
- **I4. Cancelar a medias una ampliación o un apilado.** D89 está probado para subir (CA-111) y bajar (032-2), pero no para ampliar (033) ni apilar (034). La 033 no tiene criterio de cancelación. Corrección: un CA por caso, o decir en la 031 que cubre todas las ediciones.
- **I5. Ampliar: qué es un extremo y qué pasa sin sitio.**
  - Tras una demolición parcial en medio (D75), el muro tiene un hueco: ¿se puede ampliar para rellenarlo?
  - ¿La ampliación puede torcer? El modelo (`Wall`: un `HighSide` para toda la línea, y la longitud de la cara sale de él) solo admite la misma orientación.
  - Una celda nueva cuyo desnivel pasa del máximo del material: en un encargo de área iría talud encima (F5), pero una edición no tiene área.
  - Corrección recomendada: ampliar solo desde las celdas extremas de la línea y los bordes de un hueco, con la misma orientación y el mismo lado alto; si el desnivel pasa del máximo, no es construible (`muro_demasiado_alto`).
- **I6. Muro libre con desnivel natural.** 9a dice «sin desnivel, la altura la pide el jugador». Un muro libre trazado a lo largo de una curva de nivel ya tiene un lado más alto. El código de la 027 lo resuelve («con altura pedida manda la altura»), pero la especificación no lo dice. Corrección: «en un muro libre la altura siempre es la pedida, haya o no desnivel; el lado con terreno más alto es el lado alto desde el principio» (y, si la tierra pasa de la coronación, ¿talud?: ver P4).
- **I7. Esquinas entre muros de encargos distintos.** `celda_con_muro` (027) prohíbe que un muro nuevo comparta una celda con uno terminado. Hoy dos encargos pueden cerrar una esquina compartiendo la celda; desde la 027, no. Es coherente con la regla de un encargo (ya no admite dos muros en una celda), pero cambia lo que el jugador puede hacer (plataformas cerradas con varios encargos). Ver P5.
- **I8. Tres subidas de versión del mismo códec.** 027, 036 y 034 cambian `WallLine` y el códec de `terraforming.confirm`. La 036 avisa; la 034 no. Corrección: que la 034 diga «no va a la vez que la 036» (hoy solo lo dice la 036) y que suba la versión respecto a la última integrada.

### Menores
- CA-100 (terraformación): decir «línea ortogonal»; en diagonal la cara mide √2 por celda y no salen 10 m³ ni 80 h.
- CA-112: añadir material y trabajo del muro apilado (madera 1 m × n celdas), para que el balance de la pila quede probado.
- CA-104 (herramientas): desactivados con `muro_con_carga` también «subir» y «recortar» de los segmentos cargados, no solo «bajar» y «demoler».
- Herramientas, tabla de acciones: «apilar encima» desde el muro de abajo sobre segmentos que ya tienen otro encima no está definido; recomendada: se apila desde la ficha del muro de arriba, y desde el de abajo esos segmentos no se pueden elegir.
- 9c: un muro apilado se apoya en **un solo** muro de abajo (lo implica «desde la ficha»); escribirlo. Tampoco se dice si el de arriba elige coronación (D93); recomendada: sigue la del de abajo.
- Historia 022: la nota de la 035 nombra «alturas pedidas, apilados y ediciones»; faltan la coronación elegida (036) y, si se guarda, el lado alto deducido (028; con P1 y P2 recomendadas no hace falta guardarlo).
- Historias 028, 030-1, 034, 035 y 036 están «Lista» con M3–M7 aplicadas sin confirmar; `/story-readiness` las daría NEEDS WORK hasta que el usuario las confirme.
- Sin contradicción con D75/D81, cancelar (D92) ni los estados: la tabla de estados, la regla 12 y los casos límite están alineados.

### Preguntas para el usuario
- **P1. ¿Qué le quita el apoyo a un muro?** (B1)
  - (a) Solo descalzarlo, cortando por debajo de su base. Quitar tierra de un lado nunca lo tumba, porque un muro libre ya se tiene en pie solo. **Recomendada.**
  - (b) Como hoy: además, cortar junto al lado alto por debajo de la coronación. Consecuencia: junto a un muro subido, apilado o rellenado a medias no se puede cortar nada en ese lado.
  - (c) Como hoy, pero con el límite en el terreno que sujetaba el muro al terminarlo, no en la coronación. Más fiel a la física, pero hay que guardar ese nivel.
- **P2. Si los dos lados de un muro libre tienen tierra, ¿cuál sujeta?** (B2)
  - (a) Siempre el más alto en ese momento. **Recomendada.**
  - (b) El primero que se rellenó, mientras tenga tierra (lo escrito hoy).
  - (c) El que elija el jugador al dibujarlo (la alternativa de M3).
- **P3. Al subir o bajar un muro que no mide lo mismo en todas partes:** (B3)
  - (a) todos los segmentos suben o bajan la misma cantidad; si alguno llega a 0 o pasa del máximo, no se puede. **Recomendada.**
  - (b) todos quedan a la misma altura nueva.
  - (c) todos quedan con la coronación a la misma cota (como un muro plano).
- **P4. Muro libre con más tierra en un lado que su altura** (por ejemplo, un muro de 1 m al pie de un talud natural de 2 m):
  - (a) Se admite: la tierra natural ya estaba ahí y no cambia. **Recomendada.**
  - (b) Lleva talud encima, como F5.
  - (c) No es construible.
- **P5. Esquinas: ¿dos muros de encargos distintos pueden compartir la celda de una esquina?** (I7)
  - (a) No, como dentro de un mismo encargo; la esquina se hace con un solo encargo de área. **Recomendada** por coherencia.
  - (b) Sí, solo si se cruzan en ángulo (lados altos distintos).

## Cambio admin (2026-12-14): D92 y D93
D92 confirma que al cancelar los muros levantados se quedan (M1 cerrada). D93: la coronación del muro libre se elige al construir (regla 9a; M2 cerrada, M7 nueva). `pruebas.md`: CA-117 a CA-119. Historia 036 nueva. Sin cambio de `estado`.

## Cambio admin (2026-12-14): edición y apilado de muros
Decisiones del usuario D81 a D89 (D76, sustituida por D82). Reglas 1, 9, 9a, 9b, 9c y 12, F5, estados, casos límite, interfaz y preguntas abiertas M1 a M6. `pruebas.md`: CA-62 y CA-73 reescritos, CA-100 a CA-116 nuevos. Se retira la excepción del «muro sin lados». Sin cambio de `estado`. Informe: `production/informes/cambios-de-diseno/impacto-2026-12-14-edicion-de-muros.md`.

## Cambio admin (2026-12-13): D65, excavar junto al lado alto de un muro
Decisión del usuario. Regla 9 (apoyo del muro) y caso límite: junto al lado alto se puede cortar mientras la cota no quede por debajo de la coronación. `pruebas.md`: CA-48 (e) precisado y caso (f) nuevo. Sin cambio de `estado`. Informe: `production/informes/cambios-de-diseno/impacto-2026-12-13-corte-junto-a-muro.md`.

## Cambio admin (2026-12-02): ADR-0016 y revisión de arquitectura
Fuente: ADR-0016 (geometría compartida, aprobado el 2026-12-02), sección «Propagaciones». Modo admin; `estado` sin cambios. «Pendiente de arquitectura»: el cálculo incremental del plano fuera del hilo principal queda resuelto en ADR-0016 D9 (resto de TR-terra-011); el tope de ediciones del terreno por fotograma sigue pendiente. Sin cambio de reglas ni de criterios.

## Cambio admin (2026-11-30): revisión cruzada
**IDs duplicados CA-29c/29d** (aviso conocido 3): los dos criterios de obra hidráulica (cara con acequia; tierra de la acequia como acopio) pasan a **CA-29e** y **CA-29f**; los de acopios (excedente repartido; acopio automático) conservan CA-29c y CA-29d. Sin cambio en la especificación (no cita esos IDs). La «columna bajo acequia» no tiene marca `[PREGUNTA]` aquí: la decisión del usuario (2026-11-30, «No construible») ya está en la regla 11.

## Cambio admin (2026-11-30): propagación de obras hidráulicas, riego y capas
Regla 11 (Restricciones): nuevo punto «Obras hidráulicas»: celdas con pozo, shaduf o cara de acequia no admiten siembra ni edificio ni cambio de columna hasta demolerlas, y la tierra excavada de una acequia nace como acopio. Sin cambio de `estado`.

## Cambio admin (2026-11-30): propagación de cultivos/transporte
Fuente: `logistica/transporte` (reglas 1 y 8, pregunta 9; aprobada). `estado: aprobado` se mantiene. Contrato de pedidos, traslados y vaciados confirmado; la tierra de un corte a los rellenos del mismo encargo la llevan sus constructores dentro del coste de transporte de la F3 (regla 4). Dependencias: «provisional» pasa a «confirmado». Sin cambio de fórmulas.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
F3: aclarado que las horas son de referencia en cifras reales y que el avance de obras las rinde ×k (`factor_calendario`); ejemplo de la zanja de F1 recalculado (414 h de referencia = 68 h en sitio con k = 6,0875). CA-25 (116 h) no cambia: es el cálculo del trabajo, no el avance. `estado` sin cambios.

## Cambio admin (2026-12-01): propagación de ADR-0008 y ADR-0010
Regla 6: aclarado que excavar quita siempre desde arriba, primero la pila rellenada y después el material original (techo de la capa derivado de altura y pila, ADR-0008 D3 opción A). Nuevo criterio CA-08c. `estado` sin cambios.

Primera revisión de diseño: 2026-11-23 (abajo, después de los cambios sin revisión que la precedieron). Segunda y tercera: 2026-11-23, al final.

## Cambios sin revisión — 2026-11-22
Por las revisiones segunda y tercera de `interfaz/herramientas-de-trazado` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 8: huella (los taludes y muros que añade un encargo hacia el terreno libre quedan fuera del área; contra un camino con "respetar caminos", dentro y descontados de lo nivelado; la huella de un lote de terraza es la unión de las de sus encargos); una superficie nueva de tierra más empinada que `angulo_talud_max_grados` sin muro no es construible.
- Regla 10: la terraza como lote (sin solape entre sus encargos, muro antes que corte y relleno, se cancelan juntos).
- Regla 11: sin "respetar caminos", el encargo borra la parte del camino que pisa su huella; el margen del río se comprueba con la huella.
- F5 "ajustada", casos límite de solape y de encargo nulo, formas por herramienta; `pruebas.md`: CA-24 a CA-26.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/terraformacion/especificacion.md: ba89bc800e2b20c67f5e55612bcfc2c9c26d9b00
- docs/10-sistemas/mundo/terraformacion/pruebas.md: 087a38c86d625142c2c7a0dafe6e6a226a3cb2f5

## Revisión — 2026-11-23 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: L · Especialistas: world-builder, systems-designer, economy-designer, ux-designer, technical-artist, qa-tester; síntesis: creative-director
Bloqueos: 11 · Recomendaciones: 14 · Veredicto anterior resuelto: primera
Resumen: el diseño sirve a los pilares 1, 2 y 3, pero F4 solo valía en llano, el sustrato del talud y la estratigrafía rompían la huella y la conservación por sustrato, el tramo atómico podía bloquearse con la tierra y los estados no casaban con la herramienta. Se revisó en la misma sesión con las decisiones D1–D12 del usuario (todas las recomendadas). La versión revisada necesita una revisión independiente.
Hallazgos:
- [BLOQUEO] F4: solo valía en llano; en ladera el talud puede no aterrizar (huella infinita); roca 90° sin caso especial. → F4 con la pendiente del terreno y "no aterriza = no construible sin muro".
- [BLOQUEO] Regla 8: sustrato del talud indefinido en cortes de varios estratos y en rellenos. → D1: perfil por estrato en el corte; en el relleno, el menor ángulo de tierra de `data/`.
- [BLOQUEO] Reglas 5-6: "capa + fondo" y "sustrato mayoritario" re-etiquetaban tierra. → D9: columna de estratos con suelo; capa fértil desde `espesor_capa_m`.
- [BLOQUEO] Regla 3: tramo mixto autobloqueado y orden de obras. → D2: orden mínimo (plantas, muro, corte antes que relleno, conexión con el agua al final: D8) y entrega directa.
- [BLOQUEO] Estados: encargo desalineado con la herramienta, lote sin estado, tramo sin Cancelado ni agua desde Pendiente, terreno intermedio contra la regla 8. → Estados nuevos (Cerrando), regla 8 al terminar, talud de cierre al cancelar (D3).
- [BLOQUEO] Regla 11: contradecía la regla 22 de herramientas (obra a los dos lados del camino). → Alineada; opción activada por defecto; material del camino borrado al acopio.
- [BLOQUEO] Principio transversal: obra parada solo visible en la ficha. → D5: regla 15, marca en el mundo y aviso.
- [BLOQUEO] pruebas.md: criterios no ejecutables en validación, CA-14 contradictorio, CA-13 de hidrología, CA-09 sin sistema, "exacto" con float. → Reescrito (CA-01 a CA-38, doble de obras, tolerancias, datos, soak).
- [BLOQUEO] Muros y roca vertical no caben en altura por celda. → Entidades (D4); representación → ADR.
- [BLOQUEO] F5: muro > máximo indeterminado; F3 y F5 sin indexar por material. → Muro máximo + talud encima.
- [BLOQUEO] Preguntas abiertas mal anotadas. → Cerradas con las decisiones.
- [RECOMENDADO] "Inundado" → "Bajo agua", umbral de hidrología e histéresis; rellenar bajo agua permitido (D7). Aplicado.
- [RECOMENDADO] Acopios: capacidad, colocación, más cercano con desempate, piedra (D11, D12). Aplicado.
- [RECOMENDADO] Plantas en la huella y `horas_retirar_planta`; acarreo cobrado por transporte (D10); ejemplos de F1/F3 con taludes; desempates por identificador; tramo múltiplo de la celda. Aplicado.
- [RECOMENDADO] El talud sale más barato que el muro: aceptado como decisión de espacio (D6).
- [RECOMENDADO] Pendiente de otros documentos: `logistica/caminos` regla 12 (material recuperado al acopio); `interfaz/herramientas-de-trazado` regla 3 (causas "talud que no aterriza" y "acopio en la huella") y regla 26 ("inundado" → "bajo agua").
Decisiones del usuario (2026-11-23): D1 talud por estrato / relleno con el menor ángulo; D2 corte antes que relleno con entrega directa; D3 regla 8 al terminar y talud de cierre al cancelar; D4 pared de roca como entidad; D5 estados críticos con marca y aviso; D6 talud más barato aceptado; D7 rellenar bajo agua permitido; D8 conexión con el agua al final; D9 columna de estratos y capa fértil mínima; D10 acarreo en transporte; D11 piedra al acopio y roca sin fondo; D12 acopio con capacidad.
Huellas (git hash-object):
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada): 4f1f3b72e133acc779a6d514db93a1b90ab824d0
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada): 83599627a1d2ada634872da9b8f671df2cb1dedf
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada por los especialistas): ba89bc800e2b20c67f5e55612bcfc2c9c26d9b00
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada por los especialistas): 087a38c86d625142c2c7a0dafe6e6a226a3cb2f5
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 920dbf26542db7452fd9d1e1edd3c541a92e6882
- docs/10-sistemas/agua/hidrologia/especificacion.md: 82b36bd1f48de5389ab18aa1b801b7aeb86c3867
- docs/10-sistemas/logistica/caminos/especificacion.md: bcba6df3774920914eba6b069823f64c54f508c9
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 04c79fe8cd4922f51d007250ecbcbae9c2e09ca8
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Cambios sin revisión — 2026-11-23
Por la segunda revisión de `logistica/caminos` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 11: lo que tenía un camino borrado se pierde en el MVP (antes: "al acopio").
- Regla 12: el talud de cierre nunca recorta un tramo de camino construido; si el lado alto es un camino, rellena el lado bajo.
- Interacción con otros sistemas y `pruebas.md` (CA-17d, CA-21) ajustados.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 65fa46045ea3cff3a5020da3e136c2309702b655
- docs/10-sistemas/mundo/terraformacion/pruebas.md: fafcfd920ec0cd9bdbf35e9aef2644d612482763

## Revisión — 2026-11-23 (segunda) — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: L · Especialistas: world-builder, systems-designer, economy-designer, ux-designer, technical-artist, qa-tester; síntesis: creative-director
Bloqueos: 10 · Recomendaciones: 15 · Veredicto anterior resuelto: parcialmente (5 de 11 resueltos; 6 a medias, que abrieron casos nuevos)
Resumen: la estructura aguanta y encaja con los pilares 1 y 2, pero los arreglos de la primera revisión abrieron interbloqueos (conexión con el agua frente a corte antes que relleno; muro de piedra frente a su propio corte), un Cerrando que podía no terminar, una reserva de tierra sin reglas y madera que desaparecía al cancelar (pilar 3). Se revisó en la misma sesión con las decisiones E1–E4 del usuario (todas las recomendadas). La versión revisada necesita una revisión independiente.
Hallazgos:
- [BLOQUEO] Regla 3.3 contra 3.4: interbloqueo si los rellenos esperan la tierra de la conexión; la conexión quedaba bajo agua para siempre ("alguna celda"). → E1: conexión = último de los cortes, rellenos después; bajo agua solo cuenta celdas con corte; cortar el cauce del río no es construible.
- [BLOQUEO] Regla 12: Cerrando sin salida (lado alto bajo agua, camino, talud fuera de la huella); "nunca espera tierra" contradictorio; cortar un tramo terminado. → E2: escalón abierto con marca y aviso; cierre que corta solo lo no terminado o rellena el lado bajo; sin cierre con muro o roca; huella reducida en Cerrando.
- [BLOQUEO] Regla 4: qué tierra se reserva y cómo; F2 circular. → E3: sin suelo abajo y con suelo en los últimos `espesor_capa_m`; todo o nada por identificador; primero la del propio encargo.
- [BLOQUEO] Reglas 5, 9 y 12: madera cancelada sin destino; muro de piedra contra su propio corte; sin "esperando material". → E4: el acopio guarda madera; esperando material; el corte que da piedra puede ir antes.
- [BLOQUEO] Regla 9: muro y pared terminados frente a encargos nuevos; talud sobre muro en relleno. → E4: bloquean como un edificio (salvo su propio encargo o lote); talud dentro del área.
- [BLOQUEO] F4 sin tope (24,99° → ~9400 m) y estratos en ladera. → `ancho_talud_max_m`; fórmula por estrato.
- [BLOQUEO] Regla 8: superficie de relleno validada con un sustrato desconocido. → Menor ángulo de tierra; en el corte, el estrato descubierto.
- [BLOQUEO] Regla 16 contra CA-30 (orden de llegada). → Clave canónica por comando (→ ADR); CA-30 partido.
- [BLOQUEO] Solape entre encargos de un mismo camino. → Grupo de solape (pendiente de confirmar en caminos, regla 6).
- [BLOQUEO] pruebas.md: CA-24 y CA-22 contradecían reglas; "mide X m" no comprobable en rejilla; criterios mezclados; huecos. → Cabecera con doble y modos; CA-02, 12, 13, 19, 21, 22, 24, 26, 29, 30, 34, 35 y 38 reescritos; CA-39 a CA-52 nuevos.
- [RECOMENDADO] Acopios: una sola regla de creación, reparto del excedente, automáticos vacíos desaparecen, capacidad total. Aplicado. Huella del acopio → ADR. Sin aplicar: retirar o vaciar acopios a mano.
- [RECOMENDADO] Avisos: días seguidos, uno por encargo y causa; marca de Cerrando y escalón abierto; marca sobre el agua; diálogo de cancelar con el cierre previsto. Aplicado.
- [RECOMENDADO] Sin aplicar: distinguir "esperando un corte" de "no hay tierra" en la marca; ficha del encargo y del acopio más completas; destino del excedente por tramo en el plano; aviso de pérdida de capa fértil.
- [RECOMENDADO] Sin aplicar: el muro de madera cuesta menos trabajo que el talud en corte desde 0,93 m (D6 solo se cumple en piedra o relleno); `espesor_muro_m` separado de `material_muro_por_m2`.
- [RECOMENDADO] Sin aplicar: roca sin fondo como cantera ilimitada (revisar con producción); tala barata por encargo (`horas_retirar_planta` frente a vegetación); `espesor_fertil_min_m` separado; fusionar estratos iguales.
- [RECOMENDADO] Sin aplicar (render): muro por aristas de celda y por segmentos; pared de roca: creación y agrupación; escalón temporal visible; catálogo de marcas compartido y agregado a distancia; transición de altura y agrupación (R-06); LOD de muros y acopios.
- [RECOMENDADO] Sin aplicar (pruebas): guardado y carga a media obra; resto de criterios mezclados (CA-04, 06, 10, 14, 16, 27).
- [RECOMENDADO] Pendiente de otros documentos: generación (capa de roca sin suelo; `espesor_capa_m` compartido; su cita a "regla 5" es ahora la 6; pendiente natural máxima); hidrología ("supera" frente a "≥" en su regla 5; recibir el estrato superficial); herramientas (Cerrando en su tabla "Plano confirmado"; causas nuevas en la regla 3: corte en el cauce del río, conexión con el agua al final, colocar acopio rechazado, muro terminado en la huella; aviso "bajo agua" fuera de la comparación de la revalidación); caminos (grupo de solape en su regla 6; cierre contra camino en obra).
Decisiones del usuario (2026-11-23, segunda): E1 conexión = último corte; E2 escalón abierto; E3 reserva automática; E4 acopio guarda madera, esperando material, muros y paredes terminados bloquean como un edificio. Por defecto, sin objeción: las plantas del talud se retiran (están en la huella); el fondo de tierra sin límite es deliberado; los acopios automáticos vacíos desaparecen; los encargos de un camino forman un grupo de solape.
Huellas (git hash-object):
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada por los especialistas): 65fa46045ea3cff3a5020da3e136c2309702b655
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada por los especialistas): fafcfd920ec0cd9bdbf35e9aef2644d612482763
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada): 79cd505515afc18abbb9eaaa438d01fb5386d9b8
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada): fe9bb803c92d2c3a326dbd06e9a0a675044236a0
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 920dbf26542db7452fd9d1e1edd3c541a92e6882
- docs/10-sistemas/agua/hidrologia/especificacion.md: 82b36bd1f48de5389ab18aa1b801b7aeb86c3867
- docs/10-sistemas/logistica/caminos/especificacion.md: 39a52be5614fb993142c717a2232c922ef8fd74a
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: f13a7927b00da45f3b87e8186a0df76ebf0451d3
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Cambios sin revisión — 2026-11-23 (tras la segunda revisión)
Por la tercera revisión de `logistica/caminos` (ver su `revisiones.md`), con aprobación del usuario:
- Casos límite del solape y regla 4: los encargos de un mismo camino forman un grupo que comparte el balance de tierra como un lote, pero se cancela por tramo (antes: "sin compartir balance ni cancelación").
- Regla 9: los muros terminados no bloquean los encargos del mismo camino.
- Regla 11: contra un camino en obra, el talud se calcula con su rasante prevista; la huella del encargo del camino no cuenta como solape y, en las celdas compartidas fuera de la franja, manda el encargo ajeno.
- Regla 12: los bordes que cubre el encargo nuevo de una edición de camino no se cierran.
- `pruebas.md`: CA-50 con el balance compartido.
- Caminos ya no protege los cauces (decide el jugador): el escalón abierto no necesita excluir cauces.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 6214625bccf290c4b1c37f4d35da4bcbd3ceb3b0
- docs/10-sistemas/mundo/terraformacion/pruebas.md: 6da4fb6e5f87d4974d98ec599c1ad4602a0acefc

## Revisión — 2026-11-23 (tercera) — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: M · Especialistas: world-builder, systems-designer, economy-designer, ux-designer, technical-artist, qa-tester; síntesis: creative-director
Bloqueos: 10 · Recomendaciones: 25 · Veredicto anterior resuelto: parcialmente (3 de 10 resueltos; 7 a medias o no)
Resumen: la estructura aguanta y sirve a los pilares 1 a 3, sin ningún pilar roto. Los arreglos de la segunda revisión dejaban un interbloqueo entre muro de piedra, corte de roca y conexión, varias conexiones que nunca terminaban, cierres sin salida, madera sin fuente y tierra de un corte terminado sin dueño. Se revisó en la misma sesión con las decisiones G1–G7 del usuario (todas las recomendadas). La versión revisada necesita una revisión independiente.
Hallazgos:
- [BLOQUEO] Regla 3.2 frente a 3.4: interbloqueo si el corte de roca que da piedra a su muro es también la conexión. → La excepción del punto 2 manda; ese corte nunca es conexión.
- [BLOQUEO] Regla 3.4 y 14: varias conexiones (o una charca interior) dejaban la segunda bajo agua para siempre; conexión definida por el agua visible del momento; dos definiciones de orilla; "el río es agua permanente" contra hidrología regla 2. → G1: conexión fijada al confirmar con el mapa estático del agua de generación, solo se añade; tras la primera conexión, las demás no pasan a Bajo agua; el cauce del río no se corta lleve agua o no; orilla fija.
- [BLOQUEO] Regla 12: Cerrando no siempre terminaba (faltaban talud que no aterriza, cauce del río, acopio, huella del grupo del camino) y un cierre podía esperar tierra. → Causas añadidas; el cierre reserva al encargarse y nunca espera; los cierres se calculan después de devolver lo reservado.
- [BLOQUEO] Regla 12 y 15: el escalón abierto no tenía dueño ni fin. → G2: objeto del mundo consultable, con causa; desaparece cuando otro encargo deja el borde sin desnivel.
- [BLOQUEO] Reglas 4, 5 y 9: el primer muro de madera esperaba para siempre (solo cortes y acopios). → G3: existencias de la colonia por transporte; lo del acopio lo reserva cualquiera; primero lo recuperado.
- [BLOQUEO] Regla 4: la tierra de un corte terminado no tenía dueño; sin orden de celdas; reserva que no juntaba acopios. → G4: tierra comprometida con su encargo, lote o grupo; varias fuentes por cercanía; orden fijo de celdas (→ ADR).
- [BLOQUEO] F4 y F5: supuesto de los estratos en ladera sin decir; talud sobre muro en relleno sin regla si no cabe. → F4 aclarada (estratos paralelos a la ladera; la regla 8 manda en lo irregular) con ejemplos; talud de relleno con muro `(Δh − h_muro)/tan θ_min`, no construible si no cabe. Desacuerdo: el systems-designer dio la fórmula por estratos como incorrecta; se comprobó que es correcta con estratos paralelos y solo faltaba decirlo.
- [BLOQUEO] Estados y regla 11: se podía edificar en la huella de un encargo en curso y el encargo quedaba parado sin marca. → G5: no se edifica en una huella sin terminar; estado "bloqueado" con marca y aviso para lo que quede (camino partido, mods).
- [BLOQUEO] Entre documentos: caminos "construido" frente a "construido o en obra"; herramientas sin la excepción del grupo del camino; "seguir el terreno" sobre el cauce del río. → Alineados en caminos (reglas 9 y 12) y herramientas (regla 3 y "Plano confirmado"); ver sus "Cambios sin revisión".
- [BLOQUEO] pruebas.md: CA-50 contradecía la regla 11; CA-16 insatisfacible; CA-02c y CA-19 dependían de la coma flotante. → Reescritos; CA-50 partido en a–d; CA-41 con una causa por test; CA-53 a CA-65 nuevos.
- [RECOMENDADO] Aplicado: muro sin lados que se retira al cancelar (G6); dique sobre el río lo decide el jugador, con aviso (G7); el aviso de esperar tierra no cuenta los días mientras haya cortes propios pendientes; lo reservado sin salir vuelve a su origen (cancelar no transporta gratis); grupo del camino en las reglas 3.2–3.4; edición de camino cancelada: sus bordes absorbidos se cierran; acopio automático con reservas no desaparece; "tocar" un muro es compartir celda; θ_terreno abierto; escalón vertical, mapa del agua, orden de celdas y guardado de entidades a "Pendiente de arquitectura".
- [RECOMENDADO] Sin aplicar: cola de reservas estricta o con salto (S8); completar con el otro tipo antes de que acabe el corte fértil (S7); en el grupo del camino, servir por distancia; sumidero del excedente y retirar o mover acopios (E-6); cierres que cuentan con la tierra de otros cierres; cuándo reserva un tramo (al asignarse); muro colgando si otro encargo cambia la celda vecina al muro (T2); agua desplazada y humedad excavada (W4, de hidrología); cierre abandonado por agua pasajera (W5); contrato muro/pared con hidrología (W6); orden de relleno por identificador de sustrato (W8); terrazas en laderas de 20° (W9, spike); acopio sobre cauce seco; dos conexiones a distinta cota; conexión invisible en el plano; diálogo de cancelar de un lote y "previsto"; aviso al confirmar de una pared de roca permanente; piedra del propio corte en el resumen; acopio automático sin punto libre; render (costura de muro y talud, pared de roca a media ladera, acopios mixtos y su tope, transición frente al agua, marcas sobre el agua); pruebas (guardado a media obra, varios tramos en el mismo paso, CA-30b con ≥ 3 permutaciones, CA-35, CA-37 y CA-17b medibles, propiedad "Cerrando siempre termina" en las secuencias de CA-05).
- [RECOMENDADO] Pendiente de otros documentos: generación debe exponer el mapa estático del agua (cauce del río, cauces, ramblas, meandros, charcas iniciales) y los puntos de entrada y salida del río; `construccion/edificios` rechazará edificios en la huella de un encargo sin terminar; `produccion/recursos-y-materiales`, existencias de madera y piedra.
Decisiones del usuario (2026-11-23, tercera): G1 conexión con el mapa estático del agua y sin Bajo agua tras la primera conexión; G2 escalón abierto como objeto consultable; G3 material de muros de las existencias, acopios reservables por cualquiera; G4 tierra comprometida, varias fuentes y orden fijo de celdas; G5 sin edificios en huellas sin terminar; G6 muro sin lados se retira al cancelar; G7 dique sobre el río lo decide el jugador.
Huellas (git hash-object):
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada por los especialistas): 6214625bccf290c4b1c37f4d35da4bcbd3ceb3b0
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada por los especialistas): 6da4fb6e5f87d4974d98ec599c1ad4602a0acefc
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada): ff66580568f536a2533508961e73ca2f2abc99f3
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada): c5213eb3da6353f7338c542d4fc35701e5753bb1
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 920dbf26542db7452fd9d1e1edd3c541a92e6882
- docs/10-sistemas/agua/hidrologia/especificacion.md: 82b36bd1f48de5389ab18aa1b801b7aeb86c3867
- docs/10-sistemas/logistica/caminos/especificacion.md (leída): a3cda0a9cd450ed031b6f1ed86988b6268f68806; (tras alinear): b8d1505f4ffe190f712a6c5c9c5fee9ca4f9e2ec
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (leída): c8d26e1166c3b467f9c31b3ae73499d79543e502; (tras alinear): 504adde2b94b91f4fc45038312f636fc1dfebe9a
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Cambios sin revisión — 2026-11-23 (tras la tercera revisión)
Por la cuarta revisión de `logistica/caminos` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 11: sin "respetar caminos", la huella del encargo de un camino en obra tampoco cuenta como solape y en las celdas compartidas manda el encargo ajeno.
- Regla 9 y casos límite del solape: dentro de un nodo compartido por dos caminos, sus encargos no solapan y sus muros no se bloquean (caminos, regla 6, H2).
- Estados del encargo: el bloqueado se vuelve a validar al terminar o cancelarse la obra que lo impide, y se puede cancelar desde su ficha.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/terraformacion/especificacion.md: ae583059d87c144a23675447cafddc60eb8d19f2
- docs/10-sistemas/logistica/caminos/especificacion.md: 5200e610ee823e4a84af9936d705d46d9f219fcb

## Cambios sin revisión — 2026-11-23 (tras la primera revisión de generación)
Por la primera revisión de `mundo/generacion-del-mapa` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 6 (columna de estratos) y Referencias cruzadas: la cita a generación pasa de la regla 5 a la 6; el mapa estático del agua y los puntos de entrada y salida ya los expone generación (su regla 7); generación garantiza la pendiente natural por debajo del menor ángulo de talud de tierra (su F4, V6).
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 141a92158f084939ee00999bbd385d67921e1911
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: f023d46b9dd90e2daf974d5d2aa1a94ba7e0ddfb

## Cambios sin revisión — 2026-11-23 (tras la primera revisión de hidrología)
Por la primera revisión de `agua/hidrologia` (ver su `revisiones.md`), con aprobación del usuario:
- Citas a hidrología con su numeración nueva: respuesta al terreno (regla 15, dos citas), acumulación y umbral visible (regla 6, dos citas), erosión (regla 18), acuífero (regla 10). Sin cambios de diseño: hidrología fija ahora en su regla 15 lo que recibe de terraformación (varios cambios por clave canónica, relleno bajo agua, corte, escalones, muros y paredes estancos).
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 73301069b0d061269f038de6d75eb12cad41d9cc
- docs/10-sistemas/agua/hidrologia/especificacion.md: c0e2890d7e66eb83458f1266bef79cd3939787d1

## Revisión — 2026-11-23 (cuarta) — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: M · Especialistas: world-builder, systems-designer, economy-designer, ux-designer, technical-artist, qa-tester; síntesis: creative-director
Bloqueos: 10 · Recomendaciones: ~40 · Veredicto anterior resuelto: parcialmente (3 de 10 resueltos: escalón abierto, F4/F5 y, con matices, material de muros; 7 a medias)
Resumen: sin pilar roto (el 3 era el punto débil). Los arreglos G1, G3 y G4 abrían casos nuevos alrededor de la roca, el muro y la conexión: el corte de roca que abre el agua sin activar la exención, la piedra sin comprometer, la conexión que esperaba a cortes Bajo agua; además, "Bloqueado" con dos definiciones, el muro con una sola cota y espesor menor que la celda, piedra ilimitada frente a los afloramientos finitos de generación, acopios gratis y pruebas incompletas. Se revisó en la misma sesión con T-D1, T-D2 y T-D4 recomendadas y T-D3 decidida por el usuario: el río es orografía, sin ninguna protección. La versión revisada necesita una revisión independiente (quinta), centrada en la apertura, la piedra comprometida, la tabla de estados y el río como orografía.
Hallazgos:
- [BLOQUEO] Regla 3.2 y 3.4: el corte de roca que da piedra abría el agua sin activar la exención; el resto quedaba Bajo agua para siempre. → Apertura: el primer tramo que deja entrar agua (también ese corte) exime y saca de Bajo agua al resto de cortes.
- [BLOQUEO] Regla 3.2: sin decir si el corte de roca debe dar toda la piedra (interbloqueo con 8 de 10 m³). → Va antes del muro dé o no toda la piedra.
- [BLOQUEO] Reglas 4 y 9: la piedra de un corte iba libre al acopio y otra obra podía reservarla. → Piedra comprometida, como la tierra.
- [BLOQUEO] Regla 3.4: la conexión esperaba a cortes Bajo agua por una charca que solo ella vaciaba. → "Último de los cortes ejecutables"; un tramo en ejecución que pasa a conexión termina sin reordenarse.
- [BLOQUEO] Estados: "Bloqueado" distinto en herramientas; faltaban salidas. → Desde Sin empezar o Empezado; vuelve al estado anterior, a Cancelado o a Cerrando; herramientas alineada.
- [BLOQUEO] Regla 9: una cota por muro en ladera; espesor menor que la celda. → Cotas por segmento de una celda; huella = celdas por las que pasa la línea; muro sin lados por tramo de muro.
- [BLOQUEO] Regla 7 frente a generación D4: piedra ilimitada por excavación. → T-D1: trabajo creciente con la profundidad (`incremento_trabajo_roca_por_m`); rebajar un afloramiento descuenta su volumen.
- [BLOQUEO] Regla 5: acopios sin coste ni retirada (sumidero E-6). → T-D2: `horas_preparar_acopio`, vaciar y retirar; la tierra comprometida ocupa capacidad en un acopio visible.
- [BLOQUEO] Regla 14: el borde del corte contra el cauce del río no tenía salida (talud sobre celdas que no se podían cortar). → T-D3 (decisión del usuario, sustituye G1 en lo del río): el río y su cauce, su entrada y su salida son orografía sin protección; desaparecen "el río no se corta", la orilla fija y `margen_borde_rio_m`.
- [BLOQUEO] pruebas.md: CA-37 sin umbrales, CA-02c (207,2), CA-05 sin tierra comprometida ni "Cerrando termina", reglas sin criterio, CA-46b no observable, filas con varias razones. → Convención de un caso por razón; CA-02c/d, CA-05a–d, CA-37, CA-40a/b, CA-41, CA-46/46b, CA-53b/c, CA-55, CA-64, CA-65a–c y CA-66 a CA-79.
- [RECOMENDADO] Aplicado: T-D4 (tierra comprometida libre tras `dias_atasco_aviso` por causa ajena; "bastante" en total); orden de cierres (cortes y luego rellenos); cara expuesta toda de roca; escalón abierto con umbral, partición y causa vigente; Bajo agua por lámina, también en crecida; F4 con desnivel máximo según Δh; rango de `angulo_talud_max_grados` ligado a la V6 de generación; pared de roca bajo talud no es entidad; columna de estratos en caras verticales para la vista; tabla de interacción corregida; citas a hidrología; "Pendiente de arquitectura" (prioridad entre reservas, rango de altura, tope de ediciones).
- [RECOMENDADO] Sin aplicar: tierra en tránsito reservable en su destino; corte de cierre sin acopio posible; cierres solapados en esquina; muro terminado con talud encima sin hacer; UX (escalón seleccionable con ficha, causa de la espera en la ficha, diálogo de cancelar con estados, plano y obra con la misma definición de agua, contorno de la huella, fila de dique del terreno en herramientas, resumen con capa fértil y pared permanente, catálogo de marcas, Mayús+clic con herramienta); render (huella del acopio, presupuesto de marcas, transición de altura, captura de muro y talud); leña de plantas como madera (recursos-y-materiales).
Decisiones del usuario (2026-11-23, cuarta): T-D1 roca sin fondo con trabajo creciente con la profundidad; T-D2 acopios con coste, vaciado y retirada; T-D3 el río y ninguna de sus partes son entidades: todo su cauce es orografía y nada está protegido, tampoco el margen de entrada y salida; T-D4 tierra comprometida que queda libre si se para por una causa ajena.
Huellas (git hash-object):
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada por los especialistas): 73301069b0d061269f038de6d75eb12cad41d9cc
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada por los especialistas): c5213eb3da6353f7338c542d4fc35701e5753bb1
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada): f5d7ccd528b87aa4f75893b4f9a23d3416fdc7b4
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada): ea9312fdbcbc1c80cb3b3f9713b609141b0d4322
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (leída: 4fc3ad8e…; tras alinear): e3c30ec6647003a27aa4f02ef9f1fe91a6ed55dc
- docs/10-sistemas/agua/hidrologia/especificacion.md: c0e2890d7e66eb83458f1266bef79cd3939787d1
- docs/10-sistemas/logistica/caminos/especificacion.md (leída: f46191d4…; tras alinear): 58193ba6dece569078971c58c562822885c3ba49
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (leída: 8988eabf…; tras alinear): 9d7cefa5275a907aa2b9355d02f0905edff07c24
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Cambios sin revisión — 2026-11-23 (tras la quinta revisión de caminos)
Por la quinta revisión de `logistica/caminos` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 11: la exención de solape y el talud con la rasante prevista valen también contra un camino sin empezar, no solo en obra.
- Regla 11: bajo una pasarela, la obra puede cambiar el terreno mientras deje la holgura de caminos (regla 9); si no, la pasarela cuenta como pisada y se borra entera, con aviso en el plano.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/terraformacion/especificacion.md: f9924ce119663cfa87d0d68c34e285dc0b46ee10
- docs/10-sistemas/logistica/caminos/especificacion.md: 9e23e4e7ac925d715ad383b8cfddd47ed804b9eb

## Cambios sin revisión — 2026-11-25 (sesión principal)
Por las decisiones del usuario del 2026-11-25 y la séptima revisión de caminos: estado Bloqueado alineado con `logistica/caminos` (causas y revalidación con cualquier encargo con huella en sus celdas); F3 con p desde la base del afloramiento y p = 0 por encima de ella; preguntas abiertas 1 a 3. Revisados en la quinta revisión (abajo).

## Revisión — 2026-11-25 (quinta) — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: M · Especialistas: systems-designer, world-builder, economy-designer, ux-designer, technical-artist, qa-tester; síntesis: creative-director
Bloqueos: 11 · Recomendaciones: ~20 · Veredicto anterior resuelto: sí en lo que revisaba la cuarta (apertura, piedra comprometida, tabla de estados, río como orografía); los bloqueos nuevos vienen de los cambios del 2026-11-25
Resumen: sin ningún pilar roto. Los cambios del 2026-11-25 dejaban la regla 7 contra F3, un salto de coste al desaparecer un afloramiento, p sin punto de medida, paredes de roca que impedían seguir picando, mesetas casi tan baratas como un afloramiento, tramos de un encargo Bloqueado sin regla, la pasarela y la obra nueva En reemplazo sin alinear con caminos y pruebas sin criterio. Se revisó en la misma sesión con T-D5 a T-D7 (las recomendadas). La pregunta 3 sigue abierta y bloquea ese caso. La versión revisada necesita una revisión independiente (sexta).
Hallazgos:
- [BLOQUEO] Regla 7 contra F3 (profundidad bajo la superficie inicial). → Regla 7 con la referencia de F3.
- [BLOQUEO] F3: el coste saltaba al desaparecer el afloramiento (p pasaba a medirse desde su cima). → Referencia fija por celda desde la generación (`ref`); el afloramiento que desaparece deja de ser entidad, no terreno.
- [BLOQUEO] F3: sin decir dónde se mide p en cada parte. → En el centro, partiendo en la referencia; ejemplos corregidos (24,6 h; 62,4 h).
- [BLOQUEO] Regla 7 y 9: la pared de roca bloqueaba el siguiente corte del mismo afloramiento o cantera. → T-D5: no bloquea a un encargo que solo corta roca en sus celdas; se recalcula.
- [BLOQUEO] F3 y regla 7: mesetas y colinas daban piedra casi al precio del afloramiento (contra D4 de generación). → T-D6: `factor_trabajo_roca_macizo`.
- [BLOQUEO] Estados: tramos de un encargo Bloqueado sin regla; momento de entrada. → T-D7: pausa; recálculo al volver; entra al terminar el encargo ajeno.
- [BLOQUEO] Regla 11: pasarela sin la condición de los extremos y contra la tabla de estados. → Construida o en obra se borra con aviso; sin empezar, Bloqueado.
- [BLOQUEO] Regla 11: la exención de solape no cubría la obra nueva de un tramo En reemplazo. → Añadida.
- [BLOQUEO] Regla 15 y estados: Bloqueado sin motivo, obra causante ni marca situada; aviso repetido. → Aviso la primera vez, marca en la huella y en las celdas causantes, ficha con motivo y obra.
- [BLOQUEO] Pregunta 3 (camino En reemplazo que se parte): abierta, bloquea ese caso. → Opciones en la especificación; decide el usuario en la principal.
- [BLOQUEO] pruebas.md: sin criterio para p desde la base, p = 0, causas de Bloqueado, revalidación al cancelar, exención contra camino sin empezar y pasarela; CA-10, CA-25 y CA-67 sin decir dónde está la roca. → CA-10a–c, CA-25, CA-67, CA-68b, CA-80 a CA-85, CA-86a/b, CA-65d–j, CA-50c (parametrizado), CA-50e–g, CA-87a/b, CA-35 ampliado.
- [RECOMENDADO] Aplicado: absorción de bordes también tras un partido (regla 12); volumen solo por encima de la base; ficha del bloqueado; orden de CA-34.
- [RECOMENDADO] Sin aplicar: revalidación por cualquier cambio de terreno en las celdas (no solo por huella) y la causa "mod" sin disparador propio; quién mantiene el volumen del afloramiento (generación dice recolección); el mapa estático del agua rellenado sigue contando para la conexión; qué se ve al desaparecer un afloramiento; tierra comprometida visible en el montón; desglose del coste de la roca en el plano y aviso "dejará bloqueado el encargo N"; marca de prohibido común; "respetar caminos" bajo el tablero de una pasarela; madera más barata que piedra hasta 1,5 m; sumidero de tierra casi gratis; pasarela en la invalidación; pruebas con varias razones (CA-12, 13, 15, 17b, 30c), CA-14 y CA-51 ambiguos, tolerancia de CA-02d, umbral de memoria de CA-37.
- [RECOMENDADO] Pendiente de otros documentos: generación (exponer qué celdas son de afloramiento y la cota de su base, fijas; quién mantiene el volumen; la roca de meseta con su factor); caminos (exención de solape con la obra nueva En reemplazo en su regla 12; "respetar caminos" bajo el tablero; pasarela en obra); herramientas (Empezado frente a En obra en su tabla de plano confirmado; las cuatro causas de Bloqueado; extremos de la pasarela en su regla 3).
Decisiones del usuario (2026-11-25, quinta): T-D5 la pared de roca no bloquea a un encargo que solo corta roca en sus celdas; T-D6 `factor_trabajo_roca_macizo` para la roca que no es de afloramiento; T-D7 tramos en pausa en un encargo Bloqueado. Sin decisión, por alineación: referencia fija por celda, p en el centro, pasarela y exención En reemplazo como en caminos.
Huellas (git hash-object):
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada por los especialistas): e3be7e53a5275ace4de6b15e5cbc6c22a9601c2b
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada por los especialistas): ea9312fdbcbc1c80cb3b3f9713b609141b0d4322
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada): 58fdd47ba92b4731ca5b3976cb396c97d1b481f3
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada): 23a6cad3654cbd55da8936edd782d78599f46865
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 9f9a42a006c8f39ffef8e843bb29bed41f528ac4
- docs/10-sistemas/agua/hidrologia/especificacion.md: 8d09999d08995c18a0ae98bc64165de8c0054df6
- docs/10-sistemas/logistica/caminos/especificacion.md: 5c3e789864ccc24c1ea822224488020f37824c78
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: da5d220d9b2ce4275ccbcd18e8fc76407ca60fa3
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-25 (sexta) — Verdict: NEEDS REVISION (independiente; revisada en la sesión solo en redacción y coherencia)
Modo: lean (la quinta fue full y lo cambiado desde entonces es acotado; lentes de `design-system/references/lentes.md` aplicadas por la revisión) · Tamaño: M · Especialistas: ninguno
Bloqueos: 6 (4 de redacción o coherencia, corregidos; 2 que piden decisión del usuario) · Recomendaciones: 5 · Veredicto anterior resuelto: sí (T-D5 a T-D7, p desde la base y p = 0 por encima, pasarela fuera de las causas de Bloqueado y pregunta 3 están en las reglas; F3 y sus ejemplos cuadran: 24,6 h, 62,4 h, 25,2 h; CA-80 a CA-85 cuadran)
Resumen: sin pilar roto. Lo de la quinta revisión está bien resuelto en las reglas y en F3. Quedaban la opción (a) de la pregunta 3 solo en "Preguntas abiertas", la regla 11 diciendo que la pasarela sin empezar bloquea "su encargo" (contra la tabla de estados y CA-65g) y la especificación sin alinear con `partida/tiempo`, aprobada (fases del paso y orden de los comandos). Se corrigieron en la sesión. No queda lista para aprobar: la pregunta 4 (zanja del jugador) sigue abierta y afecta a la regla 11 y a CA-64, y aparece una nueva (5: el coste de la roca por debajo de la base de un afloramiento).
Hallazgos:
- [BLOQUEO] Pregunta 3: la opción (a) del usuario no estaba en las reglas ni tenía criterio. → Regla 11 ("encargo del tramo partido"), regla 12 (absorción), fila de Bloqueado; CA-88a a CA-88d.
- [BLOQUEO] Regla 11: "una pasarela sin empezar… su encargo pasa a Bloqueado" contradecía la fila de Bloqueado (bloquea su tramo de camino) y CA-65g lo probaba al revés. → Regla 11 y CA-65g: pasa a Bloqueado el tramo de camino, ningún encargo de terraformación.
- [BLOQUEO] Contra `partida/tiempo` (aprobada, regla 12): sin decir en qué fase se aplica un tramo terminado, cuándo se evalúa Bajo agua ni en qué reloj cuentan los `dias_atasco_aviso`; "hidrología recibe el cambio en ese paso" era ambiguo. → Regla 3 y sección "Cadencias" (comandos en la fase 1; Bajo agua, proceso por paso de la fase 2 tras el agua; esperas en días de juego); dependencia y referencia cruzada a tiempo; CA-89 y CA-90.
- [BLOQUEO] Regla 16 contra `partida/tiempo`, regla 10: dos órdenes para los comandos de un mismo paso (clave canónica propia y orden total de tiempo), con distinto ganador en un solape. → La clave canónica es el orden total de tiempo; el encargo que ya no es válido se rechaza como cualquier comando; CA-30b ajustado y CA-30d.
- [BLOQUEO, decisión] Pregunta 4 (zanja del jugador): sin saber qué celdas son zanja no se implementan el aviso de dique de la regla 11 ni CA-64. Abierta; opciones en el informe de la sesión.
- [BLOQUEO, decisión] Pregunta 5 (nueva): la roca por debajo de la base de un afloramiento paga `factor_trabajo_roca` (por celda), contra T-D6 ("la roca que no es de afloramiento") y D4 de generación. Opciones en la especificación; recomendada (b).
- [RECOMENDADO] Sin aplicar: pilares de pasarela sobre la huella de un encargo (herramientas, regla 3, los prohíbe; la regla 11 no lo dice); revalidación por cualquier cambio de terreno y no solo al terminar el encargo ajeno (de la quinta); quién mantiene el volumen del afloramiento (generación dice recolección); "respetar caminos" bajo el tablero (pregunta abierta de caminos); pruebas con varias razones que siguen sin partir (CA-12, CA-13, CA-14).
- [RECOMENDADO] Pendiente de otros documentos: caminos (regla 12 y nota de estados: "la parte de su obra nueva que le corresponde sigue con él" contradice la opción (a); su pregunta abierta "Regla 12 frente a terraformación" ya está resuelta aquí); herramientas (pilares sobre obras, ya dicho); generación (celdas de afloramiento y cota de su base, fijas, y lo que decida la pregunta 5).
Huellas (git hash-object):
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada): 641e6420f5ff665c7acfe00f6336c8bfcaa92ad5
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada): 23a6cad3654cbd55da8936edd782d78599f46865
- docs/10-sistemas/mundo/terraformacion/especificacion.md (tras corregir): 7dff5266b0140b8fa298ba870204d07082ff96db
- docs/10-sistemas/mundo/terraformacion/pruebas.md (tras corregir): 4a3f8db5e81d285889aceb307de1e52ca59aa9da
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: d246fffe264815548b5df110cd06cd33fca5b9a0
- docs/10-sistemas/agua/hidrologia/especificacion.md: 54d436a151f7d3c541b5ea2c0186c15efea3178a
- docs/10-sistemas/logistica/caminos/especificacion.md: 2a91e0be373753f2e4dc098eb451ffaafe1ec332
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 7f5f7080e932445613176a83d9897405c66630af
- docs/10-sistemas/partida/tiempo/especificacion.md (aprobada): bde5633c452f12fc73c5f3441a1c16987a1375b7
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Cambios sin revisión — 2026-11-25 (decisiones tras la sexta)
Sesión en paralelo `terraformacion-dec`. Aplica las decisiones del usuario del 2026-11-25 sobre las preguntas 4 y 5 de la sexta revisión. Sin /design-review.
- **Pregunta 4, opción a (zanja del jugador).** Regla 11, punto nuevo "Zanja del jugador": marca persistente por celda que se pone en la fase 1 al pasar a Terminado un encargo de Excavar, en las celdas que bajó (fondo y taludes de corte); no la ponen otras herramientas, el encargo de un camino ni un Excavar cancelado; no la quita un relleno parcial, ni volver a excavar, ni el agua; no bloquea ninguna obra ni cambia el terreno; da el aviso de dique y la consulta de zanjas de caminos. Regla 1 (Excavar), aviso de dique de la regla 11 (qué celdas cuentan), "Cadencias", interacción con caminos y herramientas, caso límite nuevo y pendiente de arquitectura (guardado de la marca y de la herramienta del encargo). Pregunta 4 cerrada. Pregunta 6 nueva: si un relleno completo quita la marca (opciones a/b/c, recomendada b; rige a mientras tanto).
- **Pregunta 5, opción b (roca bajo la base).** Regla 7 y F3: `factor_trabajo_roca` solo en la roca de un afloramiento por encima de su base (p = 0); por debajo, también si el afloramiento ha desaparecido, `factor_trabajo_roca_macizo` con su p. Ejemplos de F3 recalculados (49,2 h; 88,8 h; 25,2 h) y fila de `factor_trabajo_roca_macizo` en Parámetros. Pregunta 5 cerrada.
- `pruebas.md`: CA-64 reescrito (celdas marcadas, zanja rellenada en parte, Allanar sin aviso); CA-91a a CA-91d nuevos (cuándo se pone la marca, quién no la pone, qué no la quita, no bloquea); CA-80 con `factor_trabajo_roca_macizo`; CA-81 (25,2 h), CA-82 (37,2 h) y CA-84 (25,2 h) recalculados; CA-84b nuevo (salto en la base: 6 h y 12,3 h).

## Cambios sin revisión — 2026-11-25 (criterio sin marcas ni avisos predictivos)
Sesión en paralelo `terraformacion-cri`. Aplica el criterio de diseño del usuario del 2026-11-25: se avisa del estado, no de la predicción; las marcas de trabajo son de la obra, no del mundo; no hay "zanja del jugador"; la decisión T1 (pregunta 4) queda revocada. Sin /design-review.
- **Zanja del jugador retirada.** Regla 1 (Excavar): una zanja no es concepto propio. Regla 11: fuera el punto "Zanja del jugador" (cuándo se pone, qué no la quita, qué hace); punto nuevo "Sin marcas en el terreno": un encargo terminado o cancelado deja solo alturas, estratos, suelo y las entidades (acopios, muros, paredes de roca, escalones abiertos); una zanja cuenta como cauce u hondonada solo por su forma. Fuera la fila de la marca en "Cadencias", la marca en las filas de caminos y herramientas de "Interacción", el caso límite de la zanja rellenada en parte (reescrito sin marca) y, en "Pendiente de arquitectura", el guardado de la marca y de la herramienta del encargo (las marcas de obra no se guardan).
- **Aviso de dique retirado.** Regla 11 (el río es orografía): el plano no avisa de lo que podría hacer el agua (dique, embalse, crecida). Caso límite nuevo: un relleno que cruza un cauce es construible y sin aviso. Regla 15 y "Requisitos de interfaz": los avisos dicen lo que ya pasa o lo que hará la propia obra, nunca lo que podría pasar. Se mantienen Bajo agua, Esperando tierra, Esperando material, Cerrando, Bloqueado, el atasco de `dias_atasco_aviso`, la falta de tierra o material y el escalón abierto. El aviso de pasarela borrada se mantiene con una aclaración: dice lo que hará la propia obra, no una predicción.
- **Marcas de obra.** "Requisitos visuales": puntos nuevos "Marcas de obra, no del mundo" (plano, huella, tramos y sus estados, Cerrando, Bloqueado y marca del escalón abierto, solo con una herramienta de terreno abierta o con el encargo sin terminar) y "Objetos del mundo, no marcas" (acopios, muros, paredes de roca y la cara de tierra del escalón abierto siguen viéndose). Regla 12 y regla 15: el escalón abierto es terreno; su marca solo con una herramienta de terreno abierta; deja de existir con su aviso. Caso límite del cierre imposible y "Requisitos de interfaz" alineados.
- **Preguntas.** Pregunta 4: revocada. Pregunta 6: cerrada sin decisión, porque ya no hay marca. Pregunta 7 nueva: si cancelar deja cierres (lo vigente, recomendada a) o el terreno tal cual, a la vista de "el terreno queda como estaba en ese momento"; marcada `[PREGUNTA]` en la regla 12.
- `pruebas.md`: CA-17b y CA-64 sin aviso de dique; CA-91a a CA-91d retirados; CA-92a (Excavar y Allanar dejan el mismo estado), CA-92b (un Excavar cancelado no deja marca) y CA-92c (vista sin marcas de obra sin herramienta; escalón con marca con ella) nuevos; CA-38 con una segunda captura sin obra; CA-41, CA-56 y CA-76a sin "su marca" persistente.

## Cambios sin revisión — 2026-11-25 (respuestas del usuario y validación por la física)
Sesión en paralelo `terraformacion-c2`. Aplica las respuestas del usuario del 2026-11-25 a lo que dejó abierto la entrada anterior, y sus principios de ese día: el agua no es una entidad; el juego valida la física, no el estado del agua (`production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md`). Sin /design-review.
- **Pregunta 7, opción a.** Regla 12: al cancelar un encargo empezado se mantienen los taludes de cierre, sin marca; un talud de cierre terminado es terreno como cualquier otro. Pregunta 7 cerrada; caso límite de cancelar a medias alineado.
- **Avisos que se mantienen.** Regla 11: el aviso de pasarela borrada (CA-87b) se mantiene por decisión del usuario, porque es el efecto seguro del plan. Regla 3, punto 4: aviso nuevo de conexión ("el agua entrará al terminar el último corte"), solo si hoy hay agua visible junto al tramo de conexión; con la celda vecina seca, sin aviso. Requisitos de interfaz y caso límite de la conexión alineados.
- **Validación por la física.** Regla 5: el agua de hoy ya no impide colocar un acopio; mientras su sitio tenga agua visible, los colonos no lo preparan ni lo usan (el acopio automático sigue evitando el agua, porque es dónde lo pone la simulación, no una validación). Regla 14, punto nuevo "Consecuencia, no bloqueo": la validez de un encargo, al confirmarlo y al revalidarlo, depende solo de la orografía, las entidades y las huellas; el agua nunca lo deja Bloqueado ni lo cancela; el plano muestra el agua de hoy como estado. Fila de Bloqueado: el agua nunca es causa. Casos límite: encargo planificado donde hoy hay agua y acopio sobre agua.
- **El agua no es una entidad.** Regla 14, punto nuevo. "Charca" como objeto retirado de la visión general, la fantasía, la regla 3 (punto 4), la regla 14, F2 y los casos límite (una depresión retiene agua por la simulación; terraformación no crea ninguna charca); el mapa estático del agua de generación se lee como mapa de celdas.
- `pruebas.md`: CA-17b con el cauce seco en el fixture (para no mezclarlo con el aviso de conexión); CA-53, CA-53b y CA-71 sin "charca"; CA-87b cita la decisión; CA-93a (encargo con agua: construible, Bajo agua, nunca Bloqueado), CA-93b (acopio sobre agua), CA-93c y CA-93d (aviso de conexión con agua y sin ella) y CA-93e (cierre sin marca al cancelar) nuevos.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/terraformacion/especificacion.md: d7eb585e1d49aa406ec6edc36ff2b2b5d4bed325
- docs/10-sistemas/mundo/terraformacion/pruebas.md: 9e20c614c29465fae2d6ac45c3a96b2b4c4fdefc

## Revisión — 2026-11-25 (séptima) — Verdict: NEEDS REVISION (independiente; revisada en la sesión solo en redacción y coherencia)
Modo: lean (sesión en paralelo `terraformacion-v`, sin especialistas; lentes de `design-system/references/lentes.md` aplicadas por la revisión) · Tamaño: M · Especialistas: ninguno
Bloqueos: 7 (6 de redacción o coherencia, corregidos; 1 que pide decisión del usuario) · Recomendaciones: 5 · Veredicto anterior resuelto: sí (preguntas 4 y 5 de la sexta cerradas; la 4, revocada por el criterio del usuario, sin restos de la marca de zanja en reglas, estados, interfaz ni pruebas)
Resumen: sin pilar roto y coherente con los cuatro principios del 2026-11-25 y con `partida/tiempo` (aprobada). La regla 14 («consecuencia, no bloqueo») es sólida: el agua no aparece en ninguna causa de Bloqueado ni de no construible. Quedaban la regla 5 enviando el excedente a un acopio donde no se puede dejar nada, el acopio con agua sin histéresis ni cadencia, el aviso de conexión inexacto («al terminar el último corte») y sin cubrir el corte de roca que abre agua, la regla 14 negando «avisos del agua» frente a ese aviso, el escalón abierto por agua sin criterio y la espera bajo agua de la obra de un camino sin recoger en la regla 15. Corregidos en la sesión. No queda lista para aprobar: la pregunta 8 (nueva) pide decisión.
Hallazgos:
- [BLOQUEO] Regla 5: «no dejan nada» en un acopio con agua contra el excedente, lo comprometido, el vaciado y lo devuelto al cancelar, que iban al más cercano. → Lo que se deja salta el acopio con agua por cercanía; caso límite nuevo; CA-93g.
- [BLOQUEO] Regla 5: acopio con agua con el umbral sin histéresis (parpadeo) y sin fase. → Criterio de lámina de la regla 14; fila en Cadencias; CA-93f.
- [BLOQUEO] Regla 3, aviso de conexión: el agua entra con la apertura (con varias conexiones, la primera; con un corte de roca del punto 2, antes del muro), no «al terminar el último corte»; el corte de roca que abre agua quedaba sin aviso; sin decir que es una nota fuera de la revalidación (herramientas, regla 4). → Aviso por tramo que abre el agua, con la apertura, nota fuera de la revalidación, uno por encargo o lote; fila en Cadencias; interfaz alineada; CA-93c ampliado y CA-93h.
- [BLOQUEO] Regla 14: «sin avisos propios del agua» contra el aviso de conexión. → Sin avisos sobre lo que haga una masa de agua; los avisos que tocan el agua son estados de la obra o el efecto seguro de la propia obra.
- [BLOQUEO] Regla 12: escalón abierto «bajo agua» sin criterio para un cierre que no existe, y leído como validación por el agua. → Criterio de entrada de la regla 14 sobre las celdas que cortaría; es la misma consecuencia que encargarlo y abandonarlo; CA-93i.
- [BLOQUEO] Regla 15 frente a `logistica/caminos` (regla 6): la espera bajo agua de la obra de un camino usa el criterio de la regla 14 y la marca de obra parada, y aquí no constaba. → Regla 14 («criterio compartido»), regla 15 («obra de camino parada»), fila de caminos en Interacción. La regla 15 dice además que el agua nunca da el aviso de bloqueado.
- [BLOQUEO, decisión] Pregunta 8 (nueva): reservar de un acopio con agua deja un relleno parado sin estado visible mientras otro acopio seco tiene tierra (contra el principio transversal). Opciones en la especificación; recomendada (a).
- [RECOMENDADO] Sin aplicar: si un acopio colocado recibe antes de estar preparado (no se dice, ya antes de esta revisión); pruebas con varias razones que siguen sin partir (CA-12, CA-13, CA-14).
- [RECOMENDADO] Pendiente de otros documentos: `interfaz/herramientas-de-trazado` (regla 3, nota «una excavación que … se abre al agua no lleva aviso» contra el aviso de conexión decidido por el usuario; añadir el aviso a su tabla como nota fuera de la revalidación; regla 16, causa «cauce del río» del escalón abierto, que ya no existe); `logistica/caminos` («tick» por «paso» en la regla 6 y en Cadencias, como pide `partida/tiempo`); `docs/00-vision/pilares.md` (la propuesta de principios del 2026-11-25 sigue sin aplicar; esta especificación la cita como criterio del usuario).
Huellas (git hash-object):
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada): d7eb585e1d49aa406ec6edc36ff2b2b5d4bed325
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada): 9e20c614c29465fae2d6ac45c3a96b2b4c4fdefc
- docs/10-sistemas/mundo/terraformacion/especificacion.md (tras corregir): 3f34f06622fe2dd573f313706fb7a58386a724c5
- docs/10-sistemas/mundo/terraformacion/pruebas.md (tras corregir): 9543fba602a0fcf9802a1cb0135eff3b9a1f5b7c
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 31b232e6e5a954cbdc2df101b14f096623300965
- docs/10-sistemas/agua/hidrologia/especificacion.md: f6366f16b8d4a0cc75fbabcf6ef8c4ec8b5fc3f6
- docs/10-sistemas/logistica/caminos/especificacion.md: 121e79c9ca626707e72a11a70d0308621df307c6
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: b16f1bcde7b79a419f6fe2109e1357c2b51794dd
- docs/10-sistemas/partida/tiempo/especificacion.md (aprobada): bde5633c452f12fc73c5f3441a1c16987a1375b7
- production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md: 67beacd7d2eec85a2838f080abbf6ab072eb265a
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Cambios sin revisión — 2026-11-25 (pregunta 8 y referencia de F3)
Sesión en paralelo `terraformacion-d2`. Aplica la decisión del usuario del 2026-11-25 sobre la pregunta 8 de la séptima revisión y la alineación de F3 que pidió la revisión independiente de generación (`generacion-v`). Sin /design-review.
- **Pregunta 8, opción a (reservar de un acopio con agua).** Regla 5, punto nuevo "Reservas": una reserva nueva, de tierra o de material de un muro, se salta los acopios con agua, igual que el excedente; lo que guardan sigue en las existencias, pero no se reserva tampoco a través de ellas; si lo que falta solo está en acopios con agua, el tramo queda Esperando tierra o Esperando material, con su marca y su aviso, y reserva cuando el acopio sale de con agua; una reserva hecha antes del agua se mantiene y su transporte espera. Regla 4 (reserva): no toma nada de un acopio con agua, tampoco la tierra comprometida que espera en él. Regla 9 (material) y regla 15 (el aviso en el acto no cuenta los acopios con agua) alineadas; estados del tramo (Esperando tierra y Esperando material) y "Cadencias" (las reservas de la fase 1 usan el estado con agua de la fase 2 del paso anterior); dos casos límite. Pregunta 8 cerrada. Opciones descartadas: (b) mantener la reserva y marcar el tramo como bajo agua; (c) mantenerla sin estado propio.
- **Referencia de F3 (`ref`).** En las celdas que no son de afloramiento, la superficie inicial la guarda terraformación al empezar la partida, a partir de la altura que entrega generación, porque esa altura cambia con las obras; la base de un afloramiento sigue siendo dato fijo de generación. Las dos formas que planteaba la revisión de generación (guardarla aquí o que generación exponga un dato fijo para todas las celdas) dan el mismo valor y el mismo comportamiento: difieren solo en quién guarda el dato, así que se aplica la primera. Cambiados la regla 7, la variable `ref` de F3, la fila de generación en "Interacción" y "Pendiente de arquitectura" (cómo se guarda o se recalcula desde la semilla).
- `pruebas.md`: CA-93j (la reserva salta el acopio con agua), CA-93k (solo tierra en un acopio con agua: Esperando tierra, aviso en el acto y reserva en la fase 1 siguiente a la salida del agua), CA-93l (reserva hecha antes del agua), CA-93m (material de un muro) y CA-93n (tierra comprometida en un acopio con agua); CA-83b (`ref` guardada al empezar, no la altura de después de un relleno: 32,4 h y no 44,4 h).
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/terraformacion/especificacion.md: df7fc610cc7e446096cca5ae386f206fc49fd30c
- docs/10-sistemas/mundo/terraformacion/pruebas.md: f5e5284b45e9eed9ae2ea7a792b490734fc70e1b

## Revisión — 2026-11-25 (octava) — Verdict: APPROVED (independiente; revisada en la sesión solo en redacción y coherencia)
Modo: lean, acotado (sesión en paralelo `terraformacion-v2`, sin especialistas): los cambios de la entrada «Cambios sin revisión — 2026-11-25 (pregunta 8 y referencia de F3)», las correcciones de la séptima y los cruces con caminos, generación, hidrología, herramientas de trazado (aprobada) y tiempo (aprobada) · Tamaño: M · Especialistas: ninguno
Bloqueos: 0 · Recomendaciones: 4 (4 correcciones de redacción o coherencia aplicadas aparte) · Veredicto anterior resuelto: sí (pregunta 8 cerrada con la opción a y aplicada en las reglas 4, 5, 9 y 15, estados, Cadencias, casos límite y CA-93j a CA-93n; las siete correcciones de la séptima siguen en pie)
Resumen: la pregunta 8 queda aplicada de forma coherente: la reserva nueva se salta los acopios con agua en la tierra, la tierra comprometida y el material de los muros; el tramo pasa a Esperando tierra o material con su marca y el aviso en el acto, y vuelve a reservar en la fase 1 siguiente a la fase 2 que deja el acopio seco; la reserva previa se mantiene. La referencia fija de F3 cuadra con la tabla «Datos que expone la generación» (la altura cambia y la mantiene terraformación; la base del afloramiento es fija) y CA-83b da 32,4 h y 44,4 h con F3. Sin [PREGUNTA] abiertas; ninguna decisión ni principio reabierto. Lista para que el usuario decida su aprobación.
Correcciones aplicadas (redacción y coherencia):
- Regla 15: el punto «Todos los avisos…» estaba pegado al de «Obra de camino parada»; separado.
- F2: el balance que muestra el plano no cuenta lo que guardan los acopios con agua, como el aviso en el acto de la regla 15.
- Requisitos de interfaz: la ficha del acopio muestra la madera (regla 5 la guarda) y el estado «con agua», que la regla 14 nombra como estado de la obra y no tenía dónde verse más que el agua misma.
- Resumen de decisiones: el aviso de conexión decía «al terminar el último corte»; ahora «con la apertura», como la regla 3 tras la séptima.
- `pruebas.md`: CA-83b sin atribuir a generación la altura de después del relleno (la mantiene terraformación); CA-93n comprueba también el aviso en el acto.
Hallazgos:
- [RECOMENDADO] Regla 5, reserva previa: el tramo cuya reserva espera en un acopio con agua sigue Pendiente, sin marca propia; lo que se ve es el agua sobre el acopio y su ficha. Es lo decidido (opción a); se anota por si el usuario quiere que la ficha del tramo diga que espera al acopio.
- [RECOMENDADO] Regla 4 (T-D4) con la interpretación vigente sobre la tierra comprometida: si espera en un acopio con agua más de `dias_atasco_aviso` días, queda libre (causa ajena) y otro relleno con menor identificador puede reservarla antes que el suyo cuando el acopio se seca. Coherente con T-D4; no se ve problema real, solo se señala.
- [RECOMENDADO] Otras obras: la regla 5 deja reservar la piedra y la madera de un acopio a cualquier obra; que no se reserve de un acopio con agua lo dice esta especificación para sus reservas, pero `construccion/obras` y `produccion/recursos-y-materiales` (sin especificación) tendrán que heredarlo.
- [RECOMENDADO] Siguen de la séptima, sin aplicar: si un acopio colocado recibe antes de estar preparado; CA-12, CA-13 y CA-14 con varias razones.
- Propuestas para otros documentos: `interfaz/herramientas-de-trazado` (aprobada; por /propagate-design-change): «el agua entrará al terminar el último corte» en la tabla de la regla 3 y en los párrafos siguientes → «con la apertura»; filas «tierra que falta» y «material insuficiente» sin contar los acopios con agua; causa «cauce del río» del escalón abierto en la ficha (ya no existe). `logistica/caminos`: la madera de una pasarela reserva «como el material de un muro», así que ya hereda saltarse los acopios con agua; conviene decirlo.
Huellas (git hash-object):
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada): df7fc610cc7e446096cca5ae386f206fc49fd30c
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada): f5e5284b45e9eed9ae2ea7a792b490734fc70e1b
- docs/10-sistemas/mundo/terraformacion/especificacion.md (tras corregir): 9e0eafd65123d5173e0d682a0139cdf69af31f2c
- docs/10-sistemas/mundo/terraformacion/pruebas.md (tras corregir): bbc294f7589b0ecf81e738a333555eb653703390
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 7a4fb0f26cd07483fbe0d39337eae05d65a9ae32
- docs/10-sistemas/agua/hidrologia/especificacion.md: 59aa39863352aa7cfe92bf514b8602b24dc7d570
- docs/10-sistemas/logistica/caminos/especificacion.md: 6660da31189c07b2f84330033bc4aec765502877
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (aprobada): 5674c7e136e05bfa7bde47034333eb2ce2099d42
- docs/10-sistemas/partida/tiempo/especificacion.md (aprobada): bde5633c452f12fc73c5f3441a1c16987a1375b7
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisión y aprobación del usuario — 2026-11-25 (tras la octava revisión)
- **Ficha de un tramo cuya reserva previa espera en un acopio con agua** (pregunta no bloqueante de la octava): opción (a). No lo dice la ficha del tramo; basta con el agua y la ficha del acopio.
- **Interpretaciones vigentes** (sin objeción en la octava): la regla de saltarse los acopios con agua vale también para la piedra y la madera de los muros, y la tierra comprometida también se los salta.
- **Aprobación:** con la octava revisión en «lista para aprobar», el usuario aprueba la especificación (estado: aprobado). Desde aquí, cualquier cambio pasa por `/propagate-design-change` y se aplica en modo admin. Pendiente fuera de este documento: la revisión de reglas que no son física que se va a hacer en caminos, terraformación y herramientas puede proponer cambios aquí; irán por esa vía.

## Cambios en modo admin — 2026-11-26 (reglas que no son física)
Sesión principal en modo admin. Aplica `production/informes/cambios-de-diseno/propuesta-admin-2026-11-25.md` (apartados C y D) con sus correcciones obligatorias y las preguntas [P-xx] resueltas con su opción (a), contrastado con el texto vigente de `logistica/caminos` (aprobada, 2026-11-26). Sin /design-review; el estado no cambia.
- **Regla 5, acopios:** se colocan también sobre un camino; un acopio corta el paso en cualquier sitio y sus celdas vuelven a recorrerse en cuanto se vacía, no al retirarlo (correcciones del 2026-11-26, alineadas con caminos, regla 8); no se colocan bajo el tablero de una pasarela. Una obra que pisa un acopio lo vacía con un tramo de vaciado (solo transporte; Bajo agua si el acopio está con agua) y lo retira.
- **Reglas 7, 9 y 11, muros y paredes de roca:** solo impiden el encargo que les quita el apoyo (`muro_sin_apoyo`); rellenar contra ellos se puede; encargo de demoler un muro (`horas_demoler_muro_m2`, 1 / 2 h/m², nuevo en F3 y Parámetros), con el talud que lo sustituye si contiene un desnivel. Se mantiene «no se terraforma bajo un edificio».
- **Regla 8:** D3 (`ancho_talud_max_m`) y D4 (ángulo del relleno) quedan como simplificaciones técnicas.
- **Regla 11, pasarela:** la obra la tira solo si deja el terreno por encima del tablero o rebaja el terreno bajo un pilar; quitada la holgura. «Sin marcas en el terreno»: quitada la referencia a la hondonada de caminos, que ya no existe.
- **Reglas 3, 12 y 14, estados, interacción, casos límite, requisitos de interfaz, referencias:** según la propuesta (tramo de vaciado; cierre que vacía un acopio salvo con agua; ficha de muro con «demoler muro»).
- **Caso límite de la entrada o la salida del río cerrada:** cita la regla 2 de `agua/hidrologia` (el caudal sigue entrando por el borde).
- Preguntas abiertas: entrada 9 (reglas que no son física), cerrada. D2 (excavar bajo agua somera) sigue sin decisión.
- `pruebas.md`: reescritos CA-48, CA-86b, CA-65g, CA-87a y CA-87b; ajustados CA-35, CA-41, CA-72 y CA-78; nuevos CA-94a a CA-94h (CA-94f con el acopio vacío transitable y el acopio fuera de un camino; CA-94h, cierre sobre un acopio).
Pendiente fuera de este documento: `data/` y el registro TR, si existen: añadir `horas_demoler_muro_m2`. Caminos (decisión del 2026-11-26) pide reflejar que la causa de una isla creada por un acopio es la obra que lo coloca o lo llena.
- Sin vados (decisión del usuario, 2026-11-26): la regla 11 («Sin marcas en el terreno») y la regla 14 ya no nombran el vado.

## Cambios en modo admin — 2026-11-26 (propagación de recursos-y-materiales)
Sesión principal en modo admin, con las decisiones de `produccion/recursos-y-materiales` (borrador, 2026-11-26; su sección Dependencias). Sin /design-review; el estado no cambia.
- Referencia rápida y Dependencias: `produccion/recursos-y-materiales` deja de ser provisional (sigue provisional `logistica/transporte`). Fila de Dependencias, Interacción y Referencias cruzadas con IDs `tierra`, `piedra`, `madera` y `lena`, existencias y reservas (F3) y montones sueltos; `relacionados` lo añade.
- Regla 13: la planta retirada da madera y leña (dos recursos, cantidades de la lista de especies), que van a un almacenamiento con sitio o quedan como montón suelto en su celda. Nueva viñeta: la obra traslada los montones sueltos de su huella antes de cambiar la celda (a un almacenamiento o a la celda libre más cercana fuera de la huella); un montón no hace el encargo no construible ni corta el paso, y con agua encima no se mueve, así que la celda espera. Regla 3, punto 1, lo incluye en el orden mínimo.
- Dependencias, `ecologia/vegetacion`: el contrato provisional pasa a madera y leña por planta en la lista de especies.
- pruebas.md: CA-24 con madera y leña en m³ y un almacenamiento; nuevos CA-24b (montón suelto sin almacenamiento), CA-24c (traslado antes del cambio) y CA-24d (montón con agua); CA-05c cuenta la madera y la leña de las plantas.

## Cambios en modo admin — 2026-11-26 (decisiones del usuario sobre la propagación de recursos y clima)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-26 (aceptó las recomendadas). Sin /design-review; el estado no cambia. Sustituye el «almacenamiento con sitio» de la entrada anterior (commit 74e47bf).
- Regla 13, «Lo que dejan»: la madera y la leña de una planta retirada van adonde decida `logistica/almacenamiento` (sin especificación todavía); mientras tanto quedan como montón suelto en la celda de la planta. No van al acopio.
- Regla 13, «Montones sueltos en la huella»: la obra los traslada adonde decida `logistica/almacenamiento`; mientras tanto, a la celda libre más cercana fuera de la huella, donde siguen como montón suelto.
- Regla 5: el acopio solo guarda materiales de obra (tierra, piedra y la madera de los muros cancelados); no guarda madera ni leña de plantas.
- **Confirmado por el usuario:** un montón suelto con agua encima no se traslada y la obra espera a que baje el agua (regla 13; CA-24d).
- Dependencias, Interacción y Referencias cruzadas: nueva fila `logistica/almacenamiento` (sin especificación, débil; provisional: montón suelto).
- pruebas.md: CA-24 sin almacenamiento; CA-24b pasa a comprobar que el acopio no recibe madera ni leña y que quedan como montón suelto; CA-24c, traslado a la celda libre más cercana y el acopio no lo recibe; CA-24d anota la confirmación; CA-05c sin «otros almacenamientos» y la madera de las plantas nunca entra en un acopio.

## Cambios en modo admin — 2026-11-26 (propagación de recursos-rev)
Sesión principal en modo admin, con la primera revisión de `produccion/recursos-y-materiales` (NEEDS REVISION, decisiones del usuario del 2026-11-26; commit bd852d0) y la decisión del usuario de cfa2598 (el acopio solo guarda materiales de obra), que manda. Sin /design-review; el estado no cambia. Ya estaban aplicados (admin2 y admin4): quitar «provisional» de recursos en la Referencia rápida y Dependencias.
- Regla 13, «Lo que dejan»: la planta retirada da madera, leña y residuo vegetal según la especie (cualquiera puede ser 0, nunca los tres). Sustituye «madera y leña».
- Regla 13, nueva viñeta «Dónde quedan» (regla 9 de recursos, excepción de las plantas retiradas por una obra): no quedan en la celda de la planta; como el acopio no los admite, van directamente como montón a la celda libre más cercana fuera de la huella. Mientras no exista `logistica/almacenamiento`, ese es su destino. Sustituye «queda como montón suelto en la celda de la planta» (cfa2598).
- Regla 13, «Montones sueltos en la huella»: el traslado es un tramo de traslado, antes que los tramos que tocan el montón. Nueva viñeta «Montón con agua encima» (decisión del usuario): el tramo de traslado está Bajo agua con el criterio de lámina de la regla 14 y solo esperan los tramos que dependen de él. Sustituye «la obra espera a que baje el agua» (confirmación anterior, revocada por esta decisión).
- Regla 5, nueva viñeta «Acopio sobre un montón suelto»: absorbe lo que admite si cabe; el resto se traslada fuera como cualquier montón de una huella. Regla 5: el acopio tampoco guarda el residuo vegetal de las plantas.
- Regla 14, estados del tramo y Cadencias: el tramo de traslado de un montón con agua pasa a Bajo agua como el de vaciado.
- Interacción, Dependencias y Referencias cruzadas: `residuos_vegetales`, compromisos (regla 8 y F3 de recursos), celda libre y excepción de las plantas (regla 9), montón con agua (Casos límite de recursos); el contrato provisional con `ecologia/vegetacion` y `logistica/almacenamiento` pasa a madera, leña y residuo vegetal.
- pruebas.md: CA-24 con residuo vegetal; nuevo CA-24a (planta sin madera ni leña, como una xerófila); CA-24b, el producto va fuera de la huella y ninguna celda de la huella tiene montón; CA-24c, con tramo de traslado; CA-24d reescrito (tramo de traslado Bajo agua con las fronteras del criterio de lámina); nuevos CA-24e (solo esperan los tramos que dependen del montón) y CA-24f (acopio sobre un montón); CA-05c cuenta también el residuo vegetal.
- Sin decidir: si la madera de un montón (que no guarda su origen) cuenta como «lo que el acopio admite» al colocar un acopio encima. Queda como `[PREGUNTA]` en la regla 5 y en Preguntas abiertas (10), con opciones. CA-24f usa piedra y leña para no depender de ella.

## Cambios en modo admin — 2026-11-26 (propagación de recursos-rev: pasarela borrada)
Sesión principal en modo admin, con la decisión del usuario del 2026-11-26 aplicada en `logistica/caminos`, regla 12 (la madera de una pasarela borrada, en obra o terminada, vuelve como recuperada). Sin /design-review; el estado no cambia.
- Regla 11: lo que se pierde de un camino borrado es su trabajo; la madera de una pasarela borrada vuelve como recuperada. El aviso del plano dice que se pierde la pasarela, ya no «y su madera».
- pruebas.md: CA-87b sin «y su madera» y con la madera recuperada (remite a CA-62f de caminos).

## Cambios en modo admin — 2026-11-26 (decisiones del usuario sobre las preguntas de admin5)
Sesión principal en modo admin, con las opciones recomendadas que el usuario aceptó el 2026-11-26. Sin /design-review; el estado no cambia.
- Pregunta 10, opción (a): un acopio colocado sobre un montón solo absorbe tierra y piedra, si caben; nunca la madera (un montón no guarda su origen), ni la leña ni el residuo vegetal, que se trasladan fuera como cualquier montón de una huella. Regla 5 reescrita; pregunta 10 cerrada.
- pruebas.md: nuevo CA-24g (montón con tierra, madera y residuo vegetal bajo un acopio: absorbe solo la tierra).
- Regla 11 (decisión del usuario sobre `logistica/caminos`): la madera de una pasarela borrada nace entera, como montón suelto, en la celda libre más cercana al centro de la pasarela fuera de la huella de la obra que la borra.

## Cambios en modo admin — 2026-11-26 (decisiones del usuario sobre el desmantelamiento)
Sesión principal en modo admin. Sin /design-review; el estado no cambia.
- pruebas.md: CA-87b remite a CA-62o de `logistica/caminos` (antes CA-62f, renumerado porque caminos tenía dos criterios con ese número). Sin cambios de contenido.

## Cambios en modo admin — 2026-11-26 (propagación de luz-rev y clima-rev)
Sesión principal en modo admin, con la regla 10 ampliada de `interfaz/ciclo-de-luz` (luz-rev, decisiones del usuario del 2026-11-26). De clima-rev no hay nada que propagar aquí. Sin /design-review; el estado no cambia.
- Requisitos visuales (obra en curso): la marca de un tramo bajo agua se dibuja sin sombreado: no le afectan la luz, el tono, la niebla ni el procesado de pantalla. No es una marca de estado crítico, así que el terreno, la vegetación y los edificios la pueden tapar (regla 10 de ciclo de luz: las demás marcas, con oclusión).
- Referencia rápida, Dependencias y Referencias cruzadas: añade `interfaz/ciclo-de-luz` (débil); `relacionados` lo añade.
- pruebas.md: nuevo CA-38b (captura de la marca bajo agua a mediodía, de noche y con la luz fija).

## Cambios en modo admin — 2026-11-26 (decisiones de las segundas revisiones)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-26 sobre las segundas revisiones de `produccion/recursos-y-materiales` (2a, 5a y 8a) y `mundo/clima` (dependientes que no la nombraban). Sin /design-review; el estado no cambia.
- Regla 13 (recursos 5a): `horas_retirar_planta` es el único parámetro de trabajo por planta, compartido con la tala de `produccion/recoleccion`: retirar cuesta lo mismo que talar. F3 y Parámetros lo anotan.
- Regla 7 (recursos 8a): qué es roca lo dice la propiedad `tipo` del sustrato en el catálogo de generación (su regla 6), nunca el nombre; vale para los sustratos de mods.
- Regla 11 (pasarela bajo una obra; recursos 2a): la madera de una pasarela construida nace como recuperada; la que estaba en la obra de una pasarela en obra pasa a montón sin contar como entrada (`logistica/caminos`, regla 12).
- Dependencias: generación e hidrología figuraban como borrador y están aprobadas; la fila de generación añade el `tipo` de sustrato. «Dependen de terraformación» añade `mundo/clima` (lee el relieve para el microclima) y `produccion/recoleccion` (comparte el parámetro). `relacionados` añade clima.
- pruebas.md: CA-87b con la madera de la pasarela en obra; nuevo CA-10d (sustrato de mod de tipo roca).

## Cambios en modo admin — 2026-11-26 (decisiones de las terceras revisiones)
Sesión principal en modo admin, con las decisiones del usuario sobre las terceras revisiones (recursos-rev3 y luz-rev3). Sin /design-review; el estado no cambia.
- Regla 11: la madera de una pasarela borrada solo entra como recuperada si ya estaba consumida (la de una pasarela terminada); la de una pasarela en obra no cuenta como entrada (caminos, regla 12).
- Regla 13: si un montón no tiene ninguna celda libre, los tramos de la obra que tocan su celda esperan (recursos, pregunta 4).
- Regla 5: «agua visible» de la celda libre = lámina del paso >= `profundidad_visible_min_m` (recursos 5a); el excedente y la tierra comprometida que van a un acopio lejano nacen «en tránsito hacia el almacenamiento que declare su dueño» (7a); el acopio admite la madera de cualquier obra cancelada al cancelar una pasarela (7a).
- Requisitos visuales y Dependencias: ninguna marca de obra de terraformación la tapan el agua, la lluvia ni las nubes; las críticas van encima y su parte tapada lleva trazo distinto (luz 9a).
- pruebas.md: CA-24h, CA-24i, CA-24j y CA-38c nuevos.

## Cambios en modo admin — 2026-11-26 (decisiones de las terceras revisiones, 3)
Sesión principal en modo admin. Sin /design-review; el estado no cambia.
- Regla 13, «Dónde quedan»: «directamente como montón suelto» pasa a «en tránsito, con el tramo de traslado de la obra» (decisión 6a de la tercera revisión de recursos: lo que deja una planta retirada llega a la celda libre con el traslado de la obra, no sin coste). No contradice la regla 5 (cuarta manera de nacer, «en tránsito hacia el almacenamiento que declare su dueño»): aquí el destino provisional es la celda libre mientras no exista `logistica/almacenamiento`.
- pruebas.md: CA-24b ajustado (van en tránsito con el tramo de traslado).

## Cambios en modo admin — 2026-11-27 (decisiones de suelo, vegetación y almacenamiento)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-27 (opción recomendada en todas las preguntas de `mundo/suelo`, `ecologia/vegetacion` y `logistica/almacenamiento`). Sin /design-review; el estado no cambia.
- Regla 6: las propiedades que define suelo son `mo_pct` y `ph` (atributos continuos de la tierra con suelo).
- Regla 5: nueva viñeta «Almacenamiento pisado por una obra»: construible, con un tramo de vaciado antes de los tramos que lo tocan (regla 3, punto 1), con agua Bajo agua, y las celdas dejan de ser del almacenamiento al terminar. Un acopio no se coloca sobre un almacenamiento (regla 5, «Dónde se coloca»).
- Regla 13: el destino de las plantas retiradas y de los montones de la huella pasa a ser el más cercano entre la celda libre y un almacenamiento con hueco (si empatan, el almacenamiento; lo que no cabe, a la celda libre), según la regla 13 de almacenamiento. Las cantidades de una planta dependen de su tamaño y estado (F11 de vegetación).
- Interacción, Dependencias y Referencias cruzadas: suelo, almacenamiento y vegetación figuran como borrador, no «sin especificación».
- pruebas.md: CA-94i (almacenamiento pisado), CA-94j (con agua), CA-24k (destino al almacenamiento más cercano), CA-24l (acopio no sobre almacenamiento) y CA-24m (cantidad según tamaño y estado).

## Cambios en modo admin — 2026-11-27 (decisiones de las primeras revisiones)
Sesión principal en modo admin (admin15), con las decisiones del usuario del 2026-11-27 sobre las primeras revisiones de suelo, vegetación y almacenamiento (opción recomendada en todas; propagación de la primera revisión de vegetación). Sin /design-review; el estado no cambia.
- Regla 13: nueva viñeta «Aviso de zona modificada». Cuando un tramo cambia el terreno de una celda con plantas o herbácea, terraformación publica el aviso de esa celda (el dato técnico de `mundo/generacion-del-mapa`, que lee `ecologia/vegetacion`, regla 21). No es un aviso al jugador.
- Tabla de interacción con vegetación: nombra el aviso.
- pruebas.md: CA-24n (el aviso se publica por celda con plantas o herbácea, en el paso en que cambia el terreno).

## Cambio aprobado por el usuario (2026-11-27)
Sesión principal en modo admin, consecuencia de las decisiones del usuario sobre el borrador de `construccion/obras`. Sin /design-review; el estado sigue siendo aprobado.
- Tabla de dependencias: `construccion/obras` pasa de «sin especificación» a enlace (`construccion/obras/especificacion.md`), donde figura el borrador.
- Por qué: obras ya tiene especificación (borrador) y las reglas 2 y 3 de terraformación se ejecutan allí.

## Cambio aprobado por el usuario (2026-11-27) — tramo En ejecución
Sesión principal en modo admin, decisión del usuario («recomendadas en todas»), según obras OB2. Sin /design-review; el estado sigue siendo aprobado.
- Estados, tramo: la fila Pendiente → En ejecución pasa de «obras le asigna colonos» a «llega el primer colono al sitio del tramo».

## Cambio aprobado por el usuario (2026-11-29): consulta de extracción (M28) y plataforma de unión en ladera (U1)
Sesión auxiliar de la principal en modo admin (decisiones de `production/informes/decisiones/2026-11-29-revisiones-y-prototipos.md`). El estado sigue siendo aprobado.
- **Regla 8:** consulta de solo lectura «¿aceptaría `extraer_celda` y cuánto bajaría?» (M28) y la plataforma de una unión de caminos sigue la pendiente: horizontal de lado y en rampa en el sentido de la ladera (U1; su corte y relleno se rigen por `ajuste_terreno_max_m` de caminos).
- pruebas.md: CA-95 y CA-96.

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones

Aplicada la propuesta 3 de la extensión de trazado: requisitos de interfaz: la herramienta de terreno dice que una columna de una cara con acequia está bloqueada por una obra hidráulica (se demuele antes). Sin cambio de reglas. Criterio nuevo CA-97.
