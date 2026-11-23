# Documentación de The Grass
> Generado por /indexar-docs el 2026-11-23. No editar a mano dentro del bloque.

<!-- indice:inicio -->
## Estado general
| Estado | Documentos |
|---|---|
| borrador | 24 |
| en-revision | 0 |
| aprobado | 2 |
| Preguntas abiertas | 13 |

Cuenta los documentos con cabecera YAML. Los 14 borradores de entrada de `00-vision/borradores/` no la tienen (ver "Problemas encontrados").

## Visión
- [Descripción del juego](00-vision/descripcion-del-juego.md): del usuario (borrador, 3 preguntas)
- [Pilares](00-vision/pilares.md): aprobado
- [Lore](00-vision/lore.md): borrador
- Glosario: pendiente
- Borradores de entrada: `00-vision/borradores/` (15 `.md` y el PDF de referencias visuales); su destino está en la [trazabilidad](10-sistemas/trazabilidad-borradores.md)

## Sistemas
[Mapa de sistemas](10-sistemas/mapa-de-sistemas.md) (borrador, 4 preguntas) · [Trazabilidad de los borradores](10-sistemas/trazabilidad-borradores.md) (borrador)

| Sistema | Subsistema | Especificación | Pruebas | Técnica | ADRs | Preguntas |
|---|---|---|---|---|---|---|
| [mundo](10-sistemas/mundo/README.md) | generacion-del-mapa | [borrador](10-sistemas/mundo/generacion-del-mapa/especificacion.md) | [borrador](10-sistemas/mundo/generacion-del-mapa/pruebas.md) | — | — | 0 |
| | terraformacion | [borrador](10-sistemas/mundo/terraformacion/especificacion.md) | [borrador](10-sistemas/mundo/terraformacion/pruebas.md) | — | — | 0 |
| | suelo | pendiente | pendiente | — | — | 0 |
| | clima | pendiente | pendiente | — | — | 0 |
| [agua](10-sistemas/agua/README.md) | hidrologia | [borrador](10-sistemas/agua/hidrologia/especificacion.md) | [borrador](10-sistemas/agua/hidrologia/pruebas.md) | — | — | 0 |
| | obras-hidraulicas | pendiente | pendiente | — | — | 0 |
| | riego | pendiente | pendiente | — | — | 0 |
| [ecologia](10-sistemas/ecologia/README.md) | estado-ecologico | pendiente | pendiente | — | — | 0 |
| | vegetacion | pendiente | pendiente | — | — | 0 |
| | fauna | pendiente | pendiente | — | — | 0 |
| | reforestacion | pendiente | pendiente | — | — | 0 |
| [colonos](10-sistemas/colonos/README.md) | atributos-y-habilidades | pendiente | pendiente | — | — | 0 |
| | ciclo-de-vida | pendiente | pendiente | — | — | 1 |
| | necesidades | pendiente | pendiente | — | — | 0 |
| | trabajo | pendiente | pendiente | — | — | 0 |
| | salud | pendiente | pendiente | — | — | 0 |
| | nutricion | pendiente | pendiente | — | — | 0 |
| | animo | pendiente | pendiente | — | — | 0 |
| | ocio | pendiente | pendiente | — | — | 0 |
| [produccion](10-sistemas/produccion/README.md) | recursos-y-materiales | pendiente | pendiente | — | — | 0 |
| | zonas | pendiente | pendiente | — | — | 0 |
| | procesos-y-subproductos | pendiente | pendiente | — | — | 0 |
| | recoleccion | pendiente | pendiente | — | — | 0 |
| | herramientas | pendiente | pendiente | — | — | 0 |
| | cocina | pendiente | pendiente | — | — | 0 |
| [agricultura](10-sistemas/agricultura/README.md) | cultivos | pendiente | pendiente | — | — | 0 |
| | ganaderia | pendiente | pendiente | — | — | 0 |
| [logistica](10-sistemas/logistica/README.md) | almacenamiento | pendiente | pendiente | — | — | 0 |
| | transporte | pendiente | pendiente | — | — | 0 |
| | caminos | [borrador](10-sistemas/logistica/caminos/especificacion.md) | [borrador](10-sistemas/logistica/caminos/pruebas.md) | — | — | 2 (aplazadas) |
| [construccion](10-sistemas/construccion/README.md) | edificios | pendiente | pendiente | — | — | 0 |
| | obras | pendiente | pendiente | — | — | 0 |
| [energia](10-sistemas/energia/README.md) | mecanica | pendiente | pendiente | — | — | 0 |
| | vapor-y-carbon | pendiente | pendiente | — | — | 0 |
| | electricidad | pendiente | pendiente | — | — | 0 |
| [progresion](10-sistemas/progresion/README.md) | investigacion | pendiente | pendiente | — | — | 0 |
| | tecnologias | pendiente | pendiente | — | — | 0 |
| | ruinas | pendiente | pendiente | — | — | 0 |
| [partida](10-sistemas/partida/README.md) | tiempo | pendiente | pendiente | — | — | 1 |
| | inicio-y-fin | pendiente | pendiente | — | — | 0 |
| | guardado | pendiente | pendiente | — | — | 0 |
| | opciones-y-mods | pendiente | pendiente | — | — | 0 |
| [interfaz](10-sistemas/interfaz/README.md) | capas-de-informacion | pendiente | pendiente | — | — | 0 |
| | herramientas-de-trazado | [borrador](10-sistemas/interfaz/herramientas-de-trazado/especificacion.md) | [borrador](10-sistemas/interfaz/herramientas-de-trazado/pruebas.md) | — | — | 1 (aplazada) |
| | avisos | pendiente | pendiente | — | — | 0 |
| | camara-y-controles | [aprobado](10-sistemas/interfaz/camara-y-controles/especificacion.md) | [borrador](10-sistemas/interfaz/camara-y-controles/pruebas.md) | — | — | 0 |
| | ayuda | pendiente | pendiente | — | — | 0 |

