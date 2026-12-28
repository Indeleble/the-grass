# Revisión previa: `sesion/r1080-pasarela-obra` (caminos 010d-1 y 037)

Revisión independiente de solo lectura (r1081), 2026-12-28. Diff `main...sesion/r1080-pasarela-obra`, `a1a2d6563..bc77161c0` (6 commits, 14 archivos, 8 de producción entre las dos historias).
Leído, no ejecutado: esta sesión no ha compilado ni pasado pruebas; los resultados y el hash son los que anota la rama.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso de la principal** (presentación; `35f27f2a5`, `d39c2dadd` sobre `bc77161c0`): H1, H2 y H3 cerrados como proponen, con test antes; `FootbridgeMeshTests` 10/10 según la sesión. Lo que sigue es la primera revisión.

La simulación (010d-1) es correcta y no tiene hallazgos. Los tres son menores, de la malla (037), y se arreglan en `FootbridgeMesh.cs`, su test y dos fichas. No cambian el hash.

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas. `validar-docs.ps1`: 0 errores, 0 avisos.
- `comprobar-deuda.ps1 -Rama`: EXACTA TD-495 y TD-502, las dos de esfuerzo M (ver «Para la principal»).
- Test antes que implementación en las dos historias, con fallo inicial por aserción o por `NotImplementedException` sobre firmas que compilan. Árbol limpio.

## Hallazgos

### H1 (menor): los triángulos salen al revés de como los espera Godot; se arregla aquí
`src/Presentation/View/FootbridgeMesh.cs:186-192` (`Face`) y su `<param name="Triangles">` (`:17`)
- Las caras van en sentido antihorario vistas desde fuera (comprobado: el producto vectorial de la cara superior apunta hacia arriba). Godot toma el horario como cara delantera; `MapSkirt.cs:190` y `:203` ya lo respetan.
- Escenario: la 038 pone la malla con un material normal (`cull_back`) y se ven las caras de dentro del tablero, no las de fuera. Quitar el descarte de caras no basta: si las normales se generan a partir de los triángulos, salen hacia dentro y la luz queda invertida.
- `PlanPieceMesh` también es antihoraria, pero los materiales de `src/Game/Tools` que dibujan planos no descartan caras. Aquí es un sólido cerrado, y su único consumidor previsto es Godot.
- El aviso solo está en la ficha 037; los criterios de la 038 no lo recogen.
- Arreglo: en `Face`, índices `first, first+2, first+1, first, first+3, first+2`; en el test, `Volume` con el signo cambiado (falla antes); los dos comentarios y «Para la 038» de la ficha 037.

### H2 (menor): el pilar acaba plano bajo un tablero en rampa
`src/Presentation/View/FootbridgeMesh.cs:64-71`
- Las dos secciones del prisma usan la cota del tablero en el centro del pilar. Con la rampa máxima de datos (15°, `types.jsonc`) y un pilar de 0,2 m, la cara inferior sube 2,7 cm entre el centro y un borde: por ese lado queda una rendija y por el otro el pilar se mete en el tablero. El criterio pide «hasta la cara inferior del tablero».
- Abajo pasa lo mismo con el terreno: en un talud de 45° el borde de abajo del pilar cuelga 10 cm. Aquí el criterio dice «desde el terreno de su punto», así que se cumple a la letra, pero la 038 pide mirar «que los pilares llegan al suelo».
- Ningún test pone un pilar en una rampa: `Of_AFootbridgeWithPillars_...` es horizontal y sobre suelo plano.
- Arreglo: cada `Slice` con la cota de su propia distancia (`TopAt` a ± medio lado; `Slice` ya admite cotas distintas) y, abajo, el terreno más bajo de las cuatro esquinas. Test antes: un pilar en rampa cuyos vértices de arriba están en la cara inferior. Si se deja el pie según el punto, se anota el motivo en la ficha.

