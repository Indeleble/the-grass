# Previa de `sesion/r738-terreno-093b` (r739, solo lectura)

Diff `main...sesion/r738-terreno-093b` (`c3bf1e60..6ceda26a`): historia 093b, 3 archivos de producción, 5 de test y la ficha. Filtro: `comprobar-premisas.ps1` sobre su worktree, sin hallazgos; `comprobar-historia.ps1 -Rama`, sin problemas; `comprobar-deuda.ps1 -Rama`, exactas TD-205, TD-206 y TD-229, sin disparador cumplido. No he ejecutado `dotnet`: los tests en verde son los que declara la sesión, y lo de abajo sale de leer el código.

Veredicto: APROBADA
Hallazgos abiertos: 0

## El hallazgo medio de la sesión: descartado, es lo que pide la especificación
**Qué dice.** `TerrainConfirmation.Settle` (`src/Presentation/Tools/TerrainPlanController.cs:349`) compara solo `PlanEvaluation.Fingerprint()`: clase, códigos de motivo y costes. Si entre la vista y la revalidación cambian las celdas sin cambiar nada de eso, envía.

**Por qué no es un defecto.**
- **Regla 4, «Revalidación»**, enumera lo que se compara: «la clase y el código de motivo de cada parte y el coste necesario (trabajo y material)». No nombra celdas ni muros, y solo frena «si algo de eso es distinto».
- **ADR-0016 D7, «Confirmar»**, repite la lista y añade: «si coinciden, el comando sale por el buzón con la huella». D8 define la parte estructural igual.
- **La ficha** pide enviar la huella de la respuesta revalidada y deja fuera de alcance cambiar lo que se compara. El código hace las dos cosas.
- **La orden enviada es coherente:** `Pending.Readers` es la misma captura de la revalidación, así que las celdas del comando y su huella salen del mismo estado. El dueño rechaza si algo cambia después.

**Alcance real del caso.** Exige otras celdas con el mismo trabajo, el mismo volumen de cada sustrato y de roca al cm³ y los mismos motivos. Los muros no pueden cambiar hoy: la zanja se evalúa sin líneas de muro (`TerraformingPlanEvaluator.cs`, `Evaluate`).

**¿Comparar `OrderFingerprint` frenaría por lo que la regla 4 excluye?**
| Cambio | ¿Cambia `OrderFingerprint`? | Regla 4 |
|---|---|---|
| Agua del momento | No: la validación no la lee | Excluida; seguiría sin frenar |
| Existencias y sitio en acopios | No: `WorkOrderFingerprint.cs:29` resta la preparación | Excluidas; seguirían sin frenar |
| Celdas (o muros) con las mismas partes y costes | Sí | No están en la lista: frenaría por algo que la regla no pide |

No reintroduce agua ni existencias, pero amplía la regla 4. Además, `FirstDifference` no encontraría qué parte marcar y saldría una diferencia sin sitio. Si el usuario lo quiere, es un cambio de la especificación aprobada y de ADR-0016 D7, no un arreglo de esta rama. `Confirm_SendsTheFingerprintOfTheRevalidatedOrder` está bien como está.

## Otros hallazgos
Ninguno serio ni medio en el diff. Un menor, descartado:
1. **Menor, descartado. `TerraformingPlanEvaluator.cs`, `Evaluate`:** los volúmenes se calculan dos veces, para la huella y para `AddCosts`. Motivo: va en el hilo de la consulta (ADR-0016 D9), y unirlos cambiaría la firma compartida con el dueño. Sin medir; entra en la medida de los 100 ms de D7.

## Comprobado y correcto
- **Misma huella en los dos lados:** `Evaluate` y `ConfirmWorkOrderHandler.IsAsSeen` llaman a `WorkOrderFingerprint.Of` con un solo encargo. El test del criterio 1 compara una captura real con el estado.
- **Hilos:** la huella se escribe en la consulta, antes de entregar el resultado; `CommandOf` solo resuelve celdas en el hilo de la vista. El test usa lectores cuyo `Terraforming` lanza.
- **Encargo no construible:** no tiene tramos, así que la huella no pide volúmenes. Sin celdas queda en `default` y `CheckShape` rechaza el comando.
- **`PlanEvaluation.Fingerprint()`** no cambia de forma canónica.
- **Tests:** el commit `test(...)` va antes que el `feat(...)`, con fallo por aserción en los cuatro criterios nuevos; los otros dos son guardas, y la ficha lo dice.
- **`TrenchFromTheRiverTests.cs`** pasa `default` a propósito: arma el comando sin vista previa.
- **Fusión:** `git merge-tree` con `main`, sin conflictos.

## Para la principal
- **Anterior a esta rama, sin registrar:** `AddCosts` (historia 087) mete en `terraforming_work` el trabajo entero, con la preparación de acopios. Si cambia el sitio libre en los acopios al confirmar, la herramienta puede frenar por existencias, que la regla 4 excluye, aunque el dueño lo aceptaría. Las fichas y previas de la 093 lo dejan «para otra historia», pero no he encontrado ni historia ni deuda. Falta decidir si esas horas son coste o nota.
- **Al montar la herramienta (088c):** el catálogo del evaluador y el de la validación deben ser la misma lista de sustratos; si no, toda orden se rechazaría con `ResultChanged`. Conviene un criterio que confirme una zanja en una partida real.
- TD-462 se puede cerrar al integrar.
