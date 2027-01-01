# Revisión previa de `sesion/r754-errores-necesidades` (necesidades 018)

Revisión independiente · 2027-01-01 · sesión `r1346-revision-754` · diff `main...sesion/r754-errores-necesidades`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
Commit revisado: cc5c90eaf005543035bacf2b9c449e3526bb2c60

Los cuatro criterios se cumplen y los datos base no cambian. Los tres hallazgos están resueltos.

## Segundo repaso (`r1350-repaso-754`, 2027-01-01, diff `7662cb51a..cc5c90eaf`)
- **Hallazgo 3, resuelto:** `NeedsRules.NeedErrors` rechaza, con línea e ID, cualquier fuente en una `condition`; `NeedsScheduleRules.Sleep` y `ActivityErrors` solo miran las de nivel, así que no hay `NullReferenceException` ni un segundo error engañoso. Comentario ajustado y `NeedsScheduleRules.cs` contado en la ficha (6 archivos, dentro del tope).
- **Tests:** 6 casos con la condición antes o después de `rest`, y un barrido de tipo, fuente, nombre, valores y lugar que solo admite cargar o `ContentLoadException`. Test (`93de9b992`) antes que arreglo (`a73deda1b`); ningún test aflojado.
- **[PREGUNTA] nueva de la ficha (rechazar toda fuente, no solo `activity`): aceptable.** La regla 1 de la especificación solo prevé que un mod añada necesidades con nivel. La única condición de los datos base, `shelter`, no lleva fuente.
- **Pruebas sobre `cc5c90eaf`:** `NeedsDefinitionTests`, 47 pasan. `comprobar-historia.ps1`, sin problemas; se fusiona con `main` sin conflictos. Sin repetir aquí las rápidas, las lentas ni el hash con río que anota la ficha.
- **Errata de la ficha, para la principal al integrar (no es defecto del código):** donde cita «reglas 61 y 62» son las líneas 61 y 62 de la especificación, es decir, la regla 1.

## Repaso (`r1349-repaso-754`, 2027-01-01, diff `410be7292..7662cb51a`)
- **Hallazgo 1, resuelto:** `Import` vuelve a una línea y el test del caso inalcanzable se ha quitado. No es un test aflojado: el rechazo del guardado sigue cubierto.
- **Hallazgo 2, resuelto para necesidades con nivel:** `NeedsRules.ActivityErrors` rechaza, con línea e ID, otra actividad y una segunda necesidad servida por actividad. Test (`47839cc88`) antes que arreglo (`9619ef4c2`).
- **Hallazgo 3 (resuelto en el segundo repaso). Menor, anterior a la rama · `src/Content/NeedsRules.cs:133-150`, `src/Content/NeedsScheduleRules.cs:72-74`.** Una `condition` con fuente `activity` tumba la carga en vez de dar un error de contenido.
  Escenario: un mod convierte `rest` en `condition` con fuente `activity`/`sleep`, o declara una `condition` así antes de `rest`. El esquema lo admite; `NeedsScheduleRules.Sleep` la toma por el descanso, lee `wear_per_h`, que una condición no lleva, y lanza `NullReferenceException`. Comprobado con un test temporal (3 casos, los 3 fallan; retirado). En el segundo caso se pierde además el error que da la regla nueva. Si la condición lleva `wear_per_h`, ninguna regla leída la rechaza, aunque no tiene nivel que recuperar.
  Además, «A source without a name has its own error» no vale para condiciones: `NeedErrors` sale antes de mirar su fuente.
  Arreglo: rechazar en `NeedsRules`, con línea e ID, la fuente `activity` en una necesidad que no sea `level`; que `NeedsScheduleRules.Sleep` busque solo entre las de nivel; y ajustar el comentario. Test antes, con los dos órdenes. Es la deuda solucionable contada arriba. `NeedsScheduleRules.cs` sería el sexto archivo de producción de la ficha: recontarlo ahí.
- **[PREGUNTA] nueva de la ficha (rechazar en vez de recuperar varias): aceptable.** Hoy solo dormir recupera un nivel, y solo uno.
- **Pruebas sobre `7662cb51a`:** `NeedsDefinitionTests`, `NeedsStepProcessTests` y los que casan con `ExhaustedRest` o `NeedsSavableState`, 69 pasan. Sin repetir aquí las rápidas, las lentas ni el hash con río que anota la ficha.

