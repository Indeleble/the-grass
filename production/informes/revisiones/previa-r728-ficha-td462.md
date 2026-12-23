# Previa de `sesion/r728-ficha-td462` (r729, solo lectura)

Tercera ronda (2026-12-23): solo el commit `2d84f542`, que pone la 093b después de la 088b. Revisión por lectura, contrastada con el código de `sesion/r720-terreno-088b` (`44eaf822`); no he ejecutado `dotnet`, Godot ni SimCli.

Veredicto: APROBADA
Hallazgos abiertos: 0

## Hallazgo de la segunda ronda: cerrado
5. **Medio, la 093b contaba con ir antes de la 088b: resuelto.** Estado y dependencias piden la 088b integrada, y ha desaparecido el «Antes de la 088b». La ficha lista `TerrainPlanController.cs` (3 archivos de producción) y, en tests, el arnés y `TerrainPlanControllerTests.cs`; «Ensamblado» y «Fuera de alcance» están al día. Hay un criterio nuevo: el comando enviado lleva la `OrderFingerprint` revalidada.

## Hallazgos de la primera ronda: cerrados en la segunda
1. **Medio, cálculo en el hilo principal:** la consulta calcula la huella y `CommandOf` solo la recibe.
2. **Medio, material fuera de la huella:** entran los volúmenes por sustrato, roca y relleno, y los muros.
3. **Menor, test afectado:** la 093b lista `TrenchFromTheRiverTests.cs`.
4. **Menor, orden con la 088d y la 089a:** la 093b va en serie antes de las dos.

## Comprobado en esta ronda
- **Llamadas a `CommandOf` del terreno en la rama de la 088b:** `TerrainPlanController.cs:361`, el arnés (`:133`), `TerraformingPlanEvaluatorTests.cs` y `TrenchFromTheRiverTests.cs:155`. La ficha cubre las cuatro.
- **El cambio cabe donde dice:** `Settle` recibe la respuesta y llama a `Send(pending)` sin ella; `answer.Evaluation` llega ahí con la evaluación revalidada.
- **093:** sus menciones a la 088b y a la 093b siguen siendo correctas.

## Para la principal (no son hallazgos de la rama)
- **Orden:** 088b integrada, 093, 093b, y después 089a y 088d.
- La 093b es una ficha nueva: falta en la tabla de la épica, igual que la 093.
- Si la 088b cambia antes de integrarse, las líneas que cita la 093b pueden moverse.
- La terraformación 021 sigue `Lista` y nombra `TerraformingPlanEvaluator.cs`, que ya existe: revisar su ficha, como propone r728.
