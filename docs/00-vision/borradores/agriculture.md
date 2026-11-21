> **Nota de actualización (2026-11-21).** Borrador de entrada. Donde choca con `docs/00-vision/descripcion-del-juego.md`, manda la descripción. El destino de cada sección está en `docs/10-sistemas/trazabilidad-borradores.md`. En este archivo:
> - Los radios de polinización (1–2 km de la abeja, ~1 km de la colmena) no son definitivos: el radio lo fija la especificación de `ecologia/fauna` (D26).
> - No hay fauna hostil (D29): el perro guarda el rebaño, sin ataques que detectar.
> - La colmena «encontrada en exploración» queda pendiente de otra vía de obtención: la exploración se aplaza (D22).

## Concepto Central

Es un concepto y los valores para mecanicas de juego solo sugerencias, el balance del juego habra que ir diseñandolo a futuro.

La agricultura y la ganadería no son dos sistemas separados — son **un ciclo cerrado** donde cada parte alimenta a la otra y al ecosistema que los rodea.

Los cultivos dependen del suelo y del agua. Los animales dependen de los cultivos y los pastos. Los subproductos de ambos (estiércol, paja, restos) restauran el suelo. El suelo restaurado produce cosechas mejores. Romper este ciclo (agricultura intensiva sin ganadería, ganadería sin pastos suficientes) lo degrada todo.

Tres tensiones estructuran el sistema:
1. **Alimentar hoy vs. restaurar el suelo para mañana.** La agricultura intensiva produce más a corto plazo pero agota el suelo.
2. **Espacio para cultivos vs. espacio para reforestación.** El jugador tiene tierra limitada y fértil.
3. **Ganado como recurso vs. ganado como herramienta ecológica.** Un rebaño bien gestionado mejora el suelo; uno mal gestionado lo destruye.

---

## Ciclo Agrícola Estacional

Las cuatro estaciones estructuran el trabajo agrícola. El jugador no ejecuta cada acción manualmente — **configura las zonas** y los colonos siguen el calendario automáticamente.

```
PRIMAVERA          VERANO              OTOÑO               INVIERNO
  │                  │                   │                    │
  ├─ Preparar suelo  ├─ Riego activo     ├─ Cosecha principal ├─ Barbecho
  ├─ Plantar         ├─ Escarda          ├─ Siembra de        ├─ Planificación
  ├─ Trasplantar     ├─ Vigilar plagas   │  invernales        ├─ Conservación
  └─ Abono/compost   └─ Cosecha temprana └─ Compost de restos └─ Reparación
```

### Efectos de cada estación en los cultivos

| Estación | Temperatura | Lluvia | Crecimiento | Riesgo |
|---|---|---|---|---|
| **Primavera** | Suave | Media–alta | Máximo | Heladas tardías (zona alta) |
| **Verano** | Alta | Mínima | Moderado (riego necesario) | Sequía, plagas de insectos |
| **Otoño** | Suave | Media | Cultivos específicos | Hongos con lluvias |
| **Invierno** | Fría | Variable | Mínimo o nulo | Heladas, muerte de cultivos no adaptados |

Los cultivos tienen rangos de temperatura y humedad óptimos. Fuera de rango, el rendimiento baja; en extremos, el cultivo puede perderse.

---

## Agricultura

### Ciclo de Cultivo

Cada bancal pasa por fases que los colonos ejecutan secuencialmente:

```
1. PREPARACIÓN DEL SUELO
   ↓ labrado (azada, arado)
   ↓ enmienda (compost, estiércol) — opcional pero recomendado
   Suelo listo

2. SIEMBRA / TRASPLANTE
   ↓ siembra directa (cereales, raíces) o trasplante de plántulas (huerto)
   Cultivo establecido

3. CUIDADO
   ↓ riego (si no hay lluvia suficiente)
   ↓ escarda (eliminar malas hierbas) — sin esto, rendimiento -30%
   ↓ tratamiento de plagas (si aparecen)
   Cultivo en desarrollo

4. COSECHA
   ↓ recolección manual (la mayoría) o con herramientas específicas (cereales)
   Producto fresco [calidad variable]

5. DESCANSO / ROTACIÓN
   ↓ barbecho o siembra de cultivo de rotación
   Suelo en recuperación
```

