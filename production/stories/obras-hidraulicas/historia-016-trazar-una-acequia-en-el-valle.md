# Historia 016: Trazar una acequia en el valle: dibujarla, confirmarla y que exista

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 27, 31 y 32
> **Estado**: Bloqueada (015g, 015h, 015i, 015e, 031 y 032; y hay que partirla: ver «Archivos»)
> **Capa**: Presentación
> **Tipo**: Visual (la lógica comprobable está en 014 y 015)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1240: «a nivel», continuar una acequia y dependencias; la duda de reabrir por el arranque queda resuelta, da igual por qué punta se retome); 2026-12-29 (r1141: el extremo desagua; r1137: ancho, hondo, toma y toma del río; r685: creada)

## Contexto
**Origen**: historia de cableado de la herramienta en el juego: con ella la acequia es **trazable** en el valle, con obra al instante. Va detrás de la 012 porque el juego usa la GPU, que hasta entonces rechaza los canales (002). El aspecto de la acequia construida es de la 017; aquí se ve el plano y se comprueba que la obra existe.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 27, 31 y 32 («La malla visible sigue la curva»; el fantasma de la base, regla 11); base (aprobada), reglas 2-7 y «Requisitos visuales y sonoros» (la rejilla nunca se ve, D37).
**Pruebas**: CA-28 (solo lo que hay en lo jugable mínimo: el trazo y su clase; el perfil dibujado queda fuera, ver la 014).
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0017 (aprobado), dibujo sobre el terreno; ADR-0029 (aprobado), raíz; ADR-0010 y ADR-0011 (aprobados).
**Ensamblados**: Game · **APIs de Godot**: `Node3D`, `Camera3D`, `_UnhandledInput`, lo que use `PlanDrawing`

### Qué hay hoy (leído en el código, `cda6f72d`)
- `ValleyView` crea en código el nodo, el plano, la sesión y el alimentador de caminos (`src/Game/Valley/ValleyView.cs:59`, `:134`, `:161`, `:191`) y da al selector el plano del terreno (`:198`); `ToolSelectorBar` y `ToolPanel` (`src/Game/Tools/`) ofrecen caminos y terreno. La 088c (herramientas-de-trazado) añade `TerrainToolNode` y `TerrainToolSession` con el mismo patrón: esta historia copia ese patrón.

## Criterios de aceptación
- [ ] **Coste del agua en el valle real** (revisión de la 012): con acequias trazadas en el valle, el sobrecoste del agua en la GPU respecto a no tenerlas cumple los topes de la 012. Las medidas de la 012 suponen un terreno irregular; con terreno liso salió +76 %.
- [ ] Cableado (por captura: no hay `Game.Tests`): con la herramienta de acequias, cada clic sobre el terreno coloca un punto, el doble clic termina el trazo, Intro y «Confirmar» confirman; deshacer, rehacer, descartar, Esc y clic derecho actúan sobre el plano de acequias. Al confirmar, en el paso siguiente la acequia está en el registro y sus caras en la rejilla (se comprueba con el volcado del estado del plano o un registro de depuración, sin texto en pantalla).
- [ ] **Cruce de una rambla o zanja poco profunda** (041): donde la orilla de abajo no queda más alta que el fondo, la acequia no se corta y pasa por dentro (9 % de los cruces de rambla, 1,3 % de los del río). El usuario decidió (2026-12-31) dejarlo así y revisarlo aquí, jugando; si no lo acepta, historia de arreglo.
- [ ] Con un plano de caminos o de terreno pendiente, la de acequias no lo toca (CA-03d de la base, por captura).
- [ ] Dibujo del plano (captura, la revisa el usuario): el trazo como una franja del ancho elegido **siguiendo la curva** (no las celdas), del color de su clase, con el fantasma hasta el cursor, ya recortado en la orilla o partido en dos si cruza una zanja; junto al cursor, ancho, hondo y pendiente («0,5 × 0,5 m · 0 %»), y la toma si no es igual al hondo; sin rejilla (D37). Con 0,2 m de ancho la franja se ve a 40 m.
- [ ] El panel tiene botones de subir y bajar para ancho, hondo, toma y pendiente, con su valor a la vista, y el botón «A nivel» / «Level», que se ve puesto cuando la acequia sale a nivel por sí sola (015h). No hay flecha de sentido ni «invertir sentido».
- [ ] **Del río a un campo más alto, jugado con el MCP**: dibujada desde el río o desde el campo, sale a nivel y el agua llega al campo; al quitar «a nivel», el campo queda seco, sin aviso.
- [ ] **Continuar una acequia construida, jugado con el MCP**: por cualquiera de sus dos puntas, el agua pasa por la unión en los dos sentidos.
- [ ] **Tomar del río, jugado con el MCP** (valle, semilla 1): con 0,3 m de hondo el río no entra; con 0,5 m, sí, y el agua llega al final con el fondo plano. Con 0,3 m y una presa que suba el agua, también. Ningún aviso dice si va a entrar o no.
- [ ] **Desaguar en el valle, jugado con el MCP**: una acequia que acaba en una ladera con la celda siguiente más baja que su fondo derrama el agua por ella sin llenarse; tras rellenar esa celda, deja de hacerlo. Ni el plano ni el panel lo avisan (046).
- [ ] El panel muestra el estado del plano de acequias y sus botones van a él (`ActivePanelSource` de la 088b2).

## Archivos
Producción: al menos 7 (recuento del 2026-12-31), más los dos `data/locale/{en,es}/tools.po` de los botones. **Pasa de 5: hay que partirla antes de darla por `Lista`.** Corte propuesto: montar la herramienta en el valle, por un lado; los botones de las opciones y sus textos, por otro.
- src/Game/Valley/ValleyTools.cs (arma las herramientas)
- src/Game/Tools/ToolSelectorBar.tscn (su botón; lo pide la 015)
- src/Game/Tools/DitchToolNode.cs (nuevo)
- src/Game/Tools/DitchToolSession.cs (nuevo)
- src/Game/Valley/ValleyView.cs
- src/Game/Tools/ToolSelectorBar.cs (la herramienta nueva)
- src/Game/Tools/ToolPanel.cs (su subherramienta), si el panel no la toma de `ToolKind` sin cambios
Tests: por captura; la lógica, en las 014 y 015.

## Fuera de alcance
- Cómo se ve la acequia construida y su agua (017).
- Lo de «Fuera de alcance» de la 014 y la 015.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con todos (TD-519 de CARPETA en `src/Game/Tools/`: mirar su disparador).

## Qué cambia en el hash, la huella y el soak
Nada en la simulación.

## Dependencias
- Depende de: 015g, 015h, 015i, 015e, 031 y 032. Ya integradas: 012, 012a, 012b, 015, 041 y 046; herramientas-de-trazado 088c integrada (comparten `ValleyView.cs`, en serie).
- Desbloquea: la captura final de la 017.
- En serie con: cualquier historia que toque `ValleyView.cs`, `ToolSelectorBar.cs` o `ToolPanel.cs`.

## Evidencias
**Tipo**: Visual · **Exigido**: captura con godot-mcp-runtime revisada por el usuario.
**Fallo inicial**: N/A (Visual).
**Verde final**: N/A (Visual).
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
