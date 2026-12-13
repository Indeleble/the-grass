# Historia 043: Acarreo entero del resto por cara

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/hidrologia-043-acarreo-entero-del-resto
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: si para entonces existe la línea base del soak (montaje 017), **permiso del usuario** para renovarla (D18; D40 lo recuerda). Sin ese permiso la historia se implementa pero no se cierra.
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: revisión previa de la equivalencia GPU (`production/informes/revisiones/gpu-equivalencia-2026-12-13.md`, I1)
**Requisitos**: TR-agua-003, TR-agua-014
**ADR**: ADR-0001 — Método del agua (aprobado), D4, D11 y nota del 2026-12-04 (θ); ADR-0004 — Cantidades exactas y números deterministas (aprobado), D10
**Resumen del ADR**: el agua se mueve en unidades enteras; lo que no cruza espera en la cara; la gemela y la GPU hacen la misma cuenta.
**Versión del ADR**: ADR-0001 2026-11-29 (con sus notas); ADR-0004 2026-11-30
**Decisión**: D40 del 2026-12-12 (`production/informes/decisiones-2026-12-12.md`): acarreo entero en los dos solvers; cambia el hash de la gemela. Complementa a D20 (resto en entero de 2⁻³⁰).
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-13)**: `SurfaceFlux.Transport` calcula `due = remainder / 2³⁰ + caudal × L × Δt × 10⁴` en `double`, trunca hacia cero con `ToInt32` y guarda `(due − units) × 2³⁰`. En `float32` esa cuenta cuantiza el resto (I1); esta historia la cambia en la gemela para que la GPU (029b) copie la misma.

## Criterios de aceptación
- [ ] CA-HID043-1 (fórmula): el movimiento de la cara se calcula así, y el resto nunca pasa por coma flotante:
  1. `mov = caudal × L × Δt × 10⁴` (en `double` en la gemela).
  2. `entero = trunc(mov)` (hacia cero, comprobado como hoy: ADR-0004 D10); `frac = mov − entero`.
  3. `fracFija = trunc(frac × 2³⁰)`, entero de 32 bits con |`fracFija`| < 2³⁰.
  4. `suma = resto + fracFija` en `int` (los dos son menores que 2³⁰ en valor absoluto: no desborda).
  5. `acarreo = suma / 2³⁰` (división entera, hacia cero); `unidades = entero + acarreo`; `resto' = suma − acarreo × 2³⁰`.
  6. Tope del donante como hoy: si |`unidades`| > tope, se mueve `signo × tope` y el resto queda a 0. Cara seca: caudal y resto a 0.
- [ ] CA-HID043-2 (fronteras): tests de la función con resto y fracción del mismo signo que cruzan 2³⁰ (acarreo ±1), de signo contrario, `mov` negativo, `mov` entero exacto, resto 0 (coincide con la cuenta de hoy) y el tope del donante.
- [ ] CA-HID043-3 (invariantes): en la sonda P1, tras ≥ 10⁵ pasos, el balance de agua es exacto y todo resto cumple |resto| < 2³⁰.
- [ ] CA-HID043-4 (hash): el hash por paso de los tests de determinismo de la gemela sigue siendo el mismo entre ejecuciones y con el paso repartido; los valores de hash fijados en tests que cambien se actualizan en el mismo commit que la implementación, con una línea en el informe que diga cuáles.

## Notas de implementación
- Es un cambio del núcleo: la regla del manifiesto («cada cambio del núcleo, a la vez en gemela y GPU») se cumple porque la 029b copia esta fórmula en el sombreador (`frac × 2³⁰` es exacto en `float32`: menos de 24 bits por una potencia de dos).
- Una función pequeña y pura (p. ej. `FaceCarry`) dentro de `SurfaceFlux.cs`, para probarla sin montar una cara entera.
- No cambia el formato del guardado: el resto sigue siendo el `int` de 2⁻³⁰ de D20. Un guardado anterior carga, pero continúa con otro hash que uno nuevo.

## Comprobado sobre main tras hidrología 015 (2026-12-13, preparación)
- `SurfaceFlux.Transport` (con `RemainderScale` y `ToInt32`) sigue igual: la fórmula de CA-HID043-1 sustituye esas líneas.
- La línea base del soak ya existe (montaje 017), pero el agua no está montada en `GameSession` (montaje 018 sin hacer): esta historia **no cambia el hash de SimCli** y no hay que renovarla. La condición previa de D18 solo se activa si 018 se integra antes. `[PREGUNTA: aplicada la recomendada: si 018 no está integrada, se cierra sin permiso de línea base]`
- Los tests de hidrología 015 (`WaterProcessesTests`) comparan hashes entre ejecuciones; CA-HID043-4 cubre cualquier valor fijado que cambie.
- **Orden**: hasta que 040 no esté integrada, no empezar (mismo `SurfaceFlux.cs`).

## Fuera de alcance
- La GPU (029b). Mover las constantes a `WaterKernelCoefficients` (042).

## Archivos
- src/Simulation/Water/SurfaceFlux.cs
- tests/Simulation.Tests/Water/FaceCarryTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 040 (también toca `SurfaceFlux.cs`; no a la vez).
- Desbloquea: 042 y 029b (misma fórmula en el sombreador).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Cambia el hash a propósito: renovar la línea base solo con permiso del usuario, D18; sin línea base hasta montaje 017, anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
