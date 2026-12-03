---
titulo: ADR-0024 — Secuencia de creación de la partida
sistema: transversal
estado: aprobado
fecha: 2026-12-03
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/30-investigacion/analisis-huecos-guardado-partida.md, docs/10-sistemas/partida/inicio-y-fin/especificacion.md, docs/10-sistemas/partida/inicio-y-fin/pantallas.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0009-generacion-del-mapa.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0021-modapi-y-mods.md]
sustituye: nada
---

# ADR-0024 — Secuencia de creación de la partida

## Resumen
Crear una partida escribe un mundo entero sin que haya pasado ningún paso, y ningún ADR dice cómo. Se propone un orquestador en `Simulation` que construye un mundo nuevo con pasos en orden fijo, escribe lo que son actos (campamento, existencias, fundadores y su colocación) con los comandos de siempre aplicados fuera de un paso, y entrega el mundo solo si todo sale bien.

## Fecha de la decisión
2026-12-03 (decisión del usuario).

## Última verificación
2026-12-03, frente a `partida/inicio-y-fin` (reglas, estados y casos) y sus pantallas (reglas 5 a 9), ADR-0003 (D3 a D10), ADR-0009 (D13), ADR-0010 (D11), ADR-0012 (D13) y ADR-0021 (D12).

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-partida-002 | Secuencia de creación como operación determinista en `Simulation`; el sorteo de la semilla propuesta solo en `Game`, con fuente de azar inyectable | D1 a D7 |
| TR-partida-001 | Estado de la partida y fases de la creación publicados a `Game` | D5 (usa el canal de ADR-0010 D11) |
| Premisa `CLAUDE.md`, Arquitectura | Simulación determinista, sin reloj ni azar global; `Game` lee estado y envía comandos | D2, D6, D7 |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica al orquestador (solo `Simulation`) |
| Ensamblado | Simulation (orquestador y pasos); Game (pantalla, semilla propuesta); tools (SimCli) |
| Capa | Base (orquestador); Funcionalidad (pasos reales de campamento y fundadores) |
| APIs de Godot usadas | Ninguna en `Simulation` |
| Verificación | Sin consulta a Context7: no hay API del motor |
| Qué probar antes de dar por buena la decisión | Que el asentamiento en el hilo de fondo, con el solver de GPU atendido por el hilo principal, mantiene la pantalla viva (con los pasos reales) |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0001 (D12, asentamiento), ADR-0002 (hilos, cola del agua, hash), ADR-0003 (comandos), ADR-0005 (azar), ADR-0009 (generación), ADR-0010 (D11 y primera publicación completa), ADR-0021 (D12: sin cargador de mods en el MVP). Todos aprobados |
| Permite | La épica de inicio y fin de Funcionalidad |
| Bloquea | Historias 004 y 005 de `estado-de-la-partida` |
| Nota de orden | Precisa ADR-0003 con un segundo punto de aplicación de comandos; pide una nota posterior allí (ver «Propagaciones») |

## Contexto
### Problema
`partida/inicio-y-fin`, regla 4, fija el orden: validar, generar el valle, asentar el agua, crear el campamento con sus existencias, crear a los fundadores y entregar la partida En pausa. ADR-0003 dice que el estado cambia por comandos y que un comando se aplica en la fase 1 del paso siguiente. Durante la creación el tiempo está Detenido y la partida se entrega sin ningún paso: con las reglas actuales, los comandos de la creación (entre ellos la colocación de cada fundador, que `colonos/transporte` recibe como comando) no se aplicarían hasta que el jugador reanudara.

### Restricciones (técnicas, de rendimiento, de las premisas)
- Orden fijo y determinista; sin reloj ni azar externo (regla 4; CA-04, CA-07).
- Un fallo vuelve a Sin partida sin partida a medias (caso 4; CA-08).
- Al terminar: año 1, primavera, día 1, `hora_inicio_h`, contador 0, En pausa a 1x (CA-09).
- Sin botón de cancelar durante la creación (pantallas, regla 7).
- Mientras se crea no hay pasos: fase, progreso y error van por el canal del estado (ADR-0010 D11).
- El hilo de simulación nunca llama al solver de GPU (ADR-0002 D7).
- Presupuesto de 60 s a 4 km (ADR-0009 D13); los días de asentamiento van en datos.

