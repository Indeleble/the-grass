# Revisión previa: sesion/r439-spikes-destino

Revisor: r442-previa-r439 (Opus, solo lectura) · Fecha: 2026-12-20 · Alcance: `git diff 878e4985..dd6ca849` (3 commits propios; el merge de r437 queda fuera, ya revisado).
Repaso: r444-repaso-r439 (Opus, solo lectura) · 2026-12-20 · Alcance: `git diff c90f11b4..76eb3f07` (commits acea11e6, 319d4fc7, 76eb3f07).

## Filtro sin modelo (repaso, en el worktree de r439 a 76eb3f07, árbol limpio)
- `tools/comprobar-spikes.ps1`: 0 hallazgos. `tools/validar-docs.ps1`: 1061 archivos, 0 errores, 0 avisos. `tools/comprobar-epicas.ps1`: sin desfases.
- `production/epics/hidrologia.md`: cabecera intacta; `## Pendiente` (l. 131) es la única sección con ese nombre y va entre «Criterios que estaban sin historia» y «Dependencias».

## Hallazgos de la previa: estado tras el repaso (leídas las fuentes)
- **M1 · cerrado.** M6 en `spike-remedio-agua.md` → HP1 en `hidrologia.md:136`. Recoge la decisión de ADR-0001 l. 336 (repartidas en 1 y 3 h frente a la 2D de 2 m, se revisan al medirlas con el remedio) y las Pendientes 2 y 3 del spike. M7 da como D las 1 y 4, con motivo.
- **M2 · cerrado.** W11 → HP2 y W12 → HP3. Dicen lo mismo que ADR-0013 D4 «Riesgo aceptado» (l. 141: grava −8-9 %, arena −4 %, limo −1 %) y D5 «Pendiente, no bloquea» (l. 150: 0,032 y 0,026, causa probable el redondeo en múltiplos de 4.096 f, confirmarla y medir dentro del cubo, D12).
- **M3 · cerrado.** OH12 existe (`obras-hidraulicas.md`, última fila) y copia ADR-0020 «Riesgos» l. 330: +20 % (12 min frente a 10), aceptado como dato para el MVP, se revalida con el núcleo real, mitigación sin medir. Disparador: «primera historia de acequias con el núcleo real». K6 (S-7b) y C9 (S-7c) apuntan a ella.
- **m1 · cerrado.** X4 y K4 se repiten en «Preguntas abiertas» de su ficha. X4 atribuye ya la recomendación al spike (l. 140) y dice que la nota de ADR-0020 solo da la medida. OH3 lleva la misma marca.
- **m2 · cerrado.** T8 tiene ahora el estado `[PREGUNTA]`, aplazada por el usuario (pregunta abierta 3 de la especificación de tiempo), y ya no figura como D.
- **m3 · cerrado.** Las tres marcadas como decididas tienen respaldo:
  - S-7b, pregunta 1: ADR-0020 l. 403 «Cerrada: criterio ≤ 10 %».
  - S-7b, pregunta 2 (TF): l. 404 junto con la nota de aprobación l. 399, «confirma las recomendadas de las preguntas 2 a 11».
  - S-7d (X3): nota l. 423, «la medida se repite en la historia».
  - SP-7b (W10): ADR-0001 l. 323, R de 3 a 8 el 2026-12-01.
- **m4 · cerrado.** Ninguna Pendiente de S-7b, S-7c, S-7d y S-7g queda sin fila:
  - S-7b: 1-2 → K4, 4 → K6, 3, 5 y 6 → K7 (D).
  - S-7c: 2 → C7, 3 → C10, 4 → C9, 1 y 5 → C11 (D).
  - S-7d: 1-2 → X6, 3-4 → X7 (D).
  - S-7g: 2-3 → M6, 1 y 4 → M7 (D).

  Todas las D llevan «motivo:». C10 → OH2: ADR-0020 D2 l. 110 y 114; se amplió OH2. X6 → OH3: criterio 1, l. 366; se amplió OH3.
- **OH2, OH3 y OH9 coherentes.**
  - OH2 añade C10 y el radio de OH8.
  - OH3 junta K1, K2, K4, X1, X3, X4, X6 y C6, con los criterios 1 y 5 (l. 366, 370) y la pregunta 2.
  - OH9 ya no dice que la ficha siga con `[PREGUNTA]`, y su texto copia D2 l. 111.
  - La columna «Spike (Destino)» cita ids que existen.
- **Índice: las 9 filas «Destino completo: sí» son ciertas.** duracion-del-dia, guarda-pausa-auto, humedad-acuifero-b, coste-canales, acequias-libres, nucleo-canales, estabilidad-agua, remedio-agua y mods:
  - comprobar-spikes no da celdas vacías;
  - la única `[PREGUNTA]` (T8) es un estado permitido por `spikes.md` regla 1;
  - las columnas Destino nuevas (HP1-HP3, OH5, OH7) coinciden con las filas.
- **Desvío declarado: cierto y bien dicho.**
  - `spike-esquina-canales.md` (S-7) y `spike-compuerta.md` (S-7e) siguen sin `## Destino`, y en el índice siguen con «no».
  - El párrafo de `## Pendiente` y el disparador de `obras-hidraulicas.md` piden Destino solo para esas dos y nombran las cinco que ya lo tienen.
  - OH5, OH7 y OH10 las siguen marcando «sin `## Destino`». OH1 no lo marca para S-7, pero el párrafo de cabecera lo dice: no es un hallazgo.

## Hallazgo nuevo

### m5 · menor · `prototypes/indice.md:55` (fila `spike-mapa-visto-desde-arriba`)
- **Defecto:** la celda Destino dice «La carpeta no tiene README ni INFORME» y la columna Informe dice «—». La propia rama creó `prototypes/spike-mapa-visto-desde-arriba/README.md` (commit 42e82fda) y editó este índice en 76eb3f07 sin corregir la fila.
- **Escenario:** quien lea el índice, o `/repartir`, cree que la carpeta no tiene documentación y pide un README que ya existe.
- **Arreglo:** quitar esa frase y poner `[README](spike-mapa-visto-desde-arriba/README.md)` en la columna Informe.
- **Cerrado (repaso r446-repaso3-r439, 2026-12-20, rama a b146afcc):**
  - `b146afcc` solo cambia la l. 55 de `prototypes/indice.md` (1+/1−).
  - La fila dice «Carpeta con README» y enlaza `[README](spike-mapa-visto-desde-arriba/README.md)`; el archivo existe en la rama.
  - Grep en `prototypes/indice.md`: ninguna otra línea dice «sin README» o «no tiene README» de esa carpeta.
  - Filtro sin modelo en el worktree de r439 (árbol limpio): `validar-docs.ps1` da 1061 archivos, 0 errores y 0 avisos; `comprobar-spikes.ps1` da 0 hallazgos.

## Para la principal (fuera de la rama)
- Al integrar, comprobar que ninguna otra rama ha tocado `prototypes/indice.md`: esta lo reescribe en 9 filas.
- S-7 y S-7e siguen sin `## Destino`. Hay que hacerlo antes de reactivar `obras-hidraulicas`, como dice el disparador de la épica.

Veredicto: APROBADA
Hallazgos abiertos: 0
