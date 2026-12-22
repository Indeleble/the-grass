---
titulo: Interacciones entre sistemas (auditoría de diseño, sesión A)
sistema: investigacion
estado: borrador
fecha: 2026-12-22
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/analisis-del-juego-actual.md
  - docs/30-investigacion/auditoria-de-diseno/auditoria-de-jugabilidad.md
  - docs/30-investigacion/auditoria-de-diseno/ecologia-en-el-proyecto.md
  - docs/10-sistemas/mapa-de-sistemas.md
---

# Interacciones entre sistemas

Parte de la fase 2 (§4.4 del [encargo](encargo.md)) vista desde el proyecto. Qué sistema afecta a cuál, según las especificaciones aprobadas, y cuánto de eso existe en el código. Las propuestas de interacciones nuevas son materia prima para la sesión C; aquí solo se señalan los huecos, con [PROPOSAL] cuando se apunta una dirección.

## 1. Cómo leer las tablas
- **Diseño:** F fuerte (cambia decisiones o estados que el jugador ve), D débil (un número que modula otro), — ninguna.
- **Código:** Sí (montado en la partida), Parcial (existe pero con un neutro o sin el otro lado), No.
- Fuente principal: las tablas «Interacción con otros sistemas» de cada especificación y `docs/10-sistemas/mapa-de-sistemas.md` («Ciclos y cómo se rompen»).

## 2. El núcleo natural

| De → a | Qué pasa | Diseño | Código | Fuente |
|---|---|---|---|---|
| Relieve → agua | El agua sigue la gravedad sobre la rejilla de 2 m; charcas y cauces emergen | F | Sí | `agua/hidrologia`; ADR-0001, ADR-0008 |
| Terraformación → agua | Terrazas, muros, zanjas cambian el flujo; el edificio es obstáculo | F | Sí (terraformación); No (edificios) | `mundo/terraformacion`; `construccion/edificios` |
| Clima → agua | Tipo de año, tormentas por paso, ET0 | F | **Parcial: neutro sin lluvia** (`AbsentRain`) | `mundo/clima`; `src/Simulation/Session/AbsentPorts.cs` |
| Agua → suelo | Humedad del suelo por sitio; suelo la lee | F | Parcial: la humedad existe; suelo vivo no | `mundo/suelo`, ciclo 2 del mapa |
| Suelo → agua | Propiedades hidráulicas por sustrato | D | Sí | `SubstrateHydraulicsBinding.cs`, `SoilLayers.cs` |
| Agua → vegetación | Humedad efectiva con memoria; anegamiento | F | No | `ecologia/vegetacion`, F1, regla 9 |
| Vegetación → agua | Cobertura mejora la infiltración, sombra reduce evaporación; transpiración T_plantas | F | No (la cobertura de orilla está en `ShoreCover.cs`, alimentada por las plantas generadas) | vegetación, reglas 19 y 20 |
| Vegetación → suelo | Hojarasca, muertos y tocones como materia orgánica | F | No | vegetación F10; suelo F3 |
| Suelo → vegetación | Salud del suelo como fertilidad: frena, no mata | F | No | vegetación F3 |
| Vegetación → microclima | Cobertura → temperatura, humedad y viento a ras de suelo en celdas de 8 m | F | No | `mundo/clima` reglas 10-13; ADR-0023 |
| Microclima → vegetación | Heladas y calor dañan el vigor | F | No | vegetación, regla 9 |
| Vegetación → vegetación | Sombra, distancia mínima, dispersión: sucesión emergente | F | No | vegetación, reglas 7, 16 |

[ANALYSIS] El núcleo natural está bien cerrado y sin ciclos dentro del paso (orden hidrología → suelo → vegetación → cultivos; clima en la fase 5). Es lo mejor del diseño sistémico. En el código solo existe su primer eslabón (relieve y río → agua → humedad).

## 3. Del valle a la colonia

