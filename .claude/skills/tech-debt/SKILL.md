---
name: tech-debt
description: "Registro de deuda técnica: busca indicios en src/, tests/ y tools/, los clasifica, los prioriza y mantiene production/informes/deuda-tecnica.md."
argument-hint: "[scan | add | prioritize | report]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, AskUserQuestion
model: sonnet
---

# Tech Debt

## Reglas del proyecto
- Lee `CLAUDE.md` antes de empezar.
- Lo que no esté claro se marca `[PREGUNTA]`. No se inventa.
- Antes de escribir: "¿Puedo escribir `production/informes/deuda-tecnica.md`?".
- La deuda no se arregla desde aquí: se registra. Arreglarla es una historia (refactor en commit aparte, con tests en verde).

**Subagente:** si te ejecuta un agente (por ejemplo lead-programmer), no tienes `AskUserQuestion`. Devuelve las preguntas como lista de opciones y para: quien te llamó pregunta al usuario.

## Fase 1: Subcomando
`scan`, `add`, `prioritize` o `report`. Sin subcomando: muestra el uso y para (**FAIL**).

## Fase 2A: scan
Busca en `src/`, `tests/` y `tools/`:
- `TODO`, `FIXME` (bugs disfrazados), `HACK`, `[Obsolete]`.
- Indicios de las reglas del proyecto: `using Godot` dentro de `src/Simulation` o `src/ModApi`; `DateTime.Now`, `new Random(` o `Random.Shared` en la simulación; literales numéricos de diseño sin comentario de excepción.
- Duplicación evidente.
- Archivos de más de ~300 líneas o métodos de más de ~30. **[PREGUNTA]** umbrales de §15c sin confirmar; mientras tanto se usan como orientativos y se dice.
- Tests marcados `Skip`.

Categorías: Arquitectura, Calidad de código, Test, Documentación, Dependencias, Rendimiento.

**Antes de presentar, cuenta los archivos escaneados.** Si `src/` no existe o no tiene código: `NOT ASSESSED — no hay código que escanear` y para, sin escribir. Cero hallazgos sobre cero archivos no es un código limpio. Da siempre el denominador.

Presenta los hallazgos y pregunta si se escriben. Antes de añadir, empareja: un hallazgo con el mismo archivo y la misma categoría que una entrada `Abierta` actualiza esa entrada. Una entrada `Abierta` cuyo patrón ya no está se propone como `Resuelta <fecha>` en la misma aprobación.

## Fase 2B: add
Pide la descripción y los archivos en texto libre. Luego pregunta la categoría, el esfuerzo (S < 1 día, M 1-3, L 3-7, XL > 1 semana) y el impacto si no se arregla (Bajo, Medio, Alto, Crítico). Muestra la entrada, empareja con las existentes y pide permiso para escribir.

## Fase 2C: prioritize
Sin registro: **NOT ASSESSED**, ejecuta `scan` primero.
Puntuación = impacto ÷ esfuerzo (Bajo 1, Medio 2, Alto 3, Crítico 4; S 1, M 2, L 3, XL 4), con un decimal. Empates: la más antigua primero. Sin impacto o esfuerzo, "sin puntuar", sin adivinar. Recomienda qué meter en la siguiente épica o historia. Pide permiso para escribir.

## Fase 2D: report
Solo lectura. Abiertas por categoría y esfuerzo total; añadidas y resueltas desde el informe anterior; tendencia (crece, estable o baja). Señala entradas abiertas desde hace más de 3 épicas.

## Formato del registro
```markdown
# Registro de deuda técnica
Última actualización: <fecha> · Entradas: N

| ID | Categoría | Descripción (qué y por qué se aceptó) | Archivos | Esfuerzo | Impacto | Prioridad | Estado | Añadida | Historia |
|----|-----------|---------------------------------------|----------|----------|---------|-----------|--------|---------|----------|
| TD-001 | Arquitectura | … | src/… | M | Alto | 1.5 | Abierta / Resuelta AAAA-MM-DD / Aceptada — motivo | AAAA-MM-DD | <historia o Pendiente> |
```
Los IDs no se reutilizan. Toda entrada explica por qué se aceptó la deuda.

Verdict: **COMPLETE** (registro escrito o informe mostrado), **BLOCKED** (el usuario no aprobó la escritura) o **NOT ASSESSED**.
