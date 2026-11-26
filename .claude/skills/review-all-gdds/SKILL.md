---
name: review-all-gdds
description: "Revisión cruzada de todas las especificaciones: contradicciones entre sistemas, referencias rotas, parámetros con dos dueños, rangos de fórmulas incompatibles, estrategias dominantes, economía, carga de atención y deriva de pilares. Se ejecuta antes de la arquitectura."
argument-hint: "[full | consistencia | diseno | desde-la-ultima]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, AskUserQuestion, Agent, Bash(git log *)
model: opus
---

# Review All GDDs (revisión cruzada de especificaciones)

`/design-review` revisa una especificación por dentro. Esta skill revisa las **relaciones** entre todas: lo que solo se ve con todos los sistemas a la vez.

Cuándo ejecutarla:
- Cuando todas las especificaciones del MVP han pasado `/design-review`.
- Tras una revisión importante de una especificación.
- Antes de `/create-architecture` (§15a): una arquitectura sobre especificaciones incoherentes hereda sus incoherencias.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/docs.md` antes de empezar.
- **No decides qué especificación tiene razón.** Señalas la contradicción y las opciones; decide el usuario.
- No editas especificaciones. Para las aprobadas, el camino es `/propagate-design-change`; para los borradores, `/design-system retrofit` o editarlas con el usuario.
- Antes de escribir el informe: "¿Puedo escribir…?".
- Cada problema cita la especificación, la sección y el texto exactos. Nada de avisos vagos.

## Modos
- `full` (por defecto): consistencia y diseño.
- `consistencia`: solo la fase 2.
- `diseno`: solo la fase 3.
- `desde-la-ultima`: solo las especificaciones cambiadas desde la última revisión cruzada, más sus dependencias.

## Fase 1: Cargar
1. **Denominador:** Glob `docs/10-sistemas/**/especificacion.md`. Cuenta N. Con menos de 2: "La revisión cruzada necesita al menos 2 especificaciones." Para.
2. **Manifiesto:** Grep `^## Resumen` con 5 líneas de contexto en todas, más la cabecera (`estado:`). Muéstralo: subsistema, estado y resumen. Que falte el Resumen no saca a un sistema de la revisión.
3. **`desde-la-ultima`:** la revisión anterior es el `docs/10-sistemas/revision-cruzada-*.md` más reciente (por nombre: las fechas van en formato ISO). Con `git log --since=<su fecha> --name-only -- docs/10-sistemas` saca las especificaciones cambiadas, y añade las que nombran en Dependencias. Sin revisión anterior: modo `full`.
4. **Visión:** `docs/00-vision/descripcion-del-juego.md`, `pilares.md` (pilares y antipilares) y `docs/10-sistemas/mapa-de-sistemas.md`. Lee por secciones.
5. **Por especificación**, solo las secciones que usa esta revisión: Dependencias, Diseño detallado, Fórmulas, Parámetros, Fantasía del jugador, Referencias cruzadas; y su `pruebas.md`. Si una especificación no tiene ninguna de esas secciones, léela entera: no está estructurada, no está vacía.
6. **Datos:** índice de los archivos de `data/` y sus claves, para saber de quién es cada parámetro.

Informa: "Cargadas N especificaciones de M subsistemas. Pilares: … Antipilares: …"

## Ejecución en paralelo
Las fases 2 y 3 son independientes. Si existen los agentes, lánzalos **a la vez**: la fase 2 con `systems-designer` y la fase 3 con `creative-director`. Si la economía pesa, añade `economy-designer` para el apartado de economía de la fase 3. A cada uno pásale **el contenido** de las secciones que necesita (no rutas, porque no ve lo que has cargado), los pilares y su lista de comprobaciones de `references/comprobaciones.md`. Que no escriban archivos.
Si no existen los agentes, haz tú las dos fases.
Un agente que no devuelve informe deja su fase en NOT ASSESSED, no limpia.

## Fases 2, 3 y 4
Las comprobaciones están en `references/comprobaciones.md`: consistencia (2a-2g), diseño en conjunto (3a-3h) y recorrido de escenarios entre sistemas (4). La fase 4 la haces tú, con los resultados de las otras dos.

## Fase 5: Informe
```
## Revisión cruzada de especificaciones
Fecha · Especificaciones revisadas: N de M · No leídas o vacías: [lista o ninguna]
Modo: [full / solo consistencia — diseño no ejecutado / solo diseño — consistencia no ejecutada]
Agentes: [lista o ninguno]
### Consistencia
#### Bloqueos (resolver antes de la arquitectura)
#### Avisos
### Diseño en conjunto
#### Bloqueos
#### Avisos
### Escenarios entre sistemas
Escenarios recorridos: N (lista)
#### Bloqueos / Avisos / Info
### Especificaciones que hay que revisar
| Especificación | Estado | Motivo | Tipo | Prioridad | Camino (/propagate-design-change si está aprobada) |
### Verdict: [PASS / NOT ASSESSED / CONCERNS / FAIL]
### Si NOT ASSESSED: qué no se pudo revisar y por qué
### Si FAIL: qué tiene que cambiar y dónde
```
- **PASS**: sin bloqueos ni avisos.
- **CONCERNS**: avisos, sin bloqueos.
- **FAIL**: algún bloqueo.
- **NOT ASSESSED**: menos de 2 especificaciones legibles, una fase que debía ejecutarse y no se ejecutó, pilares sin definir (no se puede medir la deriva), o una especificación vacía o ilegible. Va por delante de PASS y por detrás de CONCERNS y FAIL. Un modo parcial elegido por el usuario no es NOT ASSESSED: se etiqueta, por ejemplo "PASS (solo consistencia)".

## Fase 6: Escribir
Pregunta: "¿Puedo escribir `docs/10-sistemas/revision-cruzada-<AAAA-MM-DD>.md`?" (fecha en formato ISO, para que el modo `desde-la-ultima` encuentre la última). Cabecera con `estado: borrador`, `sistema: transversal`.

## Fase 7: Siguiente paso (AskUserQuestion)
Solo las opciones que apliquen:
- Arreglo rápido de un aviso en una especificación en borrador (con el usuario).
- `/propagate-design-change <ruta>` por cada especificación aprobada que haya que revisar.
- `/design-review <ruta>` por cada borrador señalado.
- `/design-system <siguiente del orden>`.
- `/create-architecture` (solo con PASS o CONCERNS en modo `full`).
- Parar.
