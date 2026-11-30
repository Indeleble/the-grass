# Documentación de The Grass
> Generado por /indexar-docs el 2026-11-30 (pasada de estados tras aprobar procesos, obras hidráulicas, riego y capas de información, integrar `adm-agua-capas` y las cuatro sesiones de especificaciones pequeñas: panel del colono, pantallas, extensión de trazado y opciones y mods). No editar a mano dentro del bloque.

<!-- indice:inicio -->
## Estado general
| Estado | Documentos |
|---|---|
| borrador | 74 |
| en-revision | 0 |
| aprobado | 60 |
| Preguntas abiertas | 26 (18 sin el registro TR) |

Cuenta los 134 documentos con cabecera YAML (los README no la llevan). Aprobados: 36 especificaciones (32 de subsistema más panel del colono, pantallas de creación y final, extensión de trazado y opciones y mods), 21 documentos de pruebas (necesidades, obras, zonas, trabajo, ciclo de vida, edificios, recolección, minería, ocio, cultivos, colonos/transporte, logística/transporte, inicio y fin, procesos, obras hidráulicas, riego, capas de información, panel del colono, pantallas, extensión de trazado y opciones y mods), 2 documentos de visión (descripción del juego y pilares) y 1 ADR (ADR-0001, método del agua). Hay 17 `.md` sin cabecera: los 14 borradores de entrada de `00-vision/borradores/` y 3 `revisiones.md` (ver "Problemas encontrados").

**Criterio de recuento** (usuario, 2026-11-24): preguntas abiertas únicas de la lista «Preguntas abiertas» de cada documento. No cuentan las leyendas de marcas, las menciones en el texto, las de `revisiones.md` o `pruebas.md`, las cerradas ni las que dicen «aplicada la recomendada». Recuento del 2026-11-30: generación 4, hidrología 4, atributos 4 (la 3, orden de la fase 3, resuelta el 2026-11-29), necesidades 0, tiempo 2, caminos 1, herramientas 0, mapa de sistemas 2, `colonos/transporte` 1 (en su README; su especificación, aprobada, queda en 0) y registro TR 8; total 26. Cultivos, `logistica/transporte` e inicio y fin quedan en 0 al aprobarse. El ADR-0001 (aprobado) y `agua-nucleo.md` llevan 3 líneas con la marca cada uno y no se suman. Las fichas de `30-investigacion/` no se recuentan (listas propias de preguntas nuevas). Recuento bruto con Grep de `[PREGUNTA`: 405 líneas en 66 archivos, la mayoría históricas o repetidas (la propuesta del modelo de trabajo suma 82; caminos/revisiones, 30; el registro TR, 55).

## Visión
- [Visión](00-vision/README.md): índice de la carpeta
- [Descripción del juego](00-vision/descripcion-del-juego.md): del usuario (aprobado, sin preguntas abiertas)
- [Pilares](00-vision/pilares.md): aprobado
- [Lore](00-vision/lore.md): borrador
- Glosario: pendiente
- [Borradores de entrada](00-vision/borradores/README.md) (15 `.md` y el PDF de referencias visuales); su destino está en la [trazabilidad](10-sistemas/trazabilidad-borradores.md)

## Sistemas
[Mapa de sistemas](10-sistemas/mapa-de-sistemas.md) (borrador, 2 preguntas) · [Trazabilidad de los borradores](10-sistemas/trazabilidad-borradores.md) (borrador) · [Revisión cruzada 2026-11-30](10-sistemas/revision-cruzada-2026-11-30.md) (borrador; FAIL con 8 bloqueos, decididos por el usuario y propagados en admin) · [Revisión cruzada 2026-11-30b](10-sistemas/revision-cruzada-2026-11-30b.md) (borrador; CONCERNS: bloqueos resueltos, 6 avisos para los ADR)

