# Documentación de The Grass
> Generado por /indexar-docs el 2026-11-27 (última pasada: tras los borradores de trabajo, ciclo de vida, edificios, recolección y minería). No editar a mano dentro del bloque.

<!-- indice:inicio -->
## Estado general
| Estado | Documentos |
|---|---|
| borrador | 59 |
| en-revision | 0 |
| aprobado | 23 |
| Preguntas abiertas | 72 |

Cuenta los 82 documentos con cabecera YAML (los 68 anteriores más la especificación y el `pruebas.md` de `colonos/trabajo`, `colonos/ciclo-de-vida`, `construccion/edificios`, `produccion/recoleccion` y `produccion/mineria`, y las fichas de investigación de realismo del agua y de los spikes 4 y 5; todos en borrador). El recuento de preguntas abiertas suma ciclo de vida 2, edificios 1, minería 25 y el registro TR +1 (la 8); no recuenta las fichas de investigación nuevas. Los 14 borradores de entrada de `00-vision/borradores/` no tienen cabecera (ver "Problemas encontrados").

## Visión
- [Visión](00-vision/README.md): índice de la carpeta
- [Descripción del juego](00-vision/descripcion-del-juego.md): del usuario (aprobado, sin preguntas abiertas)
- [Pilares](00-vision/pilares.md): aprobado
- [Lore](00-vision/lore.md): borrador
- Glosario: pendiente
- [Borradores de entrada](00-vision/borradores/README.md) (15 `.md` y el PDF de referencias visuales); su destino está en la [trazabilidad](10-sistemas/trazabilidad-borradores.md)

## Sistemas
[Mapa de sistemas](10-sistemas/mapa-de-sistemas.md) (borrador, 2 preguntas) · [Trazabilidad de los borradores](10-sistemas/trazabilidad-borradores.md) (borrador)

