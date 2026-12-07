---
titulo: ADR-0022 — Avisos: dónde viven, identidad y registro
sistema: transversal
estado: aprobado
fecha: 2026-12-03
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/capas.md, docs/10-sistemas/interfaz/avisos/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/partida/opciones-y-mods/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/colonos/necesidades/especificacion.md, docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md, docs/40-decisiones/adr-0012-guardado-y-carga.md]
sustituye: nada
origen: sesión en paralelo adr-avisos-microclima (sin usuario delante); lo no decidido lleva la recomendada aplicada y marcada [PREGUNTA]
---

# ADR-0022 — Avisos: dónde viven, identidad y registro

## Resumen
Fija qué parte de `interfaz/avisos` es estado de la simulación y qué parte es presentación. Recomendada: un sistema `avisos` en `Simulation` que recibe las publicaciones de los emisores en un búfer del paso y resuelve en la fase 6 la identidad, la histéresis F2, la escalada, el registro de vivos y el registro de inundaciones de la estación; `Presentation` lleva la lista, el historial, F1, «nuevo/visitado/descartado» y el sonido, y el planificador decide la pausa.

## Fecha de la decisión
2026-12-03 (decisión del usuario).

## Última verificación
2026-12-02, frente a `interfaz/avisos` (aprobada: reglas 1 a 21, Estados, Cadencias, F1 a F3, Pendiente de arquitectura), `partida/tiempo` (regla 9), `partida/opciones-y-mods` (reglas 7, 13 y 21) y los ADR 0002, 0003, 0006, 0008, 0010, 0011 y 0012. No usa APIs de Godot.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-avisos-001 | Dónde viven la identidad, F2 y la entrega de la fase 6; F1 en presentación | D1 y D2: identidad, F2, escalada y entrega en `Simulation`; lista, historial, F1 y sonido en `Presentation` |
| TR-avisos-002 | Identidad de los avisos y componentes de inundación incrementales, sin recorrer islas enteras cada paso | D3 (clave e identificador), D4 (islas) y D5 (registro de inundaciones: etiqueta por sitio y unión-búsqueda de inundaciones) |
| TR-avisos-003 | Registro de vivos separado del historial | D2 y D6: tabla de vivos en la simulación; el historial es de presentación y su tope no la toca |
| TR-avisos-006 | Orden total de emisión entre emisores de la misma fase | D2: número de secuencia del paso; orden total (paso, secuencia) |
| TR-avisos-004 (resto) | Formato y tope del registro de inundaciones | D5 y D7 |
| TR-avisos-005 (contrato) | Tipos declarados y emitidos por mods | D9: solo el contrato; la superficie es de ADR-0021 |
| Premisa: simulación determinista | Lo que decide qué pausa no depende del fotograma | D1: todo lo que decide una aparición es estado con hash |
| Regla del usuario (2026-11-25) | Nunca avisar de lo que podría pasar | D2: la simulación solo acepta publicaciones de estado o de suceso ya ocurridos; el catálogo no admite tipos predictivos (validación de datos) |

No cubre: TR-avisos-007 (textos), TR-avisos-008 (render de contornos e iconos, ADR-0018), la superficie de `ModApi` (ADR-0021).

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica (solo `Simulation` y `Presentation`, sin Godot) |
| Ensamblado | `Simulation` (sistema `avisos`), `Presentation` (lista e historial), `Content` (catálogo) |
| Capa | Núcleo (registro) y Presentación (lista) |
| APIs de Godot usadas | Ninguna |
| Verificación | Sin APIs de motor que verificar |
| Qué probar antes de dar por buena la decisión | Nada del motor; ver «Criterios de validación» |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0002 (fases, orden, búferes por partición, D8), ADR-0003 (resultado de órdenes), ADR-0004 (enteros), ADR-0006 (ids y tablas), ADR-0007 (catálogo en datos), ADR-0008 (trozos y capas dispersas), ADR-0010 (publicación), ADR-0011 (reparto con `Presentation`), ADR-0012 (guardado): todos aprobados. ADR-0014 (rutas y conectividad, **sin escribir**): da la vecindad de sitios y la etiqueta de zona por sitio; este ADR solo fija lo que necesita de él (D4, D5) y no se implementa D4 ni D5 antes de aprobarse |
| Permite | ADR-0021 (emisión por mods), ADR-0018 (marcas de avisos) |
| Bloquea | Historias de avisos; las de la pausa automática de `partida/tiempo`; `inundacion` (hidrología) y los avisos de caminos, terraformación, necesidades, zonas y ciclo de vida |
| Nota de orden | D1 a D3, D6 a D8 se pueden implementar ya; D4 y D5 esperan a ADR-0014 |

