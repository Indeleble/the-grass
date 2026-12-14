# Historia 001: Altura y cota de coronación, el campo común de muro y rellenar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (permiso P-T concedido el 2026-12-14, D113)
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
- [ ] La coronación empieza en «sigue el terreno»; en ese modo el campo solo admite altura (CA-101, D105).
- [ ] En «plana», cota = base más alta + altura; escribir una cambia la otra (D105).
- [ ] La pipeta pone la cota leída y pasa a «plana por arriba» (D99); la altura mostrada es cota − base más alta, aunque sea 0 o negativa.
- [ ] Al cambiar la línea con la cota fijada por la pipeta, la cota se mantiene y cambia la altura mostrada; fijada escribiendo la altura, se mantiene la altura. `[PREGUNTA: aplicada la recomendada]`
- [ ] La lectura de un punto da la coronación si hay muro y la del suelo si no (CA-106); la misma sirve a muro y a rellenar (D102).

## Archivos
- src/Presentation/Tools/CrownHeightField.cs
- src/Presentation/Tools/PointElevationSample.cs
- tests/Presentation.Tests/Tools/CrownHeightFieldTests.cs

## Fuera de alcance
El control en pantalla, el comando `terraforming.confirm` (terraformación 036) y la vista previa.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: al cambiar la línea se conserva lo último que fijó el jugador (cota o altura)]`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: nada en código. Desbloquea: 002 y 003.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
