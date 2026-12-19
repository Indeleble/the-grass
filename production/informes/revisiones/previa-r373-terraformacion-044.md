# Revisión previa: r373-terraformacion-044

> **Fecha**: 2026-12-19 · **Revisor**: sesión r374-previa-r373 (solo lectura, Opus) · **Diff**: `main...sesion/r373-terraformacion-044` (3 commits: `e34cbccc` test, `b03738c0` feat, `be73336e` ficha)
> **Historia**: `production/stories/terraformacion/historia-044-conectar-el-corte-de-afloramientos.md` · **Origen**: medio «`LiveOutcrops.Cut` sin conectar» de `2026-12-19-terraformacion-revision-independiente.md`

## Filtro sin modelo
- `comprobar-premisas.ps1` (desde el worktree de r373, rutas relativas): `ApplySegmentHandler.cs` y `SessionTerraforming.cs` sin hallazgos.
- Último registro de batería: `2026-12-19-bateria-b.md` (PASS, `cc04f63f`), anterior a la rama. No he compilado ni pasado tests (otra sesión compila); me apoyo en el Verde final de la ficha.

## Lo que está bien (comprobado leyendo)
- **Recorrido de la columna**: `TakeRockFromOutcrops` (`ApplySegmentHandler.cs:93-120`) sigue el mismo orden que `TerrainGrid.DigCell` (`TerrainGrid.cs:247-257`): rellenos de arriba abajo, capa superior, fondo; se lee antes de `editor.Apply`, con la columna intacta, y tras `Validate` (`CanApply`), así que no hay corte de volumen sin excavación. Suelo y roca se separan por estrato con `Substrate.IsRock`; el tramo mixto suelo/roca pasa solo la parte de roca.
- **Base y volumen**: el recorte por la base y el tope a 0 los hace `LiveOutcrops.Cut` (`Outcrops.cs:60-61`): `max(0, top − max(bottom, base))`, `Math.Min(left, …)` con `checked`. Todo en enteros (`long` de cm³, 400 cm³ por unidad, la misma constante que usa generación en `MapFinishing.cs:105`): sin redondeos. Bajo la base no descuenta (regla 7, línea 136 de la especificación; CA-68b).
- **Varios afloramientos y determinismo**: `Cut` resuelve el afloramiento por celda; la resta con tope en 0 es independiente del orden de las celdas. `TerrainEditor` rechaza celdas repetidas (`TerrainEditor.cs:188`), así que no se cuenta dos veces una columna. Reaplicar o reanudar: `IsPendingWork` solo deja aplicar un tramo `Pending` una vez; cancelar no toca el handler (la roca ya cortada no vuelve, coherente con la regla 7).
- **Guardado y hash**: `LiveOutcrops` ya estaba en `SessionTerraforming.States` y en el hash; la carga muta la misma instancia que recibe el handler. El test de CA-H044-2 no es tautológico: hash del estado real antes/después de cortar fuera y dentro del afloramiento, y exportar/importar en una instancia nueva.
- **CA-H044-3**: los dos tests que pasan desde el inicio son guardas reales: el de suelo fallaría si el handler pasara a `Cut` el intervalo de suelo; el de fuera, si se perdiera el filtro por celda (que también hace `Cut`).
- **Fallo inicial**: coherente con el código previo (sin llamada a `Cut`): 96 000 000 y 98 000 000 frente a 100 000 000 (1 m y 0,5 m de una celda de 4 m²) y `NotEqual` del hash. Test en commit anterior a la implementación.
- **SimCli día 1**: `tools/SimCli` no crea órdenes ni tramos (sin `WorkOrder`/`ApplySegment`), y el ejecutor de validación solo aplica tramos confirmados: el hash del día 1 no cambia.
- **Ficha**: 2 archivos de producción, Evidencias con Fallo inicial y Verde final, `## Revisión de código` escrita.

## Hallazgos

### M1 (medio): el cableado de la sesión no tiene test; el defecto original puede volver en silencio
`SessionTerraforming.cs:136` es la única línea que conecta `Outcrops` y `_materials.Substrates`, y el constructor los acepta opcionales con `null` = sin afloramientos (`ApplySegmentHandler.cs:16-17`, `:95-98`). Escenario: un refactor de `Handle` o un montaje nuevo omite los dos argumentos; compila, todos los tests de la rama siguen en verde (montan el handler a mano) y el volumen vivo vuelve a no bajar nunca en partida, que es exactamente el hallazgo que origina la 044. La propia ficha lo deja «pendiente». Arreglo: un test a nivel de sesión (partida con un afloramiento, encargo de corte en modo validación, un paso) que compruebe `SessionTerraforming.Outcrops.VolumeOf` tras aplicar. Opcional: hacer los dos parámetros obligatorios juntos, o agruparlos en un solo parámetro, para que no pueda pasarse uno sin el otro.

### m1 (menor): la roca de un relleno cuenta como roca del afloramiento
`ApplySegmentHandler.cs:108-112` llama a `TakeRock` también sobre los rellenos (`FillFromTop`), y `Cut` solo recorta por la base, no por la cota original del afloramiento. Escenario: un relleno con sustrato de roca sobre una celda de afloramiento (posible si el sustrato del relleno del modo validación o un comando de mod es roca; `RockFaces.cs:73` ya contempla rellenos de roca) y luego un corte de ese relleno: el volumen del afloramiento baja aunque su roca nativa sigue intacta, contra la regla 7 («rellenar encima no lo cambia»: lo puesto encima no es del afloramiento). Repetido, el afloramiento «desaparece» con su roca en su sitio. En partida normal la piedra no rellena (`EarthBalance.cs:12`), de ahí menor. Arreglo: en el bucle de rellenos solo bajar `level`/`left`, sin llamar a `Cut`; test con relleno de granito sobre la celda.

### m2 (menor): falta el test del tramo mixto suelo/roca
Todos los tests usan una columna de un solo sustrato (`Flat(top)` pone el mismo en capa superior y fondo). El recorrido por estratos (`level - inTopLayer`, `left - inTopLayer`, rellenos de suelo encima) no tiene ningún test: un error de cota en el paso capa superior → fondo pasaría en verde. Arreglo: un caso con capa superior de limo de 0,5 m sobre fondo de granito y corte de 1 m (debe descontar solo 0,5 m de roca), y otro con relleno de suelo encima.

## Notas sin hallazgo
- Constructor con 9 parámetros: excepción heredada, justificada en la ficha.
- Soak no medido por orden de la principal; el día 1 no corta roca, así que el punto 1 12:00 no cambia.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
