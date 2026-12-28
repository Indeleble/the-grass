# Revisión previa: `sesion/r1093-forma-excavada` (suavizado 001 y 002)

Revisión independiente (`r1094-revision-forma`), 2026-12-28. Primera vuelta: `main...d437cb7a1`. Todo sale de leer el código; no he ejecutado los escenarios.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5
Deuda solucionable pendiente: 5

Son los cinco hallazgos de abajo (1 medio y 4 menores). Lo guardado está bien y es determinista. Lo que falla es lo publicado: no basta para la 003.

## Hallazgos

### M1 (medio): con lo publicado no se sabe en qué casillas ha dejado de valer una forma
`src/Simulation/Publication/PublishedEarthworks.cs:88`, `src/Simulation/World/Terraforming/WorkOrders.Roads.cs:259`

La especificación dice que la forma vale en cada casilla «mientras su suelo **siga** en la cota de ese fondo». Se publican solo eje, ancho y fondo, así que la 003 solo puede comparar la cota de hoy con el fondo. Si la casilla dejó esa cota y volvió a ella por otra obra, la forma vieja revive.

- **Escenario A:** zanja de 4 m a 1 m de hondo; se rellena; se excava otra de 2 m por la misma línea y con la misma profundidad. El fondo es idéntico (suelo del primer punto menos la profundidad). En las casillas de la nueva valen las dos formas; la de 4 m las cubre enteras y el borde vuelve a salir por casillas, con dientes en diagonal.
- **Escenario B, más fácil de encontrar:** se cancela a medias una zanja de 4 m y se termina con una de 2 m por la misma línea. La forma cancelada se publica entera (correcto: algo excavó) y revive en las casillas que excava la segunda.
- **La vista no lo puede deducir.** «Manda la última» rompe el cruce de dos zanjas con el mismo fondo, donde hacen falta las dos formas. Lo que distingue los casos es qué encargo excavó cada casilla, y los encargos terminados no publican casillas.

**Arreglo propuesto:** publicar con cada forma las casillas que su encargo ha excavado (tramos `Cut` terminados que no sean de cierre) y dejar escrita la regla: en una casilla que excavó un encargo posterior, las formas anteriores no valen; en una que ya estaba al fondo y nadie volvió a excavar, valen todas. Debe contar también la excavación posterior sin forma (un camino). El dato ya está en los tramos guardados: no cambian ni el guardado ni el hash. Tests: escenarios A y B, y el cruce.

### m1 (menor): se acepta un arco imposible
`src/Simulation/World/Terraforming/ConfirmWorkOrder.cs:171`

`IsWellFormed` no mira la flecha de cada pieza. Un mod puede enviar una mayor que media cuerda: la orden se acepta y se guarda. Cuando la 003 muestree el arco, `ArcSampling.ChordCount` lanza una excepción (`ArcSampling.cs:35`), también cada vez que se cargue esa partida. **Arreglo:** usar `ArcSampling.FitsItsChord`, como `Stroke.cs:43`. Acepta tramos de longitud cero sin flecha, que hoy son válidos en una zanja. Vale para la orden y para la carga.

### m2 (menor): un talud de cierre cuenta como haber excavado
`src/Simulation/World/Terraforming/WorkOrders.Roads.cs:306`

`HasDug` no excluye los tramos de cierre. Si solo se terminó el vaciado de un acopio y se cancela, el cierre puede añadir un corte de talud entre casillas de distinta altura. Al terminarlo, el encargo publica su forma sin haber excavado nada de ella, contra el tercer criterio de la 002. **Arreglo:** exigir `IsClosing: false`, con su test.

### m3 (menor): dos comentarios dicen que la lista solo crece, y no es así
`src/Simulation/World/Terraforming/EarthworksPublisher.cs:33`, `tests/Simulation.Tests/World/Terraforming/ExcavationPublicationTests.cs:133`

Una forma se publica al confirmar y desaparece si se cancela sin excavar, también de en medio de la lista. Quien haga la 003 fiándose del comentario trataría solo lo añadido al final. **Arreglo:** corregir los dos y decirlo en el resumen de `Excavations`.

### m4 (menor): documentos
- **Ficha 001, criterio 3:** da por hecho que un encargo guardado sin forma sigue valiendo. El lector de la sección admite la versión 3, pero la carga real rechaza antes cualquier sección con otra versión (`StateSectionSet.cs:66`, `FormatVersionCheck.cs:42`): **las partidas anteriores a esta rama no se cargarán**. Ya pasaba con cada subida de versión y ADR-0012 lo permite, así que no es un defecto del código, pero la ficha debe decirlo.
- **Glosario** (`docs/20-arquitectura/glosario-de-identificadores.md:494`): `terraforming.confirm` figura en la versión 7 y ya va por la 9. Lo corrige esta rama si la principal le da la ruta; si no, la principal al integrar.

## Lo que está bien
- **Determinismo:** todo en enteros, sin reloj ni azar. La forma no entra en la validación, los tramos ni la huella de lo visto. Entra en el hash por la sección.
- **Orden 9 y sección 4:** se escribe y se lee en el mismo orden, y cada parte de un lote lleva sus formas. Las órdenes de la versión 8 se leen sin forma. Un recuento corrupto no reserva memoria. La copia para guardar en segundo plano incluye las formas.
- **Lotes:** cada encargo recibe las formas de su parte; el índice casa con el orden de evaluación. Un rechazo no deja nada guardado.
- **Trazos de un solo punto:** no excavan ninguna casilla, así que no producen una forma que la orden rechace.
- **Cancelación y cierre:** sin tramos terminados no se publica forma; con alguno, se conserva, también mientras cierra (salvo m2).
- **Publicación:** lo publicado es inmutable. Tras cargar, la primera publicación sale completa.

## Coste de la lista
Sin cambios no copia ni reserva; recorre los encargos una vez por paso, como ya hacía `StillPublishes`. Cuando cambia una forma se copia la lista, no los ejes. Es lineal con los encargos de la partida y no lo he medido. No veo motivo para recortarla ahora. Si M1 añade casillas, hay que mantener que sin cambios no se copie ni se reserve.

## Filtro sin modelo
- `comprobar-premisas` sobre el worktree de la rama: sin hallazgos.
- `comprobar-historia`: 2 historias, sin problemas. El test va antes que la implementación en las dos.
- `comprobar-deuda`: ninguna EXACTA; tres CARPETA (TD-365, TD-503, TD-511), ajenas a lo que cambia la rama.
- Batería rápida, lentas y hash: constan en las fichas; no los he repetido.

## Para la 003
- `Excavations` conserva la misma referencia mientras no cambia: basta compararla para saber si hay que rehacer algo.
- Las formas de obras sin terminar también se publican; hasta que un tramo termina, sus casillas no están al fondo.