| Sistema | Subsistema | Especificación | Pruebas | Técnica | ADRs | Preguntas |
|---|---|---|---|---|---|---|
| [mundo](10-sistemas/mundo/README.md) | generacion-del-mapa | [aprobado](10-sistemas/mundo/generacion-del-mapa/especificacion.md) | [borrador](10-sistemas/mundo/generacion-del-mapa/pruebas.md) | — | — | 4 |
| | terraformacion | [aprobado](10-sistemas/mundo/terraformacion/especificacion.md) | [borrador](10-sistemas/mundo/terraformacion/pruebas.md) | — | — | 0 |
| | suelo | [aprobado](10-sistemas/mundo/suelo/especificacion.md) | [borrador](10-sistemas/mundo/suelo/pruebas.md) | — | — | 0 |
| | clima | [aprobado](10-sistemas/mundo/clima/especificacion.md) | [borrador](10-sistemas/mundo/clima/pruebas.md) | — | — | 0 |
| [agua](10-sistemas/agua/README.md) | hidrologia | [aprobado](10-sistemas/agua/hidrologia/especificacion.md) | [borrador](10-sistemas/agua/hidrologia/pruebas.md) | — | — | 4 (spike R-04) |
| | obras-hidraulicas | [aprobado](10-sistemas/agua/obras-hidraulicas/especificacion.md) | [aprobado](10-sistemas/agua/obras-hidraulicas/pruebas.md) | — | — | 0 |
| | riego | [aprobado](10-sistemas/agua/riego/especificacion.md) | [aprobado](10-sistemas/agua/riego/pruebas.md) | — | — | 0 |
| [ecologia](10-sistemas/ecologia/README.md) | estado-ecologico | pendiente | pendiente | — | — | 0 |
| | vegetacion | [aprobado](10-sistemas/ecologia/vegetacion/especificacion.md) | [borrador](10-sistemas/ecologia/vegetacion/pruebas.md) | — | — | 0 |
| | fauna | pendiente | pendiente | — | — | 0 |
| | reforestacion | pendiente | pendiente | — | — | 0 |
| [colonos](10-sistemas/colonos/README.md) | atributos-y-habilidades | [aprobado](10-sistemas/colonos/atributos-y-habilidades/especificacion.md) | [borrador](10-sistemas/colonos/atributos-y-habilidades/pruebas.md) | — | — | 4 (1 y 2 aplazadas; 4 y 6 de otras especificaciones) |
| | ciclo-de-vida | [aprobado](10-sistemas/colonos/ciclo-de-vida/especificacion.md) | [aprobado](10-sistemas/colonos/ciclo-de-vida/pruebas.md) | — | — | 0 (todas decididas) |
| | necesidades | [aprobado](10-sistemas/colonos/necesidades/especificacion.md) | [aprobado](10-sistemas/colonos/necesidades/pruebas.md) | — | — | 0 (19 y 20 resueltas el 2026-11-29) |
| | trabajo | [aprobado](10-sistemas/colonos/trabajo/especificacion.md) | [aprobado](10-sistemas/colonos/trabajo/pruebas.md) | — | — | 0 (todas decididas el 2026-11-29) |
| | salud | pendiente | pendiente | — | — | 0 |
| | nutricion | pendiente | pendiente | — | — | 0 |
| | animo | pendiente | pendiente | — | — | 0 |
| | ocio | [aprobado](10-sistemas/colonos/ocio/especificacion.md) | [aprobado](10-sistemas/colonos/ocio/pruebas.md) | — | — | 0 (14 y 15 decididas el 2026-11-29) |
| | transporte | [aprobado](10-sistemas/colonos/transporte/especificacion.md) | [aprobado](10-sistemas/colonos/transporte/pruebas.md) | — | — | 1 (en el README) |
| [produccion](10-sistemas/produccion/README.md) | recursos-y-materiales | [aprobado](10-sistemas/produccion/recursos-y-materiales/especificacion.md) | [borrador](10-sistemas/produccion/recursos-y-materiales/pruebas.md) | — | — | 0 |
| | zonas | [aprobado](10-sistemas/produccion/zonas/especificacion.md) | [aprobado](10-sistemas/produccion/zonas/pruebas.md) | — | — | 0 |
| | procesos-y-subproductos | [aprobado](10-sistemas/produccion/procesos-y-subproductos/especificacion.md) | [aprobado](10-sistemas/produccion/procesos-y-subproductos/pruebas.md) | — | — | 0 |
| | recoleccion | [aprobado](10-sistemas/produccion/recoleccion/especificacion.md) | [aprobado](10-sistemas/produccion/recoleccion/pruebas.md) | — | — | 0 |
| | mineria | [aprobado](10-sistemas/produccion/mineria/especificacion.md) | [aprobado](10-sistemas/produccion/mineria/pruebas.md) | — | — | 0 |
| | herramientas | pendiente | pendiente | — | — | 0 |
| | cocina | pendiente | pendiente | — | — | 0 |
| [agricultura](10-sistemas/agricultura/README.md) | cultivos | [aprobado](10-sistemas/agricultura/cultivos/especificacion.md) | [aprobado](10-sistemas/agricultura/cultivos/pruebas.md) | — | — | 0 |
| | ganaderia | pendiente | pendiente | — | — | 0 |
| [logistica](10-sistemas/logistica/README.md) | almacenamiento | [aprobado](10-sistemas/logistica/almacenamiento/especificacion.md) | [borrador](10-sistemas/logistica/almacenamiento/pruebas.md) | — | — | 0 |
| | transporte | [aprobado](10-sistemas/logistica/transporte/especificacion.md) | [aprobado](10-sistemas/logistica/transporte/pruebas.md) | — | — | 0 |
| | caminos | [aprobado](10-sistemas/logistica/caminos/especificacion.md) | [borrador](10-sistemas/logistica/caminos/pruebas.md) | — | — | 1 (aplazada) |
| [construccion](10-sistemas/construccion/README.md) | edificios | [aprobado](10-sistemas/construccion/edificios/especificacion.md) | [aprobado](10-sistemas/construccion/edificios/pruebas.md) | — | — | 0 |
| | obras | [aprobado](10-sistemas/construccion/obras/especificacion.md) | [aprobado](10-sistemas/construccion/obras/pruebas.md) | — | — | 0 |
| [energia](10-sistemas/energia/README.md) | mecanica | pendiente | pendiente | — | — | 0 |
| | vapor-y-carbon | pendiente | pendiente | — | — | 0 |
| | electricidad | pendiente | pendiente | — | — | 0 |
| [progresion](10-sistemas/progresion/README.md) | investigacion | pendiente | pendiente | — | — | 0 |
| | tecnologias | pendiente | pendiente | — | — | 0 |
| | ruinas | pendiente | pendiente | — | — | 0 |
| [partida](10-sistemas/partida/README.md) | tiempo | [aprobado](10-sistemas/partida/tiempo/especificacion.md) | [borrador](10-sistemas/partida/tiempo/pruebas.md) | — | — | 2 (aplazadas) |
| | inicio-y-fin | [aprobado](10-sistemas/partida/inicio-y-fin/especificacion.md) | [aprobado](10-sistemas/partida/inicio-y-fin/pruebas.md) | — | — | 0 |
| | inicio-y-fin: pantallas | [aprobado](10-sistemas/partida/inicio-y-fin/pantallas.md) | [aprobado](10-sistemas/partida/inicio-y-fin/pruebas-pantallas.md) | — | — | 0 |
| | guardado | pendiente | pendiente | — | — | 0 |
| | opciones-y-mods | [aprobado](10-sistemas/partida/opciones-y-mods/especificacion.md) | [aprobado](10-sistemas/partida/opciones-y-mods/pruebas.md) | — | — | 0 |
| [interfaz](10-sistemas/interfaz/README.md) | capas-de-informacion | [aprobado](10-sistemas/interfaz/capas-de-informacion/especificacion.md) | [aprobado](10-sistemas/interfaz/capas-de-informacion/pruebas.md) | — | — | 0 |
| | capas: panel del colono y lista | [aprobado](10-sistemas/interfaz/capas-de-informacion/panel-del-colono.md) | [aprobado](10-sistemas/interfaz/capas-de-informacion/pruebas-panel-del-colono.md) | — | — | 0 |
| | herramientas-de-trazado | [aprobado](10-sistemas/interfaz/herramientas-de-trazado/especificacion.md) | [borrador](10-sistemas/interfaz/herramientas-de-trazado/pruebas.md) | — | — | 0 |
| | trazado: extensión | [aprobado](10-sistemas/interfaz/herramientas-de-trazado/extension.md) | [aprobado](10-sistemas/interfaz/herramientas-de-trazado/pruebas-extension.md) | — | — | 0 |
| | avisos | [aprobado](10-sistemas/interfaz/avisos/especificacion.md) | [borrador](10-sistemas/interfaz/avisos/pruebas.md) | — | — | 0 |
| | camara-y-controles | [aprobado](10-sistemas/interfaz/camara-y-controles/especificacion.md) | [borrador](10-sistemas/interfaz/camara-y-controles/pruebas.md) | — | — | 0 |
| | ayuda | pendiente | pendiente | — | — | 0 |
| | ciclo-de-luz | [aprobado](10-sistemas/interfaz/ciclo-de-luz/especificacion.md) | [borrador](10-sistemas/interfaz/ciclo-de-luz/pruebas.md) | — | — | 0 |