### Spike
Sin spike: no hay nada que medir para elegir. Los tiempos de generación son de SP de generación (ADR-0009) y el asentamiento se mide al implementarlo.

## Decisión
**Decidida por el usuario el 2026-12-03:** D1 a D4 con las recomendadas.

### D1. Un orquestador en `Simulation` con pasos en orden fijo
- `CreationOrchestrator` recibe la petición ya validada (semilla como texto y tamaño), el contenido cargado y la lista de pasos, y construye un **mundo nuevo**.
- El orden lo fija el código, no `data/` ni los mods: `validacion` → `generacion` → `asentamiento` → `campamento` → `fundadores` → entrega.
- Cada paso es una implementación de `ICreationStep` inyectada; los reales llegan con la épica de su sistema y los tests usan pasos falsos. El orquestador rechaza una lista incompleta o desordenada.
- `validacion` comprueba la petición y los parámetros de la creación. La validación general de `data/` y de los mods ya ocurrió al arrancar.

### D2. Cómo se escribe el estado inicial (decisión del usuario, 2026-12-03)
- **Construcción:** `generacion` y `asentamiento` forman el mundo. Cada dueño se inicia desde el mapa generado (ADR-0009) y desde el asentamiento del agua (ADR-0001 D12), como al importar un guardado: no son comandos.
- **Actos:** campamento, almacenamiento, existencias, fundadores y colocación se hacen con **comandos**, con el mismo registro, validación, manejadores y orden de ADR-0003.
- El orquestador ofrece **aplicar lo pendiente** sin dar un paso: aplica los comandos en orden de `CommandKey`, con el número de paso actual (0); no corre ninguna otra fase, no avanza el contador, la fecha ni el tiempo.
- Un paso de la creación puede pedirlo varias veces: emite, aplica, lee los resultados (ADR-0003 D5; por ejemplo, el identificador del fundador creado) y emite lo siguiente (su colocación).
- Si un manejador emite a su vez un comando, se aplica en una ronda posterior, dentro del mismo paso de la creación, hasta vaciar la cola. Un número máximo de rondas, constante técnica, convierte un bucle en fallo.
- **Cualquier comando rechazado es un fallo de la creación.**
- Al entregar la partida la cola está vacía. Los contadores de secuencia quedan avanzados y se guardan como siempre. El registro de órdenes del jugador queda vacío.
- Este punto de aplicación **solo existe durante la creación**; un test de arquitectura impide usarlo desde otro sitio.

### D3. Hilo (decisión del usuario, 2026-12-03)
- En el juego, la creación corre en un hilo de fondo con las reglas del hilo de simulación (ADR-0002): habla con el solver por la cola del agua, que atiende el hilo principal, y la pantalla sigue viva.
- En SimCli y en los tests corre en línea. Mismo resultado.
- El mundo no es visible para nadie hasta la entrega: no hay estado compartido mientras se construye.

### D4. Todo o nada (decisión del usuario, 2026-12-03)
- La partida anterior, si la había, se descarta **antes** de empezar, ya confirmado y, si se pidió, guardada (`partida/guardado`, regla 19). No conviven dos mundos en memoria.
- El resultado es uno de tres: **creada** (el mundo), **fallida** (fase, código estable de motivo y detalle) o **abortada** (cierre del juego).
- Un fallo o una excepción de un paso descarta el mundo a medias y deja Sin partida con el error publicado. No se reintenta ni se cambia la semilla.
- No hay cancelación del jugador. La señal de aborto solo sirve para cerrar el juego; se mira entre pasos y donde el paso pueda parar (ADR-0009 D12).

### D5. Fases, progreso y entrega
- Las cinco fases de D1 son IDs estables; la pantalla pone sus textos (pantallas, regla 7).
- Cada paso puede informar de su avance (hecho, total). El orquestador publica fase y avance, que dentro de una fase nunca retrocede, por `GameStatePublication` (ADR-0010 D11). La pantalla no muestra porcentaje.
- La entrega: tiempo En pausa a 1x, el mundo pasa al ejecutor, se pide la publicación completa (ADR-0010) y el estado pasa a En curso.

