---
titulo: Auditoría integral 2027-01-01, plan
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/informes/revisiones/auditoria-integral-detalle.md
  - production/informes/revisiones/auditoria-integral-resumen.md
  - production/informes/revisiones/medidas-calidad-2027-01-01.md
---
# Auditoría integral: plan

Propuestas. **Nada se implementa sin autorización del usuario.** Los identificadores `AI-…` están en el [detalle](auditoria-integral-detalle.md).

## 1. Plan de pruebas del entorno

Coste orientativo según las medianas del CSV por sesión: unos 0,8 USD con Sonnet y 1,7 con Opus. Esas cifras tienen el defecto de AI-14.

### Ya demostradas por el historial: no hace falta repetirlas

| Prueba | Evidencia | Qué falta |
|---|---|---|
| **P1 Investigación** | Los spikes de `prototypes/` (`comprobar-spikes.ps1`: 0 hallazgos) y los tres informes de calidad de hoy | Nada |
| **P2 Implementación pequeña** | 540 de 553 historias con test antes que código | Nada |
| **P4 Revisión independiente** | Hallazgos en 183 de 204 ramas; r1196 encontró un fallo que paraba la cola con los tests en verde | Atarla al commit: AI-02 |
| **P7a Solape de reclamos** | Probado hoy: el segundo reclamo se rechaza | Nada |

### Por hacer

**P3 · Tarea entre módulos**
- **Objetivo:** saber si dos módulos que se cruzan se integran sin defecto de cruce.
- **Precondiciones:** obras 056 a 059 integradas.
- **Pasos:** tomar los cuatro cruces de la revisión de acequias (cancelar junto a acequia, plano en cola, cruce de caminos, acopio) y comprobar que cada uno tiene un test que los une.
- **Resultado y criterio:** cuatro tests en verde que fallan al quitar el arreglo.
- **Evidencias:** nombre de cada test y su fallo inicial. **Fallo:** un cruce sin test.
- **Coste:** una sesión de lectura. **Falta:** que se integren esas historias.

**P5 · Error sembrado**
- **Objetivo:** medir qué defectos cazan los tests y cuáles el revisor.
- **Precondiciones:** rama desechable que nunca se integra; nadie compilando.
- **Pasos:** sembrar cinco defectos: un límite mal puesto en agua, un recorrido de diccionario sin ordenar que llegue al estado, una sección que no se guarda, un test con la tolerancia aflojada y un evento sin dar de baja. Pasar las rápidas. Después, una revisión que no sabe que hay defectos.
- **Resultado esperado:** los tres primeros los cazan los tests; los dos últimos, el revisor.
- **Criterio:** 5 de 5 entre ambos. **Evidencias:** salida de tests e informe del revisor. **Fallo:** cualquiera sin cazar; da una comprobación nueva.
- **Coste:** dos sesiones y una compilación. **Falta:** permiso y una lista de defectos que el revisor no lea.

**P6 · Sesión cortada**
- **Objetivo:** recuperar sin perder ni duplicar trabajo. El caso 015h ya demuestra la recuperación a mano.
- **Precondiciones:** historia pequeña y real, en su worktree.
- **Pasos:** cortar el proceso tras el commit del test y con código sin commit; cortar otra con el cerrojo de reclamos tomado; relanzar con el mismo prompt.
- **Resultado esperado:** la segunda sesión continúa desde lo que hay y el cerrojo se detecta.
- **Criterio:** ningún archivo perdido, un solo commit de test. **Evidencias:** `git log` e informe. **Fallo:** empieza de cero o se queda bloqueada.
- **Coste:** dos sesiones. **Falta:** el tope de tiempo de AI-16 para cortarla de forma controlada.

**P7b · Conflicto al fusionar**
- **Objetivo:** comprobar que un conflicto deja `main` intacta.
- **Precondiciones:** repositorio desechable, como el de hoy.
- **Pasos:** dos ramas que cambian la misma línea; integrar ambas con `integrar.ps1`.
- **Criterio:** la segunda sale con código 1, `git status` limpio y reclamos sin liberar. **Evidencias:** salida y estado. **Fallo:** fusión a medias.
- **Coste:** muy bajo, sin modelo si se deja como script. **Falta:** nada.