| De → a | Qué pasa | Diseño | Código | Fuente |
|---|---|---|---|---|
| Vegetación → recursos | Talar da madera, leña y residuo; solo lo crecido desde el rebrote | F | No | vegetación F11, regla 14 |
| Vegetación → comida | Fruta del nopal | F | No | vegetación regla 28, F13 |
| Suelo, agua, luz, microclima → cultivos | Viabilidad y potencial diarios de cada celda | F | No | `agricultura/cultivos` F1-F3 |
| Cultivos → suelo | Rastrojo y raíz; rotación y leguminosa por la física del suelo | F | No | cultivos, Resumen; suelo F3 |
| Agua → necesidades | El agua visible es fuente de beber | F | **Neutro** (`AbsentWaterSource`) | `colonos/necesidades`; `AbsentPorts.cs:48` |
| Microclima → necesidades | El frío local decide la leña del calor mínimo | D | No | `mundo/clima`, tabla de interacción |
| Agua → caminos y obras | Tramos cortados, obras que no se pueden hacer bajo el agua | F | Parcial | `logistica/caminos`; `construccion/obras` |
| Acuífero → pozos | Demasiados pozos en un tramo lo vacían; pozo seco con histéresis | F | No (épica aplazada) | `agua/obras-hidraulicas`, regla 7 |
| Acequias → agua → cultivos | El riego sube la humedad; cultivos no cambia | F | No | `agua/riego`; cultivos «Fuera del MVP» |
| Terraformación → suelo | El suelo viaja con la tierra; el sitio de origen queda pobre | F | Parcial (capas sí, salud no) | `mundo/suelo` |
| Minería → suelo y agua | Extraer celdas; desagüe aplazado | D | No | `produccion/mineria` |

[ANALYSIS] El valle llega a la colonia por cuatro canales: leña y madera, fruta, rendimiento de los cultivos y agua de beber. Todos son **cantidades**. Ningún estado del ecosistema cambia **qué puede hacer** la colonia (construir, investigar, abrir un oficio), que es lo que promete el pilar 1 («el estado limita o permite producir, construir y crecer», `pilares.md`).

## 4. De la colonia al valle (presión humana)

| Acción | Efecto ecológico diseñado | Diseño | Falta |
|---|---|---|---|
| Talar | Menos cobertura, cepas agotadas, menos materia orgánica | F | Erosión en ladera (ejemplo del pilar 1 sin soporte) |
| Cultivar | Monocultivo empobrece; barbecho y leguminosa recuperan | D (E-A7: «fertilidad casi fija» en monocultivo) | Medir con datos reales |
| Terraformar, extraer | Se pierde la capa fértil del sitio | F | — |
| Pozos | Vacían el acuífero del tramo | F | Que el río aguas abajo lo note de forma visible |
| Acequias | Desvían agua del cauce | F | [UNKNOWN] Si el cauce aguas abajo se seca de forma legible con varias tomas |
| Quemar leña | Ceniza; humo local en Vertical slice | D | El humo no tiene especificación (va con salud); E-A8: 588 kg de cada m³ quemado «no aparecen» |
| Residuos sin recoger | Higiene, suelo, plagas, ánimo (D33) | — en el MVP | Dueño: procesos; sin lectores construidos |
| Construir, caminos | No germina nada; uso y barro en caminos | D | — |
| Ganado | Pastoreo, estiércol | — | Ganadería sin especificación |
| Carbón y vapor | Tala masiva, humo, calor local | — | Energía sin especificación |

[ANALYSIS] La presión humana mejor diseñada es la tala con rebrote (regla 14 de vegetación): ofrece una decisión con turnos, sin solución única, y se ve en el mundo. Las demás son lentas, poco visibles o no existen. El valle sí se rompe donde se actúa: la tala repetida o secar la orilla agotan las cepas y dejan tocones, y una especie que se extingue en el valle no vuelve, porque no llegan semillas de fuera (`ecologia/vegetacion/especificacion.md:58`, `:103`, `:109`). Lo que no hay, sin erosión ni industria, es degradación que se propague: talar la ladera no daña lo de abajo ni el río.

## 5. Población y sociedad

| De → a | Diseño | Código | Observación |
|---|---|---|---|
| Atributos heredados → velocidad de aprendizaje | F | No | D40 |
| Maestría → técnicas | F | No | Las técnicas no están definidas (progresión sin especificación) |
| Necesidades → trabajo (jornada, comedor) | F | Parcial | Necesidades montadas; trabajo neutro |
| Ánimo → eficiencia | D | No | Ánimo sin especificación (Vertical slice) |
| Estado ecológico → ánimo, salud | — | No | Ni estado ecológico ni ánimo especificados |
| Bosque funerario → ánimo y ecología | D | No | D15, D28: «sin más mecánica» |
| Tiempo libre → huella en el mundo (decorar, cuidar plantas) | F en la visión (D31) | No | `colonos/ocio` en el MVP solo pasea |

