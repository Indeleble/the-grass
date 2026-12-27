# Revisión previa: r994-152 (historia 152)

> Revisor: `r996-previa-r994`, solo lectura, 2026-12-27. Diff `main...sesion/r994-152` en `818aa529d`, cruzado con `sesion/r992-089b` en `0b7499a67`. Sin compilar ni ejecutar tests: lo de los tests sale de leer el código.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (2026-12-27, vía corta: solo tests): el hallazgo 1 está arreglado como se pedía en `AreaSightTests.cs` y `TerrainToolKeysTests.cs`, con la 089b ya en la rama. `Presentation.Tests` 3170/3171; falla solo `PlanTriangulationSpeedTests` por carga, aceptado por el usuario (`baterias/2026-12-27-bateria-d.md`).

## Hallazgos
1. **Medio. Al juntarla con la 089b fallan dos casos de test, sin conflicto de git que avise.** La 152 hace que `SelectSubTool(1)` (Nivelar) devuelva `false`, y dos tests nuevos de la 089b exigen `true`:
   - `tests/Presentation.Tests/Tools/AreaSightTests.cs:272` (`NextToTheCursor_ASubToolThatDrawsNothing_WritesNothing`).
   - `tests/Presentation.Tests/Tools/TerrainToolKeysTests.cs:40`, caso `LevelSubTool` (`TheKeys_AreOfTheSubToolsThatTrace`).
   - **Escenario**: se integran las dos ramas; cada una está en verde por separado y `main` queda en rojo.
   - **Arreglo**: integrar antes la 089b (ya aprobada), traer `main` a `sesion/r994-152` y, en esos dos tests, poner Nivelar con `_selector.Options(ToolKind.Terrain).SubTool = SubTool.Level` en vez de elegirla. El `set` es `internal` y el proyecto de tests ya lo ve. Así siguen comprobando que una subherramienta que no dibuja no escribe ni escucha teclas. Hay que reclamar los dos archivos, que hoy son de `r992-089b`, y pasar los tests de `Tools` con las dos historias juntas.

## Rellenar y la 089b
- **No queda apagado.** `Fill` no está en `ToolSelector.NotMadeYet` y la 089b no toca `ToolSelector.cs` ni `ToolPanel.cs`. La fusión simulada (`git merge-tree`) no da conflictos y conserva Rellenar encendido; un test de la 152 lo fija (`InlineData(SubTool.Fill, true)`).
- **Orden: primero la 089b, después la 152.** Al revés, Rellenar se ofrecería sin hacer nada, contra CA-H152-3.

## Comprobado al leer
- **CA-1**: los seis botones salen apagados. `HasSubTool` y `SelectSubTool` los rechazan, sin tocar el plano. `data/` no asigna hoy ninguna tecla a las subherramientas.
- **CA-2**: el motivo sale de `data/locale/{en,es}` y se vuelve a escribir al cambiar de idioma.
- **CA-4**: solo lo declara `NotMadeYet`; el panel y la subherramienta inicial lo leen de ahí.
- **Especificación**: cumple la regla 2 (control desactivado que dice por qué). Terreno ofrece las seis subherramientas (CA-56), aunque cuatro apagadas. Ninguna regla de `herramientas-de-trazado` fija con cuál se abre: Excavar es coherente.
- **TDD**: el commit del test va antes y la ficha anota las aserciones del fallo inicial. No cambia el hash.
- `comprobar-deuda.ps1`: la rama no toca archivos ni carpetas con deuda abierta.

## Decisión para el usuario (no es un hallazgo)
- Terreno se abre ahora en Excavar; antes, en Nivelar. Está marcada `[PREGUNTA]` en la ficha.

## Capturas
- **Enseñar `barra-terreno-motivo.png`**: Nivelar, Plano inclinado, Terraza y Muro apagados, Excavar y Rellenar encendidos, y «Aún no disponible» junto a Nivelar.
- `barra-caminos-motivo.png` también es correcta (Sendero y Pasarela apagados). El criterio pide las dos barras: va de segunda.
- En las dos, el motivo tapa en parte «Confirmar» mientras el cursor está encima: es el aviso flotante normal de Godot, no un defecto.
