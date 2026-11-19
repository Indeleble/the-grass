---
name: regression-suite
description: "Mantiene la suite de regresión: cruza los criterios de pruebas.md y los bugs cerrados con los tests existentes, señala huecos y deriva, y actualiza tests/suite-de-regresion.md."
argument-hint: "[update | audit | report]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, AskUserQuestion, Bash(dotnet test *)
model: sonnet
---

# Regression Suite

La suite de regresión no es una categoría de tests nueva: es una **lista curada de tests que ya existen** en `tests/` y que cubren los caminos críticos y los fallos conocidos. Esta skill mantiene esa lista.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/tests.md` antes de empezar. Un bug confirmado primero se reproduce con un test que falla y luego se arregla.
- Lo que no esté claro se marca `[PREGUNTA]`. No se inventa.
- Antes de escribir: "¿Puedo escribir `tests/suite-de-regresion.md`?".
- Nunca se quita un test registrado sin OK explícito del usuario. Un test intermitente se pone en cuarentena (se anota); no se borra.

## Modos
- `update`: historias cerradas y bugs corregidos desde la última actualización; añade sus tests a la suite.
- `audit`: todos los criterios de los `pruebas.md` frente a los tests existentes.
- `report`: solo lectura.
Sin argumento, pregunta.

## Fase 1: Contexto
- `tests/suite-de-regresion.md` si existe (total registrado, fecha y tests en cuarentena).
- Inventario de tests: archivos `*Tests.cs` de `tests/Simulation.Tests/` y sus métodos `[Fact]` y `[Theory]` (con Grep, sin leer cada archivo entero). Tests de `src/Game`: **[PREGUNTA]** framework (gdUnit4 pendiente en §10).
- `audit`: por cada subsistema del MVP (`docs/10-sistemas/mapa-de-sistemas.md`), su `pruebas.md` (criterios de aceptación) y las secciones de fórmulas y casos límite de `especificacion.md`. Lee por secciones.
- `update`: historias en `production/stories/` con estado completado desde la última actualización.
- Bugs: `production/informes/bugs/BUG-*.md` con estado Cerrado o Corregido.

## Fase 2: Cobertura de criterios (audit)
Por cada criterio, busca un test por sistema y por nombre (sustantivo y verbo clave):
- **CUBIERTO**, **PARCIAL** (solo el caso feliz), **FALTA** o **EXENTO** (visual o UI: se verifica con captura).
- Un criterio que falta y es una fórmula, una máquina de estados, el determinismo o una conservación (agua, suelo) es prioridad **ALTA**.

## Fase 3: Bugs corregidos
Por cada bug cerrado, busca un test que cite su ID o su escenario. Si no hay, es un hueco: "Sin este test, el bug puede volver sin avisar." Sugiere `tests/Simulation.Tests/<Sistema>/<Bug>RegressionTests.cs`.

## Fase 4: Deriva
Historias cerradas sin tests nuevos, subsistemas nuevos en el mapa desde la última actualización, especificaciones revisadas después de la suite.

## Fase 5: Informe y manifiesto
**Antes de calcular porcentajes, comprueba el denominador.** Con cero criterios o cero tests: `Cobertura: NOT ASSESSED — [sin pruebas.md | sin tests]`, y se nombra quién los produce (`/design-system` y qa-tester para `pruebas.md`; `/test-setup` para el proyecto de tests). Un 0 % o un 100 % sobre nada no es un número.

Manifiesto `tests/suite-de-regresion.md`:
```markdown
# Suite de regresión
> Actualizada: <fecha> · Tests registrados: N · Cobertura: N % de los criterios del MVP
## Cómo ejecutarla
`dotnet test tests/Simulation.Tests` (y el filtro de la suite si se acuerda: [PREGUNTA] p. ej. `--filter Category=Regression`)
## Tests registrados
### <Sistema>
| Archivo | Método | Cubre (criterio o BUG) | Añadido |
## Huecos conocidos
| Prioridad | Sistema | Ruta sugerida | Cubre | Por qué no existe aún |
## En cuarentena
| Archivo | Método | Motivo | Desde |
```
- `update`: añade sin quitar nada (ediciones puntuales).
- `audit`: reescribe el manifiesto.
- `report`: no escribe.

Verdict, gana el primero que aplique: **NOT ASSESSED** (cobertura no calculable; di el motivo), **BLOCKED** (el usuario no aprobó la escritura) o **COMPLETE**.

## Siguiente paso
Cada hueco ALTO se convierte en historia o se añade a la historia en curso. Los huecos no bloquean el trabajo: se señalan.
