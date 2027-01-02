# Registro de hallazgos de las revisiones independientes

> **Para qué**: ningún hallazgo de una revisión independiente (sesión de solo lectura o agente especialista) se pierde. Cada uno entra aquí con la historia que lo cierra y sale cuando esa historia está `Hecha`. Lo mantiene la sesión principal al integrar el informe de una revisión (`.claude/rules/sesiones.md`, «Revisión independiente y agentes especialistas»). Antes de repartir trabajo nuevo sobre un módulo se mira la columna «Estado»: un hallazgo serio abierto bloquea construir encima.
> **Última actualización**: 2026-12-26 (r856: cierres de la clase CERRAR de `triaje-cierre-2026-12-26.md`, comprobados contra `42b37fe0` sin ejecutar; «Cerrado en el código» = la historia sigue `Implementada`). Antes: 2026-12-25 (r775: cerrados en el código los hallazgos que ya daban por cerrados sus previas; «comprobado» cita archivo:línea contra `82291af3`, sin ejecutar tests)

## Cómo se usa
- Un informe de revisión entra como bloque nuevo. Cada hallazgo: gravedad (serio / medio / menor), historia que lo cierra y estado.
- Todo hallazgo serio o medio tiene historia (`Lista`, ≤ 5 archivos) o un criterio dentro de una historia ya prevista. Los menores se agrupan en una historia de limpieza o se descartan con el motivo escrito aquí.
- Estados: **Abierto** (sin historia o historia no empezada), **En curso** (historia `Implementada` sin cerrar), **Cerrado** (historia `Hecha`), **Descartado** (con motivo).
- `/repartir` lee este archivo antes de proponer tareas: lo abierto de un módulo va delante de trabajo nuevo de ese módulo.

## Revisión r294 (herramientas, cadena 015b-3 a 026; 2026-12-18)
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| 1 | La réplica de región nunca olvida | serio | 029 | Cerrado |
| 2 | `Take` lanza en `Build`; topes sin origen en `data/` | serio | 030, 031 | Cerrado |
| 3 | Filtro de versión descarta trozos de región tras la instantánea | serio | 028 | Cerrado |
| 4-6 | `Declare` devuelve instancia nueva; `PublicationApplied` reevalúa siempre; asignaciones por fotograma | medio | 032 | Cerrado (r856: herramientas 032 Hecha) |
| 7-9 | `PolylineOf` con eje vacío; comentario obsoleto; `Types[0]` sin guarda | medio | 033 | Cerrado (r856: herramientas 033 Hecha) |

## Revisión r295 (render y valle; 2026-12-18)
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| 1 | Sombreador multiplica el color por la textura base | serio | 028b-2 (CA-H028b-9) | Cerrado en el código (r856: criterio marcado; falta captura) |
| 2 | Mipmaps del mapa de color | serio | 028b-2 (CA-H028b-8) | Cerrado en el código (r856: criterio marcado; falta captura) |
| 3-4 | Almacenamiento, formato, muestras y trama del campo de caminos | serio | 023b (contrato del campo, aprobado 2026-12-19; camino en obras = fantasma) | Cerrado en el código (r856: 023b-1 y 023b-2 Implementadas; faltan capturas y medida) |
| 5 | `RoadFieldTracker.Update` solo al cambiar la publicación | medio | 023c (CA-H023c-5) | Cerrado (2026-12-25, r810) |
| 6 | Foco de la subida estático | medio | 032 (render) | Cerrado (r856: render 032 Hecha) |
| 7 | Teclas de la cámara con un campo de texto | medio | 034 (render) | Cerrado (r856: render 034 Hecha) |
| 8, 10 | Asignaciones de `StepClock.Frame`; `Effective`/`Clip` repetidos | medio | 033 (render) | Cerrado (r856: render 033 Hecha) |
| 9 | Asignaciones de la sonda | menor | 035 (render) | Cerrado (035 Implementada, 2026-12-19: 48 B por fotograma, ni sonda ni cámara reservan; picos de 17-323 KB sin localizar, historia aparte por perfilar) |
| 11 | Texto del reloj no se recompone al cambiar de idioma | menor (latente) | textos-traducibles 028 | Abierto (Lista) |
| 12 | `RoadFieldTile.Generate` sin cota y con LINQ | medio | 023c (CA-H023c-6) | Cerrado (2026-12-25, r810) |
| 13 | Duplicación en `Terrain3DView`/`UploadLayout` | menor | 036 | Cerrado en el código (r856: CA-H036-1 y 2 marcados; faltan medida y captura) |
| 14 | Recorte vertical tras picos de +200 m | menor | 036 | Abierto (Bloqueada) |

## Medidas abiertas de rendimiento (no son revisión, pero bloquean cerrar)
| Criterio | Dato | Historia | Estado |
|---|---|---|---|
| CA-H031-4 (render) | p99 `UploadFrame` 3,7–4,6 ms con 4096 sucios | 037-1 | Implementada (p99 0,69 ms con carga, cumple; falta remedir en reposo y cerrar. Primer fotograma 4,3-5,9 ms, una vez por obra) |
| CA-H028b-6 (render) | p99 ≈ 7 ms con color y mipmaps | 037-2 | Implementada (p99 ≈ 1,09 ms con carga; con la cadencia real de los mips (023c-2) puede no cumplir: decide la medida en reposo; captura CA-H037-2-5 pendiente: el MCP no enlazó; el usuario no ha visto la valle sin blanco a mip alto) |
| Cadencia real de los mips en la sonda | La bomba viva de `ValleyView` refresca los mips a la vez que la de la sonda, que mide el coste llamándola cada 8 fotogramas | 023c-2 | Cerrado (2026-12-26, r860) |
| Pasada `godot-csharp-specialist` del grupo de la subida (render 032-037) | Pregunta de la 037-2: ¿bajar la marca `edited` tras cada refresco pierde una subida de altura pendiente? | r341 (2026-12-19) | Cerrada: no, hoy no se pierde (todo fotograma de trozos acaba en `CommitUploads`; `_pending` vacío al refrescar mipmaps). Detalle y hallazgos en `2026-12-19-render-subida-revision-independiente.md` |
| r341 medio (037-2) | La cola de regiones obsoletas (`Terrain3DView.cs:163-204`) está en Game sin test; CA-H037-2-3 y CA-H037-2-4 sin test | 037-3 | Cerrado: 037-3 Implementada e integrada (cola en Presentation con 10 tests) |
| r341 menor (037-2) | `RefreshColourMipmaps` baja `edited` sin comprobar `_pending` vacío | 037-3 | Cerrado en 037-3 (excepción si quedan escrituras; comprobar en la sonda en reposo que no salta) |

## Revisión del especialista `godot-csharp-specialist` sobre herramientas 028-033 (2026-12-19)
Informe: `2026-12-19-herramientas-028-033-especialista.md`.
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| 1 | Sin guarda entre la profundidad de la réplica y la del publicador | medio | 035 (CA-H035-1) | Cerrado (035 Implementada, 2026-12-19; la réplica cuenta las capas llegadas) |
| 2 | La réplica creada tras la instantánea completa nunca recibe el relieve | medio | 018b-1 (CA-H018b1-5) | Cerrado en el código (r856: CA-H018b1-5 marcado con test, 018b-1b Implementada) |
| 3 | Confirmar captura otros trozos que `Declare` | medio | 035 (CA-H035-2) | Cerrado (r856: ya no se sostenía, `Confirm` llama a `FinishStroke()` antes; test de regresión en 035, Hecha) |
| 4 | `ForgetOutside` reserva memoria en cada `Apply` | menor | 035 (CA-H035-3) | Cerrado (035) |
| 5 | Sin test de «una sola copia por capa» | menor | 035 (CA-H035-4) | Cerrado (035, comprobado por mutación) |
| 6 | El test de fusión no fuerza la fusión | medio | 035 (CA-H035-5) | Cerrado (035, comprobado por mutación) |
| 7 | `Signature` por referencia: un host que republique la red cada paso reevaluaría siempre | menor | 018b-1 (comprobarlo al montar el host) | Cerrado (r856: la red se republica solo si cambia su revisión, `RoadNetworkPublisher.cs:42`) |
| 8 | Eje degenerado `Start == End`: `CaptureRoadReader.PolylineOf` lanza `ArgumentException` (defecto real, hallado por r312) | medio | 036 (herramientas) | Cerrado (036 Implementada, 2026-12-19) |

## Revisión independiente de herramientas 017a-036 (r322, 2026-12-19)
Informe: `2026-12-19-herramientas-revision-independiente.md`. Veredicto: 019, 032, 033, 034, 035 y 036 APROBADAS (lote); 017a con sugerencias (captura); 017b con defectos (hallazgo 14 y capturas); 027b espera que el usuario acepte CA-H027b-2.
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| 14 | Con el diálogo de descartar abierto el teclado sigue actuando (CA-H017b-4 sin cumplir); ya ocurre: «Descartar» se activa en cuanto hay plano (r722) | medio | 018b-2c | Cerrado en el código: `DialogInputGuard.cs:31-51`, montado en `ValleyView.cs:194-210`; lo consultan `CameraNode.cs:90,173,207` y `RoadToolNode.cs:201` (018b-2c Implementada: falta que el usuario lo mire) |
| 15 | El selector de herramientas no cambia sus textos al cambiar de idioma (el panel sí) | menor | textos-traducibles 028 (con el hallazgo 11 de r295) | Abierto (Lista) |
| 16 | Comprobar si una columna es demasiado profunda copia el trozo, dos veces por trozo (≈ 50 KB por fotograma al dibujar; viene de la 031) | menor | limpieza junto a la 018b-1 | Cerrado (r856: la profundidad se comprueba una vez por trozo y sin copiarlo, `RegionMirror.cs:97-125`) |
| 17 | El trazo de terreno usa el espaciado de nodos de los caminos; no hay valor propio en `data/` | menor | herramientas-de-trazado 091 | Cerrado (2026-12-25, r808) |