### Rendimiento y Calidad de la Cosecha

El rendimiento final de un bancal depende de:

```
Rendimiento = Potencial_del_cultivo
            × Factor_salud_suelo      (0.2 – 1.5)
            × Factor_humedad          (0.1 – 1.2)
            × Factor_temperatura      (0.0 – 1.1)
            × Factor_trabajador       (Conocimiento Natural del colono)
            × Factor_herramienta      (calidad de las herramientas usadas)
            × Factor_plagas           (1.0 si no hay, puede llegar a 0.0)
```

La **calidad** de la cosecha (Pobre / Estándar / Superior / Excepcional) sigue las mismas reglas que el sistema de materiales — depende de las condiciones del suelo, la madurez del cultivo y la habilidad del colono que cosecha.

### Catálogo de Cultivos

#### Cereales

| Cultivo | Estación | Resistencia a sequía | Rendimiento base | Requisito de suelo | Usos |
|---|---|---|---|---|---|
| **Mijo** | Verano | Muy alta | Bajo | Suelo pobre (>20 salud) | Grano, harina, pienso |
| **Cebada** | Primavera–Otoño | Alta | Medio | Suelo medio (>35 salud) | Grano, harina, malta (cerveza) |
| **Trigo** | Primavera–Otoño | Media | Alto | Suelo bueno (>50 salud) | Grano, harina (base del pan) |
| **Sorgo** | Verano | Muy alta | Medio | Suelo pobre–medio (>25) | Grano, forraje, jarabe |
| **Centeno** | Otoño–Primavera | Alta | Medio | Suelo ácido pobre (>20) | Grano, harina (resistente al frío) |

> El mijo y el sorgo son los cultivos del early game — sobreviven en el suelo degradado. El trigo es el objetivo intermedio y el referente calórico de la colonia avanzada.

#### Leguminosas (cultivos de rotación clave)

| Cultivo | Estación | Aporte al suelo | Rendimiento base | Usos |
|---|---|---|---|---|
| **Lentejas** | Primavera | +8 salud suelo / ciclo | Bajo | Alimento rico en proteína |
| **Garbanzos** | Primavera–Verano | +8 salud suelo / ciclo | Bajo–Medio | Alimento rico en proteína |
| **Habas** | Otoño–Primavera | +10 salud suelo / ciclo | Medio | Alimento, forraje |
| **Guisantes** | Primavera | +8 salud suelo / ciclo | Medio | Alimento, forraje |
| **Alfalfa** | Perenne | +12 salud suelo / ciclo | — (forraje puro) | Forraje de máxima calidad para ganado |
| **Trébol** | Perenne | +12 salud suelo / ciclo | — (forraje puro) | Forraje, cubierta vegetal |

> Las leguminosas fijan nitrógeno del aire al suelo. Son la herramienta más poderosa de rotación: un ciclo de leguminosas después de cereal evita el agotamiento del suelo sin necesidad de compost.

#### Hortalizas y Raíces

| Cultivo | Estación | Resistencia | Rendimiento | Requisito | Usos |
|---|---|---|---|---|---|
| **Cebolla / Ajo** | Otoño–Primavera | Alta | Medio | Suelo >30 | Alimento, conservante, medicina |
| **Nabo** | Otoño | Alta | Alto | Suelo >25 | Alimento (humano y ganadero), raíz |
| **Remolacha** | Primavera | Media | Medio | Suelo >40 | Alimento, azúcar (tecnología media) |
| **Calabaza** | Verano | Media | Alto (volumen) | Suelo >35 | Alimento calórico, aceite de semilla |
| **Pepino / Melón** | Verano | Baja | Alto (agua) | Suelo >45, riego | Alimento con alto contenido hídrico |

#### Cultivos Perennes y Árboles Frutales

Los cultivos perennes se plantan una vez y producen durante años o décadas. Son inversiones a largo plazo.

