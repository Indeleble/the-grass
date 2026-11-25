# Impacto del cambio de diseño — partida/tiempo, octava revisión

Origen: `docs/10-sistemas/partida/tiempo/especificacion.md` (borrador) · 2026-11-25 · Cambio sin commit, frente a `cceb993` (la séptima revisión ya se propagó en `impacto-2026-11-25-partida-tiempo-revision-7.md`).

## Resumen del cambio
Secciones cambiadas:
- **Regla 12:**
  - la fase 2 corre en un orden fijo que declaran las especificaciones de los sistemas, y el último proceso es el rescate por paso de caminos;
  - el reintento diario del rescate va en la fase 3;
  - clima cambia de estación y de año en la fase 5, a la vez que la fecha, así que deja de ser un paso diario interno;
  - cada proceso escribe solo el estado que su especificación declara;
  - todo comando emitido en el paso k se aplica en el paso k + 1;
  - el guardado lleva la cola entera de comandos pendientes.
- **Regla 8:** el aviso de orden rechazada es informativo, no pausa y agrupa las rechazadas en el mismo paso.
- **Regla 9 y caso 20:** la guarda bloquea solo las acciones de teclado que reanudan.
- **Regla 11:** la latencia se compara de forma exacta. Límites que se derivan: con las franjas propuestas, el día no pasa de unos 796 s y `paso_mundo_s` tiene que ser menor de unos 199 s.
- **Parámetros:** `paso_real_max_s` pasa a 0,5–2.
- **Interfaz:** precisión del reloj. A 1x, de 10 en 10 minutos; a 5x, la hora entera; a 50x, el día y la estación. El texto cambia como mucho 2 veces por segundo.
- **Caso 5, F1 y F2:** erratas corregidas.

## Qué queda afectado
Se revisaron los 22 archivos que citan `partida/tiempo`. Están afectados 4, los 4 por referencia explícita. No hay ADRs, requisitos técnicos, `data/`, historias ni tests de producción.

| Documento | Estado | Qué suponía | Qué dice ahora tiempo | Resolución |
|---|---|---|---|---|
| `logistica/caminos` (borrador) | 🔴 Probablemente obsoleto | L132: rescate «en cada tick» y reintento «al empezar cada día»; L239: el rescate, en la fase 3 | Rescate por paso como último proceso de la fase 2; reintento en la fase 3, al cerrar el día | **Aplicado** en L132, L135, L195, L239 y L417; «tick» pasa a «paso» |
| `agua/hidrologia` (borrador) | ⚠️ Revisar | F0 L142: procesos por paso sin fase | La fase 2 tiene un orden declarado; los cambios del paso diario se ven en k + 1 | **Aplicado:** se añade un párrafo bajo F0 (extracciones, agua superficial, instantánea; la tormenta se suma al cerrar el día y el agua la mueve desde el paso siguiente). L313 dice ahora «ocho revisiones» |
| `interfaz/herramientas-de-trazado` (borrador) | ⚠️ Revisar | L198: «Un aviso lo nombra» | El aviso es informativo y agrupado | **Aplicado** en L198 |
| `interfaz/camara-y-controles` (aprobada) | 🔴 Probablemente obsoleto (el texto redactado en la séptima) | El texto de la séptima, «ni Intro o Espacio sobre un botón con foco», choca con su L369 (con un control con foco, las teclas de acción van al juego) y con su L482 | Ninguna acción de teclado que reanude actúa durante la guarda; las demás teclas funcionan | **Pendiente de aplicar en modo admin**, con el texto de abajo |

Sin efecto:
- la descripción del juego;
- el prototipo D18;
- `interfaz/ciclo-de-luz`, cuyo contrato no cambia;
- `mapa-de-sistemas.md`;
- `agua/hidrologia/pruebas.md`: CA-32 sigue valiendo con clima en la fase 5;
- los informes anteriores.

## Decisiones del usuario (2026-11-25, octava revisión)
- Clima cambia de estación en la fase 5.
- Reloj: de 10 en 10 minutos a 1x, con un máximo de 2 cambios por segundo; a 50x, solo el día y la estación.
- El rescate por paso es el último proceso de la fase 2.
- La orden rechazada da un aviso informativo, que no pausa.
- Se aplican los retoques en los tres borradores.

## Cambio redactado para `interfaz/camara-y-controles` (aprobada; aplicar en modo admin)

Sustituye al texto nuevo de la fila Global (L163) que redactó el informe de la séptima revisión. Las filas Selección (L165) y Herramientas (L166) de ese informe siguen valiendo.

**Regla 19, tabla de asignación, fila Global (1), L163.**

Texto antiguo (el actual del documento):
> 1 2 3: velocidades (las define `partida/tiempo`; en pausa reanudan a esa velocidad; tras una pausa automática, Espacio y 1 2 3 no reanudan durante la guarda de `partida/tiempo`, regla 9) · C: herramienta de caminos · T: herramienta de terreno · L: capas · Tab y Mayús+Tab: llevar la vista al siguiente aviso de la colonia ·

Texto nuevo:
> 1 2 3: velocidades (las define `partida/tiempo`; en pausa reanudan a esa velocidad; tras una pausa automática, durante la guarda de `partida/tiempo`, regla 9, ninguna acción de teclado que reanude actúa: ni Espacio, ni 1 2 3, ni la activación por teclado de un botón de pausa o de velocidad; solo reanuda un clic de puntero. Las demás teclas funcionan) · C: herramienta de caminos · T: herramienta de terreno · L: capas · Tab y Mayús+Tab: llevar la vista al siguiente aviso de la colonia · Ctrl+Tab: llevar la vista al aviso que causó la pausa automática (si fueron varios, los recorre solo a ellos; `partida/tiempo`, requisitos de interfaz) ·

Antes de aplicarlo hay que resolver un choque que señaló el ux-designer en la octava revisión. La fila Selección (L165, Supr: cancelar un encargo o un camino sin terminar) y la nueva rama de Supr (retirar un plano en cola) comparten nivel y tecla. Con la herramienta Editar activa (nivel 4), Supr borra un nodo y tapa esa rama. Hay que declararlas como una sola acción con dos ramas, según lo que esté seleccionado, y decidir qué hace Supr sobre un plano en cola con Editar activa.

## Siguiente paso
- Aplicar en modo admin el texto de arriba y las filas L165 y L166 del informe de la séptima.
- `/indexar-docs`.
- Novena revisión de `partida/tiempo` en una sesión nueva.

Verdict: **COMPLETE**
