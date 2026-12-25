# Historia 039e: La partida con GPU tiene humedad

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada — espera a 033a y 039c (2 archivos de producción contados contra `4366270e`, sesión r781). Necesita Godot con ventana y GPU
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/hidrologia-039e-humedad-en-la-partida
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Parte de la [039](historia-039-nucleo-de-humedad-en-gpu.md), sacada de la 039c. La raíz ya monta el suelo según `RunsSoilMoisture` (033a): aquí solo se declara.
**ADR**: ADR-0013 (aprobado), D1; ADR-0029 (aprobado) · **Ensamblado**: WaterGpu

## Criterios de aceptación
- [ ] `GpuWaterSolver` declara que ejecuta la humedad y `RenderThreadWaterSolver` lo reenvía.
- [ ] Una partida con GPU y semilla fija, montada por la raíz, da tras el primer cierre de día el mismo hash que con la gemela.
- [ ] Con una zanja cavada desde el río, la H de sus orillas sube en la foto siguiente (en el arnés).
- [ ] Guardar con GPU, cargar y seguir da el mismo hash.
- [ ] Se retira la costura de la 039a.
- [ ] Captura o partida del usuario: el juego arranca y avanza un día sin errores.

## Archivos
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/RenderThreadWaterSolver.cs
- Test: casos nuevos en tests/WaterGpu.Harness/

## Evidencias
**Tipo**: Integración · **Exigido**: casos del arnés antes que la implementación, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 033a, 033b, 034b, 039c. Desbloquea: vegetación 039.
- Conflictos: `src/WaterGpu/` con 046b; en serie.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] /revisar-codigo aprobado.