## Revisión previa de r343 (herramientas 018b-1a; 2026-12-19)
Informe: `previa-r343-herramientas-018b-1a.md`. Los hallazgos de la rama se arreglan en ella; aquí queda lo que sale de la rama.
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| r343-a | `RoadPlanEvaluator.cs:112` da a cada parte la clase más alta de sus razones (`Adjusted` sobre `Buildable`): una parte con razón de aviso y de ajuste sale `Adjusted` y su aviso no se cuenta; choca con la regla 3 de la especificación (con aviso > ajustada). Anterior a la rama | medio | herramientas 037 (Bloqueada: contar archivos antes de pasarla a Lista) | Abierto (historia escrita) |
| r343-b | ¿Cuentan como «N avisos» las notas del modelo («intransitable ahora»)? Aplicada: no | decisión | 018b-1b (confirmar al verlo en pantalla) | Abierto (`[PREGUNTA: aplicada la recomendada]`) |

## Rótulos del plano (r871, 2026-12-26)
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| — | Rótulos a tamaño fijo que se pisan en tramos cortos vistos de lejos; falta la regla para ocultarlos o apartarlos | decisión | textos-traducibles 029 (Borrador) | Aplazado a después del MVP (usuario, 2026-12-26) |

## Revisión independiente retroactiva de terraformación (r353, 2026-12-19)
Informe: `2026-12-19-terraformacion-revision-independiente.md`. 0 serios, 4 medios, 9 menores. Decisión del usuario: los menores se apuntan y se valora arreglarlos.
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| H1 | Muro hecho sin material (modo de validación) devuelve piedra al demolerlo | medio | terraformación 042 | Implementada e integrada (2026-12-19). Pendiente de redacción, con el usuario y `/propagate-design-change`: la regla 9 de la especificación (`especificacion.md:167`), CA-94a y CA-106 dicen que la piedra recuperada va al acopio más cercano; desde la 042 se queda libre en el almacén de donde salió su reserva; la ficha `historia-032-2-ejecutar-la-bajada.md:26` manda usar `StockpileSurplus.Recover`, que ya no existe. Se redacta junto con el cruce H3 |
| H2 | El cierre al cancelar cuenta tierra de acopios mojados que luego no puede reservar | medio | terraformación 043 | Cerrado por 043 (integrada 2026-12-19; hash sin medir: solo cambia con cancelaciones) |
| H3 | Nadie consume lo reservado: el relleno o muro terminado lo deja apartado en el acopio (latente, nadie emite `reserve_earth`) | medio (latente) | criterio en la primera historia de obras que emita `terraforming.reserve_earth` (puerto primero, práctica 6); mientras, no emitirlo en validación | Abierto (sin historia de obras todavía; recordar al crearla). Añadido por la previa de r356: cuando las obras gasten la reserva del muro, demolerlo debe devolver al acopio lo gastado (la 042 solo libera la reserva); si no, esa piedra se perderá |
| — | `LiveOutcrops.Cut` sin conectar: el volumen vivo del afloramiento no baja | medio | terraformación 044 | Cerrado por 044 (integrada 2026-12-19; hash del día 1 sin cambio: SimCli no corta roca). Opcional: agrupar `outcrops` y `substrates` del constructor en un solo parámetro obligatorio la próxima vez que se toque |
| H4, M1, M2, M3 | Redondeo por lote, `while` sin tope, umbral duplicado, carga de muros sin validar | menor | terraformación 045 (H4, M1) y 045b (M2, M3) | H4 y M1: cerrados por 045 (integrada 2026-12-19, 3 repasos, R1-R6 cerrados). M2 y M3: cerrados por 045b (integrada 2026-12-26, r867) |
| H5, H6 | Procesos que recorren todos los tramos cada paso; vaciado sin sitio reintentado entero | menor | disparador de TD-463 / historia 023 (medir antes de tocar) | Abierto (apuntado) |
| M4, M5 | Hueco de receptores sin lo que va en camino; `OfSite` reserva una lista por consulta | menor | descartados por ahora (motivo en el informe) | Descartado |
| M6 | Dos `[PREGUNTA: aplicada la recomendada]` sin confirmar: `EarthReservations.cs:143`, `SessionTerraforming.cs:173` | decisión | lista de decisiones del usuario | Abierto |

## Revisión independiente retroactiva de hidrología desde la 005 (r354, 2026-12-19)
Informe: `2026-12-19-hidrologia-revision-independiente.md`. 1 serio, 1 medio, 6 menores.
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| S1 | Al cargar, el solver (CPU y GPU) sigue con el lecho generado, sin las ediciones del guardado; la partida cargada diverge en cuanto el agua pasa por una celda editada | serio | hidrología 048 (bloquea 047, 033b, 034b) | Cerrado por 048 (integrada 2026-12-19; hash del día 1 sin cambio, dos ejecuciones: b8dd4e089ab7259d / 85298827815ebb70). Queda sin test de GPU de la carga con obras |
| M1 | Dos traslados desde la misma celda con otro destino tumban el paso y dejan descontadas las devoluciones (latente) | medio | hidrología 049 (antes de acequias y riego) | Cerrado por 049 (integrada 2026-12-19; hash del día 1 sin cambio, dos ejecuciones). Queda: nadie lee `RejectedTransfers` (se decide al montar acequias o riego) |
| previo (r376) | Dos peticiones de la misma clave que suman más que el máximo de un entero hacen lanzar un desbordamiento al cerrar `WaterRequests`, antes de vaciar sus listas: el paso falla en cada paso siguiente (y en los depósitos cada reintento vuelve a descontar devoluciones del libro) | menor (previo a la 049) | hidrología 050, criterio CA-H050-4 | Cerrado por 050 (CA-H050-4, integrada 2026-12-19) |
| m1, m2 (parte barata) | Resto por cara sin validar al cargar; reservas por paso en el resumen y las llegadas | menor | hidrología 050 (limpieza) | Cerrado por 050 (integrada 2026-12-19; hash del día 1 sin cambio en dos ejecuciones) |
| m3, m4, m5 | Hueco del acuífero por celda; agua superficial fuera de `WaterState`; resumen congelado de trozos quietos | menor | criterios CA-H032b-R1, CA-H036-R1 y CA-H032a-R1 | Abierto (criterios escritos) |
| m6 | `TryTakeSummary` sin tope y `RequestSheet` de un paso pasado | menor | descartado (motivo en el informe) | Descartado |

## Revisión independiente retroactiva de caminos desde la 003 (r357, 2026-12-19)
Informe: `2026-12-19-caminos-revision-independiente.md`. 0 serios, 2 medios, 11 menores.
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| M1 | Una T o una X sobre un tramo En reemplazo se pierde al terminar la obra nueva (`RoadPlanEvaluator.cs:240-246`) | medio | caminos 030 | Cerrado por 030 (integrada 2026-12-19, tras revisión previa que añadió el caso del nodo B y el código `road_being_replaced`; glosario al día) |
| M2 | Dividir un tramo que sigue el terreno pone el nodo a cota lineal, fuera del perfil (`EditRoadHandlers.cs:262,280-293`; TD-480) | medio | caminos 031 | Cerrado por 031 (integrada 2026-12-19; hash sin cambio: la partida inicial no divide tramos; TD-480 cerrada, TD-481 sigue abierta) |
| m5, m6, m8 | Carga de la red sin validar; `RemoveSection` sin uso; separación al dividir | menor | caminos 032 (limpieza) | Abierto (Lista) |
| m4 | `ChangedThisStep` no siempre ascendente | menor (latente) | criterio CA-H029e-R1 | Abierto (criterio escrito) |
| m7, m9 | Mover nodo de pasarela terminada; `adjusted_height` con cota vieja | menor (latente) | criterios CA-H010d-R1 y R2 | m7 cerrado (029c-3, 2026-12-28); m9 abierto (criterio en 010d-2) |
| m2, m3 | Coste por paso de `RoadWorkProcess` y `RoadFootprints.At` | menor | terraformación 023, CA-COSTE-R1 (medir antes de tocar) | Abierto (criterio escrito). La parte de `At` que describía el tramo para responder sí o no, resuelta en herramientas 146 (`IsRoad`) |
| m1 | Deuda colgada de historias cerradas: reapuntar TD-465, 466, 477, 480, 496; cerrar TD-468 | contabilidad | la principal, registro de deuda | Cerrado (r856: TD-466, 468, 477, 480 y 496 cerradas; TD-465 reescrita, con caminos 035) |
| m10 | Mover un nodo conserva las flechas de los arcos: ¿la herramienta reajusta la curva antes del comando? | decisión | decidido por el usuario (2026-12-19): la herramienta reajusta la curva antes de enviar el comando; se recoge en la historia de la herramienta de mover nodo | Decidido, falta historia (r856: fila propuesta para la épica herramientas-de-trazado, reclamada por r847) |
| m11 | `ConnectivitySectors.ForEachCell` reserva un cierre por llamada | menor | descartado (motivo en el informe) | Descartado |

