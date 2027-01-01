# Revisión previa: r808-herramientas-091 (`main...sesion/r808-herramientas-091`, `e080317d`)

> **Fecha**: 2026-12-25 · **Sesión**: r809 (solo lectura, sin `dotnet`, Godot ni subagentes) · **Pasada**: 1.ª

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo
- `comprobar-premisas`: sin hallazgos. `comprobar-historia -Rama`: 1 historia, sin problemas.
- `comprobar-deuda -Rama`: EXACTA solo TD-534; 17 de CARPETA (`src/Content/`) y ninguna trata de lo que cambia la rama.
- `git merge-tree` con `main` (`37f3a134`): sin conflictos. Árbol de la rama limpio.
- El verde (rápidas y lentas de `Content`, `Session` y `SimCli`) es el que declara la ficha: aquí no se ha ejecutado ninguna prueba.

## Cableado de `ValleyView.cs` (solo leído; nadie lo ha visto en el juego)
- `:175`: `terrainPlan` nace con `DrawingTool(game.Content).MinTerrainPointSpacingMm`; `:167`: `roadsPlan` sigue con `Rules.MinNodeSpacingMm`. Son los dos únicos `new ToolPlan` de `src/`.
- No están cruzados: `terrainPlan` va al selector (2.º parámetro, el del terreno), a `TrenchOptionsOf` y a `TerrainTool`, cuyo `Plan` recibe `TerrainToolNode`; `roadsPlan` va a los caminos y al imán.
- No añade un fallo de arranque: `TrenchOptionsOf` ya leía la misma tabla del mismo `game.Content` dos líneas después.
- El valor llega siempre positivo a `ToolPlan`: el esquema exige la clave y 0,1–10 m, o sea 100–10 000 mm.
- Con el dato base (2 m) el juego se comporta igual que antes: 2000 mm en los dos planos.

## Resto del cambio
- **Datos**: clave obligatoria, con rango y `x-class`; ningún otro archivo del repositorio define esta tabla sin la clave. Es tabla de presentación: fuera del hash y del guardado.
- **Conversión a milímetros**: redondea al más cercano, con test en los dos extremos y con fracción de milímetro.
- **Separación mínima (0,1 m)**: ni el evaluador (`TrenchPlan.Dig`), ni `StrokeBand` ni la orden exigen una distancia entre puntos. Si un quiebro no cabe, `Outline` dibuja las piezas sueltas en vez de fallar.
- **Doble clic**: `RoadToolInput.Click` termina el trazo por el evento, sin depender de la separación.
- **TDD**: `test` (`2787419b`) antes que `feat` (`375238ea`), con aserción que falla (esperado 2, real 0); el renombrado va en un `refactor` aparte (`832757f0`). Los dos tests de la zanja a 0,1 m son de caracterización y la ficha lo dice.
- **Alcance**: 5 archivos de producción, los de la ficha.

## Queda apuntado (no se puede ahora)
- **TD-534** (faldón del mapa, `ValleyView.cs`): historia render 041, `Lista`. Pide `MapSkirt.cs`, medida en reposo y captura; la rama no toca el faldón.
- **Área con puntos a 0,1 m**: criterio ya escrito en la 089a; el evaluador aún no admite áreas.
- **Decisión del usuario**: el valor (2 m) y el rango (0,1–10 m) son propuesta de la ficha, marcada `[PREGUNTA]`.

## Para la principal, al integrar
- Épica, fila 091: dice «Lista (tras 088c y 089a)» y depende de «088c, 089a»; pasa a `Implementada` y la 089a deja de ser dependencia (la ficha dice 088a y 088c).
- `hallazgos-abiertos.md`: cerrar el 17 de r322.
- Glosario: fila `min_terrain_point_spacing_m`. Tabla «Parámetros» de la especificación: solo con OK del usuario.
- Comprobación barata en la próxima prueba con el MCP: en la zanja, un clic a menos de 2 m del último punto no añade punto y uno a más de 2 m sí.