## Arquitectura
- `20-arquitectura/`: aún no existe.

## Investigación
- [Síntesis de los borradores de visión](30-investigacion/sintesis-borradores-2026-11-20.md): borrador (1 pregunta)
- [Revisión del árbol de sistemas](30-investigacion/revision-arbol-sistemas-2026-11-21.md): borrador
- [Revisión de alcance del mapa de sistemas](30-investigacion/revision-alcance-2026-11-21.md): borrador

## Referencias
- [Ficha de versión del motor (Godot)](90-referencias/godot/version.md): borrador

## Problemas encontrados
1. **Borradores sin cabecera YAML** (14): agriculture, colonist-attributes, colonist-mood, cooking, ecology, exploration, logistics, medicine, tech-catalog, tech-tree, tools, water, world-generation y zone-system. Son material de entrada del usuario.
2. **Nombres fuera de la norma** en `00-vision/borradores/`: los borradores están en inglés y el PDF `The_Grass_Referencias_Visuales.pdf` usa mayúsculas y guiones bajos.
3. **Carpetas sin README**: `00-vision/`, `00-vision/borradores/` (M-8 de la revisión), `90-referencias/` y `90-referencias/godot/`.
4. **Descripción del juego**: su `titulo` y su primer párrafo aún dicen "propuesta" y remiten a sí misma; quedaron de la copia desde `descripcion-propuesta.md`. Es del usuario: solo se informa.
5. **Preguntas en README**: `colonos/ciclo-de-vida` y `partida/tiempo` llevan una `[PREGUNTA]` en el texto manual; se cuentan en su sistema.
6. **Recuento de `pilares.md`**: Grep encuentra 2 `[PREGUNTA]`, pero son la leyenda de marcas y la referencia a una pregunta ya trasladada a ciclo-de-vida. No se cuentan como abiertas. Tampoco se cuentan las menciones en `revisiones.md` y `pruebas.md`, ni la repetición de cada pregunta en "Preguntas abiertas".
7. **Mapa de sistemas**: corregida el 2026-11-23 la columna "Estado" de cámara y controles, que pasa a aprobado (con aprobación del usuario, 2026-11-23). Su línea 20 ("especificaciones escritas… borrador, 2026-11-21") es texto de estado anterior: solo se informa.
8. **README de herramientas de trazado**: su texto manual habla de "una herramienta común"; la especificación define dos (caminos y terreno). Es texto manual: solo se informa.
9. **Revisiones** (2026-11-23): los `revisiones.md` se cuentan en el recuento general.
   - Cámara y controles: verificación acotada APPROVED y especificación aprobada por el usuario.
   - Herramientas de trazado: verificación acotada APPROVED (B1–B7), con cambios de alineación sin revisión; no está lista para aprobar: le faltan los cambios que piden la segunda revisión de terraformación y la tercera de caminos (punto 11).
   - Terraformación (segunda revisión) y caminos (tercera) dieron NEEDS REVISION y se revisaron en la misma sesión: necesitan un `/design-review` independiente en una sesión nueva. Terraformación tiene además cambios sin revisión derivados de caminos. En caminos, la [PREGUNTA] de uniones está aplazada de forma explícita y ya no impide aprobar.
10. **Fechas de cabecera**: corregidas el 2026-11-23 las de la especificación, `pruebas.md` y `revisiones.md` de herramientas y el `revisiones.md` de cámara (con aprobación del usuario). Las huellas anotadas en sus registros son anteriores a ese cambio de fecha.
11. **Pendientes de otros documentos** (anotados en los registros de terraformación y caminos):
   - `interfaz/herramientas-de-trazado`: construir una pasarela suelta; material de los muros automáticos; aviso de dique en lugar de "relleno dentro de un cauce: no construible"; Cerrando en su tabla "Plano confirmado" y escalón abierto; diálogo de cancelar con el cierre previsto y las pérdidas en cadena; "Reunir con…"; causas nuevas en la regla 3 (corte en el cauce del río, conexión con el agua al final, colocar acopio rechazado, muro terminado en la huella); aviso "bajo agua" fuera de la revalidación; acción de consulta de un sitio.
   - `agua/hidrologia`: nivel de crecida por cauce; su F2 cita "caminos, regla 9" (es la 10); "supera" frente a "≥" en su regla 5; recibir el estrato superficial.
   - `mundo/generacion-del-mapa`: ancho máximo de las ramblas; capa de roca sin suelo; `espesor_capa_m` compartido; su cita a "terraformación, regla 5" es ahora la 6.

Enlaces rotos: ninguno. Profundidad bajo `10-sistemas/`: correcta (2 niveles).
<!-- indice:fin -->