## Revisión independiente retroactiva de generación del mapa (r358, 2026-12-19)
Informe: `2026-12-19-generacion-revision-independiente.md`. 0 serios, 1 medio, 10 menores. Su riesgo está en los datos que no son los base (mods), no en el determinismo, que resiste.
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| M1 | Las garantías nunca se comprueban con datos fuera de los base (CA-23 sin test): un mod con otros `niveles_terraza`, ramblas o meandros generaría valles sin red | medio | generación 034 (con m6, m7 y m8 como criterios) | Abierto (Lista) |
| m1, m2 | Punto de inicio devuelve el ancla sin avisar; paso de las polilíneas a mano | menor | generación 035 (limpieza) | Abierto (Lista) |
| m4, m5 | Trozo rehecho incompleto y sin uso; la partida no recibe el punto de inicio, formas, plantas ni polilíneas | menor | TD-518 y TD-517 (con disparador) | Apuntado en la deuda |
| m6, m7, m8 | Perpendiculares, hash de referencia y vecinas del cauce solo en `valle-1` | menor | criterios de la 034 | Abierto (Lista) |
| m3, m9, m10 | Constantes de ajuste de la rejilla; memoria a 8 km (D19); faltas sin diagnóstico | menor | descartados (motivo en el informe); m3: nombrarlas en ADR-0009 D14 la próxima vez que se toque | Descartado |
| nota 030 | El tallado de las ramblas (`DryStreams.cs:88`) y la máscara del ruido (`NoiseMask.cs:65`) miden por el segmento recto: la 030 debe cambiar los dos a la vez | nota | generación 030 (Bloqueada) | Apuntado |

## Revisión independiente retroactiva del render hecho (r363, 2026-12-19)
Informe: `2026-12-19-render-hecho-revision-independiente.md`. 0 serios, 2 medios, 8 menores.
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| 1 | La cota del agua de la cámara no la alimenta nadie (`CameraNode.cs:44-46`): «nunca bajo el agua» no actúa en el juego | medio | render 038 (antes o junto a render 026) | Cerrado por 038 (integrada 2026-12-19; captura pendiente del usuario) |
| 2 | `GroundUnder` elige el suelo contra el techo conservador del agua (3×3 trozos), no la superficie bajo el cursor (latente hasta el 1) | medio | render 038 | Cerrado por 038b (integrada 2026-12-19; SurfaceAt nulo hasta tener agua por celda: criterio CA-H026-10; captura pendiente) |
| 3, 4, 8 | Desplazamiento por bordes sin foco; `LineOfSight` a 1 m fijo y más allá del borde; `"no_tool"` duplicado | menor | render 039 y 039b | El 4 cerrado con la 039b (2026-12-26, r862); 3 y 8, según la 039 |
| 6, 10 | `Free()` inmediato del nodo anterior; dos clases `TerrainRenderGridTests` | menor | criterios CA-H036-R1 y R2 | Cerrado en el código (r856: CA-H036-R1 y R2 marcados, 036 Implementada) |
| 5 | Cuatro alturas del sombreador por el camino lento (`terrain_surface.gdshader:548-551`) | menor | medir con la sonda antes de decidir; descartar si no se nota | Abierto (apuntado) |
| 7 | Valores de diseño de la marca de la órbita en el código (`PivotMarker.cs:10-12`) | menor | TD-519 (deuda: llevarlos a `data/` con la historia de colores de la interfaz) | Cerrado (r856: TD-519 cerrada, pagada en herramientas 107) |
| 9 | Segunda instantánea completa tras `Built` no reconstruye | menor (latente) | descartado hasta que exista la carga en sesión | Descartado |

## Revisión independiente retroactiva de montaje y guardado (r396, 2026-12-19)
Informe: `2026-12-19-montaje-guardado-revision-independiente.md`. 0 serios, 2 medios, 6 menores. Los bloqueantes de las revisiones del 2026-12-12 están cerrados en el código.
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| M1 | Cargar con otro `data/` entra sin aviso: `ModSetCheck.AcceptData` solo lo llaman los tests (`SessionLoad.cs:119-137`) | medio | montaje 036 | Cerrado por montaje 036 (integrada 2026-12-19; el texto del rechazo y el decisor del host quedan en TD-525) |
| M2 | La composición de la partida (río apagado, puertos ausentes) no se guarda: `--no-river` vuelve a tener río al cargar | medio | criterio CA-GUA015-R1 en guardado-y-carga 015 | Abierto (criterio escrito) |
| m1, m2, m3, m4 | Carga que lanza en vez de «dañado»; puerto muerto `RoadFootprints`; neutros de terraformación sin declarar; sin manejador por comando | menor | montaje 037 (limpieza; partir si pasa de 5 archivos) | Abierto (Lista) |
| m5 | La raíz crece por encima de los umbrales de tamaño (`GameSession` 312 líneas, constructor de 80) | menor (calidad) | TD-521 (refactor; disparador: montar 019c-1a) | Cerrado (vegetación 029, montaje 041/042) |
| m6 | No hay prueba de guardar, cargar y seguir con todo a la vez | menor (cobertura) | criterio CA-GUA015-R2 en guardado-y-carga 015 | Abierto (criterio escrito) |
No revisado: cómo se escribe un guardado desde una partida real (no existe hasta 015), el interior de agua, caminos y terraformación, y `src/Game`.

## Revisión independiente retroactiva de ciclo de vida, recursos y registro (r397, 2026-12-19)
Informe: `2026-12-19-ciclovida-recursos-revision-independiente.md`. 0 serios, 3 medios, 5 menores. Ciclo de vida y recursos CON DEFECTOS; registro de contenido CON SUGERENCIAS.
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| 1 | La cadencia de publicación está en `data/` y no la lee nadie; `"step"` no casa con `PublicationCadences.Parse` | medio | ciclo-de-vida 030 | Abierto (Lista) |
| 2 | `funerary_species` sin `x-ref` aunque el catálogo de especies ya existe | medio | ciclo-de-vida 031 | Abierto (Lista) |
| 3 | Rangos de atributos continuos en `double` escalados a milésimas (`1.005` rechaza el máximo exacto) | medio | recursos-y-materiales 019 | Abierto (Lista) |
| 5 | La carga del ciclo de vida no comprueba parejas recíprocas ni sexo de madre y padre | menor | ciclo-de-vida 032 | Abierto (Lista) |
| 4 | Riesgo de desbordamiento `checked` en la probabilidad diaria de muerte (familia TD-268) | menor | TD-522 (disparador: un mod con tasas de muchos decimales o Salud efectiva real) | Apuntado en la deuda |
| 6 | La auditoría de conservación copia todos los sitios por paso y no cuenta Σq·a | menor | TD-523 (medir antes de cambiar, decisión aplicada) | Apuntado en la deuda |
| 7, 8 | Ningún test obliga a cerrar los objetos de un esquema; `ResourceSites` y `SchemaLinker` pasan de 300 líneas | menor | TD-524 (test de esquemas en el próximo esquema nuevo; refactor aparte) | Apuntado en la deuda |
No revisado a fondo: el interior del cargador (`ContentLoader`, `SchemaValidator`, `LayerComposer`, `Mods/`, `Saves/`, `Locale/`), con mucha deuda ya triada. Nota: la primera historia que dé existencias reales debe declarar su tipo de entrada con `ResourceOwnership.Declare`; hasta entonces toda entrada de recursos se rechaza.

## Auditoría de vinculación de spikes (r417, 2026-12-19)
Informe: `auditoria-spikes-2026-12-19.md`. Dos prototipos con PROCEED (`geometria-uniones`, `alineacion-trazado`) llegaron al ADR y a la especificación pero no a una historia: el dibujo de caminos salió sin curvas, uniones ni imán. Regla nueva: `.claude/rules/spikes.md` y `tools/comprobar-spikes.ps1` (hoy 45 hallazgos heredados, modo aviso).
| # | Hueco | Gravedad | Historia o destino | Estado |
|---|---|---|---|---|
| H1 | Imán, guías A1-A4, curva, trazo libre y fantasma con uniones: ninguna historia de presentación (la geometría 004, 006, 009-012, 020, 021 está hecha) | serio | historias 038-049 de herramientas-de-trazado (sesión r413) | Cerrado (r856: las historias existen y el trabajo se sigue en sus fichas) |
| H2 | La red no guarda ni publica las piezas de las uniones: render 022 pinta por eje y ancho, sin plataforma ni esquinas redondeadas | serio | 2 historias: herramientas 052a y 052b (publicar las piezas) y render 023d (campo de distancias desde ellas) | Abierto (052a y 052b Lista; 023d Bloqueada) |
| H3 | El aspecto aprobado (borde irregular y textura de tierra, K8) no es criterio de la 023b | medio | criterio nuevo en render 023b | Cerrado (r856: criterio escrito, CA-H023b2-3 en 023b-2) |
| H4 | Alzado, Sendero y Editar caminos sin historias de pantalla | medio | herramientas-de-trazado, tras H1 (4-6 historias) | Abierto (r856: fila propuesta para la épica, reclamada por r847) |
| H5 | Canales, conductos y compuertas (S-7 a S-7e, ADR-0020) sin épica | medio | épica aplazada `obras-hidraulicas` | Cerrado (r856: `production/epics/obras-hidraulicas.md` existe) |
| H6 | Instancias (ADR-0018) y luz (ADR-0019) sin épica | medio | épicas aplazadas `render-de-instancias` y `luz-y-entorno` | Cerrado (r856: las dos épicas existen) |
| H7 | Rutas a escala sin épica (6 `[PREGUNTA]` con disparador «primera historia de rutas») | menor | épica aplazada `rutas-y-transporte-de-colonos` | Cerrado (r856: la épica existe) |
| H8 | Guías en Pasarela y al mover un nodo: «propuesta sin probar» sin destino | menor | pregunta en la épica `pasarelas` o fila D | Abierto |
| H9 | `vida-de-un-colono/INFORME.md` sigue «PENDIENTE DEL USUARIO» aunque el índice lo da por decidido | menor | anotar la decisión en el informe | Cerrado (r856: `prototypes/vida-de-un-colono/INFORME.md:47-49`) |
| H10 | `prototypes/indice.md` lista 5 de 38 carpetas | menor | índice completo + tabla `## Destino` por spike | Abierto (r856: el índice ya está completo, pero 23 spikes siguen con «Destino completo: no») |
| H11 | El aspecto de una unión con tramo curvo no se ha visto nunca | menor | captura en CA-H023c-8 (023d) | Abierto (023d Bloqueada) |

