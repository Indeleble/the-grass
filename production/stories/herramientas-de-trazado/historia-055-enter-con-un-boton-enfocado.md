# Historia 055: Enter termina el trazo aunque un botón tenga el foco

> **Épica**: herramientas-de-trazado · **Estado**: Implementada (sesión r794, rama `sesion/r794-herramientas-055`; antes Lista, 2026-12-24, sesión r759: 2 archivos de producción contados contra `main`; la guarda de Enter del diálogo ya está en `main`, no espera a r747) · **Capa**: Presentación (Game) · **Tipo**: UI · **Estimación**: S
> **Origen**: hallazgo M1 de `production/informes/revisiones/retro-interfaz-2026-12-20.md` (revisión retroactiva de la 018a-1). `GodotInputAdapter.cs:112-135` impide que un control enfocado se quede con Espacio, Tab y las flechas (`IsNavigationKey`), pero no con Enter ni con Enter del teclado numérico; `RoadToolNode.cs:97-114` lee Enter en `_UnhandledInput`. Ningún archivo de `src/Game` fija `focus_mode`, así que los botones del selector y del panel se quedan el foco al pulsarlos con el ratón y Enter los activa en vez de cerrar el trazo.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0017 (aprobado)

## Criterios de aceptación
- [x] (`FocusedControlKeysTests`; el cableado del adaptador, con la sonda de «Evidencias») CA-H055-1: con un botón enfocado (por ejemplo «Deshacer» tras pulsarlo con el ratón), Enter y Enter del teclado numérico llegan a la herramienta y cierran el trazo; el botón no se activa. Se decide en un predicado sin Godot, en `Presentation/Input`, sobre los códigos de `KeyCodeMap`, con test: `Enter` y `NumpadEnter` quitan el foco al control; `Space`, `Tab` y las cuatro flechas los consume el adaptador como hoy; otra tecla, ninguna de las dos cosas. **Enter no se marca como gestionado**: las herramientas lo leen en `_UnhandledInput` (`RoadToolNode.cs:243-244`, `TerrainToolNode.cs:151-152`), así que añadirlo sin más a `IsNavigationKey` lo perdería. El adaptador llama a `ReleaseFocus()` sobre el control enfocado y deja pasar el evento.
- [x] (`For_KeyInATextField_IsLeftToTheField`) CA-H055-2: en un campo de texto (`LineEdit`, `TextEdit`) Enter sigue siendo del campo (no cambia).
- [ ] CA-H055-3 (captura pendiente del usuario): pulsar «Deshacer», hacer dos clics en el valle y pulsar Enter cierra el trazo y no deshace otra vez. La sesión comprueba antes en ejecución si un clic en el valle quita el foco al botón y lo anota en la ficha.

## Archivos
Producción: 2, contados contra `main` en `9b27c417`:
- `src/Game/Input/GodotInputAdapter.cs`
- `src/Presentation/Input/FocusedControlKeys.cs` (nuevo: el predicado)

**Lo que falla hoy**: (comprobado contra `main` `af97825f`, r788, sin ejecutar) `GodotInputAdapter.cs:111-115` y `:134-135` no tratan Enter, así que el botón enfocado lo usa y la herramienta no lo recibe. Con el diálogo de descartar abierto, Enter sigue sin confirmar nada (`DialogGuard?.Confirm`, ya en `main`: `RoadToolNode.cs:244`, `TerrainToolNode.cs:152`): se comprueba en la captura.

## Dependencias
Ninguna. Cierra el hallazgo M1 de `hallazgos-abiertos.md`; la 018a-1 no pasa a `Hecha` hasta que se integre.

## Evidencias
**Fallo inicial** (con solo las firmas; `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~FocusedControlKeys" -m:1`):

```
FocusedControlKeysTests.For_ConfirmKeyWithAControlFocused_ReleasesTheFocus / For_NavigationKey… / For_OtherKey… / For_KeyInATextField… [FAIL]
System.NotImplementedException : The method or operation is not implemented.  (FocusedControlKeys.For)
Con error: 19, Superado: 0, Total: 19
```

**Verde final** (sobre `bae0aca0`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 2428/2428; Simulation 9473 pasan, 1 omitido, 0 fallan. `dotnet build` sin warnings, `dotnet format --verify-no-changes` y `comprobar-premisas` limpios. No toca `Simulation` ni `data/`: sin lentas ni soak. Una pasada anterior de Presentation falló en `StepClockTests.…AllocatesNothing…(5)` (TD-520, ya registrado; solo pasa 13/13 y la pasada final está en verde).

**Comprobación en ejecución del foco** (CA-H055-3): el arranque del juego pidió una confirmación que sin usuario se canceló, así que **no se ha hecho dentro del juego**. Se comprobó en Godot 4.7.2 headless con una escena mínima desechable (un botón y un nodo que suelta el foco en `_input`), no conservada:

```
after click on button: focused=true presses=1
after click outside: focused=true
release=false key=Enter presses=1 unhandled=1 focused=true
release=false key=Kp Enter presses=1 unhandled=1 focused=true
release=true key=Enter presses=0 unhandled=1 focused=false
release=true key=Kp Enter presses=0 unhandled=1 focused=false
```

Un clic fuera de todo control **no** quita el foco. En esa escena, sin el arreglo, Enter activaba el botón y además llegaba a `_UnhandledInput` (la ficha decía que la herramienta no lo recibía; en el juego no se ha observado). Con el arreglo el botón no se activa y el evento llega.

**Deuda**: TD-333 (CARPETA): su disparador (`InvariantGlobalization`) no se ha cumplido.

**Capturas** (pendiente del usuario, CA-H055-3): pulsar «Deshacer», hacer dos clics en el valle y pulsar Enter; debe cerrarse el trazo y no deshacerse otra vez. Repetir con Enter del teclado numérico. Con el diálogo de descartar abierto, Enter no debe confirmar nada.

## Revisión de código
Autorrevisión de la sesión r794 sobre `bae0aca0` (la revisión independiente previa a integrar sigue pendiente): sin defectos. Comprobado: los códigos del predicado coinciden con los de `KeyCodeMap`; Espacio, Tab y flechas se consumen como antes y siguen emitiendo `KeyPressed`; `LineEdit`/`TextEdit` (también el interno de un `SpinBox`) conservan todas las teclas; Enter no se marca como gestionado; con modificadores, eco o al soltar se suelta el foco igual, sin efecto si ya no hay control enfocado. Sugerencia pendiente: ninguna.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (CA-H055-3, pendiente del usuario)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