### D6. Determinismo
- Ningún paso consulta reloj, hilos ni azar global. El azar es el de ADR-0005, con la semilla de la petición.
- El asentamiento hace el número de días que diga `data/`, **nunca** los que quepan en un tiempo.
- Misma semilla, tamaño, datos y mods: los mismos comandos en el mismo orden y el mismo hash con el solver de CPU. Con el de GPU rige ADR-0001 D11.
- Los fundadores se crean y colocan en orden de índice (regla 8), lo que fija sus identificadores.

### D7. Semilla propuesta
- Se sortea solo en `src/Game`, al preparar la pantalla, con una fuente de azar inyectada que los tests sustituyen. A `Simulation` solo llega un texto.
- El alfabeto y la longitud de la propuesta, si son ajustables, van en `data/`; los fija la historia de la pantalla.

### Diagrama
```
Game: pantalla ─(texto, tamaño)─▶ CreationOrchestrator (hilo de fondo)
                                   validacion
                                   generacion ──────▶ dueños se inician desde el mapa
                                   asentamiento ────▶ cola del agua ─▶ hilo principal (solver)
                                   campamento ─▶ Emit ─▶ aplicar pendiente (paso 0)
                                   fundadores ─▶ Emit crear ─▶ aplicar ─▶ Emit colocar ─▶ aplicar
                                   entrega: En pausa 1x · publicación completa · En curso
        ◀── GameStatePublication (fase, avance, error)
```

### Interfaces
Internas de `Simulation`; nada es ModApi. Los nombres definitivos se fijan en la historia.

```csharp
internal enum CreationPhase { Validation, Generation, Settlement, Campsite, Founders }

internal interface ICreationStep
{
    CreationPhase Phase { get; }
    CreationStepResult Run(ICreationContext context);
}

internal interface ICreationContext
{
    CreationRequest Request { get; }
    CancellationToken Abort { get; }
    // Applies every pending command without advancing the step counter. False if any was rejected.
    bool ApplyPendingCommands();
    void ReportProgress(int done, int total);
}
```
Cada paso recibe por constructor su `ICommandSink` (ADR-0003 D10) y las interfaces de sus dueños.

### Pautas de implementación
- **Debe:** crearse la partida solo a través del orquestador, con los pasos en el orden de D1.
- **Debe:** campamento, existencias, fundadores y colocación escribirse con comandos.
- **Debe:** un comando rechazado o una excepción hacer fallar la creación entera.
- **Debe:** la cola estar vacía y el contador en 0 al entregar la partida.
- **No debe nunca:** aplicarse comandos fuera de la fase 1 salvo en la creación.
- **No debe nunca:** la creación usar `DateTime`, `Random` ni el reloj para decidir cuánto asienta.
- **No debe nunca:** entregarse ni publicarse un mundo a medio crear.
- **No debe nunca:** sortearse la semilla propuesta en `Simulation`.

## Alternativas consideradas
### Alternativa 1: interfaces de inicialización directas
- El orquestador llama a métodos de escritura de cada dueño, inyectados solo en los pasos. · Pros: sin tocar ADR-0003; más simple. · Contras: segundo camino de escritura con su propia validación; `colonos/transporte` tendría que ofrecer una colocación distinta de su comando; un mod no tendría el mismo camino. · Por qué no: duplica lo que los comandos ya hacen.

### Alternativa 2: dejar los comandos en cola hasta el primer paso
- Pros: ninguna regla nueva. · Contras: el valle se entrega sin campamento ni fundadores hasta reanudar; contradice las reglas 4 y 9 y «se ve a los fundadores». · Por qué no: no cumple la especificación.

### Alternativa 3: dar un paso real durante la creación
- Pros: usa la fase 1 tal cual. · Contras: correrían todas las fases y avanzaría el contador; CA-09 pide contador 0. · Por qué no: cambia el arranque.

### Alternativa 4: una nota en un ADR aprobado
- En ADR-0010, 0003 o 0002. · Pros: menos documentos. · Contras: una nota no debe cambiar cuándo se aplica un comando, y ninguno de los tres es dueño de la secuencia. · Por qué no: la decisión quedaría escondida.