## Otros pendientes que salieron de sesiones (no son revisión)
| Asunto | Historia | Estado |
|---|---|---|
| `TerraformingParameters` sin `required` en las dos claves de la región | 034 (herramientas) | Cerrado (r856: herramientas 034 Hecha) |
| Conversión `PreviewResult → PlanSummary` y 4 capturas del panel | 018b-1 (nota) | Cerrado (r856: `RoadToolFeed.cs:187` usa `PlanSummary.Of`; las capturas son CA-H018b1-4 de la 018b-1b, pendiente del usuario) |
| Lista de subherramientas duplicada entre panel y `ToolSelector` | herramientas 108 | Cerrado en el código (r856: `ToolPanel.cs:193` usa `ToolSelector.SubToolsOf`; 108 Implementada) |
| `Publishers` con 6 parámetros (agrupar en un solo parámetro de montaje) | sin historia (deuda con disparador: la próxima historia que añada un publicador) | Abierto |

## Retro de interfaz (r436, 2026-12-20)
Informe: `retro-interfaz-2026-12-20.md` (comandos, entidades, textos-traducibles y herramientas 013-018a: 0 serios, 1 medio, 1 menor).
| # | Hallazgo | Gravedad | Historia o destino | Estado |
|---|---|---|---|---|
| M1 | Enter no termina el trazo si un botón tiene el foco (`GodotInputAdapter.cs:112-135`) | medio | herramientas 055 (`Lista`); la 018a-1 no pasa a `Hecha` hasta integrarla | Cerrado en el código (r856: 055 Implementada; falta la captura CA-H055-3) |
| m1 | La marca de texto ausente es `[[clave]]` en el código pero `⟦clave⟧` en ADR-0027 D3, la especificación, `pruebas.md`, el manifiesto y la ficha 006 | menor | `/propagate-design-change` de la principal (ADR aprobado; no toca código) | Cerrado (r856: ADR-0027 D3 dice `[[clave]]`, `adr-0027-traduccion.md:128`; la marca antigua solo queda en notas históricas) |

## Retro de núcleo (r435, 2026-12-20)
Informe: `retro-nucleo-2026-12-20.md` (numeros-exactos, rejilla-del-terreno, geometria-compartida y bucle-y-hash: 1 serio, 0 medios, 1 menor). No leído: `CompoundJunction`, `JunctionLimits`, `ChannelWalker`/`ChannelResolve`, `SharedVertexList`; solo partes de `JunctionBuilder`, `JunctionElevation` y `StrokeFitting`.
| # | Hallazgo | Gravedad | Historia o destino | Estado |
|---|---|---|---|---|
| S1 | El bit `NoWalking` no entra en el hash ni en el guardado de la rejilla; tras cargar, las celdas de un montón lleno quedan abiertas (rejilla 010 y 011, terraformación 010a) | serio | rejilla-del-terreno 013 (`Lista`, cierra TD-390) | Cerrado (rejilla 013, r448, previa r450 APROBADA) |
| m1 | `StepGeometry.cs:33-34` copia a mano el lado de la celda (2000 mm) en vez de `GridResolve.CellSizeMm` (TD-142) | menor | agrupado con la próxima historia de geometría que toque `StepGeometry` (TD-142, disparador cumplido) | Cerrado (calidad 024e-025, 2027-01-02) |

## Previa de caminos 038 (r447, 2026-12-20)
Informe: `previa-r434-caminos-038.md` (rama `sesion/r434-caminos-038`, sin integrar: se arregla en la rama antes de integrar).
| # | Hallazgo | Gravedad | Cierre | Estado |
|---|---|---|---|---|
| M1 | `OfNetwork` solo añade los vecinos directos de los extremos pedidos: tres T a 8 m dan una unión compuesta distinta según el conjunto de tramos (rompe CA-12) | medio | arreglo en la rama r434 | Cerrado (r434; repasos r452, r454 y r456 APROBADA) |
| M2 | Los quiebros se reconocen como puntos del trazo; un tramo partido se guarda con sus cuerdas (`BuildRoadHandler.cs:81`) y en un arco cada vértice es quiebro: plano y red construida dan hashes distintos (base de la 052) | medio | arreglo en la rama r434 | Cerrado (r434; repasos r452, r454 y r456 APROBADA) |
| M3 | Los ids provisionales de un tramo existente partido dependen del número de aristas del plano: añadir un trazo al final los cambia (CA-9 con red) | medio | arreglo en la rama r434 | Cerrado (r434; repasos r452, r454 y r456 APROBADA) |
| M4 | La medida de coste de CA-10 usa 2 uniones y 38 quiebros: no mide la fusión de uniones ni el recorrido de aristas; p95 ≈ 2 ms; no necesita `Slow` | medio | arreglo en la rama r434 | Cerrado (r434; repasos r452, r454 y r456 APROBADA) |
| m1 | Pendientes (quiebro pegado a una unión, 1 m entre dos quiebros de 90° solapa piezas) sin destino | menor | decisión del usuario + historia o criterio | Cerrado (r434; repasos r452, r454 y r456 APROBADA) |
| m2 | `AssertPartition` no comprueba que las piezas no se alejen de las bandas; el test del borde repite el algoritmo de producción | menor | arreglo en la rama r434 | Cerrado (r434; repasos r452, r454 y r456 APROBADA) |
| m3 | Falta test de las calles existentes de un vecino que se funde con una unión nueva | menor | arreglo en la rama r434 o descarte con motivo | Cerrado (r434; repasos r452, r454 y r456 APROBADA) |

## Previa de caminos 039 (r458, 2026-12-20)
Informe: `previa-r457-caminos-039.md` (rama `sesion/r457-caminos-039`, sin integrar: se arregla en la rama antes de integrar).
| # | Hallazgo | Gravedad | Cierre | Estado |
|---|---|---|---|---|
| S1 | Un quiebro de ~1,5°-1,7° (tramos de 20 m, radio 3 m) se «redondea» con una curva de flecha 0 marcada como ajustada y el evaluador la rechaza con `min_radius`: la flecha se trunca hacia cero (`ArcFromTangent.cs:190`, `Biarc.cs:124`) y `StraightStroke.cs:103` la acepta sin comprobar. Entrada: `(0;0) → (20 000;0) → (39 993;524)` | serio | arreglo en la rama r457 | Cerrado (`StraightStroke.cs:69`, `:103-115`: el giro suave no se redondea) |
| M1 | El test de propiedad nunca pasa el trazo redondeado por el evaluador y solo genera ángulos de 45° y empujones de mm: no podía ver S1 | medio | arreglo en la rama r457 | Cerrado (`RoadPlanLimitsTests.cs:203`, propiedad `Random(457)`) |
| m1 | Un clic alineado a 2-3 m de una esquina de 90° le quita el sitio al arco y la esquina sale rechazada (cumple la letra de CA-H039-3, no su espíritu) | menor | arreglo o descarte con motivo | Descartado (repaso r461: cada clic es un nodo, decisión del usuario sobre CA-H039-8) |
| m2 | El test de CA-8 no exige que el motivo del rechazo sea `overlap` | menor | arreglo en la rama r457 | Cerrado (`RoadPlanLimitsTests.cs:383`) |
| m3 | `Classify` tiene 5 parámetros (la regla pide 4) sin justificación en la ficha | menor | arreglo o justificación escrita | Cerrado (`StraightStroke.cs:62`, 3 parámetros) |

### Repaso de caminos 039 (r461, 2026-12-20)
S1, M1, m2, m3 cerrados en la rama r457; m1 descartado con motivo. Quedan dos menores, a arreglar en la rama r457 antes de integrar.
| # | Hallazgo | Gravedad | Cierre | Estado |
|---|---|---|---|---|
| m4 | La propiedad `Random(457)` compara el trazo entero, no cada vértice (un rechazo de más queda tapado por uno correcto) y clasifica contra los clics vecinos, no contra los extremos de arcos ya construidos | menor | arreglo en la rama r457 | Cerrado (segundo repaso r461; `RoadPlanLimitsTests.cs:203` y siguientes) |
| m5 | Un quiebro suave se decide solo por el ángulo, sin mirar si los tramos alcanzan para el arco: los desvíos pequeños se suman (2,9° a 50 mm del final de otro arco; en órdenes de mod, tramos de 100 mm a 2,9° forman una curva de radio mínimo) | menor | arreglo (tramos que alcancen) o descarte con motivo + deuda en `StraightStroke.cs` | Cerrado (`StraightStroke.cs:71`, `:129`, `LeavesRoomForItsArc`; lo que deja el umbral en curvas es TD-529, herramientas 084) |
| m6 (repaso 2 de r457) | Un clic suave en el punto exacto donde empieza el arco del quiebro vecino se acepta construible sin sitio (`StraightStroke.cs:185`, `RoadPlanLimits.cs:75`); anterior a la 039, casi imposible con la herramienta | menor | **Descartado con motivo** (decisión de la principal, 2026-12-20): hueco previo al cambio, solo alcanzable al milímetro o por órdenes de mod; anotado como TD-529 con archivos exactos | Cerrado (descarte) |

