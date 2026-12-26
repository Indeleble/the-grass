# Revisión previa: `sesion/r882-datos-139` (herramientas 139, datos de Editar)

Fecha: 2026-12-26. Sesión `r886-previa-r882`, solo lectura. Diff `main...sesion/r882-datos-139` en `e719d22d` (8 archivos, 4 commits). Sin compilar ni pasar tests (encargo).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2

## Filtro sin modelo
- `comprobar-historia.ps1` (139): sin problemas.
- `validar-docs.ps1`: 0 errores, 0 avisos.
- `comprobar-deuda.ps1 -Rama`: 17 CARPETA en `src/Content`, ninguna EXACTA; la rama no cumple ningún disparador.
- `git diff --check`: limpio.
- Premisas, batería y formato: no repetidos; constan en la ficha (verde final).

## Hallazgos

### H1 (medio): falta Mayús+Supr en Editar
`data/game/controls/controls.jsonc:162-163` solo asigna `Delete` sin modificadores a `edit_delete`.

La especificación aprobada `interfaz/camara-y-controles`, fila «Editar (4)» (`especificacion.md:179`), pide «Supr: borrar nodo · **Mayús+Supr: borrar segmento**». `herramientas-de-trazado/pruebas.md:203` (CA-52e) lo exige: clic, clic sobre B–C y Mayús+Supr borra el segmento. La historia cita la regla 15 de cámara y controles, y el usuario quiere borrar por tramos y nodos.

Escenario: en Editar, con el tramo B–C seleccionado, Mayús+Supr no resuelve ninguna acción (`src/Presentation/Input/ActionResolver.cs:71` exige los mismos modificadores y `Delete` no es tecla de movimiento). La 140 y la 141 no lo nombran, así que quedaría sin destino.

Arreglo propuesto, dentro de la rama: segunda asignación `{ "action": "edit_delete", "context": "edit", "input": "Delete", "modifiers": ["shift"] }`, con su test antes en `RoadEditControlsDataTests`, y anotarlo en CA-H139-2. Supr sigue borrando lo seleccionado, nodo o tramo (CA-H133-1 y 2), y nunca el camino entero (CA-H133-4). Si en vez de esto se quiere que Mayús+Supr sea una acción aparte o no exista, es una decisión sobre una especificación aprobada: `[PREGUNTA]` en la ficha y propuesta para la principal.

### H2 (menor): doble de test copiado por tercera vez
`tests/Presentation.Tests/Tools/RoadEditControlsDataTests.cs:46-51` repite la clase `Always : IActionConditions` de `RoadMagnetControlsDataTests.cs:61` y `TerrainToolControlsDataTests.cs:54`.

Escenario: un cambio en `IActionConditions` obliga a tocar tres copias iguales. Arreglo: un doble compartido en `tests/Presentation.Tests` y usarlo en los tres (commit `refactor(...)` aparte; los tests no cuentan para el límite de archivos).

## Comprobado sin hallazgos
- `min_selection_radius_px` = 8, rango 4–20, obligatorio en el esquema: coincide con `radio_seleccion_min_px`. Tests de extremos, fuera de rango y clave ausente. Su sitio en `drawing.jsonc` está marcado `[PREGUNTA]`.
- Contexto `edit` de nivel 4, solo en `roads_edit`; `Delete` no choca con otra asignación de ese perfil.
- Glosario actualizado y dentro de los reclamos.
- TDD: `6a80ced8` (test y firma) antes de `f6072bb0`; el fallo inicial anota las aserciones.
- Clave nueva sin migración: datos de presentación, justificado en la ficha.
- Que nadie consuma aún el radio ni `edit_delete` es lo previsto (historia 140).

## Para la principal (no es de la rama)
- La tabla de la épica sigue con la 139 en `Lista` (`production/epics/herramientas-de-trazado.md:243`): actualizar al integrar.