### H3 (menor): los pilares que sobresalen 0,1 m no tienen destino
`production/stories/caminos/historia-038-...md`, «Qué debe mirar el usuario»
- **El saliente no es un defecto de código:** la regla 9 pone un pilar en cada extremo, centrado en su punto, así que medio pilar cae fuera. Queda 0,15 m por debajo de la superficie, y con un acceso a la cota del nodo lo tapa el relleno. Solo se ve en un extremo sin acceso. Moverlo o no es una decisión de aspecto del usuario.
- Falta que la 038 lo pregunte: hoy solo lo dice la ficha 037. Arreglo: una línea en «Qué debe mirar» de la 038 (reclamando el archivo, o la principal al integrar).

## Lo que se pedía mirar
1. **Sin encargo de terraformación: correcto.**
   - `PiecesOf` da superficie vacía a los tableros y, sin celdas, tampoco les toca plataforma. Con ello `Order`, `AskedOf`, `CanReplace`, `RejectionToReplace`, `Ask` y `TryLay` los saltan: cubre construir, mover un nodo y rehacer los vecinos.
   - Coincide con la vista previa: `SurfaceOf` ya daba vacío y el precio sale de `FootbridgeCostOf`. No cambia la huella.
   - Un tablero que llega a un nodo con dos caminos ya no pide la plataforma de esa unión. Es coherente con la regla 9 y con lo que ya enseñaba la vista previa. Los accesos trazados en el mismo plano, o después, la piden con sus propias piezas; las partes de un camino sin empezar que se corta, también, al replanificarse sobre la red nueva. No hay test de este caso; no lo cuento como defecto.
   - Sin encargo, el tramo llega a Construida en el paso siguiente (con test).
2. **Rasante fija:** `ProfileModeOf` lee el plano ya normalizado, que solo cambia los tableros; los demás tramos conservan su modo. Mover un nodo copia el modo ya guardado.
3. **Guardado: sin cambios de formato, y está bien.** El modo, el tipo y los pilares ya se guardaban (sección en versión 2). `RoadDecksByType` se deduce del tipo, sin estado nuevo. Ninguna partida podía tener una pasarela con encargo: la orden se rechaza sin sus reglas, que no están montadas. El ciclo guardar, cargar y continuar con una pasarela es criterio de montaje 031a.
4. **`ArchitectureTests`: permiso justo.** Un solo nombre, `FootbridgePier`, un valor de solo lectura que ya devuelve `PublishedRoadNetwork.PiersOf`. Sus campos usan tipos ya permitidos. No abre estado de trabajo.
5. **Archivos fuera de ficha: justificados.** La 010d-1 admitía hasta 4 y usa 4. `RoadTerraformingRequest.cs` era imprescindible (el test del encargo fallaba con `WorkOrderId 1`) y `FootbridgePlan.cs` son 3 líneas. La 037 usa 4 de los 5 previstos. Las dos fichas lo recogen.
6. **`terrain_view` versión 4: correcta.** Migración 3 → 4 con valores literales congelados, como las anteriores, y encadenada tras la 1 y la 2. Test desde la 3, y de ausencia y de valor inválido por clave. Es presentación: fuera del hash del contenido. `TerrainViewDataTests` sigue escribiendo su archivo en versión 3 y pasa por la migración; la versión 4 la cubren los datos base.

## Comprobado sin defecto
- Unidades (mm, décimas y metros), cota por distancia al eje e inglete en los quiebros: con radio mínimo de 3 m y ancho máximo de 4 m, el borde interior no se cruza.
- Los puntos repetidos del eje se quitan antes de normalizar. Dibujar «Cortado» es coherente: el tablero sigue en pie.
- `RoadSurfaceCells` sin `IRoadDecks` en la partida: destino en montaje 031a, con criterio y test.
- La infiltración de CA-41 no se puede comprobar en partida hasta que se monte; su caso de pasarela ya existe en `RoadInfiltration`. La reserva de madera es de la 010d-2.

## Para la principal
- TD-502: quitar «queda la rasante fija» del registro; solo queda la madera (010d-2).
- TD-495 (ajena a la rama): el registro dice desde el 2026-12-27 que su disparador se ha cumplido y sigue en «Espera», sin historia.
- El arreglo cabe en la vía corta (presentación, unas 20 líneas) y su repaso puede ser de la principal.
