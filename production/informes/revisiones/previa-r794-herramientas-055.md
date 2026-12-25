# Revisión previa: r794-herramientas-055 (`main...sesion/r794-herramientas-055`, `8b5ff672`)

> **Fecha**: 2026-12-25 · **Sesión**: r798 (solo lectura, sin `dotnet` ni subagentes) · **Pasada**: 2.ª, repaso de los arreglos `779eb151..8b5ff672`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

El código cumple CA-H055-1, 2 y 4. Solo quedan dos comentarios que la rama deja falsos.

## Hallazgo abierto
1. **Menor** · dos comentarios dicen lo contrario de lo que hace ahora el código: con el diálogo abierto, Intro lo acepta y **descarta el plano**.
   - `src/Game/Tools/RoadToolNode.cs:88`: «Enter confirms nothing and no key reaches the magnet».
   - `src/Game/Tools/TerrainToolNode.cs:56`: «so that it does nothing while a dialog is open».
   - Escenario: quien toque estas herramientas da por hecho que Intro es inocuo con el diálogo abierto.
   - La ficha los anota como «Pendiente» por el tope de archivos. Según «Antes de integrar, todo lo solucionable» (punto 3), el tamaño no los convierte en deuda.
   - Arreglo: con ellos la rama toca 7 archivos de producción, así que va como historia de arreglo en esta misma rama (p. ej. 055b, 2 archivos, solo comentarios), sin test. Texto propuesto: «While its dialog is open, Enter accepts it instead of confirming the plan» (en caminos, añadir «and no key reaches the magnet»). Actualizar después «Pendiente» y «Revisión de código» de la ficha.

## Deuda solucionable
- La del hallazgo 1.

## Cerrados de la 1.ª pasada
- **Intro con el diálogo abierto** (medio): `DialogInputGuard.Confirm` lo acepta y da la tecla por usada; las dos herramientas la marcan como gestionada, así que no confirma el trazo ni descarta dos veces. El botón y la tecla pasan por `ToolPanel.Accept`. Test (`779eb151`) antes que implementación (`32009b9e`).
- **Frase de la ficha** sobre quién recibía Enter: corregida, igual que la que daba por bueno que Intro no hiciera nada.

## Comprobado y conforme (por lectura)
- **Foco**: `_Input` suelta el botón (del panel o del diálogo) antes que la interfaz; Intro no activa «Conservar» ni reabre el diálogo. El eco se ignora en las dos herramientas.
- **Con el diálogo abierto**: el imán y la cámara siguen sin recibir teclas (`Delivers`), Esc y clic derecho lo cierran y conservan el plano.
- **Campos de texto**: `LineEdit` y `TextEdit` conservan todas las teclas. Hoy no hay ninguno en `src/Game` ni otro `IModalDialog` que `ToolPanel`, tampoco en `main`.
- **Fusión**: `main` ha cambiado desde la base (104, 105 y 108, esta en `ToolPanel.cs`); `git merge-tree` la une sin conflictos. No he compilado la unión.
- **Deuda registrada**: `comprobar-deuda` da TD-534 (ya con historia, render 041) y TD-333 (disparador sin cumplir).
- No he ejecutado tests: el verde es el que declara la ficha.

## Pendiente que no es hallazgo
- CA-H055-3 y CA-H055-4 en pantalla: captura del usuario.
