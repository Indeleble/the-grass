# Revisión previa de `sesion/r922-100` (herramientas 100 y 100b)

Fecha: 2026-12-27 · Alcance: `git diff main...sesion/r922-100`
- 100: sesión r923-previa-r922, `095bf7790`..`2dea209f5`, más `e27530b9d`.
- 100b: sesión r934-previa-r922, `96ab4848f`..`e07e4f9dd` (incluidos los tests de `96ab4848f`).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-27): `16977a6ac` cierra m2 y m3 (solo tests, 32/32) y `2f1c06c97` en `main` cierra m4. Las dos historias, aprobadas para integrarse juntas.

- **100: aprobada.** m1 cerrado en `e27530b9d` (repaso corto de la principal, 2026-12-27).
- **100b: sin defectos en el código de producción.** Quedan tres menores: m2 y m3 de tests, m4 de una ficha. Caben en la vía corta; con ellos cerrados, las dos historias se integran juntas.

# Historia 100b (r934)

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas. `comprobar-deuda.ps1 -Rama`: nada abierto. `comprobar-premisas.ps1 -Ruta src/Presentation/Tools`: sin hallazgos.
- Árbol de r922 limpio; `git merge-tree` con `main` (`afeedddc9`), sin conflictos.
- No se ha compilado ni pasado ningún test (lo pide el encargo): el fallo inicial y el verde final son los que anota la ficha.

## Hallazgos

### m2 · menor · el test del plano devuelto puede pasar sin que se reenvíe nada · ABIERTO
- `TerrainPlanControllerTests.StrokeSizes.cs`, `APlanRejected_ComesBackWithTheSizeOfEachStroke`: `Send()` devuelve `Inbox.Submitted[^1]` sin comprobar que hay una orden nueva.
- Escenario: si el plano devuelto deja de poder confirmarse, `again` es la misma orden que `sent` y las dos comparaciones pasan. El fallo inicial demuestra que hoy sí se reenvía; el hueco es para regresiones.
- Arreglo: `Assert.Equal(2, _game.Inbox.Submitted.Count)` tras el segundo envío.

### m3 · menor · ningún test comprueba el ancho vigente en la región (mitad de CA-H100b-7) · ABIERTO
- `TerrainPlanController.cs:235`, `Math.Max(widthMm, _tool.Trench.WidthMm)`. El criterio pide cubrir el trazo más ancho **y** el valor vigente. En los dos tests de ancho (`…_HoldsAStrokeWiderThanTheOption` y `…_CoversTheWidthOfTheBand`) el trazo ya lleva el ancho grande.
- Escenario: si alguien deja solo `widthMm`, no falla ninguno, y tras ensanchar la región ya no incluye los trozos de lo que se va a dibujar.
- Arreglo: trazo de 2 m en z = 58, ensanchar nueve pasos después de terminarlo y comprobar que la región contiene el trozo 9.

### m4 · menor · la ficha 088b sigue diciendo lo contrario · ABIERTO
- `historia-088b-controlador-de-la-herramienta-de-terreno.md:76` («vuelve con el ancho y la profundidad actuales») y `:77` («falta historia»). CA-H100b-6 dice que cierra esa pregunta, pero la ficha no se ha tocado; r922 no la tiene reclamada.
- Arreglo: anotar en las dos líneas que lo resuelven la 100 y la 100b. Lo puede hacer la principal.

