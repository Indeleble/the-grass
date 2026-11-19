---
name: balance-check
description: "Revisa el balance de data/ contra las especificaciones: valores fuera de rango, cadenas de producción sin salida, bucles de recursos infinitos, estrategias dominantes, progresión rota."
argument-hint: "[sistema | ruta-de-archivo-de-data]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, AskUserQuestion, Bash(dotnet run --project tools/SimCli *)
model: sonnet
---

# Balance Check

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/data.md` antes de empezar.
- Lo que no esté claro se marca `[PREGUNTA]` y se pregunta. No se inventa.
- Antes de escribir cada archivo: "¿Puedo escribir `<ruta>`?".
- Un valor de balance no se cambia sin que lo revise el economy-designer o el systems-designer, y el cambio se anota en el informe de la historia (`.claude/rules/data.md`).

## Si faltan datos, no hay informe
Marca ENCONTRADO o AUSENTE: archivos de `data/` del dominio, especificación con rangos objetivo, salida de SimCli. Una sección sin sus datos es `NOT ASSESSED — SIN DATOS`. Un valor sin rango objetivo en ningún sitio no está "en rango": va a "Valores sin objetivo — no evaluados". Si falta todo, el veredicto entero es `NOT ASSESSED`, con lo que faltaba y qué skill lo produce (`/design-system` para los rangos).

## Fase 1: Dominio
Del argumento:
- **Economía y producción**: fuentes y sumideros, cadenas de suministro, precios, mano de obra, energía.
- **Agua y suelo**: aportes (compost, riego…), sus efectos en materia orgánica, pH y humedad; rendimientos de cultivo.
- **Ciudadanos**: necesidades, consumo, crecimiento de población.
- **Construcción**: costes de materiales y estructuras, tiempos de obra.
- **Ruta de archivo**: se lee y se deduce el dominio.
Sin argumento, pregunta.

## Fase 2: Leer datos
Archivos de `data/` del dominio. Anota cada uno: van a "Fuentes".

## Fase 3: Leer objetivos
De `docs/10-sistemas/<sistema>/<subsistema>/especificacion.md` (secciones de fórmulas, parámetros y rangos) y de `pruebas.md`. Lee por secciones. Solo las especificaciones dan objetivos; un ADR puede fijar límites técnicos.

## Fase 4: Analizar
**Siempre:** cada valor contra su objetivo. Fuera de rango, a "Valores atípicos". Sin objetivo, a "sin objetivo".

**Economía y producción:**
- Grafo de recursos: cada receta o edificio como arista de entradas a salidas, con tasas por unidad de tiempo de juego.
- Ciclos que producen más de lo que consumen (bucles infinitos).
- Recursos sin sumidero o sin fuente; cadenas sin salida.
- Edificios o recetas estrictamente dominados (nunca compensa usarlos) o dominantes (siempre compensa).
- Proyección de acumulación en el tiempo. Si existe SimCli, ejecútalo con semilla fija y compara la proyección analítica con la simulada; si difieren, es un hallazgo.

**Agua y suelo:** aportes que dejan un parámetro fuera de su rango físico, o combinaciones que lo hacen; equilibrios imposibles de alcanzar.

**Progresión:** zonas muertas, saltos bruscos, desbloqueos que no casan con la capacidad esperada.

## Fase 5: Informe

```
## Balance: [sistema]
### Fuentes analizadas
### Salud: [CRITICAL ISSUES / CONCERNS / NOT ASSESSED / HEALTHY]
### Valores atípicos
| Valor (archivo:clave) | Rango esperado | Real | Problema |
### Estrategias degeneradas y bucles
### Cadenas sin salida
### Progresión
### Recomendaciones
| Prioridad | Problema | Cambio propuesto | Impacto |
### Valores sin objetivo — no evaluados
```
Gana el primero que aplique:
- **CRITICAL ISSUES**: estrategia dominante, bucle sin sumidero, progresión que no se puede completar.
- **CONCERNS**: atípicos o curvas que un ajuste arregla.
- **NOT ASSESSED**: sin datos, sin objetivos o valores sin rango.
- **HEALTHY**: todo comparado contra un objetivo y sin hallazgos.

## Fase 6: Después
Pregunta:
- [A] Arreglar el problema más prioritario: se propone como `/quick-design` (ajuste) y se implementa como historia. No se edita `data/` desde aquí.
- [B] Guardar en `production/informes/balance/balance-<sistema>-<AAAA-MM-DD>.md`.
- [C] Parar.
Si el valor está en una especificación aprobada: `/propagate-design-change`.
