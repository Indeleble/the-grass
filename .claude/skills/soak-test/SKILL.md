---
name: soak-test
description: "Prueba de resistencia headless de la simulación: SimCli con semilla fija durante muchos días de juego. Detecta regresiones (hash de estado), fugas de memoria, deriva del coste por tick y errores tardíos. Obligatoria si cambia la simulación."
argument-hint: "[--seed <n>] [--days <n>] [linea-base | comparar]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, AskUserQuestion, Bash(dotnet run --project tools/SimCli *), Bash(dotnet build *), Bash(git rev-parse *), Bash(git log *)
model: sonnet
---

# Soak test (headless)

Reescrita para The Grass. La versión de Game Studios era un protocolo para que una persona jugara horas; aquí la ejecuta el agente sin humano, según la Definición de hecho de `CLAUDE.md`: "Si cambia la simulación: /soak-test con semilla fija sin regresiones".

Busca lo mismo que un soak clásico, pero en la simulación:
- **Regresiones de determinismo:** misma semilla, mismos datos y mismo código deben dar el mismo hash de estado.
- **Fugas de memoria:** la memoria crece sin parar con los días.
- **Deriva de rendimiento:** el coste por tick empeora con el tiempo.
- **Errores por acumulación:** fallos que solo salen tras N días (desbordes, colas que crecen, estados corruptos).
- **Propiedades físicas** (agua, suelo): conservación de masa y rangos, comprobadas con tolerancia y no bit a bit (paquete, R-04 D2).

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/tests.md` antes de empezar.
- Lo ambiguo se marca `[PREGUNTA]` y se pregunta.
- Antes de escribir cada archivo: "¿Puedo escribir `<ruta>`?".
- No toques código ni datos: esta skill mide e informa.

## Si faltan datos, no hay informe
- Sin `tools/SimCli` o si no compila: veredicto `NOT ASSESSED — no existe SimCli` y para.
- Sin línea base para esa semilla y días: no hay comparación posible; el resultado es `NOT ASSESSED — sin línea base` y se ofrece crearla. Nunca PASS.
- Si la ejecución se corta antes de llegar a los días pedidos: `NOT ASSESSED — llegó al día N de M`. Un fallo observado antes del corte sí es un FAIL.

## Fase 1: Argumentos
- `--seed`: semilla fija. Por defecto: **[PREGUNTA] qué semillas canónicas usa el proyecto** (propuesta: una lista en `data/` o en `tests/`, decidida en la primera historia de SimCli).
- `--days`: días de juego. Por defecto: **[PREGUNTA]** (depende de cuánto dura un día de juego, pregunta abierta de R-04).
- `linea-base`: ejecuta y guarda el resultado como referencia.
- `comparar` (por defecto): ejecuta y compara con la línea base.

## Fase 2: Ejecutar
1. `dotnet build` sin warnings.
2. `dotnet run --project tools/SimCli -c Release -- --seed <n> --days <n>`, con `DOTNET_PROCESSOR_COUNT=8` (más las opciones de métricas que exponga SimCli; léelas de su `--help`, no las supongas).
3. Ejecuta dos veces con la misma semilla. Si los hashes difieren entre sí, es una **ruptura de determinismo**: FAIL inmediato, aunque no haya línea base.
4. Anota: commit (`git rev-parse HEAD`), hash del conjunto de `data/` (lo imprime SimCli según la regla de datos), mods cargados, sistemas ausentes, semilla y días.

## Fase 3: Medir
Para cada punto de control que entregue SimCli (por ejemplo cada N días):
- Hash de estado.
- Memoria gestionada y total. Se compara contra el propio inicio de la ejecución (crecimiento relativo), sin suponer unidades.
- Tiempo medio y máximo por tick, por sistema si SimCli lo desglosa.
- Contadores de entidades (ciudadanos, edificios, celdas de agua activas…) para detectar crecimientos sin límite.
- Invariantes que SimCli compruebe (masa de agua, rangos de suelo). Las tolerancias vienen de `data/` o de `pruebas.md` del subsistema, no de esta skill.

Umbrales de alerta: **[PREGUNTA]** no hay presupuesto de rendimiento aprobado todavía (pregunta abierta de R-04: hardware y FPS objetivo). Hasta entonces, la deriva se informa como dato y no como fallo, salvo un crecimiento monótono de memoria en todos los puntos de control, que siempre se marca.

## Fase 4: Comparar con la línea base
- **Hash idéntico** en todos los puntos de control: sin regresión de estado.
- **Hash distinto**: localiza el primer punto de control donde diverge y el sistema que más cambia, si SimCli lo desglosa. Puede ser una regresión o un cambio de comportamiento buscado: lo decide el usuario, no la skill. Si la historia en curso cambia el comportamiento a propósito, se propone renovar la línea base y se pide OK explícito.
- Coste por tick y memoria: diferencia relativa respecto a la línea base.

## Fase 5: Informe
Escribe, tras preguntar, `production/informes/soak/soak-s<semilla>-d<dias>-<AAAA-MM-DD>.md`:

```
# Soak test — semilla <n>, <d> días
Fecha · Commit · Hash de data/ · Mods · Línea base usada
## Determinismo: [OK / ROTO]  (dos ejecuciones, mismo hash)
## Regresión de estado: [SIN CAMBIOS / DIVERGE en el día N / NOT ASSESSED — sin línea base]
## Memoria: tabla por punto de control, crecimiento relativo
## Coste por tick: tabla, deriva relativa
## Invariantes: [OK / FALLOS]
## Problemas encontrados (SOAK-001…)
## Verdict: [FAIL / NOT ASSESSED / PASS WITH CONCERNS / PASS]
```
- **FAIL**: determinismo roto, divergencia no explicada por la historia, invariante violado, excepción o crecimiento de memoria monótono.
- **NOT ASSESSED**: sin SimCli, sin línea base o ejecución incompleta. Va por delante de los PASS y por detrás de FAIL.
- **PASS WITH CONCERNS**: deriva de rendimiento o memoria sin llegar a fallo.
- **PASS**: lo demás.

## Línea base
La línea base vive en `tests/Simulation.Tests/soak/` (carpeta autorizada, D21 del 2026-12-12), versionada en git. Nombre propuesto: `baseline-s<semilla>-d<dias>.json`.

**Solo se crea o se renueva con el visto bueno del usuario** (D18 del 2026-12-12), porque cambia lo que se considera correcto. Ningún agente ni historia la renueva por su cuenta: sin ese OK, por ejemplo en una sesión sin usuario delante, se informa la divergencia y se deja la línea base como está.

Además de los puntos de control, la línea base guarda:
- los **sistemas ausentes** (neutros) de la partida;
- los **mods** cargados, con su versión.

Si alguno de los dos difiere de la ejecución, no son comparables: `NOT ASSESSED — línea base de otra composición`, y se propone renovarla.

## Siguiente paso
- FAIL: `/bug-report` con la semilla y el día como pasos de reproducción, y un test que falle antes de arreglarlo (`.claude/rules/tests.md`).
- PASS: anotar el informe en la historia para `/story-done`.
