# Historia 015i: Continuar una acequia construida sin escalón

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, regla 32
> **Estado**: En curso
> **Capa**: Presentación (vista previa de la simulación)
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1281-015i
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01 (r1281: en curso)

## Contexto
**Origen**: pregunta 2 de `production/informes/sentido-del-agua-2026-12-31.md`, respuesta A del usuario (2026-12-31). Va aparte de la 015g y la 015h porque trae su propio cálculo y sus casos.
**Especificación**: `agua/obras-hidraulicas/especificacion.md` (aprobada), regla 3 («Continuar una acequia construida»), F1 y caso 21; `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 32 («Toma»).
**Pruebas**: CE-104.
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0020 (aprobado), D1 y D2 y su nota del 2026-12-31.
**Ensamblados**: Simulation (vista previa) · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `296ddfb49`)
- La captura ya trae las acequias construidas: `CaptureTerrainReader.TryGetChannel` da el fondo de cada cara. No dice cuáles son boca.
- La punta de una acequia construida es la celda con una sola cara con canal; con dos o más, es media acequia o una unión.
- La orden solo fija el fondo de la primera cara (el lado alto). Para bajar el otro extremo hay que bajar el lado alto: el fondo nunca sube desde él.

## Criterios de aceptación
- [ ] Test antes (aserción que falla: con hondo 0,3 la unión queda a 9,70): terreno llano a 10,00 y una acequia construida con el fondo a 9,50; continuarla por cualquiera de sus puntas con hondo 0,3 o 0,8 deja el fondo de la nueva a 9,50 en la unión (CE-104). El manejador acepta el comando.
- [ ] **La unión en el lado alto de la nueva:** su primera cara queda a la cota de la vieja; las demás siguen F1.
- [ ] **La unión en el lado bajo de la nueva:** si llegaría más alta que la vieja, baja desde el lado alto lo justo para llegar a su cota, contando la pendiente. Test con pendiente 0 (queda plana a la cota de la vieja) y con 0,002.
- [ ] Una rama a media acequia (celda con dos o más caras con canal) sigue con su propio hondo.
- [ ] Una punta que cae en un hueco es una boca, no una unión: no iguala nada.
- [ ] Si el jugador ha tocado la toma, manda la toma.
- [ ] Una acequia que continúa a otra no sale «a nivel» por sí sola.
- [ ] Si para igualar hay que cortar más de 1,5 m, el plano se rechaza con `ditch_too_deep`, no con el motivo de la toma.

## Archivos
Producción: 3 (≤ 5).
- src/Simulation/Preview/DitchJoint.cs (nuevo: qué punta toca la de otra acequia, a qué cota, y de dónde tiene que partir el fondo)
- src/Simulation/Preview/DitchPlanEvaluator.cs
- src/Simulation/HydraulicWorks/DitchBed.cs (la caída de la pendiente por cara, hoy privada, para no repetir F1)

Tests: `tests/Simulation.Tests/Preview/DitchPlanEvaluatorTests*.cs`.

## Fuera de alcance
- La acequia que nace de un corte (015e), que usará el mismo cálculo.
- Cambiar el fondo de la acequia vieja.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` **La nueva, más honda que la vieja, y la unión en su lado bajo:** no se puede igualar, porque el fondo tendría que subir hacia la unión. Queda más baja que la vieja, con escalón.
- `[PREGUNTA: aplicada la recomendada]` **Une dos acequias construidas a distinta cota:** iguala la del lado alto. Cavar más no ayudaría: el agua no volvería por encima del fondo más alto de las dos.
- `[PREGUNTA: aplicada la recomendada]` **El jugador pulsa «a nivel» en una que continúa a otra:** manda el botón, y la unión solo iguala si las cotas coinciden.
- `[PREGUNTA: aplicada la recomendada]` **La vieja queda a menos de 5 cm del terreno de la nueva, o por encima:** no se puede igualar y la nueva va a su hondo.
- `[PREGUNTA]` **Continuar una acequia del mismo plano, sin construir:** la decisión solo habla de la construida, y la 015e dice que un trazo aparte no tiene límite. Así, el resultado cambia según se confirme antes o después. Recomendada: que valga igual para las del plano.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los tres.

## Qué cambia en el hash, la huella y el soak
El estado, el guardado y el formato del comando no cambian. Toca `src/Simulation`: hash con río una vez (debe salir igual).

## Dependencias
- Depende de: 015g y 015h.
- Desbloquea: 015e y 016.
- En serie con: las que toquen `DitchPlanEvaluator.cs` o `DitchBed.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchPlanEvaluatorTests" -m:1`: 14 fallan, 133 pasan. Aserciones: `Evaluate_ContinuingADitchOfTheSamePlan_TakesItsBedToo` y `BetweenTwoDitches…` esperan 95000 y sale 97000 (9,70 en la unión); `JoinedAtItsLowSide(2000, 40)` espera 95280… y sale 100000…; `MatchingWithACutPastTheMost` (3 casos): «The collection was empty» en vez de `ditch_too_deep`.
**Verde final**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.