## Consecuencias
### Positivas
- Un solo camino de escritura para jugador, sistemas, mods y creación.
- La secuencia se prueba con pasos falsos desde la Base; cada sistema enchufa el suyo.
- Fallar no deja restos.

### Negativas (costes aceptados)
- El sistema de comandos gana un segundo punto de aplicación, que hay que vigilar con un test.
- Si la creación falla, la partida anterior ya no está en memoria (sí en disco, si se guardó).
- Los dueños necesitan un comando para cada acto inicial.

## Riesgos
- **Un manejador supone que ya hubo un paso** (índices o fotos que se rellenan en otra fase) → cada paso real lleva un test del mundo entregado y del primer paso posterior.
- **El asentamiento con GPU desde el hilo de fondo se bloquea** → misma cola que en la partida; probar con ventana.
- **Alguien usa el punto de aplicación fuera de la creación** → test de arquitectura.

## Rendimiento
- CPU por tick: ninguno. Creación: unos 13 comandos de fundadores y campamento más sus colocaciones; despreciable frente a generar y asentar (ADR-0009 D13).
- Memoria: un solo mundo. Tamaño del guardado: sin cambio.

## Determinismo y mods
D6. Los mods de código no emiten durante la creación; su cargador es del vertical slice (ADR-0021 D12), y un fallo al iniciarse impide empezar (ADR-0021 D8).

## Migración
No hay código que migrar.

## Criterios de validación
1. Con pasos falsos: orden de las fases y entrega En pausa a 1x con contador 0 y cola vacía (CA-07, CA-09).
2. Dos creaciones iguales: misma secuencia de comandos y mismo hash.
3. Fallo forzado en cada fase y comando rechazado: Sin partida con error, sin mundo (CA-08).
4. Un comando que emite otro se aplica antes de entregar; un bucle falla.
5. Test de arquitectura: el punto de aplicación solo lo usa la creación; sin `DateTime` ni `Random` (CA-04).
6. Guardar nada más crear, cargar y dar N pasos: mismo hash que sin guardar.

## Propagaciones necesarias
Las aplica la sesión principal.

| Destino | Qué |
|---|---|
| `requisitos-tecnicos.md` | Al aprobar, TR-partida-002 pasa a `resuelto` (ADR-0024) |
| ADR-0003 | Nota posterior: «Durante la creación de la partida, y solo entonces, los comandos pendientes se aplican sin dar un paso (ADR-0024 D2). La regla de aplicación en la fase 1 no cambia para la partida en curso.» |
| `vision-general.md`, índices y manifiesto de control | Añadir ADR-0024 |
| `production/` (estado-de-la-partida) | Historias 004 y 005: ADR-0024; 004 gana el criterio de aplicar comandos sin avanzar el contador y revisa sus archivos |

## Revisión antes de escribir
Sin subagentes (regla de ahorro); las dos revisiones las hace esta sesión.
- **Godot y C#:** nada del motor en `Simulation`; `CancellationToken` es de la BCL.
- **Coherencia:** el único punto que toca una decisión aprobada es el segundo punto de aplicación (ADR-0003); se hace explícito y pide nota. NOT ASSESSED: que los comandos de campamento y fundadores de cada especificación admitan los datos que D2 supone.
- **Sincronía con las especificaciones:** sin nombres cambiados (`crear_colono_inicial`, `hora_inicio_h`, fases de pantallas regla 7).

## Decisión del usuario
**2026-12-03.** El usuario elige un ADR corto (y no una nota) y confirma D2, D3 y D4 con las recomendadas. Aprobado el 2026-12-03.

## Preguntas abiertas
Todas cerradas el 2026-12-03 con la recomendada.
1. Cerrada. D2, cómo se escribe el estado inicial. Recomendada (aplicada): con los comandos de siempre, aplicados sin pasar el tiempo; un rechazo hace fallar la creación. Alternativa: métodos directos de cada sistema.
2. Cerrada. D3, hilo. Recomendada (aplicada): en segundo plano, con la pantalla viva. Alternativa: en el hilo principal, repartida por fotogramas.
3. Cerrada. D4, partida anterior. Recomendada (aplicada): se descarta antes de crear la nueva. Alternativa: conservarla hasta que la nueva termine bien, con dos mundos en memoria.