| Sistema | Subsistema | Especificación | Pruebas | Técnica | ADRs | Preguntas |
|---|---|---|---|---|---|---|
| [mundo](10-sistemas/mundo/README.md) | generacion-del-mapa | [aprobado](10-sistemas/mundo/generacion-del-mapa/especificacion.md) | [borrador](10-sistemas/mundo/generacion-del-mapa/pruebas.md) | — | — | 4 |
| | terraformacion | [aprobado](10-sistemas/mundo/terraformacion/especificacion.md) | [borrador](10-sistemas/mundo/terraformacion/pruebas.md) | — | — | 0 |
| | suelo | [aprobado](10-sistemas/mundo/suelo/especificacion.md) | [borrador](10-sistemas/mundo/suelo/pruebas.md) | — | — | 0 (las 19, resueltas el 2026-11-27) |
| | clima | [aprobado](10-sistemas/mundo/clima/especificacion.md) | [borrador](10-sistemas/mundo/clima/pruebas.md) | — | — | 0 (la 6 y la 7, cerradas el 2026-11-26) |
| [agua](10-sistemas/agua/README.md) | hidrologia | [aprobado](10-sistemas/agua/hidrologia/especificacion.md) | [borrador](10-sistemas/agua/hidrologia/pruebas.md) | — | — | 4 (spike R-04) |
| | obras-hidraulicas | pendiente | pendiente | — | — | 0 |
| | riego | pendiente | pendiente | — | — | 0 |
| [ecologia](10-sistemas/ecologia/README.md) | estado-ecologico | pendiente | pendiente | — | — | 0 |
| | vegetacion | [aprobado](10-sistemas/ecologia/vegetacion/especificacion.md) | [borrador](10-sistemas/ecologia/vegetacion/pruebas.md) | — | — | 0 (las 31, resueltas el 2026-11-27) |
| | fauna | pendiente | pendiente | — | — | 0 |
| | reforestacion | pendiente | pendiente | — | — | 0 |
| [colonos](10-sistemas/colonos/README.md) | atributos-y-habilidades | [aprobado](10-sistemas/colonos/atributos-y-habilidades/especificacion.md) | [borrador](10-sistemas/colonos/atributos-y-habilidades/pruebas.md) | — | — | 6 (1 a 3 aplazadas; 4, 6 y 7 de otras especificaciones) |
| | ciclo-de-vida | [borrador](10-sistemas/colonos/ciclo-de-vida/especificacion.md) | [borrador](10-sistemas/colonos/ciclo-de-vida/pruebas.md) | — | — | 2 (13 y 14; 1 a 12 decididas el 2026-11-27) |
| | necesidades | [aprobado](10-sistemas/colonos/necesidades/especificacion.md) | [aprobado](10-sistemas/colonos/necesidades/pruebas.md) | — | — | 0 (las 13, resueltas el 2026-11-27) |
| | trabajo | [borrador](10-sistemas/colonos/trabajo/especificacion.md) | [borrador](10-sistemas/colonos/trabajo/pruebas.md) | — | — | 0 (las 11, decididas el 2026-11-27) |
| | salud | pendiente | pendiente | — | — | 0 |
| | nutricion | pendiente | pendiente | — | — | 0 |
| | animo | pendiente | pendiente | — | — | 0 |
| | ocio | pendiente | pendiente | — | — | 0 |
| | transporte | pendiente | pendiente | — | — | 1 (en el README) |
| [produccion](10-sistemas/produccion/README.md) | recursos-y-materiales | [aprobado](10-sistemas/produccion/recursos-y-materiales/especificacion.md) | [borrador](10-sistemas/produccion/recursos-y-materiales/pruebas.md) | — | — | 0 |
| | zonas | [aprobado](10-sistemas/produccion/zonas/especificacion.md) | [aprobado](10-sistemas/produccion/zonas/pruebas.md) | — | — | 0 (las 9, resueltas el 2026-11-27) |
| | procesos-y-subproductos | pendiente | pendiente | — | — | 0 |
| | recoleccion | [borrador](10-sistemas/produccion/recoleccion/especificacion.md) | [borrador](10-sistemas/produccion/recoleccion/pruebas.md) | — | — | 0 (decididas el 2026-11-27) |
| | mineria | [borrador](10-sistemas/produccion/mineria/especificacion.md) | [borrador](10-sistemas/produccion/mineria/pruebas.md) | — | — | 25 |
| | herramientas | pendiente | pendiente | — | — | 0 |
| | cocina | pendiente | pendiente | — | — | 0 |
| [agricultura](10-sistemas/agricultura/README.md) | cultivos | pendiente | pendiente | — | — | 0 |
| | ganaderia | pendiente | pendiente | — | — | 0 |
| [logistica](10-sistemas/logistica/README.md) | almacenamiento | [aprobado](10-sistemas/logistica/almacenamiento/especificacion.md) | [borrador](10-sistemas/logistica/almacenamiento/pruebas.md) | — | — | 0 (las 7, resueltas el 2026-11-27) |
| | transporte | pendiente | pendiente | — | — | 0 |
| | caminos | [aprobado](10-sistemas/logistica/caminos/especificacion.md) | [borrador](10-sistemas/logistica/caminos/pruebas.md) | — | — | 3 (2 aplazadas) |
| [construccion](10-sistemas/construccion/README.md) | edificios | [borrador](10-sistemas/construccion/edificios/especificacion.md) | [borrador](10-sistemas/construccion/edificios/pruebas.md) | — | — | 1 (la 18; 1 a 17 decididas el 2026-11-27) |
| | obras | [aprobado](10-sistemas/construccion/obras/especificacion.md) | [aprobado](10-sistemas/construccion/obras/pruebas.md) | — | — | 0 (las 11, resueltas el 2026-11-27) |
| [energia](10-sistemas/energia/README.md) | mecanica | pendiente | pendiente | — | — | 0 |
| | vapor-y-carbon | pendiente | pendiente | — | — | 0 |
| | electricidad | pendiente | pendiente | — | — | 0 |
| [progresion](10-sistemas/progresion/README.md) | investigacion | pendiente | pendiente | — | — | 0 |
| | tecnologias | pendiente | pendiente | — | — | 0 |
| | ruinas | pendiente | pendiente | — | — | 0 |
| [partida](10-sistemas/partida/README.md) | tiempo | [aprobado](10-sistemas/partida/tiempo/especificacion.md) | [borrador](10-sistemas/partida/tiempo/pruebas.md) | — | — | 3 (3 aplazadas) |
| | inicio-y-fin | pendiente | pendiente | — | — | 0 |
| | guardado | pendiente | pendiente | — | — | 0 |
| | opciones-y-mods | pendiente | pendiente | — | — | 0 |
| [interfaz](10-sistemas/interfaz/README.md) | capas-de-informacion | pendiente | pendiente | — | — | 0 |
| | herramientas-de-trazado | [aprobado](10-sistemas/interfaz/herramientas-de-trazado/especificacion.md) | [borrador](10-sistemas/interfaz/herramientas-de-trazado/pruebas.md) | — | — | 1 (aplazada) |
| | avisos | [aprobado](10-sistemas/interfaz/avisos/especificacion.md) | [borrador](10-sistemas/interfaz/avisos/pruebas.md) | — | — | 0 |
| | camara-y-controles | [aprobado](10-sistemas/interfaz/camara-y-controles/especificacion.md) | [borrador](10-sistemas/interfaz/camara-y-controles/pruebas.md) | — | — | 0 |
| | ayuda | pendiente | pendiente | — | — | 0 |
| | ciclo-de-luz | [aprobado](10-sistemas/interfaz/ciclo-de-luz/especificacion.md) | [borrador](10-sistemas/interfaz/ciclo-de-luz/pruebas.md) | — | — | 0 |