| Cultivo | Años hasta producción | Vida productiva | Productos | Condiciones |
|---|---|---|---|---|
| **Higuera** | 2–3 años | 50+ años | Higos (frescos y secos), madera | Suelo seco, resistente |
| **Olivo** | 5–7 años | 100+ años | Aceite, aceituna, madera dura | Semiárido, suelos pobres OK |
| **Granado** | 3–4 años | 30+ años | Granada, zumo | Resistente a sequía y calor |
| **Vid** | 3–4 años | 30+ años | Uva, vino, vinagre, pasas | Suelos bien drenados |
| **Almendro** | 4–5 años | 50+ años | Almendra (proteína, aceite), madera | Semiárido, heladas en flor |

> Los árboles frutales tienen doble rol: económico (alimento, aceite) y ecológico (cobertura, biodiversidad). Una parcela con olivos y figueras bien establecidos es al mismo tiempo un huerto y una contribución al bioma.

#### Cultivos Industriales

| Cultivo | Estación | Producto principal | Otros usos |
|---|---|---|---|
| **Lino** | Primavera | Fibra (lino textil), aceite de linaza | Semilla nutritiva |
| **Cáñamo** | Primavera–Verano | Fibra, cuerdas, semilla | Aceite, medicina (descubrir en expedición) |
| **Amapola** | Primavera | Aceite de semilla | Medicina (analgésico básico — uso controlado) |
| **Girasol** | Verano | Aceite, semilla | Forraje, alto rendimiento en suelo medio |

---

Hay un cultivo inicial que tiene especial relevancias: Nopal. Quiero darle especial interes a este cultivo ya que se puede usar para muchas cosas y sobreviviria en este supuesto estado inicial de la tierra. Ademas quiero que visualmente se generen de forma procedural.

### Gestión del Suelo

La salud del suelo es el recurso más importante de la agricultura a largo plazo (ver `ecology.md` para el sistema completo). Desde la perspectiva de la agricultura:

#### Rotación de Cultivos

Cada bancal lleva un **historial de cultivos**. El sistema detecta:
- **Monocultivo:** mismo cultivo más de 2 ciclos seguidos → −5 salud suelo por ciclo adicional
- **Rotación básica:** alternancia entre familias diferentes → sin penalización
- **Rotación óptima (cereal → leguminosa → raíz):** +8 salud suelo por ciclo completado

El jugador no gestiona esto manualmente a nivel de bancal sino desde el panel de zona, donde puede configurar secuencias de rotación: "este bancal: trigo → lentejas → nabo → barbecho, repetir".

#### Barbecho

Un bancal en barbecho (sin cultivo) recupera +8 salud del suelo por estación de descanso. Combinar barbecho con siembra de cubierta vegetal (trébol, alfalfa) acelera la recuperación a +15 por estación.

#### Enmiendas al Suelo

Aplicar materiales orgánicos mejora la salud del suelo antes de plantar:

| Enmienda | Mejora salud suelo | Origen |
|---|---|---|
| Compost básico | +10–20 (por ciclo de aplicación) | Zona de compostaje |
| Humus de lombricera | +20–30 (por ciclo) | Vermicultura |
| Estiércol fresco | +5–8, pero requiere maduración | Ganadería |
| Estiércol compostado | +12–15 | Compostaje de estiércol |
| Ceniza | +4–6 (potasio, cal) | Hornos, cocina |
| Polvo de hueso | +5 (fósforo) | Procesado de huesos |

---

### Irrigación

Los cultivos necesitan agua. La fuente puede ser:
- **Lluvia natural:** suficiente solo en zonas con buena cobertura vegetal y estaciones húmedas.
- **Irrigación manual:** los colonos transportan agua con cántaros. Muy lento; solo viable en huertos pequeños.
- **Acequia / canal:** riego por gravedad desde un canal más alto. Requiere terreno favorable o terraformación.
- **Noria o shaduf:** eleva agua de un punto bajo para regar zonas más altas. Tecnología media.
- **Terraza:** cada terraza tiene su propia retención de humedad, permitiendo cultivo en pendiente.

El sistema hídrico de la celda determina si hay agua disponible para riego. Sin fuente de agua a distancia razonable del bancal, el cultivo se seca (ver `water.md` para la simulación hídrica).

---

### Plagas y Enfermedades de Cultivos

Las plagas son eventos que reducen el rendimiento o destruyen parcialmente una cosecha. Su aparición depende de condiciones del ecosistema.