## Previa de los Destino de S-7 y S-7e (r469, 2026-12-20)
Informe: `previa-r467-destino-s7.md` (rama `sesion/r467-destino-s7`, sin integrar; se arregla en la rama). Todo es texto, 3 archivos.
| # | Hallazgo | Gravedad | Cierre | Estado |
|---|---|---|---|---|
| M1 | G9, G10, OH13, OH14 dan por pendiente lo ya cerrado en la nota de ADR-0020 del 2026-12-04 (S-7f, S-7g); G10 la contradice | medio | arreglo en r467: G9 → A (hidrología), G10 → D, quitar OH14 y el Courant de OH13 | Cerrado (r467 + repaso r472) |
| M2 | G7 propone `/propagate-design-change` ya hecho el 2026-12-03 | medio | arreglo en r467 (quitar la propuesta) | Cerrado (r467 + repaso r472) |
| M3 | E18: propagaciones ya aplicadas; la fila apunta a OH5 y falta ADR-0016 E2 | medio | arreglo en r467 | Cerrado (r467 + repaso r472) |
| M4 | G8 dice «sin TR»: existe TR-ohid-003 (ADR-0020 D6) | medio | arreglo en r467 | Cerrado (r467 + repaso r472) |
| m1-m7 | OH10 debe citar E16; G5 usa G1/G4 mal; G13 debe citar la decisión del usuario; E11 describe un formato sustituido; E4 sobre `conducto_no_admitido`; OH5/OH7 «pendiente del glosario» ya resuelto; orden de OH13/OH14 | menor | arreglo en r467 | Cerrado (r467 + repaso r472) |

## Previa de caminos 040 (r473, 2026-12-20)
Informe: `previa-r464-caminos-040.md` (rama `sesion/r464-caminos-040`, sin integrar: se arregla en la rama).
| # | Hallazgo | Gravedad | Cierre | Estado |
|---|---|---|---|---|
| M1 | La partición de la simulación corre en `_Process` (hilo principal) sin guardia; si lanza, el error se repite cada fotograma y el plano deja de dibujarse (el evaluador la corre dentro de `PreviewQuery`, que captura el fallo) | medio | arreglo en r464 con test | Cerrado (`PieceCutter.cs:32-35`) |
| M2 | `PlanMarkModel` añade una tercera copia de la configuración del ensamblador (TD-527): si el controlador cambia de tipo o anchura, se colorearía una geometría distinta de la evaluada | medio | historia Lista de unificación (≤ 5 archivos, escrita por la principal) + descarte con motivo en la rama | Historia 058 (Lista); descartado en r464 con motivo | Cerrado en la 058 (r491, integrada) |
| m1 | El orden de gravedad sale del enum; la ficha pone Desconocida como la menos grave | menor | decidir en r464 y corregir ficha o código | Cerrado (`PlanMarkClass.cs:7-10`; test `PlanMarkModelTests.cs:380`) |
| m2 | El triangulador lanza con contornos vacíos | menor | arreglo en r464 con test | Cerrado (`PlanPieceMesh.cs:230-233`) |
| m3 | El test de propiedad no cubre aristas partidas (el caso del valle) | menor | arreglo en r464 | Cerrado (repaso r475, `PlanPieceMeshTests.cs`) |
| m4 | `AddVertex` toma la posición local del nodo como si fuera del mundo | menor | arreglo en r464 con test | Cerrado (`PlanDrawing.cs:134`) |
| m5 | Cada clic reconstruye la malla dos veces enteras | menor | historia 059 | Cerrado (059 integrada: `PlanPieceMesh.cs:85`, `PlanMeshCache`) |
| m6 | Las plazas de los cruces no tienen puntos interiores: pueden hundirse o flotar en una ladera | menor | arreglo (puntos interiores) o descarte con motivo y captura en «qué debe mirar» | Cerrado (101b, 2026-12-27: la malla se parte también por dentro) |
| r1 (repaso de r464) | El test del corte que falla (`PlanMarkModelTests.cs:322-336`) no comprueba el «una vez por versión» ni el reintento: la segunda lectura sale de la caché del modelo | menor | arreglo solo de test en r464 | Cerrado (4445950e, APROBADA) |

## Previa de caminos 059 (r479, 2026-12-20)
Informe: `previa-r478-caminos-059.md` (rama `sesion/r478-caminos-059`, sin integrar; se arregla en la rama).
| # | Hallazgo | Gravedad | Cierre | Estado |
|---|---|---|---|---|
| M1 | El test de CA-3 mide un clic favorable (20 m colineales al final); un clic que crea un tramo recto de 600 m vuelve a cortar ~1200 vértices sin caché: unos 2 ms, en o por encima del presupuesto | medio | arreglo en r478: añadir ese peor clic al test y anotar la medida; si pasa de 2 ms, CA-3 queda parcial y lo decide el usuario | Cerrado (repaso r483; `PlanTriangulationSpeedTests.cs:97`, que desde la 062 mide el trabajador) |
| m1 | El test de equivalencia deja fuera las piezas con vértices repetidos | menor | arreglo en r478 | Cerrado (`PlanTriangulationSpeedTests.cs:68`) |
| d1 | Dónde vive el presupuesto de 2 ms | decisión | Decidido por la principal: constante del test citando ADR-0016 D6; texto de CA-H059-3 corregido | Cerrado |

## Diagnóstico de escenarios visuales y 065a (2026-12-21)
Informes: `previa-r515-diagnostico-escenarios.md` (APROBADA, integrada) y `previa-r516-065a.md` (en repaso).
| # | Hallazgo | Gravedad | Cierre | Estado |
|---|---|---|---|---|
| D1 | Un extremo de trazo solo se une a otro camino si cae en su eje al milímetro; el redondeo de la 039 lo saca del eje y salen `overlap`/`node_spacing` (`end_on_node`, `complex_grid`, `complex_branch`) | medio | historia 069 (Lista, condicionada a ampliar ADR-0016 D10 y regla 11; umbral decidido por el usuario el 2026-12-21: superficies que se tocan) | Cerrado en el código (r856: 069 Implementada) |
| D2 | Una diagonal que cruza dos veces un lazo forma un anillo de dos nodos: se rechaza con `min_ring`, pero sus uniones de cuatro ramas no dibujan plataforma (CA-H065a-4) | menor | Descartado con motivo (decisión del usuario, 2026-12-21): el plano sale rojo y no se puede construir, así que la plataforma que falta no se ve en ningún caso válido | Cerrado |
| D3 | Las marcas del fantasma dibujan los clics crudos, no el eje redondeado: se separan del camino en cada arco | menor | Se deja por ahora (decisión del usuario, 2026-12-21): las marcas muestran lo que se clicó; se revisa al cerrar el diseño de curvas (nodos al inicio y fin de cada curva) | Aplazado (revisar con las curvas) |
| F-1 | `tools/comprobar-epicas.ps1` da por aplazada cualquier ficha cuyo número aparece en `pasarelas.md` y no avisa de que falta la fila de `guardado-y-carga` 018 en su tabla (previa r537, 2026-12-21) | menor | arreglo del script (principal; `tools/`) | Abierto |

## Previas de la 063, 072, 073 y del imán (2026-12-21)
Informes: `previa-r556-063.md`, `previa-r543-072.md`, `previa-r553-073.md`, `previa-r545-042.md`, `previa-r549-050.md` (todos APROBADA, 0 abiertos; arreglos hechos en rama).
| # | Hallazgo | Gravedad | Cierre | Estado |
|---|---|---|---|---|
| P63-1 | `PreviewWorker.Shared` sigue como valor por defecto implícito en `RoadToolWorld.NewExecutor` (`RoadPlanController.cs:20`, vía `HostedGame.RoadWorld`) y en `PlanMarkModel(worker = null)` (`PlanMarkModel.cs:83`): alguien podría volver a dejar un hilo sin dueño sin que un Grep del nombre lo vea | menor | herramientas 106 | Cerrado (106, 2026-12-27) |
| P72-1 | La rampa de unión en curva cerrada se mide en los bordes por la distancia del eje (límite conocido de la 073) | menor | TD-530 | Cerrado (r856: TD-530 cerrada) |
| P50-1 | Un clic intermedio enganchado a un nodo pierde su ancla al redondearse; el quiebro en modo curva debe redondearse (I6) | medio | CA-H043-5b (043) y CA-H051-7 (051) | Escrito en las fichas |

