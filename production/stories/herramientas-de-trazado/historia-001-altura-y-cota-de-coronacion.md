# Historia 001: Altura y cota de coronación, el campo común de muro y rellenar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 19 y 23; `mundo/terraformacion` (aprobada), regla 9a
**Requisitos**: TR-terra-002
**ADR**: ADR-0010 (aprobado): la interfaz calcula con lo publicado y no toca la simulación
**Decisiones**: D93, D99, D102, D105
**Ensamblado**: Presentation · **APIs de Godot**: Ninguna

**Permiso**: el usuario aprobó el 2026-12-14 las carpetas `src/Presentation/Tools/` y `tests/Presentation.Tests/Tools/` (D113). Esta historia ya no espera permiso.

Es un modelo puro: recibe la base más alta de la línea y una lectura de cota de un punto (suelo o coronación de muro), y no necesita la herramienta en pantalla. `Presentation` ya referencia `Simulation` y usa `Elevation`.

## Criterios de aceptación
- [x] La coronación empieza en «sigue el terreno»; en ese modo el campo solo admite altura (CA-101, D105).
- [x] En «plana», cota = base más alta + altura; escribir una cambia la otra (D105).
- [x] La pipeta pone la cota leída y pasa a «plana por arriba» (D99); la altura mostrada es cota − base más alta, aunque sea 0 o negativa.
- [x] Al cambiar la línea con la cota fijada por la pipeta, la cota se mantiene y cambia la altura mostrada; fijada escribiendo la altura, se mantiene la altura. `[PREGUNTA: aplicada la recomendada]`
- [x] La lectura de un punto da la coronación si hay muro y la del suelo si no (CA-106); la misma sirve a muro y a rellenar (D102).

## Archivos
- src/Presentation/Tools/CrownHeightField.cs
- src/Presentation/Tools/PointElevationSample.cs
- tests/Presentation.Tests/Tools/CrownHeightFieldTests.cs

## Fuera de alcance
El control en pantalla, el comando `terraforming.confirm` (terraformación 036) y la vista previa.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: al cambiar la línea se conserva lo último que fijó el jugador (cota o altura)]`
- `[PREGUNTA: aplicada la recomendada: al volver a «sigue el terreno» se conserva la altura mostrada si es mayor que 0; si no, la última escrita]`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: commit `test: tools story 001`, no compila (CS0246: no existe `CrownHeightField`) · **Verde final**: commit `feat` de la historia, rápidas en verde (Presentation 1355, Simulation 7753), `dotnet format` sin cambios

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: CrownHeightField.cs, PointElevationSample.cs, CrownHeightFieldTests.cs
1. Las cotas son `int` en unidades de `Elevation` (0,1 mm) y no el tipo `Elevation`: está en `World.Terrain`, que la prueba de arquitectura no deja nombrar desde `Presentation` (la frase del Contexto «usa `Elevation`» no es exacta). — Consecuencia: quien arme el comando convierte `CrownUnits` a `Elevation` fuera de `Presentation`, o hay que permitir ese tipo en `ArchitectureTests`. — Propuesta: deuda (disparador: 002).
2. Volver a «sigue el terreno» desde una cota fijada conserva la altura mostrada si es mayor que 0 y, si no, la última escrita (la historia no lo dice). — Consecuencia: el jugador podría esperar otra altura. — Propuesta: confirmar con el usuario.

## Dependencias
- Depende de: nada en código. Desbloquea: 002 y 003.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 y a herramientas 017 y 018 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