## Contexto
### Problema
La especificación de avisos se declara de presentación, pero lo que decide si algo es una aparición nueva (identidad, F2, registro de inundaciones, escalada) decide también si el juego se pausa, y `partida/tiempo` exige que eso no dependa del fotograma ni de la velocidad. Hay que repartirlo entre `Simulation` y `Presentation`, darle forma de estado guardable y fijar el orden de emisión.

### Restricciones (técnicas, de rendimiento, de las premisas)
- ADR-0002: la fase 6 marca «aviso crítico nuevo» y el ejecutor se detiene; el planificador (presentación) decide la pausa con la opción y el enfriamiento, que no entran en el hash (D8, D11). Los avisos emitidos en una fase heredan el orden de procesos (D4); en el cierre en paralelo salen a un búfer por partición (D6).
- ADR-0002 D4: los reinicios por estación (caminos, avisos) van después de la evaluación de Inundado, que es del paso diario diferido (D5).
- ADR-0010: los avisos del paso son **sucesos** que se concatenan en orden de paso al fusionar publicaciones; lo pequeño va en la copia por paso (categoría A).
- ADR-0011: en `Presentation`, «cola, prioridad e historial visible»; en `Game`, pintado y sonido.
- ADR-0012: sección de estado por dueño (D1, D4), sección `presentacion` de bytes opacos fuera del hash, y al cargar «los avisos ya activos no cuentan como nuevos» (D13).
- ADR-0006 y 0008: referencias por id; ningún `Dictionary` en el estado; capas dispersas como tablas de clave natural.
- ADR-0004: sin coma flotante en lo que decide; F2 y F3 con enteros.
- Especificación: F1 usa tiempo real (presentación); F2, solo tiempo de mundo.

### Spike
Sin spike: no hay pregunta de medición que cambie la decisión. El coste del registro de inundaciones (D5) se mide en la primera historia de `inundacion` con la tormenta de diseño (criterio 6); la especificación lo remitía al spike R-04, que no lo midió.

## Decisión
**Decidida por el usuario el 2026-12-03:** D1 a D9 con las recomendadas.

### D1. Reparto
| Qué | Dónde | Por qué |
|---|---|---|
| Catálogo de tipos (regla 3) | `data/avisos/`, tipado por `Content` | ADR-0007 |
| Publicaciones de los emisores (aparición, actualización, fin) | `Simulation`: búfer del paso | Deterministas |
| Identidad, identificador, F2, escalada, gravedad fijada, herencia de isla, fusión de inundaciones | `Simulation`: sistema `avisos`, **con hash y guardado** | Deciden qué pausa |
| Registro de vivos (Activos y Resueltos en espera) | `Simulation` | TR-avisos-003 |
| Registro de inundaciones de la estación | `Simulation` | Regla 13 |
| Punto de vista (regla 9, F3) | `Simulation`, calculado en la aparición, la escalada o la herencia | Usa el estado del paso |
| Entrega de apariciones críticas y escaladas | `Simulation` → resultado del paso | ADR-0002 D8 |
| Decidir la pausa, enfriamiento por clave, guarda | Planificador (`Presentation`) | ADR-0002 D8; no cambia |
| Lista, orden (regla 11), agrupación (regla 10), «nuevo/visitado/descartado», F1, Tab, historial y su tope, «pausó o no» | `Presentation` | Dependen del jugador y del tiempo real; no cambian la simulación |
| Texto (plantilla y parámetros) | `Presentation` compone; la simulación entrega tipo y parámetros | TR-avisos-007, fuera de aquí |
| Pintado, sonido (uno por paso), volumen | `Game` | ADR-0011 |

El sistema `avisos` no escribe el estado de ningún otro sistema ni emite comandos. Visitar y descartar **no son comandos**: no cambian la simulación.