## Arquitectura
- [Registro de requisitos técnicos (TR)](20-arquitectura/requisitos-tecnicos.md): borrador, 6 preguntas abiertas (22 TR nuevos el 2026-11-27: suelo, vegetación, almacenamiento y el orden de la fase 3; y 34 más: trabajo, ciclo de vida, edificios, recolección, minería y TR-agua-011, obstáculos dinámicos en el agua 2D). Falta el resto de la arquitectura (capas, flujo, ADR).

## Investigación
- [Síntesis de los borradores de visión](30-investigacion/sintesis-borradores-2026-11-20.md): borrador
- [Revisión del árbol de sistemas](30-investigacion/revision-arbol-sistemas-2026-11-21.md): borrador
- [Revisión de alcance del mapa de sistemas](30-investigacion/revision-alcance-2026-11-21.md): borrador
- [Spike — terreno, agua y caminos juntos (R-01, R-04, R-06)](30-investigacion/spike-terreno-agua-caminos.md): borrador, resultado parcial, 7 preguntas abiertas
- [Spike — método único del agua](30-investigacion/spike-agua-metodo-unico.md): borrador, 6 preguntas abiertas (lista «Preguntas nuevas»)
- [Spike — agua a 10x: GPU dispersa y multirresolución](30-investigacion/spike-agua-gpu-multirresolucion.md): borrador, resultado parcial, 1 pregunta abierta (hardware objetivo, R-04); S1–S6 respondidas el 2026-11-27
- [Spike 4 — G con el render y paso local en el tiempo](30-investigacion/spike-agua-render-paso-local.md): borrador, resultado parcial
- [Spike 5 — tormenta repartida, palancas de G y obstáculos](30-investigacion/spike-agua-optimizacion-tormenta.md): borrador, resultado parcial (P0 descarta la candidata B)
- [Estado del arte del agua](30-investigacion/estado-del-arte-agua.md): borrador (con «Correcciones posteriores», 2026-11-27)
- [Realismo del agua: fenómenos, ejes y renuncias](30-investigacion/agua-realismo-y-renuncias.md): borrador

## Referencias
- [Referencias](90-referencias/README.md): índice de la carpeta
- [Ficha de versión del motor (Godot)](90-referencias/godot/version.md): borrador