## Previa de caminos 057 (r481, 2026-12-20)
Informe: `previa-r459-caminos-057.md` (rama `sesion/r459-caminos-057`, sin integrar).
| # | Hallazgo | Gravedad | Cierre | Estado |
|---|---|---|---|---|
| M1 | `RoadPlanTopology.cs:204`: la edición y el plano dan alturas distintas al mismo punto (C→A→B→F en rasante fija, partir en (105;100): Ground+2500 contra Ground+12500) | medio | arreglo en r459 (+1 archivo, 4 en total) | Cerrado (a5a7aa8a, APROBADA) |
| m1 | `RoadPlanJunctions.cs:102`: `BuiltStops` cambia lo que ve el evaluador sin test dirigido | menor | arreglo en r459 | Cerrado (a6e40f57, APROBADA) |
| m2 | `RoadPlanRamps.cs:54-55`: una pieza que acaba donde su tramo ya pasó se queda sin rampa (latente) | menor | historia 061 | Cerrado (061 Hecha; `RoadPlanRamps.cs:241-248`) |
| m3 | `RoadPlanEvaluator.cs`: el control de separación cuenta paradas en las que la construcción ya no pone nodo (anterior a la rama) | menor | historia 061 | Cerrado (061 Hecha; `RoadPlanEvaluator.cs:167`, `:298`) |
| d2 (previa r478) | CA-H059-3 queda PARCIAL: el peor clic de 600 m cuesta 0,93 ms con la máquina libre, 1,8-2,1 ms en uso normal, 2,5 ms con 12 de 24 hilos ocupados | decisión | **Decidido por el usuario (2026-12-20): hacer ya una historia de hilos** → historia 062 (Bloqueada: `[PREGUNTA]` de arquitectura sobre el ADR de hilos). Los tests `Slow` del clic pueden fallar con la máquina cargada hasta entonces | Cerrado en el código (r856: 062 Implementada) |

## Previa de caminos 062 (r486, 2026-12-20)
Informe: `previa-r485-caminos-062.md` (rama `sesion/r485-caminos-062`, sin integrar).
| # | Hallazgo | Gravedad | Cierre | Estado |
|---|---|---|---|---|
| M1 | Dos tests lentos de la 059 (`PlanTriangulationSpeedTests.cs:85` y `:120`) exigen 2 ms del fotograma a un trabajo que ya corre en el trabajador; con carga dan 2,1-2,3 ms y dejan roja la batería completa | medio | arreglo en r485: que midan el trabajador contra D7 (p95 < 100 ms) e impriman la cifra | Cerrado en r485 (db63e13d) |
| m2 | `PreviewWorker.Run` y `ThreadPreviewExecutor.Start` (`:102`, `:221`) no protegen el trabajo: una excepción mata el hilo y cierra el juego (hoy los clientes capturan todo) | menor | arreglo en r485 con test | Cerrado en r485 (d11f45e0) |
| m3 | Nadie apaga el hilo con la partida; `Join` sin tiempo máximo; carril «calculando» tras `Dispose`; fuga de `CancellationTokenSource` | menor | historia 063 (Bloqueada hasta integrar la 062); ficha 062 deja CA-H062-4 `[x]` solo para herramienta y ejecutor | Cerrado en el código (r856: 063 Implementada) |

## Previa de caminos 018b-1b (r490, 2026-12-20)
Informe: `previa-r489-caminos-018b-1b.md` (rama `sesion/r490-previa-r489`, sin integrar; rama `sesion/r489-caminos-018b-1b`, sin integrar).
| # | Hallazgo | Gravedad | Cierre | Estado |
|---|---|---|---|---|
| M1 | Con el juego en pausa la región de la herramienta nunca llega: nadie vuelve a publicar entre pasos al cambiar el interés (TD-359); todo plano sale «No se pudo comprobar» hasta poner el tiempo en marcha | medio | historia 018 de publicacion-a-la-vista | Cerrado (018 Hecha el 2026-12-25; según su ficha y previa r503) |
| M2 | Falso «No se pudo comprobar el plano» cada vez que el plano entra en trozos aún no declarados (`RoadToolFeed.cs:81-89`, test que lo da por bueno `RoadToolFeedTests.cs:270-275`) | medio | arreglo en r489 con `RoadPlanController.cs` | Cerrado en r489 (a8330609) |
| m3 | Con Terreno activo el panel muestra los recuentos del plano de caminos | menor | arreglo en r489 | Cerrado en r489 (bdad8aa9) |

## Previa de la 093b (r739, 2026-12-24)
Informe: `previa-r738-terreno-093b.md` (APROBADA, integrada).
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| 1 | Anterior a la rama (087): el trabajo que compara la herramienta al confirmar incluye las horas de preparar acopios; si cambia su sitio libre puede frenar la confirmación por existencias, que la regla 4 excluye | medio (sin reproducir) | herramientas-de-trazado 104 (usuario, 2026-12-24: se sacan de la comparación) | Cerrado en el código (r856: 104 Implementada, `TerrainPlanController.cs:392-397`) |
| 2 | Falta un criterio que confirme una zanja en una partida real: si los sustratos del evaluador y los de la validación no son la misma lista, todo se rechazaría con `ResultChanged` | medio (sin reproducir) | comprobado en la previa de la 088c (r740): misma lista, la zanja se confirma | Cerrado |

## Previa de la 088c (r740, 2026-12-24)
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| M1 | Sin herramienta abierta la zanja sin confirmar seguía dibujada | medio | arreglado en la rama | Cerrado |
| 2 | Anterior a la rama: Caminos deja su plano a la vista sin herramienta, y el plano de la otra herramienta no se atenúa ni se marca «pendiente» (regla 7, CA-03d) | medio | herramientas 094 y 095 | Cerrado en el código (r856: 094 y 095 Implementadas; faltan capturas) |

## Previas de la 069 y de la 044 (2026-12-21)

- Previa r774-105/104 (2026-12-25): integradas. Hallazgo 2 (medio, abierto): las horas de preparar acopios frenan la confirmación de un camino; destino: historia herramientas-de-trazado 112 (Bloqueada por la rama r691, caminos 079b). Taludes y empalmes del punto siguiente, resueltos.
- Previa r730-088b (2026-12-23): los dos de la rama, cerrados e integrados. Fuera de la rama, menor y abierto: `RoadToolFeed` / `RoadPlanController` calculan la región antes de recoger la confirmación (un plano devuelto falla un instante) y no está comprobado que los taludes de caminos quepan en la región; destino: la primera historia que toque `RoadToolFeed.cs`, que comprueba las dos cosas. **Cerrado en el código** (r856: `RoadToolFeed.cs:104-112` recoge la confirmación antes de declarar la región y `RoadPlanController.cs:81` suma el talud máximo a su alcance; 105 Implementada).
- Previa r566-069: M1, m1-m4 cerrados en la rama (integrada). Riesgo residual de m4 → TD-531, historia herramientas-de-trazado 074 (Lista).
- Previa r570-044, M1 (medio, abierto): en nodos y T de caminos curvos el anuncio toma la primera cuerda y el evaluador la tangente (`AxisBranch`). Cerrado en la rama de la 044 (línea siguiente).
- Previa r570-044: M1 y M2 cerrados en la rama (integrada). P3 (medio, abierto): el anuncio en una T o punto del propio plano no lee el trazo ajustado; lo cierra la historia 046 (CA-H046-7).
- P3 de la previa r570 (anuncio en T del plano): cerrado por la 046b. Previa r587-046b: M1, m1 y m3 cerrados (integrada); m2 → TD-519.

## Prueba en el juego del usuario y con el MCP (2026-12-25)
Flujos y resultados en `tests/visual/flujos-mcp.md`. Ningún test ni revisión lo había visto: nada se había jugado.

| Id | Gravedad | Hallazgo | Historia | Estado |
|---|---|---|---|---|
| J1 | serio | Lo confirmado no se ve como camino: solo manchas de la obra | render 023c | Cerrado (2026-12-25, r810) |
| J2 | medio | Dos planos en cola que se cruzan: el segundo se rechaza con «el terreno cambió» | herramientas 114, 115, 116, 119 | Parcial (2026-12-25): 119 y 116 integradas; faltan 114 y 115 |
| J3 | medio | Un anillo con curvas da «necesita al menos tres nodos» | herramientas 079b (rama r691) | Cerrado en geometría; falta la 079b (2026-12-25) |
| J4 | serio | Zanjas sin conexión con el río se llenan de agua (usuario, 2026-12-25 y 2026-12-28). Causa hallada: la difusión θ del solver frena el río en los recodos y lo sube a sus orillas; la película (< 5 cm, no se dibuja) acaba en las zanjas | hidrología 059 (rama `sesion/r1065-zanja-con-agua`; Bloqueada: el arreglo cambia ADR-0001 y espera al usuario) | Abierto |
| J5 | menor | El juego arranca en pausa y al confirmar el plano desaparece: solo queda «En cola: 1» | herramientas 018b-2b-3 y 117 | Caminos cerrado (2026-12-25, 018b-2b-3); falta zanja (117) |

| J6 | medio | El agua que entra en una acequia depende del número de subpasos, por la difusión θ (con 10 caras iguales: 155.727 con 206 subpasos, 79.753 con 7.470). Causa probable sin probar: `FaceMoves` no cuenta lo que sale por el canal de la celda (r1147, `previa-r1143-caras-cortas.md`) | obras 049 (antes de la 037; el arreglo toca ADR-0001 y el hash) | Abierto |

## Borrado de caminos (r864, 2026-12-26)

| Id | Gravedad | Hallazgo | Destino | Estado |
|---|---|---|---|---|
| F146 | medio | Al cortar un camino ya construido, sus partes se quedan sin encargo y `RoadFootprints.cs:55-56` deja de verlas: terraformación puede recortar el camino y nacer un montón automático sobre él (comprobado leyendo el código) | herramientas 146 | Cerrado (r878 integrada el 2026-12-26) |
| r417 H4 | medio | Editar, Alzado y Sendero sin pantalla | herramientas 131 a 145 (borrar, MVP); el resto en `production/epics/edicion-de-caminos.md` | Con historia o épica aplazada |
| r357 m10 | menor | Mover un nodo: la decisión de reajustar la curva la sustituye la regla 15 | `edicion-de-caminos` (132) | Aplazado |