### D2. Emisión y resolución en el paso
- **Emitir es anotar.** Un emisor llama a `IAlertSink.Publish(...)` desde su proceso (fases 1 a 4). La llamada solo añade una fila al **búfer del paso**; no toca el registro. En un proceso en paralelo va al búfer de su partición y se combina en orden de partición (ADR-0002 D6).
- **Orden total (TR-avisos-006).** Cada fila recibe un número de secuencia del paso al combinarse: fase → orden de procesos (ADR-0002 D4) → partición → orden de llamada dentro del emisor, que cada emisor hace determinista como declara su especificación (caminos, regla 16: por tipo y menor identificador). El orden de emisión de la regla 11 es (paso, secuencia).
- **Tres operaciones:** `Appear` (aparición o actualización: el sistema `avisos` decide cuál es), `End` (fin de un estado) y `Rekey` (herencia de isla: mismo aviso, clave nueva; regla 14). Un tipo de clase suceso solo admite `Appear`.
- **Solo hechos.** `Publish` valida que el tipo existe y es del emisor; no hay operación para anunciar un estado futuro, y el esquema del catálogo no tiene campo de previsión (regla 5).
- **Fase 6, proceso `avisos.resolver`:** recorre el búfer en orden y, por fila: busca la clave en el registro de vivos (D3); aplica las reglas 8, 12 y 13 (aparición nueva, actualización, vuelta a Activo, escalada, fin); asigna identificadores; calcula puntos de vista; y deja en el resultado del paso los **sucesos de aviso** y la lista de **apariciones críticas y escaladas** con su clave. Si esa lista no está vacía, marca «aviso crítico nuevo» (ADR-0002 D8).
- **F2 sin proceso propio.** «Cerrado» es un predicado puro: `inicio_del_paso − fin ≥ histeresis_resolucion_dias × pasos_por_dia`, en pasos enteros (ADR-0004). `avisos.resolver` lo evalúa con el inicio del paso actual antes de emparejar, lo que equivale a «al principio del paso, antes de las publicaciones» (regla 13), y retira del registro los que lo cumplen. No hace falta un proceso antes de la fase 1.
- **Inundaciones (D5):** proceso `avisos.inundaciones`, cadencia `diferido`, en la fase 3 después del paso diario de hidrología; publica en el mismo búfer. **Reinicio por estación:** `avisos.reinicio_estacion`, después de `avisos.inundaciones`, en el diferido del día que cerró la estación.
- **SimCli:** imprime los sucesos de aviso del paso; con eso se prueban las historias sin presentación.

### D3. Identidad, identificador y datos
- **Clave de identidad** `AlertKey`: (tipo, sujeto, calificador), tres enteros. El sujeto y el calificador los fija el catálogo por tipo:

| Tipo | Sujeto | Calificador |
|---|---|---|
| `camino_cortado`, `camino_bloqueado` | id del tramo | — |
| `isla` (y el aviso heredado) | id de la isla (caminos) | — |
| `destino_inalcanzable` | id del destino | — |
| `obra_parada` | id del encargo o del tramo | causa |
| `escalon_abierto` | id del borde | — |
| `encargo_bloqueado` | id del encargo | — |
| `rescate_fallido`, `orden_rechazada` | paso | — |
| `inundacion` | ranura raíz de la inundación (D5) | — |
| `colono_en_carencia` | necesidad (ordinal de contenido) | — |
| `sin_existencias` | recurso (ordinal de contenido) o agua | — |
| `edificio_sin_explotacion` | id del edificio | motivo |
| `colono_fallecido` | día de juego | — |
| `fallo_de_mod` | mod (ordinal de contenido) | día de juego |

  Un tipo de mod declara su clave con las mismas piezas (id de entidad, celda, día, paso). En el guardado, el tipo y los ordinales de contenido van por lista de IDs de texto (ADR-0012 D1).
- **Identificador** `AlertId`: `long` secuencial que no se repite, con `siguiente_id` en el estado. Una escalada o una herencia conservan el identificador; la herencia cambia la clave (`Rekey`).
- **Fila del registro de vivos:** identificador, clave, estado (Activo, Resuelto en espera), gravedad efectiva y fijada, «ordenado como informativo», paso de aparición, paso de escalada, paso de fin, causa (clase e id), punto de vista (milímetros enteros, ADR-0016), parámetros de la plantilla (pares clave-entero) y, en una tabla hija en orden, los ids que señala (colonos, tramos, órdenes). La tabla está ordenada por identificador y tiene un índice derivado por clave (no entra en hash ni guardado; test «reconstruido = incremental»).
- **Agrupados por su emisor** (`rescate_fallido`, `orden_rechazada`, `colono_fallecido`, `fallo_de_mod`, `edificio_sin_explotacion` por día): un `Appear` con la misma clave en el mismo paso o día añade a la tabla hija; no es otra aparición.
- **Sucesos:** un aviso de suceso no entra en el registro de vivos, salvo los agrupados por día, que quedan hasta el cierre de ese día para poder ampliarse.
- **F3 exacta:** se minimiza `(n·x_s − Σx)² + (n·y_s − Σy)²` con coordenadas de celda enteras e `Int128`; empate por menor índice. Sin divisiones ni coma flotante.

