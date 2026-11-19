---
name: qa-plan
description: "Plan de pruebas de una épica o historia antes de implementarla: clasifica cada historia (Lógica, Integración, Visual, UI, Datos), deriva los tests de pruebas.md y define la verificación por captura y el soak."
argument-hint: "[épica | historia: ruta | sistema: nombre]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, AskUserQuestion
model: sonnet
---

# QA Plan

Un plan de pruebas escrito después de implementar es una autopsia, no un plan. Se ejecuta antes de empezar la épica o la historia.

## Reglas del proyecto
- Lee `CLAUDE.md`, `.claude/rules/tests.md` y `.claude/rules/codigo.md` antes de empezar.
- Lo que no esté claro se marca `[PREGUNTA]`. **No se inventan casos de prueba** más allá de lo que digan los criterios y las fórmulas; si falta una fórmula, se señala.
- Antes de escribir cada archivo: "¿Puedo escribir `<ruta>`?".

## Fase 1: Alcance
- `épica`: `production/epics/<épica>.md` y sus historias en `production/stories/`.
- `historia: <ruta>`: esa historia.
- `sistema: <nombre>`: las historias cuyo enlace apunta a ese sistema.
Sin argumento, pregunta.

**Si el alcance tiene cero historias, para:** `NOT ASSESSED — no hay historias en el alcance`, con la ruta buscada; se sigue con `/create-stories`. Un plan de cero historias parece un plan terminado. Una historia que falta entre varias: se marca FALTA y se sigue.

## Fase 2: Entradas
Primero cuenta N historias; luego extrae con Grep, sin leerlas enteras: tipo, estado, criterios de aceptación, especificación y ADR enlazados. Si una historia no tiene criterios, se lee entera y se dice: una historia sin criterios comprobables es un hallazgo.
Una vez por subsistema: `pruebas.md` (casos de aceptación del qa-tester, §15b), y las fórmulas y casos límite de `especificacion.md`. Lee por secciones.
Si existe el manifiesto de control de `docs/20-arquitectura/`, extrae los patrones prohibidos que un test debería vigilar.

## Fase 3: Clasificar
Si la historia declara tipo, se respeta. Si no, se deduce y se señala como hueco.
| Tipo | Indicadores |
|---|---|
| **Lógica** | cálculos, fórmulas, umbrales, transiciones de estado, decisiones de IA, validación de datos, flujos de recursos |
| **Integración** | dos o más sistemas, comandos entre `Game` y `Simulation`, guardado y carga, mods |
| **Visual** | shaders, animación, efectos, render del agua, terreno |
| **UI** | pantallas, HUD, capas de información |
| **Datos** | solo cambian valores de `data/` |
Si una historia mezcla tipos, se elige por riesgo y se anota el secundario. Ante la duda entre Lógica e Integración, Integración. Muestra la tabla de clasificación antes de seguir.

## Fase 4: Plan
```markdown
# Plan de pruebas: [épica/historia]
Fecha · Alcance: N historias, N sistemas · Motor: Godot 4.7.2 + C#
## Resumen
| Historia | Tipo | Test automático | Verificación manual |
| … | Lógica | xUnit en `tests/Simulation.Tests/<Sistema>/` | — |
| … | Integración | xUnit de integración + `/soak-test` si toca la simulación | — |
| … | Visual | — | captura con godot-mcp-runtime + revisión del usuario |
| … | UI | lógica no visual con gdUnit4 [PREGUNTA §10] | captura + revisión del usuario |
| … | Datos | test que valida `data/` contra su esquema | — |
## Tests automáticos (TDD: se escriben primero, desde estos casos)
### [Historia] — [tipo]
- Archivo: `tests/Simulation.Tests/<Sistema>/<Clase>Tests.cs`
- Qué probar: cada fórmula, cada transición y cada efecto lateral, citando `pruebas.md` y la especificación
- Casos límite: mínimo, máximo, vacío o inválido, y los de la especificación
- Determinismo: misma semilla, mismo resultado
- Agua y suelo: propiedades con tolerancia (conservación de masa, rangos, estabilidad), no igualdad exacta
## Verificación por captura
### [Historia]
- Qué capturar (escena, estado, cámara), qué debe verse y cómo se llega a ese estado
- La revisa el usuario (Definición de hecho de CLAUDE.md)
## Soak
- ¿Cambia la simulación? Sí o no → `/soak-test` con semilla [PREGUNTA: canónica]
## Definición de hecho (de CLAUDE.md)
- [ ] Build sin warnings y tests en verde
- [ ] El historial de la rama muestra el test antes que la implementación
- [ ] Si cambia la simulación: `/soak-test` sin regresiones
- [ ] Si cambia lo visible: captura y revisión del usuario
- [ ] `/revisar-codigo` aprobado
```
Usa los títulos, criterios y fórmulas reales; nada de texto de relleno.

## Fase 5: Escribir
Muestra el plan y pregunta (selección múltiple):
- Escribir el plan en `production/informes/qa/plan-<épica-o-historia>-<AAAA-MM-DD>.md`.
- Copiar además los casos a la sección de casos de prueba de cada historia (si la historia no está aprobada; si lo está, se pide OK aparte).

Verdict: **COMPLETE** — plan escrito (o mostrado sin escribir), o **NOT ASSESSED** — no hay historias en el alcance.
