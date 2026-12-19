# Registro de hallazgos de las revisiones independientes

> **Para qué**: ningún hallazgo de una revisión independiente (sesión de solo lectura o agente especialista) se pierde. Cada uno entra aquí con la historia que lo cierra y sale cuando esa historia está `Hecha`. Lo mantiene la sesión principal al integrar el informe de una revisión (`.claude/rules/sesiones.md`, «Revisión independiente y agentes especialistas»). Antes de repartir trabajo nuevo sobre un módulo se mira la columna «Estado»: un hallazgo serio abierto bloquea construir encima.
> **Última actualización**: 2026-12-19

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
| 4-6 | `Declare` devuelve instancia nueva; `PublicationApplied` reevalúa siempre; asignaciones por fotograma | medio | 032 | En curso (Implementada) |
| 7-9 | `PolylineOf` con eje vacío; comentario obsoleto; `Types[0]` sin guarda | medio | 033 | En curso (Implementada) |

## Revisión r295 (render y valle; 2026-12-18)
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| 1 | Sombreador multiplica el color por la textura base | serio | 028b-2 (CA-H028b-9) | En curso (Implementada) |
| 2 | Mipmaps del mapa de color | serio | 028b-2 (CA-H028b-8) | En curso (Implementada) |
| 3-4 | Almacenamiento, formato, muestras y trama del campo de caminos | serio | 023b (contrato del campo, aprobado 2026-12-19; camino en obras = fantasma) | Abierto (023b Bloqueada) |
| 5 | `RoadFieldTracker.Update` solo al cambiar la publicación | medio | 023c (CA-H023c-5) | Abierto |
| 6 | Foco de la subida estático | medio | 032 (render) | En curso (Implementada) |
| 7 | Teclas de la cámara con un campo de texto | medio | 034 (render) | En curso (Implementada) |
| 8, 10 | Asignaciones de `StepClock.Frame`; `Effective`/`Clip` repetidos | medio | 033 (render) | En curso (Implementada) |
| 9 | Asignaciones de la sonda | menor | 035 (render) | Cerrado (035 Implementada, 2026-12-19: 48 B por fotograma, ni sonda ni cámara reservan; picos de 17-323 KB sin localizar, historia aparte por perfilar) |
| 11 | Texto del reloj no se recompone al cambiar de idioma | menor (latente) | sugerencia de 027b | Abierto (sin historia: disparador = el selector de idioma) |
| 12 | `RoadFieldTile.Generate` sin cota y con LINQ | medio | 023c (CA-H023c-6) | Abierto |
| 13 | Duplicación en `Terrain3DView`/`UploadLayout` | menor | 036 | Abierto (Bloqueada) |
| 14 | Recorte vertical tras picos de +200 m | menor | 036 | Abierto (Bloqueada) |

## Medidas abiertas de rendimiento (no son revisión, pero bloquean cerrar)
| Criterio | Dato | Historia | Estado |
|---|---|---|---|
| CA-H031-4 (render) | p99 `UploadFrame` 3,7–4,6 ms con 4096 sucios | 037-1 | Implementada (p99 0,69 ms con carga, cumple; falta remedir en reposo y cerrar. Primer fotograma 4,3-5,9 ms, una vez por obra) |
| CA-H028b-6 (render) | p99 ≈ 7 ms con color y mipmaps | 037-2 | Implementada (p99 ≈ 1,09 ms con carga, cumple; remedir en reposo; captura CA-H037-2-5 pendiente: el MCP no enlazó; el usuario no ha visto la valle sin blanco a mip alto) |
| Cadencia real de los mips en la sonda | La bomba viva de `ValleyView` refresca los mips a la vez que la de la sonda, que mide el coste llamándola cada 8 fotogramas | pendiente: historia pequeña en `ValleyView.cs` | Abierto (menor; la principal la escribe tras la 018a-1) |
| Pasada `godot-csharp-specialist` del grupo de la subida (render 032-037) | Pregunta de la 037-2: ¿bajar la marca `edited` tras cada refresco pierde una subida de altura pendiente? | r341 (2026-12-19) | Cerrada: no, hoy no se pierde (todo fotograma de trozos acaba en `CommitUploads`; `_pending` vacío al refrescar mipmaps). Detalle y hallazgos en `2026-12-19-render-subida-revision-independiente.md` |
| r341 medio (037-2) | La cola de regiones obsoletas (`Terrain3DView.cs:163-204`) está en Game sin test; CA-H037-2-3 y CA-H037-2-4 sin test | 037-3 | Cerrado: 037-3 Implementada e integrada (cola en Presentation con 10 tests) |
| r341 menor (037-2) | `RefreshColourMipmaps` baja `edited` sin comprobar `_pending` vacío | 037-3 | Cerrado en 037-3 (excepción si quedan escrituras; comprobar en la sonda en reposo que no salta) |