### D4. Islas: «comparte algún sitio»
- Un aviso de isla que pasa a Resuelto en espera guarda la **huella** de la isla en su última publicación: tramos por fila (fila, columna inicial, longitud), en orden.
- Al publicarse una isla nueva con la misma clase de causa, se comprueba contra cada huella en espera de esa causa, en orden de identificador: se recorre la huella y se mira la etiqueta de zona de caminos en cada celda (ADR-0014). La primera huella con alguna celda en la isla nueva gana (regla 13: la de menor identificador).
- Coste: proporcional a las huellas en espera, y solo en el paso en que aparece una isla; nunca por paso. Las huellas se borran al cerrarse el aviso.
- Caminos entrega la huella en el `End` de la isla (la tiene al partir o unir zonas); avisos no recorre islas vivas.

### D5. Registro de inundaciones de la estación
- **Etiqueta por sitio**, en una tabla de clave natural **por trozo** (ADR-0008 D9): fila = índice de trozo, con un bloque de 256 `int` (ranura de inundación y un bit «cubrió algo de la colonia al inundarse»). Solo existen los trozos con algún sitio etiquetado. 0 = sin etiqueta.
- **Tabla de inundaciones:** por ranura, padre (unión-búsqueda), marca «avisada con colonia», `AlertId` de su aviso vivo o ninguno, número de sitios de su unión que siguen Inundados y número de sitios «cubre» que siguen Inundados. La raíz de una unión es **la ranura menor**. Al terminar cada evaluación todos los padres apuntan a su raíz (forma canónica para el hash).
- **Entrada:** hidrología publica en su paso diario la lista de sitios que **entran** y que **salen** de Inundado, en orden de índice. Avisos no recorre el mapa.
- **Evaluación**, por cada sitio que entra, en orden de índice:
  1. si ya tiene etiqueta (se inundó antes en la estación), su componente es de esa inundación;
  2. si no, relleno por vecindad (la de caminos, ADR-0014) **solo a través de sitios Inundados sin etiqueta**, que reciben una ranura nueva; cada vecino Inundado con etiqueta une las dos ranuras;
  3. «cubre»: en los sitios que entran, consulta de ocupación (camino, obra, acopio; colono si su sitio queda intransitable por el agua) y bit en la etiqueta.
- **Invariante que lo hace exacto:** en una componente conexa de sitios Inundados, o todos tienen etiqueta o ninguno. Por eso no hace falta recorrer una inundación ya etiquetada para saber con qué conecta. Un embalse permanente sin etiqueta se recorre una sola vez, la primera que una crecida lo toca.
- **Publicaciones:** al acabar, por cada raíz tocada en la evaluación, en orden del menor índice de sitio (regla 13): inundación nueva, escalada (sin marca y con «cubre» nuevo), fusión (sobrevive el aviso vivo más grave y, en empate, el de menor identificador) o «sin aviso». Los contadores dicen el fin (0 sitios Inundados) y «ya no cubre nada» (0 sitios «cubre» Inundados) sin recorrer nada.
- **Cambio de estación:** se recorren los trozos de la tabla; se conservan las etiquetas de las inundaciones con aviso vivo en los sitios que siguen Inundados (Resuelto en espera: los de su última publicación, que se guardan como huella igual que en D4), sin marca y con el bit «cubre» a cero; el resto se borra y las ranuras se compactan en orden.
- **Tope (TR-avisos-004).** Cota dura: 4 bytes por sitio de los trozos tocados. `[PREGUNTA]` Recomendada: sin tope que cambie el comportamiento (un tope cambiaría qué se avisa); presupuesto de 8 MB con el mapa de 4 km, vigilado por un contador en SimCli y /soak-test.

### D6. Lista e historial en la presentación
- `Presentation` construye la lista y el historial **solo** con los sucesos de aviso y la tabla de vivos publicada. Lleva por `AlertId`: en la lista o no, nuevo o visitado, descartado, instante real y paso de entrada (F1), si pausó y por qué (respuesta del planificador).
- El tope `historial_max_avisos` se aplica aquí y nunca toca el registro de vivos (regla 20).
- **Guardado:** lista, historial y esos datos van en la sección `presentacion` (ADR-0012 D4), con versión propia. `[PREGUNTA]` Recomendada: así, y no en la sección de estado de avisos; ver alternativa 3. Si la sección falta o no se puede leer, la lista se rehace con los vivos (como visitados) y el historial empieza vacío; la simulación no cambia.
- Al cargar, Δt_real de F1 vuelve a contar (especificación, F1).

### D7. Guardado y hash
- Sección de estado `avisos` (`ISavableState`), **toda dentro del hash**: `siguiente_id`, tabla de vivos con su tabla hija, huellas en espera, tabla de inundaciones, etiquetas por trozo, estación del registro. Los índices por clave son derivados.
- El búfer del paso está siempre vacío en la frontera de paso: no se guarda.
- El registro de tramos avisados de la estación es de caminos y va en su sección.
- Tamaño esperado: decenas de KB más las etiquetas (bloques de trozo, muy comprimibles).