## 6. Mapa de dependencias problemáticas

1. **Cadena larga hasta lo jugable [ANALYSIS].** Para el primer bucle de comida hacen falta: clima (lluvia) → hidrología → suelo → vegetación → cultivos → zonas → trabajo → transporte de colonos → almacenamiento → necesidades. Ninguna se puede probar como juego sin las demás, salvo con dobles. El proyecto ha resuelto los ciclos de **datos** con contratos y orden de fases (`mapa-de-sistemas.md`, «Ciclos y cómo se rompen»), pero no el ciclo de **validación de diversión**: no hay forma de jugar un trozo.
2. **Transporte de colonos como cuello de botella [FACT].** Necesidades, trabajo, obras, recolección, cultivos y ocio dependen de que los colonos se muevan; la épica está aplazada. SP-6c dio negativo para una pieza concreta, el campo local de la casa con 350-400 casas (`docs/30-investigacion/spike-rutas-c.md:163`); SP-6d, posterior, es parcial: el ocio cercano cabe y la jornada entera sigue sin cumplir el criterio 4 de ADR-0014 (p99 de 37-40 ms con 4 hilos frente a 3 ms, `spike-rutas-d.md:8,161`). La asignación con coste de camino ya tiene ADR aprobado (ADR-0028).
3. **Tecnologías ↔ casi todo [PROJECT].** «Cada subsistema declara qué contenido requiere qué tecnología» y `tecnologias` se diseña al final (`mapa-de-sistemas.md`, ciclo 6). Treinta y cinco especificaciones aprobadas no tienen todavía un lugar donde declarar qué se desbloquea; añadirlo después obligará a tocar especificaciones aprobadas.
4. **Organizador (D41) sin dueño propio [ANALYSIS].** Cambia zonas, trabajo, transporte y aprendices, y vive como reglas 36-43 de `colonos/trabajo`.

## 7. Interacciones ausentes con potencial

Señaladas para la sesión C. Cada una dice qué decisión nueva daría al jugador; ninguna es una recomendación de añadirla.

| Interacción ausente | Decisión que daría | Dónde encajaría | Etiqueta |
|---|---|---|---|
| Erosión en ladera desnuda y sedimento aguas abajo | Dónde talar y dónde no; terrazas y setos como defensa; el valle que se puede romper | suelo o hidrología (la erosión se aplazó el 2026-11-21) | [PROPOSAL] |
| Estado del ecosistema → qué se puede hacer (especies, oficios, técnicas) | Restaurar para abrir posibilidades, no por un número | estado ecológico, tecnologías | [PROPOSAL] |
| Microclima → colonos (calor del verano, sombra en las casas, frescor junto al agua) | Dónde vivir y dónde plantar sombra | necesidades, ánimo, edificios | [PROPOSAL] |
| Semillas como recurso (recoger semilla de una especie, vivero) | Qué especies extender y dónde; mérito de las especies húmedas (D24) | reforestación | [PROPOSAL] |
| Fauna → cultivos (polinización, plagas) | Dejar setos y matorral junto al campo | fauna | [PROJECT] ya en la visión (D26) |
| Uso del agua aguas arriba → aguas abajo | Cuánto agua tomar en una sequía | hidrología, obras hidráulicas | [ANALYSIS] probablemente ya emergente; sin comprobar |
| Comida que se estropea, conservación | Acopiar o no; cocina y despensa | necesidades, cocina | [PROJECT] (D-A2) |
| Fuego (natural o por quemas) | Cortafuegos, quema controlada, riesgo de la leña acumulada | vegetación (aplazado) | [PROPOSAL] |

## 8. Conclusiones
1. [ANALYSIS] El diseño tiene profundidad sistémica real en el ciclo agua-suelo-planta-microclima, con buenas reglas de propiedad y orden.
2. [ANALYSIS] Esa profundidad termina en el borde de la colonia: el valle aporta cantidades, no posibilidades. El pilar 1 pide lo segundo.
3. [ANALYSIS] La presión humana sobre el valle degrada solo donde se actúa (cepas agotadas, especies perdidas sin vuelta); sin degradación que se propague ladera abajo o al río, cuidar el conjunto del valle pesa poco.
4. [FACT] De todas las interacciones del núcleo natural, solo la primera existe en el código, y sin lluvia.
