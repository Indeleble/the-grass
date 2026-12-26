# Revisión previa: r838-veg-029 (`main...sesion/r838-veg-029`, `f12a06bc`)

> **Fecha**: 2026-12-26 · **Sesión**: r839 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 2.ª (la 1.ª, sobre `b8cf67b5`: H1-H3)
> **Historias**: vegetación 029 (la hierba en la partida), montaje 041 (los sistemas del terreno salen del constructor) y 042 (neutros de colonos y constructor de terraformación)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

H1, H2 y H3 están cerrados. Queda un `using` sobrante (H4), que trae el refactor de la 042. Borrar una línea.

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-historia.ps1 -Rama`: 3 historias, sin problemas. `validar-docs.ps1`: 0 errores. Árbol limpio; se fusiona con `main` sin conflictos de texto.
- `comprobar-epicas.ps1`: 1 desfase (tabla de vegetación, 029 «Bloqueada»); es de la principal.
- Tests y build: **no los he ejecutado**. Según las fichas: rápidas 2492 y 9879, 1 omitido, 0 fallan; 34 lentas de `Session` y `Vegetation` pasan; build sin avisos.

## Hallazgo abierto

### H4 (menor): alias `using` sobrante en el archivo nuevo de la 042
- **Dónde:** `src/Simulation/Session/AbsentSettlerPorts.cs:6`, `using WaterWithdrawal = TheGrass.Simulation.Settlers.Needs.WaterWithdrawal;`.
- **Por qué sobra:** en `AbsentPorts.cs` deshacía la ambigüedad con `TheGrass.Simulation.Water.WaterWithdrawal`. El archivo nuevo no importa `Water`, y el nombre ya sale de `using TheGrass.Simulation.Settlers.Needs;` (l. 5). El compilador no avisa porque el nombre se resuelve por el alias.
- **Arreglo:** borrar la línea, en commit `style` o `refactor` aparte, y compilar.

## Cerrado en esta pasada
- **H1 (edificios sin quien ocupe celdas):** `SessionVegetation` lee `SessionPorts.StockpileObstacles`. `Building` y `Storage` ocupan y `Footbridge` no; con el neutro, `Buildings` sigue `null`. `FreeCells.IsFree` y `FreeSoilMap` pasan por el mismo `IsBuiltOn`. El test llegó antes (`3cfdbd1f`) y la ficha anota la aserción que fallaba. La petición desde varios hilos queda escrita en `IStockpileObstacles`.
- **H2:** fuera los `using` de entonces y el nombre completo de `HerbaceousSavingTests.cs`. Repasados los `.cs` de la rama: solo queda H4.
- **H3 (TD-521):** la 042 lo paga en la rama. `AbsentPorts.cs` baja a 126 líneas; el constructor de `SessionTerraforming`, a unas 30, con el mismo orden de construcción y los mismos argumentos. El de `GameSession` (66 líneas) queda justificado en la ficha 041, y la clase tiene 300.

## Lo que se pidió mirar en especial (sin cambios desde la 1.ª pasada)
- **Guardado y carga:** copian las tres capas; la carga comprueba versión, celdas y rangos, no cambia nada si falla y rechaza por su nombre un guardado sin la sección.
- **Seguir tras cargar:** el agua por celda se guarda; la cercanía y el suelo por trozo se recalculan.
- **Hash:** sección `vegetation.herbaceous` con recuento delante. Los arreglos no lo cambian con el puerto neutro (por lectura; SimCli no se ha repetido).
- **Orden en el paso:** `terrain.changes` (fase 1), `vegetation.terrain_changes` (2), `vegetation.daily` (3); no depende del orden de registro.
- **Deuda:** TD-437, TD-445 y TD-446 (`GameSession.cs`) siguen en espera, sin disparador cumplido.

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