Todas las especificaciones y `pruebas.md` listadas tienen además su `revisiones.md` (borrador), salvo las pendientes. `produccion/zonas` guarda también la [propuesta del modelo de trabajo](10-sistemas/produccion/zonas/propuesta-modelo-de-trabajo.md) (borrador) y `partida/tiempo`, la [propuesta del tiempo observable](10-sistemas/partida/tiempo/propuesta-tiempo-observable.md) (borrador, 2026-11-30).

## Arquitectura
- [Registro de requisitos técnicos (TR)](20-arquitectura/requisitos-tecnicos.md): borrador, 8 preguntas abiertas (decisiones de ADR sin tomar). Falta el resto de la arquitectura (capas, flujo); el único ADR es el del agua (aprobado).

- [Diseño técnico del núcleo del agua](20-arquitectura/agua-nucleo.md): borrador, 3 preguntas abiertas

## Decisiones transversales
- [Decisiones (ADR)](40-decisiones/README.md): índice de la carpeta
- [ADR-0001 — Método del agua](40-decisiones/adr-0001-metodo-del-agua.md): aprobado, 3 líneas con la marca

## Investigación
- [Síntesis de los borradores de visión](30-investigacion/sintesis-borradores-2026-11-20.md): borrador
- [Revisión del árbol de sistemas](30-investigacion/revision-arbol-sistemas-2026-11-21.md): borrador
- [Revisión de alcance del mapa de sistemas](30-investigacion/revision-alcance-2026-11-21.md): borrador
- [Spike — terreno, agua y caminos juntos (R-01, R-04, R-06)](30-investigacion/spike-terreno-agua-caminos.md): borrador, resultado parcial, 7 preguntas nuevas
- [Spike — método único del agua](30-investigacion/spike-agua-metodo-unico.md): borrador, 6 preguntas nuevas
- [Spike — agua a 10x: GPU dispersa y multirresolución](30-investigacion/spike-agua-gpu-multirresolucion.md): borrador, resultado parcial, 1 pregunta
- [Spike 4 — G con el render y paso local](30-investigacion/spike-agua-render-paso-local.md): borrador
- [Spike 5 — tormenta repartida, palancas de G y obstáculos](30-investigacion/spike-agua-optimizacion-tormenta.md): borrador
- [Spike — agua en subrejilla y embalses de nivel horizontal](30-investigacion/spike-agua-subrejilla-embalses.md): borrador
- [Spike — CFL local por caras y acequias](30-investigacion/spike-agua-cfl-local-acequias.md): borrador
- [Spike — subrejilla de 8 m con refinado local a 2 m](30-investigacion/spike-agua-refinado-local.md): borrador
- [Estado del arte del agua](30-investigacion/estado-del-arte-agua.md): borrador
- [Realismo del agua: fenómenos, ejes y renuncias](30-investigacion/agua-realismo-y-renuncias.md): borrador
- [Spike 9 — tormenta de G repartida en fotogramas y optimizaciones exactas](30-investigacion/spike-agua-fotogramas-optimizacion.md): borrador, 2 preguntas nuevas
- [Síntesis de la investigación del agua](30-investigacion/sintesis-agua.md): borrador (2026-11-29), con las 12 decisiones del usuario (P1) y sin preguntas abiertas