### D8. Publicación a la vista y pausa
- **Sucesos** (ADR-0010, categoría A, se concatenan al fusionar): `Appeared`, `Updated`, `Escalated`, `Reactivated`, `Resolved` (con «se unió a»), `Closed`, `Rekeyed`, `OrderedAs` (crítico que pasa a ordenarse como informativo y vuelta), cada uno con `AlertId`, paso y secuencia.
- **Estado:** la tabla de vivos, copiada solo en los pasos en que cambia (contador de versión). Una publicación completa (tras cargar) la lleva entera y sin sucesos: nada cuenta como nuevo (ADR-0012 D13).
- **Resultado del paso** (cola de resultados, ADR-0002 D7): apariciones críticas y escaladas con `AlertId` y `AlertKey`. El planificador aplica opción, enfriamiento por `AlertKey` y guarda, y devuelve a `Presentation` «pausó / no pausó y por qué». `AlertKey` es estable entre guardados para que el enfriamiento sobreviva donde lo guarde el planificador.
- A velocidades bajas, los sucesos del paso k se muestran al terminar su tramo (ADR-0002 D9).
- Las marcas del mundo (contorno de isla, «atrapado», «nadie llega») se dibujan con el estado que publica caminos, no con los avisos (ADR-0018).

### D9. Mods (contrato para ADR-0021)
- Un mod declara tipos en el catálogo por datos (ADR-0007), con la misma validación (crítico sin señal en el mundo no valida).
- Un mod de código emite en la fase 4 por una interfaz de `ModApi` equivalente a `IAlertSink`, limitada a los tipos de su mod; sus filas entran en el búfer con el orden de los suscriptores (por identificador de mod).
- `fallo_de_mod` lo emite el anfitrión de mods dentro de `Simulation`, clave (mod, día). Si un fallo por tiempo excedido es determinista o no lo decide ADR-0021; el aviso hereda lo que decida.

### Diagrama
```
emisores (fases 1-4) ──Publish──► búfer del paso (orden: fase, proceso, partición, llamada)
hidrología (diferido) ─sitios que entran/salen─► avisos.inundaciones ──Publish──┘
                                                         │
fase 6: avisos.resolver ── registro de vivos, huellas, inundaciones (hash, guardado)
        │ sucesos + tabla de vivos (ADR-0010)        │ críticas y escaladas (resultado del paso)
        ▼                                            ▼
Presentation: lista, historial, F1, Tab       planificador: opción, enfriamiento, pausa
        ▼
Game: panel, anuncio, sonido
```

### Interfaces
Internas, sin versión; nombres orientativos. La superficie para mods es de ADR-0021.
```csharp
public readonly record struct AlertKey(int TypeId, long Subject, long Qualifier);
public readonly record struct AlertId(long Value);

public interface IAlertSink            // Simulation; one per process or partition
{
    void Appear(in AlertKey key, in AlertData data);   // appearance or update
    void End(in AlertKey key, in AlertFootprint footprint = default);
    void Rekey(in AlertKey from, in AlertKey to, in AlertData data);
}

public enum AlertEventKind { Appeared, Updated, Escalated, Reactivated, Resolved, Closed, Rekeyed, OrderedAs }
public readonly record struct AlertEvent(AlertEventKind Kind, AlertId Id, long Step, int Sequence, AlertId MergedInto);

public readonly record struct CriticalAlert(AlertId Id, AlertKey Key);   // in StepResult
```

### Pautas de implementación
- Un emisor **debe** publicar solo estados o sucesos ya ocurridos en ese paso. **No debe nunca** publicar una previsión ni un margen.
- Un emisor **no debe nunca** leer ni escribir el registro de avisos; solo llama a `IAlertSink`.
- `avisos.resolver` **debe** ser el único que escribe el registro de vivos, y solo en la fase 6; `avisos.inundaciones` y `avisos.reinicio_estacion`, los únicos que escriben el registro de inundaciones.
- Todo lo que decide una aparición, una escalada o un fin **debe** estar en el estado con hash. **No debe nunca** depender del reloj real, de la velocidad, de una opción ni de nada de `Presentation`.
- F2 **debe** calcularse en pasos enteros a partir del contexto del paso.
- El registro **no debe nunca** usar `Dictionary` ni `HashSet` recorridos; tablas ordenadas e índices derivados (ADR-0006, ADR-0008).
- Las referencias a entidades en un aviso **deben** ser ids; a contenido, ordinales que se guardan como IDs de texto.
- `Presentation` **no debe nunca** decidir si algo es una aparición nueva: lo lee del suceso.
- Visitar, descartar y devolver a la lista **no deben** generar comandos.
- Un proceso en paralelo **debe** publicar en el búfer de su partición.