#### Factores de riesgo

| Factor | Efecto |
|---|---|
| Baja biodiversidad en zonas adyacentes | +++ riesgo de plaga (sin enemigos naturales) |
| Alta biodiversidad (aves, insectos) | −− riesgo de plaga |
| Monocultivo | ++++ riesgo (plaga se propaga fácilmente) |
| Rotación diversa | − riesgo |
| Calor extremo + sequía | + plagas de insectos |
| Humedad alta + temperatura moderada | + riesgo de hongos |

#### Tipos de plagas y respuesta

| Tipo | Daño | Respuesta disponible |
|---|---|---|
| **Insectos (langostas, pulgones)** | −20 a −60% rendimiento; puede propagarse | Eliminar manualmente (lento), plantas repelentes adyacentes (lavanda, ajo), aves insectívoras |
| **Hongos (mildiu, roya)** | −30 a −80% rendimiento, daña semillas | Eliminar plantas afectadas, rotar cultivo, mejorar drenaje |
| **Roedores** | Pérdida de semillas y cosecha almacenada | Gatos (domesticables), trampas, almacenamiento hermético |
| **Herbívoros silvestres** | Daño en cultivos adyacentes al borde del mapa | Cercados, perros de guarda |

> La forma más eficiente de controlar plagas es **tener biodiversidad en el entorno**. Esto refuerza directamente la mecánica de ecología: reforestar cerca de los cultivos no es solo estético — es funcional.

---

## Ganadería

### Animales Disponibles

Los animales se obtienen por domesticación de fauna silvestre (descubierta en exploración o ya presente en el oasis) o por compra/intercambio en fases avanzadas.

#### Animales de Producción

| Animal | Obtención | Productos | Subproductos | Rol ecológico |
|---|---|---|---|---|
| **Cabra** | Temprana (oasis o exploración cercana) | Leche, carne, cuero, pelo (fibra básica) | Estiércol | Pastoreo en terreno árido; puede controlar matorral |
| **Oveja** | Temprana–Media | Lana, leche, carne, cuero | Estiércol | Pastoreo en pradera; muy sensible al sobrepastoreo |
| **Cerdo** | Media | Carne (alta densidad calórica), grasa, cuero | Estiércol | Omnívoro — consume restos de cocina y residuos orgánicos |
| **Gallina** | Temprana | Huevos (producción diaria), carne | Estiércol, plumas | Insectívora — reduce plagas en cultivos adyacentes |
| **Vaca / Buey** | Media | Leche, carne, cuero, tracción de arado | Estiércol (más volumen) | Pastoreo en pradera; tracción es su rol más valioso |
| **Burro / Mulo** | Media | Tracción (transporte de carga), carne (poco rendido) | — | Transporte pesado; no come mucho |
| **Caballo** | Avanzada | Tracción (más rápida que buey), carne | — | Transporte y expediciones más eficientes |
| **Abeja** | Media (colmena encontrada en exploración) | Miel, cera | — | Polinización activa en radio de 1–2 km |

#### Animales de Guarda y Trabajo

| Animal | Obtención | Función |
|---|---|---|
| **Perro** | Temprana (puede estar ya en el oasis) | Guarda de rebaño y perímetro; detección de fauna hostil |
| **Gato** | Temprana–Media | Control de roedores en granero y almacenes |
| **Halcón / Rapaz** | Avanzada (requiere cetrería como tecnología) | Control de plagas de aves y roedores a escala mayor |

---

### Mecánicas de Manejo del Ganado

#### Estructura de Zona Ganadera

```
ZONA GANADERA
├── Corral (subzona exterior — espacio proporcional al número de animales)
├── Pastura / zona de pasto (subzona de hierba o heno donde pastan)
├── Edificio: establo o cobertura (refugio en invierno / calor extremo)
├── Subzona: almacén de pienso / heno
└── Subzona: captura de estiércol (opcional)
```

Sin subzona de captura de estiércol, el estiércol se pierde (no va al ciclo de compost).

#### Densidad de Animales

Cada animal necesita un espacio mínimo de corral y pastura:

| Animal | Espacio de corral | Pastura mínima | Consumo de pienso/día |
|---|---|---|---|
| Gallina | 0.5 m² | 1 m² | Bajo (semillas, restos, insectos) |
| Cabra | 2 m² | 20 m² | Medio |
| Oveja | 2 m² | 25 m² | Medio |
| Cerdo | 3 m² | 10 m² (o sin pastura, solo pienso/restos) | Alto |
| Vaca / Buey | 6 m² | 80 m² | Alto |
| Burro | 4 m² | 30 m² | Bajo–Medio |
| Caballo | 8 m² | 50 m² | Alto |

Superar la densidad recomendada activa penalizaciones: estrés en los animales (menor producción), degradación del pasto y riesgo de enfermedad.

#### Ciclo de los Animales

```
Cría joven (no productiva)
  ↓ [cuidado: alimentación, espacio, sin enfermedades]
Animal adulto joven (productiva)
  ↓ [producción: leche / huevos / lana según especie]
Animal adulto (plenamente productivo) [años de vida variable]
  ↓ [decisión: continuar produciendo o sacrificar]
Sacrificio → Carne + Cuero / Huesos / Grasa
```

Las hembras producen; los machos son en su mayoría sacrificados jóvenes salvo los necesarios para la reproducción. El jugador no gestiona esto animal por animal — configura la **política de rebaño** de la zona (% de retención de machos, edad de sacrificio preferida).

#### Cría Selectiva

La cría selectiva (tecnología GA-07 del catálogo) permite mejorar gradualmente el rebaño:
- Retener para reproducción los animales con mejor producción.
- En pocas generaciones, el rebaño promedio mejora en producción de leche, lana o tracción.
- Requiere llevar registro (activo funcional: tabla de cría o equivalente).

#### Salud Animal

Los animales tienen un nivel de salud que se ve afectado por:
- Espacio insuficiente (estrés)
- Alimentación deficiente (hambre o pienso de baja calidad)
- Exposición prolongada a temperaturas extremas sin refugio
- Contacto con animales enfermos (contagio)

Colonos con alta **Empatía** y **Conocimiento Natural** son mejores ganaderos — detectan problemas antes y los tratan con mayor efectividad.

---

### Ganadería Regenerativa

La ganadería puede ser **destructiva** (sobrepastoreo) o **restauradora** (pastoreo regenerativo) según cómo se gestione. Esta es la mecánica más estratégica de la ganadería.

#### Pastoreo Destructivo (sin gestión)

Si los animales pastorean libremente en la misma zona de forma continua:
- Eliminan la cubierta herbácea del suelo.
- Compactan el suelo con sus pezuñas (reduce la infiltración hídrica).
- Efectos: salud del suelo −3 por estación, humedad del suelo −5 por estación.
- Sin rotación, en 2–3 años la pastura se convierte en erial.

#### Pastoreo Regenerativo (con gestión)

El jugador divide el área de pastura en **parcelas rotacionales** (2–4 parcelas mínimo). Los animales pastan en una parcela mientras las demás descansan y se regeneran.

Condiciones del pastoreo regenerativo:
- Cada parcela pasta entre 1–2 semanas (según densidad animal).
- Las parcelas en descanso se recuperan 1–2 estaciones.
- Las pezuñas en una densidad adecuada **estimulan el crecimiento** de la hierba (efecto real de manada de ungulados).

Efectos del pastoreo regenerativo bien gestionado:
- Salud del suelo: +3–5 por estación en las parcelas en rotación.
- Estiércol distribuido uniformemente = abono natural sin coste.
- La cobertura herbácea se mantiene o mejora.

**Cómo se configura en el juego:**
El jugador delimita las parcelas de rotación dentro de la zona ganadera y configura el calendario de rotación desde el panel de zona. Los colonos gestionan el movimiento del rebaño automáticamente.

---

### Productos Animales y Cadenas de Procesado

#### Leche

```
Leche fresca [perecedera — 1–2 días]
  ├── ↓ coagulación con cuajo
  │   Cuajada [1 semana]
  │     ↓ prensado + curado
  │     Queso [semanas a meses según tipo]
  │
  └── ↓ fermentación ácida
      Yogur / Leche fermentada [1–2 semanas]
```