## Referencias
- [Referencias](90-referencias/README.md): índice de la carpeta
- [Ficha de versión del motor (Godot)](90-referencias/godot/version.md): borrador

## Problemas encontrados
1. **Borradores sin cabecera YAML** (14): agriculture, colonist-attributes, colonist-mood, cooking, ecology, exploration, logistics, medicine, tech-catalog, tech-tree, tools, water, world-generation y zone-system. Son material de entrada del usuario.
2. **Nombres fuera de la norma** en `00-vision/borradores/`: los borradores están en inglés y el PDF `The_Grass_Referencias_Visuales.pdf` usa mayúsculas y guiones bajos.
3. **README con cabecera**: ninguno la lleva; se mantiene la propuesta de no llevarla (la regla de `docs.md` sigue marcada `[PREGUNTA: confirmar]`).
4. **Preguntas en README**: `colonos/transporte` (frontera con `logistica/transporte`) lleva una `[PREGUNTA]` en el texto manual; se cuenta en su sistema. `colonos/ciclo-de-vida/README.md` aún dice que el lugar del árbol es una `[PREGUNTA]` (ya decidida: zona Bosque de difuntos); es texto manual y solo se informa.
5. **Necesidades, preguntas 19 y 20**: resueltas el 2026-11-29 (J1 y la recomendada) y aplicadas en `colonos/necesidades` en modo admin; sin problema pendiente.
6. **Edificios, minería y recolección**: ya no tienen preguntas abiertas con lista propia (las que quedaban llevan «aplicada la recomendada» en línea). El índice anterior contaba 1, 25 y 0.
7. **Texto manual desfasado en herramientas de trazado**: su README habla de «una herramienta común»; la especificación define dos (caminos y terreno). Su fila de clima en Dependencias dice «viento local» y la regla 16 de clima dice «viento a ras de suelo». Solo se informa.
8. **Mapa de sistemas**: 2 preguntas abiertas en su texto. Sus filas de las seis aprobadas se actualizaron el 2026-11-29 y `produccion/mineria` tiene fila propia (16b).
9. **Revisiones independientes pendientes**: las especificaciones aprobadas o en borrador con `revisiones.md` en borrador necesitan un `/design-review` en sesión nueva donde no se haya hecho (en particular generación 4.ª ronda y tiempo 8.ª; trabajo, ciclo de vida, ocio, edificios, recolección y minería se aprobaron el 2026-11-29 tras su segunda revisión).
10. **Calibración pendiente** de materia orgánica en suelo y vegetación (erial a fértil en unos 10 años): se calibra con el soak.
11. **Recuento bruto de `[PREGUNTA`** (405 líneas) muy superior al criterio único (26): la mayoría están en `propuesta-modelo-de-trabajo.md`, `revisiones.md` y fichas de investigación; son históricas.
12. **Parámetro retirado**: `margen_borde_rio_m` desaparece de terraformación, caminos, herramientas y generación (T-D3); generación usa `tramo_recto_borde_rio_m`.
13. **Fechas de `inicio-y-fin`**: las tres cabeceras dicen 2026-11-29, aunque el índice de la carpeta decía 2026-11-30; el índice sigue ahora las cabeceras. Si la aprobación fue el 2026-11-30, hay que actualizar las cabeceras (no es tarea de esta skill).
14. **Tiempo observable**: `partida/tiempo/especificacion.md` y `pruebas.md` conservan la fecha 2026-11-26 aunque `revisiones.md` registra cambios posteriores; la propuesta nueva (`propuesta-tiempo-observable.md`, 2026-11-30) sigue en borrador con 9 líneas con la marca. Solo se informa.
15. **ADR-0001 aprobado con 3 líneas con la marca**: revisar si son preguntas abiertas o históricas; no se suman al recuento.
16. **Revisiones independientes pendientes de las cuatro aprobadas hoy** (cultivos, colonos/transporte, logística/transporte, inicio y fin): sus `revisiones.md` siguen en borrador.
17. **`revisiones.md` sin cabecera YAML** (3): `agua/obras-hidraulicas`, `agua/riego` e `interfaz/capas-de-informacion`. Sus README los listan como borrador.
18. **Texto manual desfasado en `interfaz/README.md`**: el pendiente de la capa «cultivos» y la carpeta de capas «sin documentos» son anteriores a la aprobación de capas (2026-11-30). Las pantallas de creación y de final siguen sin carpeta. Solo se informa.
19. **Mapa de sistemas**: faltan o están desfasadas las filas de procesos, obras hidráulicas, riego y capas, y minería aparece dos veces. Se corrige a mano en esta misma pasada (fuera de la skill).
20. **Panel del colono, pantallas, extensión de trazado y opciones y mods**: aprobados el 2026-11-30 tras revisión lean (todas las recomendadas aceptadas). Quedan unas 30 propuestas a especificaciones aprobadas para una sesión admin, y tres menores: resolución mínima de soporte (pantallas), ADR S-7 y tamaño de celda del terreno (extensión).

Cabeceras: los 134 documentos tienen `titulo`, `sistema`, `estado`, `fecha` y `relacionados`; todos los `estado` son válidos (un ADR, aprobado; ninguno `sustituido`). Enlaces: los de las tablas de índice apuntan a archivos existentes; los de `relacionados:` y los del texto manual no se han vuelto a verificar uno a uno en esta pasada. Profundidad bajo `10-sistemas/`: correcta (2 niveles). Cada carpeta de `docs/` tiene README con marcas `indice`.
<!-- indice:fin -->
