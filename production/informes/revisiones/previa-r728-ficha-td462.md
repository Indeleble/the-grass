# Previa de `sesion/r728-ficha-td462` (r729, solo lectura)

Segunda ronda (2026-12-23): solo el commit `00d6f722`, que corrige la ficha 093 y la parte en 093 y 093b. Revisión por lectura del código en `3a6dfe3d` y de `sesion/r720-terreno-088b` (`44eaf822`); no he ejecutado `dotnet`, Godot ni SimCli.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1

## Hallazgo abierto
5. **Medio: la 093b cuenta con ir antes de la 088b, que ya está implementada.** Ficha 093b, «Dependencias» («Antes de la 088b»), «Archivos» y «Fuera de alcance» («El envío desde la herramienta (088b)»).
   La 088b está en `sesion/r720-terreno-088b`, pendiente de integrar, y llama a `CommandOf` con dos parámetros (`TerrainPlanController.cs:361` de esa rama; en tests, `TerrainPlanControllerHarness.cs:133`).
   Escenario: se integra la 088b y después se hace la 093b. El tercer parámetro obligatorio rompe la compilación de `src/Presentation` y de sus tests, en archivos que la ficha no lista ni reclama. Si se respeta el orden escrito, la 088b, ya terminada, espera a dos historias sin empezar.
   Corregir: poner la 093b **después** de la 088b; añadir `src/Presentation/Tools/TerrainPlanController.cs` (3 archivos de producción) y el arnés a los tests; cambiar «Ensamblado» y «Fuera de alcance»; y añadir el criterio de que el comando enviado lleva la `OrderFingerprint` de la evaluación revalidada. En la 093, «Fuera de alcance» puede quedarse como está.

## Hallazgos de la primera ronda: cerrados
1. **Medio, cálculo en el hilo principal: resuelto.** La consulta calcula la huella con la evaluación que ya tiene (`TerraformingPlanEvaluator.cs:59`) y `CommandOf` solo la recibe, con un criterio que lo prueba. `PreviewResult` ya lleva la `PlanEvaluation`.
2. **Medio, material fuera de la huella: resuelto.** Entran los volúmenes por sustrato, roca y relleno, y los muros, con criterio propio. `SegmentVolumes.Of` solo pide terreno y sustratos, que el manejador tiene en `WorkOrderValidation` (`:73-75`).
3. **Menor, test afectado: resuelto.** La 093b lista `TrenchFromTheRiverTests.cs` y pide las lentas de `Terraforming`.
4. **Menor, orden con la 088d y la 089a: resuelto.** La 093b va en serie antes de las dos. La huella sale de `Evaluate` y el parámetro es obligatorio, así que no la pueden olvidar.

## Comprobado en esta ronda
- **Preparación de acopios fuera de la huella:** coherente con la regla 4 (las existencias no cuentan) y con criterio propio. Es una `[PREGUNTA]` con la recomendada aplicada, no un hallazgo; igual que la huella opcional.
- **Archivos de la 093:** 5. La parte de acopios cabe en `WorkOrderValidation.cs`, donde está `WorkOrderEvaluation`, si no cambia lo que devuelve `SegmentsOf`, que también usa `WallDemolition.cs:39`.
- **Vaciar un acopio** no altera la huella: su segmento no tiene trabajo ni cambia la cota.
- **TD-462:** la fila nombra las dos historias.

## Para la principal (no son hallazgos de la rama)
- La 093b es una ficha nueva: falta en la tabla de la épica.
- La terraformación 021 sigue `Lista` y nombra `TerraformingPlanEvaluator.cs`, que ya existe: revisar su ficha, como propone r728.