## Montaje del muro (r1026, 2026-12-27)

| Id | Gravedad | Hallazgo | Destino | Estado |
|---|---|---|---|---|
| Z1 | medio (sin reproducir) | `TrenchSight.Refresh()` solo se llama al cambiar de idioma: si una obra cambia el terreno con el plano de zanja y el cursor quietos, la banda conservaría el suelo anterior (visto en el código, sin probar en el juego) | Herramientas 088d3b2: probar en el juego y, si se confirma, arreglar en la misma rama | Cerrado (2026-12-28: confirmado leyendo y arreglado en la 088d3b2; se mirará en el juego) |
| Z2 | medio (leído, sin probar) | Caminos: el fantasma con un solo punto y el plano pendiente con otra herramienta abierta no se rehacen al cambiar el suelo (previa r1058-088d3b2) | Herramientas 154 | Abierto |

## Pasarela del MVP (r1076, 2026-12-28)

| Id | Gravedad | Hallazgo | Destino | Estado |
|---|---|---|---|---|
| P1 | medio | Nada impide colocar un acopio bajo una pasarela ya hecha: ningún código de producción responde `StockpileObstacle.Footbridge` (regla 5 de terraformación) | montaje 048 | Cerrado (048, 2026-12-28) |
| P2 | medio | Montaje 031a no comprueba en la partida que mover un nodo sobre un acopio se rechace | Criterio a añadir en montaje 031a | Cerrado (031a, 2026-12-28) |
| P3 | menor | Edificios: la hierba y la pasarela pueden leer dos fuentes distintas (`SessionVegetation.BuildingsOnCells` usa el puerto de acopios) | Montaje 031a decide qué puerto usa | Cerrado (031a: decidido, los lee la historia de edificios) |
| J7 | serio | Desde un extremo de pasarela no se puede trazar un camino («Demasiado lejos del suelo»): no hay rampas de acceso, y los dos extremos quedan a 0,5 m del suelo. Además se pisan los avisos «Prolongar camino» y «No se puede construir» (usuario jugando, 2026-12-30) | caminos 042 | Parcial: la rampa está (042 integrada 2026-12-30, sin probar en el juego); 042b (apoyo en tierra) y 042c (motivo propio) integradas el 2026-12-30; quedan 042d (varios caminos) y 042e (rótulos) |
| K1 | medio | Una partida guardada con una versión antigua y con tramos de camino (`roads.network` v1, `RoadNetwork.Saving.cs:115`) u órdenes de obra (v1–3, `WorkOrders.Saving.cs:59`) hoy se rechaza por versión antes de leerse (`FormatVersionCheck.cs:37`, ADR-0012 D10); cuando los lectores de D10 admitan versiones viejas, fallará además el hash del pie por el campo nuevo de cada fila (r1167, corregido en r1169) | historia de lectores de versiones anteriores (ADR-0012 D10), antes del vertical slice; sin compatibilidad prometida hasta entonces | Apuntado |
| K2 | medio | `dotnet build TheGrass.sln -c Release` falla en `main` (4 errores: `DugTrial.cs`, bajo `#if TOOLS`, usa `DugTrialShapes`, que está bajo `#if DEBUG`) (r1189, 2026-12-30) | arreglo suelto de la principal, al primer hueco de compilación | Cerrado (r1198, 2026-12-30) |
| K3 | menor | `ClosingSurroundings` no tiene test con otro encargo sin terminar al lado (anterior a la rama; r1189, 2026-12-30) | se añade en el mismo arreglo suelto que K2 (solo test) | Cerrado (r1198, 2026-12-30) |
| K4 | menor | El error de una orden `terraforming.confirm` mal formada no dice qué parte del lote, muro o forma está mal (anterior a la rama; r1196, 2026-12-30) | montaje 043 (criterio CA-H043-1) | Con historia |

## Revisiones de obras 017a y 040 (r1249, 2026-12-31)

| Id | Gravedad | Hallazgo | Destino | Estado |
|---|---|---|---|---|
| L1 | menor | El medidor de la 017a falla en silencio si cambia el texto del sombreador (`DugTrial.Gpu.cs:156`) | criterio de obras 017f (toca el dibujo de la acequia) | Apuntado |
| L2 | menor | Dos comentarios que ya no son ciertos (`terrain_surface.gdshader:567` y `:680`) | vegetación 040b-3 (toca ese sombreador) | Apuntado |
| L3 | menor | `DitchSurvey` debería ir en su propio archivo (`BuildDitchHandler.cs:107`) | obras 015g (toca ese archivo) | Apuntado |

## Previa de obras 016c (2027-01-01)

| Id | Gravedad | Hallazgo | Destino | Estado |
|---|---|---|---|---|
| L4 | menor | El texto junto al cursor queda tapado por el panel de la herramienta o cortado en el borde derecho de la pantalla (`TrenchOverlay.ShowLabel`, común a zanja y acequia; visto en el juego a 1280×720) | criterio de obras 016g (jugar las acequias) | Apuntado |

## Repaso de obras 015e (r1310, 2027-01-01)

| Id | Gravedad | Hallazgo | Destino | Estado |
|---|---|---|---|---|
| L5 | menor | Reabrir una acequia cortada y doblarla a menos de 45° sobre sí misma la separa de la nueva sin aviso (`ChannelWalker.cs:111`, anterior a la rama) | pregunta al usuario en obras 016g | Apuntado |

## Especialista Godot sobre las acequias (2027-01-01)

| Id | Gravedad | Hallazgo | Destino | Estado |
|---|---|---|---|---|
| M1, M2 | menor | Se pierde qué cintas se rehacen al cambiar el relieve; la cinta reserva de más (`especialista-godot-acequias-2027-01-01.md`) | criterios de obras 017i | Apuntado |
| M3 | menor | El terreno no libera sus texturas al salir del árbol (`Terrain3DView.cs:114`) | criterios de obras 045 | Apuntado |

## Revisión de módulo de obras-hidraulicas (r1311, 2027-01-01)

| Id | Gravedad | Hallazgo | Destino | Estado |
|---|---|---|---|---|
| OM1 | serio | Cancelar una obra junto a una acequia deja el encargo en «Cerrando» para siempre | obras 056 | Cerrado (integrada 2027-01-01) |
| OM2 | medio | Continuar un plano en cola deja un escalón sin avisar | obras 057 | Cerrado (integrada 2027-01-01) |
| OM3 | medio | Una acequia puede cortar la plataforma de un cruce llano | obras 059 (052a ya hecha: la red guarda las piezas) | Cerrado (integrada 2027-01-01) |
| OM4 | medio | Acopios y acequias no se ven entre sí | obras 058, 058a y 058b (usuario 2027-01-01: se excluyen en los dos sentidos) | Cerrado (integradas 2027-01-01) |
| OM5 | menor | Al confirmar no se compara el fondo visto | obras 057 | Cerrado (integrada 2027-01-01) |
| OM6 | menor | La cinta rehecha no avisa a quien la dibuja (igual que M1 de Godot) | criterios de obras 017i | Apuntado |

## Auditoría integral (r1317, 2027-01-01)

Detalle en `auditoria-integral-{resumen,detalle,plan}.md` (AI-01 a AI-26). Las historias se escriben según lo que decida el usuario. AI-01 (sin copia): `main` subido el 2027-01-01; el usuario deja el repositorio público; queda decidir cada cuánto se sube.