## Alternativas consideradas
### Alternativa 1: todo en la presentación
- Descripción: la simulación publica estados crudos y `Presentation` deduce identidad, F2 e inundaciones.
- Pros: la simulación no sabe de avisos; coincide con la letra de «esta especificación es de presentación».
- Contras: la pausa dependería de un estado que no está en el hash; con publicaciones fusionadas a 50x habría que reconstruir cada paso; SimCli no podría probar qué pausa; el registro de inundaciones necesita el estado por sitio de cada evaluación.
- Por qué no se eligió: rompe «la pausa no depende del fotograma» y ADR-0002 D8, que pone el «aviso crítico nuevo» en el resultado del paso.

### Alternativa 2 (recomendada): núcleo en la simulación, lista en la presentación
- La de «Decisión».

### Alternativa 3: todo en la simulación, también lista e historial
- Descripción: visitar y descartar son comandos; lista, historial y descartes entran en el hash.
- Pros: una sola sección de guardado; cumple literalmente la fila «lista, historial acotado» de ADR-0012 D4.
- Contras: F1 usa tiempo real y no puede estar en la simulación; cada Tab sería un comando con un paso de retraso; mirar un aviso cambiaría el hash; la especificación dice que avisos no envía comandos.
- Por qué no se eligió: mezcla estado del jugador con estado del mundo sin ganar nada.

### Alternativa 4: resolver cada publicación en el momento de emitirse
- Pros: sin búfer.
- Contras: un sistema escribiría el estado de avisos desde su proceso, también desde particiones en paralelo; el orden dependería del reparto.
- Por qué no se eligió: contradice ADR-0002 D6 y la regla de un solo escritor.

### Alternativa 5: inundaciones recalculadas enteras en cada evaluación
- Pros: código trivial.
- Contras: recorre todos los sitios Inundados cada día (un embalse grande, cada día); TR-avisos-002 lo descarta.

## Consecuencias
### Positivas
- Qué pausa y qué se reavisa queda cubierto por el hash, el guardado y SimCli.
- La presentación es un lector de sucesos: sin lógica de identidad duplicada.
- El coste por paso sin avisos es casi nulo; el de inundaciones depende de lo que cambia.

### Negativas (costes aceptados)
- El sistema `avisos` de la simulación conoce reglas de tipos concretos (`inundacion`, `isla`).
- La lista y el historial dependen de la sección `presentacion`; si se pierde, se pierde el historial.
- Los emisores deben ordenar sus llamadas de forma determinista.
- La especificación dice «es de presentación»: hay que precisarlo (Propagaciones).

## Riesgos
- Una tormenta que inunda cientos de miles de sitios en una evaluación → el relleno es lineal en sitios nuevos; se mide (criterio 6). Si no cabe, no se puede repartir entre pasos sin cambiar el resultado: se optimizaría el relleno por tramos de fila.
- ADR-0014 puede no dar etiqueta de zona por sitio barata → D4 pasaría a comparar huellas entre sí (intersección de tramos por fila), mismo resultado.
- Algo de la colonia cubierto que se retira mientras su sitio sigue Inundado (un camino demolido) sigue contando como «cubre» → se acepta; la especificación define «cubrir» por el sitio. Si se quiere otra cosa, es cambio de diseño.
- `fallo_de_mod` por tiempo excedido puede no ser determinista → lo resuelve ADR-0021; este ADR no añade otra fuente.
- Un emisor que publica en orden no determinista → test por emisor: dos ejecuciones, misma secuencia.
- Nota de C#: `AlertData` con parámetros variables puede generar basura por paso → búferes reutilizados por paso.

## Rendimiento
Sin medir; presupuestos provisionales para el equipo de referencia.
- CPU por paso: `avisos.resolver` con búfer vacío, ≤ 0,005 ms; con 100 publicaciones y 1.000 vivos, ≤ 0,1 ms. Entra en el paso normal (≤ 0,4 ms p99, SP-2).
- CPU del diferido diario: `avisos.inundaciones` ≤ 5 ms con 100.000 sitios que entran. No forma parte del cierre del día (va R pasos después).
- Cambio de estación: lineal en trozos etiquetados; ≤ 5 ms.
- Memoria: vivos y huellas, < 1 MB; etiquetas, 1 KB por trozo tocado (presupuesto 8 MB a 4 km).
- Publicación: sucesos del paso (decenas de bytes cada uno) y la tabla de vivos solo cuando cambia; dentro de la categoría A de ADR-0010.
- Guardado: sección `avisos`, de KB a pocos MB antes de comprimir.