## Hallazgos de la primera revisión (resueltos)
1. **Menor · `src/Simulation/Settlers/Needs/ExhaustedRest.cs:59-61` y `tests/Simulation.Tests/Settlers/Needs/NeedsStepProcessTests.cs:166-180`.** La rama nula de `Import` no se puede alcanzar, y su comentario y su test cuentan un caso que no se da.
   Escenario: se guarda con sueño y se carga con un mod que lo quita. `NeedsSavableState.ImportState` llama antes a `SavedNeedsRules.Over`, y `PositionOf` lanza `InvalidDataException`, tanto si la necesidad falta como si cambia de fuente (`NeedsSavableState.cs`, «does not declare» y «no longer of the same kind»). Un guardado hecho sin sueño no tiene filas. El test pasa porque llama a `Import` directamente.
   Arreglo: volver al `Import` de una línea y quitar el test. El rechazo ya lo cubre `ImportState_WithASavedNeedThatTheDataNoLongerHas_FailsNamingIt`.
2. **Menor, anterior a la rama · `src/Content/NeedsRules.cs:114`, `ExhaustedRest.cs:20`, `NeedsStepProcess.cs:25`.** Se admiten varias necesidades de fuente `activity`, y con cualquier nombre, pero solo se recupera la primera declarada. Es otro caso de «las necesidades de un mod».
   Escenario: un mod declara `leisure`, con fuente `activity`/`play`, antes de `rest`. Carga sin error (comprobado con SimCli). Por lectura del código, dormir recupera `leisure`, `rest` baja a 0 y no vuelve a subir, y el sueño forzado pasa a depender de `leisure`. Declarada después de `rest`, es `leisure` la que se queda en 0.
   Arreglo: error de contenido en `NeedsRules`, con línea e ID, si la actividad no es `sleep` o si hay más de una necesidad de esa fuente, con su test antes. La especificación solo admite actividades «existentes» (línea 62), y hoy la única que recupera un nivel es dormir. Es la deuda solucionable contada arriba.

## Las dos [PREGUNTA] de la ficha: aceptables
- **TD-283, ignorar las horas si `lethal` es falso: sí.** Un mod desactiva la letalidad cambiando un solo campo, y `lethal` queda como único interruptor. Límite que conviene conocer: el guardado conserva sus horas letales (`SavedNeedsRules.Over`), así que el cambio solo vale para partidas nuevas. Es el diseño actual de los umbrales guardados, no un defecto de la rama.
- **TD-284, rechazar en la carga: sí.** La regla 9 de ciclo de vida solo define tres causas de privación, y la regla 19 de necesidades solo nombra agua, comida y calor. Una causa genérica sería diseño nuevo. No cierra la puerta a los mods: la regla 8 prevé que uno de código emita `morir` con su propia causa (ciclo-de-vida 011).
- **Decisión propia, rechazar también una `condition` letal con causa conocida: correcta.** Nunca llegaría a matar.

## Comprobado
- **CA-H018-1:** el test recorre 193 pasos de 1 h con comida 0, uno más de las 192 h letales. Con el código anterior moriría.
- **CA-H018-2:** con `shelter` letal en los datos, SimCli da `settlers/needs/needs.jsonc:70 [needs.shelter.lethal] need 'shelter': it has no cause of death…`. La regla y `DeprivationDeath` usan la misma lista de causas, así que no pueden separarse.
- **CA-H018-3:** el test solo cambia la fuente a `None`. Con `rest` borrada de los datos y de `covers`, SimCli crea la partida y termina un día sin río. Esa partida no tiene colonos (`founders` ausente): el paso con un colono solo lo cubre el test.
- **CA-H018-4:** SimCli con río, semilla 1, 1 día: 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, `data_hash` `680997d75771…`. Iguales a los de referencia.
- **TDD:** `2373bec62` (test) antes que `500e10915`, y `ce968287c` (test) antes que `edd9aade5`. Los fallos iniciales muestran la aserción o la excepción descrita en la ficha.
- **Alcance:** 5 archivos de producción, los de la ficha. Se fusiona con `main` sin conflictos.

## Filtro y pruebas (sobre `410be7292`)
- `comprobar-antes-de-revisar.ps1`: 0 avisos (`using`, premisas, tests aflojados y documentos). `comprobar-historia.ps1`: sin problemas.
- Rápidas en Debug: Simulation 12470 pasan y 1 omitida; Presentation 4199 pasan; 0 fallan.
- Lentas en Release: no repetidas aquí. La ficha anota 452 en verde sobre `6f779c4f4`, y después solo cambia la ficha.

## Para la principal
- Al integrar, cerrar TD-283, TD-284 y TD-301 en `deuda-tecnica.md`: siguen «Abierta».
- Las otras deudas EXACTA ya tienen destino: TD-279 y TD-293 en la tanda A6 (`historia-021-referencias-de-recursos.md`) y TD-324 en la épica de avisos.