| Id | Gravedad | Hallazgo | Destino | Estado |
|---|---|---|---|---|
| AI-02 | alto | La aprobación no está atada al código | r1321-frenos | Cerrado (2027-01-01: `integrar.ps1` exige `Commit revisado` y para si el código cambia después; no comprueba quién escribe la previa) |
| AI-03 | alto | No se prueba lo fusionado | r1321-frenos | Cerrado (2027-01-01: `integrar.ps1` compila y pasa las rápidas tras fusionar código; probado con un `dotnet` simulado, falta verlo en la primera integración real) |
| AI-05 | alto | Carpetas de sesión sobrantes | r1321-frenos | Cerrado (2027-01-01: `preparar-sesion.ps1` para si la carpeta no es un worktree; borradas 20 carpetas vacías; queda `r248-montaje-034`, con 9 binarios de compilación que no están en git: la borra el usuario) |
| AI-04 | alto | Línea base del soak caducada y sin acequias, zanjas ni muros | obras 060 (usuario 2027-01-01) | Apuntado |
| AI-07 | alto | El juego no guarda ni carga | guardado-y-carga 018, 020 a 036, tras hidrología 046b | Apuntado |
| AI-08 | alto | El agua honda congela la imagen | hidrología 046b | Apuntado |
| AI-06 | medio | Hooks esquivables y órdenes destructivas de shell | r1329-herramientas | Cerrado (2027-01-01, enganchado con el sí del usuario). Sigue sin verse lo que se escribe por shell (`>`, `sed -i`) y lo que hacen los scripts por dentro |
| AI-09 | medio | Tests aflojados sin aviso | r1329-herramientas | Cerrado (2027-01-01: `comprobar-tests-aflojados.ps1`, desde `comprobar-antes-de-revisar.ps1`; solo avisa) |
| AI-14 | medio | El CSV de costes no cuadra | r1329-herramientas | Cerrado (2027-01-01: la causa no era la anotada. El coste era correcto; tokens, turnos y duración solo recogían el último tramo en 157 de 1.271 filas desde el 22 de diciembre. Ahora se suman de la transcripción; las filas antiguas no se han corregido) |
| AI-16 | medio | Sesiones sin tope de tiempo ni fila al fallar | r1329-herramientas | Cerrado (2027-01-01: `-MinutosMaximo`, 360 por defecto, y columnas `motivo` e `id_sesion`; probado con un `claude` simulado, falta verlo en el primer lanzamiento real) |
| AI-22 | menor | `ModApi` sin subir versión solo avisa | r1329-herramientas | Cerrado (2027-01-01: `integrar.ps1` para, sin salto posible) |
| AI-25 | menor | Los prompts no se guardan | r1329-herramientas | Cerrado (2027-01-01: prompt e informe en `.git/grass-informes/`, que nunca se sube) |
| AI-13 | medio | `estado.md` y memoria contradictorios | la principal (fuera de r1329) | Apuntado |
| AI-10, 11, 12 | medio | Arranque y cierre con fallo | montaje 049, antes de sistemas nuevos | Apuntado |
| AI-18 | medio | Hash del guardado sobre la copia | guardado-y-carga 020 | Apuntado |
| AI-17, 19 | medio | Otro PC; rendimiento con colonos | cuando haya otro PC; primera historia de fundadores | Apuntado |
| AI-21, 23, 24 | menor | Deudas antiguas, resumen de ADR, limpieza de GPU | próximo cierre; con permiso al tocar el ADR; antes de mapas mayores | Apuntado |
| AI-15 | medio | Seis ramas paradas | preguntar al usuario una a una | Decidido (2027-01-02, usuario): r748 y r754 ya integradas; r1021-056 se recupera y termina; r323 se rehace desde la ficha 019c-1a y después se descarta; r1032 y r487 se descartan (las borra el usuario); 7 ramas sin trabajo propio, borradas |
| AI-20, 26 | menor | Agentes sin uso; coste de revisar | — | Descartado (usuario 2027-01-01: no estorban; revisar compensa) |

## Prueba en el juego de pasarelas, muros y hierba (2027-01-01)

| Id | Gravedad | Hallazgo | Lo cierra | Estado |
|---|---|---|---|---|
| PJ-1 | medio | Escalón en el extremo alto de una pasarela en ladera | caminos 043 | En curso |
| PJ-2 | medio | Solo se puede apuntar a un muro por su borde de abajo | herramientas 161 | En curso |
| PJ-3 | menor | El panel tapa el final del rótulo; no se dice que un muro ya está en cola | herramientas 161 | En curso |
| PJ-4 | menor | Montículo rojizo del relleno muy llamativo junto a la pasarela | con el aspecto del terreno (usuario: más adelante) | Apuntado |
| PJ-5 | menor | Demolición confirmada en pausa sin señal visible | herramientas 161 (rótulo) y marca visual más adelante | Apuntado |

### Capturas de acequias y muros (2027-01-01)

| Id | Gravedad | Hallazgo | Lo cierra | Estado |
|---|---|---|---|---|
| PJ-6 | medio | Se puede construir una pasarela que atraviesa un muro | caminos 044 | Abierto (historia Lista) |
| PJ-7 | medio | Acequia: la silueta de lo dibujado no se distingue en una curva demasiado cerrada; si es aún más cerrada el clic no dice nada | obras 064 (silueta) y 065 (el clic) | Abierto (historia Lista) |
| PJ-8 | medio | «En cola» no respeta los anchos de cada tramo | obras 066 | Abierto (historia Lista) |
| PJ-9 | menor | El panel cambia de altura y los botones se mueven bajo el cursor | herramientas 163 | Abierto (historia Lista) |
| PJ-10 | menor | Sombra de la acequia con borde dentado y a trozos en 0,2 m con sol bajo | obras 067 | Abierto (historia Lista) |
| PJ-11 | serio | La pasarela en ladera sigue con un escalón de unos 15 cm en el extremo de arriba: la 043 solo lo quitaba con el extremo a ras, y la herramienta lo pone a 0,5 m ([diagnóstico](../diagnostico/escalon-pasarela-2027-01-01.md)) | caminos 043 (`sesion/r1355-escalon-visible`); el segundo camino en el mismo extremo, caminos 042d | Arreglado en la rama; falta revisión independiente, integrar y captura |

## Auditoría de calidad (r1306-r1308, 2027-01-01)

El detalle está en `auditoria-calidad-2027-01-01-{arquitectura,codigo,tdd-flujo}.md`. El usuario decidió las medidas el 2027-01-01 (`medidas-calidad-2027-01-01.md`). «Calidad NNN» es una historia de [la épica calidad-de-codigo](../../epics/calidad-de-codigo.md); P1 a P7 son filas de su tabla Pendiente.

| Id | Gravedad | Hallazgo | Destino | Estado |
|---|---|---|---|---|
| Q-A1 | media | 21 carpetas de `Simulation` en círculo contra `capas.md` | calidad 002 (test), 023 a 035 y 058; 036 y, de ella, 060 a 075 (vista previa) | Con historia. 002 y 036 Hechas: el test impide círculos nuevos y el usuario aprobó la nota al ADR-0016 (2027-01-01). Falta deshacer los de hoy |
| Q-A2 | media | `Game` llega al estado de trabajo por `GameSession.World` | calidad 006 | Lista |
| Q-A3 | menor | `Stopwatch` en Presentation y guardas que faltan | calidad 004 | Cerrado (004 Hecha, 2027-01-02) |
| Q-A4 | menor | Círculos pequeños en Presentation y en Game | calidad 049 y 050 | 049 Lista; 050 bloqueada por la 057 |
| Q-A5 | menor | Valores de aspecto fuera de `data/` | calidad 051 y 052 | Con historia (bloqueadas por 017 y 054) |
| Q-A6 | menor | Lado de trozo y de celda repetidos | calidad 057 y 050 (trozo); geometria-compartida 024 (celda) | Con historia |
| Q-A7 | menor | Avisos de fallo al arrancar escritos en inglés | P2; montaje 049a | Lista. Decidido por el usuario (2027-01-01): frase traducida y detalle técnico en inglés |
| Q-A8 | menor | `SubscriberPhase` sigue en el código | montaje 014 (reapuntar TD-310) | Lista |
| Q-A9 | menor | Carpeta `GameStatus/` con otro `namespace` | calidad 027, 029 y 030 | 027 Lista; 029 y 030, en cadena |
| Q-A10 | menor | `MaxTries = 200` sin su motivo | calidad 031 | Lista |
| Q-A11 | menor | Manifiesto y `capas.md` desfasados | P3 (la principal, con visto bueno del usuario) | Cerrado (2027-01-01, aprobado por el usuario) |
| Q-H1 | media | Herramientas de terreno y acequias copiadas | calidad 007 a 011 | 007 y 008 Hechas; 009 Lista; resto, en cadena |
| Q-H2 | media | Una herramienta nueva obliga a tocar varios `switch`; panel sin árbitro único | calidad 012 y 013 | Con historia (bloqueadas por 011 y herramientas 162) |
| Q-H3 | media | `ValleyView.Start` monta todo el valle | calidad 015 a 018 | 015 y 016 Hechas; 017 Lista; 018 bloqueada por la 017 |
| Q-H4 | media | Archivos con varias clases grandes | calidad 037 a 040; herramientas 090 y, después, calidad 048 | Lista (048, bloqueada por la 090) |
| Q-H5 | media | `WorkOrders` en 7 partes | calidad 019 a 022 | 019 Lista; resto, en cadena |
| Q-H6 | menor | Copias literales | calidad 041 a 048 | 041, 042, 044, 046 y 047 Lista; resto, en cadena |
| Q-H7 | menor | Nombres que engañan | calidad 010, 014 y 038; P7 (archivos sin un tipo con su nombre) | Con historia |
| Q-H8 | menor | `IStorageSites` mezcla consulta y escritura; puertos sin lista | calidad 053; P7 (puertos) | Con historia (bloqueada por 022) |
| Q-H9 | menor | Métodos largos, registros por posición y bancos de prueba en `src/` | calidad 053, 054 y 055 | 054 y 055 Listas; 053 bloqueada por la 022. Decidido por el usuario (2027-01-01): los bancos van a `tests/visual/` |
| Q-H10 | media | El build no vigila tamaños ni estilo (sección 4 del informe de código) | calidad 001 y 005 | 001 Hecha (tamaños); 005 Lista (estilo) |
| Q-T1 | media | Tope de sin cerrar, revisión de módulo, revisión solo de la principal y fallo inicial falso, sin vigilar | `integrar.ps1` y `comprobar-historia.ps1` (medida 1) | Cerrado (2027-01-01) |
| Q-T2 | menor | Sin cobertura, duraciones ni recuento de omitidos; tests de tiempo inestables | calidad 003 y 056 | Lista |
| Q-T3 | menor | Más de 6 archivos sin avisar; orden de los tests mirado por rama | P6: `tools/comprobar-archivos-y-orden.ps1` | Cerrado (2027-01-01, `2deb3757f`): avisa por historia, sin bloquear |
| Q-T4 | menor | Herramientas 083 sigue `Bloqueada` por una rama ya integrada | P5; herramientas 083 | Cerrado (2027-01-01): está `Lista`. Su test omitido sigue sin probar; es el CA-H083-1 de la ficha |
