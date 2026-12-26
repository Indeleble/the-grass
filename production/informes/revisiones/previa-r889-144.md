# Revisión previa de `sesion/r889-144` (herramientas 144)

Fecha: 2026-12-26 · Sesión: r892-previa-r889 · Alcance: `git diff main...sesion/r889-144` (`62f4c76f`..`679a6035`, 5 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-26): `d5eac0f7` corrige m1 y m2 en la ficha (solo texto, 2 líneas). Aprobada.

El código está bien. Los dos hallazgos son menores y de texto en la ficha: caben en la vía corta.

## Filtro sin modelo
- `comprobar-premisas.ps1` (en el worktree de r889): sin hallazgos.
- `comprobar-historia.ps1 -Rama`: sin problemas.
- `comprobar-deuda.ps1 -Rama`: una EXACTA (TD-465); el resto, CARPETA.
- Árbol de r889 limpio; `git merge-tree` con `main`, sin conflictos.
- No se ha compilado ni pasado ningún test (lo pide el encargo). Verde, fallo inicial y hash son los que anota la ficha.

## Hallazgos

### m1 · menor · la ficha da por arreglado un tamaño que no lo está · ABIERTO
- `historia-144-…md:39` dice que «`RoadNetwork.cs` pasaba de 300 líneas» quedó arreglado en `4e1b994a`. El archivo baja de 397 a 335 líneas: sigue por encima. `RoadNetwork.Saving.cs` pasa de 214 a 276.
- El umbral es orientativo («unas 300», `.claude/rules/codigo.md`), pero pide justificar la excepción en la revisión.
- Consecuencia: quien toque después `RoadNetwork.cs` creerá que está dentro del umbral.
- Arreglo: poner las cifras reales y justificar la excepción. No pido partir más la clase.

### m2 · menor · la ficha no da el destino de la TD-465 · ABIERTO
- `historia-144-…md`, «Deuda»: dice que el disparador no se ha cumplido, pero la deuda ya tiene historia que la paga: `caminos/historia-035-purgar-filas-muertas.md` (bloqueada por la 032).
- Consecuencia: la deuda parece sin destino.
- Arreglo: citar la 035. No pagarla aquí es correcto: cambia hash y guardado.

## Lo que pedía mirar el encargo

### Subida de revisión en `HandOverReplacements` (`RoadNetwork.cs:158`)
- **Ni hash ni guardado.** `Revision` no se escribe en `WriteState` ni se lee en `ImportState`; su comentario ya dice que no es estado. Quien la lee solo la compara para rehacer cachés derivadas de la red: `RoadNetworkPublisher.cs:41`, `RoadFootprints.cs:83` y `RoadSurfaceCells.cs:53`. Rehacerlas de más da el mismo resultado.
- **Tiene test que la protege.** `Publish_AfterTheReplacementsAreHandedOver_GivesTheOneThatTookThemOver` publica antes del traspaso y no hace otra transición después: sin la subida, el publicador reutilizaría la red anterior y el test fallaría.
- **Sin coste añadido en el juego.** La única llamada (`EditRoadHandlers.cs:153`) va seguida de `RoadEliminations.End`, que siempre hace una transición y ya subía la revisión en el mismo comando.
- Los otros cambios de `_replacements` también quedan cubiertos: `Replace`, `Transition` y `Split` suben la revisión en la misma llamada, y la carga lo hace en `RebuildDerived`.

### Traslado a `RoadNetwork.Saving.cs`
- **Idéntico.** Comparadas las líneas quitadas y añadidas: los tres métodos (`WriteState<TContent>` y los dos `Write`) son iguales línea a línea. El orden de escritura no cambia, así que tampoco el hash ni el formato; `StateVersion` sigue en 1 con razón.
- Va en un commit `refactor` aparte. Exportar e importar quedan en el mismo archivo.
- La ficha anota el hash con río de las 12:00 igual al de `sesiones.md` (`1622e6deff71784a`), medido después del traslado y antes de quitar los dos `using`.

## Comprobado y sin hallazgo
- CA-H144-1: `ReplacedBy` sale de `ReplacementOf`; nulo si no hay reemplazo. Propiedad `init`: no cambia a quien construye la fila.
- CA-H144-2: al construirse la obra, el tramo viejo pasa a `Replaced`; al cancelarse, vuelve a `Built` o `Cut`. En los dos casos `Transition` borra la referencia. Hay test de ambos, y de que el otro tramo conserva la suya.
- El comentario «null unless it is being replaced» es cierto: toda transición a otro estado la borra.
- TDD: `62f4c76f` (test y propiedad vacía) antes de `6fe37604`; los cuatro fallos anotados son de aserción.
- Arquitectura: solo lectura en la publicación, sin Godot, sin valores de diseño, nombres en inglés.

## Deuda que queda apuntada
- TD-465: destino, historia caminos 035. No se puede pagar ahora: espera a la 032 y cambia hash y guardado.

## Para la principal (fuera de esta rama, no cuenta)
- Al integrar, la ficha caminos 035 queda con una cita vieja: sitúa `WriteState` en `RoadNetwork.cs` «hacia la línea 270» y ahora está en `RoadNetwork.Saving.cs:47`.
- El registro de deuda tampoco cita la 035 en la fila de la TD-465 (`deuda-tecnica.md:471`).
- La tabla de la épica (`herramientas-de-trazado.md:240`) sigue con la 144 en `Lista`.