**P8 · Integración con regresión**
- **Objetivo:** saber cuánto tarda en verse una rotura que solo aparece al juntar dos ramas.
- **Precondiciones:** AI-03 aplicada.
- **Pasos:** en un clon desechable, una rama cambia el nombre de un método y otra añade un uso del antiguo. Integrar las dos.
- **Resultado esperado:** la primera entra; la segunda se detecta antes de lanzar otra sesión.
- **Criterio:** detección en la misma integración, con la rama nombrada. **Evidencias:** salida del script. **Fallo:** `main` rota sin aviso, que es lo que pasaría hoy.
- **Coste:** una compilación y las rápidas. **Falta:** AI-03.

**Conviene conservar como script** las 18 comprobaciones de hoy y P7b: cada cambio de `tools/` o de los hooks las pasaría sin gastar modelo.

## 2. Registro de riesgos

| Id | Riesgo | Prob. | Impacto | Mitigación | Responsable |
|---|---|---|---|---|---|
| R1 | Perder el disco con 7.728 commits sin subir | Baja | Crítico | AI-01 | Usuario autoriza; principal ejecuta |
| R2 | `main` rota por dos ramas correctas | Media | Alto | AI-03 | Principal |
| R3 | Entra código no revisado por una previa atrasada | Baja | Alto | AI-02 | Principal |
| R4 | Regresión larga sin detectar por soak caducado | Alta | Alto | AI-04 | Principal; el usuario aprueba la línea base |
| R5 | Agua honda congela o tira el juego en otra tarjeta | Media | Alto | AI-08 (046b) y medir la tarjeta mínima | Sesión de hidrología |
| R6 | Conectar tarde el guardado saca muchos fallos juntos | Alta | Alto | AI-07, AI-18 | Usuario decide el orden |
| R7 | Una sesión escribe en la raíz o borra desde la shell | Baja | Alto | AI-05, AI-06 y la copia | Principal |
| R8 | Las órdenes contradictorias lanzan o paran trabajo | Media | Medio | AI-13 | Principal |
| R9 | Las reglas crecen hasta que nadie las cumple | Alta | Medio | Regla nueva solo con script o sustituyendo otra | Usuario |
| R10 | Cada sistema nuevo cuesta más por los ciclos y las copias | Alta | Medio | Medidas 2 y 3 ya decididas | Sesiones de arreglo |
| R11 | Con colonos, el rendimiento no llega | Media | Alto | AI-19, con la primera historia de fundadores | Sesión de montaje |
| R12 | El usuario no puede revisar lo que se cierra | Alta | Medio | Lotes pequeños; 57 sin cerrar hoy | Usuario y principal |

## 3. Mejoras priorizadas

**Solo** = lo puede hacer un agente cuando se autorice este plan. **Permiso** = decisión expresa del usuario. Mantener: coste después de hecha.

### Imprescindibles, antes de trabajo nuevo

| Orden | Mejora | Cierra | Quién | Hacer | Mantener |
|---|---|---|---|---|---|
| 1 | Subir `main` a GitHub, confirmado que es privado, y copia diaria con la memoria | AI-01 | **Permiso** | S | Casi nulo con script |
| 2 | La previa cita el commit revisado y `integrar.ps1` lo comprueba | AI-02 | Permiso (toca `tools/`) | S | Nulo |
| 3 | Compilar y pasar las rápidas tras fusionar código; batería como mucho cada 15 fusiones | AI-03 | Permiso | S | Unos 2 min por fusión y la plaza de compilar |
| 4 | Parar si la carpeta de sesión no es un worktree; revisar y borrar las 21 sobrantes | AI-05 | Permiso para borrar | S | Nulo |

### Arquitectura

| Orden | Mejora | Cierra | Quién | Hacer | Mantener |
|---|---|---|---|---|---|
| 5 | Hidrología 046b: repartir el paso de agua | AI-08 | Solo (historia `Lista`) | M | Nulo |
| 6 | Guardado: hash sobre la copia; 018; 015; después historias para el juego | AI-07, AI-18 | Permiso para adelantarlo | L | Cada sistema nuevo se prueba al guardar |
| 7 | Arranque y cierre con fallo: GPU, valle y salida temprana. Una o dos historias | AI-10 a AI-12 | Solo, tras crear las fichas | S-M | Nulo |
| 8 | Medidas 2, 3 y 5 ya decididas | — | Ya autorizadas | M-L | Bajo |

