---
name: scope-check
description: "¿Ha crecido el alcance? Compara lo planificado en una épica, historia o especificación con lo que hay hecho o en curso. Cuantifica, señala añadidos y propone recortes. Solo lectura."
argument-hint: "[épica | ruta-de-historia | sistema/subsistema]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Bash(git log *), Bash(git diff --stat *)
model: sonnet
---

# Scope Check

Solo lectura: informa y no escribe archivos.

## Reglas del proyecto
- Lee `CLAUDE.md` antes de empezar. Su regla manda: si una tarea toca más de 6 archivos o sale del alcance de la historia, se para y se consulta.
- Lo que no esté claro se marca `[PREGUNTA]`. No se inventa.

## Fase 1: Plan original
- **Épica** → `production/epics/<épica>.md` y sus historias en `production/stories/`.
- **Historia** → el archivo de la historia: criterios de aceptación y archivos previstos.
- **Sistema/subsistema** → `docs/10-sistemas/<sistema>/<subsistema>/especificacion.md` (prioridad MVP en `docs/10-sistemas/mapa-de-sistemas.md`).
Si el documento no existe, dilo y para. Lee por secciones (Grep `^#` y rangos).

## Fase 2: Estado actual
- Archivos del código y de `data/` relacionados.
- `git log --oneline` de la rama de la historia o desde el inicio de la épica; `git diff --stat <base>..HEAD` para contar archivos tocados.
- `TODO`/`FIXME` que indiquen alcance añadido sin terminar.

## Fase 3: Comparación

```
## Scope Check: [nombre]
### Alcance original
### Alcance actual
### Añadidos (no estaban en el plan)
| Añadido | Origen (commit/historia) | Cuándo | ¿Justificado? | Esfuerzo S/M/L |
### Eliminados
| Elemento | Motivo | Impacto |
### Cifras
- Elementos originales: N · actuales: N · añadidos: N (+X%) · eliminados: N · cambio neto: ±N (X%)
- Archivos tocados por la historia: N (límite de CLAUDE.md: 6)
### Riesgos (plazo, calidad, integración)
### Recomendaciones: recortar / aplazar / mantener / decide el usuario
```
Si el veredicto va a ser NOT ASSESSED, no muestres las cifras: escribe "[plan | estado actual] no utilizable — ver veredicto".

## Fase 4: Veredicto
| Cambio neto | Veredicto |
|---|---|
| ≤ 10 % | **PASS** |
| > 10-25 % | **CONCERNS** |
| > 25 % | **FAIL**: recortar o replanificar con el usuario |

Una historia que toca más de 6 archivos es como mínimo **CONCERNS**, aunque el porcentaje sea bajo, porque CLAUDE.md obliga a consultar.

**NOT ASSESSED** en lugar de un porcentaje cuando el plan existe pero no enumera elementos, cuando no se puede determinar el estado actual o cuando el denominador sería cero. Un porcentaje sobre cero elementos no es un número. NOT ASSESSED va por delante de PASS y por detrás de CONCERNS y FAIL.

```
**Scope Verdict: [PASS / CONCERNS / NOT ASSESSED / FAIL]**
Cambio neto: [+X%] — [explicación]
```

## Fase 5: Siguiente paso
- CONCERNS o FAIL: proponer los 2-3 añadidos con mejor relación recorte/coste, y dividir la historia (`/create-stories`) o pasar lo sobrante a otra historia. Lo decide el usuario.
- NOT ASSESSED: decir qué lado no se pudo leer y qué lo arreglaría.
- Salvo en NOT ASSESSED, termina con: "Vuelve a ejecutar `/scope-check [nombre]` después de recortar."

### Reglas
- Un añadido no es malo por sí mismo: puede ser un requisito descubierto. Pero se reconoce y se contabiliza.
- Al recortar, se protege la experiencia central del jugador.
- Siempre se cuantifica.
