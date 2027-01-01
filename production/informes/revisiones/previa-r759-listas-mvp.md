# Previa r761: `sesion/r759-listas-mvp` (9 fichas, solo texto)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Las dos cuentas cubren solo lo que bloquea (serios y medios, por encargo). Quedan 2 menores sin arreglar, abajo. Sin `dotnet`: los fallos se han comprobado leyendo el código de `main`.

## Comprobado
- Diff: solo las 9 fichas; el worktree de r759 está limpio, sin archivos auxiliares.
- Archivos y «lo que falla hoy»: coinciden en 023b-2, 023c, 046b, 052a, 055, 068, 097 y en los archivos de 074. Los criterios fallarían hoy (en 068, el test del caso mínimo sigue siendo el primer paso; 097 es refactor y sus 300 líneas no se cumplen).
- Dependencias: coherentes con `main` y con la rama r747. `RoadPlanEvaluator.cs` sigue reclamado por `r691-079b` (afecta a 068 si hace falta tocarlo).
- 037: confirmado que no puede darse. `RoadPlanEvaluator` y sus colaboradores solo crean motivos `Adjusted` y `NotBuildable`; el único aviso es `TerraformingPlanEvaluator.cs:106`, una parte con un solo motivo y sin ajustes.

## Menores (no bloquean)
1. 074, referencias de línea erróneas: `SectionEnds.cs` tiene 230 líneas. `:489-495` es `:186-192` (`EndOf`), `:473-481` es `:170-182` (`OnThePlan`) y `RoadPlanTopology.cs` «68-71» es `:59-61`. Los símbolos y la explicación son correctos.
2. 055: «se reparte tras integrar r747, que trae la guarda del diálogo». La guarda de Enter ya está en `main` (`RoadToolNode.DialogGuard`) y r747 no toca `GodotInputAdapter.cs`: la espera no hace falta.

## Para la principal
- `hallazgos-abiertos.md`, fila r343-a: cambiar «contar archivos antes de pasarla a Lista» por el disparador de la ficha 037 (primer aviso en `RoadPlanEvaluator` o primer ajuste en `TerraformingPlanEvaluator`). Ningún script lo vigila.
- Pasar `tools/comprobar-epicas.ps1`: 023b-2 y 023c cambian de Bloqueada a Lista.