## Problemas encontrados
1. **Borradores sin cabecera YAML** (14): agriculture, colonist-attributes, colonist-mood, cooking, ecology, exploration, logistics, medicine, tech-catalog, tech-tree, tools, water, world-generation y zone-system. Son material de entrada del usuario.
2. **Nombres fuera de la norma** en `00-vision/borradores/`: los borradores están en inglés y el PDF `The_Grass_Referencias_Visuales.pdf` usa mayúsculas y guiones bajos.
3. **Carpetas sin README**: resuelto el 2026-11-24 (`00-vision/`, `00-vision/borradores/`, `90-referencias/` y `90-referencias/godot/` ya tienen README).
4. **Descripción del juego**: resuelto el 2026-11-24 a petición del usuario (título, encabezado, primer párrafo y leyenda ya no dicen "propuesta").
5. **Preguntas en README**: `colonos/ciclo-de-vida` y `colonos/transporte` (subsistema nuevo del 2026-11-26: frontera con `logistica/transporte`) llevan una `[PREGUNTA]` cada uno en el texto manual; se cuentan en su sistema. El `[PREGUNTA 1]` de `partida/tiempo/README.md` se quitó el 2026-11-24, al cerrar el usuario la pregunta 1 de la descripción.
13. **Revisiones de `partida/tiempo`** (2026-11-24: cuatro, todas NEEDS REVISION, tamaño L; registro en `revisiones.md`). La cuarta, en sesión independiente y degradada a lean por el límite de uso, dejó 2 bloqueos (sol a 50x y órdenes en cola); se corrigieron en esa misma sesión con decisiones del usuario, así que necesita otro `/design-review` en una sesión nueva. Propagada a `agua/hidrologia` e `interfaz/herramientas-de-trazado` (informes en `production/informes/cambios-de-diseno/`). Quedan 5 preguntas abiertas en hidrología y el cambio de Espacio en `interfaz/camara-y-controles` (aprobada), que se aplica en modo admin.
14. **Séptima revisión de `partida/tiempo`** (2026-11-25, sesión independiente, NEEDS REVISION, tamaño M, 3 bloqueos). Se corrigió en la misma sesión con decisiones del usuario, así que necesita una octava `/design-review` en una sesión nueva. El sol y la luz pasaron a `interfaz/ciclo-de-luz` (subsistema nuevo, n.º 48 del mapa; redactado con `/design-system` el 2026-11-26 en la sesión luz-ds, borrador completo sin preguntas abiertas, pendiente de `/design-review`). Propagada a hidrología, caminos y herramientas de trazado (informe `impacto-2026-11-25-partida-tiempo-revision-7.md`). En `interfaz/camara-y-controles` (aprobada) queda pendiente de aplicar en modo admin: Ctrl+Tab, la guarda con Intro, y Supr y Ctrl+Mayús+Z sobre un plano en cola.
6. **Criterio de recuento** (usuario, 2026-11-24): se cuentan las preguntas abiertas únicas de la lista "Preguntas abiertas" de cada documento. No cuentan las leyendas de marcas (`pilares.md`, la descripción y la síntesis), las menciones en el texto, en `revisiones.md` o en `pruebas.md`, ni las preguntas cerradas. Recuento del 2026-11-25: descripción 0, mapa 3, hidrología 5, tiempo 3 (las 3 aplazadas; la 4, contraste de noche, pasó a ciclo de luz), ciclo de luz 8, caminos 3 (2 aplazadas), herramientas 1 (aplazada) y ciclo de vida 1 (en su README); total 24. La del árbol del difunto está a la vez en el mapa y en ciclo de vida. El 2026-11-26 ciclo de luz cerró sus 8 (sesión luz-ds): el total baja en 8. Al propagar recursos-rev (2026-11-26) se abren 1 en terraformación (madera de un montón y el acopio) y 2 en caminos (dónde nace la madera de una pasarela borrada; pasarela eliminada por el jugador): caminos 4 (2 aplazadas), total 36. Las tres se cierran el mismo día con las decisiones del usuario (opción a en las tres): terraformación 0, caminos 2 (aplazadas), total 33. **Recuento completo del 2026-11-26** (tras las propagaciones de ese día): descripción 0, mapa 3, generación 4, hidrología 4, tiempo 3 (aplazadas), caminos 3 (2 aplazadas y la nueva de cancelar un desmantelamiento y su espera bajo agua), herramientas 1 (aplazada), atributos 5 (1 a 3 aplazadas, 4 y 6 de otras especificaciones; la 5 se cerró con `colonos/transporte`), ciclo de vida 1 y transporte 1 (en sus README) y el registro TR 4; total 29 (25 sin el registro TR). El total anterior (33) no cuadraba con sus propias filas (atributos figuraba con 3 en el índice); este recuento lo sustituye. **Recuento completo tras el cierre de pendientes (2026-11-26):** recursos cierra su 4 y clima sus 6 y 7 (las tres se habían abierto después del recuento anterior y no figuraban en el índice); atributos abre la 7 (dueño del panel de zona); y aparecen dos que el índice no contaba: avisos 1 (la 23, embalse con aviso ya crítico) y ciclo de luz 1 (la 16, reparto al empezar o acabar un día cubierto). Quedan: mapa 3, generación 4, hidrología 4, tiempo 3 (aplazadas), caminos 3 (2 aplazadas), herramientas 1 (aplazada), atributos 6 (1 a 3 aplazadas; 4, 6 y 7 de otras especificaciones), avisos 1, ciclo de luz 1, ciclo de vida 1 y transporte 1 (en sus README) y el registro TR 4; total 32 (28 sin el registro TR). **Recuento tras las terceras revisiones (2026-11-26):** avisos cierra su 23 y ciclo de luz su 16 (sus especificaciones dicen «ninguna abierta»); clima y recursos siguen en 0. Quedan: mapa 3, generación 4, hidrología 4, tiempo 3 (aplazadas), caminos 3 (2 aplazadas), herramientas 1 (aplazada), atributos 6 (1 a 3 aplazadas; 4, 6 y 7 de otras especificaciones), ciclo de vida 1 y transporte 1 (en sus README) y el registro TR 4; total 30 (26 sin el registro TR).
7. **Mapa de sistemas**: corregida el 2026-11-23 la columna "Estado" de cámara y controles, que pasa a aprobado (con aprobación del usuario, 2026-11-23). Su línea 20 ("especificaciones escritas") se puso al día en modo admin el 2026-11-26, con las filas 2, 4, 9 y 44.
8. **README de herramientas de trazado**: su texto manual habla de "una herramienta común"; la especificación define dos (caminos y terreno). Es texto manual: solo se informa.
9. **Revisiones** (2026-11-23, sesión del bloque fundacional). Las cinco dieron NEEDS REVISION y se revisaron en la misma sesión con decisiones del usuario, así que todas necesitan un `/design-review` independiente en una sesión nueva:
   - Generación del mapa (primera, D1–D8) e hidrología (primera, H-D1–H-D8).
   - Terraformación (cuarta, T-D1–T-D4; T-D3: el río es orografía, sin ninguna protección) y caminos (quinta, C-D1–C-D8; W1 descartado).
   - Herramientas de trazado: verificación acotada de I1–I3 (resueltos) con cinco arreglos de alineación.
   - Cámara y controles: aprobada, sin cambios. En caminos y herramientas, las [PREGUNTA] de uniones y cultivos siguen aplazadas.