## Determinismo y mods
Todo el registro entra en el hash en orden de identificador, de ranura y de trozo. El orden de emisión es función del orden de procesos y de particiones, no de los hilos. La lista y el historial no entran en el hash. Los mods emiten por el mismo búfer (D9); su superficie y su versión son de ADR-0021.

## Migración
No hay código que migrar. `StateVersion` de `avisos` empieza en 1.

## Criterios de validación
1. **Mismo resultado a cualquier velocidad:** el mismo guion a 1x, a 50x y con publicaciones fusionadas da la misma secuencia de sucesos de aviso y las mismas apariciones críticas.
2. **F2:** los ejemplos de F2 (12 h no reavisa; 25 h sí; plazo justo, Cerrado antes de la publicación del paso).
3. **Continuidad:** exportar e importar a mitad de una estación con inundaciones avisadas y avisos en espera; N días después, mismo hash y mismos sucesos que sin guardar. Tras cargar, ningún aviso vivo cuenta como nuevo.
4. **Inundaciones, incremental = referencia:** con secuencias aleatorias de sitios que entran y salen, el registro incremental da las mismas apariciones, escaladas, fusiones y fines que una referencia que recalcula componentes y uniones desde cero. Incluye embalse permanente, cambio de estación y fusión con crítico vivo.
5. **Orden total:** con 1 y con N hilos en el cierre, misma secuencia; lista dorada de procesos con los tres procesos de avisos.
6. **Coste:** `avisos.inundaciones` con la tormenta de diseño en el mapa de 4 km dentro de su presupuesto; memoria de etiquetas bajo 8 MB.
7. **Tope del historial:** con más vivos que `historial_max_avisos`, ningún vivo pierde su histéresis.
8. **Sin predicciones:** la validación del catálogo rechaza un tipo sin emisor o crítico sin señal; ninguna operación de `IAlertSink` admite un estado futuro (revisión de código).
9. **Sin presentación:** SimCli reproduce los criterios 1 a 5.

## Propagaciones
Para la sesión principal; este ADR no edita nada más.
- **Registro TR:** TR-avisos-001 (deja de ser `[PREGUNTA]`), 002, 003 y 006 → ADR-0022; TR-avisos-004, formato y tope → D5 y D7.
- **`capas.md`**, pregunta 3: resuelta por D1.
- **`interfaz/avisos`** (`/propagate-design-change`): «Interacción con otros sistemas» y «Pendiente de arquitectura» (el núcleo vive en la simulación; la lista, en la presentación; hidrología publica los sitios que entran y salen; caminos entrega la huella de la isla en su fin); F3 con enteros.
- **`agua/hidrologia`:** publica en su paso diario los sitios que entran y salen de Inundado, en orden de índice.
- **`logistica/caminos`:** huella de la isla en el fin; etiqueta de zona por sitio (para ADR-0014).
- **ADR-0012 (nota posterior):** en D4, la «lista» y el «historial» de avisos van en `presentacion`; la sección de estado lleva vivos, huellas e inundaciones.
- **ADR-0002 (nota posterior):** lista dorada con `avisos.inundaciones` y `avisos.reinicio_estacion` (diferido, fase 3) y `avisos.resolver` (fase 6).
- **ADR-0010 (nota posterior):** sucesos de aviso y tabla de vivos con versión, en la categoría A.
- **ADR-0014 y ADR-0021 (pendientes):** lo que D4, D5 y D9 les piden.
- **`partida/guardado`** (sin especificación): qué pasa con la lista si falta la sección `presentacion`.

## Revisión previa (sin subagentes, por las reglas de la sesión)
- **Lente de C# y separación de capas:** sin APIs de Godot; `Simulation` no conoce `Presentation`. Nota menor en Riesgos (basura de `AlertData`). Sin bloqueos.
- **Lente de arquitectura:** cubre los cuatro TR encargados y el resto de TR-avisos-004. No contradice ningún ADR aprobado; precisa una fila de ADR-0012 D4 (dónde va la lista), que ese ADR deja al dueño («la tabla no es un esquema»). Veredicto propio: CONCERNS menores (coste de D5 sin medir; dependencia de ADR-0014). No sustituye a `/architecture-review`.
- **Sincronía con las especificaciones:** IDs de tipo, estados (Activo, Resuelto en espera, Cerrado) y parámetros (`histeresis_resolucion_dias`, `historial_max_avisos`, `vida_lista_*`) iguales. Diferencia: la especificación se declara «de presentación» y aquí el núcleo es de la simulación (en Propagaciones).