#### Carne

```
Animal sacrificado
  ↓ despiece
Carne fresca [1–3 días]
  ├── ↓ cocinado inmediato
  │   Carne cocinada [3–5 días]
  │
  ├── ↓ ahumado (ahumadero)
  │   Carne ahumada [semanas]
  │
  ├── ↓ secado al sol + sal
  │   Cecina / Tasajo [meses]
  │
  └── ↓ cocción larga + grasa
      Conserva en grasa [meses]
```

#### Lana

```
Esquileo (primavera)
Lana sucia [bruto]
  ↓ lavado + cardado
Lana limpia [procesado]
  ↓ hilado (huso o torno)
Hilo de lana [procesado]
  ↓ tejido (telar)
Tejido de lana [refinado] → ropa de abrigo (efecto en confort de colonos en invierno)
```

#### Miel y Cera (colmena)

```
Colmena establecida [produce pasivamente en primavera y verano]
  ↓ extracción estacional (1–2 veces/año)
Miel [refinado] → alimento energético, conservante, medicina (apósito)
Cera [refinado] → velas (luz), impermeabilización, adhesivo
```

> La colmena no necesita trabajadores permanentes — un colono la revisa estacionalmente. Su principal valor es la **polinización pasiva** en radio de ~1 km (ver `ecology.md`).

---

## Integración Agricultura–Ganadería: El Ciclo Cerrado

El diseño óptimo de la colonia cierra el ciclo entre ambos sistemas:

```
Bancales de cereal → Grano (alimento humano)
                   → Paja (subproducto) ──────────────────┐
                                                           │
Bancales de forraje → Heno / Pienso → Ganado → Leche     │
                                              → Carne     │
                                              → Lana      │
                                              → Estiércol─┤
                                                           │
Zona de compostaje ← Estiércol + Paja + Restos ←──────────┘
         ↓
     Compost / Humus
         ↓
   Bancales (aplicación)
         ↓
   Mejor salud del suelo → mayor rendimiento → más grano → más forraje...
```

Un jugador que cierra este ciclo completamente tiene una agricultura que mejora con el tiempo en lugar de degradarse. Uno que lo rompe (solo cultivos sin ganadería, o ganadería sin compostaje) necesita compensar con más trabajo o con aporte de recursos externos.

---

## Zonas Agrícolas: Estructura Típica

### Huerto / Bancales (early–mid game)

```
ZONA AGRÍCOLA PEQUEÑA
├── Bancales de cultivo (4 × múltiples bancales de 1×4m)
├── Zona de compostaje
├── Almacén de semillas
├── Subzona de secado (hierbas, frutos)
└── Edificio de trabajadores (pequeño — 4×4m mínimo)
```

### Granja Mixta (mid–late game)

```
ZONA GRANJA MIXTA
├── Bancales de cereal (zona amplia)
├── Bancales de rotación (leguminosas, raíces)
├── Huerto de árboles frutales (zona separada — perenne)
├── Corrales (cabras / ovejas / cerdos)
├── Parcelas de rotación de pasto (3–4 parcelas)
├── Edificio: establo con activo de almacén de pienso
├── Zona de compostaje
├── Edificio: procesado de alimentos
│   (activos funcionales: horno de cocina, ahumadero, prensa de queso)
└── Granero / Despensa
```

---

## Colono Especializado: El Agricultor / Ganadero

Los atributos relevantes para estas tareas:

| Tarea | Atributo principal | Atributo secundario |
|---|---|---|
| Cultivo y cuidado de bancales | Conocimiento Natural | Resistencia |
| Cosecha manual (cereales, hortalizas) | Resistencia | Velocidad |
| Cuidado de animales | Empatía | Conocimiento Natural |
| Selección de reproductores / cría | Conocimiento Natural | Inteligencia |
| Procesado (queso, ahumado, conservas) | Destreza | Conocimiento Natural |

Un colono con alto **Conocimiento Natural** nota antes los problemas: detecta una plaga incipiente, identifica un animal enfermo, reconoce cuándo el suelo necesita descanso. Su presencia en la zona agrícola funciona como "sensor temprano" que el jugador puede aprender a confiar.

---