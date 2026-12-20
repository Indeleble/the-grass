# Revisión previa: sesion/r439-spikes-destino

Revisor: r442-previa-r439 (Opus, solo lectura) · Fecha: 2026-12-20 · Alcance: `git diff 878e4985..dd6ca849` (3 commits propios; el merge de r437 queda fuera, ya revisado).

## Filtro sin modelo
- `tools/comprobar-spikes.ps1` sobre la rama: 0 hallazgos. `tools/validar-docs.ps1`: 1061 archivos, 0 errores, 0 avisos.
- Las 7 fichas de `docs/30-investigacion/` tocadas siguen en `estado: borrador` (línea 4 de cada una). Sin código: no aplica `comprobar-premisas.ps1`.

## Qué se comprobó leyendo las fuentes
- **Filas contra su fuente (26 muestreadas):** ADR-0020 D1 «Estado y hash» (l. 100), D2 (l. 102, 111, 114), D3 (l. 120-125), D4 (l. 130-137), «Alternativas» (l. 270-296), «Riesgos» (l. 329-338), criterios 1 y 5 (l. 366, 370), notas S-7d (l. 418-424) y S-7f/S-7g (l. 442-447); ADR-0001 notas 2026-12-01 (R 3→8, l. 323), 2026-12-04 (l. 329-336) y 2026-12-12 (0,7, l. 341); ADR-0013 D2 (l. 120-126), D4 (l. 140-141), D5 (l. 146-150), D6 (l. 155), D8 (l. 164); ADR-0021 D3 (l. 120), D8 (l. 224), D10 (l. 258), D11 (l. 270), D13 (l. 291); `partida/tiempo/especificacion.md` reglas 2, 6, 7, 9 (l. 57, 83-88, 100-112) y pregunta 3 (l. 538); `core.jsonc` (`read_delay_steps` 8, `cfl_surface_factor` 0.7, `diffusion_theta` 0.9); TR-agua-024. Todas dicen lo que la fila afirma.
- **Fichas abiertas (9):** registro-de-contenido 015 y 017 (Lista), bucle-y-hash 018, 019 (Hechas) y 025 (Lista), hidrología 031 (Hecha), 032b y 037 (Lista, CA-28c), ciclo-de-vida 006 (Hecha). Cubren la decisión que se les atribuye.
- **Estados:** ninguna A sin historia real; toda B cita `obras-hidraulicas` (existe, aplazada) y una fila OH que existe y trata lo mismo (OH2, OH3, OH4, OH5, OH7, OH8, OH9, OH11); toda D lleva «motivo:».
- **README de `spike-mapa-visto-desde-arriba`:** los cinco archivos y los tres informes que cita existen; no necesita Destino (sin veredicto). Correcto.

## Hallazgos

### M1 · medio · `docs/30-investigacion/spike-remedio-agua.md:211`
Las tormentas repartidas (1 y 3 h) quedan «sin fila, para la principal». ADR-0001 l. 336 (decisión del usuario) deja su referencia en la 2D de 2 m «y se revisa al programar el agua, cuando se midan con el remedio»: es una condición con destino y `spikes.md` exige una fila. Escenario: se cierra la gemela de hidrología, nadie mide la tormenta repartida con θ y `factor_cfl_2d` 0,7, y el criterio de validación de ADR-0001 l. 296 queda medido solo sin remedio. Arreglo: fila B (épica aplazada o de hidrología con fila de pendiente que exista) o `[PREGUNTA]` en la celda de Historia(s).

### M2 · medio · `docs/30-investigacion/spike-humedad-acuifero-b.md:204`
Mismo caso con dos criterios de validación pendientes de ADR-0013: recarga bajo lámina en grava −8-9 % (D4, l. 141) y confirmar la causa del error de n = 4 midiendo la evaporación libre dentro del cubo (D5, l. 150). La sesión lo dejó como nota sin fila. 037 (CA-28c) solo acota el error, no busca la causa. Arreglo: dos filas (W11, W12) con B o `[PREGUNTA]`.