## Comprobado y sin hallazgo
- **Tercer archivo (`TrenchOptions.cs`).** `StrokeOf` usa el `Size` del trazo y, si no tiene, el vigente. Lo comparten la consulta, el comando y el dibujo, así que la regla está en un solo sitio. Está justificado en la ficha; son 3 archivos de producción.
- **Consulta y comando.** Un trazo de dos o más puntos siempre lleva `Size`, así que el valor vigente no llega al comando. Los de un punto no entran.
- **Cambiar una opción sin poner punto.** Sube la versión y se vuelve a preguntar, pero el plano montado es igual.
- **Región.** Un plano vacío o de un punto no falla (`Max` de nulos da nulo, y queda 0). La caché por versión vale: cambiar la opción sube la versión.
- **Fantasma.** Sale del último punto con el valor vigente, también con otro ancho en curso. Solo se rehace si cambian la versión o el cursor.
- **Test cambiado.** `AfterConfirmingAndAfterDiscarding_TheNextTrenchKeepsTheOptions` elige ahora las opciones antes de dibujar. Es correcto: antes fijaba que un trazo terminado tomara el valor nuevo, lo contrario de la regla 6. Sigue comprobando que las opciones se conservan (regla 9) y la profundidad enviada.
- **TDD.** `96ab4848f` (tests) va antes de `c7e77df8a`; 7 fallos por aserción. El fantasma y CA-H100b-9 ya pasaban y la ficha lo declara.
- **Arquitectura.** Solo Presentation, sin Godot ni valores de diseño. Hash y soak: no aplica.

## Capturas (las acepta el usuario)
- `01-ensanchada-2-a-4-en-quiebro-con-fantasma.png`: coincide con la ficha. Primer tramo fino, segundo más ancho, fantasma con el ancho nuevo y etiqueta 4.0 m · 1.00 m. Ampliada, la esquina recta de la banda ancha asoma un poco bajo la fina: es la unión sin cierre ya decidida.
- `02-ahondada-a-mitad-en-ladera.png`: coincide. Mismo ancho en los dos tramos y etiqueta 2.0 m · 2.00 m. La imagen no muestra el escalón del fondo; lo prueba CA-H100b-4.
- Ajeno al cambio: los costes salen sin formato (`terraforming_cut:…`), que es la 088e2; y la trama del fantasma se ve lisa en parte del tramo de 4 m de la 01. La rama no toca cómo se pinta la trama; que lo mire el usuario.

## Deuda que queda apuntada (no se puede cerrar aquí)
- Zona más oscura donde se solapan las piezas: historia 101. Zanja en cola que no se ve en el mundo: historia 117 (`Lista`).
- Fondo medido de nuevo en la unión y cuña exterior sin cerrar: dos `[PREGUNTA: aplicada la recomendada]` de la ficha, decisión del usuario.

## Para la principal
- La 099 ya está en `main`: solo m2, m3 y m4 frenan el par. La 100 y la 100b se integran juntas, y la 100 no pasa a `Hecha` antes que la 100b (comparten captura).
- Las fichas 088d2 y 089b ya recogen la fuente de valor por subherramienta (CA-H088d2-7 y CA-H089b-100).

# Historia 100 (r923)

### m1 · menor · ningún test comprobaba que el corte conserva las anclas · CERRADO (`e27530b9d`)
- `PlanHistory.cs`, `StrokeCut`: lo cubre `ACut_KeepsTheAnchorOfTheJoint_OnBothStrokesAndAfterUndoingIt`.

## Comprobado y sin hallazgo
- **Corte y separación mínima (CA-1 a CA-4).** El valor se lee desde el segundo punto; con uno lo fija y con dos o más corta si es distinto. Un clic demasiado cercano no corta ni deja paso.
- **Deshacer, rehacer y Esc (CA-5, CA-6, CA-7, CA-11).** El corte es un solo paso. Con un plano devuelto detrás, quita el trazo por referencia. Reabrir y cortar se deshacen en orden.
- **Caminos (CA-9).** Solo `TrenchOptions` registra una fuente, con el plano de terreno (`ValleyView.cs:189`). Sin fuente, `Size` es nulo y nada cambia.
- **TDD y alcance.** `095bf7790` va antes de `da9054fb8`, con fallos de aserción. Los 4 archivos previstos, solo Presentation.
- **Estado intermedio.** La 100 sola enviaba lo ya puesto con el ancho nuevo; la 100b lo resuelve.