10. **Fechas de cabecera**: corregidas el 2026-11-23 las de la especificación, `pruebas.md` y `revisiones.md` de herramientas y el `revisiones.md` de cámara (con aprobación del usuario). Las huellas anotadas en sus registros son anteriores a ese cambio de fecha. Los `revisiones.md` de generación e hidrología recibieron su cabecera YAML después de escribirse, en el cierre de la sesión.
11. **Pendientes de otros documentos**:
   - Cerrados hoy: los de `mundo/generacion-del-mapa` (estratos, mapa estático del agua, ramblas, orillas, pendiente natural) y `agua/hidrologia` (nivel de crecida, "≥", estrato superficial, cita a caminos).
   - `construccion/edificios` (sin especificación): rechazar edificios en la huella de un encargo de terraformación sin terminar.
15. **README reclamados sin regenerar**: resuelto el 2026-11-26. Los bloques de índice de `mundo/clima/`, `produccion/recursos-y-materiales/` y `colonos/atributos-y-habilidades/` ya listan su especificación, pruebas y revisiones; `interfaz/ciclo-de-luz/` lista también su `revisiones.md`, y `00-vision/` muestra la descripción como aprobada, como dice su cabecera.
16. **Fila de clima en Dependencias de herramientas de trazado** (aprobada): sigue diciendo «viento local», mientras que su regla 16 ya dice «viento a ras de suelo» (cierre de pendientes, 2026-11-26). Propuesta de redacción para otra tanda de admin; solo se informa.
17. **Aprobación de cinco especificaciones (2026-11-26)**: avisos, recursos y materiales, clima, atributos y habilidades y ciclo de luz pasan a `aprobado`. Sus `pruebas.md` y `revisiones.md` siguen en borrador. Quedan aprobadas 12 especificaciones y 2 documentos de visión (14 en total).
18. **Suelo, vegetación y almacenamiento (2026-11-27)**: tres especificaciones en borrador, con todas sus preguntas resueltas por el usuario con la opción recomendada, sin `/design-review` independiente y propagadas a los documentos aprobados. Recuento tras la pasada: suelo 0, vegetación 2 (la 20 y la 21), almacenamiento 0 y el registro TR 5 (se añade la pregunta 6, los TR de ADR sin decidir); total 33 (28 sin el registro TR). **Recuento tras las decisiones del usuario sobre las preguntas nuevas (2026-11-27):** vegetación cierra la 20 (se mantiene la bajada de fertilidad de las especies) y la 21 (tolerancia al pH y a la sal aplazada a cultivos o estado ecológico) y deja de duplicar las preguntas 1 y 2: vegetación 0; hidrología cierra la 16 (`radio_orilla_m` = 4 m provisional), que el recuento anterior no contaba (hidrología queda en 4: la 2, 4, 5 y 6). Quedan: mapa 3, generación 4, hidrología 4, tiempo 3 (aplazadas), caminos 3 (2 aplazadas), herramientas 1 (aplazada), atributos 6, ciclo de vida 1 y transporte 1 (en sus README) y el registro TR 5; total 31 (26 sin el registro TR). Problema menor que sigue: el informe de revisiones de suelo no trae apartado de cobertura de `medicine.md` aunque se esperaba (ninguna fila de medicine apunta a suelo). Aviso de calibración de suelo y vegetación: el aporte de materia orgánica sale muy por debajo del objetivo (erial a fértil en unos 10 años); se calibra con el soak.
19. **Recuento tras las decisiones de la tercera pasada (2026-11-27):** suelo cierra la 17 (aporte realista; el objetivo de 10 años solo con enmiendas, y en el MVP la única es la ceniza) y vegetación cierra la 29, 30 y 31 (recuperación lenta del vigor tras la tala, `recuperacion_vigor_tala_dia`); ambos índices ya contaban 0, que ahora coincide con sus especificaciones. Generación recibe la banda de agua del chopo (0–12 m) sin cambios de texto en su especificación. Se suma la ficha del spike de terreno, agua y caminos con 7 preguntas nuevas en su lista «Preguntas nuevas». Quedan: mapa 3, generación 4, hidrología 4, tiempo 3 (aplazadas), caminos 3 (2 aplazadas), herramientas 1 (aplazada), atributos 6, ciclo de vida 1 y transporte 1 (en sus README), ficha del spike 7 y el registro TR 5; total 38 (33 sin el registro TR).
20. **Aprobación de tres especificaciones (2026-11-27)**: suelo, vegetación y almacenamiento pasan a `aprobado`; sus `pruebas.md` y `revisiones.md` siguen en borrador. Quedan aprobadas 15 especificaciones y 2 documentos de visión (17 en total). El recuento de preguntas abiertas no cambia (38; 33 sin el registro TR).
21. **Zonas, obras y necesidades (2026-11-27)**: tres especificaciones en borrador, con todas sus preguntas resueltas por el usuario (9, 11 y 13), propagadas a ocho documentos aprobados (informe `impacto-2026-11-27-zonas-obras-necesidades.md`). Las decisiones del usuario sobre los puntos que dejó la propagación (masa de la ceniza, sin umbral mínimo de montón, etiquetas, avisos y criterios nuevos de pruebas) se aplicaron el mismo día en modo admin. Recuento: el mapa de sistemas pasa de 3 a 2 preguntas (la 4, cerrada); zonas, obras y necesidades 0. Quedan: mapa 2, generación 4, hidrología 4, tiempo 3 (aplazadas), caminos 3 (2 aplazadas), herramientas 1 (aplazada), atributos 6, ciclo de vida 1 y transporte 1 (en sus README), ficha del spike 7 y el registro TR 5; total 37 (32 sin el registro TR). Las tres especificaciones nuevas necesitan `/design-review` en una sesión independiente. `produccion/zonas` y `construccion/obras` aún no tienen `revisiones.md`.
22. **Pasada del 2026-11-27 (tras zonas-obras-necesidades)**: `produccion/zonas`, `construccion/obras` y `colonos/necesidades` ya tienen `revisiones.md` (borrador). Se suma la ficha del spike del método único del agua con 6 preguntas nuevas. Total: 43 (38 sin el registro TR). Los README de `produccion/zonas` y `colonos/necesidades` están reclamados por las sesiones `zonas-rev2` y `necesidades-rev2` y no se han regenerado: su bloque aún no lista el `revisiones.md` (pasar `/indexar-docs` tras integrarlas). Los recuentos de la fila de cada sistema y de los puntos 6 a 21 son históricos.
23. **Aprobación de tres especificaciones (2026-11-27)**: zonas, obras y necesidades pasan a `aprobado` (con sus `pruebas.md`); sus `revisiones.md` siguen en borrador. Necesidades cierra las preguntas 17 (aplazada al carbón vegetal) y 18 (confirmada): ya no queda ninguna `[PREGUNTA]` en las tres. Quedan aprobadas 18 especificaciones, 3 `pruebas.md` más y 2 documentos de visión (23 aprobados en total, 44 borradores). Los README de `zonas` y `necesidades` ya listan su `revisiones.md`. El recuento de preguntas abiertas no cambia (43; 38 sin el registro TR).
24. **Borradores de trabajo, ciclo de vida, edificios, recolección y minería (2026-11-27)**: cinco especificaciones en borrador con sus `pruebas.md`; sus preguntas decididas por el usuario salvo ciclo de vida (13 y 14), edificios (18) y minería (25, nueva). Minería es subsistema nuevo (n.º 50 del mapa): canteras y arcilla dejan de ser de recolección y terraformación. Los README de `colonos/trabajo` y `produccion/recoleccion` están reclamados por las sesiones `rev-trabajo` y `rev-recoleccion`: su bloque sigue en «pendiente» y hay que regenerarlo tras integrarlas. El texto manual de `colonos/ciclo-de-vida/README.md` aún dice que el lugar del árbol es una `[PREGUNTA]` (ya decidida: zona Bosque de difuntos); es texto manual y solo se informa. Los índices de otros sistemas en `10-sistemas/README.md` (mundo, agua, ecología, logística, partida, interfaz) llevan recuentos antiguos y no se han regenerado en esta pasada.
12. **Parámetro retirado**: `margen_borde_rio_m` desaparece de terraformación, caminos, herramientas y generación (T-D3); generación usa ahora `tramo_recto_borde_rio_m`.

Enlaces rotos: ninguno. Profundidad bajo `10-sistemas/`: correcta (2 niveles).
<!-- indice:fin -->
