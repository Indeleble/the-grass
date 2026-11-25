# Impacto del cambio de diseño — partida/tiempo, séptima revisión

Origen: `docs/10-sistemas/partida/tiempo/especificacion.md` (borrador) · 2026-11-25 · Cambio sin commit, frente a `cceb993`.

## Resumen del cambio
Secciones cambiadas:
- **Regla 12:** el paso tiene seis fases.
  1. Órdenes y comandos.
  2. Procesos por paso, con la fecha del inicio del paso.
  3. Anuncio y pasos diarios internos, en orden fijo (hidrología → caminos → clima). Cada uno escribe solo lo suyo.
  4. Suscriptores externos (mods): solo leen; sus comandos se aplican en k + 1, ordenados por identificador.
  5. Avanza el reloj.
  6. Avisos.
  
  El anuncio lleva además los días naturales del día.
- **Regla 8:** la orden que deja de ser válida se rechaza al aplicarse, entra en el registro como «rechazada» y da un aviso. Retirar quita solo esa orden. Una orden dada justo antes de pausar también queda en cola. La cola solo contiene órdenes del jugador.
- **Regla 9:** la guarda bloquea todo el teclado, incluidos Intro y Espacio sobre un botón con foco. El texto de la guarda se ve `aviso_guarda_visible_s`. Un aviso en enfriamiento que coincide con una pausa no lleva la marca de que no ha pausado.
- **Regla 10:** el registro guarda el resultado de cada orden; el orden entre orígenes es fijo; el azar de los mods llega por ModApi.
- **Regla 11:** latencia acotada (`paso_real_max_s`); la velocidad real no se muestra en pausa.
- **Requisitos visuales:** el sol, la luz, el filtro y la luz fija pasan a `interfaz/ciclo-de-luz`. Tiempo conserva el contrato.
- **Interfaz:** lista de la cola, orden rechazada, pantallas de Detenido y de datos no válidos, precisión del reloj y jerarquía de información.
- **Parámetros:** salen 4 de luz; entran `paso_real_max_s` y `aviso_guarda_visible_s`.

## Qué queda afectado
Se revisaron los 18 documentos que citan `partida/tiempo` fuera de su carpeta. Están afectados 5: 4 por referencia explícita y 1 por texto. No hay ADRs, requisitos técnicos, `data/`, historias ni tests de producción.

| Documento | Estado | Qué suponía | Qué dice ahora tiempo | Resolución |
|---|---|---|---|---|
| `interfaz/camara-y-controles` (aprobada) | 🔴 Probablemente obsoleto | L163: la guarda solo bloquea Espacio y 1 2 3; no hay tecla para el aviso causante ni para retirar | Regla 9: todo el teclado; interfaz: acción propia del indicador; regla 8: retirar | **Pendiente de aplicar en modo admin**, con el texto de abajo |
| `interfaz/herramientas-de-trazado` (borrador) | ⚠️ Revisar | L193 «tick»; L195 retirar sin teclas; sin regla para la orden rechazada; L166 de cámara: Ctrl+Mayús+Z cancela con diálogo | Regla 8 | **Aplicado:** Supr y Ctrl+Mayús+Z retiran; el plano rechazado vuelve a estar sin confirmar, con su motivo y un aviso; «tick» pasa a «paso» |
| `logistica/caminos` (borrador) | ⚠️ Revisar | L233–234 y L415: procesos diarios «al cambiar el día» | Regla 12, fase 3, después de hidrología | **Aplicado:** nota bajo Cadencias y fila de Dependencias |
| `agua/hidrologia` (borrador) | ✅ Sigue valiendo, con retoques | F0 L133: «se engancha al anuncio y usa la fecha del anuncio, no la actual» | Fase 3, antes de caminos | **Aplicado:** F0 y L313 |
| `mapa-de-sistemas.md` (borrador) | ⚠️ Revisar | 47 subsistemas | Nace `interfaz/ciclo-de-luz` | **Aplicado:** fila 48 y recuentos |

Sin efecto: la descripción, el prototipo de D18, `revision-alcance-2026-11-21.md`, los informes de impacto anteriores y `agua/hidrologia/pruebas.md`.

## Decisiones del usuario (2026-11-25)
- Tecla para llevar la vista al aviso que causó la pausa automática: **Ctrl+Tab**.
- Retirar con teclado: **Supr** sobre el plano en cola seleccionado, sin diálogo; **Ctrl+Mayús+Z** retira el último plano confirmado si está en cola y, si ya se aplicó, abre el diálogo de cancelar.
- Plano de una orden rechazada al aplicarse: **vuelve a estar sin confirmar**, con el problema y el motivo marcados.
- Retoques en los borradores: aplicarlos.

## Cambio redactado para `interfaz/camara-y-controles` (aprobada; aplicar en modo admin)

**Regla 19, tabla de asignación, fila Global (1), L163.**

Texto antiguo:
> 1 2 3: velocidades (las define `partida/tiempo`; en pausa reanudan a esa velocidad; tras una pausa automática, Espacio y 1 2 3 no reanudan durante la guarda de `partida/tiempo`, regla 9) · C: herramienta de caminos · T: herramienta de terreno · L: capas · Tab y Mayús+Tab: llevar la vista al siguiente aviso de la colonia ·

Texto nuevo:
> 1 2 3: velocidades (las define `partida/tiempo`; en pausa reanudan a esa velocidad; tras una pausa automática, ninguna tecla reanuda durante la guarda de `partida/tiempo`, regla 9: ni Espacio, ni 1 2 3, ni Intro o Espacio sobre un botón con foco; solo un clic de puntero) · C: herramienta de caminos · T: herramienta de terreno · L: capas · Tab y Mayús+Tab: llevar la vista al siguiente aviso de la colonia · Ctrl+Tab: llevar la vista al aviso que causó la pausa automática (si fueron varios, los recorre solo a ellos; `partida/tiempo`, requisitos de interfaz) ·

**Fila Selección (3), L165.**

Texto antiguo:
> · Supr (encargo o camino sin terminar seleccionado): abrir el diálogo de cancelarlo ·

Texto nuevo:
> · Supr (encargo o camino sin terminar seleccionado): abrir el diálogo de cancelarlo; (plano en cola seleccionado, en pausa): retirar su orden, sin diálogo (`interfaz/herramientas-de-trazado`, regla 8) ·

**Fila Herramientas, común (3), L166.**

Texto antiguo:
> · Ctrl+Mayús+Z: cancelar el último plano confirmado (con diálogo) ·

Texto nuevo:
> · Ctrl+Mayús+Z: sobre el último plano confirmado, retirarlo si está en cola (sin diálogo) o cancelarlo si ya se aplicó (con diálogo) ·

También en la tabla de Parámetros (→ `data/`) de la asignación, si repite estas filas: añadir Ctrl+Tab en Global y las dos variantes de Supr y Ctrl+Mayús+Z. Antes de aplicarlo, comprobar que Ctrl+Tab no choca con la regla 16 (conflictos de mods y niveles); en `docs/` no se usa en ningún otro sitio (Grep del 2026-11-25).

## Siguiente paso
- Aplicar el texto de arriba en una sesión en modo admin.
- `/indexar-docs`.
- Octava revisión de `partida/tiempo` en una sesión nueva.
- `/design-system interfaz/ciclo-de-luz`.

Verdict: **COMPLETE**
