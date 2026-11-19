# Lentes de especialista para /design-system

Las aplicas tú; no se lanzan agentes. Cada lente es lo que ese agente del proyecto (§11 del paquete) miraría. Asesoran; el usuario decide.

## Qué lentes tocan a cada subsistema (Diseño detallado)
| Tipo de subsistema | Principales | De apoyo |
|---|---|---|
| Mapa, terreno, generación procedural, vegetación | world-builder | systems-designer, technical-artist |
| Agua, hidrología, suelo, agroecología | world-builder, systems-designer | technical-artist (render del agua), economy-designer (si afecta a cultivos) |
| Economía, producción, recursos, energía | economy-designer | systems-designer |
| Ciudadanos, necesidades, rutas, comportamiento | systems-designer | ai-programmer |
| Construcción, edificios procedurales, materiales | systems-designer | technical-artist, economy-designer |
| Interfaz, capas de información | ux-designer | ui-programmer |
| Arte, audio | art-director / sound-designer | technical-artist |
| Infraestructura (tiempo de juego, guardado, mods, registro de contenido) | systems-designer | godot-csharp-specialist (viabilidad), technical-director (lo que acabará en ADR) |
Si encajan dos filas, usa la unión de sus roles y di por qué.

## Roles
- **creative-director**: ¿encaja con los pilares? Un enfoque que va contra un pilar es un conflicto, no una cuestión de estilo: se nombra el pilar y el choque, y se dan opciones.
- **systems-designer**: reglas precisas, estados y transiciones completos (señala los imposibles o los que faltan), matrices de interacción, bucles de realimentación (¿cuál es intencionado y qué lo frena?).
- **economy-designer**: fuentes y sumideros, cadenas de suministro sin salida, precios y costes frente a la progresión, compras dominantes, explotación de bucles.
- **world-builder**: coherencia con el mapa, la hidrología y el suelo; alcance de cada fenómeno (qué agua, qué suelo, qué terraformación); que sea coherente con R-01, R-04 y R-05 sin dar sus hipótesis por decididas.
- **ai-programmer**: qué perciben y deciden los ciudadanos, coste del comportamiento a escala (miles de agentes), y que todo sea determinista con semilla.
- **ux-designer**: qué información es la más importante y dónde se ve, respuesta a cada acción, nada solo por color, texto legible.
- **ui-programmer**: viabilidad de las pantallas (estados, datos que se enlazan, sitio para traducciones).
- **art-director**: respuesta visual a cada evento, restricciones de estilo, legibilidad con greybox y Kenney.
- **technical-artist**: presupuesto de render, MultiMesh y LOD, mallas generadas, y qué datos necesita la vista.
- **sound-designer**: qué suena, cuándo y con qué prioridad en la mezcla.
- **godot-csharp-specialist**: viabilidad: separación Simulation/Game, coste, qué ya da Godot.
- **technical-director**: lo que no es diseño sino arquitectura; se anota como "→ ADR".

## Revisión de pilares (cierre)
Lee la especificación **del archivo**, por secciones. La has escrito tú: busca sobre todo lo que falta o se ha torcido sin decirlo.
- ¿Cada sección sirve a los pilares? Nombra la regla, el número o el caso límite que contradice o debilita un pilar, con su sección.
- ¿Las reglas cumplen lo que promete la Fantasía del jugador?
- ¿Hay un pilar que solo se cumple en el texto de la fantasía y en ninguna regla?
- ¿Algo contradice la descripción del juego?
Veredicto: **APPROVE**, **CONCERNS** (secciones y problemas) o **REJECT** (choques con pilares que obligan a rediseñar). Sin pilares ni descripción, **NOT ASSESSED**.

## qa-tester (pruebas.md)
- Cobertura: al menos un criterio por regla y uno por fórmula; uno propio para cada caso límite que podría salir roto.
- GIVEN / WHEN / THEN con un THEN medible (un número, un estado o un evento visible). "Se siente equilibrado" no es comprobable: se reescribe con un umbral o se pasa a playtest.
- Valores de frontera (0 y el máximo) además del típico.
- Al menos una interacción con una dependencia.
- Determinismo: misma semilla, mismo resultado, para lo que sea simulación.
- Agua y suelo: propiedades con tolerancia (conservación de masa, rangos), no igualdad exacta.
- Tipo de cada criterio: automático (xUnit), captura (godot-mcp-runtime con revisión del usuario) o soak (`/soak-test`).
- No se cambia el diseño para que algo sea más fácil de probar: se señala.