## Revisión del especialista `godot-csharp-specialist` sobre herramientas 028-033 (2026-12-19)
Informe: `2026-12-19-herramientas-028-033-especialista.md`.
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| 1 | Sin guarda entre la profundidad de la réplica y la del publicador | medio | 035 (CA-H035-1) | Cerrado (035 Implementada, 2026-12-19; la réplica cuenta las capas llegadas) |
| 2 | La réplica creada tras la instantánea completa nunca recibe el relieve | medio | 018b-1 (CA-H018b1-5) | Abierto |
| 3 | Confirmar captura otros trozos que `Declare` | medio | 035 (CA-H035-2) | Ya no se sostenía (`Confirm` llama a `FinishStroke()` antes); test de regresión en 035 |
| 4 | `ForgetOutside` reserva memoria en cada `Apply` | menor | 035 (CA-H035-3) | Cerrado (035) |
| 5 | Sin test de «una sola copia por capa» | menor | 035 (CA-H035-4) | Cerrado (035, comprobado por mutación) |
| 6 | El test de fusión no fuerza la fusión | medio | 035 (CA-H035-5) | Cerrado (035, comprobado por mutación) |
| 7 | `Signature` por referencia: un host que republique la red cada paso reevaluaría siempre | menor | 018b-1 (comprobarlo al montar el host) | Abierto |
| 8 | Eje degenerado `Start == End`: `CaptureRoadReader.PolylineOf` lanza `ArgumentException` (defecto real, hallado por r312) | medio | 036 (herramientas) | Cerrado (036 Implementada, 2026-12-19) |

## Revisión independiente de herramientas 017a-036 (r322, 2026-12-19)
Informe: `2026-12-19-herramientas-revision-independiente.md`. Veredicto: 019, 032, 033, 034, 035 y 036 APROBADAS (lote); 017a con sugerencias (captura); 017b con defectos (hallazgo 14 y capturas); 027b espera que el usuario acepte CA-H027b-2.
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| 14 | Con el diálogo de descartar abierto el teclado sigue actuando (CA-H017b-4 sin cumplir); hoy no ocurre porque «Descartar» está desactivado | medio | 018b-2 (CA-H018b-7) | Abierto |
| 15 | El selector de herramientas no cambia sus textos al cambiar de idioma (el panel sí) | menor | con el hallazgo 11 de r295 (disparador: el selector de idioma) | Abierto |
| 16 | Comprobar si una columna es demasiado profunda copia el trozo, dos veces por trozo (≈ 50 KB por fotograma al dibujar; viene de la 031) | menor | limpieza junto a la 018b-1 | Abierto |
| 17 | El trazo de terreno usa el espaciado de nodos de los caminos; no hay valor propio en `data/` | menor | deuda: primera historia que haga funcionar el terreno | Abierto |

## Revisión previa de r343 (herramientas 018b-1a; 2026-12-19)
Informe: `previa-r343-herramientas-018b-1a.md`. Los hallazgos de la rama se arreglan en ella; aquí queda lo que sale de la rama.
| # | Hallazgo | Gravedad | Historia | Estado |
|---|---|---|---|---|
| r343-a | `RoadPlanEvaluator.cs:112` da a cada parte la clase más alta de sus razones (`Adjusted` sobre `Buildable`): una parte con razón de aviso y de ajuste sale `Adjusted` y su aviso no se cuenta; choca con la regla 3 de la especificación (con aviso > ajustada). Anterior a la rama | medio | pendiente: historia pequeña en el evaluador (caminos / herramientas), a escribir antes de repartir trabajo nuevo de ese módulo | Abierto (historia sin escribir: la principal la escribe al integrar r343) |
| r343-b | ¿Cuentan como «N avisos» las notas del modelo («intransitable ahora»)? Aplicada: no | decisión | 018b-1b (confirmar al verlo en pantalla) | Abierto (`[PREGUNTA: aplicada la recomendada]`) |

## Otros pendientes que salieron de sesiones (no son revisión)
| Asunto | Historia | Estado |
|---|---|---|
| `TerraformingParameters` sin `required` en las dos claves de la región | 034 (herramientas) | En curso (r311) |
| Conversión `PreviewResult → PlanSummary` y 4 capturas del panel | 018b-1 (nota) | Abierto |
| Lista de subherramientas duplicada entre panel y `ToolSelector` | sin historia (limpieza, sugerencia de la 017b) | Abierto |
| `Publishers` con 6 parámetros (agrupar en un solo parámetro de montaje) | sin historia (deuda con disparador: la próxima historia que añada un publicador) | Abierto |
