# Revisión previa: r838-veg-029 (`main...sesion/r838-veg-029`, `3a47bf58`)

> **Fecha**: 2026-12-26 · **Sesión**: r839 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 3.ª (1.ª sobre `b8cf67b5`: H1-H3; 2.ª sobre `f12a06bc`: H4)
> **Historias**: vegetación 029 (la hierba en la partida), montaje 041 (los sistemas del terreno salen del constructor) y 042 (neutros de colonos y constructor de terraformación)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo
- De la 2.ª pasada, sobre `f12a06bc`: `comprobar-premisas.ps1` sin hallazgos; `comprobar-historia.ps1 -Rama`, 3 historias sin problemas; `validar-docs.ps1`, 0 errores. Desde entonces solo se han quitado 3 líneas `using`.
- `comprobar-epicas.ps1` (2.ª pasada): 1 desfase (tabla de vegetación, 029 «Bloqueada»); es de la principal.
- Tests y build: **no los he ejecutado**. Las fichas dan rápidas 2492 y 9879, 1 omitido, 0 fallan; 34 lentas de `Session` y `Vegetation`; build sin avisos. Son anteriores a `3a47bf58`: **que compila tras quitar los `using` está comprobado solo por lectura**.

## Cerrado en esta pasada
- **H4 (alias `using` sobrante en `AbsentSettlerPorts.cs`):** quitado en `3a47bf58`. El mismo commit quita `using TheGrass.Simulation.Settlers` de ese archivo y `using TheGrass.Simulation.Mods` de `GameSessionTests.cs` (este último se me pasó en la 2.ª pasada). Ninguno de los tres hacía falta: `SettlerId` está en `Settlers.Lifecycle`, `WaterWithdrawal` sale de `Settlers.Needs` y `ModFailure` está en `Session`.
- **`using` de todos los `.cs` de la rama (16):** cruzados con un script contra los tipos y métodos de extensión de cada espacio de nombres (y los de `System` y `Xunit` contra sus tipos habituales). No queda ninguno sin uso.
- **H1-H3:** cerrados en la 2.ª pasada (edificios del puerto de la partida, `using` de entonces y TD-521 en la 042).

## Lo que se pidió mirar en especial (sin cambios)
- **Guardado y carga:** copian las tres capas; la carga comprueba versión, celdas y rangos, no cambia nada si falla y rechaza por su nombre un guardado sin la sección.
- **Seguir tras cargar:** el agua por celda se guarda; la cercanía y el suelo por trozo se recalculan.
- **Hash:** sección `vegetation.herbaceous` con recuento delante. Los arreglos no lo cambian con el puerto neutro (por lectura; SimCli no se ha repetido).
- **Orden en el paso:** `terrain.changes` (fase 1), `vegetation.terrain_changes` (2), `vegetation.daily` (3); no depende del orden de registro.
- **Edificios sin quien ocupe celdas:** con el puerto neutro, `Buildings` sigue `null`; con uno real, `Building` y `Storage` ocupan y `Footbridge` no.
- **Deuda:** TD-521 pagada en la rama; TD-437, TD-445 y TD-446 (`GameSession.cs`) siguen en espera, sin disparador cumplido.

## Fusión con `main`
`main` ha avanzado (terraformación 050c, hidrología 052). La fusión de texto es limpia. El cambio de `terraforming.confirm` a la versión 8 no toca la firma que usa `SessionVegetationTests`. No compilado sobre la fusión: lo cubre la batería de la principal.

## Lo que queda apuntado (no se puede cerrar en la rama)
| Qué | Por qué | Destino |
|---|---|---|
| Soak de 10 días y línea base | Los pasa la principal, con OK del usuario | Cierre de la 029 |
| Hierba bajo el tablero de una pasarela | Falta `IRoadDecks` (caminos 010d-1) | Montaje 031a, en sus criterios |
| La materia orgánica de la hierba ni se guarda ni entra en el hash | No hay sistema de suelo ni épica | «Después del MVP» de la épica de vegetación |
| Topes de 20 ms y 20 MB | `[PREGUNTA: aplicada la recomendada]` | Cierre de la 029 |

## Para la principal
- Cerrar TD-521 en `deuda-tecnica.md`: la rama no toca el registro.
- Poner la 029 como «Implementada» en la tabla de `production/epics/vegetacion.md`.
- La regla 24 de la especificación aprobada dice «Vegetación no tiene procesos por paso»; la 029 añade uno porque la regla 21 lo pide. Ajustar la frase con el OK del usuario.
- El punto del día 1 12:00 de `sesiones.md` cambia (la ficha da `1622e6deff71784a`, medido antes de integrar terraformación 050c e hidrología 052): volver a medirlo sobre `main` tras integrar.