### M3 · medio · `docs/30-investigacion/spike-coste-canales.md:206` y `spike-acequias-libres.md:221`
La llegada +20 % con w = 1 m en arranque en seco (Pendiente 4 de S-7b y de S-7c) es un riesgo aceptado por ADR-0020 (l. 330) con condición: «se revalida en la primera historia de acequias con el núcleo real». No tiene fila en ninguno de los dos Destino ni fila OH. Escenario: se escribe OH1-OH3 desde el Destino (`spikes.md` regla 6) y la revalidación no entra en ningún criterio. Arreglo: una fila B (obras-hidraulicas, OH3 u OH1) en una de las dos fichas, citada desde la otra.

### m1 · menor · `docs/30-investigacion/spike-nucleo-canales.md:164` y `spike-coste-canales.md:218`
Las dos recomendadas aplicadas (X4 PFc, K4 como criterio de OH3) están bien marcadas `[PREGUNTA: aplicada la recomendada …]` y no inventan una decisión del ADR, pero: (a) no se repiten en «Preguntas abiertas» de su ficha (`.claude/rules/docs.md`); (b) X4 dice «como dice la nota», pero la nota de ADR-0020 (l. 422) solo da la medida de PFc; la recomendación está en el spike (l. 140). Arreglo: añadirlas a «Preguntas abiertas» y corregir la atribución («como recomienda el spike, l. 140»).

### m2 · menor · `prototypes/duracion-del-dia/INFORME.md:105`
T8 se da como D, pero no está descartada: es la pregunta 3 abierta de la especificación de tiempo, que el usuario aplazó hasta el spike de rendimiento. Escenario: quien lea «D» entiende que se renunció a fijar el objetivo de coste. Arreglo: estado `[PREGUNTA]` (permitido por `spikes.md` regla 1), con la misma referencia a la pregunta 3.

### m3 · menor · `docs/30-investigacion/spike-coste-canales.md:199-200`, `spike-nucleo-canales.md:148`, `spike-humedad-acuifero-b.md:201`
Quedan `[PREGUNTA]` abiertas que ya decidió el usuario y que la propia tabla Destino da por cerradas (ADR-0020 preguntas 1 y 2 → K2 y K1; nota S-7d «la medida se repite en la historia» → X3; ADR-0001 nota del 2026-12-01, R = 8 → W10). La sesión sí lo hizo con S-7c (C5); falta en las otras tres. Arreglo: marcarlas como decididas, con la referencia, como en S-7c.

### m4 · menor · pendientes sin fila
Varios «Pendiente (fuera de la lista cerrada)» no tienen fila ni D: S-7b 5 (superado por S-7d) y 6; S-7c 1, 3 (radios < 2 m: validación de herramienta, `cara_con_canal`) y 5; S-7d 1 (coste de TFd, relevante para la activación dispersa real), 2 (TFx a 8 km con render, solo en parte cubierto por K4) y 3-4. No son decisiones, pero tampoco hay ninguna fila D que diga por qué no se siguen. Arreglo: una fila D por ficha que los agrupe con «motivo: …», o una fila B si alguno tiene destino (S-7c 3 encaja en herramientas de trazado).

## Para la principal (fuera de la rama, no son hallazgos de r439)
- `prototypes/indice.md` l. 14-15, 38, 46-52: la columna «Destino completo» sigue en «no» para los 9 spikes; actualizarla al integrar.
- `production/epics/obras-hidraulicas.md` l. 23, 27-37 y 40: dice que las fichas S-7b-S-7g están «sin `## Destino`» y OH9 que `spike-acequias-libres.md:215` sigue con `[PREGUNTA]`. Las dos cosas ya no son ciertas. S-7 (`spike-esquina-canales`) y S-7e (`spike-compuerta`) siguen sin Destino, fuera del alcance de r439.
- OH3 no recoge PFc (X4) ni el coste de `ChannelEdit` (K4); conviene añadirlos al actualizar la épica.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 7