## Recomendación
Aprobar D1 a D9 con las recomendadas e implementar primero D1 a D3 y D8 con los avisos de necesidades y de órdenes rechazadas; D4 y D5 cuando exista ADR-0014.

## Decisión del usuario
**2026-12-03.** El usuario confirma D1 a D9 con las recomendadas (preguntas 1–8). Aprobado el 2026-12-03. Las `[PREGUNTA]` que quedan en el cuerpo remiten a estas decisiones, ya cerradas.

## Preguntas abiertas
1. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D1: ¿el núcleo (identidad, F2, escalada, vivos, inundaciones) en `Simulation` con hash, y la lista en `Presentation`? Recomendada: sí (alternativa 2).
2. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D6: ¿la lista y el historial se guardan en la sección `presentacion`, fuera del hash, aceptando que si se pierde se rehace la lista sin historial? Recomendada: sí.
3. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D2: ¿F2 como predicado evaluado en la fase 6 con el inicio del paso, sin proceso al principio del paso? Recomendada: sí (mismo resultado).
4. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D5: ¿registro de inundaciones sin tope que cambie el comportamiento, con presupuesto de 8 MB a 4 km vigilado en el soak? Recomendada: sí.
5. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D5: ¿hidrología publica la lista de sitios que entran y salen de Inundado, y avisos calcula las componentes? Recomendada: sí.
6. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D4: ¿la identidad de una isla en espera se compara con una huella por filas guardada en su fin? Recomendada: sí; se confirma con ADR-0014.
7. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D3: algo de la colonia retirado mientras su sitio sigue Inundado, ¿sigue contando como cubierto? Recomendada: sí (por sitio).
8. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. D9: ¿los mods de código emiten en la fase 4 por el mismo búfer, solo tipos de su mod? Recomendada: sí; lo fija ADR-0021.

## Notas posteriores
- **2026-12-03 (admin, choques del manifiesto; decisión del usuario; sin cambiar el texto anterior).** Registro de inundaciones (precisa D3, D5 y las pautas de implementación): el registro se **indexa por sitio y por paso**, no por `AlertId`. `avisos.inundaciones` (fase 3, diferido) escribe etiquetas, ranuras y contadores sin conocer el identificador del aviso, que todavía no existe cuando evalúa; `avisos.resolver`, en la **fase 6**, asigna el identificador y **enlaza después** el aviso a su registro. Ese enlace es la única escritura de la fase 6 en el registro de inundaciones.
- **2026-12-03 (admin, `partida/guardado`, aprobada el 2026-12-03).** Queda respondido el pendiente de «Propagaciones» sobre qué pasa con la lista si falta la sección `presentacion`: `partida/guardado`, caso límite 13 (se entra con la cámara por defecto, la lista se rehace con los avisos vivos, como visitados, y el historial empieza vacío; la simulación no cambia), tal como recoge D6.
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** Queda cerrado lo que D9 dejaba a ADR-0021 (D8, aprobado el 2026-12-03): **`fallo_de_mod` es siempre determinista**. Sus causas son una excepción o el **presupuesto de operaciones** agotado (aunque el mod capture la excepción propia y termine con normalidad); **nunca el tiempo de reloj**, que solo se mide como diagnóstico, se muestra en el gestor y no emite avisos del registro. Los comandos y los avisos de una llamada fallida se descartan. No hay suspensión del mod: sigue recibiendo llamadas y el aviso se agrupa por (mod, día). El presupuesto de operaciones llega en el vertical slice; el MVP tiene la retención, la captura de excepciones y `fallo_de_mod` (D12).
- **2026-12-06 (admin, decisión del usuario: ADR-0026 aprobado; sin cambiar el texto anterior).** Nombres en inglés de la tabla de ADR-0026. Procesos (D2): `avisos.inundaciones` → `alerts.floods`, `avisos.reinicio_estacion` → `alerts.season_reset`, `avisos.resolver` → `alerts.resolve`. Datos (D1): `data/avisos/` → `data/ui/alerts/`. Parámetros (D2): `histeresis_resolucion_dias` → `resolution_hysteresis_days`, `pasos_por_dia` → `steps_per_day`. `fallo_de_mod` → `mod_failure` (ver también ADR-0021). Hasta que se cierren las historias M-1 a M-6 (`registro-de-contenido` 032 a 037, en curso), el código sigue con los nombres antiguos.
- **2026-12-07 (admin, ADR-0014 aprobado; sin cambiar el texto anterior).** **D4 y D5 ya se pueden implementar:** la etiqueta de zona por sitio es `ZoneOf` y la vecindad de sitios es la **geométrica de 8**, sin mirar muros ni transitabilidad, recorrida en orden de índice de sitio (ADR-0014 D5).