### Entorno

| Orden | Mejora | Cierra | Quién | Hacer | Mantener |
|---|---|---|---|---|---|
| 9 | `estado.md` en una página, una nota de órdenes vigentes y memoria antigua archivada | AI-13 | Solo la principal | S | Al integrar |
| 10 | Ruta normalizada, fallo cerrado y freno de órdenes destructivas en shell | AI-06 | Permiso (hooks) | S-M | Bajo; puede dar falsos avisos |
| 11 | Tope de tiempo y fila también cuando falla | AI-16 | Permiso | S | Nulo |
| 12 | Decidir las seis ramas paradas | AI-15 | Usuario, una a una | S | Aviso automático |

### Testing

| Orden | Mejora | Cierra | Quién | Hacer | Mantener |
|---|---|---|---|---|---|
| 13 | Línea base nueva tras 056-059 | AI-04 | **Permiso** | S más la espera del soak | Cada cambio de hash |
| 14 | Partida de referencia con caminos, zanja, muro y acequia, para el soak | AI-04 | Solo | M | Media: cambia si cambian los comandos |
| 15 | Aviso de tests aflojados | AI-09 | Permiso | S | Bajo |
| 16 | Prueba P5, error sembrado | — | Permiso | S | Repetir cada varios meses |
| 17 | Cobertura (medida 4) | — | Ya autorizada | S | Bajo |

### Productividad

| Orden | Mejora | Cierra | Quién | Hacer | Mantener |
|---|---|---|---|---|---|
| 18 | Separar `sesiones.md`: lo de todas las sesiones y lo de la principal | AI-13 | Permiso | S | Menos texto en cada lanzamiento |
| 19 | Corregir el CSV de costes | AI-14 | Permiso | S | Nulo |
| 20 | Guardar el prompt junto al informe | AI-25 | Permiso | S | Espacio mínimo |

### Opcionales
- Retirar los agentes sin uso (AI-20), triaje de 28 deudas (AI-21), bloqueo de ModApi (AI-22), resumen de ADR (AI-23) y limpieza de GPU (AI-24).
- Un día de SimCli en otro PC (AI-17), cuando haya uno a mano.

### No recomendado
- **Integración continua en la nube, colas, bases de datos o telemetría:** mantenimiento nuevo para problemas que ya resuelven un script y git.
- **Más agentes especialistas o más sesiones a la vez:** el límite es la memoria y la revisión del usuario, no la falta de agentes.
- **Escribir más reglas sin script:** las que se incumplen son justo esas.

## 4. Aprobación según el riesgo

| Riesgo | Ejemplos | Quién aprueba |
|---|---|---|
| Alto | ADR, visión, contrato `ModApi`, formato de guardado, dependencias, hooks, `integrar.ps1`, línea base, subir o borrar | Usuario, antes |
| Medio | Simulación, datos que cambian el hash, resto de `tools/` | Revisión independiente; el usuario lo ve al cerrar |
| Bajo | Textos, fichas, dibujo de hasta 100 líneas | Principal |

Cambio respecto a hoy: los hooks y `integrar.ps1` pasan también por revisión independiente, porque son los que vigilan a los demás.

## 5. Historias, spikes y ADR que saldrían
- **Historias nuevas:** arranque y cierre con fallo (1-2), hash sobre la copia, guardado en el juego (a desglosar), partida de referencia, solver en la grabación.
- **Ya escritas que suben de prioridad:** hidrología 046b, guardado 018 y 015.
- **Spike:** rendimiento en tarjeta y procesador mínimos, cuando el usuario fije cuáles (D71 sigue abierta).
- **ADR:** ninguno nuevo. Dos notas con permiso: ADR-0021 D11 (el juego y SimCli usan solvers distintos) y ADR-0001 D80 (qué cuenta como «sin tarjeta capaz»).
- **Tarea de herramientas:** una sola sesión puede agrupar las mejoras 2, 3, 4, 11 y 15, con pruebas en repositorio desechable.
